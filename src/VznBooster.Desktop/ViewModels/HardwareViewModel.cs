using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using VznBooster.Core.Hardware;
using VznBooster.Core.Monitoring;
using VznBooster.Core.Privacy;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class HardwareViewModel : PageViewModel
{
	private const string LiveTitle = "Live sensors";

	private readonly SamplingLoop _loop;

	/// <summary>LibreHardwareMonitor walks every sensor on each read, so this page never polls faster than once a second.</summary>
	private static readonly TimeSpan SensorFloor = TimeSpan.FromSeconds(1);

	private readonly ISystemSampler _sampler;

	private readonly SemaphoreSlim _sensorGate = new SemaphoreSlim(1, 1);

	private ISensorReader? _sensors;

	private HardwareInventory? _inventory;

	private HardwareSectionViewModel? _liveSection;

	private string _info = "Loading inventory…";

	private bool _includePersonal;

	private bool _busy;

	private bool _sampling;

	public SensitiveField ComputerName { get; }

	public SensitiveField UserName { get; }

	public ObservableCollection<HardwareSectionViewModel> Sections { get; } = new ObservableCollection<HardwareSectionViewModel>();


	public AsyncRelayCommand RefreshCommand { get; }

	public AsyncRelayCommand ExportCommand { get; }

	public string Info
	{
		get
		{
			return _info;
		}
		private set
		{
			SetProperty(ref _info, value, "Info");
		}
	}

	public bool IncludePersonal
	{
		get
		{
			return _includePersonal;
		}
		set
		{
			SetProperty(ref _includePersonal, value, "IncludePersonal");
		}
	}

	public HardwareViewModel(AppServices services, ISystemSampler? sampler = null, ISensorReader? sensors = null)
		: base("Hardware", services)
	{
		_sampler = sampler ?? new WindowsSystemSampler();
		_sensors = sensors;
		ComputerName = new SensitiveField(services.Privacy, SensitiveCategory.ComputerName, () => Environment.MachineName);
		UserName = new SensitiveField(services.Privacy, SensitiveCategory.UserName, () => Environment.UserName);
		RefreshCommand = new AsyncRelayCommand(LoadAsync, services.ReportError, () => !_busy);
		ExportCommand = new AsyncRelayCommand(ExportAsync, services.ReportError, () => !_busy && (object)_inventory != null);
		_loop = CreateMonitorLoop(_ => TickAsync(), SensorFloor);
	}

	public override void OnActivated()
	{
		RefreshCommand.Execute(null);
		_loop.Start();
	}

	public override void OnDeactivated()
	{
		_ = StopSamplingAsync();
	}

	private async Task StopSamplingAsync()
	{
		await _loop.StopAsync();
		if (!_loop.IsRunning)
		{
			await DisposeSensorsAsync();
		}
	}

	private async Task LoadAsync()
	{
		_busy = true;
		Info = "Reading the inventory (registry, WMI and display modes)…";
		try
		{
			_inventory = await Task.Run(() => HardwareInventoryFullReader.Read(new WindowsLocalMachineRegistry(), new WindowsPlatformInfoSource().Read(), new WindowsWmiQuery(), new WindowsDisplayModeSource()));
			List<HardwareSection> snapshot = _inventory.Sections.ToList();
			List<HardwareSection> list = snapshot;
			list.Insert(0, await ReadLiveAsync());
			Render(snapshot);
			_liveSection = Sections.FirstOrDefault((HardwareSectionViewModel s) => s.Title == "Live sensors");
			Info = "Values marked \"unavailable\" were not obtained and are not estimated. Live sensors refresh at the monitoring interval from Settings, at most once per second.";
		}
		finally
		{
			_busy = false;
		}
	}

	private async Task TickAsync()
	{
		if (_sampling || _liveSection == null)
		{
			return;
		}
		_sampling = true;
		try
		{
			HardwareSection obj = await ReadLiveAsync();
			_liveSection.Rows.Clear();
			foreach (HardwareRowData item in obj.Items.Select(ToRow))
			{
				_liveSection.Rows.Add(item);
			}
		}
		finally
		{
			_sampling = false;
		}
	}

	private async Task<HardwareSection> ReadLiveAsync()
	{
		await _sensorGate.WaitAsync();
		try
		{
			return await Task.Run(delegate
			{
				if (_sensors == null)
				{
					_sensors = new LibreHardwareMonitorSensorReader();
				}
				return HardwareInventoryFullReader.BuildLiveSensors(_sensors.Read(), _sampler.ReadMemory(), base.Services.Elevation.IsElevated, _sensors.IsAvailable);
			});
		}
		finally
		{
			_sensorGate.Release();
		}
	}

	private async Task DisposeSensorsAsync()
	{
		await _sensorGate.WaitAsync();
		try
		{
			ISensorReader sensors = _sensors;
			_sensors = null;
			if (sensors != null)
			{
				await Task.Run((Action)sensors.Dispose);
			}
		}
		catch (Exception obj)
		{
			base.Services.ReportError(obj);
		}
		finally
		{
			_sensorGate.Release();
		}
	}

	private static HardwareRowData ToRow(HardwareValue i)
	{
		return new HardwareRowData(i.Label, i.Value, i.SourceText, i.Source.ToString());
	}

	private void Render(IReadOnlyList<HardwareSection> sections)
	{
		Sections.Clear();
		foreach (HardwareSection section in sections)
		{
			Sections.Add(new HardwareSectionViewModel(section.Title, section.Items.Select(ToRow)));
		}
	}

	private async Task ExportAsync()
	{
		if ((object)_inventory == null)
		{
			return;
		}
		if (IncludePersonal)
		{
			ConfirmRequest arg = new ConfirmRequest("Export report", "Include personal data in the report?", new string[3] { "The file will contain the computer name and the Windows account name.", "It is saved only where you choose. Nothing is sent to external servers.", "For a report without personal data, cancel and clear the option." }, "Include and export");
			if (!base.Services.Confirm(arg))
			{
				return;
			}
		}
		SaveFileDialog dialog = new SaveFileDialog
		{
			Title = "Save hardware report",
			Filter = "Text (*.txt)|*.txt",
			FileName = "VZN-Booster-hardware.txt"
		};
		if (dialog.ShowDialog().GetValueOrDefault())
		{
			HardwareSection hardwareSection = await ReadLiveAsync();
			string contents = HardwareReport.Build(new HardwareInventory(new HardwareSection[1] { hardwareSection }.Concat(_inventory.Sections).ToList()), DateTimeOffset.Now, IncludePersonal, Environment.MachineName, Environment.UserName);
			await File.WriteAllTextAsync(dialog.FileName, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			base.Services.SetStatus(IncludePersonal ? "Report saved, including personal data by your choice." : "Report saved without personal data.");
		}
	}
}

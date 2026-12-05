using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using VznBooster.Core.Hardware;
using VznBooster.Core.Monitoring;
using VznBooster.Core.Privacy;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class HardwareViewModel : PageViewModel
{
	private const string LiveTitle = "Sensores ao vivo";

	private readonly DispatcherTimer _timer = new DispatcherTimer();

	private readonly ISystemSampler _sampler;

	private readonly SemaphoreSlim _sensorGate = new SemaphoreSlim(1, 1);

	private ISensorReader? _sensors;

	private HardwareInventory? _inventory;

	private HardwareSectionViewModel? _liveSection;

	private string _info = "Carregando inventário…";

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
		_timer.Tick += delegate
		{
			TickAsync();
		};
		_timer.Interval = TimeSpan.FromSeconds(2.0);
	}

	public override void OnActivated()
	{
		RefreshCommand.Execute(null);
		TickAsync();
		_timer.Start();
	}

	public override void OnDeactivated()
	{
		_timer.Stop();
		DisposeSensorsAsync();
	}

	private async Task LoadAsync()
	{
		_busy = true;
		Info = "Lendo o inventário (registro, WMI e modos de vídeo)…";
		try
		{
			_inventory = await Task.Run(() => HardwareInventoryFullReader.Read(new WindowsLocalMachineRegistry(), new WindowsPlatformInfoSource().Read(), new WindowsWmiQuery(), new WindowsDisplayModeSource()));
			List<HardwareSection> snapshot = _inventory.Sections.ToList();
			List<HardwareSection> list = snapshot;
			list.Insert(0, await ReadLiveAsync());
			Render(snapshot);
			_liveSection = Sections.FirstOrDefault((HardwareSectionViewModel s) => s.Title == "Sensores ao vivo");
			Info = "Valores marcados como \"indisponível\" não foram obtidos e não são estimados. Sensores ao vivo atualizam a cada 2 segundos.";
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
			ConfirmRequest arg = new ConfirmRequest("Exportar relatório", "Incluir dados pessoais no relatório?", new string[3] { "O arquivo conterá o nome do computador e o nome da conta do Windows.", "Ele será salvo apenas no local que você escolher; nada é enviado a servidores externos.", "Para um relatório sem dados pessoais, cancele e desmarque a opção." }, "Incluir e exportar");
			if (!base.Services.Confirm(arg))
			{
				return;
			}
		}
		SaveFileDialog dialog = new SaveFileDialog
		{
			Title = "Salvar relatório de hardware",
			Filter = "Texto (*.txt)|*.txt",
			FileName = "VZN-Booster-hardware.txt"
		};
		if (dialog.ShowDialog().GetValueOrDefault())
		{
			HardwareSection hardwareSection = await ReadLiveAsync();
			string contents = HardwareReport.Build(new HardwareInventory(new HardwareSection[1] { hardwareSection }.Concat(_inventory.Sections).ToList()), DateTimeOffset.Now, IncludePersonal, Environment.MachineName, Environment.UserName);
			await File.WriteAllTextAsync(dialog.FileName, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			base.Services.SetStatus(IncludePersonal ? "Relatório salvo, incluindo dados pessoais por sua escolha." : "Relatório salvo sem dados pessoais.");
		}
	}
}

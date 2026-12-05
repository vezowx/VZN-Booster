using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Gaming;
using VznBooster.Core.Hardware;
using VznBooster.Core.Monitoring;
using VznBooster.Core.Privacy;
using VznBooster.Core.Settings;
using VznBooster.Desktop.Helpers;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class PerformanceViewModel : PageViewModel
{
	private const int MaxRows = 30;

	private readonly ISystemSampler _sampler = new WindowsSystemSampler();

	private readonly IProcessSampler _processes = new SystemProcessSampler();

	private readonly ProcessControlService _control;

	private readonly MemoryOptimizer _memoryOptimizer;

	private readonly PowerPlanService _powerPlans;

	private readonly IDiskActivitySource _disk = new WindowsDiskActivitySource();

	private readonly SemaphoreSlim _sensorGate = new SemaphoreSlim(1, 1);

	private readonly SamplingLoop _loop;

	private static readonly TimeSpan SensorsEvery = TimeSpan.FromSeconds(1);

	private static readonly TimeSpan DrivesEvery = TimeSpan.FromSeconds(10);

	private DateTime _lastSensorsUtc;

	private DateTime _lastDrivesUtc;

	private SensorSnapshot? _lastSensors;

	private IReadOnlyList<DriveSnapshot>? _lastDrives;

	private readonly Dictionary<int, string?> _paths = new Dictionary<int, string>();

	private readonly List<double> _cpuHistory = new List<double>();

	private readonly List<double> _gpuHistory = new List<double>();

	private readonly List<double> _ramHistory = new List<double>();

	private ISensorReader? _sensors;

	private CpuTimes? _lastTotal;

	private IReadOnlyList<CpuTimes> _lastCores = Array.Empty<CpuTimes>();

	private Dictionary<int, TimeSpan> _lastProcessCpu = new Dictionary<int, TimeSpan>();

	private DateTime _lastSampleUtc;

	private DateTime _lastProcessSampleUtc;

	private bool _sampling;

	private IReadOnlyList<ProcessSnapshot> _snapshot = Array.Empty<ProcessSnapshot>();

	private IReadOnlyDictionary<int, double> _cpuByPid = new Dictionary<int, double>();

	private string _cpuText = Loc.T("Home.Measuring");

	private string _frequencyText = string.Empty;

	private string _ramText = Loc.T("Home.Measuring");

	private string _ramDetail = string.Empty;

	private string _commitText = string.Empty;

	private string _selfText = string.Empty;

	private string _processInfo = string.Empty;

	private string _gpuText = Loc.T("Home.Measuring");

	private string _gpuNameText = "GPU";

	private string _gpuUsageText = "—";

	private string _temperatureText = Loc.T("Home.Measuring");

	private string _diskText = Loc.T("Home.Measuring");

	private IReadOnlyList<double>? _cpuHistoryValues;

	private IReadOnlyList<double>? _gpuHistoryValues;

	private IReadOnlyList<double>? _ramHistoryValues;

	private string _searchText = string.Empty;

	private bool _sortByCpu = true;

	private bool _optimizationBusy;

	private string _optimizationResult = string.Empty;

	public ObservableCollection<CoreRow> Cores { get; } = new ObservableCollection<CoreRow>();


	public ObservableCollection<ProcessRowData> Processes { get; } = new ObservableCollection<ProcessRowData>();


	public ObservableCollection<DriveRowData> Drives { get; } = new ObservableCollection<DriveRowData>();


	public AsyncRelayCommand OptimizeMemoryCommand { get; }

	public AsyncRelayCommand HighPerformanceCommand { get; }

	public AsyncRelayCommand RestorePowerPlanCommand { get; }

	public bool OptimizationBusy
	{
		get
		{
			return _optimizationBusy;
		}
		private set
		{
			if (SetProperty(ref _optimizationBusy, value, "OptimizationBusy"))
			{
				CommandManager.InvalidateRequerySuggested();
			}
		}
	}

	public string OptimizationResult
	{
		get
		{
			return _optimizationResult;
		}
		private set
		{
			if (SetProperty(ref _optimizationResult, value, "OptimizationResult"))
			{
				OnPropertyChanged("HasOptimizationResult");
			}
		}
	}

	public bool HasOptimizationResult => OptimizationResult.Length > 0;

	public string CpuText
	{
		get
		{
			return _cpuText;
		}
		private set
		{
			SetProperty(ref _cpuText, value, "CpuText");
		}
	}

	public string FrequencyText
	{
		get
		{
			return _frequencyText;
		}
		private set
		{
			SetProperty(ref _frequencyText, value, "FrequencyText");
		}
	}

	public string RamText
	{
		get
		{
			return _ramText;
		}
		private set
		{
			SetProperty(ref _ramText, value, "RamText");
		}
	}

	public string RamDetail
	{
		get
		{
			return _ramDetail;
		}
		private set
		{
			SetProperty(ref _ramDetail, value, "RamDetail");
		}
	}

	public string CommitText
	{
		get
		{
			return _commitText;
		}
		private set
		{
			SetProperty(ref _commitText, value, "CommitText");
		}
	}

	public string SelfText
	{
		get
		{
			return _selfText;
		}
		private set
		{
			SetProperty(ref _selfText, value, "SelfText");
		}
	}

	public string ProcessInfo
	{
		get
		{
			return _processInfo;
		}
		private set
		{
			SetProperty(ref _processInfo, value, "ProcessInfo");
		}
	}

	public string GpuText
	{
		get
		{
			return _gpuText;
		}
		private set
		{
			SetProperty(ref _gpuText, value, "GpuText");
		}
	}

	public string GpuNameText
	{
		get
		{
			return _gpuNameText;
		}
		private set
		{
			SetProperty(ref _gpuNameText, value, "GpuNameText");
		}
	}

	public string GpuUsageText
	{
		get
		{
			return _gpuUsageText;
		}
		private set
		{
			SetProperty(ref _gpuUsageText, value, "GpuUsageText");
		}
	}

	public string TemperatureText
	{
		get
		{
			return _temperatureText;
		}
		private set
		{
			SetProperty(ref _temperatureText, value, "TemperatureText");
		}
	}

	public string DiskText
	{
		get
		{
			return _diskText;
		}
		private set
		{
			SetProperty(ref _diskText, value, "DiskText");
		}
	}

	public IReadOnlyList<double>? CpuHistoryValues
	{
		get
		{
			return _cpuHistoryValues;
		}
		private set
		{
			SetProperty(ref _cpuHistoryValues, value, "CpuHistoryValues");
		}
	}

	public IReadOnlyList<double>? GpuHistoryValues
	{
		get
		{
			return _gpuHistoryValues;
		}
		private set
		{
			SetProperty(ref _gpuHistoryValues, value, "GpuHistoryValues");
		}
	}

	public IReadOnlyList<double>? RamHistoryValues
	{
		get
		{
			return _ramHistoryValues;
		}
		private set
		{
			SetProperty(ref _ramHistoryValues, value, "RamHistoryValues");
		}
	}

	public string SearchText
	{
		get
		{
			return _searchText;
		}
		set
		{
			if (SetProperty(ref _searchText, value, "SearchText"))
			{
				RenderProcesses();
			}
		}
	}

	public bool IsSortCpu
	{
		get
		{
			return _sortByCpu;
		}
		set
		{
			if (value && !_sortByCpu)
			{
				_sortByCpu = true;
				OnPropertyChanged("IsSortCpu");
				OnPropertyChanged("IsSortRam");
				RenderProcesses();
			}
		}
	}

	public bool IsSortRam
	{
		get
		{
			return !_sortByCpu;
		}
		set
		{
			if (value && _sortByCpu)
			{
				_sortByCpu = false;
				OnPropertyChanged("IsSortCpu");
				OnPropertyChanged("IsSortRam");
				RenderProcesses();
			}
		}
	}

	public PerformanceViewModel(AppServices services)
		: base("Performance", services)
	{
		_control = new ProcessControlService(new SystemProcessController(), services.Log, Environment.ProcessId);
		_memoryOptimizer = new MemoryOptimizer(_processes, _sampler, new WindowsWorkingSetTrimmer(), services.Log, Environment.ProcessId);
		_powerPlans = new PowerPlanService(services.Log);
		OptimizeMemoryCommand = new AsyncRelayCommand(OptimizeMemoryAsync, services.ReportError, () => !OptimizationBusy);
		HighPerformanceCommand = new AsyncRelayCommand(EnableHighPerformanceAsync, services.ReportError, () => !OptimizationBusy);
		RestorePowerPlanCommand = new AsyncRelayCommand(RestorePowerPlanAsync, services.ReportError, () => !OptimizationBusy && Guid.TryParse(base.Services.Settings.Current.PreviousPowerPlanGuid, out var _));
		_loop = CreateMonitorLoop(_ => SampleAsync());
	}

	public override void OnActivated()
	{
		_lastTotal = null;
		_lastCores = Array.Empty<CpuTimes>();
		_lastProcessCpu = new Dictionary<int, TimeSpan>();
		_cpuHistory.Clear();
		_gpuHistory.Clear();
		_ramHistory.Clear();
		CpuHistoryValues = null;
		GpuHistoryValues = null;
		RamHistoryValues = null;
		_lastSampleUtc = DateTime.UtcNow;
		_lastProcessSampleUtc = DateTime.MinValue;
		CpuText = Loc.T("Home.Measuring");
		RamText = Loc.T("Home.Measuring");
		Cores.Clear();
		_lastSensorsUtc = DateTime.MinValue;
		_lastDrivesUtc = DateTime.MinValue;
		_lastSensors = null;
		_lastDrives = null;
		_loop.Start();
	}

	public override void OnDeactivated()
	{
		_ = StopSamplingAsync();
	}

	/// <summary>Waits for the sample in flight before releasing the counters and the sensor driver it uses.</summary>
	private async Task StopSamplingAsync()
	{
		try
		{
			await _loop.StopAsync();
			if (_loop.IsRunning)
			{
				return; // The page was opened again while stopping.
			}
			_disk.Dispose();
			await DisposeSensorsAsync();
		}
		catch (Exception ex)
		{
			base.Services.ReportBackgroundError(ex);
		}
	}

	/// <summary>A one-off refresh, for example after a memory optimization. Errors go to the caller.</summary>
	private async Task TickAsync()
	{
		if (_sampling)
		{
			return;
		}
		await SampleAsync();
	}

	private async Task SampleAsync()
	{
		if (_sampling)
		{
			return;
		}
		_sampling = true;
		try
		{
			DateTime start = DateTime.UtcNow;
			// Processes, drives and LibreHardwareMonitor sensors cost far more than CPU and memory counters,
			// so they keep their own slower cadence even when the interval is 250 ms.
			bool sampleProcesses = start - _lastProcessSampleUtc >= TimeSpan.FromSeconds(2.0);
			bool sampleDrives = _lastDrives == null || start - _lastDrivesUtc >= DrivesEvery;
			bool sampleSensors = _lastSensors == null || start - _lastSensorsUtc >= SensorsEvery;
			(CpuTimes Total, IReadOnlyList<CpuTimes> Cores, IReadOnlyList<ProcessorFrequency> Freq, MemorySnapshot Mem, DiskActivitySnapshot Disk, IReadOnlyList<DriveSnapshot> Drives, IReadOnlyList<ProcessSnapshot> Procs) data = await Task.Run(() => (Total: _sampler.ReadCpuTimes(), Cores: _sampler.ReadPerCoreCpuTimes(), Freq: _sampler.ReadProcessorFrequencies(), Mem: _sampler.ReadMemory(), Disk: _disk.Read(), Drives: sampleDrives ? _sampler.ReadDrives() : null, Procs: sampleProcesses ? _processes.Sample() : null));
			if (data.Drives != null)
			{
				_lastDrives = data.Drives;
				_lastDrivesUtc = start;
			}
			if (sampleSensors)
			{
				_lastSensors = await ReadSensorsAsync();
				_lastSensorsUtc = start;
			}
			SensorSnapshot sensors = _lastSensors;
			DateTime dateTime = (_lastSampleUtc = DateTime.UtcNow);
			UpdateCpu(data.Total, data.Cores, data.Freq);
			UpdateMemory(data.Mem);
			UpdateDevices(sensors, data.Disk, _lastDrives ?? Array.Empty<DriveSnapshot>());
			IReadOnlyList<ProcessSnapshot> item = data.Procs;
			if (item != null)
			{
				TimeSpan elapsed = ((_lastProcessSampleUtc == DateTime.MinValue) ? TimeSpan.Zero : (dateTime - _lastProcessSampleUtc));
				IReadOnlyDictionary<int, double> cpuByPid = ProcessUsageCalculator.ComputeCpu(_lastProcessCpu, item, elapsed, Environment.ProcessorCount);
				_lastProcessCpu = item.Where((ProcessSnapshot p) => p.CpuTime.HasValue).ToDictionary((ProcessSnapshot p) => p.Pid, (ProcessSnapshot p) => p.CpuTime.Value);
				_snapshot = item;
				_cpuByPid = cpuByPid;
				_lastProcessSampleUtc = dateTime;
				UpdateSelf();
				RenderProcesses();
			}
		}
		finally
		{
			_sampling = false;
		}
	}

	private void UpdateCpu(CpuTimes? total, IReadOnlyList<CpuTimes> cores, IReadOnlyList<ProcessorFrequency>? freq)
	{
		if ((object)total == null)
		{
			CpuText = Loc.T("Home.Unavailable");
		}
		else
		{
			if ((object)_lastTotal != null)
			{
				double? num = CpuUsageCalculator.Calculate(_lastTotal, total);
				if (num.HasValue)
				{
					double valueOrDefault = num.GetValueOrDefault();
					CpuText = $"{valueOrDefault:0}%";
					_cpuHistory.Add(valueOrDefault);
					if (_cpuHistory.Count > 60)
					{
						_cpuHistory.RemoveAt(0);
					}
					CpuHistoryValues = _cpuHistory.ToArray();
				}
			}
			_lastTotal = total;
		}
		if (cores.Count == 0)
		{
			Cores.Clear();
		}
		else
		{
			if (Cores.Count != cores.Count)
			{
				Cores.Clear();
				for (int i = 0; i < cores.Count; i++)
				{
					Cores.Add(new CoreRow(Loc.T("Perf.Core", i)));
				}
			}
			for (int j = 0; j < cores.Count; j++)
			{
				Cores[j].Update((_lastCores.Count == cores.Count) ? CpuUsageCalculator.Calculate(_lastCores[j], cores[j]) : null);
			}
			_lastCores = cores;
		}
		FrequencyText = ((freq != null && freq.Count > 0) ? Loc.T("Perf.Freq", freq.Average((ProcessorFrequency f) => f.CurrentMhz), freq.Max((ProcessorFrequency f) => f.MaxMhz)) : Loc.T("Perf.FreqNone"));
	}

	private void UpdateMemory(MemorySnapshot? mem)
	{
		if ((object)mem == null)
		{
			RamText = Loc.T("Home.Unavailable");
			RamDetail = string.Empty;
			CommitText = string.Empty;
			return;
		}
		RamText = $"{mem.UsedPercent:0}%";
		_ramHistory.Add(Math.Clamp(mem.UsedPercent, 0.0, 100.0));
		if (_ramHistory.Count > 60)
		{
			_ramHistory.RemoveAt(0);
		}
		RamHistoryValues = _ramHistory.ToArray();
		RamDetail = Loc.T("Perf.RamDetail", ByteFormatter.Format(mem.UsedBytes), ByteFormatter.Format(mem.AvailableBytes), ByteFormatter.Format(mem.TotalBytes));
		long? commitUsedBytes = mem.CommitUsedBytes;
		string commitText;
		if (commitUsedBytes.HasValue)
		{
			long valueOrDefault = commitUsedBytes.GetValueOrDefault();
			commitUsedBytes = mem.CommitLimitBytes;
			if (commitUsedBytes.HasValue)
			{
				long valueOrDefault2 = commitUsedBytes.GetValueOrDefault();
				commitText = Loc.T("Perf.Commit", ByteFormatter.Format(valueOrDefault), ByteFormatter.Format(valueOrDefault2));
				goto IL_0153;
			}
		}
		commitText = Loc.T("Perf.CommitNone");
		goto IL_0153;
		IL_0153:
		CommitText = commitText;
	}

	private void UpdateDevices(SensorSnapshot sensors, DiskActivitySnapshot? disk, IReadOnlyList<DriveSnapshot> drives)
	{
		GpuText = ((sensors.Gpus.Count == 0) ? (Loc.T("Perf.SensorsNone") + (base.Services.Elevation.IsElevated ? "." : (" " + Loc.T("Perf.SensorsHint")))) : string.Join("\n", sensors.Gpus.Select(delegate(GpuSensorSnapshot g)
		{
			double? loadPercent = g.LoadPercent;
			object obj;
			if (loadPercent.HasValue)
			{
				double valueOrDefault4 = loadPercent.GetValueOrDefault();
				obj = $"{valueOrDefault4:0}%";
			}
			else
			{
				obj = "—";
			}
			string value = (string)obj;
			loadPercent = g.CoreClockMhz;
			object obj2;
			if (loadPercent.HasValue)
			{
				double valueOrDefault5 = loadPercent.GetValueOrDefault();
				obj2 = $"{valueOrDefault5:0} MHz";
			}
			else
			{
				obj2 = "—";
			}
			string value2 = (string)obj2;
			loadPercent = g.MemoryUsedMb;
			object obj3;
			if (loadPercent.HasValue)
			{
				double valueOrDefault6 = loadPercent.GetValueOrDefault();
				loadPercent = g.MemoryTotalMb;
				if (loadPercent.HasValue)
				{
					double valueOrDefault7 = loadPercent.GetValueOrDefault();
					obj3 = $"{valueOrDefault6:0} / {valueOrDefault7:0} MB";
				}
				else
				{
					obj3 = $"{valueOrDefault6:0} MB";
				}
			}
			else
			{
				obj3 = "—";
			}
			string value3 = (string)obj3;
			loadPercent = g.PowerW;
			object obj4;
			if (loadPercent.HasValue)
			{
				double valueOrDefault8 = loadPercent.GetValueOrDefault();
				obj4 = $" • {valueOrDefault8:0} W";
			}
			else
			{
				obj4 = string.Empty;
			}
			string value4 = (string)obj4;
			return $"{g.Name}: {value} • {value2} • VRAM {value3}{value4}";
		})));
		GpuSensorSnapshot gpuSensorSnapshot = sensors.Gpus.FirstOrDefault((GpuSensorSnapshot g) => g.LoadPercent.HasValue) ?? sensors.Gpus.FirstOrDefault();
		GpuNameText = gpuSensorSnapshot?.Name ?? "GPU";
		double? num = gpuSensorSnapshot?.LoadPercent;
		object gpuUsageText;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			gpuUsageText = $"{valueOrDefault:0}%";
		}
		else
		{
			gpuUsageText = "—";
		}
		GpuUsageText = (string)gpuUsageText;
		num = gpuSensorSnapshot?.LoadPercent;
		if (num.HasValue)
		{
			double valueOrDefault2 = num.GetValueOrDefault();
			_gpuHistory.Add(Math.Clamp(valueOrDefault2, 0.0, 100.0));
			if (_gpuHistory.Count > 60)
			{
				_gpuHistory.RemoveAt(0);
			}
			GpuHistoryValues = _gpuHistory.ToArray();
		}
		List<string> list = new List<string>();
		num = sensors.CpuTempC;
		if (num.HasValue)
		{
			double valueOrDefault3 = num.GetValueOrDefault();
			list.Add($"CPU: {valueOrDefault3:0} °C");
		}
		list.AddRange(from g in sensors.Gpus
			where g.TempC.HasValue
			select $"GPU {g.Name}: {g.TempC:0} °C");
		list.AddRange(from s in sensors.Storage
			where s.TempC.HasValue
			select Loc.T("Perf.TempDisk", s.Name, s.TempC));
		TemperatureText = ((list.Count == 0) ? (Loc.T("Perf.TempsNone") + (base.Services.Elevation.IsElevated ? (" " + Loc.T("Perf.TempsHw")) : (" " + Loc.T("Perf.TempsHint")))) : string.Join("\n", list));
		DiskText = (((object)disk == null) ? Loc.T("Perf.DiskNone") : Loc.T("Perf.DiskText", disk.BusyPercent, ByteFormatter.Format((long)disk.ReadBytesPerSecond), ByteFormatter.Format((long)disk.WriteBytesPerSecond)));
		Drives.Clear();
		foreach (DriveSnapshot drife in drives)
		{
			long bytes = Math.Max(0L, drife.TotalBytes - drife.FreeBytes);
			Drives.Add(new DriveRowData(drife.Name, Loc.T("Perf.DriveUsed", ByteFormatter.Format(bytes), ByteFormatter.Format(drife.TotalBytes)), Loc.T("Perf.DriveFree", ByteFormatter.Format(drife.FreeBytes), drife.FreePercent), drife.UsedPercent));
		}
	}

	private async Task<SensorSnapshot> ReadSensorsAsync()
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
				return _sensors.Read();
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

	private void UpdateSelf()
	{
		ProcessSnapshot processSnapshot = _snapshot.FirstOrDefault((ProcessSnapshot p) => p.Pid == Environment.ProcessId);
		if ((object)processSnapshot == null)
		{
			SelfText = string.Empty;
			return;
		}
		SelfText = (_cpuByPid.TryGetValue(processSnapshot.Pid, out var value) ? Loc.T("Perf.Self", value, ByteFormatter.Format(processSnapshot.WorkingSetBytes)) : Loc.T("Perf.SelfNoCpu", ByteFormatter.Format(processSnapshot.WorkingSetBytes)));
	}

	private void RenderProcesses()
	{
		string term = SearchText.Trim();
		IEnumerable<ProcessSnapshot> source = _snapshot.Where((ProcessSnapshot p) => term.Length == 0 || p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || p.Pid.ToString().Contains(term, StringComparison.Ordinal));
		double value3;
		IOrderedEnumerable<ProcessSnapshot> source2 = (_sortByCpu ? (from p in source
			orderby (!_cpuByPid.TryGetValue(p.Pid, out value3)) ? (-1.0) : value3 descending, p.WorkingSetBytes descending
			select p) : source.OrderByDescending((ProcessSnapshot p) => p.WorkingSetBytes));
		Processes.Clear();
		foreach (ProcessSnapshot p2 in source2.Take(30))
		{
			if (!_paths.TryGetValue(p2.Pid, out string value))
			{
				value = ProcessPathResolver.TryGetPath(p2.Pid);
				_paths[p2.Pid] = value;
			}
			ICommand closeCommand = ((ProcessControlService.ProtectionReason(p2, Environment.ProcessId) == null) ? new AsyncRelayCommand(() => CloseProcessAsync(p2.Pid, p2.Name), base.Services.ReportError) : null);
			Processes.Add(new ProcessRowData(p2.Pid, p2.Name, KindText(ProcessClassifier.Classify(p2)), _cpuByPid.TryGetValue(p2.Pid, out var value2) ? $"{value2:0.0}%" : "—", ByteFormatter.Format(p2.WorkingSetBytes), (value == null) ? Loc.T("Home.Unavailable") : base.Services.Privacy.Display(SensitiveCategory.FilePath, value), closeCommand));
		}
		ProcessInfo = Loc.T("Perf.ProcInfo", _snapshot.Count, Processes.Count);
	}

	private async Task CloseProcessAsync(int pid, string name)
	{
		ConfirmRequest arg = new ConfirmRequest(Loc.T("Perf.Close.Title"), Loc.T("Perf.Close.Heading", name, pid), new string[4]
		{
			Loc.T("Perf.Close.L1"),
			Loc.T("Perf.Close.L2"),
			Loc.T("Perf.Close.L3"),
			Loc.T("Perf.Close.L4")
		}, Loc.T("Perf.Close.Confirm"));
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus(Loc.T("Perf.Close.Nothing"));
			return;
		}
		ProcessActionResult processActionResult = await _control.CloseAsync(pid, userConfirmed: true);
		base.Services.SetStatus(processActionResult.Message);
		if (processActionResult.Kind == ProcessActionKind.StillRunning)
		{
			ConfirmRequest arg2 = new ConfirmRequest(Loc.T("Perf.Force.Title"), Loc.T("Perf.Force.Heading", name), new string[3]
			{
				processActionResult.Message,
				Loc.T("Perf.Force.L2"),
				Loc.T("Perf.Force.L3")
			}, Loc.T("Perf.Force.Confirm"), Loc.T("Perf.Force.Ack"));
			if (!base.Services.Confirm(arg2))
			{
				base.Services.SetStatus(Loc.T("Perf.Force.Cancelled"));
				return;
			}
			ProcessActionResult processActionResult2 = await _control.CloseAsync(pid, userConfirmed: true, force: true);
			base.Services.SetStatus(processActionResult2.Message);
		}
	}

	private async Task OptimizeMemoryAsync()
	{
		if (!base.Services.Confirm(new ConfirmRequest(Loc.T("Perf.OptimizeRam"), Loc.T("Perf.Ram.Heading"), new string[4]
		{
			Loc.T("Perf.Ram.L1"),
			Loc.T("Perf.Ram.L2"),
			Loc.T("Perf.Ram.L3"),
			Loc.T("Perf.Ram.L4")
		}, Loc.T("Perf.Ram.Confirm"))))
		{
			return;
		}
		OptimizationBusy = true;
		base.Services.SetStatus(Loc.T("Perf.Ram.Busy"));
		try
		{
			MemoryOptimizationResult memoryOptimizationResult = await Task.Run(() => _memoryOptimizer.OptimizeAsync(userConfirmed: true));
			long? availableDeltaBytes = memoryOptimizationResult.AvailableDeltaBytes;
			string text = ((!availableDeltaBytes.HasValue) ? Loc.T("Perf.Ram.NoDelta") : ((availableDeltaBytes > 0) ? Loc.T("Perf.Ram.Up", ByteFormatter.Format(availableDeltaBytes.Value)) : ((availableDeltaBytes < 0) ? Loc.T("Perf.Ram.Down", ByteFormatter.Format(-availableDeltaBytes.Value)) : Loc.T("Perf.Ram.Same"))));
			OptimizationResult = Loc.T("Perf.Ram.Result", memoryOptimizationResult.TrimmedProcesses, memoryOptimizationResult.SkippedProcesses, text);
			await TickAsync();
			base.Services.SetStatus(Loc.T("Perf.Ram.Done"));
		}
		finally
		{
			OptimizationBusy = false;
		}
	}

	private async Task EnableHighPerformanceAsync()
	{
		if (!base.Services.Confirm(new ConfirmRequest(Loc.T("Perf.HighPerf"), Loc.T("Perf.Hp.Heading"), new string[3]
		{
			Loc.T("Perf.Hp.L1"),
			Loc.T("Perf.Hp.L2"),
			Loc.T("Perf.Hp.L3")
		}, Loc.T("Perf.Hp.Confirm"))))
		{
			return;
		}
		OptimizationBusy = true;
		try
		{
			PowerPlanResult result = await _powerPlans.EnableHighPerformanceAsync();
			OptimizationResult = result.Message;
			if (result.Success && result.Changed)
			{
				base.Services.Settings.Update((AppSettings s) => s with
				{
					PreviousPowerPlanGuid = result.PreviousSchemeGuid
				});
			}
			CommandManager.InvalidateRequerySuggested();
			base.Services.SetStatus(result.Message);
		}
		finally
		{
			OptimizationBusy = false;
		}
	}

	private async Task RestorePowerPlanAsync()
	{
		string previousPowerPlanGuid = base.Services.Settings.Current.PreviousPowerPlanGuid;
		if (!base.Services.Confirm(new ConfirmRequest(Loc.T("Perf.RestorePlan"), Loc.T("Perf.Rp.Heading"), new string[2]
		{
			Loc.T("Perf.Rp.L1"),
			Loc.T("Perf.Rp.L2", previousPowerPlanGuid ?? Loc.T("Home.Unavailable"))
		}, Loc.T("Perf.Rp.Confirm"))))
		{
			return;
		}
		OptimizationBusy = true;
		try
		{
			PowerPlanResult powerPlanResult = await _powerPlans.RestoreAsync(previousPowerPlanGuid);
			OptimizationResult = powerPlanResult.Message;
			if (powerPlanResult.Success)
			{
				base.Services.Settings.Update((AppSettings s) => s with
				{
					PreviousPowerPlanGuid = null
				});
				CommandManager.InvalidateRequerySuggested();
			}
			base.Services.SetStatus(powerPlanResult.Message);
		}
		finally
		{
			OptimizationBusy = false;
		}
	}

	private static string KindText(ProcessKind k)
	{
		return k switch
		{
			ProcessKind.System => Loc.T("Perf.Kind.System"), 
			ProcessKind.Service => Loc.T("Perf.Kind.Service"), 
			ProcessKind.Application => Loc.T("Perf.Kind.App"), 
			_ => Loc.T("Perf.Kind.Background"), 
		};
	}
}

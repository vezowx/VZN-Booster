using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Logging;
using VznBooster.Core.Monitoring;
using VznBooster.Core.Networking;
using VznBooster.Core.Privacy;
using VznBooster.Core.Recommendations;
using VznBooster.Desktop.Helpers;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class HomeViewModel : PageViewModel
{
	private const int HistoryLength = 60;

	private readonly ISystemSampler _sampler = new WindowsSystemSampler();

	private readonly PingTestService _ping = new PingTestService(new IcmpPingProbe());

	private readonly SamplingLoop _loop;

	private readonly List<double> _cpuHistory = new List<double>();

	private readonly List<double> _ramHistory = new List<double>();

	private CpuTimes? _lastCpu;

	private double? _lastCpuPercent;

	private MemorySnapshot? _lastMemory;

	private IReadOnlyList<DriveSnapshot> _drives = Array.Empty<DriveSnapshot>();

	private string? _gateway;

	private DateTime _lastDrivesUtc;

	private DateTime _lastRecommendationsUtc;

	private static readonly TimeSpan DrivesEvery = TimeSpan.FromSeconds(30);

	private static readonly TimeSpan RecommendationsEvery = TimeSpan.FromSeconds(10);

	private string _cpuText = Loc.T("Home.Measuring");

	private string _ramText = Loc.T("Home.Measuring");

	private string _ramDetail = string.Empty;

	private IReadOnlyList<double> _cpuValues = Array.Empty<double>();

	private IReadOnlyList<double> _ramValues = Array.Empty<double>();

	private string _uptimeText = string.Empty;

	private string _connectionText = Loc.T("Home.Checking");

	private string _latencyText = Loc.T("Home.LatencyNone");

	private bool _hasLatency;

	private bool _isMeasuring;

	private string _cleanerText = Loc.T("Home.CleanerNone");

	private bool _hasNoActions = true;

	public SensitiveField ComputerName { get; }

	public SensitiveField UserName { get; }

	public string OsText { get; }

	public ObservableCollection<DriveRow> Drives { get; } = new ObservableCollection<DriveRow>();


	public ObservableCollection<RecommendationRow> Recommendations { get; } = new ObservableCollection<RecommendationRow>();


	public ObservableCollection<ActionRow> RecentActions { get; } = new ObservableCollection<ActionRow>();


	public AsyncRelayCommand MeasureLatencyCommand { get; }

	public RelayCommand GoNetworkCommand { get; }

	public RelayCommand GoCleanerCommand { get; }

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

	public IReadOnlyList<double> CpuValues
	{
		get
		{
			return _cpuValues;
		}
		private set
		{
			SetProperty(ref _cpuValues, value, "CpuValues");
		}
	}

	public IReadOnlyList<double> RamValues
	{
		get
		{
			return _ramValues;
		}
		private set
		{
			SetProperty(ref _ramValues, value, "RamValues");
		}
	}

	public string UptimeText
	{
		get
		{
			return _uptimeText;
		}
		private set
		{
			SetProperty(ref _uptimeText, value, "UptimeText");
		}
	}

	public string ConnectionText
	{
		get
		{
			return _connectionText;
		}
		private set
		{
			SetProperty(ref _connectionText, value, "ConnectionText");
		}
	}

	public string LatencyText
	{
		get
		{
			return _latencyText;
		}
		private set
		{
			SetProperty(ref _latencyText, value, "LatencyText");
		}
	}

	public bool IsMeasuring
	{
		get
		{
			return _isMeasuring;
		}
		private set
		{
			SetProperty(ref _isMeasuring, value, "IsMeasuring");
		}
	}

	public string CleanerText
	{
		get
		{
			return _cleanerText;
		}
		private set
		{
			SetProperty(ref _cleanerText, value, "CleanerText");
		}
	}

	public bool HasNoActions
	{
		get
		{
			return _hasNoActions;
		}
		private set
		{
			SetProperty(ref _hasNoActions, value, "HasNoActions");
		}
	}

	public bool HasNoDrives => Drives.Count == 0;

	public bool HasRecommendations => Recommendations.Count > 0;

	public bool HasNoRecommendations => Recommendations.Count == 0;

	public HomeViewModel(AppServices services) : base("Home", services)
	{
		AppServices services2 = services;
		HomeViewModel homeViewModel = this;
		ComputerName = new SensitiveField(services2.Privacy, SensitiveCategory.ComputerName, () => Environment.MachineName);
		UserName = new SensitiveField(services2.Privacy, SensitiveCategory.UserName, () => Environment.UserName);
		int build = Environment.OSVersion.Version.Build;
		OsText = $"Windows {((build >= 22000) ? "11" : "10")} (build {build})";
		UptimeText = FormatUptime();
		_loop = CreateMonitorLoop(_ =>
		{
			homeViewModel.OnTick();
			return Task.CompletedTask;
		});
		MeasureLatencyCommand = new AsyncRelayCommand(MeasureLatencyAsync, services2.ReportError, () => homeViewModel._gateway != null);
		GoNetworkCommand = new RelayCommand(delegate
		{
			services2.Navigate("Network");
		});
		GoCleanerCommand = new RelayCommand(delegate
		{
			services2.Navigate("Cleaner");
		});
		Loc.LanguageChanged += delegate
		{
			if (!homeViewModel._hasLatency)
			{
				homeViewModel.LatencyText = Loc.T("Home.LatencyNone");
			}
		};
	}

	public override void OnActivated()
	{
		_cpuHistory.Clear();
		_ramHistory.Clear();
		_lastCpu = null;
		_lastDrivesUtc = DateTime.UtcNow;
		_lastRecommendationsUtc = DateTime.UtcNow;
		CpuValues = Array.Empty<double>();
		RamValues = Array.Empty<double>();
		CpuText = Loc.T("Home.Measuring");
		RamText = Loc.T("Home.Measuring");
		UptimeText = FormatUptime();
		UpdateCleanerText();
		_loop.Start();
		_ = SafeAsync(RefreshDrivesAsync);
		_ = SafeAsync(RefreshNetworkAsync);
		_ = SafeAsync(RefreshActionsAsync);
	}

	public override void OnDeactivated()
	{
		_ = _loop.StopAsync();
	}

	private void OnTick()
	{
		CpuTimes cpuTimes = _sampler.ReadCpuTimes();
		if ((object)cpuTimes == null)
		{
			CpuText = Loc.T("Home.Unavailable");
		}
		else
		{
			double? num = null;
			if ((object)_lastCpu != null)
			{
				num = CpuUsageCalculator.Calculate(_lastCpu, cpuTimes);
			}
			_lastCpu = cpuTimes;
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				_lastCpuPercent = valueOrDefault;
				Push(_cpuHistory, valueOrDefault);
				CpuValues = _cpuHistory.ToArray();
				CpuText = $"{valueOrDefault:0}%";
			}
		}
		MemorySnapshot memorySnapshot = (_lastMemory = _sampler.ReadMemory());
		if ((object)memorySnapshot == null)
		{
			RamText = Loc.T("Home.Unavailable");
			RamDetail = string.Empty;
		}
		else
		{
			Push(_ramHistory, memorySnapshot.UsedPercent);
			RamValues = _ramHistory.ToArray();
			RamText = $"{memorySnapshot.UsedPercent:0}%";
			RamDetail = Loc.T("Home.RamDetail", ByteFormatter.Format(memorySnapshot.UsedBytes), ByteFormatter.Format(memorySnapshot.TotalBytes));
		}
		DateTime now = DateTime.UtcNow;
		if (now - _lastDrivesUtc >= DrivesEvery)
		{
			_lastDrivesUtc = now;
			_ = SafeAsync(RefreshDrivesAsync);
		}
		if (now - _lastRecommendationsUtc >= RecommendationsEvery)
		{
			_lastRecommendationsUtc = now;
			RebuildRecommendations();
		}
	}

	private static void Push(List<double> list, double value)
	{
		list.Add(value);
		if (list.Count > 60)
		{
			list.RemoveAt(0);
		}
	}

	private async Task RefreshDrivesAsync()
	{
		IReadOnlyList<DriveSnapshot> readOnlyList = (_drives = await Task.Run(() => _sampler.ReadDrives()));
		Drives.Clear();
		foreach (DriveSnapshot item in readOnlyList)
		{
			Drives.Add(new DriveRow(item.Name, item.UsedPercent, Loc.T("Home.DriveFree", ByteFormatter.Format(item.FreeBytes), ByteFormatter.Format(item.TotalBytes))));
		}
		OnPropertyChanged("HasNoDrives");
		RebuildRecommendations();
	}

	private async Task RefreshNetworkAsync()
	{
		NetworkAdapterInfo networkAdapterInfo = (await Task.Run(() => NetworkAdapterReader.ReadAll())).FirstOrDefault((NetworkAdapterInfo a) => a.Status == "Up" && a.Gateways.Any((string g) => g.Contains('.')));
		if ((object)networkAdapterInfo == null)
		{
			_gateway = null;
			ConnectionText = Loc.T("Home.NoGateway");
		}
		else
		{
			_gateway = networkAdapterInfo.Gateways.First((string g) => g.Contains('.'));
			string type = networkAdapterInfo.Type;
			string text = ((type == "Ethernet") ? "Ethernet" : ((!(type == "Wireless80211")) ? networkAdapterInfo.Type : "Wi-Fi"));
			string text2 = text;
			ConnectionText = Loc.T("Home.ConnectedVia", text2);
		}
		CommandManager.InvalidateRequerySuggested();
	}

	private async Task MeasureLatencyAsync()
	{
		string gateway = _gateway;
		if (gateway == null)
		{
			return;
		}
		IsMeasuring = true;
		try
		{
			PingTestResult pingTestResult = await _ping.RunAsync(gateway, 5, TimeSpan.FromMilliseconds(200.0), TimeSpan.FromSeconds(2.0));
			LatencyText = ((pingTestResult.Kind == MeasurementKind.Measured) ? Loc.T("Home.LatencyOk", pingTestResult.Stats.AvgMs, pingTestResult.Stats.Received, pingTestResult.Stats.Sent, pingTestResult.Stats.LossPercent, DateTime.Now) : Loc.T("Home.LatencyFail", pingTestResult.Stats.Sent));
			_hasLatency = true;
		}
		finally
		{
			IsMeasuring = false;
		}
	}

	private async Task RefreshActionsAsync()
	{
		IReadOnlyList<OperationLogEntry> source = await base.Services.Log.ReadAllAsync();
		RecentActions.Clear();
		foreach (OperationLogEntry item in source.OrderByDescending((OperationLogEntry x) => x.TimestampUtc).Take(5))
		{
			RecentActions.Add(new ActionRow(item.TimestampUtc.ToLocalTime().ToString("dd/MM HH:mm"), item.Operation, ResultText(item.Result)));
		}
		HasNoActions = RecentActions.Count == 0;
	}

	private void UpdateCleanerText()
	{
		long? lastCleanerEstimateBytes = base.Services.LastCleanerEstimateBytes;
		string cleanerText;
		if (lastCleanerEstimateBytes.HasValue)
		{
			long valueOrDefault = lastCleanerEstimateBytes.GetValueOrDefault();
			cleanerText = Loc.T("Home.CleanerEstimate", ByteFormatter.Format(valueOrDefault));
		}
		else
		{
			cleanerText = Loc.T("Home.CleanerNone");
		}
		CleanerText = cleanerText;
	}

	private void RebuildRecommendations()
	{
		UpdateCleanerText();
		IReadOnlyList<Recommendation> readOnlyList = RecommendationEngine.Evaluate(new SystemSnapshot(_lastCpuPercent, _lastMemory, _drives), base.Services.LastCleanerEstimateBytes);
		Recommendations.Clear();
		foreach (Recommendation item in readOnlyList)
		{
			string target = item.TargetSection;
			ICommand goCommand = ((target != null) ? new RelayCommand(delegate
			{
				base.Services.Navigate(target);
			}) : null);
			Recommendations.Add(new RecommendationRow(item.Title, item.Evidence, item.Action, item.ExpectedBenefit, item.Risk, item.NeedsAdmin ? Loc.T("Home.NeedsAdmin") : Loc.T("Home.NoAdmin"), item.TargetSection, goCommand));
		}
		OnPropertyChanged("HasRecommendations");
		OnPropertyChanged("HasNoRecommendations");
	}

	private static string ResultText(OperationResult r)
	{
		return r switch
		{
			OperationResult.Success => Loc.T("Home.Result.Success"), 
			OperationResult.Failed => Loc.T("Home.Result.Failed"), 
			OperationResult.Cancelled => Loc.T("Home.Result.Cancelled"), 
			_ => Loc.T("Home.Result.Refused"), 
		};
	}

	private static string FormatUptime()
	{
		TimeSpan timeSpan = TimeSpan.FromMilliseconds(Environment.TickCount64);
		if (timeSpan.TotalDays >= 1.0)
		{
			return $"{(int)timeSpan.TotalDays} d {timeSpan.Hours} h {timeSpan.Minutes} min";
		}
		return $"{timeSpan.Hours} h {timeSpan.Minutes} min";
	}

	private async Task SafeAsync(Func<Task> work)
	{
		try
		{
			await work();
		}
		catch (Exception obj)
		{
			base.Services.ReportError(obj);
		}
	}
}

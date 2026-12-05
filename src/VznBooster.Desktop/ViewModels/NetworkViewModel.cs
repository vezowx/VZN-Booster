using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using VznBooster.Core.Networking;
using VznBooster.Core.Privacy;
using VznBooster.Desktop.Helpers;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class NetworkViewModel : PageViewModel
{
	private const string GatewayLabel = "default gateway";

	private readonly PingTestService _ping = new PingTestService(new IcmpPingProbe());

	private readonly TrafficMonitor _traffic = new TrafficMonitor(new WindowsTrafficSource());

	private readonly DispatcherTimer _trafficTimer;

	private readonly WebPublicIpLookup _publicIpLookup = new WebPublicIpLookup();

	private readonly InternetSpeedService _speed = new InternetSpeedService();

	private IReadOnlyList<NetworkAdapterInfo> _raw = Array.Empty<NetworkAdapterInfo>();

	private CancellationTokenSource? _cts;

	private CancellationTokenSource? _speedCts;

	private string? _gatewayAddress;

	private PublicIpInfo? _publicIp;

	private bool _targetIsGateway;

	private bool _isBusy;

	private bool _isSpeedBusy;

	private bool _trafficSampling;

	private string _target = "1.1.1.1";

	private string _samplesText = "10";

	private string? _adaptersInfo;

	private string? _resultText;

	private string? _trafficText;

	private string? _publicIpInfoText;

	private string? _speedStatusText;

	private string? _speedResultText;

	private double _speedProgressValue;

	public DnsViewModel Dns { get; }

	public GamingViewModel Gaming { get; }

	public ConnectivityViewModel Connectivity { get; }

	public SensitiveField IpField { get; }

	public SensitiveField GatewayField { get; }

	public SensitiveField MacField { get; }

	public SensitiveField PublicIpField { get; }

	public ObservableCollection<AdapterRow> Adapters { get; } = new ObservableCollection<AdapterRow>();


	public ObservableCollection<string> History { get; } = new ObservableCollection<string>();


	public AsyncRelayCommand RefreshCommand { get; }

	public AsyncRelayCommand RunPingCommand { get; }

	public AsyncRelayCommand CheckPublicIpCommand { get; }

	public AsyncRelayCommand RunSpeedTestCommand { get; }

	public RelayCommand CancelSpeedCommand { get; }

	public RelayCommand CancelCommand { get; }

	public RelayCommand UseGatewayCommand { get; }

	public bool IsBusy
	{
		get
		{
			return _isBusy;
		}
		private set
		{
			SetProperty(ref _isBusy, value, "IsBusy");
		}
	}

	public string Target
	{
		get
		{
			return _target;
		}
		set
		{
			if (SetProperty(ref _target, value, "Target"))
			{
				_targetIsGateway = false;
			}
		}
	}

	public string AdaptersInfo
	{
		get
		{
			return _adaptersInfo ?? Loc.T("Net.LoadingAdapters");
		}
		private set
		{
			SetProperty(ref _adaptersInfo, value, "AdaptersInfo");
		}
	}

	public string ResultText
	{
		get
		{
			return _resultText ?? Loc.T("Net.NoTest");
		}
		private set
		{
			SetProperty(ref _resultText, value, "ResultText");
		}
	}

	public string TrafficText
	{
		get
		{
			return _trafficText ?? Loc.T("Net.TrafficWait");
		}
		private set
		{
			SetProperty(ref _trafficText, value, "TrafficText");
		}
	}

	public string PublicIpInfoText
	{
		get
		{
			return _publicIpInfoText ?? Loc.T("Net.PublicIpNotChecked");
		}
		private set
		{
			SetProperty(ref _publicIpInfoText, value, "PublicIpInfoText");
		}
	}

	public string SpeedStatusText
	{
		get
		{
			return _speedStatusText ?? Loc.T("Net.SpeedIdle");
		}
		private set
		{
			SetProperty(ref _speedStatusText, value, "SpeedStatusText");
		}
	}

	public string SpeedResultText
	{
		get
		{
			return _speedResultText ?? Loc.T("Net.SpeedNone");
		}
		private set
		{
			SetProperty(ref _speedResultText, value, "SpeedResultText");
		}
	}

	public double SpeedProgressValue
	{
		get
		{
			return _speedProgressValue;
		}
		private set
		{
			SetProperty(ref _speedProgressValue, value, "SpeedProgressValue");
		}
	}

	public bool IsSpeedBusy
	{
		get
		{
			return _isSpeedBusy;
		}
		private set
		{
			if (SetProperty(ref _isSpeedBusy, value, "IsSpeedBusy"))
			{
				CommandManager.InvalidateRequerySuggested();
			}
		}
	}

	public string SamplesText
	{
		get
		{
			return _samplesText;
		}
		set
		{
			SetProperty(ref _samplesText, value, "SamplesText");
		}
	}

	public NetworkViewModel(AppServices services)
		: base("Network", services)
	{
		IpField = new SensitiveField(services.Privacy, SensitiveCategory.IpAddress, () => (string?)null);
		GatewayField = new SensitiveField(services.Privacy, SensitiveCategory.Gateway, () => (string?)null);
		MacField = new SensitiveField(services.Privacy, SensitiveCategory.MacAddress, () => (string?)null);
		PublicIpField = new SensitiveField(services.Privacy, SensitiveCategory.PublicIp, () => _publicIp?.Ip);
		services.Privacy.Changed += RebuildRows;
		RefreshCommand = new AsyncRelayCommand(RefreshAsync, services.ReportError);
		RunPingCommand = new AsyncRelayCommand(RunPingAsync, services.ReportError);
		CheckPublicIpCommand = new AsyncRelayCommand(CheckPublicIpAsync, services.ReportError);
		RunSpeedTestCommand = new AsyncRelayCommand(RunSpeedTestAsync, services.ReportError, () => !IsSpeedBusy);
		CancelSpeedCommand = new RelayCommand(delegate
		{
			_speedCts?.Cancel();
		}, () => IsSpeedBusy);
		CancelCommand = new RelayCommand(delegate
		{
			_cts?.Cancel();
		}, () => IsBusy);
		UseGatewayCommand = new RelayCommand(UseGateway, () => !IsBusy);
		Dns = new DnsViewModel(services);
		Gaming = new GamingViewModel(services);
		Connectivity = new ConnectivityViewModel(services);
		_trafficTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(2.0)
		};
		_trafficTimer.Tick += TrafficTimer_Tick;
	}

	public override void OnActivated()
	{
		RefreshCommand.Execute(null);
		Dns.RefreshCommand.Execute(null);
		UpdateTraffic();
		_trafficTimer.Start();
	}

	public override void OnDeactivated()
	{
		_trafficTimer.Stop();
		_speedCts?.Cancel();
	}

	private void OnLanguageChanged()
	{
		string[] array = new string[6] { "AdaptersInfo", "ResultText", "TrafficText", "PublicIpInfoText", "SpeedStatusText", "SpeedResultText" };
		foreach (string name in array)
		{
			OnPropertyChanged(name);
		}
		if (_raw.Count > 0)
		{
			RebuildRows();
		}
	}

	private async Task RunSpeedTestAsync()
	{
		using CancellationTokenSource cts = new CancellationTokenSource();
		_speedCts = cts;
		IsSpeedBusy = true;
		SpeedProgressValue = 0.0;
		SpeedResultText = Loc.T("Net.SpeedRunning");
		SpeedStatusText = Loc.T("Net.SpeedPreparing");
		base.Services.SetStatus(Loc.T("Net.SpeedMeasuring"));
		Progress<SpeedTestProgress> progress = new Progress<SpeedTestProgress>(delegate(SpeedTestProgress p)
		{
			SpeedProgressValue = ((p.TotalBytes > 0) ? Math.Clamp((double)p.BytesTransferred * 100.0 / (double)p.TotalBytes, 0.0, 100.0) : 0.0);
			double? megabitsPerSecond = p.MegabitsPerSecond;
			string speedStatusText;
			if (megabitsPerSecond.HasValue)
			{
				double valueOrDefault = megabitsPerSecond.GetValueOrDefault();
				speedStatusText = Loc.T("Net.SpeedProgress", p.Phase, valueOrDefault, (double)p.BytesTransferred / 1000000.0, (double)p.TotalBytes / 1000000.0);
			}
			else
			{
				speedStatusText = Loc.T("Net.SpeedTransferring", p.Phase, (double)p.TotalBytes / 1000000.0);
			}
			SpeedStatusText = speedStatusText;
		});
		try
		{
			InternetSpeedResult internetSpeedResult = await _speed.RunAsync(progress, cts.Token);
			SpeedResultText = Loc.T("Net.SpeedResult", internetSpeedResult.StartedUtc.ToLocalTime(), internetSpeedResult.Endpoint, internetSpeedResult.DownloadMbps, (double)internetSpeedResult.DownloadBytes / 1000000.0, internetSpeedResult.DownloadElapsed.TotalSeconds, internetSpeedResult.UploadMbps, (double)internetSpeedResult.UploadBytes / 1000000.0, internetSpeedResult.UploadElapsed.TotalSeconds);
			SpeedStatusText = Loc.T("Net.SpeedDone");
			base.Services.SetStatus(Loc.T("Net.SpeedDoneStatus"));
		}
		catch (OperationCanceledException)
		{
			SpeedResultText = Loc.T("Net.SpeedCancelledResult");
			SpeedStatusText = Loc.T("Net.SpeedCancelled");
			base.Services.SetStatus(Loc.T("Net.SpeedCancelledStatus"));
		}
		catch (Exception ex2)
		{
			SpeedResultText = Loc.T("Net.SpeedFail");
			SpeedStatusText = Loc.T("Net.SpeedFailStatus", ex2.GetType().Name);
			base.Services.SetStatus(Loc.T("Net.SpeedFailMsg"));
			base.Services.ReportError(ex2);
		}
		finally
		{
			IsSpeedBusy = false;
			_speedCts = null;
		}
	}

	private async Task RefreshAsync()
	{
		AdaptersInfo = Loc.T("Net.LoadingAdapters");
		_raw = await Task.Run(() => NetworkAdapterReader.ReadAll());
		RebuildRows();
	}

	private void RebuildRows()
	{
		Adapters.Clear();
		foreach (NetworkAdapterInfo item in _raw)
		{
			Adapters.Add(ToRow(item));
		}
		AdaptersInfo = ((_raw.Count == 0) ? Loc.T("Net.NoAdapters") : Loc.T("Net.AdaptersInfo", _raw.Count));
	}

	private AdapterRow ToRow(NetworkAdapterInfo a)
	{
		string text = a.DnsSource switch
		{
			DnsConfigSource.Automatic => Loc.T("Net.Dhcp"), 
			DnsConfigSource.Static => Loc.T("Net.Manual"), 
			_ => Loc.T("Net.ModeUnknown"), 
		};
		string status = a.Status;
		string text2 = ((status == "Up") ? Loc.T("Net.Up") : ((!(status == "Down")) ? a.Status : Loc.T("Net.Down")));
		string text3 = text2;
		double? linkSpeedMbps = a.LinkSpeedMbps;
		string text4;
		if (linkSpeedMbps.HasValue)
		{
			double valueOrDefault = linkSpeedMbps.GetValueOrDefault();
			text4 = Loc.T("Net.LinkSpeed", valueOrDefault);
		}
		else
		{
			text4 = Loc.T("Home.Unavailable");
		}
		string text5 = text4;
		string text6 = (string.IsNullOrWhiteSpace(a.MacAddress) ? Loc.T("Home.Unavailable") : base.Services.Privacy.Display(SensitiveCategory.MacAddress, a.MacAddress));
		return new AdapterRow(a.Name, Loc.T("Net.AdapterDetails", a.Type, text3, text5, List(a.IpAddresses ?? Array.Empty<string>(), SensitiveCategory.IpAddress), List(a.Gateways, SensitiveCategory.Gateway), text6, List(a.DnsServers, SensitiveCategory.IpAddress), text));
		string List(IEnumerable<string> addresses, SensitiveCategory category)
		{
			List<string> list = addresses.Select((string x) => base.Services.Privacy.Display(category, x)).ToList();
			if (list.Count != 0)
			{
				return string.Join(", ", list);
			}
			return Loc.T("Net.None");
		}
	}

	private async Task CheckPublicIpAsync()
	{
		PublicIpInfoText = Loc.T("Net.PublicIpQuerying");
		base.Services.SetStatus(Loc.T("Net.PublicIpStatus"));
		PublicIpInfo publicIpInfo = await _publicIpLookup.LookupAsync();
		if ((object)publicIpInfo == null)
		{
			_publicIp = null;
			PublicIpInfoText = Loc.T("Net.PublicIpFail");
			base.Services.SetStatus(Loc.T("Net.PublicIpFailStatus"));
		}
		else
		{
			_publicIp = publicIpInfo;
			PublicIpInfoText = (string.IsNullOrWhiteSpace(publicIpInfo.Provider) ? Loc.T("Net.PublicIpOk", publicIpInfo.FetchedAt) : Loc.T("Net.PublicIpOkProvider", publicIpInfo.FetchedAt, publicIpInfo.Provider));
			base.Services.SetStatus(Loc.T("Net.PublicIpDoneStatus"));
		}
		PublicIpField.RefreshPublic();
	}

	private async void TrafficTimer_Tick(object? sender, EventArgs e)
	{
		await UpdateTrafficAsync();
	}

	private void UpdateTraffic()
	{
		UpdateTrafficAsync();
	}

	private async Task UpdateTrafficAsync()
	{
		if (_trafficSampling)
		{
			return;
		}
		_trafficSampling = true;
		try
		{
			TrafficSnapshot trafficSnapshot = await Task.Run(() => _traffic.Sample());
			TrafficText = Loc.T("Net.TrafficText", Rate(trafficSnapshot.ReceiveBytesPerSecond), Rate(trafficSnapshot.SendBytesPerSecond), ByteFormatter.Format(trafficSnapshot.TotalReceivedBytes), ByteFormatter.Format(trafficSnapshot.TotalSentBytes), trafficSnapshot.TcpEstablished, trafficSnapshot.TcpListening);
		}
		catch (Exception ex)
		{
			_trafficTimer.Stop();
			TrafficText = Loc.T("Net.TrafficFail", ex.GetType().Name);
		}
		finally
		{
			_trafficSampling = false;
		}
		static string Rate(double? bytes)
		{
			if (bytes.HasValue)
			{
				return ByteFormatter.Format((long)Math.Max(0.0, bytes.Value)) + "/s";
			}
			return Loc.T("Net.Calculating");
		}
	}

	private void UseGateway()
	{
		string text = _raw.Where((NetworkAdapterInfo a) => a.Status == "Up").SelectMany((NetworkAdapterInfo a) => a.Gateways).FirstOrDefault((string g) => g.Contains('.'));
		if (text == null)
		{
			base.Services.SetStatus(Loc.T("Net.NoGateway"));
			return;
		}
		_gatewayAddress = text;
		Target = "default gateway";
		_targetIsGateway = true;
		base.Services.SetStatus(Loc.T("Net.GatewaySet"));
	}

	private async Task RunPingAsync()
	{
		if (!int.TryParse(SamplesText, out var result))
		{
			base.Services.SetStatus(Loc.T("Net.BadSamples"));
			return;
		}
		bool flag = _targetIsGateway && _gatewayAddress != null;
		string target = (flag ? _gatewayAddress : Target);
		string shownTarget = (flag ? "default gateway" : Target.Trim());
		using CancellationTokenSource cts = new CancellationTokenSource();
		_cts = cts;
		IsBusy = true;
		base.Services.SetStatus(Loc.T("Net.Measuring"));
		try
		{
			ShowResult(await _ping.RunAsync(target, result, TimeSpan.FromMilliseconds(250.0), TimeSpan.FromSeconds(2.0), cts.Token), shownTarget);
			base.Services.SetStatus(Loc.T("Net.PingDone"));
		}
		catch (ArgumentException ex)
		{
			base.Services.SetStatus(ex.Message);
		}
		catch (OperationCanceledException)
		{
			base.Services.SetStatus(Loc.T("Net.PingCancelled"));
			ResultText = Loc.T("Net.PingCancelledResult");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}

	private void ShowResult(PingTestResult r, string shownTarget)
	{
		LatencyStats stats = r.Stats;
		string text = ((r.Kind == MeasurementKind.Measured) ? Loc.T("Net.KindMeasured") : Loc.T("Net.KindNone"));
		string text2 = string.Join(", ", from x in r.Statuses
			group x by x into g
			select $"{Describe(g.Key)}: {g.Count()}");
		ResultText = Loc.T("Net.PingResult", text, shownTarget, stats.Sent, stats.Received, stats.LossPercent, Ms(stats.MinMs), Ms(stats.AvgMs), Ms(stats.MaxMs), Ms(stats.StdDevMs), Ms(stats.JitterMs), text2);
		History.Insert(0, Loc.T("Net.PingHistory", DateTime.Now, shownTarget, Ms(stats.AvgMs), stats.LossPercent, stats.Sent));
		while (History.Count > 20)
		{
			History.RemoveAt(History.Count - 1);
		}
		static string Ms(double? v)
		{
			if (v.HasValue)
			{
				return $"{v:0.0} ms";
			}
			return Loc.T("Home.Unavailable");
		}
	}

	private static string Describe(ProbeStatus s)
	{
		return s switch
		{
			ProbeStatus.Reply => Loc.T("Net.St.Reply"), 
			ProbeStatus.TimedOut => Loc.T("Net.St.TimedOut"), 
			ProbeStatus.Unreachable => Loc.T("Net.St.Unreachable"), 
			ProbeStatus.NameResolutionFailed => Loc.T("Net.St.NameFail"), 
			_ => Loc.T("Net.St.Error"), 
		};
	}
}

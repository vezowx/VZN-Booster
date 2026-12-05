using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Networking;
using VznBooster.Core.Settings;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class GamingViewModel : ObservableObject
{
	private readonly AppServices _services;

	private readonly GameNetworkService _service = new GameNetworkService(new SocketTcpProbe());

	private readonly PingTestService _ping = new PingTestService(new IcmpPingProbe());

	private readonly List<GameOption> _allGames = new List<GameOption>();

	private CancellationTokenSource? _cts;

	private bool _isBusy;

	private string _searchText = string.Empty;

	private string _resultText = "Choose a game and a region, then click \"Estimate\".";

	private string _customName = string.Empty;

	private string _customHost = string.Empty;

	public ObservableCollection<GameOption> Games { get; } = new ObservableCollection<GameOption>();


	public ObservableCollection<RegionOption> Regions { get; } = new ObservableCollection<RegionOption>();


	public ObservableCollection<string> History { get; } = new ObservableCollection<string>();


	public AsyncRelayCommand MeasureCommand { get; }

	public RelayCommand CancelCommand { get; }

	public RelayCommand AddCustomProfileCommand { get; }

	public RelayCommand RemoveCustomProfileCommand { get; }

	public string CustomName
	{
		get
		{
			return _customName;
		}
		set
		{
			SetProperty(ref _customName, value, "CustomName");
		}
	}

	public string CustomHost
	{
		get
		{
			return _customHost;
		}
		set
		{
			SetProperty(ref _customHost, value, "CustomHost");
		}
	}

	public bool HasRegions => Regions.Count > 0;

	public string ResultText
	{
		get
		{
			return _resultText;
		}
		private set
		{
			SetProperty(ref _resultText, value, "ResultText");
		}
	}

	public bool IsBusy
	{
		get
		{
			return _isBusy;
		}
		private set
		{
			if (SetProperty(ref _isBusy, value, "IsBusy"))
			{
				CommandManager.InvalidateRequerySuggested();
			}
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
				ApplyFilter();
			}
		}
	}

	private GameOption? SelectedGame => _allGames.FirstOrDefault((GameOption g) => g.IsSelected);

	private RegionOption? SelectedRegion => Regions.FirstOrDefault((RegionOption r) => r.IsSelected);

	public GamingViewModel(AppServices services)
	{
		_services = services;
		ReloadGames();
		ApplyFilter();
		MeasureCommand = new AsyncRelayCommand(MeasureAsync, services.ReportError, () => !IsBusy);
		CancelCommand = new RelayCommand(delegate
		{
			_cts?.Cancel();
		}, () => IsBusy);
		AddCustomProfileCommand = new RelayCommand(AddCustomProfile, () => !IsBusy);
		RemoveCustomProfileCommand = new RelayCommand(RemoveCustomProfile, () => !IsBusy && (SelectedGame?.Profile.Id.StartsWith("custom:", StringComparison.Ordinal) ?? false));
	}

	private void ReloadGames()
	{
		_allGames.Clear();
		foreach (GameProfile item in GameCatalog.All)
		{
			_allGames.Add(new GameOption(item, SelectGame));
		}
		foreach (CustomGameProfileSetting customGameProfile in _services.Settings.Current.CustomGameProfiles)
		{
			GameProfile profile = new GameProfile("custom:" + customGameProfile.Id, customGameProfile.Name, "Custom profile: measures ICMP directly to the host you entered, not a match server identified by the app.", new GameRegion[1]
			{
				new GameRegion("host", "Custom target", customGameProfile.Host, "Host entered by the user")
			});
			_allGames.Add(new GameOption(profile, SelectGame));
		}
	}

	private void AddCustomProfile()
	{
		string text = CustomName.Trim();
		string text2 = CustomHost.Trim();
		int length = text.Length;
		if ((length < 1 || length > 40) ? true : false)
		{
			_services.SetStatus("Enter a profile name with 1 to 40 characters.");
			return;
		}
		if (text2.Length > 253 || Uri.CheckHostName(text2) == UriHostNameType.Unknown)
		{
			_services.SetStatus("Invalid target: enter only a host name or IP address, without http:// or a port.");
			return;
		}
		if (_services.Settings.Current.CustomGameProfiles.Count >= 20)
		{
			_services.SetStatus("Limit of 20 custom profiles reached. Remove a profile before adding another.");
			return;
		}
		CustomGameProfileSetting setting = new CustomGameProfileSetting(Guid.NewGuid().ToString("N"), text, text2);
		_services.Settings.Update((AppSettings s) => s with
		{
			CustomGameProfiles = s.CustomGameProfiles.Concat(new CustomGameProfileSetting[1] { setting }).ToList()
		});
		CustomName = string.Empty;
		CustomHost = string.Empty;
		ReloadGames();
		ApplyFilter();
		_allGames.First((GameOption g) => g.Profile.Id == "custom:" + setting.Id).IsSelected = true;
		ResultText = "Profile \"" + setting.Name + "\" saved. Select \"Custom target\" and click Measure.";
		_services.SetStatus("Custom profile saved on this computer.");
	}

	private void RemoveCustomProfile()
	{
		GameOption selectedGame = SelectedGame;
		if (selectedGame == null || !selectedGame.Profile.Id.StartsWith("custom:", StringComparison.Ordinal))
		{
			return;
		}
		string id2 = selectedGame.Profile.Id;
		int length = "custom:".Length;
		string id = id2.Substring(length, id2.Length - length);
		_services.Settings.Update((AppSettings s) => s with
		{
			CustomGameProfiles = s.CustomGameProfiles.Where((CustomGameProfileSetting p) => p.Id != id).ToList()
		});
		ReloadGames();
		Regions.Clear();
		OnPropertyChanged("HasRegions");
		ApplyFilter();
		ResultText = "Custom profile removed. The built-in profiles are still available.";
		_services.SetStatus("Custom profile removed.");
	}

	private void ApplyFilter()
	{
		string term = SearchText.Trim();
		Games.Clear();
		foreach (GameOption item in _allGames.Where((GameOption g) => term.Length == 0 || g.Name.Contains(term, StringComparison.OrdinalIgnoreCase)))
		{
			Games.Add(item);
		}
	}

	private void SelectGame(GameOption chosen)
	{
		foreach (GameOption allGame in _allGames)
		{
			if (allGame != chosen)
			{
				allGame.IsSelected = false;
			}
		}
		Regions.Clear();
		foreach (GameRegion region in chosen.Profile.Regions)
		{
			Regions.Add(new RegionOption(region, SelectRegion));
		}
		OnPropertyChanged("HasRegions");
		CommandManager.InvalidateRequerySuggested();
	}

	private void SelectRegion(RegionOption chosen)
	{
		foreach (RegionOption region in Regions)
		{
			if (region != chosen)
			{
				region.IsSelected = false;
			}
		}
	}

	private async Task MeasureAsync()
	{
		GameOption game = SelectedGame;
		if (game != null)
		{
			RegionOption region = SelectedRegion;
			if (region != null)
			{
				using CancellationTokenSource cts = new CancellationTokenSource();
				_cts = cts;
				IsBusy = true;
				bool flag = game.Profile.Id.StartsWith("custom:", StringComparison.Ordinal);
				_services.SetStatus(flag ? ("Measuring ICMP to " + game.Name + "…") : $"Estimating proximity for {game.Name}, {region.Name}…");
				try
				{
					if (flag)
					{
						ShowCustom(game, await _ping.RunAsync(region.Region.Host, 10, TimeSpan.FromMilliseconds(250.0), TimeSpan.FromSeconds(2.0), cts.Token));
						_services.SetStatus("Custom profile measurement complete.");
						return;
					}
					Show(vpnLikely: await Task.Run(() => VpnProxyDetector.Evaluate(NetworkAdapterReader.ReadAll(), ProxyReader.Read(new CurrentUserRegistry())).VpnLikely, cts.Token), r: await _service.RunAsync(game.Profile, region.Region, 10, TimeSpan.FromMilliseconds(250.0), TimeSpan.FromSeconds(2.0), cts.Token));
					_services.SetStatus("Estimate complete.");
					return;
				}
				catch (OperationCanceledException)
				{
					ResultText = "Estimate cancelled. No partial result is shown.";
					_services.SetStatus("Estimate cancelled.");
					return;
				}
				finally
				{
					IsBusy = false;
					_cts = null;
				}
			}
		}
		ResultText = "Select a game and a region.";
	}

	private void ShowCustom(GameOption game, PingTestResult r)
	{
		LatencyStats stats = r.Stats;
		ResultText = $"{((r.Kind == MeasurementKind.Measured) ? "MEASURED" : "UNAVAILABLE (no ICMP reply)")}, custom profile\nProfile: {game.Name}   Target: {r.Target}   Time: {r.StartedUtc.ToLocalTime():HH:mm:ss}\nMethod: direct ICMP echo to the host you entered. This is not a measurement of an identified match server.\nSamples: {stats.Sent}   Replies: {stats.Received}   Loss: {stats.LossPercent:0.#}%\nMinimum: {Ms(stats.MinMs)}   Average: {Ms(stats.AvgMs)}   Maximum: {Ms(stats.MaxMs)}   Jitter: {Ms(stats.JitterMs)}\n" + "A timeout can mean packet loss or that the target blocks ICMP.";
		History.Insert(0, $"{DateTime.Now:HH:mm:ss}  {game.Name} / custom  average {Ms(stats.AvgMs)}  loss {stats.LossPercent:0.#}%");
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
			return "unavailable";
		}
	}

	private void Show(GameNetworkResult r, bool vpnLikely)
	{
		LatencyStats stats = r.Stats;
		string value = ((r.Kind == MeasurementKind.Estimated) ? ("ESTIMATED (indirect), confidence " + r.Confidence) : "UNAVAILABLE (no reply from the reference target)");
		ResultText = $"{value}\nGame: {r.Game.Name}   Region: {r.Region.Name}   Time: {r.StartedUtc.ToLocalTime():HH:mm:ss}\nMethod: {r.Method}\nSamples: {stats.Sent}   Replies: {stats.Received}   Loss: {stats.LossPercent:0.#}%\nMinimum: {Ms(stats.MinMs)}   Average: {Ms(stats.AvgMs)}   Maximum: {Ms(stats.MaxMs)}   Jitter: {Ms(stats.JitterMs)}\n\n" + string.Join("\n", r.Notes.Select((string n) => "• " + n)) + (vpnLikely ? "\n• A VPN looks connected: the result reflects the path through the VPN, and comparing with measurements without the VPN does not prove it helps or hurts the connection." : "\n• No sign of a VPN was found (detection by signals, not proof).") + "\n• Only a TCP handshake is sent to the AWS endpoint. No personal data is sent.";
		History.Insert(0, $"{DateTime.Now:HH:mm:ss}  {r.Game.Name} / {r.Region.Name}  {((r.Kind == MeasurementKind.Estimated) ? "estimated" : "unavailable")}  average {Ms(stats.AvgMs)}  loss {stats.LossPercent:0.#}%");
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
			return "unavailable";
		}
	}
}

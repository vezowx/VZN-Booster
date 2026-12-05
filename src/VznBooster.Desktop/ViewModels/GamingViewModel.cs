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

	private string _resultText = "Escolha um jogo e uma região e clique em \"Estimar\".";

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
			GameProfile profile = new GameProfile("custom:" + customGameProfile.Id, customGameProfile.Name, "Perfil personalizado: mede ICMP diretamente até o host informado, não um servidor de partida identificado pelo aplicativo.", new GameRegion[1]
			{
				new GameRegion("host", "Destino personalizado", customGameProfile.Host, "Host informado pelo usuário")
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
			_services.SetStatus("Informe um nome de perfil com 1 a 40 caracteres.");
			return;
		}
		if (text2.Length > 253 || Uri.CheckHostName(text2) == UriHostNameType.Unknown)
		{
			_services.SetStatus("Destino inválido: informe apenas um nome de host ou endereço IP, sem http:// ou porta.");
			return;
		}
		if (_services.Settings.Current.CustomGameProfiles.Count >= 20)
		{
			_services.SetStatus("Limite de 20 perfis personalizados atingido. Remova um perfil antes de adicionar outro.");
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
		ResultText = "Perfil \"" + setting.Name + "\" salvo. Selecione \"Destino personalizado\" e clique em Medir.";
		_services.SetStatus("Perfil personalizado salvo neste computador.");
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
		ResultText = "Perfil personalizado removido. Os perfis prontos continuam disponíveis.";
		_services.SetStatus("Perfil personalizado removido.");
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
				_services.SetStatus(flag ? ("Medindo ICMP para " + game.Name + "…") : $"Estimando proximidade para {game.Name} — {region.Name}…");
				try
				{
					if (flag)
					{
						ShowCustom(game, await _ping.RunAsync(region.Region.Host, 10, TimeSpan.FromMilliseconds(250.0), TimeSpan.FromSeconds(2.0), cts.Token));
						_services.SetStatus("Medição do perfil personalizado concluída.");
						return;
					}
					Show(vpnLikely: await Task.Run(() => VpnProxyDetector.Evaluate(NetworkAdapterReader.ReadAll(), ProxyReader.Read(new CurrentUserRegistry())).VpnLikely, cts.Token), r: await _service.RunAsync(game.Profile, region.Region, 10, TimeSpan.FromMilliseconds(250.0), TimeSpan.FromSeconds(2.0), cts.Token));
					_services.SetStatus("Estimativa concluída.");
					return;
				}
				catch (OperationCanceledException)
				{
					ResultText = "Estimativa cancelada; nenhum resultado parcial é exibido.";
					_services.SetStatus("Estimativa cancelada.");
					return;
				}
				finally
				{
					IsBusy = false;
					_cts = null;
				}
			}
		}
		ResultText = "Selecione um jogo e uma região.";
	}

	private void ShowCustom(GameOption game, PingTestResult r)
	{
		LatencyStats stats = r.Stats;
		ResultText = $"{((r.Kind == MeasurementKind.Measured) ? "MEDIDO" : "INDISPONÍVEL — nenhuma resposta ICMP")} — perfil personalizado\nPerfil: {game.Name}   Destino: {r.Target}   Horário: {r.StartedUtc.ToLocalTime():HH:mm:ss}\nMétodo: ICMP echo direto até o host informado por você; não é uma medição identificada do servidor da partida.\nAmostras: {stats.Sent}   Respostas: {stats.Received}   Perda: {stats.LossPercent:0.#}%\nMínimo: {Ms(stats.MinMs)}   Média: {Ms(stats.AvgMs)}   Máximo: {Ms(stats.MaxMs)}   Jitter: {Ms(stats.JitterMs)}\n" + "Timeout pode significar perda ou bloqueio de ICMP pelo destino.";
		History.Insert(0, $"{DateTime.Now:HH:mm:ss} — {game.Name} / personalizado — média {Ms(stats.AvgMs)} — perda {stats.LossPercent:0.#}%");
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
			return "indisponível";
		}
	}

	private void Show(GameNetworkResult r, bool vpnLikely)
	{
		LatencyStats stats = r.Stats;
		string value = ((r.Kind == MeasurementKind.Estimated) ? ("ESTIMADO (indireto) — confiança " + r.Confidence) : "INDISPONÍVEL — nenhuma resposta do destino auxiliar");
		ResultText = $"{value}\nJogo: {r.Game.Name}   Região: {r.Region.Name}   Horário: {r.StartedUtc.ToLocalTime():HH:mm:ss}\nMétodo: {r.Method}\nAmostras: {stats.Sent}   Respostas: {stats.Received}   Perda: {stats.LossPercent:0.#}%\nMínimo: {Ms(stats.MinMs)}   Média: {Ms(stats.AvgMs)}   Máximo: {Ms(stats.MaxMs)}   Jitter: {Ms(stats.JitterMs)}\n\n" + string.Join("\n", r.Notes.Select((string n) => "• " + n)) + (vpnLikely ? "\n• Indício de VPN conectada: o resultado reflete o caminho pela VPN, e comparar com medições sem VPN não prova que ela melhora ou piora a conexão." : "\n• Nenhum indício de VPN foi encontrado (detecção por indícios, não é prova).") + "\n• Só o handshake TCP é enviado ao endpoint da AWS; nenhum dado pessoal é transmitido.";
		History.Insert(0, $"{DateTime.Now:HH:mm:ss} — {r.Game.Name} / {r.Region.Name} — {((r.Kind == MeasurementKind.Estimated) ? "estimado" : "indisponível")} — média {Ms(stats.AvgMs)} — perda {stats.LossPercent:0.#}%");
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
			return "indisponível";
		}
	}
}

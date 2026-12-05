using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Backup;
using VznBooster.Core.Gaming;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class TweakerViewModel : PageViewModel
{
	private const string HighRiskAck = "Entendo os efeitos e riscos descritos acima, incluindo os de alto risco, e quero aplicar estes ajustes.";

	private readonly GameServiceControl _gameServices;

	private bool _isBusy;

	private string _lastResult = string.Empty;

	private string _profileInfo = "Escolha um perfil para marcar ajustes sugeridos. Nada é aplicado até você confirmar.";

	private string _hardwareSummary = "Detectando hardware para recomendações…";

	private TweakProfile _recommended = new TweakProfile("recommended", "Recomendado para este PC", "As sugestões serão calculadas a partir da RAM, CPU e GPU detectadas.", Array.Empty<string>());

	public ObservableCollection<TweakGroupViewModel> Groups { get; } = new ObservableCollection<TweakGroupViewModel>();


	public ObservableCollection<ProfileItem> Profiles { get; } = new ObservableCollection<ProfileItem>();


	public ObservableCollection<GameServiceCardViewModel> ServiceCards { get; } = new ObservableCollection<GameServiceCardViewModel>();


	public AsyncRelayCommand ApplySelectedCommand { get; }

	public AsyncRelayCommand RefreshCommand { get; }

	public RelayCommand OpenPerformanceCommand { get; }

	public RelayCommand OpenNetworkCommand { get; }

	public RelayCommand OpenStartupCommand { get; }

	public bool IsBusy
	{
		get
		{
			return _isBusy;
		}
		private set
		{
			if (!SetProperty(ref _isBusy, value, "IsBusy"))
			{
				return;
			}
			CommandManager.InvalidateRequerySuggested();
			foreach (TweakCardViewModel item in Groups.SelectMany((TweakGroupViewModel g) => g.Cards))
			{
				item.NotifyToggleAvailability();
			}
		}
	}

	public string LastResult
	{
		get
		{
			return _lastResult;
		}
		private set
		{
			if (SetProperty(ref _lastResult, value, "LastResult"))
			{
				OnPropertyChanged("HasLastResult");
			}
		}
	}

	public bool HasLastResult => _lastResult.Length > 0;

	public string ProfileInfo
	{
		get
		{
			return _profileInfo;
		}
		private set
		{
			SetProperty(ref _profileInfo, value, "ProfileInfo");
		}
	}

	public string HardwareSummary
	{
		get
		{
			return _hardwareSummary;
		}
		private set
		{
			SetProperty(ref _hardwareSummary, value, "HardwareSummary");
		}
	}

	private IEnumerable<TweakCardViewModel> AllCards => Groups.SelectMany((TweakGroupViewModel g) => g.Cards);

	public TweakerViewModel(AppServices services) : base("Tweaker", services)
	{
		AppServices services2 = services;
		TweakerViewModel tweakerViewModel = this;
		_gameServices = new GameServiceControl(services2.Log);
		foreach (GameServiceDefinition item in GameServiceControl.Catalog)
		{
			ServiceCards.Add(new GameServiceCardViewModel(item, this, services2.ReportError));
		}
		OpenPerformanceCommand = new RelayCommand(delegate
		{
			tweakerViewModel.Services.Navigate("Desempenho");
		});
		OpenNetworkCommand = new RelayCommand(delegate
		{
			tweakerViewModel.Services.Navigate("Network");
		});
		OpenStartupCommand = new RelayCommand(delegate
		{
			tweakerViewModel.Services.Navigate("Inicialização");
		});
		List<TweakCardViewModel> source = TweakCatalog.All.Select((TweakDefinition t) => new TweakCardViewModel(t, tweakerViewModel, services2.ReportError)).ToList();
		foreach (string category in TweakCatalog.CategoryOrder)
		{
			List<TweakCardViewModel> list = source.Where((TweakCardViewModel c) => c.Definition.Category == category).ToList();
			if (list.Count > 0)
			{
				Groups.Add(new TweakGroupViewModel(category, list));
			}
		}
		Profiles.Add(new ProfileItem(_recommended, new RelayCommand(delegate
		{
			tweakerViewModel.SelectProfile(tweakerViewModel._recommended);
		})));
		foreach (TweakProfile profile in TweakCatalog.Profiles)
		{
			Profiles.Add(new ProfileItem(profile, new RelayCommand(delegate
			{
				tweakerViewModel.SelectProfile(profile);
			})));
		}
		ApplySelectedCommand = new AsyncRelayCommand(ApplySelectedAsync, services2.ReportError, () => !tweakerViewModel.IsBusy);
		RefreshCommand = new AsyncRelayCommand(RefreshAsync, services2.ReportError, () => !tweakerViewModel.IsBusy);
	}

	public override void OnActivated()
	{
		RefreshSafeAsync();
	}

	private async Task RefreshSafeAsync()
	{
		try
		{
			await RefreshAsync();
		}
		catch (Exception obj)
		{
			base.Services.ReportError(obj);
		}
	}

	private async Task RefreshAsync()
	{
		List<TweakCardViewModel> cards = AllCards.ToList();
		var (states, hardware) = await Task.Run(() => (cards.Select((TweakCardViewModel c) => base.Services.Tweaks.GetState(c.Definition)).ToList(), base.Services.Tweaks.GetHardwareInfo()));
		foreach (GameServiceCardViewModel service in ServiceCards)
		{
			service.ApplyState(await _gameServices.GetStateAsync(service.Definition.Id));
		}
		if ((object)hardware != null)
		{
			_recommended = HardwareRecommendationEngine.BuildRecommendedProfile(hardware);
			HardwareSummary = hardware.Summary;
		}
		else
		{
			HardwareSummary = "Detecção de hardware indisponível; o perfil recomendado não aplicará sugestões específicas.";
		}
		for (int i = 0; i < cards.Count; i++)
		{
			BackupRecord backupRecord = await base.Services.Tweaks.FindActiveBackupAsync(cards[i].Id);
			cards[i].ApplyState(states[i], backupRecord?.Id);
		}
		CommandManager.InvalidateRequerySuggested();
	}

	private void SelectProfile(TweakProfile profile)
	{
		foreach (TweakCardViewModel allCard in AllCards)
		{
			allCard.IsSelected = profile.TweakIds.Contains(allCard.Id) && allCard.CanApply;
		}
		int num = profile.TweakIds.Count(delegate(string id)
		{
			TweakCardViewModel tweakCardViewModel = AllCards.First((TweakCardViewModel c) => c.Id == id);
			return tweakCardViewModel != null && !tweakCardViewModel.CanApply;
		});
		ProfileInfo = profile.Description + ((num > 0) ? $" {num} ajuste(s) deste perfil já estão aplicados ou não estão disponíveis neste Windows e não foram marcados." : string.Empty) + " Você pode desmarcar ajustes individualmente.";
	}

	public async Task ApplyOneAsync(TweakCardViewModel card)
	{
		await ApplyAsync(new List<TweakCardViewModel> { card });
	}

	private async Task ApplySelectedAsync()
	{
		List<TweakCardViewModel> list = AllCards.Where((TweakCardViewModel c) => c.IsSelected && c.CanApply).ToList();
		if (list.Count == 0)
		{
			LastResult = "Nenhum ajuste aplicável está selecionado.";
		}
		else
		{
			await ApplyAsync(list);
		}
	}

	private async Task ApplyAsync(List<TweakCardViewModel> chosen)
	{
		bool hasHigh = chosen.Any((TweakCardViewModel c) => c.Definition.Risk == TweakRisk.High);
		if (!base.Services.Confirm(BuildConfirmation(chosen, hasHigh)))
		{
			base.Services.SetStatus("Nada foi alterado.");
			return;
		}
		IsBusy = true;
		try
		{
			List<string> lines = new List<string>();
			foreach (TweakCardViewModel card in chosen)
			{
				base.Services.SetStatus("Aplicando: " + card.Name + "…");
				TweakOutcome tweakOutcome = await base.Services.Tweaks.ApplyAsync(card.Id, userConfirmed: true);
				lines.Add(card.Name + ": " + tweakOutcome.Message);
				TweakResultKind kind = tweakOutcome.Kind;
				if ((kind == TweakResultKind.Refused || kind == TweakResultKind.Failed) ? true : false)
				{
					lines.Add("Os ajustes seguintes não foram aplicados porque este falhou.");
					break;
				}
			}
			LastResult = string.Join("\n", lines);
			base.Services.SetStatus("Operação concluída. Veja o resultado e os logs.");
			await RefreshAsync();
		}
		finally
		{
			IsBusy = false;
		}
	}

	private static ConfirmRequest BuildConfirmation(List<TweakCardViewModel> chosen, bool hasHigh)
	{
		List<string> list = new List<string>();
		foreach (TweakCardViewModel item in chosen)
		{
			list.Add($"• {item.Name} [{item.RiskText}]");
			list.Add("   O que muda: " + item.Technical);
			list.Add("   Por que: " + item.Goal);
			list.Add("   Benefício (" + item.BenefitText + "): " + item.ExpectedBenefit);
			list.Add("   Possíveis problemas: " + item.SideEffects);
			list.Add("   " + item.RestartText + "  " + item.AdminText);
		}
		list.Add("Antes de alterar, o estado atual é salvo em backup. Depois, o valor é lido de novo para verificar a mudança, e o resultado é registrado nos logs.");
		list.Add("Para desfazer, desligue o switch do ajuste ou use a seção Restauração. A reversão é completa para estes valores.");
		return new ConfirmRequest("Confirmar ajustes", (chosen.Count == 1) ? ("Aplicar \"" + chosen[0].Name + "\"?") : $"Aplicar {chosen.Count} ajustes?", list, "Aplicar", hasHigh ? "Entendo os efeitos e riscos descritos acima, incluindo os de alto risco, e quero aplicar estes ajustes." : null);
	}

	public async Task ChangeServiceAsync(GameServiceCardViewModel card, bool start)
	{
		if (!base.Services.Elevation.IsElevated)
		{
			LastResult = "O controle de serviços exige executar o VZN Booster como administrador. Nada foi alterado.";
			return;
		}
		string text = (start ? "Iniciar" : "Parar");
		if (!base.Services.Confirm(new ConfirmRequest(text + " serviço", text + " " + card.Name + "?", new string[4]
		{
			card.Description,
			start ? "Iniciar o serviço reverte a parada feita para jogos." : card.SideEffect,
			"O tipo de inicialização não é alterado: o Windows volta à configuração original após reiniciar. Nenhum serviço de segurança ou essencial está no catálogo.",
			"A operação e o estado verificado serão registrados nos logs."
		}, text)))
		{
			return;
		}
		IsBusy = true;
		try
		{
			GameServiceActionResult gameServiceActionResult = ((!start) ? (await _gameServices.StopAsync(card.Definition.Id)) : (await _gameServices.StartAsync(card.Definition.Id)));
			GameServiceActionResult gameServiceActionResult2 = gameServiceActionResult;
			card.ApplyState(gameServiceActionResult2.State);
			LastResult = gameServiceActionResult2.Message;
			base.Services.SetStatus(gameServiceActionResult2.Message);
		}
		finally
		{
			IsBusy = false;
		}
	}

	public async Task RestoreOneAsync(TweakCardViewModel card)
	{
		string activeBackupId = card.ActiveBackupId;
		if (activeBackupId == null)
		{
			return;
		}
		IsBusy = true;
		try
		{
			TweakOutcome tweakOutcome = await TweakFlows.RestoreWithPromptsAsync(base.Services, activeBackupId, card.Name);
			if ((object)tweakOutcome == null)
			{
				base.Services.SetStatus("Restauração cancelada. Nada foi alterado.");
				return;
			}
			LastResult = card.Name + ": " + tweakOutcome.Message;
			base.Services.SetStatus("Restauração concluída. Veja o resultado e os logs.");
			await RefreshAsync();
		}
		finally
		{
			IsBusy = false;
		}
	}
}

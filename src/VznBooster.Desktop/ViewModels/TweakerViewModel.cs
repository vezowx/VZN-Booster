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
	private const string HighRiskAck = "I understand the effects and risks described above, including the high-risk ones, and want to apply these tweaks.";

	private readonly GameServiceControl _gameServices;

	private bool _isBusy;

	private string _lastResult = string.Empty;

	private string _profileInfo = "Choose a profile to select suggested tweaks. Nothing is applied until you confirm.";

	private string _hardwareSummary = "Detecting hardware for recommendations…";

	private TweakProfile _recommended = new TweakProfile("recommended", "Recommended for this PC", "Suggestions are based on the detected RAM, CPU and GPU.", Array.Empty<string>());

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
			tweakerViewModel.Services.Navigate("Performance");
		});
		OpenNetworkCommand = new RelayCommand(delegate
		{
			tweakerViewModel.Services.Navigate("Network");
		});
		OpenStartupCommand = new RelayCommand(delegate
		{
			tweakerViewModel.Services.Navigate("Startup");
		});
		List<TweakCardViewModel> source = TweakCatalog.Visible.Select((TweakDefinition t) => new TweakCardViewModel(t, tweakerViewModel, services2.ReportError)).ToList();
		foreach (string category in TweakCatalog.CategoryOrder)
		{
			List<TweakCardViewModel> list = source.Where((TweakCardViewModel c) => c.Definition.Category == category).ToList();
			TweakCatalog.CategoryNotes.TryGetValue(category, out string note);
			if (list.Count > 0 || note != null)
			{
				Groups.Add(new TweakGroupViewModel(category, list, list.Count == 0 ? note : null));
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
		_ = RefreshSafeAsync();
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
			HardwareSummary = "Hardware detection unavailable. The recommended profile will not apply hardware-specific suggestions.";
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
		ProfileInfo = profile.Description + ((num > 0) ? $" {num} tweak(s) in this profile are already applied or not available on this Windows, so they were not selected." : string.Empty) + " You can clear tweaks one by one.";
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
			LastResult = "No applicable tweak is selected.";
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
			base.Services.SetStatus("Nothing was changed.");
			return;
		}
		IsBusy = true;
		try
		{
			List<string> lines = new List<string>();
			foreach (TweakCardViewModel card in chosen)
			{
				base.Services.SetStatus("Applying: " + card.Name + "…");
				TweakOutcome tweakOutcome = await base.Services.Tweaks.ApplyAsync(card.Id, userConfirmed: true);
				lines.Add(card.Name + ": " + tweakOutcome.Message);
				TweakResultKind kind = tweakOutcome.Kind;
				if ((kind == TweakResultKind.Refused || kind == TweakResultKind.Failed) ? true : false)
				{
					lines.Add("The remaining tweaks were not applied because this one failed.");
					break;
				}
			}
			LastResult = string.Join("\n", lines);
			base.Services.SetStatus("Operation complete. See the result and the logs.");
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
			list.Add("   What changes: " + item.Technical);
			list.Add("   Why: " + item.Goal);
			list.Add("   Benefit (" + item.BenefitText + "): " + item.ExpectedBenefit);
			list.Add("   Possible drawbacks: " + item.SideEffects);
			list.Add("   " + item.RestartText + "  " + item.AdminText);
		}
		list.Add("Before the change, the current state is saved as a backup. Afterwards the value is read again to verify the change, and the result is saved in the logs.");
		list.Add("To undo, turn off the tweak's switch or use the Restore page. The undo is complete for these values.");
		return new ConfirmRequest("Confirm tweaks", (chosen.Count == 1) ? ("Apply \"" + chosen[0].Name + "\"?") : $"Apply {chosen.Count} tweaks?", list, "Apply", hasHigh ? "I understand the effects and risks described above, including the high-risk ones, and want to apply these tweaks." : null);
	}

	public async Task ChangeServiceAsync(GameServiceCardViewModel card, bool start)
	{
		if (!base.Services.Elevation.IsElevated)
		{
			LastResult = "Service control requires running VZN Booster as administrator. Nothing was changed.";
			return;
		}
		string text = (start ? "Start" : "Stop");
		if (!base.Services.Confirm(new ConfirmRequest(text + " service", text + " " + card.Name + "?", new string[4]
		{
			card.Description,
			start ? "Starting the service undoes the stop made for gaming." : card.SideEffect,
			"The startup type is not changed: Windows returns to its original setting after a restart. No security or essential service is in the catalog.",
			"The operation and the verified state are saved in the logs."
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
				base.Services.SetStatus("Restore cancelled. Nothing was changed.");
				return;
			}
			LastResult = card.Name + ": " + tweakOutcome.Message;
			base.Services.SetStatus("Restore complete. See the result and the logs.");
			await RefreshAsync();
		}
		finally
		{
			IsBusy = false;
		}
	}
}

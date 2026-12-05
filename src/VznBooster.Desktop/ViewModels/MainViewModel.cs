using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VznBooster.Core.Settings;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class MainViewModel : ObservableObject
{
	private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["Perfomance"] = "Performance",
		["Desempenho"] = "Performance",
		["Inicialização"] = "Startup",
		["Inicializacao"] = "Startup",
		["Ferramentas"] = "Tools",
		["Restauração"] = "Restore",
		["Restauracao"] = "Restore",
		["Configurações"] = "Settings",
		["Configuracoes"] = "Settings"
	};

	private readonly AppServices _services;

	private readonly List<NavItemViewModel> _all;

	private PageViewModel? _currentPage;

	private string _statusMessage = Loc.T("Status.Ready");

	public IReadOnlyList<NavGroupViewModel> Groups { get; }

	public RelayCommand ToggleSidebarCommand { get; }

	public PageViewModel? CurrentPage
	{
		get
		{
			return _currentPage;
		}
		private set
		{
			SetProperty(ref _currentPage, value, "CurrentPage");
		}
	}

	public string StatusMessage
	{
		get
		{
			return _statusMessage;
		}
		set
		{
			SetProperty(ref _statusMessage, value, "StatusMessage");
		}
	}

	public bool IsSidebarCollapsed => _services.Settings.Current.SidebarCollapsed;

	public bool ReduceAnimations => _services.Settings.Current.ReduceAnimations;

	public bool SmoothScrollEnabled
	{
		get
		{
			if (_services.Settings.Current.SmoothScroll)
			{
				return !_services.Settings.Current.ReduceAnimations;
			}
			return false;
		}
	}

	public string VersionText => Loc.T("Shell.Version", typeof(MainViewModel).Assembly.GetName().Version?.ToString(3) ?? "?");

	public MainViewModel(AppServices services) : base()
	{
		AppServices services2 = services;
		MainViewModel mainViewModel = this;
		_services = services2;
		services2.SetStatus = delegate(string s)
		{
			mainViewModel.StatusMessage = s;
		};
		services2.Navigate = Navigate;
		services2.Settings.Changed += delegate
		{
			mainViewModel.OnPropertyChanged("IsSidebarCollapsed");
			mainViewModel.OnPropertyChanged("ReduceAnimations");
			mainViewModel.OnPropertyChanged("SmoothScrollEnabled");
		};
		ToggleSidebarCommand = new RelayCommand(ToggleSidebar);
		Groups = new List<NavGroupViewModel>
		{
			new NavGroupViewModel("Overview", new NavItemViewModel[2]
			{
				Item("Home", "\ue80f", () => new HomeViewModel(services2)),
				Item("Performance", "\ue9d9", () => new PerformanceViewModel(services2))
			}),
			new NavGroupViewModel("Optimization", new NavItemViewModel[3]
			{
				Item("Network", "\ue774", () => new NetworkViewModel(services2)),
				Item("Cleaner", "\ue74d", () => new CleanerViewModel(services2)),
				Item("Tweaker", "\ue9e9", () => new TweakerViewModel(services2))
			}),
			new NavGroupViewModel("System", new NavItemViewModel[3]
			{
				Item("Hardware", "\ue950", () => new HardwareViewModel(services2)),
				Item("Startup", "\ue7e8", () => new StartupViewModel(services2)),
				Item("Tools", "\ue90f", () => new ToolsViewModel(services2))
			}),
			new NavGroupViewModel("Maintenance", new NavItemViewModel[3]
			{
				Item("Restore", "\ue777", () => new RestoreViewModel(services2)),
				Item("Logs", "\ue8a5", () => new LogsViewModel(services2)),
				Item("Settings", "\ue713", () => new SettingsViewModel(services2))
			})
		};
		_all = Groups.SelectMany((NavGroupViewModel g) => g.Items).ToList();
		_all[0].IsSelected = true;
		string loadWarning = services2.Settings.LoadWarning;
		if (loadWarning != null)
		{
			StatusMessage = loadWarning;
		}
		Loc.LanguageChanged += OnLanguageChanged;
		NavItemViewModel Item(string id, string glyph, Func<PageViewModel> factory)
		{
			return new NavItemViewModel(id, glyph, factory, mainViewModel.OnSelected);
		}
	}

	/// <summary>Stops the active page's timers and sensors before the app exits.</summary>
	public void Shutdown()
	{
		CurrentPage?.OnDeactivated();
	}

	private void OnLanguageChanged()
	{
		foreach (NavGroupViewModel group in Groups)
		{
			group.RefreshLanguage();
		}
		foreach (NavItemViewModel item in _all)
		{
			item.RefreshLanguage();
		}
		OnPropertyChanged("VersionText");
		StatusMessage = Loc.T("Status.Ready");
	}

	private void Navigate(string section)
	{
		string value;
		string id = (Aliases.TryGetValue(section, out value) ? value : section);
		NavItemViewModel navItemViewModel = _all.FirstOrDefault((NavItemViewModel i) => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase));
		if (navItemViewModel != null)
		{
			navItemViewModel.IsSelected = true;
		}
	}

	private void ToggleSidebar()
	{
		try
		{
			_services.Settings.Update((AppSettings s) => s with
			{
				SidebarCollapsed = !s.SidebarCollapsed
			});
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			_services.ReportError(ex);
		}
	}

	private void OnSelected(NavItemViewModel item)
	{
		foreach (NavItemViewModel item2 in _all)
		{
			if (item2 != item)
			{
				item2.IsSelected = false;
			}
		}
		PageViewModel currentPage = CurrentPage;
		PageViewModel page = item.Page;
		if (currentPage != page)
		{
			currentPage?.OnDeactivated();
			CurrentPage = page;
			_services.Privacy.OnNavigated();
			page.OnActivated();
		}
		StatusMessage = Loc.T("Status.Ready");
	}
}

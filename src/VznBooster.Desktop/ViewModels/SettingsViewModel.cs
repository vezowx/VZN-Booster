using System;
using System.IO;
using VznBooster.Core.Privacy;
using VznBooster.Core.Settings;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;
using VznBooster.Desktop.Services;

namespace VznBooster.Desktop.ViewModels;

public sealed class SettingsViewModel : PageViewModel
{
	private readonly WindowsAutoStartService _autoStart = new WindowsAutoStartService();

	private string _revealSecondsText;

	private string _revealSecondsError = string.Empty;

	private string _updateStatusText;

	private bool _updateStatusIsDefault = true;

	private bool _checkingUpdates;

	public SensitiveField SettingsPath { get; }

	public RelayCommand ResetCommand { get; }

	public RelayCommand RestartAsAdminCommand { get; }

	public RelayCommand CheckUpdatesCommand { get; }

	public bool IsElevated => base.Services.Elevation.IsElevated;

	public string ElevationText => Loc.T(IsElevated ? "Settings.Elevation.Admin" : "Settings.Elevation.Standard");

	public string VersionText { get; }

	private AppSettings Current => base.Services.Settings.Current;

	public string UpdateStatusText
	{
		get
		{
			return _updateStatusText;
		}
		private set
		{
			SetProperty(ref _updateStatusText, value, "UpdateStatusText");
		}
	}

	public bool IsLangAuto
	{
		get
		{
			return Current.Language == "auto";
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					Language = "auto"
				});
			}
		}
	}

	public bool IsLangPt
	{
		get
		{
			return Current.Language == "pt-BR";
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					Language = "pt-BR"
				});
			}
		}
	}

	public bool IsLangEn
	{
		get
		{
			return Current.Language == "en";
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					Language = "en"
				});
			}
		}
	}

	public bool IsUpdateAsk
	{
		get
		{
			return Current.UpdateMode == UpdateMode.Ask;
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					UpdateMode = UpdateMode.Ask
				});
			}
		}
	}

	public bool IsUpdateAuto
	{
		get
		{
			return Current.UpdateMode == UpdateMode.Automatic;
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					UpdateMode = UpdateMode.Automatic
				});
			}
		}
	}

	public bool IsUpdateOff
	{
		get
		{
			return Current.UpdateMode == UpdateMode.Disabled;
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					UpdateMode = UpdateMode.Disabled
				});
			}
		}
	}

	public bool StartWithWindows
	{
		get
		{
			return Current.StartWithWindows;
		}
		set
		{
			try
			{
				_autoStart.SetEnabled(value);
				Apply((AppSettings s) => s with
				{
					StartWithWindows = value
				});
				base.Services.SetStatus(Loc.T(value ? "Settings.Status.AutoStartOn" : "Settings.Status.AutoStartOff"));
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) ? 1 : 0) != 0)
			{
				base.Services.ReportError(ex);
			}
		}
	}

	public bool StartMinimized
	{
		get
		{
			return Current.StartMinimized;
		}
		set
		{
			Apply((AppSettings s) => s with
			{
				StartMinimized = value
			});
		}
	}

	public bool CloseToTray
	{
		get
		{
			return Current.CloseToTray;
		}
		set
		{
			Apply((AppSettings s) => s with
			{
				CloseToTray = value
			});
		}
	}

	public bool HideSensitiveData
	{
		get
		{
			return Current.HideSensitiveData;
		}
		set
		{
			Apply((AppSettings s) => s with
			{
				HideSensitiveData = value
			});
		}
	}

	public bool IsAutoHide
	{
		get
		{
			return Current.RevealMode == RevealMode.AutoHideAfterDelay;
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					RevealMode = RevealMode.AutoHideAfterDelay
				});
			}
		}
	}

	public bool IsHideOnLeave
	{
		get
		{
			return Current.RevealMode == RevealMode.HideWhenLeavingSection;
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					RevealMode = RevealMode.HideWhenLeavingSection
				});
			}
		}
	}

	public bool IsKeepSession
	{
		get
		{
			return Current.RevealMode == RevealMode.KeepForSession;
		}
		set
		{
			if (value)
			{
				Apply((AppSettings s) => s with
				{
					RevealMode = RevealMode.KeepForSession
				});
			}
		}
	}

	public string RevealSecondsText
	{
		get
		{
			return _revealSecondsText;
		}
		set
		{
			if (!SetProperty(ref _revealSecondsText, value, "RevealSecondsText"))
			{
				return;
			}
			if (int.TryParse(value, out var seconds) && seconds >= 5 && seconds <= 300)
			{
				RevealSecondsError = string.Empty;
				Apply((AppSettings s) => s with
				{
					RevealSeconds = seconds
				});
			}
			else
			{
				RevealSecondsError = Loc.T("Settings.RevealError");
			}
		}
	}

	public string RevealSecondsError
	{
		get
		{
			return _revealSecondsError;
		}
		private set
		{
			SetProperty(ref _revealSecondsError, value, "RevealSecondsError");
		}
	}

	public bool ReduceAnimations
	{
		get
		{
			return Current.ReduceAnimations;
		}
		set
		{
			Apply((AppSettings s) => s with
			{
				ReduceAnimations = value
			});
		}
	}

	public bool SmoothScroll
	{
		get
		{
			return Current.SmoothScroll;
		}
		set
		{
			Apply((AppSettings s) => s with
			{
				SmoothScroll = value
			});
		}
	}

	public SettingsViewModel(AppServices services) : base("Settings", services)
	{
		AppServices services2 = services;
		_revealSecondsText = services2.Settings.Current.RevealSeconds.ToString();
		SettingsPath = new SensitiveField(services2.Privacy, SensitiveCategory.FilePath, () => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VznBooster", "settings.json"));
		ResetCommand = new RelayCommand(ResetDefaults);
		RestartAsAdminCommand = new RelayCommand(delegate
		{
			AdminFlows.RestartAsAdministrator(services2);
		}, () => !services2.Elevation.IsElevated);
		CheckUpdatesCommand = new RelayCommand(CheckUpdates);
		VersionText = "VZN Booster " + (typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "?");
		_updateStatusText = DefaultUpdateStatus();
		Loc.LanguageChanged += OnLanguageChanged;
	}

	private string DefaultUpdateStatus()
	{
		return Loc.T(base.Services.Updates.IsInstalled ? "Settings.Updates.Installed" : "Settings.Updates.Standalone");
	}

	private void OnLanguageChanged()
	{
		OnPropertyChanged("ElevationText");
		if (_updateStatusIsDefault)
		{
			UpdateStatusText = DefaultUpdateStatus();
		}
	}

	private async void CheckUpdates()
	{
		if (_checkingUpdates)
		{
			return;
		}
		_checkingUpdates = true;
		_updateStatusIsDefault = false;
		UpdateStatusText = Loc.T("Settings.Updates.Checking");
		try
		{
			UpdateStatusText = await UpdateFlows.CheckInteractivelyAsync(base.Services, silentWhenUpToDate: false);
		}
		finally
		{
			_checkingUpdates = false;
		}
	}

	private void Apply(Func<AppSettings, AppSettings> change)
	{
		try
		{
			base.Services.Settings.Update(change);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			base.Services.ReportError(ex);
		}
		RefreshAll();
	}

	private void ResetDefaults()
	{
		try
		{
			_autoStart.SetEnabled(AppSettings.Default.StartWithWindows);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			base.Services.ReportError(ex);
		}
		Apply((AppSettings _) => AppSettings.Default);
		_revealSecondsText = Current.RevealSeconds.ToString();
		RevealSecondsError = string.Empty;
		OnPropertyChanged("RevealSecondsText");
		base.Services.SetStatus(Loc.T("Settings.Status.Reset"));
	}

	private void RefreshAll()
	{
		OnPropertyChanged("StartWithWindows");
		OnPropertyChanged("StartMinimized");
		OnPropertyChanged("CloseToTray");
		OnPropertyChanged("HideSensitiveData");
		OnPropertyChanged("IsAutoHide");
		OnPropertyChanged("IsHideOnLeave");
		OnPropertyChanged("IsKeepSession");
		OnPropertyChanged("ReduceAnimations");
		OnPropertyChanged("SmoothScroll");
		OnPropertyChanged("IsUpdateAsk");
		OnPropertyChanged("IsUpdateAuto");
		OnPropertyChanged("IsUpdateOff");
		OnPropertyChanged("IsLangAuto");
		OnPropertyChanged("IsLangPt");
		OnPropertyChanged("IsLangEn");
	}
}

using System.IO;
using System.Windows;
using System.Windows.Threading;
using VznBooster.Core.Backup;
using VznBooster.Core.Commands;
using VznBooster.Core.Dns;
using VznBooster.Core.Logging;
using VznBooster.Core.Networking;
using VznBooster.Core.Privacy;
using VznBooster.Core.Settings;
using VznBooster.Core.Startup;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Services;
using VznBooster.Desktop.ViewModels;
using VznBooster.Desktop.Views;

namespace VznBooster.Desktop;

public partial class App : Application
{
	/// <summary>%LOCALAPPDATA%\VznBooster: settings, logs and backups.</summary>
	public static string DataDirectory { get; } =
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VznBooster");

	private MainViewModel? _mainViewModel;

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		DispatcherUnhandledException += OnDispatcherUnhandledException;
		TaskScheduler.UnobservedTaskException += (_, args) =>
		{
			LogCrash(args.Exception);
			args.SetObserved();
		};

		var settings = new SettingsService(new SettingsStore(Path.Combine(DataDirectory, "settings.json")));
		Loc.Instance.SetLanguage(settings.Current.Language);
		settings.Changed += () => Loc.Instance.SetLanguage(settings.Current.Language);

		RemoveLegacyLicenseFile();

		var privacy = new PrivacyService(settings);
		var log = new JsonlOperationLog(Path.Combine(DataDirectory, "logs", "operations.jsonl"));
		var backups = new BackupStore(Path.Combine(DataDirectory, "backups"));
		var hardwareInfo = new TweakHardwareInfoProvider();
		var elevation = new ElevationService();
		var tweaks = new TweakEngine(new CurrentUserRegistry(), backups, log, null, hardwareInfo.Get, () => elevation.IsElevated);
		var updates = new UpdateService();
		var executor = new SystemOperationExecutor(new ProcessCommandRunner(), log, () => elevation.IsElevated);
		var dns = new DnsChangeService(executor, backups, new SystemAdapterSource());
		var startupRegistry = new WindowsStartupRegistry();
		var startup = new StartupEngine(
			startupRegistry,
			new StartupEnumerator(startupRegistry, null, Environment.GetFolderPath(Environment.SpecialFolder.Startup)),
			backups,
			log);

		var services = new AppServices(settings, privacy, log, backups, tweaks, elevation, dns, startup, updates)
		{
			ReportError = ShowError
		};
		services.ReportBackgroundError = ex =>
		{
			LogCrash(ex);
			services.SetStatus(Loc.T("App.MonitorError", LogRedactor.Redact(DataMasker.MaskPath(ex.Message, Environment.UserName), out _)));
		};

		_mainViewModel = new MainViewModel(services);
		var window = new MainWindow { DataContext = _mainViewModel };
		services.Confirm = request => new ConfirmDialog(request) { Owner = window }.ShowDialog() == true;

		try
		{
			new WindowsAutoStartService().SetEnabled(settings.Current.StartWithWindows);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
		{
			LogCrash(ex);
		}

		MainWindow = window;
		ShutdownMode = ShutdownMode.OnMainWindowClose;
		window.Show();
		if (settings.Current.StartMinimized)
		{
			window.WindowState = WindowState.Minimized;
		}
		_ = AutoCheckForUpdatesAsync(services);
	}

	private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
	{
		LogCrash(args.Exception);
		ShowError(args.Exception);
		args.Handled = true;
	}

	/// <summary>Older builds stored an activation key here. Licensing is gone, so the file is no longer needed.</summary>
	private static void RemoveLegacyLicenseFile()
	{
		try
		{
			string path = Path.Combine(DataDirectory, "license.dat");
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			LogCrash(ex);
		}
	}

	private static async Task AutoCheckForUpdatesAsync(AppServices services)
	{
		try
		{
			await Task.Delay(TimeSpan.FromSeconds(8));
			await UpdateFlows.CheckInteractivelyAsync(services, silentWhenUpToDate: true);
		}
		catch (Exception ex)
		{
			// Update checks are optional. A failure must never affect normal use.
			LogCrash(ex);
		}
	}

	private static void ShowError(Exception ex)
	{
		LogCrash(ex);
		string text = LogRedactor.Redact(DataMasker.MaskPath(ex.Message, Environment.UserName), out _);
		MessageBox.Show(Loc.T("App.Error", text, ex.GetType().Name), "VZN Booster", MessageBoxButton.OK, MessageBoxImage.Exclamation);
	}

	internal static void LogCrash(Exception ex)
	{
		try
		{
			string dir = Path.Combine(DataDirectory, "logs");
			Directory.CreateDirectory(dir);
			File.AppendAllText(Path.Combine(dir, "crash.log"), $"[{DateTimeOffset.Now:O}] {ex}{Environment.NewLine}{Environment.NewLine}");
		}
		catch (Exception inner) when (inner is IOException or UnauthorizedAccessException)
		{
			// Nowhere left to report this. Ignore.
		}
	}

	protected override void OnExit(ExitEventArgs e)
	{
		_mainViewModel?.Shutdown();
		base.OnExit(e);
	}
}

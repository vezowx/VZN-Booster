using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using PWFAuth;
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
	private LicenseService? _license;

	protected override async void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		base.ShutdownMode = ShutdownMode.OnExplicitShutdown;
		base.DispatcherUnhandledException += delegate(object _, DispatcherUnhandledExceptionEventArgs args)
		{
			LogCrash(args.Exception);
			ShowError(args.Exception);
			args.Handled = true;
		};
		string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VznBooster");
		SettingsService settings = new SettingsService(new SettingsStore(Path.Combine(baseDir, "settings.json")));
		Loc.Instance.SetLanguage(settings.Current.Language);
		settings.Changed += delegate
		{
			Loc.Instance.SetLanguage(settings.Current.Language);
		};
		_license = new LicenseService(baseDir);
		_license.Client.SessionEnded += delegate(object? _, SessionEndedEventArgs args)
		{
			SessionEndedEventArgs args2 = args;
			base.Dispatcher.Invoke(delegate
			{
				MessageBox.Show(args2.Message, Loc.T("Lic.SessionTitle"), MessageBoxButton.OK, MessageBoxImage.Exclamation);
				Shutdown();
			});
		};
		if (!(await EnsureLicensedAsync(_license)))
		{
			Shutdown();
			return;
		}
		PrivacyService privacy = new PrivacyService(settings);
		JsonlOperationLog log = new JsonlOperationLog(Path.Combine(baseDir, "logs", "operations.jsonl"));
		BackupStore backups = new BackupStore(Path.Combine(baseDir, "backups"));
		TweakHardwareInfoProvider @object = new TweakHardwareInfoProvider();
		TweakEngine tweaks = new TweakEngine(new CurrentUserRegistry(), backups, log, null, @object.Get);
		ElevationService elevation = new ElevationService();
		UpdateService updates = new UpdateService();
		DnsChangeService dns = new DnsChangeService(new SystemOperationExecutor(new ProcessCommandRunner(), log, () => elevation.IsElevated), backups, new SystemAdapterSource());
		WindowsStartupRegistry registry = new WindowsStartupRegistry();
		StartupEngine startup = new StartupEngine(registry, new StartupEnumerator(registry, null, Environment.GetFolderPath(Environment.SpecialFolder.Startup)), backups, log);
		AppServices appServices = new AppServices(settings, privacy, log, backups, tweaks, elevation, dns, startup, updates)
		{
			ReportError = ShowError
		};
		MainWindow window = new MainWindow
		{
			DataContext = new MainViewModel(appServices)
		};
		appServices.Confirm = (ConfirmRequest request) => new ConfirmDialog(request)
		{
			Owner = window
		}.ShowDialog().GetValueOrDefault();
		try
		{
			new WindowsAutoStartService().SetEnabled(settings.Current.StartWithWindows);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			ShowError(ex);
		}
		base.MainWindow = window;
		base.ShutdownMode = ShutdownMode.OnMainWindowClose;
		window.Show();
		if (settings.Current.StartMinimized)
		{
			window.WindowState = WindowState.Minimized;
		}
		AutoCheckForUpdatesAsync(appServices);
	}

	private static async Task<bool> EnsureLicensedAsync(LicenseService license)
	{
		string aviso = null;
		string salva = license.LoadSavedKey();
		if (salva != null)
		{
			try
			{
				var (flag, text) = await license.LoginAsync(salva, (string _) => false);
				if (flag)
				{
					return true;
				}
				aviso = text;
			}
			catch (Exception ex)
			{
				LogCrash(ex);
				aviso = Loc.T("Lic.NoConnection");
			}
		}
		return new LicenseWindow(license, salva, aviso).ShowDialog().GetValueOrDefault();
	}

	private static async Task AutoCheckForUpdatesAsync(AppServices services)
	{
		await Task.Delay(TimeSpan.FromSeconds(8.0));
		try
		{
			await UpdateFlows.CheckInteractivelyAsync(services, silentWhenUpToDate: true);
		}
		catch (Exception ex)
		{
			LogCrash(ex);
		}
	}

	private static void ShowError(Exception ex)
	{
		bool changed;
		string text = LogRedactor.Redact(DataMasker.MaskPath(ex.Message, Environment.UserName), out changed);
		MessageBox.Show(Loc.T("App.Error", text, ex.GetType().Name), "VZN Booster", MessageBoxButton.OK, MessageBoxImage.Exclamation);
	}

	private static void LogCrash(Exception ex)
	{
		try
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VznBooster", "logs");
			Directory.CreateDirectory(text);
			File.AppendAllText(Path.Combine(text, "crash.log"), $"[{DateTimeOffset.Now:O}] {ex}{Environment.NewLine}{Environment.NewLine}");
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	protected override void OnExit(ExitEventArgs e)
	{
		_license?.Dispose();
		base.OnExit(e);
	}

}

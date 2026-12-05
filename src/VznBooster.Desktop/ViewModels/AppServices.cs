using System;
using VznBooster.Core.Backup;
using VznBooster.Core.Dns;
using VznBooster.Core.Logging;
using VznBooster.Core.Startup;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Services;

namespace VznBooster.Desktop.ViewModels;

public sealed class AppServices
{
	public BackupStore Backups { get; }

	public TweakEngine Tweaks { get; }

	public ElevationService Elevation { get; }

	public DnsChangeService Dns { get; }

	public StartupEngine Startup { get; }

	public UpdateService Updates { get; }

	public SettingsService Settings { get; }

	public PrivacyService Privacy { get; }

	public IOperationLog Log { get; }

	public Action<string> SetStatus { get; set; } = delegate
	{
	};


	public Action<Exception> ReportError { get; set; } = delegate
	{
	};


	/// <summary>Errors from background work such as live monitoring: logged and shown in the status bar, never as a dialog.</summary>
	public Action<Exception> ReportBackgroundError { get; set; } = delegate
	{
	};


	public Action<string> Navigate { get; set; } = delegate
	{
	};


	public Func<ConfirmRequest, bool> Confirm { get; set; } = (ConfirmRequest _) => false;


	public long? LastCleanerEstimateBytes { get; set; }

	public AppServices(SettingsService settings, PrivacyService privacy, IOperationLog log, BackupStore backups, TweakEngine tweaks, ElevationService elevation, DnsChangeService dns, StartupEngine startup, UpdateService updates)
	{
		Settings = settings;
		Privacy = privacy;
		Log = log;
		Backups = backups;
		Tweaks = tweaks;
		Elevation = elevation;
		Dns = dns;
		Startup = startup;
		Updates = updates;
	}
}

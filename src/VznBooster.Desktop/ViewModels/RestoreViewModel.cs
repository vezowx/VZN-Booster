using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Backup;
using VznBooster.Core.Commands;
using VznBooster.Core.Dns;
using VznBooster.Core.Privacy;
using VznBooster.Core.Restore;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class RestoreViewModel : PageViewModel
{
	private bool _isBusy;

	private string _info = "Loading backups…";

	private readonly RestorePointService _restorePoints;

	private string _restorePointResult = string.Empty;

	public AsyncRelayCommand CreateRestorePointCommand { get; }

	public RelayCommand RestartAsAdminCommand { get; }

	public bool ShowAdminNotice => !base.Services.Elevation.IsElevated;

	public string RestorePointResult
	{
		get
		{
			return _restorePointResult;
		}
		private set
		{
			if (SetProperty(ref _restorePointResult, value, "RestorePointResult"))
			{
				OnPropertyChanged("HasRestorePointResult");
			}
		}
	}

	public bool HasRestorePointResult => _restorePointResult.Length > 0;

	public ObservableCollection<BackupRowViewModel> Rows { get; } = new ObservableCollection<BackupRowViewModel>();


	public AsyncRelayCommand RefreshCommand { get; }

	public string Info
	{
		get
		{
			return _info;
		}
		private set
		{
			SetProperty(ref _info, value, "Info");
		}
	}

	public RestoreViewModel(AppServices services) : base("Restore", services)
	{
		AppServices services2 = services;
		RestoreViewModel restoreViewModel = this;
		RefreshCommand = new AsyncRelayCommand(RefreshAsync, services2.ReportError, () => !restoreViewModel._isBusy);
		_restorePoints = new RestorePointService(new SystemOperationExecutor(new ProcessCommandRunner(), services2.Log, () => services2.Elevation.IsElevated));
		CreateRestorePointCommand = new AsyncRelayCommand(CreateRestorePointAsync, services2.ReportError, () => !restoreViewModel._isBusy);
		RestartAsAdminCommand = new RelayCommand(delegate
		{
			AdminFlows.RestartAsAdministrator(services2);
		});
	}

	private async Task CreateRestorePointAsync()
	{
		ConfirmRequest arg = new ConfirmRequest("Windows restore point", "Create a Windows restore point now?", new string[4] { "A restore point named \"VZN Booster\" is created on the Windows drive with the built-in feature (Checkpoint-Computer).", "Requires administrator rights and System Protection turned on. Windows usually allows one restore point every 24 hours.", "A restore point does NOT cover every file, application or setting. Tweaker changes keep using their own backups.", "The result is verified by counting restore points before and after, and saved in the logs." }, "Create point");
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus("No restore point was created.");
			return;
		}
		_isBusy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			base.Services.SetStatus("Creating restore point…");
			RestorePointOutcome restorePointOutcome = await _restorePoints.CreateAsync(userConfirmed: true);
			RestorePointResult = restorePointOutcome.Message;
			base.Services.SetStatus(restorePointOutcome.Success ? "Restore point created." : "The restore point was not created.");
		}
		finally
		{
			_isBusy = false;
			CommandManager.InvalidateRequerySuggested();
		}
	}

	public override void OnActivated()
	{
		RefreshCommand.Execute(null);
	}

	private async Task RefreshAsync()
	{
		IReadOnlyList<BackupRecord> readOnlyList = await base.Services.Backups.ListAsync();
		Rows.Clear();
		foreach (BackupRecord item in readOnlyList)
		{
			Rows.Add(ToRow(item));
		}
		Info = ((readOnlyList.Count == 0) ? "No backups yet. A backup is created automatically before each change." : $"{readOnlyList.Count} backup(s), newest first.");
	}

	private BackupRowViewModel ToRow(BackupRecord rec)
	{
		string time = rec.CreatedUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
		if (rec.Operation == "dns.apply")
		{
			rec.Before.TryGetValue("source", out string value);
			rec.Before.TryGetValue("staticServers", out string value2);
			rec.Before.TryGetValue("adapterName", out string value3);
			rec.Before.TryGetValue("profile", out string value4);
			string text = ((value == "Automatic") ? "automatic (DHCP)" : ((!(value == "Static")) ? "unknown" : ("manual — " + string.Join(", ", from x in (value2 ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)
				select base.Services.Privacy.Display(SensitiveCategory.IpAddress, x)))));
			string text2 = text;
			bool flag = rec.Status.StartsWith("Applied", StringComparison.Ordinal);
			string dnsId = rec.Id;
			string label = value3 ?? "adaptador";
			ICommand restoreCommand = new AsyncRelayCommand(() => RestoreDnsAsync(dnsId, label), base.Services.ReportError, () => !_isBusy);
			return new BackupRowViewModel(rec.Id, time, "DNS — " + label, rec.Status, "Low", "None", "Previous DNS: " + text2 + "\nProfile applied: " + (value4 ?? "?"), flag, flag ? "Requires administrator rights to restore." : "This backup can no longer be restored (already undone or failed).", restoreCommand);
		}
		if (rec.Operation == "startup.change")
		{
			rec.Before.TryGetValue("name", out string value5);
			rec.Before.TryGetValue("source", out string value6);
			bool flag2 = rec.Before.GetValueOrDefault("wasEnabled") == bool.TrueString;
			bool flag3 = rec.Status.StartsWith("Applied", StringComparison.Ordinal);
			string startupId = rec.Id;
			string startupTitle = "Startup: " + (value5 ?? "entry");
			ICommand restoreCommand2 = new AsyncRelayCommand(async delegate
			{
				_isBusy = true;
				CommandManager.InvalidateRequerySuggested();
				try
				{
					TweakOutcome tweakOutcome = await TweakFlows.RestoreWithPromptsAsync(base.Services, startupId, startupTitle, (string b, bool c, bool o) => base.Services.Startup.RestoreAsync(b, c, o));
					base.Services.SetStatus(((object)tweakOutcome == null) ? "Restore cancelled. Nothing was changed." : (startupTitle + ": " + tweakOutcome.Message));
					await RefreshAsync();
				}
				finally
				{
					_isBusy = false;
					CommandManager.InvalidateRequerySuggested();
				}
			}, base.Services.ReportError, () => !_isBusy);
			return new BackupRowViewModel(rec.Id, time, startupTitle, rec.Status, "Low", "Next sign-in", $"Source: {value6 ?? "?"}\nPrevious state: {(flag2 ? "enabled" : "disabled")} → after: {(flag2 ? "disabled" : "enabled")}", flag3, flag3 ? string.Empty : "This backup can no longer be restored (already undone or failed).", restoreCommand2);
		}
		if (rec.Operation != "tweak.apply")
		{
			return new BackupRowViewModel(rec.Id, time, rec.Operation, rec.Status, "—", "—", "Details are not shown for this backup type.", canRestore: false, string.Empty, new RelayCommand(delegate
			{
			}));
		}
		rec.Before.TryGetValue("tweakName", out string value7);
		rec.Before.TryGetValue("tweakId", out string value8);
		rec.Before.TryGetValue("risk", out string value9);
		rec.Before.TryGetValue("restart", out string value10);
		TweakDefinition tweakDefinition = ((value8 == null) ? null : TweakCatalog.Find(value8));
		List<string> list = new List<string>();
		int num = 0;
		while (rec.Before.ContainsKey($"reg.{num}.name"))
		{
			string value11 = rec.Before[$"reg.{num}.name"];
			string value12 = Describe(rec.Before.GetValueOrDefault($"reg.{num}.before"));
			IReadOnlyDictionary<string, string> after = rec.After;
			string value13 = ((after != null) ? Describe(after.GetValueOrDefault($"reg.{num}.after")) : "—");
			list.Add($"{value11}: before {value12} → after {value13}");
			num++;
		}
		bool flag4 = (object)tweakDefinition != null && rec.Status.StartsWith("Applied", StringComparison.Ordinal);
		string riskText = value9 switch
		{
			"Low" => "Low", 
			"Moderate" => "Moderate", 
			"High" => "High", 
			_ => "—", 
		};
		string restartText = value10 switch
		{
			"SignOut" => "Sign out", 
			"Restart" => "Restart", 
			"None" => "None", 
			_ => "—", 
		};
		string title = value7 ?? "Tweak";
		string id = rec.Id;
		ICommand restoreCommand3 = new AsyncRelayCommand(() => RestoreAsync(id, title), base.Services.ReportError, () => !_isBusy);
		return new BackupRowViewModel(rec.Id, time, title, rec.Status, riskText, restartText, string.Join("\n", list), flag4, flag4 ? string.Empty : "This backup can no longer be restored (already undone, failed, or the tweak left the catalog).", restoreCommand3);
	}

	private async Task RestoreDnsAsync(string backupId, string label)
	{
		if (!base.Services.Elevation.IsElevated)
		{
			base.Services.SetStatus("Restoring the DNS requires administrator rights. Restart VZN Booster as administrator (Settings > Permissions).");
			return;
		}
		ConfirmRequest arg = new ConfirmRequest("Restore DNS", "Restore the previous DNS for adapter \"" + label + "\"?", new string[2] { "The previous mode is restored: automatic (DHCP) or the manual servers that were set.", "The result is verified and saved in the logs." }, "Restore DNS");
		if (!base.Services.Confirm(arg))
		{
			return;
		}
		_isBusy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			DnsChangeOutcome dnsChangeOutcome = await base.Services.Dns.RestoreAsync(backupId, userConfirmed: true);
			base.Services.SetStatus(dnsChangeOutcome.Message);
			await RefreshAsync();
		}
		finally
		{
			_isBusy = false;
			CommandManager.InvalidateRequerySuggested();
		}
	}

	private static string Describe(string? encoded)
	{
		if (encoded == null)
		{
			return "—";
		}
		try
		{
			return ValueSnapshot.Decode(encoded).Describe();
		}
		catch (FormatException)
		{
			return "unreadable";
		}
	}

	private async Task RestoreAsync(string backupId, string title)
	{
		_isBusy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			TweakOutcome tweakOutcome = await TweakFlows.RestoreWithPromptsAsync(base.Services, backupId, title);
			base.Services.SetStatus(((object)tweakOutcome == null) ? "Restore cancelled. Nothing was changed." : (title + ": " + tweakOutcome.Message));
			await RefreshAsync();
		}
		finally
		{
			_isBusy = false;
			CommandManager.InvalidateRequerySuggested();
		}
	}
}

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Privacy;
using VznBooster.Core.Startup;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class StartupViewModel : PageViewModel
{
	private const string SecurityAck = "I understand this item looks security-related and I want to disable it anyway.";

	private bool _busy;

	private string _summary = "Loading…";

	private string _lastResult = string.Empty;

	public SensitiveField PathsField { get; }

	public ObservableCollection<StartupEntryRow> Rows { get; } = new ObservableCollection<StartupEntryRow>();


	public AsyncRelayCommand RefreshCommand { get; }

	public string Summary
	{
		get
		{
			return _summary;
		}
		private set
		{
			SetProperty(ref _summary, value, "Summary");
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

	public StartupViewModel(AppServices services)
		: base("Startup", services)
	{
		PathsField = new SensitiveField(services.Privacy, SensitiveCategory.FilePath, () => (string?)null);
		services.Privacy.Changed += delegate
		{
			foreach (StartupEntryRow row in Rows)
			{
				row.RefreshText();
			}
		};
		RefreshCommand = new AsyncRelayCommand(RefreshAsync, services.ReportError, () => !_busy);
	}

	public override void OnActivated()
	{
		RefreshCommand.Execute(null);
	}

	private async Task RefreshAsync()
	{
		IReadOnlyList<StartupEntry> readOnlyList = await Task.Run(() => base.Services.Startup.Enumerate());
		Rows.Clear();
		foreach (StartupEntry e2 in readOnlyList)
		{
			StartupEntryRow row = null;
			AsyncRelayCommand toggleCommand = new AsyncRelayCommand(() => ToggleAsync(row), base.Services.ReportError, () => !_busy && e2.CanChange);
			row = new StartupEntryRow(e2, base.Services, toggleCommand);
			Rows.Add(row);
		}
		int num = readOnlyList.Count((StartupEntry e) => e.Enabled);
		int num2 = readOnlyList.Count((StartupEntry e) => e.ExecutablePath != null && !e.ExecutableExists);
		Summary = ((readOnlyList.Count == 0) ? "No startup entries found." : ($"{readOnlyList.Count} entr(ies): {num} enabled, {readOnlyList.Count - num} disabled" + ((num2 > 0) ? $". {num2} point to an executable that no longer exists." : ".")));
		CommandManager.InvalidateRequerySuggested();
	}

	private async Task ToggleAsync(StartupEntryRow row)
	{
		StartupEntry entry = row.Entry;
		bool flag = !entry.Enabled;
		List<string> list = new List<string>
		{
			flag ? ("Enables the entry \"" + entry.Name + "\": the program starts with Windows again.") : ("Disables the entry \"" + entry.Name + "\": the program will NOT start with Windows, but stays installed and can be opened manually."),
			"How it works: the entry is marked as disabled in the same place Task Manager uses. No file or entry is deleted.",
			$"Source: {entry.SourceText}. Publisher: {row.PublisherText}.",
			"Needs no administrator rights or restart. It takes effect at the next sign-in.",
			"If this item is a security tool (antivirus, firewall) or an accessibility tool, keep it enabled.",
			"Before the change, the current state is saved as a backup. Afterwards the value is read again to verify it, and the result goes to the logs. To undo: \"Restore\"."
		};
		if (row.Broken)
		{
			list.Insert(1, "Note: this entry's executable was not found. It may be broken (program removed).");
		}
		bool flag2 = !flag && entry.LooksSecurityRelated;
		ConfirmRequest arg = new ConfirmRequest(flag ? "Enable at startup" : "Disable at startup", (flag ? "Enable" : "Disable") + " \"" + entry.Name + "\" at startup?", list, flag ? "Enable" : "Disable", flag2 ? "I understand this item looks security-related and I want to disable it anyway." : null);
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus("Nothing was changed.");
			return;
		}
		_busy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			TweakOutcome tweakOutcome = await base.Services.Startup.SetEnabledAsync(entry.Id, flag, userConfirmed: true, flag2);
			LastResult = entry.Name + ": " + tweakOutcome.Message;
			base.Services.SetStatus(tweakOutcome.IsSuccess ? "Change complete." : "The change did not complete.");
		}
		finally
		{
			_busy = false;
		}
		await RefreshAsync();
	}
}

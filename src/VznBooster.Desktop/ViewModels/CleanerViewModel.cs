using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Cleaning;
using VznBooster.Desktop.Helpers;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class CleanerViewModel : PageViewModel
{
	private const string AdvancedAck = "I understand the impact described above and want to clean the selected advanced categories too.";

	private readonly CleanScanner _scanner = new CleanScanner();

	private readonly CleanExecutor _executor;

	private CancellationTokenSource? _cts;

	private bool _isBusy;

	private bool _hasScan;

	private string _summary = "Select categories and click Scan. Scanning deletes nothing.";

	private string _resultSummary = string.Empty;

	public RelayCommand RestartAsAdminCommand { get; }

	public bool ShowAdminNotice => !base.Services.Elevation.IsElevated;

	public ObservableCollection<CleanGroupViewModel> Groups { get; } = new ObservableCollection<CleanGroupViewModel>();


	public ObservableCollection<CleanResultRow> Results { get; } = new ObservableCollection<CleanResultRow>();


	public AsyncRelayCommand ScanCommand { get; }

	public AsyncRelayCommand CleanCommand { get; }

	public RelayCommand CancelCommand { get; }

	public RelayCommand SelectAllCommand { get; }

	public RelayCommand DeselectAllCommand { get; }

	public bool IsBusy
	{
		get
		{
			return _isBusy;
		}
		private set
		{
			SetProperty(ref _isBusy, value, "IsBusy");
		}
	}

	public bool HasScan
	{
		get
		{
			return _hasScan;
		}
		private set
		{
			SetProperty(ref _hasScan, value, "HasScan");
		}
	}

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

	public string ResultSummary
	{
		get
		{
			return _resultSummary;
		}
		private set
		{
			SetProperty(ref _resultSummary, value, "ResultSummary");
		}
	}

	public bool HasResults => Results.Count > 0;

	private IEnumerable<CleanCategoryRow> AllRows => Groups.SelectMany((CleanGroupViewModel g) => g.Rows);

	public CleanerViewModel(AppServices services) : base("Cleaner", services)
	{
		AppServices services2 = services;
		CleanerViewModel cleanerViewModel = this;
		CleanEnvironment env = CleanEnvironment.FromSystem();
		_executor = new CleanExecutor(env, services2.Log);
		List<CleanCategoryRow> source = (from c in CleanCategoryCatalog.Build(env)
			select new CleanCategoryRow(c)).ToList();
		foreach (string group in CleanGroups.Order)
		{
			List<CleanCategoryRow> list = source.Where((CleanCategoryRow r) => r.Category.Group == group).ToList();
			if (list.Count > 0)
			{
				Groups.Add(new CleanGroupViewModel(group, list));
			}
		}
		ScanCommand = new AsyncRelayCommand(ScanAsync, services2.ReportError);
		CleanCommand = new AsyncRelayCommand(CleanAsync, services2.ReportError, () => cleanerViewModel.HasScan);
		CancelCommand = new RelayCommand(delegate
		{
			cleanerViewModel._cts?.Cancel();
		}, () => cleanerViewModel.IsBusy);
		SelectAllCommand = new RelayCommand(delegate
		{
			cleanerViewModel.SetAllSelected(selected: true);
		}, () => !cleanerViewModel.IsBusy);
		DeselectAllCommand = new RelayCommand(delegate
		{
			cleanerViewModel.SetAllSelected(selected: false);
		}, () => !cleanerViewModel.IsBusy);
		RestartAsAdminCommand = new RelayCommand(delegate
		{
			AdminFlows.RestartAsAdministrator(services2);
		});
	}

	private void SetAllSelected(bool selected)
	{
		foreach (CleanCategoryRow allRow in AllRows)
		{
			allRow.IsSelected = selected;
		}
		int value = AllRows.Count();
		Summary = (selected ? $"{value} categor(ies) selected. Review the warnings and click Scan." : "All categories were cleared.");
		base.Services.SetStatus(selected ? "All categories selected." : "All categories cleared.");
	}

	private async Task ScanAsync()
	{
		List<CleanCategoryRow> rows = AllRows.Where((CleanCategoryRow r) => r.IsSelected).ToList();
		if (rows.Count == 0)
		{
			Summary = "Select at least one category.";
			return;
		}
		using CancellationTokenSource cts = new CancellationTokenSource();
		_cts = cts;
		IsBusy = true;
		foreach (CleanCategoryRow item in rows)
		{
			item.MarkWaiting();
		}
		try
		{
			Progress<string> progress = new Progress<string>(delegate(string name)
			{
				base.Services.SetStatus("Scanning: " + name);
			});
			IReadOnlyList<CategoryScanResult> obj = await _scanner.ScanAsync(rows.Select((CleanCategoryRow r) => r.Category).ToList(), progress, cts.Token);
			long num = 0L;
			int num2 = 0;
			foreach (CategoryScanResult res in obj)
			{
				rows.First((CleanCategoryRow x) => x.Category.Id == res.Category.Id).ApplyScan(res);
				num += res.TotalBytes;
				num2 += res.ItemCount;
			}
			HasScan = true;
			base.Services.LastCleanerEstimateBytes = num;
			Summary = $"Estimate: {ByteFormatter.Format(num)} in {num2} item(s) in the scanned categories. " + "Nothing was deleted. Review the selection and use \"Clean selected\" to continue.";
			base.Services.SetStatus("Scan complete.");
		}
		catch (OperationCanceledException)
		{
			foreach (CleanCategoryRow item2 in rows)
			{
				item2.ResetScan("Scan cancelled");
			}
			Summary = "Scan cancelled.";
			base.Services.SetStatus("Scan cancelled.");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}

	private async Task CleanAsync()
	{
		List<CleanCategoryRow> chosen = AllRows.Where((CleanCategoryRow r) => r.IsSelected && r.Scanned && r.ItemCount > 0).ToList();
		if (chosen.Count == 0)
		{
			Summary = "Nothing to clean: scan and select at least one category that has items.";
			return;
		}
		List<CleanCategoryRow> list = chosen.Where((CleanCategoryRow r) => r.Category.Risk == CleanRisk.Advanced).ToList();
		if (!base.Services.Confirm(BuildConfirmation(chosen, list.Count > 0)))
		{
			Summary = "Cleanup cancelled before it started. Nothing was deleted.";
			base.Services.SetStatus("Cleanup cancelled.");
			return;
		}
		using CancellationTokenSource cts = new CancellationTokenSource();
		_cts = cts;
		IsBusy = true;
		Results.Clear();
		ResultSummary = string.Empty;
		OnPropertyChanged("HasResults");
		try
		{
			Progress<CleanProgress> progress = new Progress<CleanProgress>(delegate(CleanProgress p)
			{
				base.Services.SetStatus($"Cleaning: {p.Category}, {p.FilesDeleted} removed, {ByteFormatter.Format(p.BytesDeleted)}");
			});
			CleanReport cleanReport = await _executor.CleanAsync(chosen.Select((CleanCategoryRow r) => r.Category.Id).ToList(), userConfirmed: true, progress, cts.Token, list.Select((CleanCategoryRow r) => r.Category.Id).ToList());
			ShowReport(cleanReport, chosen);
			foreach (CleanCategoryRow item in chosen)
			{
				item.ResetScan("Scan again to refresh");
			}
			HasScan = AllRows.Any((CleanCategoryRow r) => r.Scanned);
			base.Services.LastCleanerEstimateBytes = null;
			base.Services.SetStatus(cleanReport.Cancelled ? "Cleanup stopped." : "Cleanup complete.");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}

	private static ConfirmRequest BuildConfirmation(List<CleanCategoryRow> chosen, bool hasAdvanced)
	{
		List<string> list = new List<string> { "Items in the categories below will be deleted permanently (sizes are scan estimates):" };
		foreach (CleanCategoryRow item in chosen)
		{
			string text = $"• {item.Name} — {item.ItemCount} item(ns), {ByteFormatter.Format(item.TotalBytes)} [{item.RiskText}]";
			if (item.HasWarning)
			{
				text = text + "\n   Note: " + item.Warning;
			}
			list.Add(text);
		}
		list.Add("Deleting cannot be undone. Files do not go to the Recycle Bin and this app cannot restore them.");
		list.Add("Files that are in use, read-only or access-denied are skipped. No program is closed.");
		if (chosen.Any((CleanCategoryRow r) => r.Category.NeedsAppClosed))
		{
			list.Add("Browser categories are skipped while the browser is open. Passwords, cookies, sessions, history, bookmarks and extensions are not touched.");
		}
		if (chosen.Any((CleanCategoryRow r) => r.Category.NeedsAdmin))
		{
			list.Add("Some categories usually require administrator rights. Without them, protected items are skipped and counted in the result.");
		}
		list.Add("You can cancel while it runs. Anything already deleted stays deleted.");
		return new ConfirmRequest("Confirm cleanup", "Clean the selected categories?", list, "Clean now", hasAdvanced ? "I understand the impact described above and want to clean the selected advanced categories too." : null);
	}

	private void ShowReport(CleanReport report, List<CleanCategoryRow> chosen)
	{
		if (!report.Executed)
		{
			ResultSummary = report.RefusalReason ?? "The cleanup did not run.";
			return;
		}
		long num = 0L;
		int num2 = 0;
		int num3 = 0;
		foreach (CategoryCleanResult result in report.Results)
		{
			num += result.BytesDeleted;
			num2 += result.FilesDeleted;
			num3 += result.FilesSkipped;
			Results.Add(new CleanResultRow(result.Category.Name, StatusText(result.Status), $"{result.FilesDeleted} removed, {result.FilesSkipped} skipped, {ByteFormatter.Format(result.BytesDeleted)} removed. {result.Message}"));
		}
		OnPropertyChanged("HasResults");
		long bytes = chosen.Sum((CleanCategoryRow r) => r.TotalBytes);
		long? freeSpaceDeltaBytes = report.FreeSpaceDeltaBytes;
		object obj;
		if (freeSpaceDeltaBytes.HasValue)
		{
			long valueOrDefault = freeSpaceDeltaBytes.GetValueOrDefault();
			obj = "Measured change in free space on the affected drives: " + ((valueOrDefault >= 0) ? "+" : "-") + ByteFormatter.Format(Math.Abs(valueOrDefault)) + " (includes any other activity on the PC in the same period).";
		}
		else
		{
			obj = "The change in free space could not be measured.";
		}
		string value = (string)obj;
		ResultSummary = $"Estimated before: {ByteFormatter.Format(bytes)}. Actually removed: {ByteFormatter.Format(num)} in {num2} item(s). {num3} skipped. {value}" + (report.Cancelled ? " The cleanup stopped before it finished." : string.Empty);
		Summary = "Cleanup finished. The result is below and was saved in the logs.";
	}

	private static string StatusText(CleanStatus s)
	{
		return s switch
		{
			CleanStatus.Cleaned => "Done", 
			CleanStatus.NotFound => "Folder not found", 
			CleanStatus.AppRunning => "Skipped: app is open", 
			CleanStatus.Cancelled => "Cancelled", 
			CleanStatus.Refused => "Refused: needs advanced confirmation", 
			_ => "Failed", 
		};
	}
}

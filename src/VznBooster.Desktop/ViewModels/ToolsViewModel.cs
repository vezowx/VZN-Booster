using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Commands;
using VznBooster.Core.Logging;
using VznBooster.Core.Tools;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class ToolsViewModel : PageViewModel
{
	private readonly ToolLauncher _launcher = new ToolLauncher();

	private readonly SystemOperationExecutor _executor;

	private CancellationTokenSource? _cts;

	private bool _busy;

	private string _result = string.Empty;

	public ObservableCollection<ToolGroupViewModel> Groups { get; } = new ObservableCollection<ToolGroupViewModel>();


	public AsyncRelayCommand SfcCommand { get; }

	public AsyncRelayCommand DismCommand { get; }

	public RelayCommand CancelCommand { get; }

	public RelayCommand RestartAsAdminCommand { get; }

	public bool ShowAdminNotice => !base.Services.Elevation.IsElevated;

	public bool IsBusy
	{
		get
		{
			return _busy;
		}
		private set
		{
			if (SetProperty(ref _busy, value, "IsBusy"))
			{
				CommandManager.InvalidateRequerySuggested();
			}
		}
	}

	public string Result
	{
		get
		{
			return _result;
		}
		private set
		{
			if (SetProperty(ref _result, value, "Result"))
			{
				OnPropertyChanged("HasResult");
			}
		}
	}

	public bool HasResult => _result.Length > 0;

	public ToolsViewModel(AppServices services) : base("Tools", services)
	{
		AppServices services2 = services;
		ToolsViewModel toolsViewModel = this;
		_executor = new SystemOperationExecutor(new ProcessCommandRunner(), services2.Log, () => services2.Elevation.IsElevated);
		foreach (string group in ToolCatalog.GroupOrder)
		{
			List<ToolItem> list = (from t in ToolCatalog.Shortcuts
				where t.Group == @group
				select new ToolItem(t.Name, t.Description, new RelayCommand(delegate
				{
					toolsViewModel.Open(t.Id);
				}))).ToList();
			if (list.Count > 0)
			{
				Groups.Add(new ToolGroupViewModel(group, list));
			}
		}
		SfcCommand = new AsyncRelayCommand(() => toolsViewModel.RunIntegrityAsync("tool.sfc-verify", "Check system files (SFC)"), services2.ReportError, () => !toolsViewModel._busy);
		DismCommand = new AsyncRelayCommand(() => toolsViewModel.RunIntegrityAsync("tool.dism-check", "Check Windows image (DISM)"), services2.ReportError, () => !toolsViewModel._busy);
		CancelCommand = new RelayCommand(delegate
		{
			toolsViewModel._cts?.Cancel();
		}, () => toolsViewModel._busy);
		RestartAsAdminCommand = new RelayCommand(delegate
		{
			AdminFlows.RestartAsAdministrator(services2);
		});
	}

	private void Open(string toolId)
	{
		ToolLaunchResult toolLaunchResult = _launcher.Launch(toolId);
		base.Services.SetStatus(toolLaunchResult.Message);
	}

	private async Task RunIntegrityAsync(string operationId, string title)
	{
		if (!base.Services.Elevation.IsElevated)
		{
			base.Services.SetStatus("This check requires administrator rights. Restart VZN Booster as administrator (Settings > Permissions).");
			return;
		}
		OperationCatalog.TryGet(operationId, out AllowedOperation op);
		ConfirmRequest arg = new ConfirmRequest(title, "Run \"" + title + "\"?", new string[4]
		{
			op?.Description ?? title,
			op?.Warning ?? string.Empty,
			"This check repairs nothing. If it finds problems, repairing is your decision and happens outside VZN Booster.",
			"You can cancel while it runs. The result is saved in the logs."
		}.Where((string l) => l.Length > 0).ToList(), "Run");
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus("Nothing ran.");
			return;
		}
		using CancellationTokenSource cts = new CancellationTokenSource();
		_cts = cts;
		IsBusy = true;
		Result = string.Empty;
		try
		{
			base.Services.SetStatus(title + " running… this can take several minutes.");
			OperationLogEntry operationLogEntry = await _executor.ExecuteAsync(operationId, userConfirmed: true, null, cts.Token);
			string text = OutputSummary.LastLines(operationLogEntry.StdOut);
			Result = operationLogEntry.Result switch
			{
				OperationResult.Success => title + ": the tool finished with code 0 (it reported no problems).\n" + text, 
				OperationResult.Cancelled => title + ": cancelled by the user. No partial result is used.", 
				OperationResult.Refused => title + ": refused. " + operationLogEntry.StdErr, 
				_ => title + ": the tool finished with code " + (operationLogEntry.ExitCode?.ToString() ?? "unknown") + ", which can mean problems were found. " + ("Read the summary below and the details in Logs.\n" + text + "\n" + operationLogEntry.StdErr).Trim(), 
			};
			base.Services.SetStatus("Check finished.");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}
}

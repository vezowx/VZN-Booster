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

	public ToolsViewModel(AppServices services) : base("Ferramentas", services)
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
		SfcCommand = new AsyncRelayCommand(() => toolsViewModel.RunIntegrityAsync("tool.sfc-verify", "Verificar arquivos do sistema (SFC)"), services2.ReportError, () => !toolsViewModel._busy);
		DismCommand = new AsyncRelayCommand(() => toolsViewModel.RunIntegrityAsync("tool.dism-check", "Verificar imagem do Windows (DISM)"), services2.ReportError, () => !toolsViewModel._busy);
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
			base.Services.SetStatus("Esta verificação exige administrador. Reinicie o VZN Booster como administrador (Configurações → Permissões).");
			return;
		}
		OperationCatalog.TryGet(operationId, out AllowedOperation op);
		ConfirmRequest arg = new ConfirmRequest(title, "Executar \"" + title + "\"?", new string[4]
		{
			op?.Description ?? title,
			op?.Warning ?? string.Empty,
			"Esta verificação não repara nada. Se ela indicar problemas, a decisão de reparar é sua e deve ser feita fora do VZN Booster.",
			"Você pode cancelar durante a execução. O resultado é registrado nos logs."
		}.Where((string l) => l.Length > 0).ToList(), "Executar");
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus("Nada foi executado.");
			return;
		}
		using CancellationTokenSource cts = new CancellationTokenSource();
		_cts = cts;
		IsBusy = true;
		Result = string.Empty;
		try
		{
			base.Services.SetStatus(title + " em andamento… pode levar vários minutos.");
			OperationLogEntry operationLogEntry = await _executor.ExecuteAsync(operationId, userConfirmed: true, null, cts.Token);
			string text = OutputSummary.LastLines(operationLogEntry.StdOut);
			Result = operationLogEntry.Result switch
			{
				OperationResult.Success => title + ": a ferramenta terminou com código 0 (nenhum problema reportado por ela).\n" + text, 
				OperationResult.Cancelled => title + ": cancelada pelo usuário; nenhum resultado parcial é considerado.", 
				OperationResult.Refused => title + ": recusada. " + operationLogEntry.StdErr, 
				_ => title + ": a ferramenta terminou com código " + (operationLogEntry.ExitCode?.ToString() ?? "desconhecido") + ", o que pode indicar que foram encontrados problemas. " + ("Leia o resumo abaixo e os detalhes em Logs.\n" + text + "\n" + operationLogEntry.StdErr).Trim(), 
			};
			base.Services.SetStatus("Verificação finalizada.");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}
}

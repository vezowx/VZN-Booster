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
	private const string AdvancedAck = "Entendo o impacto descrito acima e quero limpar também as categorias avançadas selecionadas.";

	private readonly CleanScanner _scanner = new CleanScanner();

	private readonly CleanExecutor _executor;

	private CancellationTokenSource? _cts;

	private bool _isBusy;

	private bool _hasScan;

	private string _summary = "Selecione as categorias e clique em Analisar. A análise não apaga nada.";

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
		Summary = (selected ? $"{value} categoria(s) selecionada(s). Revise os avisos e clique em Analisar." : "Todas as categorias foram desmarcadas.");
		base.Services.SetStatus(selected ? "Todas as categorias selecionadas." : "Todas as categorias desmarcadas.");
	}

	private async Task ScanAsync()
	{
		List<CleanCategoryRow> rows = AllRows.Where((CleanCategoryRow r) => r.IsSelected).ToList();
		if (rows.Count == 0)
		{
			Summary = "Selecione ao menos uma categoria.";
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
				base.Services.SetStatus("Analisando: " + name);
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
			Summary = $"Estimativa: {ByteFormatter.Format(num)} em {num2} item(ns) nas categorias analisadas. " + "Nada foi apagado. Revise a seleção e use \"Limpar selecionadas\" para continuar.";
			base.Services.SetStatus("Análise concluída.");
		}
		catch (OperationCanceledException)
		{
			foreach (CleanCategoryRow item2 in rows)
			{
				item2.ResetScan("Análise cancelada");
			}
			Summary = "Análise cancelada.";
			base.Services.SetStatus("Análise cancelada.");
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
			Summary = "Nada a limpar: analise e selecione ao menos uma categoria que tenha itens.";
			return;
		}
		List<CleanCategoryRow> list = chosen.Where((CleanCategoryRow r) => r.Category.Risk == CleanRisk.Advanced).ToList();
		if (!base.Services.Confirm(BuildConfirmation(chosen, list.Count > 0)))
		{
			Summary = "Limpeza cancelada antes de começar. Nada foi apagado.";
			base.Services.SetStatus("Limpeza cancelada.");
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
				base.Services.SetStatus($"Limpando: {p.Category} — {p.FilesDeleted} removido(s), {ByteFormatter.Format(p.BytesDeleted)}");
			});
			CleanReport cleanReport = await _executor.CleanAsync(chosen.Select((CleanCategoryRow r) => r.Category.Id).ToList(), userConfirmed: true, progress, cts.Token, list.Select((CleanCategoryRow r) => r.Category.Id).ToList());
			ShowReport(cleanReport, chosen);
			foreach (CleanCategoryRow item in chosen)
			{
				item.ResetScan("Reanalise para atualizar");
			}
			HasScan = AllRows.Any((CleanCategoryRow r) => r.Scanned);
			base.Services.LastCleanerEstimateBytes = null;
			base.Services.SetStatus(cleanReport.Cancelled ? "Limpeza interrompida." : "Limpeza concluída.");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}

	private static ConfirmRequest BuildConfirmation(List<CleanCategoryRow> chosen, bool hasAdvanced)
	{
		List<string> list = new List<string> { "Serão apagados permanentemente os itens das categorias abaixo (valores são estimativas da análise):" };
		foreach (CleanCategoryRow item in chosen)
		{
			string text = $"• {item.Name} — {item.ItemCount} item(ns), {ByteFormatter.Format(item.TotalBytes)} [{item.RiskText}]";
			if (item.HasWarning)
			{
				text = text + "\n   Atenção: " + item.Warning;
			}
			list.Add(text);
		}
		list.Add("A exclusão não é reversível: os arquivos não vão para a Lixeira e não podem ser restaurados por este aplicativo.");
		list.Add("Arquivos em uso, somente leitura ou sem permissão serão ignorados. Nenhum programa será encerrado.");
		if (chosen.Any((CleanCategoryRow r) => r.Category.NeedsAppClosed))
		{
			list.Add("Categorias de navegador são puladas se o navegador estiver aberto. Senhas, cookies, sessões, histórico, favoritos e extensões não são tocados.");
		}
		if (chosen.Any((CleanCategoryRow r) => r.Category.NeedsAdmin))
		{
			list.Add("Algumas categorias costumam exigir administrador: sem ele, itens protegidos serão ignorados e contados no resultado.");
		}
		list.Add("Você poderá cancelar durante a execução; o que já tiver sido apagado continuará apagado.");
		return new ConfirmRequest("Confirmar limpeza", "Confirmar a limpeza das categorias selecionadas?", list, "Limpar agora", hasAdvanced ? "Entendo o impacto descrito acima e quero limpar também as categorias avançadas selecionadas." : null);
	}

	private void ShowReport(CleanReport report, List<CleanCategoryRow> chosen)
	{
		if (!report.Executed)
		{
			ResultSummary = report.RefusalReason ?? "A limpeza não foi executada.";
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
			Results.Add(new CleanResultRow(result.Category.Name, StatusText(result.Status), $"{result.FilesDeleted} removido(s), {result.FilesSkipped} ignorado(s), {ByteFormatter.Format(result.BytesDeleted)} removidos. {result.Message}"));
		}
		OnPropertyChanged("HasResults");
		long bytes = chosen.Sum((CleanCategoryRow r) => r.TotalBytes);
		long? freeSpaceDeltaBytes = report.FreeSpaceDeltaBytes;
		object obj;
		if (freeSpaceDeltaBytes.HasValue)
		{
			long valueOrDefault = freeSpaceDeltaBytes.GetValueOrDefault();
			obj = "Variação medida do espaço livre das unidades afetadas: " + ((valueOrDefault >= 0) ? "+" : "-") + ByteFormatter.Format(Math.Abs(valueOrDefault)) + " (inclui qualquer outra atividade do PC no mesmo período).";
		}
		else
		{
			obj = "A variação do espaço livre não pôde ser medida.";
		}
		string value = (string)obj;
		ResultSummary = $"Estimado antes: {ByteFormatter.Format(bytes)}. Removido de fato: {ByteFormatter.Format(num)} em {num2} item(ns); {num3} ignorado(s). {value}" + (report.Cancelled ? " A limpeza foi interrompida antes de terminar." : string.Empty);
		Summary = "Limpeza finalizada. O resultado está abaixo e foi registrado nos logs.";
	}

	private static string StatusText(CleanStatus s)
	{
		return s switch
		{
			CleanStatus.Cleaned => "Concluída", 
			CleanStatus.NotFound => "Pasta não encontrada", 
			CleanStatus.AppRunning => "Pulada: aplicativo aberto", 
			CleanStatus.Cancelled => "Cancelada", 
			CleanStatus.Refused => "Recusada: exige confirmação avançada", 
			_ => "Falhou", 
		};
	}
}

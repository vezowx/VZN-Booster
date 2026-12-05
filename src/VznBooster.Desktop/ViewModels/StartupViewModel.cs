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
	private const string SecurityAck = "Entendo que este item parece ser de segurança e quero desativá-lo mesmo assim.";

	private bool _busy;

	private string _summary = "Carregando…";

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
		: base("Inicialização", services)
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
		Summary = ((readOnlyList.Count == 0) ? "Nenhuma entrada de inicialização encontrada." : ($"{readOnlyList.Count} entrada(s): {num} ativada(s), {readOnlyList.Count - num} desativada(s)" + ((num2 > 0) ? $"; {num2} apontam para um executável que não existe mais." : ".")));
		CommandManager.InvalidateRequerySuggested();
	}

	private async Task ToggleAsync(StartupEntryRow row)
	{
		StartupEntry entry = row.Entry;
		bool flag = !entry.Enabled;
		List<string> list = new List<string>
		{
			flag ? ("Ativa a entrada \"" + entry.Name + "\": o programa voltará a iniciar com o Windows.") : ("Desativa a entrada \"" + entry.Name + "\": o programa NÃO iniciará mais com o Windows, mas continua instalado e pode ser aberto manualmente."),
			"Como funciona: a entrada é marcada como desativada no mesmo local usado pelo Gerenciador de Tarefas. Nenhum arquivo e nenhuma entrada são apagados.",
			$"Origem: {entry.SourceText}. Editor: {row.PublisherText}.",
			"Não exige administrador nem reinicialização; o efeito vale a partir do próximo logon.",
			"Se este item for de segurança (antivírus, firewall) ou de acessibilidade, mantenha-o ativo.",
			"Antes de alterar, o estado atual é salvo em backup; depois, o valor é lido de novo para verificar, e o resultado vai para os logs. Para desfazer: \"Restauração\"."
		};
		if (row.Broken)
		{
			list.Insert(1, "Atenção: o executável desta entrada não foi encontrado; ela pode estar quebrada (programa removido).");
		}
		bool flag2 = !flag && entry.LooksSecurityRelated;
		ConfirmRequest arg = new ConfirmRequest(flag ? "Ativar na inicialização" : "Desativar na inicialização", (flag ? "Ativar" : "Desativar") + " \"" + entry.Name + "\" na inicialização?", list, flag ? "Ativar" : "Desativar", flag2 ? "Entendo que este item parece ser de segurança e quero desativá-lo mesmo assim." : null);
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus("Nada foi alterado.");
			return;
		}
		_busy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			TweakOutcome tweakOutcome = await base.Services.Startup.SetEnabledAsync(entry.Id, flag, userConfirmed: true, flag2);
			LastResult = entry.Name + ": " + tweakOutcome.Message;
			base.Services.SetStatus(tweakOutcome.IsSuccess ? "Alteração concluída." : "A alteração não foi concluída.");
		}
		finally
		{
			_busy = false;
		}
		await RefreshAsync();
	}
}

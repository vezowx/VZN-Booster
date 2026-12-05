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

	private string _info = "Carregando backups…";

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

	public RestoreViewModel(AppServices services) : base("Restauração", services)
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
		ConfirmRequest arg = new ConfirmRequest("Ponto de restauração do Windows", "Criar um ponto de restauração do Windows agora?", new string[4] { "Será criado um ponto chamado \"VZN Booster\" na unidade do Windows, usando o recurso nativo (Checkpoint-Computer).", "Exige administrador e a Proteção do Sistema ativada. O Windows costuma limitar a criação a um ponto a cada 24 horas.", "Um ponto de restauração NÃO cobre todos os arquivos, aplicativos ou configurações; os ajustes do Tweaker continuam usando backups próprios.", "O resultado é verificado contando os pontos antes e depois, e registrado nos logs." }, "Criar ponto");
		if (!base.Services.Confirm(arg))
		{
			base.Services.SetStatus("Nenhum ponto de restauração foi criado.");
			return;
		}
		_isBusy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			base.Services.SetStatus("Criando ponto de restauração…");
			RestorePointOutcome restorePointOutcome = await _restorePoints.CreateAsync(userConfirmed: true);
			RestorePointResult = restorePointOutcome.Message;
			base.Services.SetStatus(restorePointOutcome.Success ? "Ponto de restauração criado." : "O ponto de restauração não foi criado.");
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
		Info = ((readOnlyList.Count == 0) ? "Nenhum backup ainda. Os backups são criados automaticamente antes de cada ajuste aplicado." : $"{readOnlyList.Count} backup(s), do mais recente para o mais antigo.");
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
			string text = ((value == "Automatic") ? "automático (DHCP)" : ((!(value == "Static")) ? "desconhecido" : ("manual — " + string.Join(", ", from x in (value2 ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)
				select base.Services.Privacy.Display(SensitiveCategory.IpAddress, x)))));
			string text2 = text;
			bool flag = rec.Status.StartsWith("Aplicado", StringComparison.Ordinal);
			string dnsId = rec.Id;
			string label = value3 ?? "adaptador";
			ICommand restoreCommand = new AsyncRelayCommand(() => RestoreDnsAsync(dnsId, label), base.Services.ReportError, () => !_isBusy);
			return new BackupRowViewModel(rec.Id, time, "DNS — " + label, rec.Status, "Baixo", "Não exige", "DNS anterior: " + text2 + "\nPerfil aplicado: " + (value4 ?? "?"), flag, flag ? "Exige administrador para restaurar." : "Este backup não pode mais ser restaurado (já revertido ou falhou).", restoreCommand);
		}
		if (rec.Operation == "startup.change")
		{
			rec.Before.TryGetValue("name", out string value5);
			rec.Before.TryGetValue("source", out string value6);
			bool flag2 = rec.Before.GetValueOrDefault("wasEnabled") == bool.TrueString;
			bool flag3 = rec.Status.StartsWith("Aplicado", StringComparison.Ordinal);
			string startupId = rec.Id;
			string startupTitle = "Inicialização — " + (value5 ?? "entrada");
			ICommand restoreCommand2 = new AsyncRelayCommand(async delegate
			{
				_isBusy = true;
				CommandManager.InvalidateRequerySuggested();
				try
				{
					TweakOutcome tweakOutcome = await TweakFlows.RestoreWithPromptsAsync(base.Services, startupId, startupTitle, (string b, bool c, bool o) => base.Services.Startup.RestoreAsync(b, c, o));
					base.Services.SetStatus(((object)tweakOutcome == null) ? "Restauração cancelada. Nada foi alterado." : (startupTitle + ": " + tweakOutcome.Message));
					await RefreshAsync();
				}
				finally
				{
					_isBusy = false;
					CommandManager.InvalidateRequerySuggested();
				}
			}, base.Services.ReportError, () => !_isBusy);
			return new BackupRowViewModel(rec.Id, time, startupTitle, rec.Status, "Baixo", "Próximo logon", $"Origem: {value6 ?? "?"}\nEstado anterior: {(flag2 ? "ativada" : "desativada")} → depois: {(flag2 ? "desativada" : "ativada")}", flag3, flag3 ? string.Empty : "Este backup não pode mais ser restaurado (já revertido ou falhou).", restoreCommand2);
		}
		if (rec.Operation != "tweak.apply")
		{
			return new BackupRowViewModel(rec.Id, time, rec.Operation, rec.Status, "—", "—", "Detalhes não exibidos para este tipo de backup.", canRestore: false, string.Empty, new RelayCommand(delegate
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
			list.Add($"{value11}: antes {value12} → depois {value13}");
			num++;
		}
		bool flag4 = (object)tweakDefinition != null && rec.Status.StartsWith("Aplicado", StringComparison.Ordinal);
		string riskText = value9 switch
		{
			"Low" => "Baixo", 
			"Moderate" => "Moderado", 
			"High" => "Alto", 
			_ => "—", 
		};
		string restartText = value10 switch
		{
			"SignOut" => "Encerrar sessão", 
			"Restart" => "Reiniciar", 
			"None" => "Não exige", 
			_ => "—", 
		};
		string title = value7 ?? "Ajuste";
		string id = rec.Id;
		ICommand restoreCommand3 = new AsyncRelayCommand(() => RestoreAsync(id, title), base.Services.ReportError, () => !_isBusy);
		return new BackupRowViewModel(rec.Id, time, title, rec.Status, riskText, restartText, string.Join("\n", list), flag4, flag4 ? string.Empty : "Este backup não pode mais ser restaurado (já revertido, falhou ou o ajuste saiu do catálogo).", restoreCommand3);
	}

	private async Task RestoreDnsAsync(string backupId, string label)
	{
		if (!base.Services.Elevation.IsElevated)
		{
			base.Services.SetStatus("Restaurar o DNS exige administrador. Reinicie o VZN Booster como administrador (Configurações → Permissões).");
			return;
		}
		ConfirmRequest arg = new ConfirmRequest("Restaurar DNS", "Restaurar o DNS anterior do adaptador \"" + label + "\"?", new string[2] { "O modo anterior será restaurado: automático (DHCP) ou os servidores manuais que estavam configurados.", "O resultado será verificado e registrado nos logs." }, "Restaurar DNS");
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
			return "ilegível";
		}
	}

	private async Task RestoreAsync(string backupId, string title)
	{
		_isBusy = true;
		CommandManager.InvalidateRequerySuggested();
		try
		{
			TweakOutcome tweakOutcome = await TweakFlows.RestoreWithPromptsAsync(base.Services, backupId, title);
			base.Services.SetStatus(((object)tweakOutcome == null) ? "Restauração cancelada. Nada foi alterado." : (title + ": " + tweakOutcome.Message));
			await RefreshAsync();
		}
		finally
		{
			_isBusy = false;
			CommandManager.InvalidateRequerySuggested();
		}
	}
}

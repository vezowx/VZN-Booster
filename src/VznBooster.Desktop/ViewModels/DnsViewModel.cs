using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Backup;
using VznBooster.Core.Dns;
using VznBooster.Core.Networking;
using VznBooster.Core.Privacy;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class DnsViewModel : ObservableObject
{
	private readonly AppServices _services;

	private readonly DnsComparer _comparer = new DnsComparer(new UdpDnsProbe());

	private CancellationTokenSource? _cts;

	private bool _busy;

	private bool _comparing;

	private string _planText = "Escolha um adaptador e um perfil e clique em \"Ver plano\". Nada é alterado até você confirmar.";

	private string _verdict = string.Empty;

	private string _lastBackupText = "Nenhum backup de DNS ativo.";

	private string? _activeBackupId;

	private string _adaptersInfo = "Carregando adaptadores…";

	public ObservableCollection<DnsAdapterOption> Adapters { get; } = new ObservableCollection<DnsAdapterOption>();


	public ObservableCollection<DnsProfileOption> Profiles { get; } = new ObservableCollection<DnsProfileOption>();


	public ObservableCollection<DnsResultRow> CompareResults { get; } = new ObservableCollection<DnsResultRow>();


	public AsyncRelayCommand RefreshCommand { get; }

	public RelayCommand PlanCommand { get; }

	public AsyncRelayCommand ApplyCommand { get; }

	public AsyncRelayCommand RestoreCommand { get; }

	public AsyncRelayCommand CompareCommand { get; }

	public RelayCommand CancelCompareCommand { get; }

	public RelayCommand RestartAsAdminCommand { get; }

	public bool ShowAdminNotice => !_services.Elevation.IsElevated;

	public bool IsComparing
	{
		get
		{
			return _comparing;
		}
		private set
		{
			if (SetProperty(ref _comparing, value, "IsComparing"))
			{
				CommandManager.InvalidateRequerySuggested();
			}
		}
	}

	public string PlanText
	{
		get
		{
			return _planText;
		}
		private set
		{
			SetProperty(ref _planText, value, "PlanText");
		}
	}

	public string Verdict
	{
		get
		{
			return _verdict;
		}
		private set
		{
			if (SetProperty(ref _verdict, value, "Verdict"))
			{
				OnPropertyChanged("HasVerdict");
			}
		}
	}

	public bool HasVerdict => _verdict.Length > 0;

	public string LastBackupText
	{
		get
		{
			return _lastBackupText;
		}
		private set
		{
			SetProperty(ref _lastBackupText, value, "LastBackupText");
		}
	}

	public string AdaptersInfo
	{
		get
		{
			return _adaptersInfo;
		}
		private set
		{
			SetProperty(ref _adaptersInfo, value, "AdaptersInfo");
		}
	}

	private DnsAdapterOption? SelectedAdapter => Adapters.FirstOrDefault((DnsAdapterOption a) => a.IsSelected);

	private DnsProfileOption? SelectedProfile => Profiles.FirstOrDefault((DnsProfileOption p) => p.IsSelected);

	public DnsViewModel(AppServices services) : base()
	{
		AppServices services2 = services;
		DnsViewModel dnsViewModel = this;
		_services = services2;
		foreach (DnsProfile item in DnsProfiles.All)
		{
			Profiles.Add(new DnsProfileOption(item, SelectProfile));
		}
		RefreshCommand = new AsyncRelayCommand(RefreshAsync, services2.ReportError, () => !dnsViewModel._busy);
		PlanCommand = new RelayCommand(ShowPlan, () => !dnsViewModel._busy);
		ApplyCommand = new AsyncRelayCommand(ApplyAsync, services2.ReportError, () => !dnsViewModel._busy);
		RestoreCommand = new AsyncRelayCommand(RestoreAsync, services2.ReportError, () => !dnsViewModel._busy && dnsViewModel._activeBackupId != null);
		CompareCommand = new AsyncRelayCommand(CompareAsync, services2.ReportError, () => !dnsViewModel._busy);
		CancelCompareCommand = new RelayCommand(delegate
		{
			dnsViewModel._cts?.Cancel();
		}, () => dnsViewModel._comparing);
		RestartAsAdminCommand = new RelayCommand(delegate
		{
			AdminFlows.RestartAsAdministrator(services2);
		});
	}

	private void SelectProfile(DnsProfileOption chosen)
	{
		foreach (DnsProfileOption profile in Profiles)
		{
			if (profile != chosen)
			{
				profile.IsSelected = false;
			}
		}
	}

	private void SelectAdapter(DnsAdapterOption chosen)
	{
		foreach (DnsAdapterOption adapter in Adapters)
		{
			if (adapter != chosen)
			{
				adapter.IsSelected = false;
			}
		}
	}

	private void SetBusy(bool value)
	{
		_busy = value;
		CommandManager.InvalidateRequerySuggested();
	}

	public async Task RefreshAsync()
	{
		IReadOnlyList<NetworkAdapterInfo> source = await Task.Run(() => NetworkAdapterReader.ReadAll());
		string text = SelectedAdapter?.Info.Id;
		Adapters.Clear();
		foreach (NetworkAdapterInfo item in source.Where((NetworkAdapterInfo x) => x.Status == "Up" && x.InterfaceIndex.HasValue))
		{
			string value = item.DnsSource switch
			{
				DnsConfigSource.Automatic => "DNS automático (DHCP)", 
				DnsConfigSource.Static => "DNS manual", 
				_ => "modo de DNS indeterminado", 
			};
			DnsAdapterOption dnsAdapterOption = new DnsAdapterOption(item, $"{item.Name} ({item.Type}) — {value}", SelectAdapter);
			Adapters.Add(dnsAdapterOption);
			if (item.Id == text)
			{
				dnsAdapterOption.IsSelected = true;
			}
		}
		if (SelectedAdapter == null && Adapters.Count == 1)
		{
			Adapters[0].IsSelected = true;
		}
		AdaptersInfo = ((Adapters.Count == 0) ? "Nenhum adaptador ativo com IPv4 encontrado." : $"{Adapters.Count} adaptador(es) ativo(s).");
		BackupRecord backupRecord = (await _services.Backups.ListAsync()).FirstOrDefault((BackupRecord r) => r.Operation == "dns.apply" && r.Status.StartsWith("Aplicado", StringComparison.Ordinal));
		_activeBackupId = backupRecord?.Id;
		LastBackupText = (((object)backupRecord == null) ? "Nenhum backup de DNS ativo." : $"Backup de DNS ativo de {backupRecord.CreatedUtc.ToLocalTime():dd/MM/yyyy HH:mm} (adaptador {backupRecord.Before.GetValueOrDefault("adapterName") ?? "?"}).");
		CommandManager.InvalidateRequerySuggested();
	}

	private bool TryPlan(out DnsApplyPlan? plan)
	{
		plan = null;
		if (SelectedAdapter == null || SelectedProfile == null)
		{
			PlanText = "Selecione um adaptador e um perfil de DNS.";
			return false;
		}
		try
		{
			plan = _services.Dns.Plan(SelectedAdapter.Info.Id, SelectedProfile.Profile.Id);
			return true;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			PlanText = ex.Message;
			return false;
		}
	}

	private string CurrentShown(DnsApplyPlan plan)
	{
		if (plan.Adapter.DnsSource != DnsConfigSource.Static)
		{
			return plan.CurrentDescription;
		}
		return "Manual: " + string.Join(", ", plan.Adapter.StaticDnsServers.Select((string s) => _services.Privacy.Display(SensitiveCategory.IpAddress, s)));
	}

	private void ShowPlan()
	{
		if (TryPlan(out DnsApplyPlan plan) && (object)plan != null)
		{
			PlanText = $"Adaptador: {plan.Adapter.Name}\nDNS atual: {CurrentShown(plan)}\nNovo DNS: {plan.Profile.Name} ({string.Join(", ", plan.NewServers)})\n\n" + string.Join("\n", plan.Warnings.Select((string w) => "• " + w));
		}
	}

	private async Task ApplyAsync()
	{
		if (!TryPlan(out DnsApplyPlan plan) || (object)plan == null)
		{
			return;
		}
		ShowPlan();
		if (!_services.Elevation.IsElevated)
		{
			_services.SetStatus("Alterar o DNS exige administrador. Reinicie o VZN Booster como administrador.");
			return;
		}
		List<string> list = new List<string>
		{
			"Adaptador: " + plan.Adapter.Name + ". Somente o DNS IPv4 deste adaptador será alterado.",
			"DNS atual: " + CurrentShown(plan),
			$"Novo DNS: {plan.Profile.Name} — {plan.Profile.Variant} ({string.Join(", ", plan.NewServers)})."
		};
		list.AddRange(plan.Warnings.Select((string w) => "• " + w));
		list.Add("Antes de alterar, o DNS atual é salvo em backup; depois, a configuração é lida de novo para verificar a mudança e o resultado é registrado nos logs.");
		list.Add("O aplicativo fará consultas DNS reais antes e depois da alteração para comparar a latência. Se essa medição auxiliar falhar, a aplicação e a verificação do DNS continuam normalmente.");
		list.Add("Para desfazer: \"Restaurar DNS anterior\" ou a seção Restauração.");
		if (!plan.Profile.VerifiedAgainstOfficialSource)
		{
			list.Add("ATENÇÃO: os endereços deste perfil ainda NÃO foram conferidos pelo VZN Booster na documentação oficial do provedor (" + plan.Profile.DocumentationUrl + ").");
		}
		ConfirmRequest arg = new ConfirmRequest("Aplicar DNS", "Aplicar o DNS \"" + plan.Profile.Name + "\"?", list, "Aplicar DNS", plan.Profile.VerifiedAgainstOfficialSource ? null : "Conferi os endereços na documentação oficial do provedor e quero aplicar.");
		if (!_services.Confirm(arg))
		{
			_services.SetStatus("Nada foi alterado.");
			return;
		}
		SetBusy(value: true);
		try
		{
			List<DnsCandidate> candidates = BuildApplyCandidates(plan);
			DnsComparison before = null;
			DnsComparison after = null;
			string beforeError = null;
			string afterError = null;
			_services.SetStatus("Medindo o DNS antes da alteração…");
			try
			{
				before = await _comparer.RunAsync(candidates, 1, TimeSpan.FromSeconds(2.0));
			}
			catch (Exception ex)
			{
				beforeError = ex.GetType().Name;
			}
			_services.SetStatus("Aplicando DNS…");
			DnsChangeOutcome outcome = await _services.Dns.ApplyAsync(plan, userConfirmed: true);
			if (outcome.Success)
			{
				_services.SetStatus("DNS aplicado. Medindo novamente para a comparação…");
				try
				{
					after = await _comparer.RunAsync(candidates, 1, TimeSpan.FromSeconds(2.0));
				}
				catch (Exception ex2)
				{
					afterError = ex2.GetType().Name;
				}
			}
			PlanText = FormatApplyResult(outcome.Message, before, after, beforeError, afterError);
			_services.SetStatus((!outcome.Success) ? "O DNS não foi aplicado." : (((object)after != null) ? "DNS aplicado; comparação antes/depois concluída." : "DNS aplicado; a medição posterior ficou indisponível."));
			await RefreshAsync();
		}
		finally
		{
			SetBusy(value: false);
		}
	}

	private static List<DnsCandidate> BuildApplyCandidates(DnsApplyPlan plan)
	{
		List<DnsCandidate> list = new List<DnsCandidate>();
		string text = plan.Adapter.DnsServers.Concat(plan.Adapter.StaticDnsServers).FirstOrDefault((string s) => s.Contains('.') && !s.Contains(':'));
		if (text != null)
		{
			list.Add(new DnsCandidate("current", "DNS anterior", text));
		}
		string text2 = plan.NewServers.FirstOrDefault((string s) => s.Contains('.') && !s.Contains(':'));
		if (text2 != null && text2 != text)
		{
			list.Add(new DnsCandidate("new", "Novo DNS — " + plan.Profile.Name, text2));
		}
		if (list.Count == 0 && text2 != null)
		{
			list.Add(new DnsCandidate("new", "Novo DNS — " + plan.Profile.Name, text2));
		}
		return list;
	}

	private static string FormatApplyResult(string outcome, DnsComparison? before, DnsComparison? after, string? beforeError, string? afterError)
	{
		List<string> list = new List<string> { outcome, "", "Comparação automática antes/depois (consultas DNS reais):" };
		if ((object)before == null)
		{
			list.Add("• Medição anterior indisponível (" + (beforeError ?? "sem resultado") + "); a alteração não foi bloqueada por isso.");
		}
		if ((object)after == null)
		{
			list.Add("• Medição posterior indisponível (" + (afterError ?? "DNS não aplicado ou sem resultado") + ").");
		}
		if ((object)before != null && (object)after != null)
		{
			foreach (DnsProviderResult later in after.Results)
			{
				DnsProviderResult dnsProviderResult = before.Results.FirstOrDefault((DnsProviderResult r) => r.Candidate.Id == later.Candidate.Id);
				list.Add(((object)dnsProviderResult == null) ? $"• {later.Candidate.Name}: depois — {Detail(later)}." : $"• {later.Candidate.Name}: antes — {Detail(dnsProviderResult)}; depois — {Detail(later)}.");
			}
			DnsProviderResult dnsProviderResult2 = before.Results.FirstOrDefault((DnsProviderResult r) => r.Candidate.Id == "current");
			DnsProviderResult dnsProviderResult3 = after.Results.FirstOrDefault((DnsProviderResult r) => r.Candidate.Id == "new");
			if (Usable(dnsProviderResult2) && Usable(dnsProviderResult3))
			{
				double value2 = dnsProviderResult2.Stats.AvgMs.Value;
				double value3 = dnsProviderResult3.Stats.AvgMs.Value;
				double num = value2 - value3;
				double num2 = ((value2 > 0.0) ? (Math.Abs(num) / value2) : 0.0);
				list.Add((!(Math.Abs(num) >= 3.0) || !(num2 >= 0.2)) ? "Sem diferença significativa entre o DNS anterior e o novo nesta medição (critério: pelo menos 3 ms e 20%)." : ((num > 0.0) ? $"Novo DNS respondeu {num:0.0} ms mais rápido que o anterior nesta medição." : $"Novo DNS respondeu {Math.Abs(num):0.0} ms mais devagar que o anterior nesta medição."));
			}
			else
			{
				list.Add("Dados insuficientes para um veredito direto entre o DNS anterior e o novo.");
			}
		}
		list.Add("Os resultados incluem cache e condições momentâneas da rede. Menor tempo de resolução DNS não significa menor ping em jogos.");
		return string.Join("\n", list);
		static string Detail(DnsProviderResult result)
		{
			return $"média {Ms(result.Stats.AvgMs)}, {result.Stats.Received}/{result.Queries} respostas";
		}
		static string Ms(double? value)
		{
			if (value.HasValue)
			{
				double valueOrDefault = value.GetValueOrDefault();
				return $"{valueOrDefault:0.0} ms";
			}
			return "indisponível";
		}
		static bool Usable(DnsProviderResult? result)
		{
			if ((object)result != null && result.Stats.AvgMs.HasValue)
			{
				return result.Stats.Received * 2 >= result.Queries;
			}
			return false;
		}
	}

	private async Task RestoreAsync()
	{
		string activeBackupId = _activeBackupId;
		if (activeBackupId == null)
		{
			return;
		}
		if (!_services.Elevation.IsElevated)
		{
			_services.SetStatus("Restaurar o DNS exige administrador. Reinicie o VZN Booster como administrador.");
			return;
		}
		ConfirmRequest arg = new ConfirmRequest("Restaurar DNS", "Restaurar a configuração de DNS anterior?", new string[2] { "O modo anterior será restaurado: automático (DHCP) ou os servidores manuais que estavam configurados.", "O resultado será verificado e registrado nos logs." }, "Restaurar DNS");
		if (!_services.Confirm(arg))
		{
			return;
		}
		SetBusy(value: true);
		try
		{
			DnsChangeOutcome dnsChangeOutcome = await _services.Dns.RestoreAsync(activeBackupId, userConfirmed: true);
			PlanText = dnsChangeOutcome.Message;
			_services.SetStatus(dnsChangeOutcome.Success ? "DNS restaurado." : "O DNS não foi restaurado.");
			await RefreshAsync();
		}
		finally
		{
			SetBusy(value: false);
		}
	}

	private async Task CompareAsync()
	{
		List<DnsCandidate> list = new List<DnsCandidate>();
		foreach (DnsProfile item in DnsProfiles.All)
		{
			list.Add(new DnsCandidate(item.Id, item.Name, item.IPv4[0]));
		}
		string current = SelectedAdapter?.Info.DnsServers.FirstOrDefault((string s) => s.Contains('.'));
		if (current != null && list.All((DnsCandidate c) => c.Server != current))
		{
			list.Insert(0, new DnsCandidate("current", "DNS atual do adaptador", current));
		}
		using (CancellationTokenSource cts = new CancellationTokenSource())
		{
			_cts = cts;
			IsComparing = true;
			SetBusy(value: true);
			CompareResults.Clear();
			Verdict = string.Empty;
			try
			{
				Progress<string> progress = new Progress<string>(delegate(string name)
				{
					_services.SetStatus("Testando DNS: " + name);
				});
				DnsComparison dnsComparison = await _comparer.RunAsync(list, 3, TimeSpan.FromSeconds(2.0), progress, cts.Token);
				foreach (DnsProviderResult item2 in dnsComparison.Results.OrderBy((DnsProviderResult r) => r.Stats.AvgMs.GetValueOrDefault(double.MaxValue)))
				{
					CompareResults.Add(new DnsResultRow(item2.Candidate.Name, $"média {Ms(item2.Stats.AvgMs)} • mín {Ms(item2.Stats.MinMs)} • máx {Ms(item2.Stats.MaxMs)} • jitter {Ms(item2.Stats.JitterMs)} • falhas {item2.Failures}/{item2.Queries}"));
				}
				Verdict = $"{((dnsComparison.Kind == MeasurementKind.Measured) ? "MEDIDO" : "INDISPONÍVEL")} em {dnsComparison.StartedUtc.ToLocalTime():HH:mm:ss} — {DnsComparer.Domains.Count * 3} consultas por servidor. {dnsComparison.Verdict}";
				_services.SetStatus("Comparação concluída.");
			}
			catch (OperationCanceledException)
			{
				Verdict = "Comparação cancelada; nenhum resultado parcial é exibido.";
				_services.SetStatus("Comparação cancelada.");
			}
			finally
			{
				IsComparing = false;
				SetBusy(value: false);
				_cts = null;
			}
		}
		static string Ms(double? v)
		{
			if (v.HasValue)
			{
				return $"{v:0.0} ms";
			}
			return "—";
		}
	}
}

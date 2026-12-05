using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using VznBooster.Core.Commands;
using VznBooster.Core.Dns;
using VznBooster.Core.Logging;
using VznBooster.Core.Networking;
using VznBooster.Core.Tweaker;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class ConnectivityViewModel : ObservableObject
{
	private static readonly string[] AdvancedHighImpact = new string[2] { "net.winsock-reset", "net.ip-reset" };

	private readonly AppServices _services;

	private readonly NetworkDiagnosticService _diagnostics;

	private readonly NetworkFixService _fixes;

	private CancellationTokenSource? _cts;

	private bool _busy;

	private string _summary = "Clique em \"Diagnosticar minha rede\". Nada é alterado nesta etapa.";

	private string _fixResult = string.Empty;

	public ObservableCollection<FindingRow> Findings { get; } = new ObservableCollection<FindingRow>();


	public ObservableCollection<string> VpnProxyLines { get; } = new ObservableCollection<string>();


	public ObservableCollection<FixOption> AllFixes { get; } = new ObservableCollection<FixOption>();


	public AsyncRelayCommand DiagnoseCommand { get; }

	public RelayCommand CancelCommand { get; }

	public RelayCommand RestartAsAdminCommand { get; }

	public bool ShowAdminNotice => !_services.Elevation.IsElevated;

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

	public string FixResult
	{
		get
		{
			return _fixResult;
		}
		private set
		{
			if (SetProperty(ref _fixResult, value, "FixResult"))
			{
				OnPropertyChanged("HasFixResult");
			}
		}
	}

	public bool HasFixResult => _fixResult.Length > 0;

	public bool HasVpnProxyLines => VpnProxyLines.Count > 0;

	public ConnectivityViewModel(AppServices services) : base()
	{
		AppServices services2 = services;
		ConnectivityViewModel connectivityViewModel = this;
		_services = services2;
		SystemOperationExecutor executor = new SystemOperationExecutor(new ProcessCommandRunner(), services2.Log, () => services2.Elevation.IsElevated);
		_diagnostics = new NetworkDiagnosticService(new SystemAdapterSource(), new PingTestService(new IcmpPingProbe()), new UdpDnsProbe(), new CurrentUserRegistry());
		_fixes = new NetworkFixService(executor, _diagnostics);
		DiagnoseCommand = new AsyncRelayCommand(DiagnoseAsync, services2.ReportError, () => !connectivityViewModel._busy);
		CancelCommand = new RelayCommand(delegate
		{
			connectivityViewModel._cts?.Cancel();
		}, () => connectivityViewModel._busy);
		RestartAsAdminCommand = new RelayCommand(delegate
		{
			AdminFlows.RestartAsAdministrator(services2);
		});
		foreach (string fixId in NetworkFixService.FixIds)
		{
			AllFixes.Add(MakeFix(fixId));
		}
	}

	private FixOption MakeFix(string id)
	{
		string id2 = id;
		OperationCatalog.TryGet(id2, out AllowedOperation op);
		string name = id2 switch
		{
			"net.dns-flush" => "Limpar cache DNS", 
			"net.dhcp-renew" => "Renovar concessão DHCP", 
			"net.winsock-reset" => "Redefinir Winsock", 
			"net.ip-reset" => "Redefinir parâmetros TCP/IP", 
			_ => id2, 
		};
		string riskText = op?.Risk switch
		{
			RiskLevel.HighImpact => "Alto impacto", 
			RiskLevel.ReversibleChange => "Alteração reversível", 
			_ => "Baixo impacto", 
		};
		AsyncRelayCommand command = new AsyncRelayCommand(() => ApplyFixAsync(id2, name), _services.ReportError, () => !_busy);
		return new FixOption(id2, name, op?.Description ?? name, op?.Warning ?? string.Empty, riskText, command);
	}

	private async Task DiagnoseAsync()
	{
		using CancellationTokenSource cts = new CancellationTokenSource();
		_cts = cts;
		IsBusy = true;
		Findings.Clear();
		VpnProxyLines.Clear();
		Summary = "Medindo gateway, DNS, proxy e adaptadores…";
		_services.SetStatus("Diagnosticando a rede…");
		try
		{
			ConnectionSnapshot connectionSnapshot = await _diagnostics.CaptureAsync(cts.Token);
			IReadOnlyList<NetworkFinding> readOnlyList = NetworkDiagnosticService.Evaluate(connectionSnapshot);
			foreach (NetworkFinding item in readOnlyList)
			{
				Findings.Add(new FindingRow(item, item.SuggestedFixIds.Select(MakeFix).ToList()));
			}
			foreach (VpnProxyFinding finding in connectionSnapshot.VpnProxy.Findings)
			{
				VpnProxyLines.Add(CategoryText(finding.Category) + ": " + RedactedDetail(finding.Detail));
			}
			OnPropertyChanged("HasVpnProxyLines");
			int value = readOnlyList.Count((NetworkFinding f) => f.Severity == FindingSeverity.Problem);
			int value2 = readOnlyList.Count((NetworkFinding f) => f.Severity == FindingSeverity.Warning);
			Summary = ((readOnlyList.Count((NetworkFinding f) => f.Severity != FindingSeverity.Info) == 0) ? $"Nenhum problema encontrado nesta medição ({connectionSnapshot.CapturedUtc.ToLocalTime():HH:mm:ss}). Uma medição curta não é prova definitiva da qualidade da conexão." : $"{value} problema(s) e {value2} aviso(s) encontrados ({connectionSnapshot.CapturedUtc.ToLocalTime():HH:mm:ss}), do mais grave ao menos grave.");
			_services.SetStatus("Diagnóstico concluído.");
		}
		catch (OperationCanceledException)
		{
			Summary = "Diagnóstico cancelado; nenhum resultado parcial é exibido.";
			_services.SetStatus("Diagnóstico cancelado.");
		}
		finally
		{
			IsBusy = false;
			_cts = null;
		}
	}

	private static string RedactedDetail(string text)
	{
		bool changed;
		return LogRedactor.Redact(text, out changed);
	}

	private static string CategoryText(VpnProxyCategory c)
	{
		return c switch
		{
			VpnProxyCategory.VpnConnectedLikely => "VPN detectada e aparentemente conectada", 
			VpnProxyCategory.VpnPossibleUnconfirmed => "Possível VPN, sem confirmação da conexão", 
			VpnProxyCategory.ProxyConfigured => "Proxy configurado", 
			VpnProxyCategory.NoEvidence => "Nenhuma evidência detectada", 
			_ => "Estado inconclusivo", 
		};
	}

	private async Task ApplyFixAsync(string id, string name)
	{
		if (!_services.Elevation.IsElevated)
		{
			_services.SetStatus("Esta correção exige administrador. Reinicie o VZN Booster como administrador.");
			return;
		}
		OperationCatalog.TryGet(id, out AllowedOperation op);
		bool flag = AdvancedHighImpact.Contains(id);
		List<string> list = new List<string>
		{
			op?.Description ?? name,
			op?.Warning ?? string.Empty,
			"O aplicativo mede o gateway e o DNS antes e depois (quando a correção não exige reinício) e mostra os números lado a lado, sem afirmar que o comando causou a diferença.",
			"O resultado é registrado nos logs."
		};
		if ((object)op != null && op.RequiresRestart)
		{
			list.Add("Esta correção exige REINICIAR o computador para ter efeito completo; não há comparação antes/depois agora.");
		}
		if (id == "net.dns-flush" || id == "net.dhcp-renew")
		{
			list.Add("Se a conexão cair por alguns segundos, aguarde: o aplicativo mede de novo depois de uma pausa.");
		}
		ConfirmRequest arg = new ConfirmRequest("Correção de rede", "Executar \"" + name + "\"?", list.Where((string l) => l.Length > 0).ToList(), "Executar", flag ? "Entendo que a conexão pode cair e que pode ser necessário reiniciar o computador." : null);
		if (!_services.Confirm(arg))
		{
			_services.SetStatus("Nada foi alterado.");
			return;
		}
		IsBusy = true;
		try
		{
			_services.SetStatus("Executando: " + name + "…");
			FixOutcome fixOutcome = await _fixes.ApplyAsync(id, userConfirmed: true);
			string value = fixOutcome.Entry.Result switch
			{
				OperationResult.Success => "comando concluído", 
				OperationResult.Refused => "recusado", 
				OperationResult.Cancelled => "cancelado", 
				_ => "falhou", 
			};
			FixResult = $"{name}: {value}.\n{fixOutcome.Summary}";
			_services.SetStatus((fixOutcome.Entry.Result == OperationResult.Success) ? "Correção executada. Veja os números medidos." : "A correção não foi concluída.");
		}
		finally
		{
			IsBusy = false;
		}
	}
}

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

	private string _summary = "Click \"Diagnose my network\". Nothing changes at this step.";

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
			"net.dns-flush" => "Flush DNS cache", 
			"net.dhcp-renew" => "Renew DHCP lease", 
			"net.winsock-reset" => "Reset Winsock", 
			"net.ip-reset" => "Reset TCP/IP settings", 
			_ => id2, 
		};
		string riskText = op?.Risk switch
		{
			RiskLevel.HighImpact => "High impact", 
			RiskLevel.ReversibleChange => "Reversible change", 
			_ => "Low impact", 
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
		Summary = "Measuring gateway, DNS, proxy and adapters…";
		_services.SetStatus("Diagnosing the network…");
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
			Summary = ((readOnlyList.Count((NetworkFinding f) => f.Severity != FindingSeverity.Info) == 0) ? $"No problems found in this measurement ({connectionSnapshot.CapturedUtc.ToLocalTime():HH:mm:ss}). A short measurement is not final proof of connection quality." : $"{value} problem(s) and {value2} warning(s) found ({connectionSnapshot.CapturedUtc.ToLocalTime():HH:mm:ss}), most serious first.");
			_services.SetStatus("Diagnosis complete.");
		}
		catch (OperationCanceledException)
		{
			Summary = "Diagnosis cancelled. No partial result is shown.";
			_services.SetStatus("Diagnosis cancelled.");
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
			VpnProxyCategory.VpnConnectedLikely => "VPN detected and apparently connected", 
			VpnProxyCategory.VpnPossibleUnconfirmed => "Possible VPN, connection not confirmed", 
			VpnProxyCategory.ProxyConfigured => "Proxy set", 
			VpnProxyCategory.NoEvidence => "No evidence detected", 
			_ => "Inconclusive", 
		};
	}

	private async Task ApplyFixAsync(string id, string name)
	{
		if (!_services.Elevation.IsElevated)
		{
			_services.SetStatus("This fix requires administrator rights. Restart VZN Booster as administrator.");
			return;
		}
		OperationCatalog.TryGet(id, out AllowedOperation op);
		bool flag = AdvancedHighImpact.Contains(id);
		List<string> list = new List<string>
		{
			op?.Description ?? name,
			op?.Warning ?? string.Empty,
			"The app measures the gateway and DNS before and after (when the fix needs no restart) and shows the numbers side by side, without claiming the command caused the difference.",
			"The result is saved in the logs."
		};
		if ((object)op != null && op.RequiresRestart)
		{
			list.Add("This fix needs a computer RESTART to take full effect. There is no before and after comparison now.");
		}
		if (id == "net.ip-reset")
		{
			var staticAdapters = await Task.Run(() => NetworkAdapterReader.ReadAll()
				.Where(a => a.Status == "Up" && a.IPv4DhcpEnabled == false)
				.Select(a => a.Name)
				.ToList());
			if (staticAdapters.Count > 0)
			{
				list.Add("These adapters use a static IPv4 address, which this reset clears: " + string.Join(", ", staticAdapters)
					+ ". Write down their IP, gateway and DNS settings first (Network > Adapters, or ipconfig /all) so you can enter them again.");
			}
			list.Add("On Windows 10 and 11 this command often reports one component as \"failed\" with access denied. That key is protected by Windows. The app reads each line and reports a partial result instead of a plain failure.");
		}
		if (id == "net.dns-flush" || id == "net.dhcp-renew")
		{
			list.Add("If the connection drops for a few seconds, wait. The app measures again after a short pause.");
		}
		ConfirmRequest arg = new ConfirmRequest("Network fix", "Run \"" + name + "\"?", list.Where((string l) => l.Length > 0).ToList(), "Run", flag ? "I understand the connection can drop and a restart may be needed." : null);
		if (!_services.Confirm(arg))
		{
			_services.SetStatus("Nothing was changed.");
			return;
		}
		IsBusy = true;
		try
		{
			_services.SetStatus("Running: " + name + "…");
			FixOutcome outcome = await _fixes.ApplyAsync(id, userConfirmed: true);
			var text = new System.Text.StringBuilder();
			text.Append(name).Append(": ").Append(outcome.Headline).Append('.').Append('\n').Append(outcome.Summary);
			var failedSteps = outcome.Steps?.Where(st => !st.Ok).ToList();
			if (failedSteps is { Count: > 0 })
			{
				text.Append("\nNot reset:");
				foreach (ResetStep step in failedSteps)
				{
					text.Append("\n  • ").Append(step.Text);
				}
			}
			FixResult = text.ToString();
			_services.SetStatus(outcome.Status switch
			{
				FixStatus.Success => "Fix ran. See the result below.",
				FixStatus.PartialSuccess => "Fix partly completed. Restart the computer to finish.",
				_ => "The fix did not complete. See the reason below."
			});
		}
		finally
		{
			IsBusy = false;
		}
	}
}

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

	private string _planText = "Choose an adapter and a profile, then click \"Preview\". Nothing changes until you confirm.";

	private string _verdict = string.Empty;

	private string _lastBackupText = "No active DNS backup.";

	private string? _activeBackupId;

	private string _adaptersInfo = "Loading adapters…";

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
				DnsConfigSource.Automatic => "Automatic DNS (DHCP)", 
				DnsConfigSource.Static => "DNS manual", 
				_ => "DNS mode unknown", 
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
		AdaptersInfo = ((Adapters.Count == 0) ? "No active adapter with IPv4 found." : $"{Adapters.Count} active adapter(s).");
		BackupRecord backupRecord = (await _services.Backups.ListAsync()).FirstOrDefault((BackupRecord r) => r.Operation == "dns.apply" && r.Status.StartsWith("Applied", StringComparison.Ordinal));
		_activeBackupId = backupRecord?.Id;
		LastBackupText = (((object)backupRecord == null) ? "No active DNS backup." : $"Active DNS backup from {backupRecord.CreatedUtc.ToLocalTime():yyyy-MM-dd HH:mm} (adapter {backupRecord.Before.GetValueOrDefault("adapterName") ?? "?"}).");
		CommandManager.InvalidateRequerySuggested();
	}

	private bool TryPlan(out DnsApplyPlan? plan)
	{
		plan = null;
		if (SelectedAdapter == null || SelectedProfile == null)
		{
			PlanText = "Select an adapter and a DNS profile.";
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
			PlanText = $"Adapter: {plan.Adapter.Name}\nCurrent DNS: {CurrentShown(plan)}\nNew DNS: {plan.Profile.Name} ({string.Join(", ", plan.NewServers)})\n\n" + string.Join("\n", plan.Warnings.Select((string w) => "• " + w));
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
			_services.SetStatus("Changing the DNS requires administrator rights. Restart VZN Booster as administrator.");
			return;
		}
		List<string> list = new List<string>
		{
			"Adapter: " + plan.Adapter.Name + ". Only this adapter's IPv4 DNS changes.",
			"Current DNS: " + CurrentShown(plan),
			$"New DNS: {plan.Profile.Name}, {plan.Profile.Variant} ({string.Join(", ", plan.NewServers)})."
		};
		list.AddRange(plan.Warnings.Select((string w) => "• " + w));
		list.Add("Before the change, the current DNS is saved as a backup. Afterwards the settings are read again to verify the change, and the result is saved in the logs.");
		list.Add("The app runs real DNS queries before and after the change to compare latency. If this extra measurement fails, applying and verifying the DNS still continue normally.");
		list.Add("To undo: \"Restore previous DNS\" or the Restore page.");
		if (!plan.Profile.VerifiedAgainstOfficialSource)
		{
			list.Add("NOTE: VZN Booster has NOT yet checked this profile's addresses against the provider's official documentation (" + plan.Profile.DocumentationUrl + ").");
		}
		ConfirmRequest arg = new ConfirmRequest("Apply DNS", "Apply the DNS \"" + plan.Profile.Name + "\"?", list, "Apply DNS", plan.Profile.VerifiedAgainstOfficialSource ? null : "I checked the addresses in the provider's official documentation and want to apply them.");
		if (!_services.Confirm(arg))
		{
			_services.SetStatus("Nothing was changed.");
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
			_services.SetStatus("Measuring DNS before the change…");
			try
			{
				before = await _comparer.RunAsync(candidates, 1, TimeSpan.FromSeconds(2.0));
			}
			catch (Exception ex)
			{
				beforeError = ex.GetType().Name;
			}
			_services.SetStatus("Applying DNS…");
			DnsChangeOutcome outcome = await _services.Dns.ApplyAsync(plan, userConfirmed: true);
			if (outcome.Success)
			{
				_services.SetStatus("DNS applied. Measuring again for the comparison…");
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
			_services.SetStatus((!outcome.Success) ? "The DNS was not applied." : (((object)after != null) ? "DNS applied. Before and after comparison complete." : "DNS applied. The follow-up measurement was unavailable."));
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
			list.Add(new DnsCandidate("current", "Previous DNS", text));
		}
		string text2 = plan.NewServers.FirstOrDefault((string s) => s.Contains('.') && !s.Contains(':'));
		if (text2 != null && text2 != text)
		{
			list.Add(new DnsCandidate("new", "New DNS: " + plan.Profile.Name, text2));
		}
		if (list.Count == 0 && text2 != null)
		{
			list.Add(new DnsCandidate("new", "New DNS: " + plan.Profile.Name, text2));
		}
		return list;
	}

	private static string FormatApplyResult(string outcome, DnsComparison? before, DnsComparison? after, string? beforeError, string? afterError)
	{
		List<string> list = new List<string> { outcome, "", "Automatic before and after comparison (real DNS queries):" };
		if ((object)before == null)
		{
			list.Add("• Earlier measurement unavailable (" + (beforeError ?? "no result") + "). The change was not blocked because of this.");
		}
		if ((object)after == null)
		{
			list.Add("• Later measurement unavailable (" + (afterError ?? "DNS not applied or no result") + ").");
		}
		if ((object)before != null && (object)after != null)
		{
			foreach (DnsProviderResult later in after.Results)
			{
				DnsProviderResult dnsProviderResult = before.Results.FirstOrDefault((DnsProviderResult r) => r.Candidate.Id == later.Candidate.Id);
				list.Add(((object)dnsProviderResult == null) ? $"• {later.Candidate.Name}: after, {Detail(later)}." : $"• {later.Candidate.Name}: before, {Detail(dnsProviderResult)}. After, {Detail(later)}.");
			}
			DnsProviderResult dnsProviderResult2 = before.Results.FirstOrDefault((DnsProviderResult r) => r.Candidate.Id == "current");
			DnsProviderResult dnsProviderResult3 = after.Results.FirstOrDefault((DnsProviderResult r) => r.Candidate.Id == "new");
			if (Usable(dnsProviderResult2) && Usable(dnsProviderResult3))
			{
				double value2 = dnsProviderResult2.Stats.AvgMs.Value;
				double value3 = dnsProviderResult3.Stats.AvgMs.Value;
				double num = value2 - value3;
				double num2 = ((value2 > 0.0) ? (Math.Abs(num) / value2) : 0.0);
				list.Add((!(Math.Abs(num) >= 3.0) || !(num2 >= 0.2)) ? "No significant difference between the previous and the new DNS in this measurement (rule: at least 3 ms and 20%)." : ((num > 0.0) ? $"The new DNS answered {num:0.0} ms faster than the previous one in this measurement." : $"The new DNS answered {Math.Abs(num):0.0} ms slower than the previous one in this measurement."));
			}
			else
			{
				list.Add("Not enough data for a direct verdict between the previous and the new DNS.");
			}
		}
		list.Add("Results include caching and momentary network conditions. Faster DNS resolution does not mean lower ping in games.");
		return string.Join("\n", list);
		static string Detail(DnsProviderResult result)
		{
			return $"average {Ms(result.Stats.AvgMs)}, {result.Stats.Received}/{result.Queries} replies";
		}
		static string Ms(double? value)
		{
			if (value.HasValue)
			{
				double valueOrDefault = value.GetValueOrDefault();
				return $"{valueOrDefault:0.0} ms";
			}
			return "unavailable";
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
			_services.SetStatus("Restoring the DNS requires administrator rights. Restart VZN Booster as administrator.");
			return;
		}
		ConfirmRequest arg = new ConfirmRequest("Restore DNS", "Restore the previous DNS settings?", new string[2] { "The previous mode is restored: automatic (DHCP) or the manual servers that were set.", "The result is verified and saved in the logs." }, "Restore DNS");
		if (!_services.Confirm(arg))
		{
			return;
		}
		SetBusy(value: true);
		try
		{
			DnsChangeOutcome dnsChangeOutcome = await _services.Dns.RestoreAsync(activeBackupId, userConfirmed: true);
			PlanText = dnsChangeOutcome.Message;
			_services.SetStatus(dnsChangeOutcome.Success ? "DNS restored." : "The DNS was not restored.");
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
			list.Insert(0, new DnsCandidate("current", "Adapter's current DNS", current));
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
					_services.SetStatus("Testing DNS: " + name);
				});
				DnsComparison dnsComparison = await _comparer.RunAsync(list, 3, TimeSpan.FromSeconds(2.0), progress, cts.Token);
				foreach (DnsProviderResult item2 in dnsComparison.Results.OrderBy((DnsProviderResult r) => r.Stats.AvgMs.GetValueOrDefault(double.MaxValue)))
				{
					CompareResults.Add(new DnsResultRow(item2.Candidate.Name, $"average {Ms(item2.Stats.AvgMs)} • min {Ms(item2.Stats.MinMs)} • max {Ms(item2.Stats.MaxMs)} • jitter {Ms(item2.Stats.JitterMs)} • failures {item2.Failures}/{item2.Queries}"));
				}
				Verdict = $"{((dnsComparison.Kind == MeasurementKind.Measured) ? "MEASURED" : "UNAVAILABLE")} at {dnsComparison.StartedUtc.ToLocalTime():HH:mm:ss}, {DnsComparer.Domains.Count * 3} queries per server. {dnsComparison.Verdict}";
				_services.SetStatus("Comparison complete.");
			}
			catch (OperationCanceledException)
			{
				Verdict = "Comparison cancelled. No partial result is shown.";
				_services.SetStatus("Comparison cancelled.");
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

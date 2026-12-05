using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Backup;
using VznBooster.Core.Commands;
using VznBooster.Core.Logging;
using VznBooster.Core.Networking;

namespace VznBooster.Core.Dns;

public sealed class DnsChangeService
{
	public const string BackupOperation = "dns.apply";

	private readonly SystemOperationExecutor _exec;

	private readonly BackupStore _backups;

	private readonly IAdapterSource _adapters;

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public DnsChangeService(SystemOperationExecutor exec, BackupStore backups, IAdapterSource adapters)
	{
		_exec = exec ?? throw new ArgumentNullException("exec");
		_backups = backups ?? throw new ArgumentNullException("backups");
		_adapters = adapters ?? throw new ArgumentNullException("adapters");
	}

	public DnsApplyPlan Plan(string adapterId, string profileId)
	{
		string profileId2 = profileId;
		NetworkAdapterInfo networkAdapterInfo = Find(adapterId) ?? throw new ArgumentException("Adapter not found.", "adapterId");
		DnsProfile dnsProfile = DnsProfiles.All.FirstOrDefault((DnsProfile p) => p.Id == profileId2) ?? throw new ArgumentException("Unknown DNS profile.", "profileId");
		if (!string.Equals(networkAdapterInfo.Status, "Up", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("The adapter is not active.");
		}
		if (!networkAdapterInfo.InterfaceIndex.HasValue)
		{
			throw new InvalidOperationException("The adapter does not have IPv4 enabled and is not supported.");
		}
		List<string> list = new List<string> { "Only the IPv4 DNS is changed.", "DNS mainly affects name resolution. It does not guarantee lower ping in games." };
		if (dnsProfile.FiltersDomains)
		{
			list.Add("This profile filters domains: it can block sites or override filters you already use.");
		}
		if (networkAdapterInfo.DnsSource == DnsConfigSource.Unknown)
		{
			list.Add("Could not tell whether the current DNS is automatic or manual, so the change is refused.");
		}
		string currentDescription = networkAdapterInfo.DnsSource switch
		{
			DnsConfigSource.Automatic => "Automatic (DHCP)", 
			DnsConfigSource.Static => "Manual: " + string.Join(", ", networkAdapterInfo.StaticDnsServers), 
			_ => "Undetermined", 
		};
		return new DnsApplyPlan(networkAdapterInfo, dnsProfile, dnsProfile.IPv4, currentDescription, list);
	}

	public async Task<DnsChangeOutcome> ApplyAsync(DnsApplyPlan plan, bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(plan, "plan");
		if (!userConfirmed)
		{
			return Fail("Explicit confirmation missing. Nothing was changed.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			NetworkAdapterInfo adapter = Find(plan.Adapter.Id);
			if ((object)adapter == null || !adapter.InterfaceIndex.HasValue)
			{
				return Fail("The adapter is no longer available.");
			}
			if (adapter.DnsSource == DnsConfigSource.Unknown)
			{
				return Fail("The current DNS cannot be read safely. Nothing was changed.");
			}
			Dictionary<string, string> before = new Dictionary<string, string>
			{
				["adapterId"] = adapter.Id,
				["adapterName"] = adapter.Name,
				["source"] = adapter.DnsSource.ToString(),
				["staticServers"] = string.Join(",", adapter.StaticDnsServers),
				["profile"] = plan.Profile.Id
			};
			BackupRecord backup = await _backups.CreateAsync("dns.apply", before, "DnsChangeService.RestoreAsync(backupId)", ct).ConfigureAwait(continueOnCapturedContext: false);
			ValidatedOperation operation = DnsOperations.Set(adapter.InterfaceIndex.Value, plan.NewServers);
			OperationLogEntry entry = await _exec.ExecuteAsync(operation, userConfirmed: true, backup.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			if (entry.Result != 0)
			{
				await _backups.CompleteAsync(backup.Id, new Dictionary<string, string>(), "Failed. Final state not confirmed", ct).ConfigureAwait(continueOnCapturedContext: false);
				return new DnsChangeOutcome(Success: false, Verified: false, $"The change did not complete ({entry.Result}). {entry.StdErr}".Trim(), backup.Id, entry);
			}
			NetworkAdapterInfo networkAdapterInfo = Find(adapter.Id);
			bool verified = (object)networkAdapterInfo != null && SameSet(Ipv4Only(networkAdapterInfo.DnsServers), plan.NewServers);
			BackupStore backups = _backups;
			string id = backup.Id;
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			IReadOnlyList<string> values;
			if ((object)networkAdapterInfo != null)
			{
				values = Ipv4Only(networkAdapterInfo.DnsServers);
			}
			else
			{
				IReadOnlyList<string> readOnlyList = Array.Empty<string>();
				values = readOnlyList;
			}
			dictionary["servers"] = string.Join(",", values);
			dictionary["verified"] = verified.ToString();
			await backups.CompleteAsync(id, dictionary, verified ? "Applied and verified" : "Applied, verification failed", ct).ConfigureAwait(continueOnCapturedContext: false);
			return new DnsChangeOutcome(Success: true, verified, verified ? "DNS applied and verified." : "The command finished, but reading the settings back did not confirm the new DNS.", backup.Id, entry);
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task<DnsChangeOutcome> RestoreAsync(string backupId, bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		if (!userConfirmed)
		{
			return Fail("Explicit confirmation missing. Nothing was changed.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			BackupRecord rec = await _backups.GetAsync(backupId, ct).ConfigureAwait(continueOnCapturedContext: false);
			if ((object)rec == null || rec.Operation != "dns.apply")
			{
				return Fail("DNS backup not found.");
			}
			if (!rec.Before.TryGetValue("adapterId", out string value) || !rec.Before.TryGetValue("source", out string src))
			{
				return Fail("Backup is invalid or incomplete.");
			}
			NetworkAdapterInfo adapter = Find(value);
			if ((object)adapter == null || !adapter.InterfaceIndex.HasValue)
			{
				return Fail("The backup's adapter no longer exists.");
			}
			IReadOnlyList<string> expected = Array.Empty<string>();
			ValidatedOperation operation;
			if (src == "Automatic")
			{
				operation = DnsOperations.Reset(adapter.InterfaceIndex.Value);
			}
			else
			{
				if (!(src == "Static"))
				{
					return Fail("The backup does not record the previous DNS mode. Nothing was changed.");
				}
				rec.Before.TryGetValue("staticServers", out string value2);
				expected = (value2 ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
				try
				{
					operation = DnsOperations.Set(adapter.InterfaceIndex.Value, expected);
				}
				catch (ArgumentException)
				{
					return Fail("The backup contains invalid DNS addresses. Nothing was changed.");
				}
			}
			OperationLogEntry entry = await _exec.ExecuteAsync(operation, userConfirmed: true, rec.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			IReadOnlyDictionary<string, string> after = rec.After ?? new Dictionary<string, string>();
			if (entry.Result != 0)
			{
				await _backups.CompleteAsync(rec.Id, after, "Restore failed", ct).ConfigureAwait(continueOnCapturedContext: false);
				return new DnsChangeOutcome(Success: false, Verified: false, $"The restore did not complete ({entry.Result}). {entry.StdErr}".Trim(), rec.Id, entry);
			}
			NetworkAdapterInfo networkAdapterInfo = Find(adapter.Id);
			bool verified = (object)networkAdapterInfo != null && ((src == "Automatic") ? (networkAdapterInfo.DnsSource == DnsConfigSource.Automatic) : SameSet(Ipv4Only(networkAdapterInfo.DnsServers), expected));
			await _backups.CompleteAsync(rec.Id, after, verified ? "Restored and verified" : "Restored, verification failed", ct).ConfigureAwait(continueOnCapturedContext: false);
			return new DnsChangeOutcome(Success: true, verified, verified ? "Previous settings restored and verified." : "The command finished, but reading the settings back did not confirm the restore.", rec.Id, entry);
		}
		finally
		{
			_gate.Release();
		}
	}

	private NetworkAdapterInfo? Find(string id)
	{
		string id2 = id;
		return _adapters.ReadAll().FirstOrDefault((NetworkAdapterInfo a) => string.Equals(a.Id, id2, StringComparison.OrdinalIgnoreCase));
	}

	private static DnsChangeOutcome Fail(string message)
	{
		return new DnsChangeOutcome(Success: false, Verified: false, message, null, null);
	}

	private static IReadOnlyList<string> Ipv4Only(IEnumerable<string> addresses)
	{
		IPAddress address;
		return (from a in addresses
			where IPAddress.TryParse(a, out address) && address.AddressFamily == AddressFamily.InterNetwork
			select IPAddress.Parse(a).ToString()).ToList();
	}

	private static bool SameSet(IEnumerable<string> a, IEnumerable<string> b)
	{
		return a.Select(Canon).ToHashSet().SetEquals(b.Select(Canon));
	}

	private static string Canon(string s)
	{
		if (!IPAddress.TryParse(s, out IPAddress address))
		{
			return s;
		}
		return address.ToString();
	}
}

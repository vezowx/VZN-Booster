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
		NetworkAdapterInfo networkAdapterInfo = Find(adapterId) ?? throw new ArgumentException("Adaptador não encontrado.", "adapterId");
		DnsProfile dnsProfile = DnsProfiles.All.FirstOrDefault((DnsProfile p) => p.Id == profileId2) ?? throw new ArgumentException("Perfil DNS desconhecido.", "profileId");
		if (!string.Equals(networkAdapterInfo.Status, "Up", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("O adaptador não está ativo.");
		}
		if (!networkAdapterInfo.InterfaceIndex.HasValue)
		{
			throw new InvalidOperationException("O adaptador não tem IPv4 habilitado e não é suportado.");
		}
		List<string> list = new List<string> { "Somente o DNS IPv4 será alterado.", "O DNS afeta principalmente a resolução de nomes; não há garantia de redução de ping em partidas." };
		if (dnsProfile.Variant.Contains("bloque", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("Este perfil filtra domínios: pode bloquear sites ou sobrepor filtros que você já usa.");
		}
		if (networkAdapterInfo.DnsSource == DnsConfigSource.Unknown)
		{
			list.Add("Não foi possível determinar se o DNS atual é automático ou manual: a aplicação será recusada.");
		}
		string currentDescription = networkAdapterInfo.DnsSource switch
		{
			DnsConfigSource.Automatic => "Automático (DHCP)", 
			DnsConfigSource.Static => "Manual: " + string.Join(", ", networkAdapterInfo.StaticDnsServers), 
			_ => "Indeterminado", 
		};
		return new DnsApplyPlan(networkAdapterInfo, dnsProfile, dnsProfile.IPv4, currentDescription, list);
	}

	public async Task<DnsChangeOutcome> ApplyAsync(DnsApplyPlan plan, bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(plan, "plan");
		if (!userConfirmed)
		{
			return Fail("Confirmação explícita ausente; nada foi alterado.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			NetworkAdapterInfo adapter = Find(plan.Adapter.Id);
			if ((object)adapter == null || !adapter.InterfaceIndex.HasValue)
			{
				return Fail("O adaptador não está mais disponível.");
			}
			if (adapter.DnsSource == DnsConfigSource.Unknown)
			{
				return Fail("Não é possível determinar o DNS atual com segurança; nada foi alterado.");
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
				await _backups.CompleteAsync(backup.Id, new Dictionary<string, string>(), "Falhou; estado final não confirmado", ct).ConfigureAwait(continueOnCapturedContext: false);
				return new DnsChangeOutcome(Success: false, Verified: false, $"A alteração não foi concluída ({entry.Result}). {entry.StdErr}".Trim(), backup.Id, entry);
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
			await backups.CompleteAsync(id, dictionary, verified ? "Aplicado e verificado" : "Aplicado, verificação falhou", ct).ConfigureAwait(continueOnCapturedContext: false);
			return new DnsChangeOutcome(Success: true, verified, verified ? "DNS aplicado e verificado." : "O comando foi concluído, mas a leitura posterior não confirmou o novo DNS.", backup.Id, entry);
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
			return Fail("Confirmação explícita ausente; nada foi alterado.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			BackupRecord rec = await _backups.GetAsync(backupId, ct).ConfigureAwait(continueOnCapturedContext: false);
			if ((object)rec == null || rec.Operation != "dns.apply")
			{
				return Fail("Backup de DNS não encontrado.");
			}
			if (!rec.Before.TryGetValue("adapterId", out string value) || !rec.Before.TryGetValue("source", out string src))
			{
				return Fail("Backup inválido ou incompleto.");
			}
			NetworkAdapterInfo adapter = Find(value);
			if ((object)adapter == null || !adapter.InterfaceIndex.HasValue)
			{
				return Fail("O adaptador do backup não existe mais.");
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
					return Fail("O backup não registra o modo de DNS anterior; nada foi alterado.");
				}
				rec.Before.TryGetValue("staticServers", out string value2);
				expected = (value2 ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
				try
				{
					operation = DnsOperations.Set(adapter.InterfaceIndex.Value, expected);
				}
				catch (ArgumentException)
				{
					return Fail("O backup contém endereços DNS inválidos; nada foi alterado.");
				}
			}
			OperationLogEntry entry = await _exec.ExecuteAsync(operation, userConfirmed: true, rec.Id, ct).ConfigureAwait(continueOnCapturedContext: false);
			IReadOnlyDictionary<string, string> after = rec.After ?? new Dictionary<string, string>();
			if (entry.Result != 0)
			{
				await _backups.CompleteAsync(rec.Id, after, "Restauração falhou", ct).ConfigureAwait(continueOnCapturedContext: false);
				return new DnsChangeOutcome(Success: false, Verified: false, $"A restauração não foi concluída ({entry.Result}). {entry.StdErr}".Trim(), rec.Id, entry);
			}
			NetworkAdapterInfo networkAdapterInfo = Find(adapter.Id);
			bool verified = (object)networkAdapterInfo != null && ((src == "Automatic") ? (networkAdapterInfo.DnsSource == DnsConfigSource.Automatic) : SameSet(Ipv4Only(networkAdapterInfo.DnsServers), expected));
			await _backups.CompleteAsync(rec.Id, after, verified ? "Restaurado e verificado" : "Restaurado, verificação falhou", ct).ConfigureAwait(continueOnCapturedContext: false);
			return new DnsChangeOutcome(Success: true, verified, verified ? "Configuração anterior restaurada e verificada." : "O comando foi concluído, mas a leitura posterior não confirmou a restauração.", rec.Id, entry);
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

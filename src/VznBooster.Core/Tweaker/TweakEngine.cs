using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Backup;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Tweaker;

public sealed class TweakEngine
{
	public const string BackupOperation = "tweak.apply";

	private readonly IRegistryAccessor _registry;

	private readonly BackupStore _backups;

	private readonly IOperationLog _log;

	private readonly Func<int> _windowsBuild;

	private readonly Func<TweakHardwareInfo>? _hardwareInfo;

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public TweakEngine(IRegistryAccessor registry, BackupStore backups, IOperationLog log, Func<int>? windowsBuild = null, Func<TweakHardwareInfo>? hardwareInfo = null)
	{
		_registry = registry ?? throw new ArgumentNullException("registry");
		_backups = backups ?? throw new ArgumentNullException("backups");
		_log = log ?? throw new ArgumentNullException("log");
		_windowsBuild = windowsBuild ?? ((Func<int>)(() => Environment.OSVersion.Version.Build));
		_hardwareInfo = hardwareInfo;
	}

	public TweakHardwareInfo? GetHardwareInfo()
	{
		return _hardwareInfo?.Invoke();
	}

	public bool IsApplicable(TweakDefinition def, out string? reason)
	{
		int num = _windowsBuild();
		int? minBuild = def.MinBuild;
		if (minBuild.HasValue)
		{
			int valueOrDefault = minBuild.GetValueOrDefault();
			if (num < valueOrDefault)
			{
				reason = $"Requer Windows build {valueOrDefault} ou superior.";
				return false;
			}
		}
		minBuild = def.MaxBuild;
		if (minBuild.HasValue)
		{
			int valueOrDefault2 = minBuild.GetValueOrDefault();
			if (num > valueOrDefault2)
			{
				reason = def.CompatibilityNote ?? $"Não disponível neste Windows (build {num}).";
				return false;
			}
		}
		reason = null;
		return true;
	}

	public TweakState GetState(TweakDefinition def)
	{
		TweakDefinition def2 = def;
		ArgumentNullException.ThrowIfNull(def2, "def");
		string reason;
		bool applicable = IsApplicable(def2, out reason);
		try
		{
			ValueSnapshot[] snaps = ReadAll(def2);
			List<bool> source = snaps.Select((ValueSnapshot s, int i) => Matches(def2.Changes[i], s)).ToList();
			TweakStatus status = (source.All((bool m) => m) ? TweakStatus.Applied : (source.Any((bool m) => m) ? TweakStatus.Partial : TweakStatus.NotApplied));
			List<string> currentValues = def2.Changes.Select((RegistryChange c, int i) => c.ValueName + ": " + snaps[i].Describe()).ToList();
			return new TweakState(def2, applicable, reason, status, currentValues);
		}
		catch (Exception ex) when (IsRegistryError(ex))
		{
			return new TweakState(def2, applicable, reason ?? ("Estado atual indisponível (" + ex.GetType().Name + ")."), TweakStatus.Unknown, new string[1] { "indisponível" });
		}
	}

	public async Task<BackupRecord?> FindActiveBackupAsync(string tweakId, CancellationToken ct = default(CancellationToken))
	{
		string tweakId2 = tweakId;
		string value;
		return (from r in await _backups.ListAsync(ct).ConfigureAwait(continueOnCapturedContext: false)
			where r.Operation == "tweak.apply" && r.Before.TryGetValue("tweakId", out value) && value == tweakId2 && r.Status.StartsWith("Aplicado", StringComparison.Ordinal)
			orderby r.CreatedUtc descending
			select r).FirstOrDefault();
	}

	public async Task<TweakOutcome> ApplyAsync(string tweakId, bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		TweakDefinition def = TweakCatalog.Find(tweakId) ?? throw new ArgumentException("Ajuste desconhecido: " + tweakId, "tweakId");
		if (!userConfirmed)
		{
			return Result(TweakResultKind.Refused, "Confirmação explícita ausente; nada foi alterado.");
		}
		if (!IsApplicable(def, out string reason))
		{
			return Result(TweakResultKind.Refused, reason ?? "Ajuste indisponível neste Windows.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Stopwatch sw = Stopwatch.StartNew();
			ValueSnapshot[] before;
			try
			{
				before = ReadAll(def);
			}
			catch (Exception ex) when (IsRegistryError(ex))
			{
				string msg = "Não foi possível ler o estado atual com segurança (" + ex.GetType().Name + "); nada foi alterado.";
				await LogAsync("apply", def, Args(def, null), OperationResult.Failed, msg, null, restart: false, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
				return Result(TweakResultKind.Failed, msg);
			}
			if (before.Select((ValueSnapshot s, int i) => Matches(def.Changes[i], s)).All((bool m) => m))
			{
				return Result(TweakResultKind.AlreadyApplied, "Este ajuste já está aplicado; nada foi alterado.");
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>
			{
				["tweakId"] = def.Id,
				["tweakName"] = def.Name,
				["risk"] = def.Risk.ToString(),
				["restart"] = def.Restart.ToString()
			};
			for (int j = 0; j < def.Changes.Count; j++)
			{
				dictionary[$"reg.{j}.path"] = def.Changes[j].KeyPath;
				dictionary[$"reg.{j}.name"] = def.Changes[j].ValueName;
				dictionary[$"reg.{j}.before"] = before[j].Encode();
			}
			BackupRecord backup = await _backups.CreateAsync("tweak.apply", dictionary, "TweakEngine.RestoreAsync(backupId)", ct).ConfigureAwait(continueOnCapturedContext: false);
			List<int> list = new List<int>();
			try
			{
				for (int k = 0; k < def.Changes.Count; k++)
				{
					RegistryChange registryChange = def.Changes[k];
					_registry.Write(registryChange.KeyPath, registryChange.ValueName, registryChange.Kind, registryChange.Desired);
					list.Add(k);
				}
			}
			catch (Exception ex2) when (IsRegistryError(ex2))
			{
				bool rolledBack = TryRollback(def, before, list);
				string status = (rolledBack ? "Falhou; estado anterior restaurado" : "Falhou; estado parcial — verifique");
				await _backups.CompleteAsync(backup.Id, new Dictionary<string, string>(), status, ct).ConfigureAwait(continueOnCapturedContext: false);
				string msg = (rolledBack ? ("A aplicação falhou (" + ex2.GetType().Name + ") e o estado anterior foi restaurado.") : ("A aplicação falhou (" + ex2.GetType().Name + ") e a restauração automática também falhou: verifique o ajuste manualmente."));
				await LogAsync("apply", def, Args(def, null), OperationResult.Failed, msg, backup.Id, restart: false, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
				return new TweakOutcome(TweakResultKind.Failed, msg, backup.Id, Verified: false, Array.Empty<string>());
			}
			ValueSnapshot[] after;
			try
			{
				after = ReadAll(def);
			}
			catch (Exception ex3) when (IsRegistryError(ex3))
			{
				after = Array.Empty<ValueSnapshot>();
			}
			bool verified = after.Length == def.Changes.Count && after.Select((ValueSnapshot s, int i) => Matches(def.Changes[i], s)).All((bool m) => m);
			Dictionary<string, string> dictionary2 = new Dictionary<string, string>
			{
				["verified"] = verified.ToString(),
				["appliedUtc"] = DateTimeOffset.UtcNow.ToString("O")
			};
			for (int l = 0; l < after.Length; l++)
			{
				dictionary2[$"reg.{l}.after"] = after[l].Encode();
			}
			await _backups.CompleteAsync(backup.Id, dictionary2, verified ? "Aplicado e verificado" : "Aplicado, verificação falhou", ct).ConfigureAwait(continueOnCapturedContext: false);
			string text = def.Restart switch
			{
				RestartRequirement.SignOut => " Encerre a sessão do Windows e entre de novo para que a mudança tenha efeito.", 
				RestartRequirement.Restart => " Reinicie o computador para que a mudança tenha efeito.", 
				_ => string.Empty, 
			};
			string text2 = $"antes: [{string.Join("; ", before.Select((ValueSnapshot b) => b.Describe()))}] depois: [{string.Join("; ", after.Select((ValueSnapshot a) => a.Describe()))}]";
			string message = (verified ? ("Ajuste aplicado e verificado." + text) : "O registro foi escrito, mas a leitura posterior não confirmou o novo valor.");
			await LogAsync("apply", def, Args(def, null), (!verified) ? OperationResult.Failed : OperationResult.Success, message + " " + text2, backup.Id, def.Restart == RestartRequirement.Restart && verified, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
			return new TweakOutcome((!verified) ? TweakResultKind.Failed : TweakResultKind.Success, message, backup.Id, verified, Array.Empty<string>());
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task<TweakOutcome> RestoreAsync(string backupId, bool userConfirmed, bool overrideConflict = false, CancellationToken ct = default(CancellationToken))
	{
		if (!userConfirmed)
		{
			return Result(TweakResultKind.Refused, "Confirmação explícita ausente; nada foi alterado.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Stopwatch sw = Stopwatch.StartNew();
			BackupRecord rec = await _backups.GetAsync(backupId, ct).ConfigureAwait(continueOnCapturedContext: false);
			if ((object)rec == null || rec.Operation != "tweak.apply")
			{
				return Result(TweakResultKind.Refused, "Backup de ajuste não encontrado.");
			}
			if (!rec.Before.TryGetValue("tweakId", out string value))
			{
				return Result(TweakResultKind.Refused, "Backup inválido: não identifica o ajuste.");
			}
			TweakDefinition def = TweakCatalog.Find(value);
			if ((object)def == null)
			{
				return Result(TweakResultKind.Refused, "Este backup pertence a um ajuste que não existe mais no catálogo.");
			}
			if (!rec.Status.StartsWith("Aplicado", StringComparison.Ordinal))
			{
				return Result(TweakResultKind.Refused, "Este backup está no estado \"" + rec.Status + "\" e não pode ser restaurado.");
			}
			ValueSnapshot[] before = new ValueSnapshot[def.Changes.Count];
			for (int i = 0; i < def.Changes.Count; i++)
			{
				if (!rec.Before.TryGetValue($"reg.{i}.path", out string value2) || value2 != def.Changes[i].KeyPath || !rec.Before.TryGetValue($"reg.{i}.name", out string value3) || value3 != def.Changes[i].ValueName || !rec.Before.TryGetValue($"reg.{i}.before", out string value4))
				{
					return Result(TweakResultKind.Refused, "O backup não corresponde ao catálogo de ajustes; nada foi alterado.");
				}
				try
				{
					before[i] = ValueSnapshot.Decode(value4);
				}
				catch (FormatException)
				{
					return Result(TweakResultKind.Refused, "O backup contém um valor ilegível; nada foi alterado.");
				}
			}
			ValueSnapshot[] current;
			try
			{
				current = ReadAll(def);
			}
			catch (Exception ex2) when (IsRegistryError(ex2))
			{
				string msg = "Não foi possível ler o estado atual com segurança (" + ex2.GetType().Name + "); nada foi alterado.";
				await LogAsync("restore", def, Args(def, before), OperationResult.Failed, msg, rec.Id, restart: false, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
				return Result(TweakResultKind.Failed, msg);
			}
			List<string> conflicts = new List<string>();
			IReadOnlyDictionary<string, string> after = rec.After;
			if (after != null)
			{
				for (int j = 0; j < def.Changes.Count; j++)
				{
					if (after.TryGetValue($"reg.{j}.after", out var value5) && !Equal(ValueSnapshot.Decode(value5), current[j]))
					{
						conflicts.Add($"{def.Changes[j].ValueName}: o valor atual ({current[j].Describe()}) é diferente do que o VZN Booster aplicou ({ValueSnapshot.Decode(value5).Describe()}).");
					}
				}
			}
			if (conflicts.Count > 0 && !overrideConflict)
			{
				return new TweakOutcome(TweakResultKind.Conflict, "O valor foi alterado depois da aplicação (por outro programa ou por você). Confirme novamente para sobrescrevê-lo com o estado anterior.", rec.Id, Verified: false, conflicts);
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(rec.After ?? new Dictionary<string, string>());
			try
			{
				for (int k = 0; k < def.Changes.Count; k++)
				{
					Put(def.Changes[k], before[k]);
				}
			}
			catch (Exception ex3) when (IsRegistryError(ex3))
			{
				dictionary["restore.utc"] = DateTimeOffset.UtcNow.ToString("O");
				dictionary["restore.verified"] = bool.FalseString;
				await _backups.CompleteAsync(rec.Id, dictionary, "Reversão falhou; estado parcial — verifique", ct).ConfigureAwait(continueOnCapturedContext: false);
				string msg = "A reversão falhou (" + ex3.GetType().Name + "); o ajuste pode estar parcialmente revertido. Verifique o estado atual.";
				await LogAsync("restore", def, Args(def, before), OperationResult.Failed, msg, rec.Id, restart: false, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
				return new TweakOutcome(TweakResultKind.Failed, msg, rec.Id, Verified: false, Array.Empty<string>());
			}
			bool verified;
			try
			{
				verified = ReadAll(def).Select(Equal3(before)).All((bool x) => x);
			}
			catch (Exception ex4) when (IsRegistryError(ex4))
			{
				verified = false;
			}
			dictionary["restore.utc"] = DateTimeOffset.UtcNow.ToString("O");
			dictionary["restore.verified"] = verified.ToString();
			await _backups.CompleteAsync(rec.Id, dictionary, verified ? "Revertido e verificado" : "Revertido, verificação falhou", ct).ConfigureAwait(continueOnCapturedContext: false);
			string message = (verified ? "Ajuste revertido e verificado." : "O comando de reversão foi executado, mas a leitura posterior não confirmou o estado anterior.");
			await LogAsync("restore", def, Args(def, before), (!verified) ? OperationResult.Failed : OperationResult.Success, message + " Estado restaurado: [" + string.Join("; ", before.Select((ValueSnapshot b) => b.Describe())) + "]", rec.Id, restart: false, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
			int kind = ((!verified) ? 4 : 0);
			string id = rec.Id;
			bool verified2 = verified;
			object conflicts2;
			if (conflicts.Count <= 0)
			{
				IReadOnlyList<string> readOnlyList = Array.Empty<string>();
				conflicts2 = readOnlyList;
			}
			else
			{
				conflicts2 = conflicts;
			}
			return new TweakOutcome((TweakResultKind)kind, message, id, verified2, (IReadOnlyList<string>)conflicts2);
		}
		finally
		{
			_gate.Release();
		}
	}

	private ValueSnapshot[] ReadAll(TweakDefinition def)
	{
		return def.Changes.Select((RegistryChange c) => _registry.Read(c.KeyPath, c.ValueName)).ToArray();
	}

	private void Put(RegistryChange change, ValueSnapshot snapshot)
	{
		if (!snapshot.Exists)
		{
			_registry.Delete(change.KeyPath, change.ValueName);
		}
		else
		{
			_registry.Write(change.KeyPath, change.ValueName, snapshot.Kind.Value, snapshot.Value ?? string.Empty);
		}
	}

	private bool TryRollback(TweakDefinition def, ValueSnapshot[] before, List<int> written)
	{
		bool result = true;
		foreach (int item in Enumerable.Reverse(written))
		{
			try
			{
				Put(def.Changes[item], before[item]);
			}
			catch (Exception ex) when (IsRegistryError(ex))
			{
				result = false;
			}
		}
		return result;
	}

	private static bool Matches(RegistryChange change, ValueSnapshot snap)
	{
		if (snap.Exists && snap.Kind == change.Kind)
		{
			return SameValue(change.Kind, snap.Value, change.Desired);
		}
		return false;
	}

	private static bool Equal(ValueSnapshot a, ValueSnapshot b)
	{
		if (a.Exists == b.Exists && a.Kind == b.Kind)
		{
			if (a.Exists)
			{
				return SameValue(a.Kind.Value, a.Value, b.Value);
			}
			return true;
		}
		return false;
	}

	private static Func<ValueSnapshot, int, bool> Equal3(ValueSnapshot[] expected)
	{
		ValueSnapshot[] expected2 = expected;
		return (ValueSnapshot s, int i) => Equal(expected2[i], s);
	}

	private static bool SameValue(RegKind kind, string? a, string? b)
	{
		if (kind != 0 || !long.TryParse(a, out var result) || !long.TryParse(b, out var result2))
		{
			return string.Equals(a, b, StringComparison.Ordinal);
		}
		return result == result2;
	}

	private static bool IsRegistryError(Exception ex)
	{
		if (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException || ex is NotSupportedException)
		{
			return true;
		}
		return false;
	}

	private static IReadOnlyList<string> Args(TweakDefinition def, ValueSnapshot[]? values)
	{
		ValueSnapshot[] values2 = values;
		return def.Changes.Select((RegistryChange c, int i) => $"HKCU\\{c.KeyPath}\\{c.ValueName} = {((values2 == null) ? c.Desired : values2[i].Describe())}").ToList();
	}

	private static TweakOutcome Result(TweakResultKind kind, string message)
	{
		return new TweakOutcome(kind, message, null, Verified: false, Array.Empty<string>());
	}

	private Task LogAsync(string verb, TweakDefinition def, IReadOnlyList<string> args, OperationResult result, string summary, string? backupId, bool restart, TimeSpan duration)
	{
		return _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Tweaker", "tweak." + verb + ":" + def.Id, null, args, null, summary, null, duration, result, restart, backupId, Redacted: false), CancellationToken.None);
	}
}

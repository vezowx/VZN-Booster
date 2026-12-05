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
using VznBooster.Core.Tweaker;

namespace VznBooster.Core.Startup;

public sealed class StartupEngine
{
	public const string BackupOperation = "startup.change";

	private readonly IStartupRegistry _registry;

	private readonly StartupEnumerator _enumerator;

	private readonly BackupStore _backups;

	private readonly IOperationLog _log;

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public StartupEngine(IStartupRegistry registry, StartupEnumerator enumerator, BackupStore backups, IOperationLog log)
	{
		_registry = registry ?? throw new ArgumentNullException("registry");
		_enumerator = enumerator ?? throw new ArgumentNullException("enumerator");
		_backups = backups ?? throw new ArgumentNullException("backups");
		_log = log ?? throw new ArgumentNullException("log");
	}

	public IReadOnlyList<StartupEntry> Enumerate()
	{
		return _enumerator.Enumerate();
	}

	private static string? ApprovedPathFor(StartupSource s)
	{
		return s switch
		{
			StartupSource.CurrentUserRun => "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", 
			StartupSource.UserStartupFolder => "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\StartupFolder", 
			_ => null, 
		};
	}

	private static string ValueNameOf(StartupEntry e)
	{
		if (e.Source != StartupSource.UserStartupFolder)
		{
			return e.Name;
		}
		string id = e.Id;
		int num = e.Id.IndexOf('|') + 1;
		return id.Substring(num, id.Length - num);
	}

	private static string Encode(byte[]? v)
	{
		if (v != null)
		{
			return Convert.ToHexString(v);
		}
		return "absent";
	}

	private static byte[]? Decode(string s)
	{
		if (!(s == "absent"))
		{
			return Convert.FromHexString(s);
		}
		return null;
	}

	public async Task<TweakOutcome> SetEnabledAsync(string entryId, bool enable, bool userConfirmed, bool acknowledgeSecurity = false, CancellationToken ct = default(CancellationToken))
	{
		string entryId2 = entryId;
		if (!userConfirmed)
		{
			return Fail(TweakResultKind.Refused, "Explicit confirmation missing. Nothing was changed.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Stopwatch sw = Stopwatch.StartNew();
			StartupEntry entry = _enumerator.Enumerate().FirstOrDefault((StartupEntry e) => e.Id == entryId2);
			if ((object)entry == null)
			{
				return Fail(TweakResultKind.Refused, "The entry was not found (it may have been removed). Refresh the list.");
			}
			if (entry.CanChange)
			{
				string approvedPath = ApprovedPathFor(entry.Source);
				if (approvedPath != null)
				{
					if (!enable && entry.LooksSecurityRelated && !acknowledgeSecurity)
					{
						return Fail(TweakResultKind.Refused, "This entry looks security-related. Turning it off requires an extra explicit acknowledgment.");
					}
					if (entry.Enabled == enable)
					{
						return Fail(TweakResultKind.AlreadyApplied, enable ? "The entry is already enabled." : "The entry is already disabled.");
					}
					string valueName = ValueNameOf(entry);
					byte[] before;
					try
					{
						before = _registry.GetBinary(StartupHive.CurrentUser, approvedPath, valueName);
					}
					catch (Exception ex) when (IsRegistryError(ex))
					{
						return Fail(TweakResultKind.Failed, "Could not read the current state (" + ex.GetType().Name + "). Nothing was changed.");
					}
					byte[] desired = (enable ? StartupApprovedState.Enabled() : StartupApprovedState.Disabled(DateTimeOffset.UtcNow));
					BackupRecord backup = await _backups.CreateAsync("startup.change", new Dictionary<string, string>
					{
						["entryId"] = entry.Id,
						["name"] = entry.Name,
						["source"] = entry.Source.ToString(),
						["path"] = approvedPath,
						["valueName"] = valueName,
						["before"] = Encode(before),
						["wasEnabled"] = entry.Enabled.ToString()
					}, "StartupEngine.RestoreAsync(backupId)", ct).ConfigureAwait(continueOnCapturedContext: false);
					try
					{
						_registry.SetBinary(approvedPath, valueName, desired);
					}
					catch (Exception ex2) when (IsRegistryError(ex2))
					{
						bool restored = TryPut(approvedPath, valueName, before);
						await _backups.CompleteAsync(backup.Id, new Dictionary<string, string>(), restored ? "Failed. Previous state restored" : "Failed. Partial state, check it", ct).ConfigureAwait(continueOnCapturedContext: false);
						string msg = (restored ? ("The change failed (" + ex2.GetType().Name + ") and the previous state was restored.") : ("The change failed (" + ex2.GetType().Name + ") and the automatic restore also failed. Check the entry."));
						await LogAsync(enable, entry, OperationResult.Failed, msg, backup.Id, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
						return new TweakOutcome(TweakResultKind.Failed, msg, backup.Id, Verified: false, Array.Empty<string>());
					}
					byte[] array = null;
					bool verified = false;
					try
					{
						array = _registry.GetBinary(StartupHive.CurrentUser, approvedPath, valueName);
						verified = StartupApprovedState.IsEnabled(array) == enable;
					}
					catch (Exception ex3) when (IsRegistryError(ex3))
					{
					}
					await _backups.CompleteAsync(backup.Id, new Dictionary<string, string>
					{
						["after"] = Encode(array),
						["verified"] = verified.ToString()
					}, verified ? "Applied and verified" : "Applied, verification failed", ct).ConfigureAwait(continueOnCapturedContext: false);
					string message = ((!verified) ? "The value was written, but reading it back did not confirm the change." : (enable ? "Entry enabled and verified." : "Entry disabled and verified. The program stays installed and will not start with Windows."));
					await LogAsync(enable, entry, (!verified) ? OperationResult.Failed : OperationResult.Success, message, backup.Id, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
					return new TweakOutcome((!verified) ? TweakResultKind.Failed : TweakResultKind.Success, message, backup.Id, verified, Array.Empty<string>());
				}
			}
			return Fail(TweakResultKind.Refused, entry.Note ?? "This app cannot change this entry.");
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
			return Fail(TweakResultKind.Refused, "Explicit confirmation missing. Nothing was changed.");
		}
		await _gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			Stopwatch sw = Stopwatch.StartNew();
			BackupRecord rec = await _backups.GetAsync(backupId, ct).ConfigureAwait(continueOnCapturedContext: false);
			if ((object)rec == null || rec.Operation != "startup.change")
			{
				return Fail(TweakResultKind.Refused, "Startup backup not found.");
			}
			if (!rec.Status.StartsWith("Applied", StringComparison.Ordinal))
			{
				return Fail(TweakResultKind.Refused, "This backup is in the state \"" + rec.Status + "\" and cannot be restored.");
			}
			if (!rec.Before.TryGetValue("entryId", out string entryId) || !rec.Before.TryGetValue("path", out string value) || !rec.Before.TryGetValue("valueName", out string value2) || !rec.Before.TryGetValue("before", out string value3) || !rec.Before.TryGetValue("name", out string value4))
			{
				return Fail(TweakResultKind.Refused, "Backup is invalid or incomplete.");
			}
			if (value != "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run" && value != "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\StartupFolder")
			{
				return Fail(TweakResultKind.Refused, "The backup does not match an allowed path. Nothing was changed.");
			}
			StartupEntry entry = _enumerator.Enumerate().FirstOrDefault((StartupEntry e) => e.Id == entryId);
			if ((object)entry == null || ValueNameOf(entry) != value2)
			{
				return Fail(TweakResultKind.Refused, "This backup's entry no longer exists. Nothing was changed.");
			}
			byte[] array;
			try
			{
				array = Decode(value3);
			}
			catch (FormatException)
			{
				return Fail(TweakResultKind.Refused, "The backup contains an unreadable value. Nothing was changed.");
			}
			byte[] binary;
			try
			{
				binary = _registry.GetBinary(StartupHive.CurrentUser, value, value2);
			}
			catch (Exception ex2) when (IsRegistryError(ex2))
			{
				return Fail(TweakResultKind.Failed, "Could not read the current state (" + ex2.GetType().Name + "). Nothing was changed.");
			}
			List<string> conflicts = new List<string>();
			IReadOnlyDictionary<string, string> after = rec.After;
			if (after != null && after.TryGetValue("after", out var value5))
			{
				byte[] value6;
				try
				{
					value6 = Decode(value5);
				}
				catch (FormatException)
				{
					value6 = null;
				}
				if (StartupApprovedState.IsEnabled(value6) != StartupApprovedState.IsEnabled(binary))
				{
					conflicts.Add($"{value4}: the current state ({(StartupApprovedState.IsEnabled(binary) ? "enabled" : "disabled")}) differs from what VZN Booster applied ({(StartupApprovedState.IsEnabled(value6) ? "enabled" : "disabled")}).");
				}
			}
			if (conflicts.Count > 0 && !overrideConflict)
			{
				return new TweakOutcome(TweakResultKind.Conflict, "The entry changed after it was applied (by another program or by you). Confirm again to overwrite it.", rec.Id, Verified: false, conflicts);
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(rec.After ?? new Dictionary<string, string>());
			try
			{
				if (array == null)
				{
					_registry.DeleteValue(value, value2);
				}
				else
				{
					_registry.SetBinary(value, value2, array);
				}
			}
			catch (Exception ex4) when (IsRegistryError(ex4))
			{
				dictionary["restore.verified"] = bool.FalseString;
				await _backups.CompleteAsync(rec.Id, dictionary, "Undo failed. Partial state, check it", ct).ConfigureAwait(continueOnCapturedContext: false);
				string msg = "Undo failed (" + ex4.GetType().Name + "). Check the entry.";
				await LogRestoreAsync(entry, OperationResult.Failed, msg, rec.Id, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
				return new TweakOutcome(TweakResultKind.Failed, msg, rec.Id, Verified: false, Array.Empty<string>());
			}
			bool verified;
			try
			{
				byte[] binary2 = _registry.GetBinary(StartupHive.CurrentUser, value, value2);
				verified = StartupApprovedState.IsEnabled(binary2) == StartupApprovedState.IsEnabled(array);
			}
			catch (Exception ex5) when (IsRegistryError(ex5))
			{
				verified = false;
			}
			dictionary["restore.utc"] = DateTimeOffset.UtcNow.ToString("O");
			dictionary["restore.verified"] = verified.ToString();
			await _backups.CompleteAsync(rec.Id, dictionary, verified ? "Undone and verified" : "Undone, verification failed", ct).ConfigureAwait(continueOnCapturedContext: false);
			string message = (verified ? "Entry returned to its previous state and verified." : "The undo ran, but reading it back did not confirm the previous state.");
			await LogRestoreAsync(entry, (!verified) ? OperationResult.Failed : OperationResult.Success, message, rec.Id, sw.Elapsed).ConfigureAwait(continueOnCapturedContext: false);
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

	private bool TryPut(string path, string name, byte[]? snapshot)
	{
		try
		{
			if (snapshot == null)
			{
				_registry.DeleteValue(path, name);
			}
			else
			{
				_registry.SetBinary(path, name, snapshot);
			}
			return true;
		}
		catch (Exception ex) when (IsRegistryError(ex))
		{
			return false;
		}
	}

	private static bool IsRegistryError(Exception ex)
	{
		if (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException || ex is NotSupportedException)
		{
			return true;
		}
		return false;
	}

	private static TweakOutcome Fail(TweakResultKind kind, string message)
	{
		return new TweakOutcome(kind, message, null, Verified: false, Array.Empty<string>());
	}

	private Task LogAsync(bool enable, StartupEntry e, OperationResult result, string summary, string backupId, TimeSpan d)
	{
		return _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Startup", "startup." + (enable ? "enable" : "disable") + ":" + e.Name, null, new string[1] { e.SourceText + ": " + e.Name }, null, summary, null, d, result, RestartRequired: false, backupId, Redacted: false), CancellationToken.None);
	}

	private Task LogRestoreAsync(StartupEntry e, OperationResult result, string summary, string backupId, TimeSpan d)
	{
		return _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Startup", "startup.restore:" + e.Name, null, new string[1] { e.SourceText + ": " + e.Name }, null, summary, null, d, result, RestartRequired: false, backupId, Redacted: false), CancellationToken.None);
	}
}

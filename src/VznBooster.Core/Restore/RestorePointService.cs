using System;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Commands;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Restore;

public sealed class RestorePointService
{
	private const string AdminMessage = "Creating restore points requires administrator rights. Restart VZN Booster as administrator (Settings > Permissions) and try again.";

	private readonly SystemOperationExecutor _executor;

	public RestorePointService(SystemOperationExecutor executor)
	{
		_executor = executor ?? throw new ArgumentNullException("executor");
	}

	public async Task<RestorePointOutcome> CreateAsync(bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		if (!userConfirmed)
		{
			return new RestorePointOutcome(Success: false, "Explicit confirmation missing. Nothing was created.");
		}
		var (before, text) = await CountAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		if (text != null)
		{
			return new RestorePointOutcome(Success: false, text);
		}
		OperationLogEntry operationLogEntry = await _executor.ExecuteAsync("restorepoint.create", userConfirmed: true, null, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (operationLogEntry.Result == OperationResult.Refused)
		{
			return new RestorePointOutcome(Success: false, "Creating restore points requires administrator rights. Restart VZN Booster as administrator (Settings > Permissions) and try again.");
		}
		if (operationLogEntry.Result != 0)
		{
			return new RestorePointOutcome(Success: false, $"Windows did not create the restore point ({operationLogEntry.Result}). {Short(operationLogEntry.StdErr)} " + "Check that System Protection is turned on for the Windows drive.".Trim());
		}
		var (num, text2) = await CountAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		if (text2 != null)
		{
			return new RestorePointOutcome(Success: false, "The command finished, but the app could not verify that the restore point was created. " + text2);
		}
		return (num > before) ? new RestorePointOutcome(Success: true, "Restore point created and verified.") : new RestorePointOutcome(Success: false, "The command finished, but no new restore point appeared in the list. Windows usually allows one restore point every 24 hours, or System Protection may be turned off.");
	}

	private async Task<(int Count, string? Error)> CountAsync(CancellationToken ct)
	{
		OperationLogEntry operationLogEntry = await _executor.ExecuteAsync("restorepoint.count", userConfirmed: false, null, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (operationLogEntry.Result == OperationResult.Refused)
		{
			return (Count: 0, Error: "Creating restore points requires administrator rights. Restart VZN Booster as administrator (Settings > Permissions) and try again.");
		}
		if (operationLogEntry.Result != 0 || !int.TryParse((operationLogEntry.StdOut ?? string.Empty).Trim(), out var result))
		{
			return (Count: 0, Error: "Could not query restore points (PowerShell unavailable or access denied). Nothing was created.");
		}
		return (Count: result, Error: null);
	}

	private static string Short(string? text)
	{
		string text2 = (text ?? string.Empty).Trim();
		if (text2.Length > 200)
		{
			return text2.Substring(0, 200) + "…";
		}
		return text2;
	}
}

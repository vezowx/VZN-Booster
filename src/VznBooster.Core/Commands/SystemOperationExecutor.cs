using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Commands;

public sealed class SystemOperationExecutor
{
	private readonly ICommandRunner _runner;

	private readonly IOperationLog _log;

	private readonly Func<bool> _isElevated;

	private readonly Func<string, bool> _fileExists;

	public SystemOperationExecutor(ICommandRunner runner, IOperationLog log, Func<bool>? isElevated = null, Func<string, bool>? fileExists = null)
	{
		_runner = runner ?? throw new ArgumentNullException("runner");
		_log = log ?? throw new ArgumentNullException("log");
		_isElevated = isElevated ?? new Func<bool>(ProcessElevation.IsProcessElevated);
		// Tests inject a fake runner, so by default only check for the executable on Windows.
		_fileExists = fileExists ?? (path => !OperatingSystem.IsWindows() || File.Exists(path));
	}

	public Task<OperationLogEntry> ExecuteAsync(string operationId, bool userConfirmed, string? backupId = null, CancellationToken ct = default(CancellationToken))
	{
		if (!OperationCatalog.TryGet(operationId, out AllowedOperation op))
		{
			throw new ArgumentException("Operation not allowed: " + operationId, "operationId");
		}
		return ExecuteCoreAsync(op, userConfirmed, backupId, ct);
	}

	public Task<OperationLogEntry> ExecuteAsync(ValidatedOperation operation, bool userConfirmed, string? backupId = null, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(operation, "operation");
		return ExecuteCoreAsync(operation.Operation, userConfirmed, backupId, ct);
	}

	private async Task<OperationLogEntry> ExecuteCoreAsync(AllowedOperation op, bool userConfirmed, string? backupId, CancellationToken ct)
	{
		var sw = Stopwatch.StartNew();
		DateTimeOffset start = DateTimeOffset.UtcNow;
		if (op.Risk != RiskLevel.ReadOnly && !userConfirmed)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Refused, null, null,
				"Explicit user confirmation missing.", backupId, OperationFailure.NotConfirmed)).ConfigureAwait(false);
		}
		if (op.RequiresAdmin && !_isElevated())
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Refused, null, null,
				"Requires administrator rights. The app is not running elevated.", backupId, OperationFailure.NotElevated)).ConfigureAwait(false);
		}
		string fullPath = Path.IsPathRooted(op.FileName) ? op.FileName : Path.Combine(Environment.SystemDirectory, op.FileName);
		if (!_fileExists(fullPath))
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Failed, null, null,
				$"{Path.GetFileName(op.FileName)} was not found in {Path.GetDirectoryName(fullPath)}. This Windows installation may be missing the component.",
				backupId, OperationFailure.MissingExecutable)).ConfigureAwait(false);
		}
		try
		{
			CommandResult r = await _runner.RunAsync(op.FileName, op.Arguments, op.Timeout, ct).ConfigureAwait(false);
			if (r.TimedOut)
			{
				string err = (r.StdErr + " [timed out]").Trim();
				return await FinishAsync(Build(op, start, r.Duration, OperationResult.Failed, r.ExitCode, r.StdOut, err, backupId, OperationFailure.TimedOut)).ConfigureAwait(false);
			}
			bool ok = r.ExitCode == 0;
			return await FinishAsync(Build(op, start, r.Duration, ok ? OperationResult.Success : OperationResult.Failed,
				r.ExitCode, r.StdOut, r.StdErr, backupId, ok ? null : OperationFailure.NonZeroExit)).ConfigureAwait(false);
		}
		catch (OperationCanceledException)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Cancelled, null, null, "Operation cancelled.", backupId, OperationFailure.Cancelled)).ConfigureAwait(false);
		}
		catch (Win32Exception ex) when (ex.NativeErrorCode is 2 or 3)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Failed, null, null,
				"Could not start the process: " + ex.Message, backupId, OperationFailure.MissingExecutable)).ConfigureAwait(false);
		}
		catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Failed, null, null,
				"Could not start the process: " + ex.Message, backupId, OperationFailure.StartFailed)).ConfigureAwait(false);
		}
	}

	private static OperationLogEntry Build(AllowedOperation op, DateTimeOffset start, TimeSpan duration, OperationResult result, int? exit, string? stdout, string? stderr, string? backupId, OperationFailure? failure)
	{
		return new OperationLogEntry(Guid.NewGuid(), start, op.Category, op.Id, op.FileName, op.Arguments, exit, stdout, stderr, duration, result,
			op.RequiresRestart && result == OperationResult.Success, backupId, Redacted: false, failure);
	}

	private async Task<OperationLogEntry> FinishAsync(OperationLogEntry entry)
	{
		OperationLogEntry redacted = entry.RedactSensitiveData();
		await _log.WriteAsync(redacted, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		return redacted;
	}
}

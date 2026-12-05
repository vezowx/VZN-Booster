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

	public SystemOperationExecutor(ICommandRunner runner, IOperationLog log, Func<bool>? isElevated = null)
	{
		_runner = runner ?? throw new ArgumentNullException("runner");
		_log = log ?? throw new ArgumentNullException("log");
		_isElevated = isElevated ?? new Func<bool>(ProcessElevation.IsProcessElevated);
	}

	public Task<OperationLogEntry> ExecuteAsync(string operationId, bool userConfirmed, string? backupId = null, CancellationToken ct = default(CancellationToken))
	{
		if (!OperationCatalog.TryGet(operationId, out AllowedOperation op))
		{
			throw new ArgumentException("Operação não permitida: " + operationId, "operationId");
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
		Stopwatch sw = Stopwatch.StartNew();
		DateTimeOffset start = DateTimeOffset.UtcNow;
		if (op.Risk != 0 && !userConfirmed)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Refused, null, null, "Confirmação explícita do usuário ausente.", backupId)).ConfigureAwait(continueOnCapturedContext: false);
		}
		if (op.RequiresAdmin && !_isElevated())
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Refused, null, null, "Requer privilégios de administrador; o aplicativo não está elevado.", backupId)).ConfigureAwait(continueOnCapturedContext: false);
		}
		try
		{
			CommandResult commandResult = await _runner.RunAsync(op.FileName, op.Arguments, op.Timeout, ct).ConfigureAwait(continueOnCapturedContext: false);
			bool flag = commandResult.ExitCode == 0 && !commandResult.TimedOut;
			string stderr = (commandResult.TimedOut ? (commandResult.StdErr + " [tempo limite excedido]").Trim() : commandResult.StdErr);
			return await FinishAsync(Build(op, start, commandResult.Duration, (!flag) ? OperationResult.Failed : OperationResult.Success, commandResult.ExitCode, commandResult.StdOut, stderr, backupId)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (OperationCanceledException)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Cancelled, null, null, "Operação cancelada.", backupId)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (Exception ex2) when (((ex2 is Win32Exception || ex2 is InvalidOperationException || ex2 is IOException) ? 1 : 0) != 0)
		{
			return await FinishAsync(Build(op, start, sw.Elapsed, OperationResult.Failed, null, null, "Falha ao iniciar o processo: " + ex2.Message, backupId)).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static OperationLogEntry Build(AllowedOperation op, DateTimeOffset start, TimeSpan duration, OperationResult result, int? exit, string? stdout, string? stderr, string? backupId)
	{
		return new OperationLogEntry(Guid.NewGuid(), start, op.Category, op.Id, op.FileName, op.Arguments, exit, stdout, stderr, duration, result, op.RequiresRestart && result == OperationResult.Success, backupId, Redacted: false);
	}

	private async Task<OperationLogEntry> FinishAsync(OperationLogEntry entry)
	{
		OperationLogEntry redacted = entry.RedactSensitiveData();
		await _log.WriteAsync(redacted, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
		return redacted;
	}
}

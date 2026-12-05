using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Monitoring;

public sealed class MemoryOptimizer
{
	private readonly IProcessSampler _sampler;

	private readonly ISystemSampler _system;

	private readonly IWorkingSetTrimmer _trimmer;

	private readonly IOperationLog _log;

	private readonly int _ownPid;

	public MemoryOptimizer(IProcessSampler sampler, ISystemSampler system, IWorkingSetTrimmer trimmer, IOperationLog log, int ownPid)
	{
		_sampler = sampler;
		_system = system;
		_trimmer = trimmer;
		_log = log;
		_ownPid = ownPid;
	}

	public async Task<MemoryOptimizationResult> OptimizeAsync(bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		if (!userConfirmed)
		{
			throw new InvalidOperationException("A limpeza exige confirmação explícita.");
		}
		long? before = _system.ReadMemory()?.AvailableBytes;
		IReadOnlyList<ProcessSnapshot> readOnlyList = _sampler.Sample();
		int trimmed = 0;
		int skipped = 0;
		foreach (ProcessSnapshot item in readOnlyList)
		{
			ct.ThrowIfCancellationRequested();
			if (ProcessControlService.ProtectionReason(item, _ownPid) != null)
			{
				skipped++;
			}
			else if (_trimmer.TryTrim(item.Pid))
			{
				trimmed++;
			}
			else
			{
				skipped++;
			}
		}
		await Task.Delay(250, ct).ConfigureAwait(continueOnCapturedContext: false);
		long? availableAfterBytes = _system.ReadMemory()?.AvailableBytes;
		MemoryOptimizationResult result = new MemoryOptimizationResult(trimmed, skipped, before, availableAfterBytes);
		long? availableDeltaBytes = result.AvailableDeltaBytes;
		string stdOut = $"Working set reduzido em {trimmed} processo(s); {skipped} ignorado(s). " + ((!availableDeltaBytes.HasValue) ? "Variação de memória disponível indisponível." : $"Variação medida: {availableDeltaBytes.Value} bytes.");
		await _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Desempenho", "memory.trim-working-sets", null, new string[2]
		{
			$"processos={trimmed}",
			$"ignorados={skipped}"
		}, null, stdOut, null, TimeSpan.Zero, OperationResult.Success, RestartRequired: false, null, Redacted: false), CancellationToken.None);
		return result;
	}
}

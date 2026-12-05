using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Monitoring;

public sealed class ProcessControlService
{
	private static readonly HashSet<string> ProtectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"explorer", "dwm", "winlogon", "csrss", "wininit", "services", "lsass", "smss", "fontdrvhost", "MsMpEng",
		"NisSrv", "MpDefenderCoreService", "SecurityHealthService", "SecurityHealthSystray", "SgrmBroker"
	};

	private readonly IProcessController _controller;

	private readonly IOperationLog _log;

	private readonly int _ownPid;

	private readonly TimeSpan _graceTimeout;

	private readonly TimeSpan _poll;

	public ProcessControlService(IProcessController controller, IOperationLog log, int ownPid, TimeSpan? graceTimeout = null, TimeSpan? poll = null)
	{
		_controller = controller ?? throw new ArgumentNullException("controller");
		_log = log ?? throw new ArgumentNullException("log");
		_ownPid = ownPid;
		_graceTimeout = graceTimeout ?? TimeSpan.FromSeconds(5.0);
		_poll = poll ?? TimeSpan.FromMilliseconds(250.0);
	}

	public static string? ProtectionReason(ProcessSnapshot p, int ownPid)
	{
		ArgumentNullException.ThrowIfNull(p, "p");
		if (p.Pid == ownPid)
		{
			return "É o próprio VZN Booster.";
		}
		switch (ProcessClassifier.Classify(p))
		{
		case ProcessKind.System:
			return "É um processo do sistema do Windows.";
		case ProcessKind.Service:
			return "É um serviço ou processo da sessão do sistema.";
		default:
		{
			string text;
			if (!p.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
			{
				text = p.Name;
			}
			else
			{
				string name = p.Name;
				text = name.Substring(0, name.Length - 4);
			}
			string item = text;
			if (ProtectedNames.Contains(item))
			{
				return "É um componente essencial do Windows ou de segurança.";
			}
			return null;
		}
		}
	}

	public async Task<ProcessActionResult> CloseAsync(int pid, bool userConfirmed, bool force = false, CancellationToken ct = default(CancellationToken))
	{
		if (!userConfirmed)
		{
			return new ProcessActionResult(ProcessActionKind.Refused, "Confirmação explícita ausente; nada foi encerrado.");
		}
		ProcessSnapshot p = _controller.Find(pid);
		if ((object)p == null)
		{
			return new ProcessActionResult(ProcessActionKind.NotFound, "O processo não existe mais.");
		}
		string text = ProtectionReason(p, _ownPid);
		if (text != null)
		{
			string refusal = "Este processo não pode ser encerrado pelo VZN Booster. " + text;
			await LogAsync(force, p, OperationResult.Refused, refusal).ConfigureAwait(continueOnCapturedContext: false);
			return new ProcessActionResult(ProcessActionKind.Refused, refusal);
		}
		Stopwatch sw = Stopwatch.StartNew();
		if (force)
		{
			bool gone = _controller.Kill(pid) && !_controller.IsRunning(pid);
			string refusal = (gone ? "Processo encerrado à força. Dados não salvos podem ter sido perdidos." : "Não foi possível encerrar o processo à força (acesso negado ou ele continua em execução).");
			await LogAsync(force: true, p, (!gone) ? OperationResult.Failed : OperationResult.Success, refusal).ConfigureAwait(continueOnCapturedContext: false);
			return new ProcessActionResult((!gone) ? ProcessActionKind.Failed : ProcessActionKind.Success, refusal);
		}
		if (!_controller.RequestClose(pid))
		{
			string refusal = "O processo não tem janela que possa ser fechada normalmente. Se for necessário, use o encerramento forçado (pode perder dados).";
			await LogAsync(force: false, p, OperationResult.Failed, refusal).ConfigureAwait(continueOnCapturedContext: false);
			return new ProcessActionResult(ProcessActionKind.StillRunning, refusal);
		}
		while (sw.Elapsed < _graceTimeout)
		{
			ct.ThrowIfCancellationRequested();
			if (!_controller.IsRunning(pid))
			{
				await LogAsync(force: false, p, OperationResult.Success, "O processo foi fechado normalmente.").ConfigureAwait(continueOnCapturedContext: false);
				return new ProcessActionResult(ProcessActionKind.Success, "O processo foi fechado normalmente.");
			}
			await Task.Delay(_poll, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		await LogAsync(force: false, p, OperationResult.Failed, "O processo recebeu o pedido de fechamento, mas continua em execução (pode estar pedindo para salvar algo). Nada foi forçado.").ConfigureAwait(continueOnCapturedContext: false);
		return new ProcessActionResult(ProcessActionKind.StillRunning, "O processo recebeu o pedido de fechamento, mas continua em execução (pode estar pedindo para salvar algo). Nada foi forçado.");
	}

	private Task LogAsync(bool force, ProcessSnapshot p, OperationResult result, string summary)
	{
		return _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Desempenho", "process." + (force ? "kill" : "close") + ":" + p.Name, null, new string[1] { $"PID {p.Pid}" }, null, summary, null, TimeSpan.Zero, result, RestartRequired: false, null, Redacted: false), CancellationToken.None);
	}
}

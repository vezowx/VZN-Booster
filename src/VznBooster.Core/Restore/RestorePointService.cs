using System;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Commands;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Restore;

public sealed class RestorePointService
{
	private const string AdminMessage = "Criar pontos de restauração exige administrador. Reinicie o VZN Booster como administrador (Configurações → Permissões) e tente de novo.";

	private readonly SystemOperationExecutor _executor;

	public RestorePointService(SystemOperationExecutor executor)
	{
		_executor = executor ?? throw new ArgumentNullException("executor");
	}

	public async Task<RestorePointOutcome> CreateAsync(bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		if (!userConfirmed)
		{
			return new RestorePointOutcome(Success: false, "Confirmação explícita ausente; nada foi criado.");
		}
		var (before, text) = await CountAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		if (text != null)
		{
			return new RestorePointOutcome(Success: false, text);
		}
		OperationLogEntry operationLogEntry = await _executor.ExecuteAsync("restorepoint.create", userConfirmed: true, null, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (operationLogEntry.Result == OperationResult.Refused)
		{
			return new RestorePointOutcome(Success: false, "Criar pontos de restauração exige administrador. Reinicie o VZN Booster como administrador (Configurações → Permissões) e tente de novo.");
		}
		if (operationLogEntry.Result != 0)
		{
			return new RestorePointOutcome(Success: false, $"O Windows não criou o ponto de restauração ({operationLogEntry.Result}). {Short(operationLogEntry.StdErr)} " + "Verifique se a Proteção do Sistema está ativada para a unidade do Windows.".Trim());
		}
		var (num, text2) = await CountAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		if (text2 != null)
		{
			return new RestorePointOutcome(Success: false, "O comando foi concluído, mas não foi possível verificar se o ponto foi criado. " + text2);
		}
		return (num > before) ? new RestorePointOutcome(Success: true, "Ponto de restauração criado e verificado.") : new RestorePointOutcome(Success: false, "O comando foi concluído, mas nenhum novo ponto apareceu na lista. O Windows costuma limitar a criação a um ponto a cada 24 horas, ou a Proteção do Sistema pode estar desativada.");
	}

	private async Task<(int Count, string? Error)> CountAsync(CancellationToken ct)
	{
		OperationLogEntry operationLogEntry = await _executor.ExecuteAsync("restorepoint.count", userConfirmed: false, null, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (operationLogEntry.Result == OperationResult.Refused)
		{
			return (Count: 0, Error: "Criar pontos de restauração exige administrador. Reinicie o VZN Booster como administrador (Configurações → Permissões) e tente de novo.");
		}
		if (operationLogEntry.Result != 0 || !int.TryParse((operationLogEntry.StdOut ?? string.Empty).Trim(), out var result))
		{
			return (Count: 0, Error: "Não foi possível consultar os pontos de restauração (PowerShell indisponível ou sem acesso); nada foi criado.");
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

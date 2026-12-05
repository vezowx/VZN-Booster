using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Gaming;

public sealed partial class PowerPlanService
{
	public const string HighPerformanceGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

	private readonly IOperationLog _log;

	public PowerPlanService(IOperationLog log)
	{
		_log = log;
	}

	public async Task<PowerPlanResult> EnableHighPerformanceAsync(CancellationToken ct = default(CancellationToken))
	{
		string current = await GetActiveSchemeAsync(ct);
		if (current == null)
		{
			return new PowerPlanResult(Success: false, Changed: false, "Não foi possível identificar o plano de energia ativo; nada foi alterado.");
		}
		if (current.Equals("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", StringComparison.OrdinalIgnoreCase))
		{
			return new PowerPlanResult(Success: true, Changed: false, "O plano Alto desempenho já está ativo.", current);
		}
		if (!(await SetActiveAsync("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", ct)))
		{
			return new PowerPlanResult(Success: false, Changed: false, "O Windows recusou a troca do plano de energia. Tente executar como administrador; o plano anterior foi mantido.");
		}
		bool ok = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c".Equals(await GetActiveSchemeAsync(ct), StringComparison.OrdinalIgnoreCase);
		string message = (ok ? "Plano Alto desempenho ativado e verificado. O plano anterior pode ser restaurado nesta tela." : "A troca foi enviada, mas não foi possível confirmar o plano ativo.");
		await LogAsync("power.high-performance", ok, message);
		return new PowerPlanResult(ok, ok, message, current);
	}

	public async Task<PowerPlanResult> RestoreAsync(string? schemeGuid, CancellationToken ct = default(CancellationToken))
	{
		if (!Guid.TryParse(schemeGuid, out var _))
		{
			return new PowerPlanResult(Success: false, Changed: false, "Não há um plano anterior válido salvo pelo VZN Booster.");
		}
		if (!(await SetActiveAsync(schemeGuid, ct)))
		{
			return new PowerPlanResult(Success: false, Changed: false, "Não foi possível restaurar o plano anterior. Nenhum outro plano foi alterado pelo aplicativo.");
		}
		bool ok = schemeGuid.Equals(await GetActiveSchemeAsync(ct), StringComparison.OrdinalIgnoreCase);
		string message = (ok ? "Plano de energia anterior restaurado e verificado." : "A restauração foi enviada, mas não pôde ser confirmada.");
		await LogAsync("power.restore", ok, message);
		return new PowerPlanResult(ok, ok, message);
	}

	private static async Task<string?> GetActiveSchemeAsync(CancellationToken ct)
	{
		var (num, input) = await RunAsync(new string[1] { "/getactivescheme" }, ct);
		if (num != 0)
		{
			return null;
		}
		Match match = GuidPattern().Match(input);
		return match.Success ? match.Value : null;
	}

	private static async Task<bool> SetActiveAsync(string guid, CancellationToken ct)
	{
		return (await RunAsync(new string[2] { "/setactive", guid }, ct)).Item1 == 0;
	}

	private static async Task<(int ExitCode, string Output)> RunAsync(IEnumerable<string> arguments, CancellationToken ct)
	{
		if (!OperatingSystem.IsWindows())
		{
			return (ExitCode: -1, Output: string.Empty);
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo("powercfg.exe")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			foreach (string argument in arguments)
			{
				processStartInfo.ArgumentList.Add(argument);
			}
			using Process process = Process.Start(processStartInfo);
			if (process == null)
			{
				return (ExitCode: -1, Output: string.Empty);
			}
			string output = await process.StandardOutput.ReadToEndAsync(ct);
			await process.StandardError.ReadToEndAsync(ct);
			await process.WaitForExitAsync(ct);
			return (ExitCode: process.ExitCode, Output: output);
		}
		catch (Exception ex) when (((ex is Win32Exception || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			return (ExitCode: -1, Output: ex.Message);
		}
	}

	private Task LogAsync(string action, bool success, string message)
	{
		return _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Desempenho", action, null, new string[1] { "powercfg.exe /setactive" }, null, message, null, TimeSpan.Zero, (!success) ? OperationResult.Failed : OperationResult.Success, RestartRequired: false, null, Redacted: false), CancellationToken.None);
	}

	[GeneratedRegex("[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}")]
	private static partial Regex GuidPattern();
}

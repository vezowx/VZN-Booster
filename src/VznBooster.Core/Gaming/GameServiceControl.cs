using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Gaming;

public sealed class GameServiceControl
{
	private readonly IOperationLog _log;

	public static IReadOnlyList<GameServiceDefinition> Catalog { get; } = new GameServiceDefinition[3]
	{
		new GameServiceDefinition("spooler", "Spooler", "Spooler de impressão", "Interrompe temporariamente a fila de impressão durante jogos.", "Impressoras não funcionarão até você iniciar o serviço novamente ou reiniciar o computador."),
		new GameServiceDefinition("sysmain", "SysMain", "SysMain", "Interrompe a pré-carga adaptativa de aplicativos para testar engasgos em alguns computadores.", "A abertura de programas e arquivos pode ficar mais lenta. O benefício para jogos não é garantido."),
		new GameServiceDefinition("search", "WSearch", "Windows Search", "Interrompe temporariamente a indexação de arquivos em segundo plano.", "Pesquisas podem ficar mais lentas ou incompletas até o serviço ser iniciado novamente.")
	};


	public GameServiceControl(IOperationLog log)
	{
		_log = log;
	}

	public Task<GameServiceState> GetStateAsync(string id, CancellationToken ct = default(CancellationToken))
	{
		return QueryStateAsync(Find(id).ServiceName, ct);
	}

	public async Task<GameServiceActionResult> StopAsync(string id, CancellationToken ct = default(CancellationToken))
	{
		GameServiceDefinition service = Find(id);
		GameServiceState gameServiceState = await QueryStateAsync(service.ServiceName, ct);
		switch (gameServiceState)
		{
		case GameServiceState.Stopped:
			return new GameServiceActionResult(Success: true, service.DisplayName + " já está parado. Nenhuma alteração foi necessária.", gameServiceState);
		case GameServiceState.Unknown:
			return new GameServiceActionResult(Success: false, "Não foi possível consultar " + service.DisplayName + ". Execute como administrador e tente novamente.", gameServiceState);
		default:
		{
			(int ExitCode, string Output) run = await RunScAsync(new string[2] { "stop", service.ServiceName }, ct);
			GameServiceState state = await WaitForAsync(service.ServiceName, GameServiceState.Stopped, ct);
			bool ok = run.ExitCode == 0 && state == GameServiceState.Stopped;
			string message = (ok ? (service.DisplayName + " parado e verificado. A inicialização automática não foi alterada; use Iniciar para reverter agora.") : ("Não foi possível confirmar a parada de " + service.DisplayName + ". Verifique permissões de administrador e dependências do serviço."));
			await LogAsync(service, "stop", ok, message);
			return new GameServiceActionResult(ok, message, state);
		}
		}
	}

	public async Task<GameServiceActionResult> StartAsync(string id, CancellationToken ct = default(CancellationToken))
	{
		GameServiceDefinition service = Find(id);
		GameServiceState gameServiceState = await QueryStateAsync(service.ServiceName, ct);
		if (gameServiceState == GameServiceState.Running)
		{
			return new GameServiceActionResult(Success: true, service.DisplayName + " já está em execução. Nenhuma alteração foi necessária.", gameServiceState);
		}
		(int ExitCode, string Output) run = await RunScAsync(new string[2] { "start", service.ServiceName }, ct);
		GameServiceState state = await WaitForAsync(service.ServiceName, GameServiceState.Running, ct);
		bool ok = run.ExitCode == 0 && state == GameServiceState.Running;
		string message = (ok ? (service.DisplayName + " iniciado e verificado. O estado anterior foi restaurado.") : ("Não foi possível confirmar a inicialização de " + service.DisplayName + ". Verifique permissões e dependências."));
		await LogAsync(service, "start", ok, message);
		return new GameServiceActionResult(ok, message, state);
	}

	private static GameServiceDefinition Find(string id)
	{
		string id2 = id;
		return Catalog.FirstOrDefault((GameServiceDefinition s) => s.Id == id2) ?? throw new ArgumentException("Serviço não permitido pelo catálogo.", "id");
	}

	private static async Task<GameServiceState> QueryStateAsync(string serviceName, CancellationToken ct)
	{
		(int, string) tuple = await RunScAsync(new string[2] { "query", serviceName }, ct);
		if (tuple.Item1 != 0)
		{
			return GameServiceState.Unknown;
		}
		if (tuple.Item2.Contains("RUNNING", StringComparison.OrdinalIgnoreCase))
		{
			return GameServiceState.Running;
		}
		if (tuple.Item2.Contains("STOPPED", StringComparison.OrdinalIgnoreCase))
		{
			return GameServiceState.Stopped;
		}
		return GameServiceState.Unknown;
	}

	private static async Task<GameServiceState> WaitForAsync(string serviceName, GameServiceState expected, CancellationToken ct)
	{
		GameServiceState state = GameServiceState.Unknown;
		for (int attempt = 0; attempt < 20; attempt++)
		{
			state = await QueryStateAsync(serviceName, ct);
			if (state == expected)
			{
				return state;
			}
			await Task.Delay(250, ct);
		}
		return state;
	}

	private static async Task<(int ExitCode, string Output)> RunScAsync(IEnumerable<string> arguments, CancellationToken ct)
	{
		if (!OperatingSystem.IsWindows())
		{
			return (ExitCode: -1, Output: string.Empty);
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo("sc.exe")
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
			string error = await process.StandardError.ReadToEndAsync(ct);
			await process.WaitForExitAsync(ct);
			return (ExitCode: process.ExitCode, Output: output + error);
		}
		catch (Exception ex) when (((ex is Win32Exception || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			return (ExitCode: -1, Output: ex.Message);
		}
	}

	private Task LogAsync(GameServiceDefinition service, string action, bool success, string message)
	{
		return _log.WriteAsync(new OperationLogEntry(Guid.NewGuid(), DateTimeOffset.UtcNow, "Tweaker", "service." + action + ":" + service.ServiceName, null, new string[1] { "sc.exe " + action + " " + service.ServiceName }, null, message, null, TimeSpan.Zero, (!success) ? OperationResult.Failed : OperationResult.Success, RestartRequired: false, null, Redacted: false), CancellationToken.None);
	}
}

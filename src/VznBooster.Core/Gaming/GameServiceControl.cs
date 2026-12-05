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
		new GameServiceDefinition("spooler", "Spooler", "Print Spooler", "Temporarily stops the print queue while you play.", "Printers will not work until you start the service again or restart the computer."),
		new GameServiceDefinition("sysmain", "SysMain", "SysMain", "Stops adaptive application preloading (SysMain) to test for stutter on some computers.", "Programs and files can open more slowly. The benefit for games is not guaranteed."),
		new GameServiceDefinition("search", "WSearch", "Windows Search", "Temporarily stops background file indexing.", "Searches can be slower or incomplete until the service starts again.")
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
			return new GameServiceActionResult(Success: true, service.DisplayName + " is already stopped. No change was needed.", gameServiceState);
		case GameServiceState.Unknown:
			return new GameServiceActionResult(Success: false, "Could not query " + service.DisplayName + ". Run as administrator and try again.", gameServiceState);
		default:
		{
			(int ExitCode, string Output) run = await RunScAsync(new string[2] { "stop", service.ServiceName }, ct);
			GameServiceState state = await WaitForAsync(service.ServiceName, GameServiceState.Stopped, ct);
			bool ok = run.ExitCode == 0 && state == GameServiceState.Stopped;
			string message = (ok ? (service.DisplayName + " stopped and verified. The startup type was not changed. Use Start to undo it now.") : ("Could not confirm that this service stopped: " + service.DisplayName + ". Check administrator rights and service dependencies."));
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
			return new GameServiceActionResult(Success: true, service.DisplayName + " is already running. No change was needed.", gameServiceState);
		}
		(int ExitCode, string Output) run = await RunScAsync(new string[2] { "start", service.ServiceName }, ct);
		GameServiceState state = await WaitForAsync(service.ServiceName, GameServiceState.Running, ct);
		bool ok = run.ExitCode == 0 && state == GameServiceState.Running;
		string message = (ok ? (service.DisplayName + " started and verified. The previous state was restored.") : ("Could not confirm that this service started: " + service.DisplayName + ". Check permissions and dependencies."));
		await LogAsync(service, "start", ok, message);
		return new GameServiceActionResult(ok, message, state);
	}

	private static GameServiceDefinition Find(string id)
	{
		string id2 = id;
		return Catalog.FirstOrDefault((GameServiceDefinition s) => s.Id == id2) ?? throw new ArgumentException("Service not allowed by the catalog.", "id");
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

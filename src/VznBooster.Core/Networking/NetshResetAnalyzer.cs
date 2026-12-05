using System.ComponentModel;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Networking;

/// <summary>The outcome of a network fix, as shown to the user.</summary>
public enum FixStatus
{
	Success,
	/// <summary>The command reset most components but reported some failures (typical for "netsh int ip reset").</summary>
	PartialSuccess,
	/// <summary>The command ran with administrator rights and Windows still denied access.</summary>
	AccessDenied,
	NotElevated,
	MissingExecutable,
	TimedOut,
	Cancelled,
	NotConfirmed,
	Failed
}

/// <summary>One line of netsh reset output, such as "Resetting Global, OK!".</summary>
public sealed record ResetStep(string Text, bool Ok);

public sealed record ResetDiagnosis(FixStatus Status, IReadOnlyList<ResetStep> Steps, bool AccessDeniedReported, string Headline, string Detail);

/// <summary>
/// Explains the result of "netsh int ip reset" and "netsh winsock reset".
/// <para>
/// "netsh int ip reset" prints one line per component, such as "Resetting Interface, OK!" or "Resetting , failed."
/// followed by "Access is denied.". On Windows 10 and 11 it commonly returns exit code 1 even when it runs elevated,
/// because one NSI registry key (under HKLM\SYSTEM\CurrentControlSet\Control\Nsi) is protected and cannot be reset.
/// All other components are reset, and the reset completes after a restart. Exit code 1 alone is therefore not a
/// reliable failure signal. This class reads the per-component lines to tell a partial success from a real failure.
/// </para>
/// <para>
/// netsh output is localized, but the "OK!" marker is not. "Access is denied" is detected with the system's own
/// localized message for error 5, so the check works on non-English Windows.
/// </para>
/// </summary>
public static class NetshResetAnalyzer
{
	public static ResetDiagnosis Analyze(OperationLogEntry entry, string? localizedAccessDenied = null)
	{
		ArgumentNullException.ThrowIfNull(entry);
		string accessDenied = localizedAccessDenied ?? LocalizedAccessDenied();
		string output = (entry.StdOut ?? string.Empty) + "\n" + (entry.StdErr ?? string.Empty);
		var steps = ParseSteps(output);
		bool denied = ContainsAccessDenied(output, accessDenied);
		int ok = steps.Count(s => s.Ok);
		int failed = steps.Count - ok;

		switch (entry.Failure)
		{
			case OperationFailure.NotConfirmed:
				return Make(FixStatus.NotConfirmed, steps, denied, "Not run", "The fix was not confirmed. Nothing was changed.");
			case OperationFailure.NotElevated:
				return Make(FixStatus.NotElevated, steps, denied, "Administrator rights needed",
					"This reset changes system-wide network settings, so Windows only allows it with administrator rights. Use Settings > Restart as administrator, then run it again. Nothing was changed.");
			case OperationFailure.MissingExecutable:
				return Make(FixStatus.MissingExecutable, steps, denied, "netsh.exe not found",
					(entry.StdErr ?? "netsh.exe was not found.") + " Nothing was changed.");
			case OperationFailure.StartFailed:
				return Make(FixStatus.Failed, steps, denied, "Could not start", (entry.StdErr ?? "Windows could not start netsh.exe.") + " Nothing was changed.");
			case OperationFailure.TimedOut:
				return Make(FixStatus.TimedOut, steps, denied, "Timed out",
					"netsh did not finish in time and was stopped. Some components may already be reset. Restart the computer and check your connection.");
			case OperationFailure.Cancelled:
				return Make(FixStatus.Cancelled, steps, denied, "Cancelled", "The reset was cancelled.");
		}

		if (entry.Result == OperationResult.Success && failed == 0)
		{
			return Make(FixStatus.Success, steps, denied, "Reset complete",
				"Windows reported every component as reset. Restart the computer to finish.");
		}

		if (ok > 0 && failed > 0)
		{
			string why = denied
				? "Windows denied access to some components even with administrator rights. On Windows 10 and 11 this is expected for one protected NSI registry key, and it does not stop the rest of the reset."
				: "Some components reported a failure.";
			return Make(FixStatus.PartialSuccess, steps, denied, $"Partly completed: {ok} of {steps.Count} components reset",
				$"{why} Restart the computer to finish. If the connection problem remains after the restart, check the failed lines below and the full output in Logs.");
		}

		if (denied)
		{
			return Make(FixStatus.AccessDenied, steps, denied, "Access denied",
				"Windows denied access to the network settings. Security software or a group policy can block this reset. Nothing was reset.");
		}

		string code = entry.ExitCode is { } c ? $" (exit code {c})" : string.Empty;
		return Make(FixStatus.Failed, steps, denied, "Failed" + code,
			"netsh did not report any component as reset. See the full output in Logs.");
	}

	public static IReadOnlyList<ResetStep> ParseSteps(string output)
	{
		var steps = new List<ResetStep>();
		foreach (string raw in output.Split('\n'))
		{
			string line = raw.Trim();
			if (line.Length == 0)
			{
				continue;
			}
			// "Resetting Global, OK!" / "Resetting , failed." The status follows the last comma.
			int comma = line.LastIndexOf(',');
			if (comma <= 0 || comma >= line.Length - 1)
			{
				continue;
			}
			string status = line[(comma + 1)..].Trim();
			if (status.Equals("OK!", StringComparison.OrdinalIgnoreCase))
			{
				steps.Add(new ResetStep(line, Ok: true));
			}
			else if (status.EndsWith('.') && !status.Contains(' '))
			{
				// A single word ending in a period ("failed.", "falha."): a component that was not reset.
				steps.Add(new ResetStep(line, Ok: false));
			}
		}
		return steps;
	}

	private static bool ContainsAccessDenied(string output, string localized)
	{
		return output.Contains("Access is denied", StringComparison.OrdinalIgnoreCase)
			|| (!string.IsNullOrWhiteSpace(localized) && output.Contains(localized.Trim().TrimEnd('.'), StringComparison.OrdinalIgnoreCase));
	}

	private static string LocalizedAccessDenied()
	{
		try
		{
			// ERROR_ACCESS_DENIED. On Windows this is the system message in the user's language.
			return new Win32Exception(5).Message;
		}
		catch (Exception)
		{
			return "Access is denied";
		}
	}

	private static ResetDiagnosis Make(FixStatus status, IReadOnlyList<ResetStep> steps, bool denied, string headline, string detail) =>
		new(status, steps, denied, headline, detail);
}

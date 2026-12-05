using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Commands;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Networking;

public sealed class NetworkFixService
{
	public static readonly IReadOnlyList<string> FixIds = new string[4] { "net.dns-flush", "net.dhcp-renew", "net.winsock-reset", "net.ip-reset" };

	private readonly SystemOperationExecutor _executor;

	private readonly NetworkDiagnosticService _diagnostics;

	private readonly TimeSpan _settle;

	public NetworkFixService(SystemOperationExecutor executor, NetworkDiagnosticService diagnostics, TimeSpan? settle = null)
	{
		_executor = executor ?? throw new ArgumentNullException("executor");
		_diagnostics = diagnostics ?? throw new ArgumentNullException("diagnostics");
		_settle = settle ?? TimeSpan.FromSeconds(4.0);
	}

	/// <summary>Fixes that reset the network stack. Their output needs <see cref="NetshResetAnalyzer"/>.</summary>
	public static bool IsStackReset(string fixId) => fixId is "net.ip-reset" or "net.winsock-reset";

	public async Task<FixOutcome> ApplyAsync(string fixId, bool userConfirmed, CancellationToken ct = default)
	{
		if (!FixIds.Contains(fixId) || !OperationCatalog.TryGet(fixId, out AllowedOperation? op))
		{
			throw new ArgumentException("Unknown fix: " + fixId, nameof(fixId));
		}
		ConnectionSnapshot? before = null;
		if (userConfirmed && !op.RequiresRestart)
		{
			before = await _diagnostics.CaptureAsync(ct).ConfigureAwait(false);
		}
		OperationLogEntry entry = await _executor.ExecuteAsync(fixId, userConfirmed, null, ct).ConfigureAwait(false);

		if (IsStackReset(fixId))
		{
			ResetDiagnosis d = NetshResetAnalyzer.Analyze(entry);
			return new FixOutcome(entry, null, null, d.Detail, d.Status, d.Headline, d.Steps);
		}

		if (entry.Result != OperationResult.Success)
		{
			FixStatus status = StatusOf(entry);
			string summary = status switch
			{
				FixStatus.NotElevated => "This fix requires administrator rights. Use Settings > Restart as administrator. Nothing was changed.",
				FixStatus.NotConfirmed => "The fix was not confirmed. Nothing was changed.",
				FixStatus.Cancelled => "The operation was cancelled.",
				FixStatus.TimedOut => "The command did not finish in time and was stopped.",
				FixStatus.MissingExecutable => entry.StdErr ?? "The program for this fix was not found.",
				_ => ($"The command did not complete successfully{(entry.ExitCode is { } c ? $" (exit code {c})" : "")}. " + (entry.StdErr ?? string.Empty)).Trim()
			};
			return new FixOutcome(entry, before, null, summary, status, Headline(status));
		}
		if (op.RequiresRestart)
		{
			return new FixOutcome(entry, null, null,
				"The command finished. This fix only takes full effect after you RESTART the computer, so there is no before and after comparison now.",
				FixStatus.Success, Headline(FixStatus.Success));
		}
		await Task.Delay(_settle, ct).ConfigureAwait(false);
		ConnectionSnapshot after = await _diagnostics.CaptureAsync(ct).ConfigureAwait(false);
		return new FixOutcome(entry, before, after, Compare(before, after), FixStatus.Success, Headline(FixStatus.Success));
	}

	private static FixStatus StatusOf(OperationLogEntry e) => e.Failure switch
	{
		OperationFailure.NotElevated => FixStatus.NotElevated,
		OperationFailure.NotConfirmed => FixStatus.NotConfirmed,
		OperationFailure.Cancelled => FixStatus.Cancelled,
		OperationFailure.TimedOut => FixStatus.TimedOut,
		OperationFailure.MissingExecutable => FixStatus.MissingExecutable,
		_ => e.Result switch
		{
			OperationResult.Success => FixStatus.Success,
			OperationResult.Cancelled => FixStatus.Cancelled,
			OperationResult.Refused => FixStatus.NotConfirmed,
			_ => FixStatus.Failed
		}
	};

	private static string Headline(FixStatus s) => s switch
	{
		FixStatus.Success => "Completed",
		FixStatus.PartialSuccess => "Partly completed",
		FixStatus.AccessDenied => "Access denied",
		FixStatus.NotElevated => "Administrator rights needed",
		FixStatus.MissingExecutable => "Program not found",
		FixStatus.TimedOut => "Timed out",
		FixStatus.Cancelled => "Cancelled",
		FixStatus.NotConfirmed => "Not run",
		_ => "Failed"
	};

	public static string Compare(ConnectionSnapshot? before, ConnectionSnapshot? after)
	{
		if ((object)before == null || (object)after == null)
		{
			return "Could not compare before and after. A command that finished successfully does not prove an improvement. Small differences can be normal variation between measurements (few samples, different times). The app does not attribute a cause to them.";
		}
		List<string> list = new List<string>
		{
			$"Gateway average latency: {Ms(before.Gateway?.AvgMs)} → {Ms(after.Gateway?.AvgMs)}. Jitter: {Ms(before.Gateway?.JitterMs)} → {Ms(after.Gateway?.JitterMs)}. Loss: {Loss(before.Gateway)} → {Loss(after.Gateway)}.",
			$"Configured DNS average time: {Ms(before.Dns?.AvgMs)} → {Ms(after.Dns?.AvgMs)}. Replies: {Loss(before.Dns)} → {Loss(after.Dns)}.",
			$"Measured before at {before.CapturedUtc.ToLocalTime():HH:mm:ss}, after at {after.CapturedUtc.ToLocalTime():HH:mm:ss}."
		};
		if (before.VpnProxy.VpnLikely != after.VpnProxy.VpnLikely)
		{
			list.Add("Note: the VPN signal changed between measurements, which weakens the comparison.");
		}
		list.Add("A command that finished successfully does not prove an improvement. Small differences can be normal variation between measurements (few samples, different times). The app does not attribute a cause to them.");
		return string.Join("\n", list);
		static string Loss(LatencyStats? s)
		{
			if ((object)s != null)
			{
				return $"{s.LossPercent:0.#}% ({s.Received}/{s.Sent})";
			}
			return "unavailable";
		}
		static string Ms(double? v)
		{
			if (v.HasValue)
			{
				return $"{v:0.0} ms";
			}
			return "unavailable";
		}
	}
}

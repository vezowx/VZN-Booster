using VznBooster.Core.Logging;

namespace VznBooster.Core.Networking;

/// <param name="Steps">Per-component results for netsh resets. Empty for other fixes.</param>
public sealed record FixOutcome(
	OperationLogEntry Entry,
	ConnectionSnapshot? Before,
	ConnectionSnapshot? After,
	string Summary,
	FixStatus Status = FixStatus.Success,
	string Headline = "",
	IReadOnlyList<ResetStep>? Steps = null);

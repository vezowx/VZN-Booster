namespace VznBooster.Core.Logging;

/// <summary>One operation the app ran, as written to operations.jsonl.</summary>
/// <param name="Failure">Why the operation did not succeed. Null on success and in entries written by older versions.</param>
public sealed record OperationLogEntry(
	Guid Id,
	DateTimeOffset TimestampUtc,
	string Category,
	string Operation,
	string? Command,
	IReadOnlyList<string> Arguments,
	int? ExitCode,
	string? StdOut,
	string? StdErr,
	TimeSpan Duration,
	OperationResult Result,
	bool RestartRequired,
	string? BackupId,
	bool Redacted,
	OperationFailure? Failure = null);

/// <summary>Distinguishes the reasons an operation did not succeed, so the UI can say what actually happened.</summary>
public enum OperationFailure
{
	/// <summary>The user did not confirm a change.</summary>
	NotConfirmed,
	/// <summary>The operation needs administrator rights and the app is not elevated.</summary>
	NotElevated,
	/// <summary>The executable does not exist on this system.</summary>
	MissingExecutable,
	/// <summary>Windows refused to start the process.</summary>
	StartFailed,
	/// <summary>The process did not finish within the allowed time and was stopped.</summary>
	TimedOut,
	/// <summary>The process ran and returned a non-zero exit code.</summary>
	NonZeroExit,
	/// <summary>The user cancelled.</summary>
	Cancelled
}

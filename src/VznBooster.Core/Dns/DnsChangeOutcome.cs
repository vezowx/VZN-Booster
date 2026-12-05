using VznBooster.Core.Logging;

namespace VznBooster.Core.Dns;

public sealed record DnsChangeOutcome(bool Success, bool Verified, string Message, string? BackupId, OperationLogEntry? LogEntry);

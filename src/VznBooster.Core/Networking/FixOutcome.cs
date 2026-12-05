using VznBooster.Core.Logging;

namespace VznBooster.Core.Networking;

public sealed record FixOutcome(OperationLogEntry Entry, ConnectionSnapshot? Before, ConnectionSnapshot? After, string Summary);

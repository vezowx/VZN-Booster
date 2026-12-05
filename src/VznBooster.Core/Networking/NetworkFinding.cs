using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public sealed record NetworkFinding(string Id, FindingSeverity Severity, string Title, string Evidence, IReadOnlyList<string> SuggestedFixIds);

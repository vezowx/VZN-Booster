using System.Collections.Generic;

namespace VznBooster.Core.Cleaning;

public sealed record CleanCategory(string Id, string Name, string Description, IReadOnlyList<string> Roots, string FilePattern, bool Recursive, bool NeedsAdmin, bool NeedsAppClosed, string? AppHint, bool SelectedByDefault, string Group = "Arquivos temporários", CleanRisk Risk = CleanRisk.Low, string? Warning = null, bool IsRecycleBin = false, IReadOnlyList<string>? LockingProcesses = null);

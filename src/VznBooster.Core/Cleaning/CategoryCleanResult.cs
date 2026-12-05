using System.Collections.Generic;

namespace VznBooster.Core.Cleaning;

public sealed record CategoryCleanResult(CleanCategory Category, CleanStatus Status, int FilesDeleted, long BytesDeleted, int FilesSkipped, int DirsRemoved, string Message, IReadOnlyList<string>? RemovedNames = null);

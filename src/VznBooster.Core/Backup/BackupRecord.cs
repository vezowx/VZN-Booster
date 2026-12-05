using System;
using System.Collections.Generic;

namespace VznBooster.Core.Backup;

public sealed record BackupRecord(int FormatVersion, string Id, DateTimeOffset CreatedUtc, string Operation, IReadOnlyDictionary<string, string> Before, IReadOnlyDictionary<string, string>? After, string RestoreMethod, string Status);

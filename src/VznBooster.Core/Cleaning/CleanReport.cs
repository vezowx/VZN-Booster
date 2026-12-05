using System;
using System.Collections.Generic;

namespace VznBooster.Core.Cleaning;

public sealed record CleanReport(bool Executed, string? RefusalReason, IReadOnlyList<CategoryCleanResult> Results, long? FreeSpaceDeltaBytes, bool Cancelled, TimeSpan Duration);

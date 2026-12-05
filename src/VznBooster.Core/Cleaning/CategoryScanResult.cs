using System;
using System.Collections.Generic;

namespace VznBooster.Core.Cleaning;

public sealed record CategoryScanResult(CleanCategory Category, bool RootsFound, int ItemCount, long TotalBytes, int SkippedCount, IReadOnlyList<string> Samples, TimeSpan Duration);

using System.Collections.Generic;
using VznBooster.Core.Monitoring;

namespace VznBooster.Core.Recommendations;

public sealed record SystemSnapshot(double? CpuPercent, MemorySnapshot? Memory, IReadOnlyList<DriveSnapshot> Drives);

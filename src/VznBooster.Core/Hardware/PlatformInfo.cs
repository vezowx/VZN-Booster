using System;
using System.Collections.Generic;

namespace VznBooster.Core.Hardware;

public sealed record PlatformInfo(string ProcessArchitecture, string OsArchitecture, int LogicalProcessors, int OsBuild, long? TotalMemoryBytes, long? CommitLimitBytes, IReadOnlyList<DiskInfo> Disks, int? MonitorCount, int? PrimaryWidth, int? PrimaryHeight, TimeSpan Uptime, bool? VirtualizationEnabled, bool? Avx2);

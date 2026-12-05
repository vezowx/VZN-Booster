using System;

namespace VznBooster.Core.Monitoring;

public sealed record ProcessSnapshot(int Pid, string Name, long WorkingSetBytes, TimeSpan? CpuTime, int SessionId, bool HasWindow);

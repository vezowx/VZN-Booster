namespace VznBooster.Core.Monitoring;

public sealed record CpuTimes(ulong Idle, ulong Kernel, ulong User);

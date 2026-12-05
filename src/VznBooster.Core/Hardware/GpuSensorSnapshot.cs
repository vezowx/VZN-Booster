namespace VznBooster.Core.Hardware;

public sealed record GpuSensorSnapshot(string Name, double? TempC, double? LoadPercent, double? CoreClockMhz, double? MemoryUsedMb, double? MemoryTotalMb, double? PowerW);

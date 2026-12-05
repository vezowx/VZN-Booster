namespace VznBooster.Core.Hardware;

public sealed record CpuDetails(string? Name, string? Vendor, int? PhysicalCores, int? LogicalThreads, int? NominalMhz, int? MaxMhz, string? Socket, long? L2CacheBytes, long? L3CacheBytes, string? Caption);

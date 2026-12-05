namespace VznBooster.Core.Hardware;

public sealed record DiskDriveInfo(string Model, long? SizeBytes, string? MediaKind, string? BusKind, string? Health, int? SpindleRpm);

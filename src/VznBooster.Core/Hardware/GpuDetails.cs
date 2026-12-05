namespace VznBooster.Core.Hardware;

public sealed record GpuDetails(string Name, string? Vendor, string? DriverVersion, string? DriverDate, int? CurrentWidth, int? CurrentHeight, int? CurrentHz, string? PnpDeviceId);

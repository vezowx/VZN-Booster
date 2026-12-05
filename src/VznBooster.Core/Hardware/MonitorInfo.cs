namespace VznBooster.Core.Hardware;

public sealed record MonitorInfo(string? Name, string? ManufacturerCode, string? ProductCode, int? YearOfManufacture, int? WeekOfManufacture, string InstanceKey, int? MaxAdvertisedHz);

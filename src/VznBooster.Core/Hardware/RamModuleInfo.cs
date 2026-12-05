namespace VznBooster.Core.Hardware;

public sealed record RamModuleInfo(string Slot, long? CapacityBytes, int? SpeedMTs, int? ConfiguredSpeedMTs, string? MemoryType, string? Manufacturer, string? PartNumber, string? FormFactor);

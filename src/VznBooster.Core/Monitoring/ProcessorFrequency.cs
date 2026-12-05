namespace VznBooster.Core.Monitoring;

public sealed record ProcessorFrequency(int Core, int MaxMhz, int CurrentMhz);

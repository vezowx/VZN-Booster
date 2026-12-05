namespace VznBooster.Core.Monitoring;

public sealed record DiskActivitySnapshot(double BusyPercent, double ReadBytesPerSecond, double WriteBytesPerSecond);

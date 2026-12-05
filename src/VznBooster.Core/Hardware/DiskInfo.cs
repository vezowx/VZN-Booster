namespace VznBooster.Core.Hardware;

public sealed record DiskInfo(string Name, string FileSystem, long TotalBytes, long FreeBytes);

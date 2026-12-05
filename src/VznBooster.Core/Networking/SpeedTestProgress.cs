namespace VznBooster.Core.Networking;

public sealed record SpeedTestProgress(string Phase, long BytesTransferred, long TotalBytes, double? MegabitsPerSecond);

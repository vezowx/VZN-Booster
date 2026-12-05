using System;

namespace VznBooster.Core.Networking;

public sealed record InternetSpeedResult(DateTimeOffset StartedUtc, long DownloadBytes, TimeSpan DownloadElapsed, double DownloadMbps, long UploadBytes, TimeSpan UploadElapsed, double UploadMbps, string Endpoint);

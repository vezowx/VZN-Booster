using System;
using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public sealed record PingTestResult(string Target, DateTimeOffset StartedUtc, int Samples, LatencyStats Stats, IReadOnlyList<ProbeStatus> Statuses, MeasurementKind Kind, string Method);

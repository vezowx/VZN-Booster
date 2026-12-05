using System;
using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public sealed record GameNetworkResult(GameProfile Game, GameRegion Region, DateTimeOffset StartedUtc, int Samples, LatencyStats Stats, MeasurementKind Kind, string Method, string Confidence, IReadOnlyList<string> Notes);

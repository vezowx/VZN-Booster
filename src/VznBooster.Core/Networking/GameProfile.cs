using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public sealed record GameProfile(string Id, string Name, string Disclaimer, IReadOnlyList<GameRegion> Regions);

using System.Collections.Generic;

namespace VznBooster.Core.Tweaker;

public sealed record TweakProfile(string Id, string Name, string Description, IReadOnlyList<string> TweakIds);

using System.Collections.Generic;

namespace VznBooster.Core.Tweaker;

public sealed record TweakState(TweakDefinition Definition, bool Applicable, string? NotApplicableReason, TweakStatus Status, IReadOnlyList<string> CurrentValues);

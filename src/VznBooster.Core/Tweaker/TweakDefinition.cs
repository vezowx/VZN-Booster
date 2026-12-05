using System.Collections.Generic;

namespace VznBooster.Core.Tweaker;

public sealed record TweakDefinition(string Id, string Name, string Category, string Summary, string Technical, string Goal, string ExpectedBenefit, string UsefulWhen, string SideEffects, TweakRisk Risk, TweakBenefit BenefitKind, RestartRequirement Restart, IReadOnlyList<RegistryChange> Changes, int? MinBuild = null, int? MaxBuild = null, string? CompatibilityNote = null)
{
	public bool NeedsAdmin => false;
}

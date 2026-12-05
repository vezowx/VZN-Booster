using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tweaker;

/// <summary>
/// One reversible tweak. Field meaning, as shown in the UI:
/// Summary = what it does, Technical = exactly what it changes, Goal and UsefulWhen = why use it,
/// ExpectedBenefit plus BenefitKind = honest benefit, SideEffects = disadvantages,
/// MinBuild, MaxBuild and CompatibilityNote = compatibility, Source = the documentation the values come from.
/// The engine handles state detection, backup of original values, apply, restore and verification.
/// </summary>
public sealed record TweakDefinition(
	string Id,
	string Name,
	string Category,
	string Summary,
	string Technical,
	string Goal,
	string ExpectedBenefit,
	string UsefulWhen,
	string SideEffects,
	TweakRisk Risk,
	TweakBenefit BenefitKind,
	RestartRequirement Restart,
	IReadOnlyList<RegistryChange> Changes,
	int? MinBuild = null,
	int? MaxBuild = null,
	string? CompatibilityNote = null,
	string? Source = null,
	bool Retired = false)
{
	/// <summary>
	/// Every change is under HKEY_CURRENT_USER. Standard users can't write HKCU\Software\Policies,
	/// so a tweak that sets a user policy needs the app to run as administrator.
	/// </summary>
	public bool NeedsAdmin => Changes.Any(c => c.KeyPath.StartsWith(@"Software\Policies\", System.StringComparison.OrdinalIgnoreCase));

	public string RegistrySummary => string.Join("; ", Changes.Select(c => $"HKCU\\{c.KeyPath}\\{c.ValueName} = {c.Desired}"));
}

namespace VznBooster.Core.Recommendations;

public sealed record Recommendation(string Id, string Title, string Evidence, string Action, string ExpectedBenefit, string Risk, bool NeedsAdmin, string? TargetSection);

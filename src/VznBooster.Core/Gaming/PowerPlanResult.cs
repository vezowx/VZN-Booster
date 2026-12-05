namespace VznBooster.Core.Gaming;

public sealed record PowerPlanResult(bool Success, bool Changed, string Message, string? PreviousSchemeGuid = null);

namespace VznBooster.Core.Tweaker;

public sealed record RegistryChange(string KeyPath, string ValueName, RegKind Kind, string Desired);

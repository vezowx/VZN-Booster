namespace VznBooster.Core.Networking;

public sealed record ProxySettings(bool Readable, bool Enabled, string? Server, string? AutoConfigUrl);

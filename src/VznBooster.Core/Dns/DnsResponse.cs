namespace VznBooster.Core.Dns;

public sealed record DnsResponse(bool Valid, int RCode, int AnswerCount, string? Error);

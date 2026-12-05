namespace VznBooster.Core.Dns;

public sealed record DnsProbeResult(DnsProbeStatus Status, double? Ms, int AnswerCount, int RCode);

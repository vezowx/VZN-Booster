using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Networking;

namespace VznBooster.Core.Dns;

public sealed class DnsComparer
{
	public static readonly IReadOnlyList<string> Domains = new string[4] { "example.com", "wikipedia.org", "iana.org", "mozilla.org" };

	public const int MaxCandidates = 8;

	public const double MinAbsoluteDiffMs = 3.0;

	public const double MinRelativeDiff = 0.2;

	private const string Caveat = " Menor tempo de resolução de nomes não significa menor ping dentro de um jogo.";

	private readonly IDnsProbe _probe;

	public DnsComparer(IDnsProbe probe)
	{
		_probe = probe ?? throw new ArgumentNullException("probe");
	}

	public async Task<DnsComparison> RunAsync(IReadOnlyList<DnsCandidate> candidates, int rounds, TimeSpan timeout, IProgress<string>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(candidates, "candidates");
		if (candidates.Count == 0 || candidates.Count > 8)
		{
			throw new ArgumentException($"Informe de 1 a {8} servidores.", "candidates");
		}
		if (rounds < 1 || rounds > 5)
		{
			throw new ArgumentOutOfRangeException("rounds", "Use de 1 a 5 rodadas.");
		}
		if (timeout < TimeSpan.FromMilliseconds(200.0) || timeout > TimeSpan.FromSeconds(10.0))
		{
			throw new ArgumentOutOfRangeException("timeout", "Timeout deve estar entre 200 ms e 10 s.");
		}
		foreach (DnsCandidate candidate2 in candidates)
		{
			if (!IPAddress.TryParse(candidate2.Server, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetwork)
			{
				throw new ArgumentException("Servidor inválido para " + candidate2.Name + ": use um endereço IPv4.", "candidates");
			}
		}
		DateTimeOffset started = DateTimeOffset.UtcNow;
		List<DnsProviderResult> results = new List<DnsProviderResult>();
		foreach (DnsCandidate candidate in candidates)
		{
			ct.ThrowIfCancellationRequested();
			progress?.Report(candidate.Name);
			List<double?> samples = new List<double?>();
			int failures = 0;
			for (int r2 = 0; r2 < rounds; r2++)
			{
				foreach (string domain in Domains)
				{
					ct.ThrowIfCancellationRequested();
					DnsProbeResult dnsProbeResult = await _probe.QueryAsync(candidate.Server, domain, timeout, ct).ConfigureAwait(continueOnCapturedContext: false);
					if (dnsProbeResult.Status == DnsProbeStatus.Answered)
					{
						double? ms = dnsProbeResult.Ms;
						if (ms.HasValue)
						{
							double valueOrDefault = ms.GetValueOrDefault();
							samples.Add(valueOrDefault);
							continue;
						}
					}
					samples.Add(null);
					failures++;
				}
			}
			results.Add(new DnsProviderResult(candidate, LatencyStats.FromSamples(samples), failures, samples.Count));
		}
		(string? BestId, string Verdict) tuple = Judge(results);
		string item = tuple.BestId;
		string item2 = tuple.Verdict;
		MeasurementKind kind = ((!results.Any((DnsProviderResult r) => r.Stats.Received > 0)) ? MeasurementKind.Unavailable : MeasurementKind.Measured);
		return new DnsComparison(results, item, item2, kind, started);
	}

	public static (string? BestId, string Verdict) Judge(IReadOnlyList<DnsProviderResult> results)
	{
		List<DnsProviderResult> list = (from r in results
			where r.Stats.AvgMs.HasValue && r.Stats.Received * 2 >= r.Queries
			orderby r.Stats.AvgMs.Value
			select r).ToList();
		if (list.Count < 2)
		{
			return (BestId: null, Verdict: "Dados insuficientes para comparar: menos de dois servidores responderam à maioria das consultas. Menor tempo de resolução de nomes não significa menor ping dentro de um jogo.");
		}
		DnsProviderResult dnsProviderResult = list[0];
		DnsProviderResult dnsProviderResult2 = list[1];
		double num = dnsProviderResult2.Stats.AvgMs.Value - dnsProviderResult.Stats.AvgMs.Value;
		double num2 = ((dnsProviderResult2.Stats.AvgMs.Value > 0.0) ? (num / dnsProviderResult2.Stats.AvgMs.Value) : 0.0);
		if (num >= 3.0 && num2 >= 0.2)
		{
			return (BestId: dnsProviderResult.Candidate.Id, Verdict: $"{dnsProviderResult.Candidate.Name} respondeu mais rápido neste momento ({dnsProviderResult.Stats.AvgMs.Value:0.0} ms de média contra {dnsProviderResult2.Stats.AvgMs.Value:0.0} ms do segundo colocado)." + " Menor tempo de resolução de nomes não significa menor ping dentro de um jogo.");
		}
		return (BestId: null, Verdict: "Sem diferença significativa entre os servidores testados (critério: pelo menos 3 ms e 20% sobre o segundo colocado). Menor tempo de resolução de nomes não significa menor ping dentro de um jogo.");
	}
}

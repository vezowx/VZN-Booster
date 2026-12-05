using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public sealed class WebPublicIpLookup : IPublicIpLookup, IDisposable
{
	private readonly HttpClient _http;

	public WebPublicIpLookup(HttpClient? http = null)
	{
		_http = http ?? new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(8.0)
		};
	}

	public async Task<PublicIpInfo?> LookupAsync(CancellationToken ct = default(CancellationToken))
	{
		string ip = null;
		try
		{
			string text = (await _http.GetStringAsync("https://api.ipify.org", ct).ConfigureAwait(continueOnCapturedContext: false)).Trim();
			if (IPAddress.TryParse(text, out IPAddress _))
			{
				ip = text;
			}
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is TaskCanceledException || ex is OperationCanceledException || ex is JsonException) ? 1 : 0) != 0)
		{
			return null;
		}
		string provider = null;
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(await _http.GetStringAsync("https://ipinfo.io/json", ct).ConfigureAwait(continueOnCapturedContext: false));
			if (jsonDocument.RootElement.TryGetProperty("org", out var value))
			{
				provider = TrimProvider(value.GetString());
			}
		}
		catch (Exception ex2) when (((ex2 is HttpRequestException || ex2 is TaskCanceledException || ex2 is OperationCanceledException || ex2 is JsonException) ? 1 : 0) != 0)
		{
		}
		return (ip == null) ? null : new PublicIpInfo(ip, provider, DateTimeOffset.Now);
	}

	public static string? TrimProvider(string? org)
	{
		if (string.IsNullOrWhiteSpace(org))
		{
			return null;
		}
		int num = org.IndexOf(' ');
		string text;
		if (num <= 0 || !org.StartsWith("AS", StringComparison.OrdinalIgnoreCase))
		{
			text = org;
		}
		else
		{
			int num2 = num + 1;
			text = org.Substring(num2, org.Length - num2);
		}
		string text2 = text;
		if (!string.IsNullOrWhiteSpace(text2))
		{
			return text2.Trim();
		}
		return null;
	}

	public void Dispose()
	{
		_http.Dispose();
	}
}

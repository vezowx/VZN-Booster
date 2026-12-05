using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public sealed class InternetSpeedService
{
	public const int DownloadBytes = 25000000;

	public const int UploadBytes = 10000000;

	public const string Endpoint = "https://speed.cloudflare.com";

	private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(45.0);

	private readonly HttpClient _http;

	public InternetSpeedService(HttpClient? http = null)
	{
		_http = http ?? new HttpClient
		{
			Timeout = Timeout.InfiniteTimeSpan
		};
	}

	public async Task<InternetSpeedResult> RunAsync(IProgress<SpeedTestProgress>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		DateTimeOffset started = DateTimeOffset.UtcNow;
		long measurementId = started.ToUnixTimeMilliseconds();
		var (downBytes, downElapsed) = await DownloadAsync(measurementId, progress, ct).ConfigureAwait(continueOnCapturedContext: false);
		var (num, timeSpan) = await UploadAsync(measurementId, progress, ct).ConfigureAwait(continueOnCapturedContext: false);
		return new InternetSpeedResult(started, downBytes, downElapsed, SpeedTestCalculator.MegabitsPerSecond(downBytes, downElapsed), num, timeSpan, SpeedTestCalculator.MegabitsPerSecond(num, timeSpan), "https://speed.cloudflare.com");
	}

	private async Task<(long Bytes, TimeSpan Elapsed)> DownloadAsync(long measurementId, IProgress<SpeedTestProgress>? progress, CancellationToken ct)
	{
		using (CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
		{
			timeoutCts.CancelAfter(RequestTimeout);
			CancellationToken token = timeoutCts.Token;
			try
			{
				string requestUri = $"{"https://speed.cloudflare.com"}/__down?measId={measurementId}&bytes={25000000}";
				using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, requestUri))
				{
					request.Headers.CacheControl = new CacheControlHeaderValue
					{
						NoCache = true,
						NoStore = true
					};
					using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(continueOnCapturedContext: false);
					await EnsureSuccessAsync(response, token).ConfigureAwait(continueOnCapturedContext: false);
					Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(continueOnCapturedContext: false);
					(long Bytes, TimeSpan Elapsed) result;
					try
					{
						byte[] buffer = new byte[131072];
						long total = 0L;
						Stopwatch watch = Stopwatch.StartNew();
						while (total < 25000000)
						{
							token.ThrowIfCancellationRequested();
							int length = (int)Math.Min(buffer.Length, 25000000 - total);
							int num = await stream.ReadAsync(buffer.AsMemory(0, length), token).ConfigureAwait(continueOnCapturedContext: false);
							if (num == 0)
							{
								break;
							}
							total += num;
							progress?.Report(new SpeedTestProgress("Download", total, 25000000L, (watch.Elapsed > TimeSpan.Zero) ? new double?(SpeedTestCalculator.MegabitsPerSecond(total, watch.Elapsed)) : null));
						}
						watch.Stop();
						if (total != 25000000)
						{
							throw new InvalidOperationException($"Download incompleto: recebidos {total:N0} de {25000000:N0} bytes.");
						}
						if (watch.Elapsed <= TimeSpan.Zero)
						{
							throw new InvalidOperationException("O tempo de download não foi válido.");
						}
						result = (Bytes: total, Elapsed: watch.Elapsed);
					}
					finally
					{
						if (stream != null)
						{
							await stream.DisposeAsync();
						}
					}
					return result;
				}
				IL_05aa:;
			}
			catch (OperationCanceledException) when (!ct.IsCancellationRequested)
			{
				throw new TimeoutException($"O download excedeu o limite de {RequestTimeout.TotalSeconds:N0} segundos.");
			}
		}
		(long, TimeSpan) result2;
		return result2;
	}

	private async Task<(long Bytes, TimeSpan Elapsed)> UploadAsync(long measurementId, IProgress<SpeedTestProgress>? progress, CancellationToken ct)
	{
		using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeoutCts.CancelAfter(RequestTimeout);
		CancellationToken token = timeoutCts.Token;
		try
		{
			string requestUri = $"{"https://speed.cloudflare.com"}/__up?measId={measurementId}";
			using ByteArrayContent content = new ByteArrayContent(new byte[10000000]);
			content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
			progress?.Report(new SpeedTestProgress("Upload", 0L, 10000000L, null));
			Stopwatch watch = Stopwatch.StartNew();
			using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, requestUri)
			{
				Content = content
			};
			using HttpResponseMessage response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(continueOnCapturedContext: false);
			await EnsureSuccessAsync(response, token).ConfigureAwait(continueOnCapturedContext: false);
			watch.Stop();
			if (watch.Elapsed <= TimeSpan.Zero)
			{
				throw new InvalidOperationException("O tempo de upload não foi válido.");
			}
			progress?.Report(new SpeedTestProgress("Upload", 10000000L, 10000000L, SpeedTestCalculator.MegabitsPerSecond(10000000L, watch.Elapsed)));
			return (Bytes: 10000000L, Elapsed: watch.Elapsed);
		}
		catch (OperationCanceledException) when (!ct.IsCancellationRequested)
		{
			throw new TimeoutException($"O upload excedeu o limite de {RequestTimeout.TotalSeconds:N0} segundos.");
		}
	}

	private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
	{
		if (response.IsSuccessStatusCode)
		{
			return;
		}
		string details = string.Empty;
		try
		{
			string text = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			if (!string.IsNullOrWhiteSpace(text))
			{
				details = ((text.Length > 200) ? text.Substring(0, 200) : text);
				details = " Resposta: " + details;
			}
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is IOException || ex is OperationCanceledException) ? 1 : 0) != 0)
		{
		}
		throw new HttpRequestException($"A Cloudflare retornou HTTP {response.StatusCode} ({response.StatusCode}).{details}", null, response.StatusCode);
	}
}

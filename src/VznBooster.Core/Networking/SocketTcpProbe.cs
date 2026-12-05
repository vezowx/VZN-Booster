using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public sealed class SocketTcpProbe : ITcpProbe
{
	public async Task<TcpProbeResult> ConnectAsync(string host, int port, TimeSpan timeout, CancellationToken ct)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
		if ((port < 1 || port > 65535) ? true : false)
		{
			throw new ArgumentOutOfRangeException("port");
		}
		IPAddress[] source;
		try
		{
			source = await System.Net.Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (SocketException)
		{
			return new TcpProbeResult(TcpProbeStatus.NameResolutionFailed, null);
		}
		IPAddress iPAddress = source.FirstOrDefault((IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork) ?? source.FirstOrDefault();
		if (iPAddress == null)
		{
			return new TcpProbeResult(TcpProbeStatus.NameResolutionFailed, null);
		}
		using Socket socket = new Socket(iPAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
		{
			NoDelay = true
		};
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		cts.CancelAfter(timeout);
		Stopwatch sw = Stopwatch.StartNew();
		try
		{
			await socket.ConnectAsync(iPAddress, port, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
			sw.Stop();
			return new TcpProbeResult(TcpProbeStatus.Connected, sw.Elapsed.TotalMilliseconds);
		}
		catch (OperationCanceledException) when (!ct.IsCancellationRequested)
		{
			return new TcpProbeResult(TcpProbeStatus.TimedOut, null);
		}
		catch (SocketException ex3)
		{
			return new TcpProbeResult((ex3.SocketErrorCode == SocketError.ConnectionRefused) ? TcpProbeStatus.Refused : TcpProbeStatus.Error, null);
		}
	}
}

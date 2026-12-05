using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Dns;

public sealed class UdpDnsProbe : IDnsProbe
{
	public async Task<DnsProbeResult> QueryAsync(string server, string name, TimeSpan timeout, CancellationToken ct)
	{
		if (!IPAddress.TryParse(server, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetwork)
		{
			throw new ArgumentException("O servidor DNS deve ser um endereço IPv4.", "server");
		}
		ushort id = (ushort)RandomNumberGenerator.GetInt32(65536);
		byte[] array = DnsWire.BuildQuery(name, id);
		using UdpClient udp = new UdpClient(AddressFamily.InterNetwork);
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		cts.CancelAfter(timeout);
		try
		{
			udp.Connect(address, 53);
			Stopwatch sw = Stopwatch.StartNew();
			await udp.SendAsync(array, cts.Token).ConfigureAwait(continueOnCapturedContext: false);
			DnsResponse dnsResponse;
			do
			{
				dnsResponse = DnsWire.Parse((await udp.ReceiveAsync(cts.Token).ConfigureAwait(continueOnCapturedContext: false)).Buffer, id);
			}
			while (!dnsResponse.Valid);
			sw.Stop();
			int rCode = dnsResponse.RCode;
			bool flag = ((rCode == 0 || rCode == 3) ? true : false);
			return flag ? new DnsProbeResult(DnsProbeStatus.Answered, sw.Elapsed.TotalMilliseconds, dnsResponse.AnswerCount, dnsResponse.RCode) : new DnsProbeResult(DnsProbeStatus.ServerFailure, sw.Elapsed.TotalMilliseconds, dnsResponse.AnswerCount, dnsResponse.RCode);
		}
		catch (OperationCanceledException) when (!ct.IsCancellationRequested)
		{
			return new DnsProbeResult(DnsProbeStatus.TimedOut, null, 0, -1);
		}
		catch (SocketException)
		{
			return new DnsProbeResult(DnsProbeStatus.Error, null, 0, -1);
		}
	}
}

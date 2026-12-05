using System;
using System.Linq;
using System.Net.NetworkInformation;

namespace VznBooster.Core.Networking;

public sealed class WindowsTrafficSource : ITrafficSource
{
	public (long Sent, long Received) ReadTotals()
	{
		long num = 0L;
		long num2 = 0L;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback && networkInterface.OperationalStatus == OperationalStatus.Up)
				{
					try
					{
						IPv4InterfaceStatistics iPv4Statistics = networkInterface.GetIPv4Statistics();
						num += iPv4Statistics.BytesSent;
						num2 += iPv4Statistics.BytesReceived;
					}
					catch (NetworkInformationException)
					{
					}
				}
			}
		}
		catch (NetworkInformationException)
		{
		}
		return (Sent: num, Received: num2);
	}

	public int CountTcpEstablished()
	{
		try
		{
			return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections().Count((TcpConnectionInformation c) => c.State == TcpState.Established);
		}
		catch (Exception ex) when (((ex is NetworkInformationException || ex is PlatformNotSupportedException) ? 1 : 0) != 0)
		{
			return 0;
		}
	}

	public int CountTcpListening()
	{
		try
		{
			return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Length;
		}
		catch (Exception ex) when (((ex is NetworkInformationException || ex is PlatformNotSupportedException) ? 1 : 0) != 0)
		{
			return 0;
		}
	}
}

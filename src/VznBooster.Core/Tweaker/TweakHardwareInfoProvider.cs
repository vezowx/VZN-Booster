using System;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using VznBooster.Core.Hardware;
using VznBooster.Core.Monitoring;

namespace VznBooster.Core.Tweaker;

public sealed class TweakHardwareInfoProvider
{
	private readonly Lazy<TweakHardwareInfo> _value;

	public TweakHardwareInfoProvider()
	{
		_value = new Lazy<TweakHardwareInfo>(Read, LazyThreadSafetyMode.ExecutionAndPublication);
	}

	public TweakHardwareInfo Get()
	{
		return _value.Value;
	}

	private static TweakHardwareInfo Read()
	{
		long? totalRamBytes = new WindowsSystemSampler().ReadMemory()?.TotalBytes;
		try
		{
			HardwareDetails hardwareDetails = HardwareDetailsReader.Read(new WindowsWmiQuery());
			CpuDetails cpuDetails = hardwareDetails.Cpus.FirstOrDefault();
			string cpuDescription = string.Join(" ", new string[2]
			{
				cpuDetails?.Vendor,
				cpuDetails?.Name
			}.Where((string s) => !string.IsNullOrWhiteSpace(s)));
			string[] gpuDescriptions = (from g in hardwareDetails.Gpus
				select string.Join(" ", new string[2] { g.Vendor, g.Name }.Where((string s) => !string.IsNullOrWhiteSpace(s))) into s
				where s.Length > 0
				select s).ToArray();
			return new TweakHardwareInfo(totalRamBytes, Environment.ProcessorCount, cpuDescription, gpuDescriptions);
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is NotSupportedException || ex is ManagementException || ex is COMException) ? 1 : 0) != 0)
		{
			return new TweakHardwareInfo(totalRamBytes, Environment.ProcessorCount, string.Empty, Array.Empty<string>());
		}
	}
}

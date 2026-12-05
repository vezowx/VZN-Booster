using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tweaker;

public sealed record TweakHardwareInfo(long? TotalRamBytes, int LogicalProcessors, string CpuDescription, IReadOnlyList<string> GpuDescriptions)
{
	public double? RamGb
	{
		get
		{
			long? totalRamBytes = TotalRamBytes;
			if (totalRamBytes.HasValue)
			{
				long valueOrDefault = totalRamBytes.GetValueOrDefault();
				return (double)valueOrDefault / 1024.0 / 1024.0 / 1024.0;
			}
			return null;
		}
	}

	public bool HasNvidia => GpuDescriptions.Any((string g) => g.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) || g.Contains("GeForce", StringComparison.OrdinalIgnoreCase));

	public bool HasAmdGpu => GpuDescriptions.Any((string g) => g.Contains("AMD", StringComparison.OrdinalIgnoreCase) || g.Contains("Radeon", StringComparison.OrdinalIgnoreCase));

	public bool HasIntelGpu => GpuDescriptions.Any((string g) => g.Contains("Intel", StringComparison.OrdinalIgnoreCase));

	public bool HasAmdCpu
	{
		get
		{
			if (!CpuDescription.Contains("AMD", StringComparison.OrdinalIgnoreCase))
			{
				return CpuDescription.Contains("AuthenticAMD", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
	}

	public bool HasIntelCpu
	{
		get
		{
			if (!CpuDescription.Contains("Intel", StringComparison.OrdinalIgnoreCase))
			{
				return CpuDescription.Contains("GenuineIntel", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
	}

	public string Summary
	{
		get
		{
			double? ramGb = RamGb;
			object obj;
			if (ramGb.HasValue)
			{
				double valueOrDefault = ramGb.GetValueOrDefault();
				obj = $"{valueOrDefault:0.#} GB de RAM";
			}
			else
			{
				obj = "RAM não identificada";
			}
			string value = (string)obj;
			string value2 = ((GpuDescriptions.Count > 0) ? string.Join(" + ", GpuDescriptions) : "GPU não identificada");
			return $"{value} • {LogicalProcessors} threads • {(string.IsNullOrWhiteSpace(CpuDescription) ? "CPU não identificada" : CpuDescription)} • {value2}";
		}
	}
}

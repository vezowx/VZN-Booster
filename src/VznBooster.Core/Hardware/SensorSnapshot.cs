using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace VznBooster.Core.Hardware;

public sealed record SensorSnapshot(double? CpuTempC, double? CpuLoadPercent, double? CpuPackagePowerW, double? CpuMaxCoreClockMhz, double? MemoryUsedGb, double? MemoryLoadPercent, IReadOnlyList<GpuSensorSnapshot> Gpus, IReadOnlyList<StorageSensorSnapshot> Storage)
{
	public bool HasAnyTemperature
	{
		get
		{
			if (!CpuTempC.HasValue && !Gpus.Any((GpuSensorSnapshot g) => g.TempC.HasValue))
			{
				return Storage.Any((StorageSensorSnapshot s) => s.TempC.HasValue);
			}
			return true;
		}
	}

	public bool HasAnything
	{
		get
		{
			if (!HasAnyTemperature && !CpuLoadPercent.HasValue)
			{
				return MemoryLoadPercent.HasValue;
			}
			return true;
		}
	}

	public static SensorSnapshot Empty { get; } = new SensorSnapshot(null, null, null, null, null, null, Array.Empty<GpuSensorSnapshot>(), Array.Empty<StorageSensorSnapshot>());


	[CompilerGenerated]
	private SensorSnapshot(SensorSnapshot original)
	{
		CpuTempC = original.CpuTempC;
		CpuLoadPercent = original.CpuLoadPercent;
		CpuPackagePowerW = original.CpuPackagePowerW;
		CpuMaxCoreClockMhz = original.CpuMaxCoreClockMhz;
		MemoryUsedGb = original.MemoryUsedGb;
		MemoryLoadPercent = original.MemoryLoadPercent;
		Gpus = original.Gpus;
		Storage = original.Storage;
	}
}

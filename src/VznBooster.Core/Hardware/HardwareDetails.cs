using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace VznBooster.Core.Hardware;

public sealed record HardwareDetails(IReadOnlyList<CpuDetails> Cpus, IReadOnlyList<RamModuleInfo> RamModules, int? RamSlotsTotal, IReadOnlyList<GpuDetails> Gpus, IReadOnlyList<MonitorInfo> Monitors, IReadOnlyList<DiskDriveInfo> Disks, BatteryInfo? Battery, BaseboardInfo? Baseboard)
{
	public static HardwareDetails Empty { get; } = new HardwareDetails(Array.Empty<CpuDetails>(), Array.Empty<RamModuleInfo>(), null, Array.Empty<GpuDetails>(), Array.Empty<MonitorInfo>(), Array.Empty<DiskDriveInfo>(), null, null);


	[CompilerGenerated]
	private HardwareDetails(HardwareDetails original)
	{
		Cpus = original.Cpus;
		RamModules = original.RamModules;
		RamSlotsTotal = original.RamSlotsTotal;
		Gpus = original.Gpus;
		Monitors = original.Monitors;
		Disks = original.Disks;
		Battery = original.Battery;
		Baseboard = original.Baseboard;
	}
}

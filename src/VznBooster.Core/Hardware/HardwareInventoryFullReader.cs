using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using VznBooster.Core.Formatting;
using VznBooster.Core.Monitoring;

namespace VznBooster.Core.Hardware;

public static class HardwareInventoryFullReader
{
	private const string Cpu0 = "HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0";

	private const string Bios = "HARDWARE\\DESCRIPTION\\System\\BIOS";

	private const string WinNt = "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion";

	private const string DisplayClass = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}";

	private static HardwareValue Reported(string label, string? value)
	{
		if (!string.IsNullOrWhiteSpace(value))
		{
			return new HardwareValue(label, value, ValueSource.SystemReported);
		}
		return Missing(label);
	}

	private static HardwareValue Missing(string label, string reason = "unavailable")
	{
		return new HardwareValue(label, reason, ValueSource.Unavailable);
	}

	public static HardwareInventory Read(ILocalMachineRegistry lm, PlatformInfo p, IWmiQuery wmi, IDisplayModeSource displays)
	{
		ArgumentNullException.ThrowIfNull(lm, "lm");
		ArgumentNullException.ThrowIfNull(p, "p");
		ArgumentNullException.ThrowIfNull(wmi, "wmi");
		ArgumentNullException.ThrowIfNull(displays, "displays");
		HardwareDetails d = HardwareDetailsReader.Read(wmi);
		IReadOnlyList<DisplayModeInfo> modes = displays.Read();
		List<HardwareSection> list = new List<HardwareSection>
		{
			BuildCpu(lm, p, d),
			BuildMainboard(lm, d),
			BuildMemory(p, d)
		};
		list.AddRange(BuildGpus(lm, d));
		list.Add(BuildMonitors(p, d, modes));
		list.Add(BuildStorage(p, d));
		HardwareSection hardwareSection = BuildBattery(d);
		if ((object)hardwareSection != null)
		{
			list.Add(hardwareSection);
		}
		list.Add(BuildOs(lm, p));
		return new HardwareInventory(list);
	}

	private static HardwareSection BuildCpu(ILocalMachineRegistry lm, PlatformInfo p, HardwareDetails d)
	{
		CpuDetails cpuDetails = d.Cpus.FirstOrDefault();
		int valueOrDefault = (from c in d.Cpus
			select c.PhysicalCores into n
			where n.HasValue && n.GetValueOrDefault() > 0
			select n).Sum().GetValueOrDefault();
		int valueOrDefault2 = (from c in d.Cpus
			select c.LogicalThreads into n
			where n.HasValue && n.GetValueOrDefault() > 0
			select n).Sum().GetValueOrDefault();
		long? num = cpuDetails?.L2CacheBytes;
		long? num2 = cpuDetails?.L3CacheBytes;
		List<HardwareValue> list = new List<HardwareValue>
		{
			Reported("Model", cpuDetails?.Name ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "ProcessorNameString")),
			Reported("Manufacturer", cpuDetails?.Vendor ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "VendorIdentifier")),
			Reported("Socket", cpuDetails?.Socket)
		};
		list.Add((valueOrDefault > 0) ? new HardwareValue("Physical cores", valueOrDefault.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported) : Missing("Physical cores"));
		list.Add(new HardwareValue("Logical threads", ((valueOrDefault2 > 0) ? valueOrDefault2 : p.LogicalProcessors).ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported));
		int? num3 = cpuDetails?.MaxMhz;
		object value;
		if (num3.HasValue)
		{
			int valueOrDefault3 = num3.GetValueOrDefault();
			value = $"{valueOrDefault3} MHz";
		}
		else
		{
			value = null;
		}
		list.Add(Reported("Maximum frequency", (string?)value));
		list.Add(Reported("Cache L2", (num.HasValue && num.GetValueOrDefault() > 0) ? ByteSize.Format(num.Value) : null));
		list.Add(Reported("Cache L3", (num2.HasValue && num2.GetValueOrDefault() > 0) ? ByteSize.Format(num2.Value) : null));
		if (d.Cpus.Count > 1)
		{
			list.Add(new HardwareValue("Installed processors", d.Cpus.Count.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported));
		}
		list.Add(new HardwareValue("Architecture", "process " + p.ProcessArchitecture + ", system " + p.OsArchitecture, ValueSource.SystemReported));
		bool? virtualizationEnabled = p.VirtualizationEnabled;
		HardwareValue item;
		if (virtualizationEnabled.HasValue)
		{
			bool valueOrDefault4 = virtualizationEnabled.GetValueOrDefault();
			item = new HardwareValue("Virtualization enabled in firmware", valueOrDefault4 ? "Yes" : "No", ValueSource.SystemReported);
		}
		else
		{
			item = Missing("Virtualization enabled in firmware");
		}
		list.Add(item);
		virtualizationEnabled = p.Avx2;
		HardwareValue item2;
		if (virtualizationEnabled.HasValue)
		{
			bool valueOrDefault5 = virtualizationEnabled.GetValueOrDefault();
			item2 = new HardwareValue("AVX2 instructions", valueOrDefault5 ? "Yes" : "No", ValueSource.SystemReported);
		}
		else
		{
			item2 = Missing("AVX2 instructions");
		}
		list.Add(item2);
		return new HardwareSection("Processor", list);
	}

	private static HardwareSection BuildMainboard(ILocalMachineRegistry lm, HardwareDetails d)
	{
		return new HardwareSection("Motherboard and firmware", new HardwareValue[8]
		{
			Reported("System manufacturer", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemManufacturer")),
			Reported("System model", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemProductName")),
			Reported("Motherboard manufacturer", d.Baseboard?.Manufacturer ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BaseBoardManufacturer")),
			Reported("Motherboard model", d.Baseboard?.Product ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BaseBoardProduct")),
			Reported("Motherboard version", d.Baseboard?.Version),
			Reported("BIOS/UEFI manufacturer", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSVendor")),
			Reported("BIOS/UEFI version", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSVersion")),
			Reported("BIOS/UEFI date", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSReleaseDate"))
		});
	}

	private static HardwareSection BuildMemory(PlatformInfo p, HardwareDetails d)
	{
		List<HardwareValue> list = new List<HardwareValue>();
		long valueOrDefault = (from m in d.RamModules
			select m.CapacityBytes into c
			where c.HasValue && c.GetValueOrDefault() > 0
			select c).Sum().GetValueOrDefault();
		HardwareValue item;
		long? totalMemoryBytes;
		if (valueOrDefault <= 0)
		{
			totalMemoryBytes = p.TotalMemoryBytes;
			if (totalMemoryBytes.HasValue)
			{
				long valueOrDefault2 = totalMemoryBytes.GetValueOrDefault();
				item = new HardwareValue("Installed physical memory", ByteSize.Format(valueOrDefault2), ValueSource.SystemReported);
			}
			else
			{
				item = Missing("Installed physical memory");
			}
		}
		else
		{
			item = new HardwareValue("Installed physical memory", ByteSize.Format(valueOrDefault), ValueSource.SystemReported);
		}
		list.Add(item);
		int? ramSlotsTotal = d.RamSlotsTotal;
		if (ramSlotsTotal.HasValue)
		{
			int valueOrDefault3 = ramSlotsTotal.GetValueOrDefault();
			list.Add(new HardwareValue("Motherboard slots", $"{d.RamModules.Count} of {valueOrDefault3} in use", ValueSource.SystemReported));
		}
		List<int?> list2 = (from m in d.RamModules
			select m.ConfiguredSpeedMTs into s
			where s.HasValue && s.GetValueOrDefault() > 0
			select s).Distinct().ToList();
		List<int?> list3 = (from m in d.RamModules
			select m.SpeedMTs into s
			where s.HasValue && s.GetValueOrDefault() > 0
			select s).Distinct().ToList();
		if (list3.Count > 0)
		{
			list.Add(new HardwareValue("Rated speed", string.Join(" / ", list3.Select((int? s) => $"{s} MT/s")), ValueSource.SystemReported));
		}
		if (list2.Count > 0)
		{
			list.Add(new HardwareValue("Current speed", string.Join(" / ", list2.Select((int? s) => $"{s} MT/s")), ValueSource.SystemReported));
		}
		if (d.RamModules.Count == 0)
		{
			list.Add(Missing("Modules", "not read (WMI unavailable)"));
		}
		else
		{
			for (int i = 0; i < d.RamModules.Count; i++)
			{
				RamModuleInfo ramModuleInfo = d.RamModules[i];
				List<string> list4 = new List<string>();
				totalMemoryBytes = ramModuleInfo.CapacityBytes;
				if (totalMemoryBytes.HasValue)
				{
					long valueOrDefault4 = totalMemoryBytes.GetValueOrDefault();
					if (valueOrDefault4 > 0)
					{
						list4.Add(ByteSize.Format(valueOrDefault4));
					}
				}
				string memoryType = ramModuleInfo.MemoryType;
				if (memoryType != null)
				{
					list4.Add(memoryType);
				}
				ramSlotsTotal = ramModuleInfo.SpeedMTs;
				if (ramSlotsTotal.HasValue)
				{
					int valueOrDefault5 = ramSlotsTotal.GetValueOrDefault();
					if (valueOrDefault5 > 0)
					{
						list4.Add($"{valueOrDefault5} MT/s");
					}
				}
				string formFactor = ramModuleInfo.FormFactor;
				if (formFactor != null)
				{
					list4.Add(formFactor);
				}
				string manufacturer = ramModuleInfo.Manufacturer;
				if (manufacturer != null)
				{
					list4.Add(manufacturer);
				}
				string partNumber = ramModuleInfo.PartNumber;
				if (partNumber != null)
				{
					list4.Add(partNumber);
				}
				list.Add(new HardwareValue($"Module {i + 1} ({ramModuleInfo.Slot})", (list4.Count > 0) ? string.Join(" · ", list4) : "details unavailable", (list4.Count <= 0) ? ValueSource.Unavailable : ValueSource.SystemReported));
			}
		}
		totalMemoryBytes = p.CommitLimitBytes;
		if (totalMemoryBytes.HasValue)
		{
			long valueOrDefault6 = totalMemoryBytes.GetValueOrDefault();
			list.Add(new HardwareValue("Commit limit", ByteSize.Format(valueOrDefault6), ValueSource.SystemReported));
		}
		return new HardwareSection("Memory", list);
	}

	private static IEnumerable<HardwareSection> BuildGpus(ILocalMachineRegistry lm, HardwareDetails d)
	{
		// Dedicated VRAM from the display adapter class key. WMI's AdapterRAM is 32-bit and caps at 4 GB.
		var vramByName = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
		const string DisplayClass = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}";
		foreach (string sub in lm.GetSubKeyNames(DisplayClass).Where(n => n.Length == 4 && n.All(char.IsAsciiDigit)))
		{
			string keyPath = DisplayClass + "\\" + sub;
			string? name = lm.GetString(keyPath, "DriverDesc");
			long? size = lm.GetNumber(keyPath, "HardwareInformation.qwMemorySize") ?? lm.GetNumber(keyPath, "HardwareInformation.MemorySize");
			if (!string.IsNullOrWhiteSpace(name) && size > 0)
			{
				vramByName[name] = size.Value;
			}
		}

		int index = 0;
		foreach (GpuDetails gpu in d.Gpus)
		{
			index++;
			string title = d.Gpus.Count > 1 ? $"Graphics card {index}" : "Graphics card";
			var items = new List<HardwareValue>
			{
				Reported("Model", gpu.Name),
				Reported("Manufacturer", gpu.Vendor),
				Reported("Driver version", gpu.DriverVersion),
				Reported("Driver date", gpu.DriverDate),
				vramByName.TryGetValue(gpu.Name, out long vram)
					? new HardwareValue("Dedicated video memory", ByteSize.Format(vram), ValueSource.SystemReported)
					: Missing("Dedicated video memory")
			};
			if (gpu.CurrentWidth > 0 && gpu.CurrentHeight > 0)
			{
				string hz = gpu.CurrentHz > 0 ? $" @ {gpu.CurrentHz} Hz" : string.Empty;
				items.Add(new HardwareValue("Current display mode", $"{gpu.CurrentWidth} × {gpu.CurrentHeight}{hz}", ValueSource.SystemReported));
			}
			yield return new HardwareSection(title, items);
		}
		if (index == 0)
		{
			yield return new HardwareSection("Graphics card", [Missing("Model", "no graphics card found by WMI")]);
		}
	}

	private static HardwareSection BuildMonitors(PlatformInfo p, HardwareDetails d, IReadOnlyList<DisplayModeInfo> modes)
	{
		List<HardwareValue> list = new List<HardwareValue>();
		int? monitorCount = p.MonitorCount;
		HardwareValue item;
		if (monitorCount.HasValue)
		{
			int valueOrDefault = monitorCount.GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				item = new HardwareValue("Connected monitors", valueOrDefault.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported);
				goto IL_004b;
			}
		}
		item = Missing("Connected monitors");
		goto IL_004b;
		IL_004b:
		list.Add(item);
		if (d.Monitors.Count == 0)
		{
			monitorCount = p.PrimaryWidth;
			if (monitorCount.HasValue && monitorCount.GetValueOrDefault() > 0)
			{
				monitorCount = p.PrimaryHeight;
				if (monitorCount.HasValue && monitorCount.GetValueOrDefault() > 0)
				{
					list.Add(new HardwareValue("Primary display resolution", $"{p.PrimaryWidth} × {p.PrimaryHeight}", ValueSource.SystemReported));
				}
			}
			list.Add(Missing("Monitor model and refresh rate", "not read (WMI unavailable)"));
			return new HardwareSection("Monitors", list);
		}
		for (int num = 0; num < d.Monitors.Count; num++)
		{
			MonitorInfo i = d.Monitors[num];
			DisplayModeInfo displayModeInfo = modes.FirstOrDefault(delegate(DisplayModeInfo x)
			{
				string monitorId = x.MonitorId;
				if (monitorId != null)
				{
					string productCode2 = i.ProductCode;
					if (productCode2 != null)
					{
						return monitorId.Contains(productCode2, StringComparison.OrdinalIgnoreCase);
					}
				}
				return false;
			});
			object obj = i.Name;
			if (obj == null)
			{
				string manufacturerCode = i.ManufacturerCode;
				if (manufacturerCode != null)
				{
					string productCode = i.ProductCode;
					if (productCode != null)
					{
						obj = manufacturerCode + " " + productCode;
						goto IL_0179;
					}
				}
				obj = null;
			}
			goto IL_0179;
			IL_0179:
			string value = (string)obj;
			list.Add(Reported($"Monitor {num + 1}", value));
			monitorCount = i.YearOfManufacture;
			int? weekOfManufacture = i.WeekOfManufacture;
			string text;
			if (monitorCount.HasValue)
			{
				int valueOrDefault2 = monitorCount.GetValueOrDefault();
				if (weekOfManufacture.HasValue)
				{
					int valueOrDefault3 = weekOfManufacture.GetValueOrDefault();
					if (valueOrDefault2 > 1990 && valueOrDefault3 > 0 && valueOrDefault3 <= 53)
					{
						text = $"week {valueOrDefault3} of {valueOrDefault2}";
						goto IL_0264;
					}
				}
				int num2 = valueOrDefault2;
				if (num2 > 1990)
				{
					text = num2.ToString(CultureInfo.InvariantCulture);
					goto IL_0264;
				}
			}
			text = null;
			goto IL_0264;
			IL_0264:
			string text2 = text;
			if (text2 != null)
			{
				list.Add(new HardwareValue($"Monitor {num + 1}: manufactured", text2, ValueSource.SystemReported));
			}
			if ((object)displayModeInfo != null)
			{
				list.Add(new HardwareValue($"Monitor {num + 1}: current mode", $"{displayModeInfo.Width} × {displayModeInfo.Height} @ {displayModeInfo.Hz} Hz", ValueSource.Measured));
			}
			weekOfManufacture = i.MaxAdvertisedHz;
			if (weekOfManufacture.HasValue)
			{
				int valueOrDefault4 = weekOfManufacture.GetValueOrDefault();
				list.Add(new HardwareValue($"Monitor {num + 1}: maximum advertised refresh rate", $"{valueOrDefault4} Hz", ValueSource.SystemReported));
			}
		}
		return new HardwareSection("Monitors", list);
	}

	private static HardwareSection BuildStorage(PlatformInfo p, HardwareDetails d)
	{
		List<HardwareValue> list = new List<HardwareValue>();
		if (d.Disks.Count == 0)
		{
			list.Add(Missing("Physical disks", "not read (WMI unavailable)"));
		}
		else
		{
			for (int i = 0; i < d.Disks.Count; i++)
			{
				DiskDriveInfo diskDriveInfo = d.Disks[i];
				List<string> list2 = new List<string>();
				long? sizeBytes = diskDriveInfo.SizeBytes;
				if (sizeBytes.HasValue)
				{
					long valueOrDefault = sizeBytes.GetValueOrDefault();
					if (valueOrDefault > 0)
					{
						list2.Add(ByteSize.Format(valueOrDefault));
					}
				}
				string text = string.Join(" ", new string[2] { diskDriveInfo.MediaKind, diskDriveInfo.BusKind }.Where((string x) => x != null));
				if (text.Length > 0)
				{
					list2.Add(text);
				}
				int? spindleRpm = diskDriveInfo.SpindleRpm;
				if (spindleRpm.HasValue)
				{
					int valueOrDefault2 = spindleRpm.GetValueOrDefault();
					list2.Add($"{valueOrDefault2} rpm");
				}
				string health = diskDriveInfo.Health;
				if (health != null)
				{
					list2.Add("health: " + health);
				}
				list.Add(new HardwareValue($"Disk {i + 1}: {diskDriveInfo.Model}", (list2.Count > 0) ? string.Join(" · ", list2) : "details unavailable", (list2.Count <= 0) ? ValueSource.Unavailable : ValueSource.SystemReported));
			}
		}
		foreach (DiskInfo disk in p.Disks)
		{
			list.Add(new HardwareValue("Drive " + disk.Name, $"{ByteSize.Format(disk.FreeBytes)} free of {ByteSize.Format(disk.TotalBytes)} ({disk.FileSystem})", ValueSource.SystemReported));
		}
		return new HardwareSection("Storage", list);
	}

	private static HardwareSection? BuildBattery(HardwareDetails d)
	{
		BatteryInfo battery = d.Battery;
		if ((object)battery == null)
		{
			return null;
		}
		List<HardwareValue> obj = new List<HardwareValue> { Reported("Name", battery.Name) };
		int? chargePercent = battery.ChargePercent;
		HardwareValue item;
		if (chargePercent.HasValue)
		{
			int valueOrDefault = chargePercent.GetValueOrDefault();
			item = new HardwareValue("Current charge", $"{valueOrDefault}%", ValueSource.SystemReported);
		}
		else
		{
			item = Missing("Current charge");
		}
		obj.Add(item);
		obj.Add(Reported("State", battery.Status));
		List<HardwareValue> list = obj;
		long? designCapacityMWh = battery.DesignCapacityMWh;
		if (designCapacityMWh.HasValue)
		{
			long valueOrDefault2 = designCapacityMWh.GetValueOrDefault();
			list.Add(new HardwareValue("Design capacity", $"{valueOrDefault2:N0} mWh", ValueSource.SystemReported));
		}
		designCapacityMWh = battery.FullChargeCapacityMWh;
		if (designCapacityMWh.HasValue)
		{
			long valueOrDefault3 = designCapacityMWh.GetValueOrDefault();
			list.Add(new HardwareValue("Current full charge capacity", $"{valueOrDefault3:N0} mWh", ValueSource.SystemReported));
		}
		double? healthPercent = battery.HealthPercent;
		HardwareValue item2;
		if (healthPercent.HasValue)
		{
			double valueOrDefault4 = healthPercent.GetValueOrDefault();
			item2 = new HardwareValue("Estimated health (wear)", $"{valueOrDefault4:F0}%", ValueSource.Measured);
		}
		else
		{
			item2 = Missing("Estimated health (wear)", "this battery does not report its capacities");
		}
		list.Add(item2);
		return new HardwareSection("Battery", list);
	}

	private static HardwareSection BuildOs(ILocalMachineRegistry lm, PlatformInfo p)
	{
		string text = ((p.OsBuild >= 22000) ? "11" : "10");
		string @string = lm.GetString("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "EditionID");
		long? number = lm.GetNumber("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "UBR");
		long? number2 = lm.GetNumber("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "InstallDate");
		HardwareValue[] obj = new HardwareValue[5]
		{
			new HardwareValue("Edition", string.IsNullOrWhiteSpace(@string) ? ("Windows " + text) : $"Windows {text} ({@string})", ValueSource.SystemReported),
			Reported("Version", lm.GetString("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "DisplayVersion")),
			null,
			null,
			null
		};
		object value;
		if (number.HasValue)
		{
			long valueOrDefault = number.GetValueOrDefault();
			value = $"{p.OsBuild}.{valueOrDefault}";
		}
		else
		{
			value = p.OsBuild.ToString(CultureInfo.InvariantCulture);
		}
		obj[2] = new HardwareValue("Build", (string)value, ValueSource.SystemReported);
		HardwareValue hardwareValue;
		if (number2.HasValue)
		{
			long valueOrDefault2 = number2.GetValueOrDefault();
			if (valueOrDefault2 > 0)
			{
				hardwareValue = new HardwareValue("Install date", DateTimeOffset.FromUnixTimeSeconds(valueOrDefault2).ToLocalTime().ToString("dd/MM/yyyy"), ValueSource.SystemReported);
				goto IL_019b;
			}
		}
		hardwareValue = Missing("Install date");
		goto IL_019b;
		IL_019b:
		obj[3] = hardwareValue;
		obj[4] = new HardwareValue("Uptime", HardwareInventoryReader.FormatUptime(p.Uptime), ValueSource.Measured);
		return new HardwareSection("Operating system", obj);
	}

	public static HardwareSection BuildLiveSensors(SensorSnapshot snapshot, MemorySnapshot? memory, bool isElevated, bool readerAvailable)
	{
		List<HardwareValue> list = new List<HardwareValue>();
		if ((object)memory != null)
		{
			list.Add(new HardwareValue("RAM usage", $"{ByteSize.Format(memory.UsedBytes)} of {ByteSize.Format(memory.TotalBytes)} ({memory.UsedPercent:F0}%)", ValueSource.Measured));
			long? commitUsedBytes = memory.CommitUsedBytes;
			if (commitUsedBytes.HasValue)
			{
				long valueOrDefault = commitUsedBytes.GetValueOrDefault();
				commitUsedBytes = memory.CommitLimitBytes;
				if (commitUsedBytes.HasValue)
				{
					long valueOrDefault2 = commitUsedBytes.GetValueOrDefault();
					list.Add(new HardwareValue("Committed memory", ByteSize.Format(valueOrDefault) + " of " + ByteSize.Format(valueOrDefault2), ValueSource.Measured));
				}
			}
		}
		Add(list, "CPU temperature (package)", snapshot.CpuTempC, "°C");
		Add(list, "CPU usage", snapshot.CpuLoadPercent, "%");
		Add(list, "Highest core frequency", snapshot.CpuMaxCoreClockMhz, "MHz");
		Add(list, "CPU package power", snapshot.CpuPackagePowerW, "W", "F1");
		for (int i = 0; i < snapshot.Gpus.Count; i++)
		{
			GpuSensorSnapshot gpuSensorSnapshot = snapshot.Gpus[i];
			string text = ((snapshot.Gpus.Count > 1) ? $"GPU {i + 1} — " : "GPU — ");
			Add(list, text + "temperatura", gpuSensorSnapshot.TempC, "°C");
			Add(list, text + "uso", gpuSensorSnapshot.LoadPercent, "%");
			Add(list, text + "frequency", gpuSensorSnapshot.CoreClockMhz, "MHz");
			double? memoryUsedMb = gpuSensorSnapshot.MemoryUsedMb;
			if (memoryUsedMb.HasValue)
			{
				double valueOrDefault3 = memoryUsedMb.GetValueOrDefault();
				string label = text + "video memory in use";
				memoryUsedMb = gpuSensorSnapshot.MemoryTotalMb;
				object value;
				if (memoryUsedMb.HasValue)
				{
					double valueOrDefault4 = memoryUsedMb.GetValueOrDefault();
					value = $"{valueOrDefault3:F0} MB of {valueOrDefault4:F0} MB";
				}
				else
				{
					value = $"{valueOrDefault3:F0} MB";
				}
				list.Add(new HardwareValue(label, (string)value, ValueSource.Measured));
			}
			Add(list, text + "consumo", gpuSensorSnapshot.PowerW, "W", "F1");
		}
		foreach (StorageSensorSnapshot item in snapshot.Storage)
		{
			list.Add(new HardwareValue("Temperature: " + item.Name, $"{item.TempC:F0} °C", ValueSource.Measured));
		}
		if (list.Count == 0 || (!isElevated && !snapshot.HasAnyTemperature))
		{
			list.Add(readerAvailable ? Missing("Temperatures and sensors", isElevated ? "the sensor driver opened, but no sensor answered (common in virtual machines)" : "reading sensors requires administrator rights. Use Settings > \"Restart as administrator\"") : Missing("Temperatures and sensors", "the sensor driver could not be loaded on this computer"));
		}
		return new HardwareSection("Live sensors", list);
	}

	private static void Add(List<HardwareValue> items, string label, double? value, string unit, string format = "F0")
	{
		if (value.HasValue)
		{
			items.Add(new HardwareValue(label, value.GetValueOrDefault().ToString(format, CultureInfo.CurrentCulture) + " " + unit, ValueSource.Measured));
		}
	}
}

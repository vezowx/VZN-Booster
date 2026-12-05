using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VznBooster.Core.Formatting;

namespace VznBooster.Core.Hardware;

public static class HardwareInventoryReader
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

	private static HardwareValue FromBool(string label, bool? v)
	{
		if (v.HasValue)
		{
			return new HardwareValue(label, v.Value ? "Yes" : "No", ValueSource.SystemReported);
		}
		return Missing(label);
	}

	public static HardwareInventory Read(ILocalMachineRegistry lm, PlatformInfo p)
	{
		ArgumentNullException.ThrowIfNull(lm, "lm");
		ArgumentNullException.ThrowIfNull(p, "p");
		List<HardwareSection> list = new List<HardwareSection>();
		long? number = lm.GetNumber("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "~MHz");
		HardwareValue[] obj = new HardwareValue[8]
		{
			Reported("Model", lm.GetString("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "ProcessorNameString")),
			Reported("Manufacturer", lm.GetString("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "VendorIdentifier")),
			null,
			null,
			null,
			null,
			null,
			null
		};
		HardwareValue hardwareValue;
		if (number.HasValue)
		{
			long valueOrDefault = number.GetValueOrDefault();
			hardwareValue = new HardwareValue("Base frequency", $"{valueOrDefault} MHz", ValueSource.SystemReported);
		}
		else
		{
			hardwareValue = Missing("Base frequency");
		}
		obj[2] = hardwareValue;
		obj[3] = new HardwareValue("Logical threads", p.LogicalProcessors.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported);
		obj[4] = Missing("Physical cores", "not read in this version");
		obj[5] = new HardwareValue("Architecture", "process " + p.ProcessArchitecture + ", system " + p.OsArchitecture, ValueSource.SystemReported);
		obj[6] = FromBool("Virtualization enabled in firmware", p.VirtualizationEnabled);
		obj[7] = FromBool("AVX2 instructions", p.Avx2);
		list.Add(new HardwareSection("Processor", obj));
		list.Add(new HardwareSection("Motherboard and firmware", new HardwareValue[7]
		{
			Reported("System manufacturer", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemManufacturer")),
			Reported("System model", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemProductName")),
			Reported("Motherboard manufacturer", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BaseBoardManufacturer")),
			Reported("Motherboard model", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BaseBoardProduct")),
			Reported("BIOS/UEFI manufacturer", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSVendor")),
			Reported("BIOS/UEFI version", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSVersion")),
			Reported("BIOS/UEFI date", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSReleaseDate"))
		}));
		HardwareValue[] array = new HardwareValue[3];
		long? totalMemoryBytes = p.TotalMemoryBytes;
		HardwareValue hardwareValue2;
		if (totalMemoryBytes.HasValue)
		{
			long valueOrDefault2 = totalMemoryBytes.GetValueOrDefault();
			hardwareValue2 = new HardwareValue("Capacity visible to Windows", ByteSize.Format(valueOrDefault2), ValueSource.SystemReported);
		}
		else
		{
			hardwareValue2 = Missing("Capacity visible to Windows");
		}
		array[0] = hardwareValue2;
		totalMemoryBytes = p.CommitLimitBytes;
		HardwareValue hardwareValue3;
		if (totalMemoryBytes.HasValue)
		{
			long valueOrDefault3 = totalMemoryBytes.GetValueOrDefault();
			hardwareValue3 = new HardwareValue("Commit limit", ByteSize.Format(valueOrDefault3), ValueSource.SystemReported);
		}
		else
		{
			hardwareValue3 = Missing("Commit limit");
		}
		array[1] = hardwareValue3;
		array[2] = Missing("Modules (count, speed, manufacturer)", "not read in this version");
		list.Add(new HardwareSection("Memory", array));
		List<HardwareSection> list2 = new List<HardwareSection>();
		foreach (string item in (from n in lm.GetSubKeyNames("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}")
			where n.Length == 4 && n.All(char.IsAsciiDigit)
			select n).OrderBy<string, string>((string n) => n, StringComparer.Ordinal))
		{
			string keyPath = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}\\" + item;
			string @string = lm.GetString(keyPath, "DriverDesc");
			if (string.IsNullOrWhiteSpace(@string))
			{
				continue;
			}
			long? num = lm.GetNumber(keyPath, "HardwareInformation.qwMemorySize") ?? lm.GetNumber(keyPath, "HardwareInformation.MemorySize");
			string title = $"Graphics card {list2.Count + 1}";
			HardwareValue[] obj2 = new HardwareValue[5]
			{
				Reported("Model", @string),
				Reported("Driver provider", lm.GetString(keyPath, "ProviderName")),
				Reported("Driver version", lm.GetString(keyPath, "DriverVersion")),
				null,
				null
			};
			HardwareValue hardwareValue4;
			if (num.HasValue)
			{
				long valueOrDefault4 = num.GetValueOrDefault();
				if (valueOrDefault4 > 0)
				{
					hardwareValue4 = new HardwareValue("Dedicated video memory", ByteSize.Format(valueOrDefault4), ValueSource.SystemReported);
					goto IL_0461;
				}
			}
			hardwareValue4 = Missing("Dedicated video memory");
			goto IL_0461;
			IL_0461:
			obj2[3] = hardwareValue4;
			obj2[4] = Missing("Usage, temperature and memory in use", "not read in this version");
			list2.Add(new HardwareSection(title, obj2));
		}
		if (list2.Count == 0)
		{
			list.Add(new HardwareSection("Graphics card", new HardwareValue[1] { Missing("Model") }));
		}
		else
		{
			list.AddRange(list2);
		}
		List<HardwareValue> list3 = p.Disks.Select((DiskInfo d) => new HardwareValue(d.Name, $"{d.FileSystem}, {ByteSize.Format(d.TotalBytes)} total, {ByteSize.Format(d.FreeBytes)} free", ValueSource.Measured)).ToList();
		if (list3.Count == 0)
		{
			list3.Add(Missing("Fixed drives"));
		}
		list3.Add(Missing("Type (SSD/HDD) and health (SMART)", "no reliable source in this version"));
		list.Add(new HardwareSection("Storage", list3));
		string text = ((p.OsBuild >= 22000) ? "11" : "10");
		string string2 = lm.GetString("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "EditionID");
		long? number2 = lm.GetNumber("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "UBR");
		long? number3 = lm.GetNumber("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "InstallDate");
		HardwareValue[] obj3 = new HardwareValue[6]
		{
			new HardwareValue("Edition", string.IsNullOrWhiteSpace(string2) ? ("Windows " + text) : $"Windows {text} ({string2})", ValueSource.SystemReported),
			Reported("Version", lm.GetString("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "DisplayVersion")),
			null,
			null,
			null,
			null
		};
		object value;
		if (number2.HasValue)
		{
			long valueOrDefault5 = number2.GetValueOrDefault();
			value = $"{p.OsBuild}.{valueOrDefault5}";
		}
		else
		{
			value = p.OsBuild.ToString(CultureInfo.InvariantCulture);
		}
		obj3[2] = new HardwareValue("Build", (string)value, ValueSource.SystemReported);
		HardwareValue hardwareValue5;
		if (number3.HasValue)
		{
			long valueOrDefault6 = number3.GetValueOrDefault();
			if (valueOrDefault6 > 0)
			{
				hardwareValue5 = new HardwareValue("Install date", DateTimeOffset.FromUnixTimeSeconds(valueOrDefault6).ToLocalTime().ToString("dd/MM/yyyy"), ValueSource.SystemReported);
				goto IL_06ef;
			}
		}
		hardwareValue5 = Missing("Install date");
		goto IL_06ef;
		IL_0805:
		object array2;
		HardwareValue hardwareValue6;
		((object[])array2)[1] = hardwareValue6;
		((object[])array2)[2] = Missing("Refresh rate and model", "not read in this version");
		list.Add(new HardwareSection("Monitors", (IReadOnlyList<HardwareValue>)array2));
		list.Add(new HardwareSection("Sensors", new HardwareValue[1] { Missing("CPU and GPU temperatures", "sensor reading is not implemented here. No estimate is used") }));
		return new HardwareInventory(list);
		IL_077a:
		HardwareValue hardwareValue7;
		((object[])array2)[0] = hardwareValue7;
		int? primaryWidth = p.PrimaryWidth;
		if (primaryWidth.HasValue)
		{
			int valueOrDefault7 = primaryWidth.GetValueOrDefault();
			if (valueOrDefault7 > 0)
			{
				primaryWidth = p.PrimaryHeight;
				if (primaryWidth.HasValue)
				{
					int valueOrDefault8 = primaryWidth.GetValueOrDefault();
					if (valueOrDefault8 > 0)
					{
						hardwareValue6 = new HardwareValue("Primary display resolution", $"{valueOrDefault7} × {valueOrDefault8}", ValueSource.SystemReported);
						goto IL_0805;
					}
				}
			}
		}
		hardwareValue6 = Missing("Primary display resolution");
		goto IL_0805;
		IL_06ef:
		obj3[3] = hardwareValue5;
		obj3[4] = new HardwareValue("Uptime", FormatUptime(p.Uptime), ValueSource.Measured);
		obj3[5] = Missing("Activation state", "not checked (no reliable query in this version)");
		list.Add(new HardwareSection("Operating system", obj3));
		array2 = new HardwareValue[3];
		primaryWidth = p.MonitorCount;
		if (primaryWidth.HasValue)
		{
			int valueOrDefault9 = primaryWidth.GetValueOrDefault();
			if (valueOrDefault9 > 0)
			{
				hardwareValue7 = new HardwareValue("Connected monitors", valueOrDefault9.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported);
				goto IL_077a;
			}
		}
		hardwareValue7 = Missing("Connected monitors");
		goto IL_077a;
	}

	public static string FormatUptime(TimeSpan t)
	{
		if (t.TotalDays >= 1.0)
		{
			return $"{(int)t.TotalDays} d {t.Hours} h {t.Minutes} min";
		}
		return $"{t.Hours} h {t.Minutes} min";
	}
}

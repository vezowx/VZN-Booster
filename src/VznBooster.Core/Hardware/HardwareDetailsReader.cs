using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VznBooster.Core.Hardware;

public static class HardwareDetailsReader
{
	public static HardwareDetails Read(IWmiQuery wmi)
	{
		ArgumentNullException.ThrowIfNull(wmi, "wmi");
		return new HardwareDetails(ReadCpus(wmi), ReadRamModules(wmi), ReadRamSlotsTotal(wmi), ReadGpus(wmi), ReadMonitors(wmi), ReadDisks(wmi), ReadBattery(wmi), ReadBaseboard(wmi));
	}

	private static IReadOnlyList<CpuDetails> ReadCpus(IWmiQuery wmi)
	{
		return wmi.Query("Win32_Processor").Select(delegate(WmiRow r)
		{
			string? @string = r.GetString("Name");
			string? string2 = r.GetString("Manufacturer");
			long? physicalCores = r.GetInt64("NumberOfCores");
			long? logicalThreads = r.GetInt64("NumberOfLogicalProcessors");
			long? nominalMhz = r.GetInt64("CurrentClockSpeed");
			long? maxMhz = r.GetInt64("MaxClockSpeed");
			string? string3 = r.GetString("SocketDesignation");
			long? @int = r.GetInt64("L2CacheSize");
			long? l2CacheBytes;
			if (@int.HasValue)
			{
				long valueOrDefault = @int.GetValueOrDefault();
				l2CacheBytes = valueOrDefault * 1024;
			}
			else
			{
				l2CacheBytes = null;
			}
			@int = r.GetInt64("L3CacheSize");
			long? l3CacheBytes;
			if (@int.HasValue)
			{
				long valueOrDefault2 = @int.GetValueOrDefault();
				l3CacheBytes = valueOrDefault2 * 1024;
			}
			else
			{
				l3CacheBytes = null;
			}
			return new CpuDetails(@string, string2, (int?)physicalCores, (int?)logicalThreads, (int?)nominalMhz, (int?)maxMhz, string3, l2CacheBytes, l3CacheBytes, r.GetString("Caption"));
		}).ToList();
	}

	private static IReadOnlyList<RamModuleInfo> ReadRamModules(IWmiQuery wmi)
	{
		return (from r in wmi.Query("Win32_PhysicalMemory")
			select new RamModuleInfo(r.GetString("DeviceLocator") ?? r.GetString("BankLabel") ?? "?", r.GetInt64("Capacity"), (int?)r.GetInt64("Speed"), (int?)r.GetInt64("ConfiguredClockSpeed"), MapMemoryType((int?)r.GetInt64("SMBIOSMemoryType")), r.GetString("Manufacturer"), r.GetString("PartNumber"), MapFormFactor((int?)r.GetInt64("FormFactor")))).OrderBy<RamModuleInfo, string>((RamModuleInfo m) => m.Slot, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static int? ReadRamSlotsTotal(IWmiQuery wmi)
	{
		return (from r in wmi.Query("Win32_PhysicalMemoryArray")
			select (int?)r.GetInt64("MemoryDevices") into n
			where n.HasValue && n.GetValueOrDefault() > 0
			select n).Cast<int?>().FirstOrDefault();
	}

	internal static string? MapMemoryType(int? code)
	{
		return code switch
		{
			20 => "DDR", 
			21 => "DDR2", 
			22 => "DDR2 FB-DIMM", 
			24 => "DDR3", 
			26 => "DDR4", 
			34 => "DDR5", 
			0 => null, 
			_ => null, 
		};
	}

	internal static string? MapFormFactor(int? code)
	{
		return code switch
		{
			8 => "DIMM", 
			12 => "SODIMM", 
			13 => "SRIMM", 
			_ => null, 
		};
	}

	private static IReadOnlyList<GpuDetails> ReadGpus(IWmiQuery wmi)
	{
		return (from r in wmi.Query("Win32_VideoController")
			select new GpuDetails(r.GetString("Name") ?? "Placa de vídeo", r.GetString("AdapterCompatibility"), r.GetString("DriverVersion"), FormatCimDate(r.GetString("DriverDate")), (int?)r.GetInt64("CurrentHorizontalResolution"), (int?)r.GetInt64("CurrentVerticalResolution"), (int?)r.GetInt64("CurrentRefreshRate"), r.GetString("PNPDeviceID"))).ToList();
	}

	private static IReadOnlyList<MonitorInfo> ReadMonitors(IWmiQuery wmi)
	{
		IReadOnlyList<WmiRow> source = wmi.Query("WmiMonitorID", "root\\wmi");
		IReadOnlyList<WmiRow> modes = wmi.Query("WmiMonitorListedSupportedSourceModes", "root\\wmi");
		return source.Select(delegate(WmiRow id)
		{
			string instanceName = id.GetString("InstanceName") ?? string.Empty;
			string key = MonitorKey(instanceName);
			int num = (from mode in modes.Where((WmiRow m) => MonitorKey(m.GetString("InstanceName") ?? string.Empty) == key).SelectMany((WmiRow m) => m.GetRows("MonitorSourceModes"))
				select (int?)mode.GetInt64("RefreshRate") into hz
				where hz.HasValue && hz.GetValueOrDefault() > 0
				select hz).Cast<int>().DefaultIfEmpty().Max();
			return new MonitorInfo(id.GetUInt16String("UserFriendlyName"), id.GetUInt16String("ManufacturerName"), id.GetUInt16String("ProductCodeID"), (int?)id.GetInt64("YearOfManufacture"), (int?)id.GetInt64("WeekOfManufacture"), key, (num > 0) ? new int?(num) : null);
		}).ToList();
	}

	internal static string MonitorKey(string instanceName)
	{
		int num = instanceName.LastIndexOf('_');
		return ((num > 0) ? instanceName.Substring(0, num) : instanceName).Trim();
	}

	private static IReadOnlyList<DiskDriveInfo> ReadDisks(IWmiQuery wmi)
	{
		List<DiskDriveInfo> list = wmi.Query("MSFT_PhysicalDisk", "root\\Microsoft\\Windows\\Storage").Where(delegate(WmiRow r)
		{
			int? num2 = (int?)r.GetInt64("MediaType");
			return !num2.HasValue || num2.GetValueOrDefault() != 7;
		}).Select(delegate(WmiRow r)
		{
			string? model = r.GetString("FriendlyName") ?? "Disco";
			long? @int = r.GetInt64("Size");
			string? mediaKind = MapMediaType((int?)r.GetInt64("MediaType"));
			string? busKind = MapBusType((int?)r.GetInt64("BusType"));
			string? health = MapHealth((int?)r.GetInt64("HealthStatus"));
			int? num = (int?)r.GetInt64("SpindleSpeed");
			int? spindleRpm;
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				if (valueOrDefault > 0 && valueOrDefault < 100000)
				{
					spindleRpm = valueOrDefault;
					goto IL_0111;
				}
			}
			spindleRpm = null;
			goto IL_0111;
			IL_0111:
			return new DiskDriveInfo(model, @int, mediaKind, busKind, health, spindleRpm);
		})
			.ToList();
		if (list.Count > 0)
		{
			return list;
		}
		return (from r in wmi.Query("Win32_DiskDrive")
			where !(r.GetString("InterfaceType") ?? "").Equals("USB", StringComparison.OrdinalIgnoreCase)
			select new DiskDriveInfo(r.GetString("Model") ?? "Disco", r.GetInt64("Size"), null, r.GetString("InterfaceType"), null, null)).ToList();
	}

	internal static string? MapMediaType(int? code)
	{
		return code switch
		{
			3 => "HDD", 
			4 => "SSD", 
			5 => "SCM (memória de armazenamento)", 
			_ => null, 
		};
	}

	internal static string? MapBusType(int? code)
	{
		return code switch
		{
			1 => "SCSI", 
			3 => "ATA", 
			7 => "USB", 
			11 => "SATA", 
			12 => "RAID", 
			14 => "SAS", 
			17 => "NVMe", 
			_ => null, 
		};
	}

	internal static string? MapHealth(int? code)
	{
		return code switch
		{
			0 => "Íntegro", 
			1 => "Alerta", 
			2 => "Com problemas", 
			5 => "Falha prevista", 
			_ => null, 
		};
	}

	private static BatteryInfo? ReadBattery(IWmiQuery wmi)
	{
		IReadOnlyList<WmiRow> readOnlyList = wmi.Query("Win32_Battery");
		if (readOnlyList.Count == 0)
		{
			return null;
		}
		WmiRow wmiRow = readOnlyList[0];
		WmiRow wmiRow2 = wmi.Query("BatteryStaticData", "root\\wmi").FirstOrDefault();
		WmiRow wmiRow3 = wmi.Query("BatteryFullChargedCapacity", "root\\wmi").FirstOrDefault();
		return new BatteryInfo(wmiRow.GetString("Name"), (int?)wmiRow.GetInt64("EstimatedChargeRemaining"), MapBatteryStatus((int?)wmiRow.GetInt64("BatteryStatus")), wmiRow2?.GetInt64("DesignedCapacity"), wmiRow3?.GetInt64("FullChargedCapacity"));
	}

	internal static string? MapBatteryStatus(int? code)
	{
		return code switch
		{
			1 => "Descarregando (na bateria)", 
			2 => "Conectado à tomada", 
			3 => "Totalmente carregada", 
			4 => "Baixa", 
			5 => "Crítica", 
			_ => null, 
		};
	}

	private static BaseboardInfo? ReadBaseboard(IWmiQuery wmi)
	{
		WmiRow wmiRow = wmi.Query("Win32_BaseBoard").FirstOrDefault();
		if ((object)wmiRow != null)
		{
			return new BaseboardInfo(wmiRow.GetString("Manufacturer"), wmiRow.GetString("Product"), wmiRow.GetString("Version"));
		}
		return null;
	}

	internal static string? FormatCimDate(string? cim)
	{
		if (string.IsNullOrWhiteSpace(cim) || cim.Length < 8)
		{
			return null;
		}
		if (!DateTime.TryParseExact(cim.Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
		{
			return null;
		}
		return result.ToString("dd/MM/yyyy", CultureInfo.CurrentCulture);
	}
}

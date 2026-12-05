using LibreHardwareMonitor.Hardware;

namespace VznBooster.Core.Hardware;

/// <summary>
/// Reads live sensors through LibreHardwareMonitor. Sensor names differ between vendors and drivers, so every
/// lookup has fallbacks and a missing sensor is reported as null, never as an estimate.
/// Calls are serialized: LibreHardwareMonitor is not thread-safe.
/// </summary>
public sealed class LibreHardwareMonitorSensorReader : ISensorReader
{
	private readonly object _gate = new();
	private Computer? _computer;

	public bool IsAvailable { get; }

	public LibreHardwareMonitorSensorReader()
	{
		try
		{
			_computer = new Computer
			{
				IsCpuEnabled = true,
				IsGpuEnabled = true,
				IsMemoryEnabled = true,
				IsStorageEnabled = true,
				IsMotherboardEnabled = true
			};
			_computer.Open();
			IsAvailable = true;
		}
		catch (Exception)
		{
			// The driver can fail to load (no admin rights, blocked driver, virtual machine). Sensors stay unavailable.
			_computer = null;
			IsAvailable = false;
		}
	}

	public SensorSnapshot Read()
	{
		lock (_gate)
		{
			if (_computer is null)
			{
				return SensorSnapshot.Empty;
			}
			try
			{
				return ReadCore(_computer);
			}
			catch (Exception)
			{
				// A sensor that disappears mid-read (driver reset, device removed) must not break monitoring.
				return SensorSnapshot.Empty;
			}
		}
	}

	private static SensorSnapshot ReadCore(Computer computer)
	{
		double? cpuTemp = null, cpuLoad = null, cpuPower = null, cpuMaxClock = null;
		double? memUsedGb = null, memLoad = null;
		var gpus = new List<GpuSensorSnapshot>();
		var storage = new List<StorageSensorSnapshot>();

		foreach (IHardware hw in computer.Hardware)
		{
			UpdateTree(hw);
			var sensors = FlattenSensors(hw).ToList();
			switch (hw.HardwareType)
			{
				case HardwareType.Cpu:
					// Intel: "CPU Package". AMD Zen: "Core (Tctl/Tdie)" or "CPU Package" depending on the version.
					cpuTemp = Find(sensors, SensorType.Temperature, "CPU Package")
						?? Find(sensors, SensorType.Temperature, "Core (Tctl/Tdie)")
						?? Max(sensors, SensorType.Temperature, "CPU Core")
						?? Max(sensors, SensorType.Temperature, "Core");
					cpuLoad = Find(sensors, SensorType.Load, "CPU Total");
					cpuPower = Find(sensors, SensorType.Power, "CPU Package") ?? Find(sensors, SensorType.Power, "Package");
					cpuMaxClock = Max(sensors, SensorType.Clock, "CPU Core") ?? Max(sensors, SensorType.Clock, "Core");
					break;

				case HardwareType.GpuNvidia:
				case HardwareType.GpuAmd:
				case HardwareType.GpuIntel:
				{
					double? used = FindData(sensors, "GPU Memory Used") ?? FindData(sensors, "D3D Dedicated Memory Used");
					double? total = FindData(sensors, "GPU Memory Total");
					if (total is null && used is not null && FindData(sensors, "GPU Memory Free") is { } free)
					{
						total = used + free;
					}
					gpus.Add(new GpuSensorSnapshot(
						hw.Name,
						Find(sensors, SensorType.Temperature, "GPU Core") ?? Max(sensors, SensorType.Temperature, "GPU"),
						Find(sensors, SensorType.Load, "GPU Core") ?? Find(sensors, SensorType.Load, "D3D 3D"),
						Find(sensors, SensorType.Clock, "GPU Core"),
						used,
						total,
						Find(sensors, SensorType.Power, "GPU Package") ?? Find(sensors, SensorType.Power, "GPU Power")));
					break;
				}

				case HardwareType.Memory:
					memUsedGb = FindData(sensors, "Memory Used");
					memLoad = Find(sensors, SensorType.Load, "Memory");
					break;

				case HardwareType.Storage:
					if (Find(sensors, SensorType.Temperature, "Temperature") is { } temp)
					{
						storage.Add(new StorageSensorSnapshot(hw.Name, temp));
					}
					break;
			}
		}
		return new SensorSnapshot(cpuTemp, cpuLoad, cpuPower, cpuMaxClock, memUsedGb, memLoad, gpus, storage);
	}

	private static void UpdateTree(IHardware hw)
	{
		hw.Update();
		foreach (IHardware sub in hw.SubHardware)
		{
			UpdateTree(sub);
		}
	}

	private static IEnumerable<ISensor> FlattenSensors(IHardware hw)
	{
		foreach (ISensor sensor in hw.Sensors)
		{
			yield return sensor;
		}
		foreach (IHardware sub in hw.SubHardware)
		{
			foreach (ISensor sensor in FlattenSensors(sub))
			{
				yield return sensor;
			}
		}
	}

	private static double? Valid(float? value) =>
		value is { } v && float.IsFinite(v) && v > float.MinValue ? v : null;

	private static double? Find(List<ISensor> sensors, SensorType type, string name)
	{
		foreach (ISensor s in sensors)
		{
			if (s.SensorType == type && s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				return Valid(s.Value);
			}
		}
		return null;
	}

	private static double? FindData(List<ISensor> sensors, string name) =>
		Find(sensors, SensorType.Data, name) ?? Find(sensors, SensorType.SmallData, name);

	private static double? Max(List<ISensor> sensors, SensorType type, string namePrefix)
	{
		double? max = null;
		foreach (ISensor s in sensors)
		{
			if (s.SensorType == type && s.Name.StartsWith(namePrefix, StringComparison.OrdinalIgnoreCase)
				&& Valid(s.Value) is { } v && v > 0 && (max is null || v > max))
			{
				max = v;
			}
		}
		return max;
	}

	public void Dispose()
	{
		lock (_gate)
		{
			try
			{
				_computer?.Close();
			}
			catch (Exception)
			{
				// Closing a driver that already failed must not crash shutdown.
			}
			_computer = null;
		}
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using LibreHardwareMonitor.Hardware;

namespace VznBooster.Core.Hardware;

public sealed class LibreHardwareMonitorSensorReader : ISensorReader, IDisposable
{
	[CompilerGenerated]
	private sealed class _003CFlattenSensors_003Ed__7 : IEnumerable<ISensor>, IEnumerable, IEnumerator<ISensor>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private ISensor _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private IHardware hw;

		public IHardware _003C_003E3__hw;

		private ISensor[] _003C_003E7__wrap1;

		private int _003C_003E7__wrap2;

		private IHardware[] _003C_003E7__wrap3;

		private int _003C_003E7__wrap4;

		ISensor IEnumerator<ISensor>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CFlattenSensors_003Ed__7(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			_003C_003E7__wrap1 = null;
			_003C_003E7__wrap3 = null;
			_003C_003E1__state = -2;
		}

		private bool MoveNext()
		{
			switch (_003C_003E1__state)
			{
			default:
				return false;
			case 0:
				_003C_003E1__state = -1;
				_003C_003E7__wrap1 = hw.Sensors;
				_003C_003E7__wrap2 = 0;
				goto IL_006f;
			case 1:
				_003C_003E1__state = -1;
				_003C_003E7__wrap2++;
				goto IL_006f;
			case 2:
				{
					_003C_003E1__state = -1;
					_003C_003E7__wrap4++;
					goto IL_00ff;
				}
				IL_006f:
				if (_003C_003E7__wrap2 < _003C_003E7__wrap1.Length)
				{
					ISensor sensor = _003C_003E7__wrap1[_003C_003E7__wrap2];
					_003C_003E2__current = sensor;
					_003C_003E1__state = 1;
					return true;
				}
				_003C_003E7__wrap1 = null;
				_003C_003E7__wrap3 = hw.SubHardware;
				_003C_003E7__wrap2 = 0;
				goto IL_0124;
				IL_0124:
				if (_003C_003E7__wrap2 < _003C_003E7__wrap3.Length)
				{
					IHardware hardware = _003C_003E7__wrap3[_003C_003E7__wrap2];
					hardware.Update();
					_003C_003E7__wrap1 = hardware.Sensors;
					_003C_003E7__wrap4 = 0;
					goto IL_00ff;
				}
				_003C_003E7__wrap3 = null;
				return false;
				IL_00ff:
				if (_003C_003E7__wrap4 < _003C_003E7__wrap1.Length)
				{
					ISensor sensor2 = _003C_003E7__wrap1[_003C_003E7__wrap4];
					_003C_003E2__current = sensor2;
					_003C_003E1__state = 2;
					return true;
				}
				_003C_003E7__wrap1 = null;
				_003C_003E7__wrap2++;
				goto IL_0124;
			}
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		IEnumerator<ISensor> IEnumerable<ISensor>.GetEnumerator()
		{
			_003CFlattenSensors_003Ed__7 _003CFlattenSensors_003Ed__;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				_003CFlattenSensors_003Ed__ = this;
			}
			else
			{
				_003CFlattenSensors_003Ed__ = new _003CFlattenSensors_003Ed__7(0);
			}
			_003CFlattenSensors_003Ed__.hw = _003C_003E3__hw;
			return _003CFlattenSensors_003Ed__;
		}

		[DebuggerHidden]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable<ISensor>)this).GetEnumerator();
		}
	}

	private readonly Computer? _computer;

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
			_computer = null;
			IsAvailable = false;
		}
	}

	public SensorSnapshot Read()
	{
		if (_computer == null)
		{
			return SensorSnapshot.Empty;
		}
		try
		{
			return ReadCore(_computer);
		}
		catch (Exception)
		{
			return SensorSnapshot.Empty;
		}
	}

	private static SensorSnapshot ReadCore(Computer computer)
	{
		double? cpuTempC = null;
		double? cpuLoadPercent = null;
		double? cpuPackagePowerW = null;
		double? cpuMaxCoreClockMhz = null;
		double? memoryUsedGb = null;
		double? memoryLoadPercent = null;
		List<GpuSensorSnapshot> list = new List<GpuSensorSnapshot>();
		List<StorageSensorSnapshot> list2 = new List<StorageSensorSnapshot>();
		foreach (IHardware item in computer.Hardware)
		{
			item.Update();
			List<ISensor> list3 = FlattenSensors(item).ToList();
			string name;
			double? tempC2;
			double? loadPercent;
			double? coreClockMhz;
			double? memoryUsedMb;
			double? memoryTotalMb;
			switch (item.HardwareType)
			{
			case HardwareType.Cpu:
				cpuTempC = FindTemp(list3, "CPU Package") ?? FindTemp(list3, "Core (Tctl/Tdie)") ?? MaxTemp(list3, "CPU Core");
				cpuLoadPercent = FindLoad(list3, "CPU Total");
				cpuPackagePowerW = FindPower(list3, "CPU Package") ?? FindPower(list3, "Package");
				cpuMaxCoreClockMhz = (from v in list3.Where((ISensor s) => s.SensorType == SensorType.Clock && s.Name.StartsWith("CPU Core", StringComparison.OrdinalIgnoreCase)).Select((Func<ISensor, double?>)((ISensor s) => s.Value))
					where v.HasValue && v.GetValueOrDefault() > 0.0
					select v).DefaultIfEmpty().Max();
				break;
			case HardwareType.GpuNvidia:
			case HardwareType.GpuAmd:
			case HardwareType.GpuIntel:
			{
				double? num = FindData(list3, "GPU Memory Used");
				double? num2 = FindData(list3, "GPU Memory Free");
				name = item.Name;
				tempC2 = FindTemp(list3, "GPU Core") ?? MaxTemp(list3, "GPU");
				loadPercent = FindLoad(list3, "GPU Core");
				coreClockMhz = FindClock(list3, "GPU Core");
				memoryUsedMb = num;
				if (num.HasValue)
				{
					double valueOrDefault = num.GetValueOrDefault();
					if (num2.HasValue)
					{
						double valueOrDefault2 = num2.GetValueOrDefault();
						memoryTotalMb = valueOrDefault + valueOrDefault2;
						goto IL_0235;
					}
				}
				memoryTotalMb = null;
				goto IL_0235;
			}
			case HardwareType.Memory:
				memoryUsedGb = FindData(list3, "Memory Used");
				memoryLoadPercent = FindLoad(list3, "Memory");
				break;
			case HardwareType.Storage:
				{
					double? tempC = FindTemp(list3, "Temperature");
					if (tempC.HasValue)
					{
						list2.Add(new StorageSensorSnapshot(item.Name, tempC));
					}
					break;
				}
				IL_0235:
				list.Add(new GpuSensorSnapshot(name, tempC2, loadPercent, coreClockMhz, memoryUsedMb, memoryTotalMb, FindPower(list3, "GPU Package") ?? FindPower(list3, "GPU Power")));
				break;
			}
		}
		return new SensorSnapshot(cpuTempC, cpuLoadPercent, cpuPackagePowerW, cpuMaxCoreClockMhz, memoryUsedGb, memoryLoadPercent, list, list2);
	}

	[IteratorStateMachine(typeof(_003CFlattenSensors_003Ed__7))]
	private static IEnumerable<ISensor> FlattenSensors(IHardware hw)
	{
		//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
		return new _003CFlattenSensors_003Ed__7(-2)
		{
			_003C_003E3__hw = hw
		};
	}

	private static double? Sensor(IEnumerable<ISensor> sensors, SensorType type, string name)
	{
		string name2 = name;
		float? num = sensors.FirstOrDefault((ISensor s) => s.SensorType == type && s.Name.Equals(name2, StringComparison.OrdinalIgnoreCase))?.Value;
		if (num.HasValue)
		{
			float valueOrDefault = num.GetValueOrDefault();
			if (valueOrDefault > float.MinValue)
			{
				return valueOrDefault;
			}
		}
		return null;
	}

	private static double? FindTemp(IEnumerable<ISensor> s, string name)
	{
		return Sensor(s, SensorType.Temperature, name);
	}

	private static double? FindLoad(IEnumerable<ISensor> s, string name)
	{
		return Sensor(s, SensorType.Load, name);
	}

	private static double? FindPower(IEnumerable<ISensor> s, string name)
	{
		return Sensor(s, SensorType.Power, name);
	}

	private static double? FindClock(IEnumerable<ISensor> s, string name)
	{
		return Sensor(s, SensorType.Clock, name);
	}

	private static double? FindData(IEnumerable<ISensor> s, string name)
	{
		return Sensor(s, SensorType.Data, name) ?? Sensor(s, SensorType.SmallData, name);
	}

	private static double? MaxTemp(IEnumerable<ISensor> sensors, string namePrefix)
	{
		string namePrefix2 = namePrefix;
		return (from v in sensors.Where((ISensor s) => s.SensorType == SensorType.Temperature && s.Name.StartsWith(namePrefix2, StringComparison.OrdinalIgnoreCase)).Select((Func<ISensor, double?>)((ISensor s) => s.Value))
			where v.HasValue && v.GetValueOrDefault() > 0.0
			select v).DefaultIfEmpty().Max();
	}

	public void Dispose()
	{
		_computer?.Close();
	}
}

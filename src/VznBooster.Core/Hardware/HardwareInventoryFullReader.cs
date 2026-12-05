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
	[CompilerGenerated]
	private sealed class _003CBuildGpus_003Ed__10 : IEnumerable<HardwareSection>, IEnumerable, IEnumerator<HardwareSection>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private HardwareSection _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private ILocalMachineRegistry lm;

		public ILocalMachineRegistry _003C_003E3__lm;

		private HardwareDetails d;

		public HardwareDetails _003C_003E3__d;

		private Dictionary<string, long> _003CvramByName_003E5__2;

		private int _003Cindex_003E5__3;

		private IEnumerator<GpuDetails> _003C_003E7__wrap3;

		HardwareSection IEnumerator<HardwareSection>.Current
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
		public _003CBuildGpus_003Ed__10(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if (num == -3 || num == 1)
			{
				try
				{
				}
				finally
				{
					_003C_003Em__Finally1();
				}
			}
			_003CvramByName_003E5__2 = null;
			_003C_003E7__wrap3 = null;
			_003C_003E1__state = -2;
		}

		private bool MoveNext()
		{
			try
			{
				switch (_003C_003E1__state)
				{
				default:
					return false;
				case 0:
					_003C_003E1__state = -1;
					_003CvramByName_003E5__2 = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
					foreach (string item in from n in lm.GetSubKeyNames("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}")
						where n.Length == 4 && n.All(char.IsAsciiDigit)
						select n)
					{
						string keyPath = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}\\" + item;
						string @string = lm.GetString(keyPath, "DriverDesc");
						long? num = lm.GetNumber(keyPath, "HardwareInformation.qwMemorySize") ?? lm.GetNumber(keyPath, "HardwareInformation.MemorySize");
						if (!string.IsNullOrWhiteSpace(@string) && num.HasValue && num.GetValueOrDefault() > 0)
						{
							_003CvramByName_003E5__2[@string] = num.Value;
						}
					}
					_003Cindex_003E5__3 = 0;
					_003C_003E7__wrap3 = d.Gpus.GetEnumerator();
					_003C_003E1__state = -3;
					goto IL_0361;
				case 1:
					_003C_003E1__state = -3;
					goto IL_0361;
				case 2:
					{
						_003C_003E1__state = -1;
						break;
					}
					IL_0361:
					if (_003C_003E7__wrap3.MoveNext())
					{
						GpuDetails current2 = _003C_003E7__wrap3.Current;
						_003Cindex_003E5__3++;
						string title = ((d.Gpus.Count > 1) ? $"Placa de vídeo {_003Cindex_003E5__3}" : "Placa de vídeo");
						long value;
						List<HardwareValue> list = new List<HardwareValue>
						{
							Reported("Modelo", current2.Name),
							Reported("Fabricante", current2.Vendor),
							Reported("Versão do driver", current2.DriverVersion),
							Reported("Data do driver", current2.DriverDate),
							_003CvramByName_003E5__2.TryGetValue(current2.Name, out value) ? new HardwareValue("Memória de vídeo dedicada", ByteSize.Format(value), ValueSource.SystemReported) : Missing("Memória de vídeo dedicada")
						};
						int? currentWidth = current2.CurrentWidth;
						if (currentWidth.HasValue && currentWidth.GetValueOrDefault() > 0)
						{
							currentWidth = current2.CurrentHeight;
							if (currentWidth.HasValue && currentWidth.GetValueOrDefault() > 0)
							{
								currentWidth = current2.CurrentHz;
								string value2 = ((currentWidth.HasValue && currentWidth.GetValueOrDefault() > 0) ? $" @ {current2.CurrentHz} Hz" : string.Empty);
								list.Add(new HardwareValue("Modo de vídeo atual", $"{current2.CurrentWidth} × {current2.CurrentHeight}{value2}", ValueSource.SystemReported));
							}
						}
						_003C_003E2__current = new HardwareSection(title, list);
						_003C_003E1__state = 1;
						return true;
					}
					_003C_003Em__Finally1();
					_003C_003E7__wrap3 = null;
					if (_003Cindex_003E5__3 == 0)
					{
						_003C_003E2__current = new HardwareSection("Placa de vídeo", new HardwareValue[1] { Missing("Modelo", "nenhuma placa de vídeo encontrada pelo WMI") });
						_003C_003E1__state = 2;
						return true;
					}
					break;
				}
				return false;
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			if (_003C_003E7__wrap3 != null)
			{
				_003C_003E7__wrap3.Dispose();
			}
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		IEnumerator<HardwareSection> IEnumerable<HardwareSection>.GetEnumerator()
		{
			_003CBuildGpus_003Ed__10 _003CBuildGpus_003Ed__;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				_003CBuildGpus_003Ed__ = this;
			}
			else
			{
				_003CBuildGpus_003Ed__ = new _003CBuildGpus_003Ed__10(0);
			}
			_003CBuildGpus_003Ed__.lm = _003C_003E3__lm;
			_003CBuildGpus_003Ed__.d = _003C_003E3__d;
			return _003CBuildGpus_003Ed__;
		}

		[DebuggerHidden]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable<HardwareSection>)this).GetEnumerator();
		}
	}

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

	private static HardwareValue Missing(string label, string reason = "indisponível")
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
			Reported("Modelo", cpuDetails?.Name ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "ProcessorNameString")),
			Reported("Fabricante", cpuDetails?.Vendor ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0", "VendorIdentifier")),
			Reported("Soquete", cpuDetails?.Socket)
		};
		list.Add((valueOrDefault > 0) ? new HardwareValue("Núcleos físicos", valueOrDefault.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported) : Missing("Núcleos físicos"));
		list.Add(new HardwareValue("Threads lógicos", ((valueOrDefault2 > 0) ? valueOrDefault2 : p.LogicalProcessors).ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported));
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
		list.Add(Reported("Frequência máxima", (string?)value));
		list.Add(Reported("Cache L2", (num.HasValue && num.GetValueOrDefault() > 0) ? ByteSize.Format(num.Value) : null));
		list.Add(Reported("Cache L3", (num2.HasValue && num2.GetValueOrDefault() > 0) ? ByteSize.Format(num2.Value) : null));
		if (d.Cpus.Count > 1)
		{
			list.Add(new HardwareValue("Processadores instalados", d.Cpus.Count.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported));
		}
		list.Add(new HardwareValue("Arquitetura", "processo " + p.ProcessArchitecture + ", sistema " + p.OsArchitecture, ValueSource.SystemReported));
		bool? virtualizationEnabled = p.VirtualizationEnabled;
		HardwareValue item;
		if (virtualizationEnabled.HasValue)
		{
			bool valueOrDefault4 = virtualizationEnabled.GetValueOrDefault();
			item = new HardwareValue("Virtualização habilitada no firmware", valueOrDefault4 ? "Sim" : "Não", ValueSource.SystemReported);
		}
		else
		{
			item = Missing("Virtualização habilitada no firmware");
		}
		list.Add(item);
		virtualizationEnabled = p.Avx2;
		HardwareValue item2;
		if (virtualizationEnabled.HasValue)
		{
			bool valueOrDefault5 = virtualizationEnabled.GetValueOrDefault();
			item2 = new HardwareValue("Instruções AVX2", valueOrDefault5 ? "Sim" : "Não", ValueSource.SystemReported);
		}
		else
		{
			item2 = Missing("Instruções AVX2");
		}
		list.Add(item2);
		return new HardwareSection("Processador", list);
	}

	private static HardwareSection BuildMainboard(ILocalMachineRegistry lm, HardwareDetails d)
	{
		return new HardwareSection("Placa-mãe e firmware", new HardwareValue[8]
		{
			Reported("Fabricante do sistema", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemManufacturer")),
			Reported("Modelo do sistema", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "SystemProductName")),
			Reported("Fabricante da placa-mãe", d.Baseboard?.Manufacturer ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BaseBoardManufacturer")),
			Reported("Modelo da placa-mãe", d.Baseboard?.Product ?? lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BaseBoardProduct")),
			Reported("Versão da placa-mãe", d.Baseboard?.Version),
			Reported("Fabricante do BIOS/UEFI", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSVendor")),
			Reported("Versão do BIOS/UEFI", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSVersion")),
			Reported("Data do BIOS/UEFI", lm.GetString("HARDWARE\\DESCRIPTION\\System\\BIOS", "BIOSReleaseDate"))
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
				item = new HardwareValue("Memória física instalada", ByteSize.Format(valueOrDefault2), ValueSource.SystemReported);
			}
			else
			{
				item = Missing("Memória física instalada");
			}
		}
		else
		{
			item = new HardwareValue("Memória física instalada", ByteSize.Format(valueOrDefault), ValueSource.SystemReported);
		}
		list.Add(item);
		int? ramSlotsTotal = d.RamSlotsTotal;
		if (ramSlotsTotal.HasValue)
		{
			int valueOrDefault3 = ramSlotsTotal.GetValueOrDefault();
			list.Add(new HardwareValue("Slots da placa-mãe", $"{d.RamModules.Count} de {valueOrDefault3} em uso", ValueSource.SystemReported));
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
			list.Add(new HardwareValue("Velocidade nominal", string.Join(" / ", list3.Select((int? s) => $"{s} MT/s")), ValueSource.SystemReported));
		}
		if (list2.Count > 0)
		{
			list.Add(new HardwareValue("Velocidade em uso", string.Join(" / ", list2.Select((int? s) => $"{s} MT/s")), ValueSource.SystemReported));
		}
		if (d.RamModules.Count == 0)
		{
			list.Add(Missing("Módulos", "não lidos (WMI indisponível)"));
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
				list.Add(new HardwareValue($"Módulo {i + 1} ({ramModuleInfo.Slot})", (list4.Count > 0) ? string.Join(" · ", list4) : "detalhes indisponíveis", (list4.Count <= 0) ? ValueSource.Unavailable : ValueSource.SystemReported));
			}
		}
		totalMemoryBytes = p.CommitLimitBytes;
		if (totalMemoryBytes.HasValue)
		{
			long valueOrDefault6 = totalMemoryBytes.GetValueOrDefault();
			list.Add(new HardwareValue("Limite de memória comprometida", ByteSize.Format(valueOrDefault6), ValueSource.SystemReported));
		}
		return new HardwareSection("Memória RAM", list);
	}

	[IteratorStateMachine(typeof(_003CBuildGpus_003Ed__10))]
	private static IEnumerable<HardwareSection> BuildGpus(ILocalMachineRegistry lm, HardwareDetails d)
	{
		//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
		return new _003CBuildGpus_003Ed__10(-2)
		{
			_003C_003E3__lm = lm,
			_003C_003E3__d = d
		};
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
				item = new HardwareValue("Monitores conectados", valueOrDefault.ToString(CultureInfo.CurrentCulture), ValueSource.SystemReported);
				goto IL_004b;
			}
		}
		item = Missing("Monitores conectados");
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
					list.Add(new HardwareValue("Resolução do monitor principal", $"{p.PrimaryWidth} × {p.PrimaryHeight}", ValueSource.SystemReported));
				}
			}
			list.Add(Missing("Modelo e frequência dos monitores", "não lidos (WMI indisponível)"));
			return new HardwareSection("Monitores", list);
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
						text = $"semana {valueOrDefault3} de {valueOrDefault2}";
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
				list.Add(new HardwareValue($"Monitor {num + 1} — fabricação", text2, ValueSource.SystemReported));
			}
			if ((object)displayModeInfo != null)
			{
				list.Add(new HardwareValue($"Monitor {num + 1} — modo atual", $"{displayModeInfo.Width} × {displayModeInfo.Height} @ {displayModeInfo.Hz} Hz", ValueSource.Measured));
			}
			weekOfManufacture = i.MaxAdvertisedHz;
			if (weekOfManufacture.HasValue)
			{
				int valueOrDefault4 = weekOfManufacture.GetValueOrDefault();
				list.Add(new HardwareValue($"Monitor {num + 1} — frequência máxima anunciada", $"{valueOrDefault4} Hz", ValueSource.SystemReported));
			}
		}
		return new HardwareSection("Monitores", list);
	}

	private static HardwareSection BuildStorage(PlatformInfo p, HardwareDetails d)
	{
		List<HardwareValue> list = new List<HardwareValue>();
		if (d.Disks.Count == 0)
		{
			list.Add(Missing("Discos físicos", "não lidos (WMI indisponível)"));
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
					list2.Add("saúde: " + health);
				}
				list.Add(new HardwareValue($"Disco {i + 1} — {diskDriveInfo.Model}", (list2.Count > 0) ? string.Join(" · ", list2) : "detalhes indisponíveis", (list2.Count <= 0) ? ValueSource.Unavailable : ValueSource.SystemReported));
			}
		}
		foreach (DiskInfo disk in p.Disks)
		{
			list.Add(new HardwareValue("Unidade " + disk.Name, $"{ByteSize.Format(disk.FreeBytes)} livres de {ByteSize.Format(disk.TotalBytes)} ({disk.FileSystem})", ValueSource.SystemReported));
		}
		return new HardwareSection("Armazenamento", list);
	}

	private static HardwareSection? BuildBattery(HardwareDetails d)
	{
		BatteryInfo battery = d.Battery;
		if ((object)battery == null)
		{
			return null;
		}
		List<HardwareValue> obj = new List<HardwareValue> { Reported("Nome", battery.Name) };
		int? chargePercent = battery.ChargePercent;
		HardwareValue item;
		if (chargePercent.HasValue)
		{
			int valueOrDefault = chargePercent.GetValueOrDefault();
			item = new HardwareValue("Carga atual", $"{valueOrDefault}%", ValueSource.SystemReported);
		}
		else
		{
			item = Missing("Carga atual");
		}
		obj.Add(item);
		obj.Add(Reported("Estado", battery.Status));
		List<HardwareValue> list = obj;
		long? designCapacityMWh = battery.DesignCapacityMWh;
		if (designCapacityMWh.HasValue)
		{
			long valueOrDefault2 = designCapacityMWh.GetValueOrDefault();
			list.Add(new HardwareValue("Capacidade projetada", $"{valueOrDefault2:N0} mWh", ValueSource.SystemReported));
		}
		designCapacityMWh = battery.FullChargeCapacityMWh;
		if (designCapacityMWh.HasValue)
		{
			long valueOrDefault3 = designCapacityMWh.GetValueOrDefault();
			list.Add(new HardwareValue("Capacidade plena atual", $"{valueOrDefault3:N0} mWh", ValueSource.SystemReported));
		}
		double? healthPercent = battery.HealthPercent;
		HardwareValue item2;
		if (healthPercent.HasValue)
		{
			double valueOrDefault4 = healthPercent.GetValueOrDefault();
			item2 = new HardwareValue("Saúde estimada (desgaste)", $"{valueOrDefault4:F0}%", ValueSource.Measured);
		}
		else
		{
			item2 = Missing("Saúde estimada (desgaste)", "capacidades não informadas por esta bateria");
		}
		list.Add(item2);
		return new HardwareSection("Bateria", list);
	}

	private static HardwareSection BuildOs(ILocalMachineRegistry lm, PlatformInfo p)
	{
		string text = ((p.OsBuild >= 22000) ? "11" : "10");
		string @string = lm.GetString("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "EditionID");
		long? number = lm.GetNumber("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "UBR");
		long? number2 = lm.GetNumber("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "InstallDate");
		HardwareValue[] obj = new HardwareValue[5]
		{
			new HardwareValue("Edição", string.IsNullOrWhiteSpace(@string) ? ("Windows " + text) : $"Windows {text} ({@string})", ValueSource.SystemReported),
			Reported("Versão", lm.GetString("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion", "DisplayVersion")),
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
				hardwareValue = new HardwareValue("Data de instalação", DateTimeOffset.FromUnixTimeSeconds(valueOrDefault2).ToLocalTime().ToString("dd/MM/yyyy"), ValueSource.SystemReported);
				goto IL_019b;
			}
		}
		hardwareValue = Missing("Data de instalação");
		goto IL_019b;
		IL_019b:
		obj[3] = hardwareValue;
		obj[4] = new HardwareValue("Tempo de atividade", HardwareInventoryReader.FormatUptime(p.Uptime), ValueSource.Measured);
		return new HardwareSection("Sistema operacional", obj);
	}

	public static HardwareSection BuildLiveSensors(SensorSnapshot snapshot, MemorySnapshot? memory, bool isElevated, bool readerAvailable)
	{
		List<HardwareValue> list = new List<HardwareValue>();
		if ((object)memory != null)
		{
			list.Add(new HardwareValue("Uso de memória RAM", $"{ByteSize.Format(memory.UsedBytes)} de {ByteSize.Format(memory.TotalBytes)} ({memory.UsedPercent:F0}%)", ValueSource.Measured));
			long? commitUsedBytes = memory.CommitUsedBytes;
			if (commitUsedBytes.HasValue)
			{
				long valueOrDefault = commitUsedBytes.GetValueOrDefault();
				commitUsedBytes = memory.CommitLimitBytes;
				if (commitUsedBytes.HasValue)
				{
					long valueOrDefault2 = commitUsedBytes.GetValueOrDefault();
					list.Add(new HardwareValue("Memória comprometida", ByteSize.Format(valueOrDefault) + " de " + ByteSize.Format(valueOrDefault2), ValueSource.Measured));
				}
			}
		}
		Add(list, "Temperatura da CPU (pacote)", snapshot.CpuTempC, "°C");
		Add(list, "Uso da CPU", snapshot.CpuLoadPercent, "%");
		Add(list, "Frequência máxima dos núcleos", snapshot.CpuMaxCoreClockMhz, "MHz");
		Add(list, "Consumo do pacote da CPU", snapshot.CpuPackagePowerW, "W", "F1");
		for (int i = 0; i < snapshot.Gpus.Count; i++)
		{
			GpuSensorSnapshot gpuSensorSnapshot = snapshot.Gpus[i];
			string text = ((snapshot.Gpus.Count > 1) ? $"GPU {i + 1} — " : "GPU — ");
			Add(list, text + "temperatura", gpuSensorSnapshot.TempC, "°C");
			Add(list, text + "uso", gpuSensorSnapshot.LoadPercent, "%");
			Add(list, text + "frequência", gpuSensorSnapshot.CoreClockMhz, "MHz");
			double? memoryUsedMb = gpuSensorSnapshot.MemoryUsedMb;
			if (memoryUsedMb.HasValue)
			{
				double valueOrDefault3 = memoryUsedMb.GetValueOrDefault();
				string label = text + "memória de vídeo em uso";
				memoryUsedMb = gpuSensorSnapshot.MemoryTotalMb;
				object value;
				if (memoryUsedMb.HasValue)
				{
					double valueOrDefault4 = memoryUsedMb.GetValueOrDefault();
					value = $"{valueOrDefault3:F0} MB de {valueOrDefault4:F0} MB";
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
			list.Add(new HardwareValue("Temperatura — " + item.Name, $"{item.TempC:F0} °C", ValueSource.Measured));
		}
		if (list.Count == 0 || (!isElevated && !snapshot.HasAnyTemperature))
		{
			list.Add(readerAvailable ? Missing("Temperaturas e sensores", isElevated ? "o driver de sensores abriu, mas nenhum sensor respondeu (comum em VMs)" : "a leitura de sensores exige administrador — use Configurações → \"Reiniciar como administrador\"") : Missing("Temperaturas e sensores", "o driver de sensores não pôde ser carregado neste computador"));
		}
		return new HardwareSection("Sensores ao vivo", list);
	}

	private static void Add(List<HardwareValue> items, string label, double? value, string unit, string format = "F0")
	{
		if (value.HasValue)
		{
			items.Add(new HardwareValue(label, value.GetValueOrDefault().ToString(format, CultureInfo.CurrentCulture) + " " + unit, ValueSource.Measured));
		}
	}
}

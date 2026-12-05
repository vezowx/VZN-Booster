using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace VznBooster.Core.Monitoring;

public sealed class WindowsSystemSampler : ISystemSampler
{
	private struct FILETIME
	{
		public uint Low;

		public uint High;
	}

	private struct MEMORYSTATUSEX
	{
		public uint dwLength;

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	private struct SYSTEM_PROCESSOR_PERFORMANCE_INFORMATION
	{
		public long IdleTime;

		public long KernelTime;

		public long UserTime;

		public long DpcTime;

		public long InterruptTime;

		public uint InterruptCount;
	}

	private struct PROCESSOR_POWER_INFORMATION
	{
		public uint Number;

		public uint MaxMhz;

		public uint CurrentMhz;

		public uint MhzLimit;

		public uint MaxIdleState;

		public uint CurrentIdleState;
	}

	private const int SystemProcessorPerformanceInformation = 8;

	private const int ProcessorInformationLevel = 11;

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

	[DllImport("ntdll.dll")]
	private static extern int NtQuerySystemInformation(int infoClass, nint buffer, int length, out int returnLength);

	[DllImport("powrprof.dll")]
	private static extern uint CallNtPowerInformation(int level, nint input, uint inputLength, nint output, uint outputLength);

	private static ulong ToUlong(FILETIME f)
	{
		return ((ulong)f.High << 32) | f.Low;
	}

	public IReadOnlyList<CpuTimes> ReadPerCoreCpuTimes()
	{
		if (!OperatingSystem.IsWindows())
		{
			return Array.Empty<CpuTimes>();
		}
		int processorCount = Environment.ProcessorCount;
		int num = Marshal.SizeOf<SYSTEM_PROCESSOR_PERFORMANCE_INFORMATION>();
		nint num2 = Marshal.AllocHGlobal(processorCount * num);
		try
		{
			if (NtQuerySystemInformation(8, num2, processorCount * num, out var returnLength) != 0)
			{
				return Array.Empty<CpuTimes>();
			}
			int num3 = Math.Min(processorCount, returnLength / num);
			List<CpuTimes> list = new List<CpuTimes>(num3);
			for (int i = 0; i < num3; i++)
			{
				SYSTEM_PROCESSOR_PERFORMANCE_INFORMATION sYSTEM_PROCESSOR_PERFORMANCE_INFORMATION = Marshal.PtrToStructure<SYSTEM_PROCESSOR_PERFORMANCE_INFORMATION>(num2 + i * num);
				list.Add(new CpuTimes((ulong)sYSTEM_PROCESSOR_PERFORMANCE_INFORMATION.IdleTime, (ulong)sYSTEM_PROCESSOR_PERFORMANCE_INFORMATION.KernelTime, (ulong)sYSTEM_PROCESSOR_PERFORMANCE_INFORMATION.UserTime));
			}
			return list;
		}
		finally
		{
			Marshal.FreeHGlobal(num2);
		}
	}

	public IReadOnlyList<ProcessorFrequency>? ReadProcessorFrequencies()
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		int processorCount = Environment.ProcessorCount;
		int num = Marshal.SizeOf<PROCESSOR_POWER_INFORMATION>();
		nint num2 = Marshal.AllocHGlobal(processorCount * num);
		try
		{
			if (CallNtPowerInformation(11, IntPtr.Zero, 0u, num2, (uint)(processorCount * num)) != 0)
			{
				return null;
			}
			List<ProcessorFrequency> list = new List<ProcessorFrequency>(processorCount);
			for (int i = 0; i < processorCount; i++)
			{
				PROCESSOR_POWER_INFORMATION pROCESSOR_POWER_INFORMATION = Marshal.PtrToStructure<PROCESSOR_POWER_INFORMATION>(num2 + i * num);
				list.Add(new ProcessorFrequency((int)pROCESSOR_POWER_INFORMATION.Number, (int)pROCESSOR_POWER_INFORMATION.MaxMhz, (int)pROCESSOR_POWER_INFORMATION.CurrentMhz));
			}
			return list;
		}
		finally
		{
			Marshal.FreeHGlobal(num2);
		}
	}

	public CpuTimes? ReadCpuTimes()
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		if (!GetSystemTimes(out var idle, out var kernel, out var user))
		{
			return null;
		}
		return new CpuTimes(ToUlong(idle), ToUlong(kernel), ToUlong(user));
	}

	public MemorySnapshot? ReadMemory()
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		MEMORYSTATUSEX mEMORYSTATUSEX = default(MEMORYSTATUSEX);
		mEMORYSTATUSEX.dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();
		MEMORYSTATUSEX buffer = mEMORYSTATUSEX;
		if (!GlobalMemoryStatusEx(ref buffer) || buffer.ullTotalPhys == 0)
		{
			return null;
		}
		return new MemorySnapshot((long)buffer.ullTotalPhys, (long)buffer.ullAvailPhys, (long)buffer.ullTotalPageFile, (long)buffer.ullAvailPageFile);
	}

	public IReadOnlyList<DriveSnapshot> ReadDrives()
	{
		List<DriveSnapshot> list = new List<DriveSnapshot>();
		DriveInfo[] drives = DriveInfo.GetDrives();
		foreach (DriveInfo driveInfo in drives)
		{
			try
			{
				if (driveInfo.DriveType == DriveType.Fixed && driveInfo.IsReady)
				{
					list.Add(new DriveSnapshot(driveInfo.Name, driveInfo.TotalSize, driveInfo.AvailableFreeSpace));
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
		return list;
	}
}

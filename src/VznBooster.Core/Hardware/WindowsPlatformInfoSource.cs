using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using VznBooster.Core.Monitoring;

namespace VznBooster.Core.Hardware;

public sealed class WindowsPlatformInfoSource : IPlatformInfoSource
{
	private const int PfVirtFirmwareEnabled = 21;

	private const int PfAvx2 = 40;

	private const int SmCxScreen = 0;

	private const int SmCyScreen = 1;

	private const int SmCMonitors = 80;

	[DllImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool IsProcessorFeaturePresent(uint feature);

	[DllImport("user32.dll")]
	private static extern int GetSystemMetrics(int index);

	public PlatformInfo Read()
	{
		bool flag = OperatingSystem.IsWindows();
		MemorySnapshot memorySnapshot = new WindowsSystemSampler().ReadMemory();
		List<DiskInfo> list = new List<DiskInfo>();
		DriveInfo[] drives = DriveInfo.GetDrives();
		foreach (DriveInfo driveInfo in drives)
		{
			try
			{
				if (driveInfo.DriveType == DriveType.Fixed && driveInfo.IsReady)
				{
					list.Add(new DiskInfo(driveInfo.Name, driveInfo.DriveFormat, driveInfo.TotalSize, driveInfo.AvailableFreeSpace));
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
		return new PlatformInfo(RuntimeInformation.ProcessArchitecture.ToString(), RuntimeInformation.OSArchitecture.ToString(), Environment.ProcessorCount, Environment.OSVersion.Version.Build, memorySnapshot?.TotalBytes, memorySnapshot?.CommitLimitBytes, list, flag ? new int?(GetSystemMetrics(80)) : null, flag ? new int?(GetSystemMetrics(0)) : null, flag ? new int?(GetSystemMetrics(1)) : null, TimeSpan.FromMilliseconds(Environment.TickCount64), flag ? new bool?(IsProcessorFeaturePresent(21u)) : null, flag ? new bool?(IsProcessorFeaturePresent(40u)) : null);
	}
}

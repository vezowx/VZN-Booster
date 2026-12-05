using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VznBooster.Core.Hardware;

public sealed class WindowsDisplayModeSource : IDisplayModeSource
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct DISPLAY_DEVICE
	{
		public uint cb;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string DeviceName;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceString;

		public uint StateFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceID;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceKey;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct DEVMODE
	{
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dmDeviceName;

		public ushort dmSpecVersion;

		public ushort dmDriverVersion;

		public ushort dmSize;

		public ushort dmDriverExtra;

		public uint dmFields;

		public int dmPositionX;

		public int dmPositionY;

		public uint dmDisplayOrientation;

		public uint dmDisplayFixedOutput;

		public short dmColor;

		public short dmDuplex;

		public short dmYResolution;

		public short dmTTOption;

		public short dmCollate;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string dmFormName;

		public ushort dmLogPixels;

		public uint dmBitsPerPel;

		public uint dmPelsWidth;

		public uint dmPelsHeight;

		public uint dmDisplayFlags;

		public uint dmDisplayFrequency;

		public uint dmICMMethod;

		public uint dmICMIntent;

		public uint dmMediaType;

		public uint dmDitherType;

		public uint dmReserved1;

		public uint dmReserved2;

		public uint dmPanningWidth;

		public uint dmPanningHeight;
	}

	private const int EnumCurrentSettings = -1;

	private const int DisplayDeviceActive = 1;

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool EnumDisplaySettings(string? lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

	public IReadOnlyList<DisplayModeInfo> Read()
	{
		if (!OperatingSystem.IsWindows())
		{
			return Array.Empty<DisplayModeInfo>();
		}
		List<DisplayModeInfo> list = new List<DisplayModeInfo>();
		uint num = 0u;
		while (true)
		{
			DISPLAY_DEVICE dISPLAY_DEVICE = default(DISPLAY_DEVICE);
			dISPLAY_DEVICE.cb = (uint)Marshal.SizeOf<DISPLAY_DEVICE>();
			DISPLAY_DEVICE lpDisplayDevice = dISPLAY_DEVICE;
			if (!EnumDisplayDevices(null, num, ref lpDisplayDevice, 0u))
			{
				break;
			}
			if ((lpDisplayDevice.StateFlags & (true ? 1u : 0u)) != 0)
			{
				string monitorId = null;
				dISPLAY_DEVICE = default(DISPLAY_DEVICE);
				dISPLAY_DEVICE.cb = (uint)Marshal.SizeOf<DISPLAY_DEVICE>();
				DISPLAY_DEVICE lpDisplayDevice2 = dISPLAY_DEVICE;
				if (EnumDisplayDevices(lpDisplayDevice.DeviceName, 0u, ref lpDisplayDevice2, 0u) && !string.IsNullOrWhiteSpace(lpDisplayDevice2.DeviceID))
				{
					monitorId = lpDisplayDevice2.DeviceID;
				}
				DEVMODE dEVMODE = default(DEVMODE);
				dEVMODE.dmSize = (ushort)Marshal.SizeOf<DEVMODE>();
				DEVMODE lpDevMode = dEVMODE;
				if (EnumDisplaySettings(lpDisplayDevice.DeviceName, -1, ref lpDevMode) && lpDevMode.dmDisplayFrequency != 0)
				{
					list.Add(new DisplayModeInfo(lpDisplayDevice.DeviceName, monitorId, (int)lpDevMode.dmPelsWidth, (int)lpDevMode.dmPelsHeight, (int)lpDevMode.dmDisplayFrequency));
				}
			}
			num++;
		}
		return list;
	}
}

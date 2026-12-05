using System;
using System.Runtime.InteropServices;

namespace VznBooster.Core.Cleaning;

public sealed class WindowsRecycleBin : IRecycleBin
{
	private struct SHQUERYRBINFO
	{
		public uint cbSize;

		public long i64Size;

		public long i64NumItems;
	}

	private const uint NoConfirmation = 1u;

	private const uint NoProgressUi = 2u;

	private const uint NoSound = 4u;

	private const int ENotImpl = -2147467263;

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHQueryRecycleBinW(string? rootPath, ref SHQUERYRBINFO info);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHEmptyRecycleBinW(nint hwnd, string? rootPath, uint flags);

	public RecycleBinInfo? Query()
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		SHQUERYRBINFO sHQUERYRBINFO = default(SHQUERYRBINFO);
		sHQUERYRBINFO.cbSize = (uint)Marshal.SizeOf<SHQUERYRBINFO>();
		SHQUERYRBINFO info = sHQUERYRBINFO;
		if (SHQueryRecycleBinW(null, ref info) != 0)
		{
			return null;
		}
		return new RecycleBinInfo(info.i64NumItems, info.i64Size);
	}

	public int Empty()
	{
		if (!OperatingSystem.IsWindows())
		{
			return -2147467263;
		}
		return SHEmptyRecycleBinW(IntPtr.Zero, null, 7u);
	}
}

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VznBooster.Core.Monitoring;

public sealed class WindowsWorkingSetTrimmer : IWorkingSetTrimmer
{
	[DllImport("psapi.dll", ExactSpelling = true, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool EmptyWorkingSet(nint hProcess);

	[DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetProcessWorkingSetSize(nint hProcess, nint minimum, nint maximum);

	public bool TryTrim(int pid)
	{
		if (!OperatingSystem.IsWindows())
		{
			return false;
		}
		try
		{
			using Process process = Process.GetProcessById(pid);
			try
			{
				return EmptyWorkingSet(process.Handle);
			}
			catch (Exception ex) when (((ex is EntryPointNotFoundException || ex is DllNotFoundException) ? 1 : 0) != 0)
			{
				return SetProcessWorkingSetSize(process.Handle, new IntPtr(-1), new IntPtr(-1));
			}
		}
		catch (Exception ex2) when (((ex2 is ArgumentException || ex2 is InvalidOperationException || ex2 is Win32Exception || ex2 is NotSupportedException || ex2 is EntryPointNotFoundException || ex2 is DllNotFoundException) ? 1 : 0) != 0)
		{
			return false;
		}
	}
}

using System;
using System.ComponentModel;
using System.Diagnostics;

namespace VznBooster.Core.Monitoring;

public sealed class SystemProcessController : IProcessController
{
	public ProcessSnapshot? Find(int pid)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			bool hasWindow = false;
			try
			{
				hasWindow = process.MainWindowHandle != IntPtr.Zero;
			}
			catch (Exception ex) when (((ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
			{
			}
			return new ProcessSnapshot(process.Id, process.ProcessName, process.WorkingSet64, null, process.SessionId, hasWindow);
		}
		catch (Exception ex2) when (((ex2 is ArgumentException || ex2 is InvalidOperationException || ex2 is Win32Exception) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public bool IsRunning(int pid)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			return !process.HasExited;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	public bool RequestClose(int pid)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			return process.CloseMainWindow();
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	public bool Kill(int pid)
	{
		try
		{
			using Process process = Process.GetProcessById(pid);
			process.Kill(entireProcessTree: false);
			return true;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception || ex is NotSupportedException) ? 1 : 0) != 0)
		{
			return false;
		}
	}
}

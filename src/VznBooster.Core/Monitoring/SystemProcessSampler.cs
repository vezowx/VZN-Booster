using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;

namespace VznBooster.Core.Monitoring;

public sealed class SystemProcessSampler : IProcessSampler
{
	public IReadOnlyList<ProcessSnapshot> Sample()
	{
		List<ProcessSnapshot> list = new List<ProcessSnapshot>();
		Process[] processes = Process.GetProcesses();
		foreach (Process process in processes)
		{
			try
			{
				TimeSpan? cpuTime = null;
				try
				{
					cpuTime = process.TotalProcessorTime;
				}
				catch (Exception ex) when (((ex is Win32Exception || ex is InvalidOperationException || ex is NotSupportedException) ? 1 : 0) != 0)
				{
				}
				bool hasWindow = false;
				try
				{
					hasWindow = process.MainWindowHandle != IntPtr.Zero;
				}
				catch (Exception ex2) when (((ex2 is Win32Exception || ex2 is InvalidOperationException || ex2 is NotSupportedException) ? 1 : 0) != 0)
				{
				}
				list.Add(new ProcessSnapshot(process.Id, process.ProcessName, process.WorkingSet64, cpuTime, process.SessionId, hasWindow));
			}
			catch (Exception ex3) when (((ex3 is InvalidOperationException || ex3 is Win32Exception) ? 1 : 0) != 0)
			{
			}
			finally
			{
				process.Dispose();
			}
		}
		return list;
	}
}

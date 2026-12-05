using System;
using System.Collections.Generic;

namespace VznBooster.Core.Monitoring;

public static class ProcessClassifier
{
	private static readonly HashSet<string> SystemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"System", "Idle", "System Idle Process", "Registry", "Memory Compression", "smss", "csrss", "wininit", "winlogon", "services",
		"lsass", "fontdrvhost", "dwm", "ntoskrnl"
	};

	public static ProcessKind Classify(ProcessSnapshot p)
	{
		ArgumentNullException.ThrowIfNull(p, "p");
		string text;
		if (!p.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			text = p.Name;
		}
		else
		{
			string name = p.Name;
			text = name.Substring(0, name.Length - 4);
		}
		string item = text;
		int pid = p.Pid;
		bool flag = ((pid == 0 || pid == 4) ? true : false);
		if (flag || SystemNames.Contains(item))
		{
			return ProcessKind.System;
		}
		if (p.SessionId == 0)
		{
			return ProcessKind.Service;
		}
		if (!p.HasWindow)
		{
			return ProcessKind.Background;
		}
		return ProcessKind.Application;
	}
}

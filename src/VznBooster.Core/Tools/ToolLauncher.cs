using System;
using System.ComponentModel;
using System.Diagnostics;

namespace VznBooster.Core.Tools;

public sealed class ToolLauncher
{
	private readonly Action<ProcessStartInfo> _start;

	public ToolLauncher(Action<ProcessStartInfo>? start = null)
	{
		_start = start ?? ((Action<ProcessStartInfo>)delegate(ProcessStartInfo psi)
		{
			Process.Start(psi)?.Dispose();
		});
	}

	public ToolLaunchResult Launch(string toolId)
	{
		ToolShortcut toolShortcut = ToolCatalog.Find(toolId) ?? throw new ArgumentException("Unknown tool: " + toolId, "toolId");
		try
		{
			_start(new ProcessStartInfo(toolShortcut.Target)
			{
				UseShellExecute = true
			});
			return new ToolLaunchResult(Success: true, toolShortcut.Name + " opened.");
		}
		catch (Win32Exception ex)
		{
			return new ToolLaunchResult(Success: false, $"Could not open {toolShortcut.Name} (code {ex.NativeErrorCode}). It may not exist in this edition of Windows.");
		}
		catch (InvalidOperationException)
		{
			return new ToolLaunchResult(Success: false, "Could not open " + toolShortcut.Name + ".");
		}
	}
}

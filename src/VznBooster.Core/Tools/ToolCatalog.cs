using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tools;

public static class ToolCatalog
{
	public const string Diagnostics = "Diagnostics and monitoring";

	public const string Storage = "Storage";

	public const string Connectivity = "Network and updates";

	public const string Power = "Power and devices";

	public static IReadOnlyList<string> GroupOrder { get; } = new string[4] { "Diagnostics and monitoring", "Storage", "Network and updates", "Power and devices" };


	public static IReadOnlyList<ToolShortcut> Shortcuts { get; } = new ToolShortcut[14]
	{
		new ToolShortcut("taskmgr", "Task Manager", "Processes, performance and startup.", "taskmgr.exe", "Diagnostics and monitoring"),
		new ToolShortcut("msinfo32", "System Information", "Detailed hardware and software summary.", "msinfo32.exe", "Diagnostics and monitoring"),
		new ToolShortcut("resmon", "Resource Monitor", "CPU, memory, disk and network per process.", "resmon.exe", "Diagnostics and monitoring"),
		new ToolShortcut("perfmon", "Performance Monitor", "Windows performance counters.", "perfmon.exe", "Diagnostics and monitoring"),
		new ToolShortcut("eventvwr", "Event Viewer", "Windows event logs (view only here).", "eventvwr.msc", "Diagnostics and monitoring"),
		new ToolShortcut("dxdiag", "DirectX Diagnostic Tool", "Display, sound and DirectX information.", "dxdiag.exe", "Diagnostics and monitoring"),
		new ToolShortcut("diskmgmt", "Disk Management", "Volumes and partitions. Careful: it can delete partitions.", "diskmgmt.msc", "Storage"),
		new ToolShortcut("storagesense", "Storage (Settings)", "Space usage and Windows Storage Sense.", "ms-settings:storagesense", "Storage"),
		new ToolShortcut("cleanmgr", "Disk Cleanup", "Built-in Windows cleanup tool.", "cleanmgr.exe", "Storage"),
		new ToolShortcut("netstatus", "Network status (Settings)", "Connection state and properties.", "ms-settings:network-status", "Network and updates"),
		new ToolShortcut("winupdate", "Windows Update (Settings)", "Windows updates. VZN Booster never turns updates off.", "ms-settings:windowsupdate", "Network and updates"),
		new ToolShortcut("powercfg", "Power Options", "Windows power plans.", "powercfg.cpl", "Power and devices"),
		new ToolShortcut("devmgmt", "Device Manager", "Installed devices and drivers.", "devmgmt.msc", "Power and devices"),
		new ToolShortcut("mdsched", "Windows Memory Diagnostic", "Tests your RAM. It asks to restart the computer to run the test.", "mdsched.exe", "Power and devices")
	};


	public static ToolShortcut? Find(string id)
	{
		string id2 = id;
		return Shortcuts.FirstOrDefault((ToolShortcut t) => t.Id == id2);
	}
}

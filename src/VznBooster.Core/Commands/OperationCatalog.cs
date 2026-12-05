using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace VznBooster.Core.Commands;

public static class OperationCatalog
{
	private const string PowerShell = "WindowsPowerShell\\v1.0\\powershell.exe";

	public static IReadOnlyList<AllowedOperation> All { get; } = new AllowedOperation[9]
	{
		new AllowedOperation("net.info", "Network", "Shows the network configuration (read-only).", "ipconfig.exe", new string[1] { "/all" }, RiskLevel.ReadOnly, RequiresAdmin: false, RequiresRestart: false, "Read-only.", TimeSpan.FromSeconds(30.0)),
		new AllowedOperation("net.dns-flush", "Network", "Clears the DNS resolver cache.", "ipconfig.exe", new string[1] { "/flushdns" }, RiskLevel.LowImpact, RequiresAdmin: true, RequiresRestart: false, "Clears only the local DNS cache. The next lookups can be slightly slower. Requires administrator.", TimeSpan.FromSeconds(30.0)),
		new AllowedOperation("net.dhcp-renew", "Network", "Renews the DHCP lease on DHCP-configured adapters.", "ipconfig.exe", new string[1] { "/renew" }, RiskLevel.ReversibleChange, RequiresAdmin: true, RequiresRestart: false, "The connection can drop for a few seconds and the local IP address can change. Requires administrator.", TimeSpan.FromSeconds(90.0)),
		new AllowedOperation("tool.sfc-verify", "Tools", "Checks the integrity of protected Windows files (SFC /verifyonly). Repairs nothing.", "sfc.exe", new string[1] { "/verifyonly" }, RiskLevel.ReadOnly, RequiresAdmin: true, RequiresRestart: false, "Can take several minutes and use a lot of disk and CPU. Requires administrator. Checks only. No repair is made.", TimeSpan.FromMinutes(45.0)),
		new AllowedOperation("tool.dism-check", "Tools", "Checks whether the Windows image is flagged as corrupted (DISM /CheckHealth). Repairs nothing.", "Dism.exe", new string[3] { "/Online", "/Cleanup-Image", "/CheckHealth" }, RiskLevel.ReadOnly, RequiresAdmin: true, RequiresRestart: false, "Requires administrator. Only reads the recorded state. No repair is made.", TimeSpan.FromMinutes(10.0)),
		new AllowedOperation("restorepoint.count", "Restore", "Counts the restore points created by VZN Booster (read-only).", "WindowsPowerShell\\v1.0\\powershell.exe", new string[4] { "-NoProfile", "-NonInteractive", "-Command", "(Get-ComputerRestorePoint -ErrorAction SilentlyContinue | Where-Object { $_.Description -like 'VZN Booster*' } | Measure-Object).Count" }, RiskLevel.ReadOnly, RequiresAdmin: true, RequiresRestart: false, "Read-only. Requires administrator.", TimeSpan.FromSeconds(60.0)),
		new AllowedOperation("restorepoint.create", "Restore", "Creates a Windows restore point named \"VZN Booster\".", "WindowsPowerShell\\v1.0\\powershell.exe", new string[4] { "-NoProfile", "-NonInteractive", "-Command", "Checkpoint-Computer -Description 'VZN Booster' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop" }, RiskLevel.LowImpact, RequiresAdmin: true, RequiresRestart: false, "Requires administrator and System Protection turned on. Windows usually allows one restore point every 24 hours. A restore point does not cover every file, application or setting.", TimeSpan.FromSeconds(180.0)),
		new AllowedOperation("net.winsock-reset", "Network", "Resets the Winsock catalog.", "netsh.exe", new string[2] { "winsock", "reset" }, RiskLevel.HighImpact, RequiresAdmin: true, RequiresRestart: true, "Can cause a temporary loss of connectivity. VPN or security software that installed Winsock providers may need to be reinstalled. Cannot be undone automatically. Requires administrator and a restart.", TimeSpan.FromSeconds(60.0)),
		new AllowedOperation("net.ip-reset", "Network", "Resets TCP/IP settings.", "netsh.exe", new string[3] { "int", "ip", "reset" }, RiskLevel.HighImpact, RequiresAdmin: true, RequiresRestart: true, "Resets TCP/IP settings to their defaults and can disconnect the network. Static IP addresses are cleared. Cannot be undone automatically. Requires administrator and a restart.", TimeSpan.FromSeconds(60.0))
	};


	public static bool TryGet(string id, [NotNullWhen(true)] out AllowedOperation? op)
	{
		string id2 = id;
		op = All.FirstOrDefault((AllowedOperation o) => string.Equals(o.Id, id2, StringComparison.Ordinal));
		return (object)op != null;
	}
}

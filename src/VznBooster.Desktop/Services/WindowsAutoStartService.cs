using System;
using Microsoft.Win32;

namespace VznBooster.Desktop.Services;

public sealed class WindowsAutoStartService
{
	private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string ValueName = "VZN Booster";

	public void SetEnabled(bool enabled)
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true) ?? (enabled ? Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true) : null);
		if (registryKey == null)
		{
			return;
		}
		if (!enabled)
		{
			registryKey.DeleteValue("VZN Booster", throwOnMissingValue: false);
			return;
		}
		string processPath = Environment.ProcessPath;
		if (string.IsNullOrWhiteSpace(processPath))
		{
			throw new InvalidOperationException("The application executable path could not be determined.");
		}
		registryKey.SetValue("VZN Booster", "\"" + processPath + "\"", RegistryValueKind.String);
	}
}

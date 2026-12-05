using System;
using System.Security.Principal;

namespace VznBooster.Core.Commands;

public static class ProcessElevation
{
	public static bool IsProcessElevated()
	{
		if (!OperatingSystem.IsWindows())
		{
			return false;
		}
		using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
		return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
	}
}

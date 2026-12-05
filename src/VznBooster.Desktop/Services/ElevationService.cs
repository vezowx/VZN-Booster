using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using VznBooster.Core.Commands;

namespace VznBooster.Desktop.Services;

public sealed class ElevationService
{
	private const int ErrorCancelled = 1223;

	public bool IsElevated { get; } = ProcessElevation.IsProcessElevated();


	public bool TryRestartAsAdministrator(out string message)
	{
		string processPath = Environment.ProcessPath;
		if (string.IsNullOrEmpty(processPath))
		{
			message = "Could not find the current executable to restart.";
			return false;
		}
		string arguments = string.Empty;
		if (string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase))
		{
			string text = Environment.GetCommandLineArgs().FirstOrDefault();
			if (text == null || !text.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
			{
				message = "To elevate during development, open the terminal as administrator and run the app again.";
				return false;
			}
			arguments = "\"" + text + "\"";
		}
		try
		{
			Process.Start(new ProcessStartInfo(processPath, arguments)
			{
				UseShellExecute = true,
				Verb = "runas"
			})?.Dispose();
			message = string.Empty;
			return true;
		}
		catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
		{
			message = "Elevation was cancelled in the Windows prompt (UAC). The app keeps running without administrator rights.";
			return false;
		}
		catch (Win32Exception ex2)
		{
			message = $"Could not restart as administrator (code {ex2.NativeErrorCode}).";
			return false;
		}
	}
}

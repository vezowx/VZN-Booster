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
			message = "Não foi possível identificar o executável atual para reiniciar.";
			return false;
		}
		string arguments = string.Empty;
		if (string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase))
		{
			string text = Environment.GetCommandLineArgs().FirstOrDefault();
			if (text == null || !text.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
			{
				message = "Para elevar durante o desenvolvimento, abra o terminal como administrador e rode o aplicativo de novo.";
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
			message = "A elevação foi cancelada no aviso do Windows (UAC). O aplicativo continua sem privilégios de administrador.";
			return false;
		}
		catch (Win32Exception ex2)
		{
			message = $"Não foi possível reiniciar como administrador (código {ex2.NativeErrorCode}).";
			return false;
		}
	}
}

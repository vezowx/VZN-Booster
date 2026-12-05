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
		ToolShortcut toolShortcut = ToolCatalog.Find(toolId) ?? throw new ArgumentException("Ferramenta desconhecida: " + toolId, "toolId");
		try
		{
			_start(new ProcessStartInfo(toolShortcut.Target)
			{
				UseShellExecute = true
			});
			return new ToolLaunchResult(Success: true, toolShortcut.Name + " aberto.");
		}
		catch (Win32Exception ex)
		{
			return new ToolLaunchResult(Success: false, $"Não foi possível abrir {toolShortcut.Name} (código {ex.NativeErrorCode}). Ela pode não existir nesta edição do Windows.");
		}
		catch (InvalidOperationException)
		{
			return new ToolLaunchResult(Success: false, "Não foi possível abrir " + toolShortcut.Name + ".");
		}
	}
}

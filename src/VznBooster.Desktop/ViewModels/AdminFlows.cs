using System.Windows;

namespace VznBooster.Desktop.ViewModels;

public static class AdminFlows
{
	public static void RestartAsAdministrator(AppServices services)
	{
		if (services.Elevation.IsElevated)
		{
			services.SetStatus("VZN Booster is already running as administrator.");
			return;
		}
		ConfirmRequest arg = new ConfirmRequest("Restart as administrator", "Restart VZN Booster with administrator rights?", new string[4] { "The app closes and opens again, and Windows asks for your permission (UAC).", "With administrator rights, operations such as cleaning Windows\\Temp, Prefetch and minidumps, or creating restore points, are no longer refused or skipped.", "The whole interface runs elevated for this session. Close the app and open it normally afterwards to return to standard mode.", "Nothing runs automatically. Every operation still asks for your confirmation." }, "Restart as administrator");
		if (services.Confirm(arg))
		{
			if (services.Elevation.TryRestartAsAdministrator(out string message))
			{
				Application.Current.Shutdown();
			}
			else
			{
				services.SetStatus(message);
			}
		}
	}
}

using System;
using System.Threading.Tasks;
using VznBooster.Desktop.Services;

namespace VznBooster.Desktop.ViewModels;

public static class UpdateFlows
{
	public static async Task<string> CheckInteractivelyAsync(AppServices services, bool silentWhenUpToDate)
	{
		UpdateCheckResult updateCheckResult = await services.Updates.CheckAsync();
		return updateCheckResult.Status switch
		{
			UpdateCheckStatus.NotInstalled => Finish(services, silentWhenUpToDate, null, "Automatic updates only work in the copy installed by Setup. They are off in this run (development)."), 
			UpdateCheckStatus.Failed => Finish(services, silentWhenUpToDate, null, "Could not check for updates right now (" + updateCheckResult.ErrorMessage + "). The app tries again next time it opens."), 
			UpdateCheckStatus.UpToDate => Finish(services, silentWhenUpToDate, null, "You already have the latest version of VZN Booster."), 
			UpdateCheckStatus.UpdateAvailable => await OfferDownloadAsync(services, updateCheckResult), 
			_ => string.Empty, 
		};
	}

	private static async Task<string> OfferDownloadAsync(AppServices services, UpdateCheckResult result)
	{
		AppServices services2 = services;
		string version = result.NewVersion ?? "new";
		ConfirmRequest arg = new ConfirmRequest("Update available", "Version " + version + " of VZN Booster is available. Download and install it now?", new string[3] { "The download comes from the project's official GitHub Releases and Velopack verifies it before installing.", "The app closes and reopens on the new version. Settings, logs and backups are kept.", "If you prefer to update later, the offer shows again next time the app opens." }, "Download and install");
		if (!services2.Confirm(arg))
		{
			return Finish(services2, silent: false, null, "Update " + version + " postponed. It will be offered again next time the app opens.");
		}
		try
		{
			Action<int> progress = delegate(int p)
			{
				services2.SetStatus($"Downloading version {version}… {p}%");
			};
			await services2.Updates.DownloadAsync(result.Info, progress);
		}
		catch (Exception ex)
		{
			return Finish(services2, silent: false, ex, "The update download failed (" + ex.Message + "). Nothing was changed. Try again later.");
		}
		services2.SetStatus("Installing version " + version + " and restarting…");
		services2.Updates.ApplyAndRestart(result.Info);
		return "Installing the update and restarting…";
	}

	private static string Finish(AppServices services, bool silent, Exception? error, string message)
	{
		if (error != null)
		{
			services.ReportError(error);
		}
		if (!silent)
		{
			services.SetStatus(message);
		}
		return message;
	}
}

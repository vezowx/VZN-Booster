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
			UpdateCheckStatus.NotInstalled => Finish(services, silentWhenUpToDate, null, "Atualizações automáticas só funcionam na versão instalada pelo Setup. Nesta execução (desenvolvimento) elas ficam desativadas."), 
			UpdateCheckStatus.Failed => Finish(services, silentWhenUpToDate, null, "Não foi possível verificar atualizações agora (" + updateCheckResult.ErrorMessage + "). O aplicativo tenta de novo na próxima abertura."), 
			UpdateCheckStatus.UpToDate => Finish(services, silentWhenUpToDate, null, "Você já está na versão mais recente do VZN Booster."), 
			UpdateCheckStatus.UpdateAvailable => await OfferDownloadAsync(services, updateCheckResult), 
			_ => string.Empty, 
		};
	}

	private static async Task<string> OfferDownloadAsync(AppServices services, UpdateCheckResult result)
	{
		AppServices services2 = services;
		string version = result.NewVersion ?? "nova";
		ConfirmRequest arg = new ConfirmRequest("Atualização disponível", "A versão " + version + " do VZN Booster está disponível. Baixar e instalar agora?", new string[3] { "O download vem do GitHub Releases oficial do projeto e é verificado pelo Velopack antes de ser instalado.", "O aplicativo fecha e reabre já na versão nova. Configurações, logs e backups são preservados.", "Se preferir atualizar depois, a oferta aparece de novo na próxima abertura do aplicativo." }, "Baixar e instalar");
		if (!services2.Confirm(arg))
		{
			return Finish(services2, silent: false, null, "Atualização " + version + " adiada. Ela será oferecida de novo na próxima abertura.");
		}
		try
		{
			Action<int> progress = delegate(int p)
			{
				services2.SetStatus($"Baixando a versão {version}… {p}%");
			};
			await services2.Updates.DownloadAsync(result.Info, progress);
		}
		catch (Exception ex)
		{
			return Finish(services2, silent: false, ex, "O download da atualização falhou (" + ex.Message + "). Nada foi alterado; tente de novo mais tarde.");
		}
		services2.SetStatus("Instalando a versão " + version + " e reiniciando…");
		services2.Updates.ApplyAndRestart(result.Info);
		return "Instalando a atualização e reiniciando…";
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

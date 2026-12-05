using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VznBooster.Core.Tweaker;

namespace VznBooster.Desktop.ViewModels;

public static class TweakFlows
{
	public static Task<TweakOutcome?> RestoreWithPromptsAsync(AppServices services, string backupId, string title)
	{
		AppServices services2 = services;
		return RestoreWithPromptsAsync(services2, backupId, title, (string id, bool confirmed, bool over) => services2.Tweaks.RestoreAsync(id, confirmed, over));
	}

	public static async Task<TweakOutcome?> RestoreWithPromptsAsync(AppServices services, string backupId, string title, Func<string, bool, bool, Task<TweakOutcome>> restore)
	{
		ConfirmRequest arg = new ConfirmRequest("Restaurar alteração", "Restaurar o estado anterior de \"" + title + "\"?", new string[4] { "O valor salvo antes da alteração será gravado de volta (inclusive remover o valor, se ele não existia antes).", "A reversão é completa para esta alteração: apenas os valores dela são tocados.", "Se o valor tiver sido alterado depois por outro programa ou por você, o aplicativo avisa antes de sobrescrever.", "O resultado será verificado e registrado nos logs." }, "Restaurar");
		if (!services.Confirm(arg))
		{
			return null;
		}
		TweakOutcome tweakOutcome = await restore(backupId, arg2: true, arg3: false);
		if (tweakOutcome.Kind != TweakResultKind.Conflict)
		{
			return tweakOutcome;
		}
		List<string> list = new List<string> { tweakOutcome.Message };
		list.AddRange(tweakOutcome.Conflicts.Select((string c) => "• " + c));
		list.Add("Se continuar, o valor atual será substituído pelo estado anterior salvo, e a mudança feita depois será perdida.");
		ConfirmRequest arg2 = new ConfirmRequest("Conflito encontrado", "O valor mudou depois da alteração. Sobrescrever mesmo assim?", list, "Sobrescrever e restaurar", "Entendo que a alteração feita depois será desfeita.");
		return (!services.Confirm(arg2)) ? null : (await restore(backupId, arg2: true, arg3: true));
	}
}

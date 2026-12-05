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
		ConfirmRequest arg = new ConfirmRequest("Undo change", "Restore the previous state of \"" + title + "\"?", new string[4] { "The value saved before the change is written back (including removing the value if it did not exist before).", "The undo is complete for this change: only its own values are touched.", "If the value was changed later by another program or by you, the app warns you before overwriting.", "The result is verified and saved in the logs." }, "Restore");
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
		list.Add("If you continue, the current value is replaced with the saved previous state, and the later change is lost.");
		ConfirmRequest arg2 = new ConfirmRequest("Conflict found", "The value changed after the tweak was applied. Overwrite anyway?", list, "Overwrite and restore", "I understand the later change will be undone.");
		return (!services.Confirm(arg2)) ? null : (await restore(backupId, arg2: true, arg3: true));
	}
}

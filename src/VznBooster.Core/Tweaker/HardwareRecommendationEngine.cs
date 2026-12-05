using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tweaker;

public static class HardwareRecommendationEngine
{
	public static TweakProfile BuildRecommendedProfile(TweakHardwareInfo hardware)
	{
		List<string> list = new List<string> { "gaming.gamemode", "gaming.gamedvr", "gaming.mouseprecision" };
		List<string> list2 = new List<string>();
		double? ramGb = hardware.RamGb;
		if (ramGb.HasValue && ramGb.GetValueOrDefault() <= 8.5)
		{
			list.Add("privacy.bgapps");
			list.Add("ui.transparency");
			list2.Add("8 GB of RAM or less: less capture, fewer background apps and visual effects");
		}
		else
		{
			list2.Add("more than 8 GB of memory: focus on Game Mode and on-demand capture, without clearing useful caches");
		}
		if (hardware.HasNvidia)
		{
			list.Add("gaming.fullscreenoptimizations");
			list2.Add("NVIDIA GPU detected: optional test of classic fullscreen, reversible if it gets worse");
		}
		else if (hardware.HasAmdGpu)
		{
			list2.Add("AMD GPU detected: no driver values changed. Only documented Windows features are kept");
		}
		else if (hardware.HasIntelGpu)
		{
			list.Add("ui.transparency");
			list2.Add("Intel GPU detected: fewer transparency effects that share resources with the system");
		}
		else
		{
			list2.Add("GPU brand not confirmed: no vendor-specific setting was selected");
		}
		if (hardware.HasAmdCpu)
		{
			list2.Add("AMD CPU detected. No affinity or boot setting is needed to use all cores");
		}
		else if (hardware.HasIntelCpu)
		{
			list2.Add("Intel CPU detected. Cores and threads stay managed by Windows");
		}
		string description = "Suggestions for this hardware: " + string.Join("; ", list2) + ". Nothing is applied until you confirm. Low Latency, Reflex and Anti-Lag settings belong to the driver or the game, and VZN does not fake them.";
		return new TweakProfile("recommended", "Recommended for this PC", description, list.Distinct().ToArray());
	}
}

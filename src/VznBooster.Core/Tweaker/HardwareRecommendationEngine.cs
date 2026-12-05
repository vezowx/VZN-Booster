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
			list2.Add("até 8 GB de RAM: menos captura, aplicativos em segundo plano e efeitos visuais");
		}
		else
		{
			list2.Add("memória acima de 8 GB: prioridade ao Modo de Jogo e captura sob demanda, sem limpar caches úteis");
		}
		if (hardware.HasNvidia)
		{
			list.Add("gaming.fullscreenoptimizations");
			list2.Add("GPU NVIDIA detectada: teste opcional de tela inteira clássica, reversível se houver piora");
		}
		else if (hardware.HasAmdGpu)
		{
			list2.Add("GPU AMD detectada: sem alterar valores de driver; mantém somente recursos documentados do Windows");
		}
		else if (hardware.HasIntelGpu)
		{
			list.Add("ui.transparency");
			list2.Add("GPU Intel detectada: reduz efeitos translúcidos que dividem recursos com o sistema");
		}
		else
		{
			list2.Add("marca da GPU não confirmada: nenhum ajuste específico de fabricante foi selecionado");
		}
		if (hardware.HasAmdCpu)
		{
			list2.Add("CPU AMD detectada; nenhum ajuste de afinidade ou boot é necessário para usar os núcleos");
		}
		else if (hardware.HasIntelCpu)
		{
			list2.Add("CPU Intel detectada; núcleos e threads continuam gerenciados pelo Windows");
		}
		string description = "Sugestões para este hardware: " + string.Join("; ", list2) + ". Nada é aplicado até sua confirmação. Configurações Low Latency/Reflex ou Anti-Lag pertencem ao driver/jogo e não são falsificadas pelo VZN.";
		return new TweakProfile("recommended", "Recomendado para este PC", description, list.Distinct().ToArray());
	}
}

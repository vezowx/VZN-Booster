using System;
using System.Collections.Generic;
using VznBooster.Core.Formatting;
using VznBooster.Core.Monitoring;

namespace VznBooster.Core.Recommendations;

public static class RecommendationEngine
{
	private const long TenGb = 10737418240L;

	private const long CleanerThreshold = 524288000L;

	public static IReadOnlyList<Recommendation> Evaluate(SystemSnapshot s, long? cleanerEstimateBytes)
	{
		ArgumentNullException.ThrowIfNull(s, "s");
		List<Recommendation> list = new List<Recommendation>();
		foreach (DriveSnapshot drife in s.Drives)
		{
			if (drife.TotalBytes > 0 && (drife.FreePercent < 10.0 || drife.FreeBytes < 10737418240L))
			{
				list.Add(new Recommendation("disk.low:" + drife.Name, "Pouco espaço livre em " + drife.Name, $"{ByteSize.Format(drife.FreeBytes)} livres de {ByteSize.Format(drife.TotalBytes)} ({drife.FreePercent:0.#}%).", "Analise o Cleaner para ver quanto pode ser recuperado e revise também arquivos grandes que você não usa mais.", "Mais espaço livre ajuda atualizações, cache e arquivos temporários do Windows; o ganho de velocidade, se houver, depende do cenário.", "Baixo: a análise não apaga nada. A exclusão não é reversível e só ocorre com sua confirmação.", NeedsAdmin: false, "Cleaner"));
			}
		}
		MemorySnapshot memory = s.Memory;
		if ((object)memory != null && memory.UsedPercent >= 85.0)
		{
			list.Add(new Recommendation("memory.high", "Uso de memória elevado", $"{memory.UsedPercent:0}% da RAM em uso ({ByteSize.Format(memory.UsedBytes)} de {ByteSize.Format(memory.TotalBytes)}). " + "O cache do Windows não entra nessa conta: é memória realmente ocupada.", "Veja no Gerenciador de Tarefas quais aplicativos mantêm esse consumo e feche os que não precisa. Se o uso alto for constante, avalie mais RAM.", "Menos pressão de memória reduz uso de disco por paginação; o ganho depende dos aplicativos em uso.", "Nenhum: recomendação informativa. O VZN Booster não encerra processos automaticamente.", NeedsAdmin: false, null));
		}
		if (cleanerEstimateBytes.HasValue)
		{
			long valueOrDefault = cleanerEstimateBytes.GetValueOrDefault();
			if (valueOrDefault >= 524288000)
			{
				list.Add(new Recommendation("cleaner.potential", "Há espaço recuperável no Cleaner", "A última análise estimou " + ByteSize.Format(valueOrDefault) + " (estimativa; o valor real só é conhecido após a limpeza).", "Abra o Cleaner, revise as categorias e limpe apenas as que escolher.", "Espaço em disco liberado; não há promessa de ganho de desempenho.", "Baixo nas categorias padrão. A exclusão não é reversível.", NeedsAdmin: false, "Cleaner"));
			}
		}
		return list;
	}
}

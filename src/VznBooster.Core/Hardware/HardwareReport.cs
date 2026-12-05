using System;
using System.Text;

namespace VznBooster.Core.Hardware;

public static class HardwareReport
{
	public static string Build(HardwareInventory inventory, DateTimeOffset generatedAt, bool includePersonal, string? computerName = null, string? userName = null)
	{
		ArgumentNullException.ThrowIfNull(inventory, "inventory");
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("VZN Booster — Relatório de hardware");
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder2);
		handler.AppendLiteral("Gerado em: ");
		handler.AppendFormatted(generatedAt.ToLocalTime(), "dd/MM/yyyy HH:mm:ss");
		stringBuilder3.AppendLine(ref handler);
		stringBuilder.AppendLine(includePersonal ? "Dados pessoais: INCLUÍDOS por escolha do usuário." : "Dados pessoais: ocultados (nome do computador e do usuário não foram incluídos).");
		stringBuilder.AppendLine("Fontes: \"informado pelo sistema\" = lido do Windows; \"medido\" = medido pelo aplicativo; \"indisponível\" = não obtido (nada é estimado).");
		if (includePersonal)
		{
			stringBuilder.AppendLine();
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(20, 1, stringBuilder2);
			handler.AppendLiteral("Nome do computador: ");
			handler.AppendFormatted(computerName ?? "indisponível");
			stringBuilder4.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 1, stringBuilder2);
			handler.AppendLiteral("Nome da conta: ");
			handler.AppendFormatted(userName ?? "indisponível");
			stringBuilder5.AppendLine(ref handler);
		}
		foreach (HardwareSection section in inventory.Sections)
		{
			stringBuilder.AppendLine();
			stringBuilder.AppendLine(section.Title);
			foreach (HardwareValue item in section.Items)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder6 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(7, 3, stringBuilder2);
				handler.AppendLiteral("  ");
				handler.AppendFormatted(item.Label);
				handler.AppendLiteral(": ");
				handler.AppendFormatted(item.Value);
				handler.AppendLiteral(" [");
				handler.AppendFormatted(item.SourceText);
				handler.AppendLiteral("]");
				stringBuilder6.AppendLine(ref handler);
			}
		}
		return stringBuilder.ToString();
	}
}

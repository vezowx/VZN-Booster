using System;
using System.Text;

namespace VznBooster.Core.Hardware;

public static class HardwareReport
{
	public static string Build(HardwareInventory inventory, DateTimeOffset generatedAt, bool includePersonal, string? computerName = null, string? userName = null)
	{
		ArgumentNullException.ThrowIfNull(inventory, "inventory");
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("VZN Booster hardware report");
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder2);
		handler.AppendLiteral("Generated: ");
		handler.AppendFormatted(generatedAt.ToLocalTime(), "dd/MM/yyyy HH:mm:ss");
		stringBuilder3.AppendLine(ref handler);
		stringBuilder.AppendLine(includePersonal ? "Personal data: INCLUDED by user choice." : "Personal data: hidden (computer and user names were not included).");
		stringBuilder.AppendLine("Sources: \"reported by the system\" = read from Windows. \"measured\" = measured by the app. \"unavailable\" = not obtained (nothing is estimated).");
		if (includePersonal)
		{
			stringBuilder.AppendLine();
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(20, 1, stringBuilder2);
			handler.AppendLiteral("Computer name: ");
			handler.AppendFormatted(computerName ?? "unavailable");
			stringBuilder4.AppendLine(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(15, 1, stringBuilder2);
			handler.AppendLiteral("Account name: ");
			handler.AppendFormatted(userName ?? "unavailable");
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

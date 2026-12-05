using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using VznBooster.Core.Privacy;

namespace VznBooster.Core.Logging;

public static class LogExporter
{
	private const string Hidden = "******";

	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		WriteIndented = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	public static string ResultText(OperationResult r)
	{
		return r switch
		{
			OperationResult.Success => "Sucesso", 
			OperationResult.Failed => "Falhou", 
			OperationResult.Cancelled => "Cancelada", 
			_ => "Recusada", 
		};
	}

	public static string MaskPersonal(string text, string? userName, string? machineName)
	{
		string text2 = DataMasker.MaskPath(text, userName);
		if (!string.IsNullOrWhiteSpace(machineName) && machineName.Length >= 3)
		{
			text2 = text2.Replace(machineName, "******", StringComparison.OrdinalIgnoreCase);
		}
		return text2;
	}

	public static OperationLogEntry Sanitize(OperationLogEntry e, bool includePersonal, string? userName, string? machineName)
	{
		string userName2 = userName;
		string machineName2 = machineName;
		ArgumentNullException.ThrowIfNull(e, "e");
		if (includePersonal)
		{
			return e;
		}
		bool changed = false;
		List<string> arguments = e.Arguments.Select((string a) => Apply(a) ?? string.Empty).ToList();
		return e with
		{
			Command = Apply(e.Command),
			Arguments = arguments,
			StdOut = Apply(e.StdOut),
			StdErr = Apply(e.StdErr),
			Redacted = (e.Redacted || changed)
		};
		string? Apply(string? v)
		{
			if (string.IsNullOrEmpty(v))
			{
				return v;
			}
			bool changed2;
			string text = LogRedactor.Redact(MaskPersonal(v, userName2, machineName2), out changed2);
			changed |= changed2 || !string.Equals(text, v, StringComparison.Ordinal);
			return text;
		}
	}

	private static string Header(DateTimeOffset generatedAt, bool includePersonal, int count)
	{
		return $"Gerado em: {generatedAt.ToLocalTime():dd/MM/yyyy HH:mm:ss} — {count} registro(s)\n" + (includePersonal ? "Dados pessoais: INCLUÍDOS por escolha do usuário (IPs, MACs e segredos já eram ocultados na gravação)." : "Dados pessoais: ocultados (nome do usuário em caminhos e nome do computador). IPs, MACs e segredos já eram ocultados na gravação.");
	}

	public static string ToText(IReadOnlyList<OperationLogEntry> entries, DateTimeOffset generatedAt, bool includePersonal, string? userName = null, string? machineName = null)
	{
		ArgumentNullException.ThrowIfNull(entries, "entries");
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("VZN Booster — Exportação de logs");
		stringBuilder.AppendLine(Header(generatedAt, includePersonal, entries.Count));
		foreach (OperationLogEntry entry in entries)
		{
			OperationLogEntry operationLogEntry = Sanitize(entry, includePersonal, userName, machineName);
			stringBuilder.AppendLine();
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(15, 5, stringBuilder2);
			handler.AppendLiteral("[");
			handler.AppendFormatted(operationLogEntry.TimestampUtc.ToLocalTime(), "dd/MM/yyyy HH:mm:ss");
			handler.AppendLiteral("] ");
			handler.AppendFormatted(operationLogEntry.Category);
			handler.AppendLiteral(" — ");
			handler.AppendFormatted(operationLogEntry.Operation);
			handler.AppendLiteral(" — ");
			handler.AppendFormatted(ResultText(operationLogEntry.Result));
			handler.AppendLiteral(" — ");
			handler.AppendFormatted(operationLogEntry.Duration.TotalMilliseconds, "0");
			handler.AppendLiteral(" ms");
			stringBuilder3.AppendLine(ref handler);
			if (!string.IsNullOrEmpty(operationLogEntry.Command))
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder4 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder2);
				handler.AppendLiteral("  Comando: ");
				handler.AppendFormatted(operationLogEntry.Command);
				stringBuilder4.AppendLine(ref handler);
			}
			if (operationLogEntry.Arguments.Count > 0)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder5 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder2);
				handler.AppendLiteral("  Parâmetros: ");
				handler.AppendFormatted(string.Join(" | ", operationLogEntry.Arguments));
				stringBuilder5.AppendLine(ref handler);
			}
			int? exitCode = operationLogEntry.ExitCode;
			if (exitCode.HasValue)
			{
				int valueOrDefault = exitCode.GetValueOrDefault();
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder6 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(19, 1, stringBuilder2);
				handler.AppendLiteral("  Código de saída: ");
				handler.AppendFormatted(valueOrDefault);
				stringBuilder6.AppendLine(ref handler);
			}
			if (!string.IsNullOrWhiteSpace(operationLogEntry.StdOut))
			{
				stringBuilder.AppendLine("  Saída: " + operationLogEntry.StdOut.Trim().Replace("\n", "\n    "));
			}
			if (!string.IsNullOrWhiteSpace(operationLogEntry.StdErr))
			{
				stringBuilder.AppendLine("  Erro: " + operationLogEntry.StdErr.Trim().Replace("\n", "\n    "));
			}
			if (operationLogEntry.BackupId != null)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder7 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(22, 1, stringBuilder2);
				handler.AppendLiteral("  Backup relacionado: ");
				handler.AppendFormatted(operationLogEntry.BackupId);
				stringBuilder7.AppendLine(ref handler);
			}
			stringBuilder.AppendLine(operationLogEntry.RestartRequired ? "  Exige reinicialização." : "  Não exige reinicialização.");
			if (operationLogEntry.Redacted)
			{
				stringBuilder.AppendLine("  [dados sensíveis ocultados neste registro]");
			}
		}
		return stringBuilder.ToString();
	}

	public static string ToJson(IReadOnlyList<OperationLogEntry> entries, DateTimeOffset generatedAt, bool includePersonal, string? userName = null, string? machineName = null)
	{
		string userName2 = userName;
		string machineName2 = machineName;
		ArgumentNullException.ThrowIfNull(entries, "entries");
		return JsonSerializer.Serialize(new
		{
			generatedAt = generatedAt.ToString("O"),
			personalDataIncluded = includePersonal,
			note = Header(generatedAt, includePersonal, entries.Count).Split('\n').Last(),
			entries = entries.Select((OperationLogEntry e) => Sanitize(e, includePersonal, userName2, machineName2)).ToList()
		}, Json);
	}
}

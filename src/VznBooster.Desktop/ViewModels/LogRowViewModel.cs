using System;
using System.Collections.Generic;
using VznBooster.Core.Logging;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class LogRowViewModel : ObservableObject
{
	private readonly Func<string, string> _mask;

	private bool _isExpanded;

	public OperationLogEntry Entry { get; }

	public string Time { get; }

	public string Category => Entry.Category;

	public string Operation => Entry.Operation;

	public string ResultKey { get; }

	public string ResultText { get; }

	public string DurationText { get; }

	public RelayCommand ToggleCommand { get; }

	public bool IsExpanded
	{
		get
		{
			return _isExpanded;
		}
		set
		{
			SetProperty(ref _isExpanded, value, "IsExpanded");
		}
	}

	public string Summary => _mask(Entry.StdOut ?? string.Empty);

	public string Detail => _mask(BuildDetail(Entry));

	public LogRowViewModel(OperationLogEntry e, Func<string, string> mask)
	{
		Entry = e;
		_mask = mask;
		Time = e.TimestampUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");
		ResultKey = e.Result.ToString();
		ResultText = LogExporter.ResultText(e.Result);
		DurationText = ((e.Duration.TotalSeconds >= 1.0) ? $"{e.Duration.TotalSeconds:0.0} s" : $"{e.Duration.TotalMilliseconds:0} ms");
		ToggleCommand = new RelayCommand(delegate
		{
			IsExpanded = !IsExpanded;
		});
	}

	public void RefreshText()
	{
		OnPropertyChanged("Summary");
		OnPropertyChanged("Detail");
	}

	private static string BuildDetail(OperationLogEntry e)
	{
		List<string> list = new List<string> { $"Id da operação: {e.Id}" };
		if (!string.IsNullOrEmpty(e.Command))
		{
			list.Add("Comando: " + e.Command);
		}
		if (e.Arguments.Count > 0)
		{
			list.Add("Parâmetros:\n  " + string.Join("\n  ", e.Arguments));
		}
		int? exitCode = e.ExitCode;
		if (exitCode.HasValue)
		{
			int valueOrDefault = exitCode.GetValueOrDefault();
			list.Add($"Código de saída: {valueOrDefault}");
		}
		if (!string.IsNullOrEmpty(e.StdErr))
		{
			list.Add("Erro: " + e.StdErr);
		}
		if (e.BackupId != null)
		{
			list.Add("Backup relacionado: " + e.BackupId + " (veja a seção Restauração)");
		}
		list.Add(e.RestartRequired ? "Exige reinicialização." : "Não exige reinicialização.");
		list.Add(e.Redacted ? "Dados sensíveis foram ocultados neste registro." : "Nenhum dado sensível precisou ser ocultado.");
		return string.Join("\n", list);
	}
}

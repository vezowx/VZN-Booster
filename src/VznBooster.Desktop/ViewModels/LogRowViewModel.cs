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
		List<string> list = new List<string> { $"Operation ID: {e.Id}" };
		if (!string.IsNullOrEmpty(e.Command))
		{
			list.Add("Command: " + e.Command);
		}
		if (e.Arguments.Count > 0)
		{
			list.Add("Parameters:\n  " + string.Join("\n  ", e.Arguments));
		}
		int? exitCode = e.ExitCode;
		if (exitCode.HasValue)
		{
			int valueOrDefault = exitCode.GetValueOrDefault();
			list.Add($"Exit code: {valueOrDefault}");
		}
		if (!string.IsNullOrEmpty(e.StdErr))
		{
			list.Add("Error: " + e.StdErr);
		}
		if (e.BackupId != null)
		{
			list.Add("Related backup: " + e.BackupId + " (see the Restore page)");
		}
		list.Add(e.RestartRequired ? "Requires a restart." : "No restart required.");
		list.Add(e.Redacted ? "Sensitive data was hidden in this entry." : "No sensitive data needed hiding.");
		return string.Join("\n", list);
	}
}

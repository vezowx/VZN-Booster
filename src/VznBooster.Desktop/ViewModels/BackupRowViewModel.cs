using System.Windows.Input;

namespace VznBooster.Desktop.ViewModels;

public sealed class BackupRowViewModel
{
	public string Id { get; }

	public string Time { get; }

	public string Title { get; }

	public string Status { get; }

	public string RiskText { get; }

	public string RestartText { get; }

	public string Details { get; }

	public bool CanRestore { get; }

	public string Note { get; }

	public bool HasNote => Note.Length > 0;

	public ICommand RestoreCommand { get; }

	public BackupRowViewModel(string id, string time, string title, string status, string riskText, string restartText, string details, bool canRestore, string note, ICommand restoreCommand)
	{
		Id = id;
		Time = time;
		Title = title;
		Status = status;
		RiskText = riskText;
		RestartText = restartText;
		Details = details;
		CanRestore = canRestore;
		Note = note;
		RestoreCommand = restoreCommand;
	}
}

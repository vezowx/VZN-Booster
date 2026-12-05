using System.Windows.Input;
using VznBooster.Core.Privacy;
using VznBooster.Core.Startup;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class StartupEntryRow : ObservableObject
{
	private readonly AppServices _services;

	public StartupEntry Entry { get; }

	public ICommand ToggleCommand { get; }

	public string Name => Entry.Name;

	public string SourceText => Entry.SourceText;

	public string PublisherText
	{
		get
		{
			string publisher = Entry.Publisher;
			if (publisher == null || publisher.Length <= 0)
			{
				return "unknown publisher";
			}
			return publisher;
		}
	}

	public string StateText
	{
		get
		{
			if (!Entry.Enabled)
			{
				return "Disabled";
			}
			return "Enabled";
		}
	}

	public string StateKey
	{
		get
		{
			if (!Entry.Enabled)
			{
				return "Disabled";
			}
			return "Enabled";
		}
	}

	public string ActionText
	{
		get
		{
			if (!Entry.Enabled)
			{
				return "Enable";
			}
			return "Disable";
		}
	}

	public bool CanChange => Entry.CanChange;

	public string? Note => Entry.Note;

	public bool HasNote => !string.IsNullOrWhiteSpace(Entry.Note);

	public bool Broken
	{
		get
		{
			if (Entry.ExecutablePath != null)
			{
				return !Entry.ExecutableExists;
			}
			return false;
		}
	}

	public string CommandText => _services.Privacy.Display(SensitiveCategory.FilePath, Entry.Command);

	public StartupEntryRow(StartupEntry entry, AppServices services, ICommand toggleCommand)
	{
		Entry = entry;
		_services = services;
		ToggleCommand = toggleCommand;
	}

	public void RefreshText()
	{
		OnPropertyChanged("CommandText");
	}
}

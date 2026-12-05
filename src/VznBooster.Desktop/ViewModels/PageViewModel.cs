using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public abstract class PageViewModel : ObservableObject
{
	public string Title { get; }

	protected AppServices Services { get; }

	protected PageViewModel(string title, AppServices services)
	{
		Title = title;
		Services = services;
	}

	public virtual void OnActivated()
	{
	}

	public virtual void OnDeactivated()
	{
	}
}

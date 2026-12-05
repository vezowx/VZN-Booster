namespace VznBooster.Desktop.ViewModels;

public sealed class PlaceholderViewModel : PageViewModel
{
	public string Description { get; }

	public string Notice => "This section is not implemented yet. No data is shown, so nothing fictional is presented.";

	public PlaceholderViewModel(string title, string description, AppServices services)
		: base(title, services)
	{
		Description = description;
	}
}

namespace VznBooster.Desktop.ViewModels;

public sealed class PlaceholderViewModel : PageViewModel
{
	public string Description { get; }

	public string Notice => "Esta seção ainda não foi implementada. Nenhum dado é exibido para não apresentar informações fictícias.";

	public PlaceholderViewModel(string title, string description, AppServices services)
		: base(title, services)
	{
		Description = description;
	}
}

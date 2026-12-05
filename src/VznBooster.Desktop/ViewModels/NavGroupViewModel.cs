using System.Collections.Generic;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class NavGroupViewModel : ObservableObject
{
	private readonly string _key;

	public string Title => Loc.T("Nav." + _key);

	public IReadOnlyList<NavItemViewModel> Items { get; }

	public NavGroupViewModel(string key, IReadOnlyList<NavItemViewModel> items)
	{
		_key = key;
		Items = items;
	}

	public void RefreshLanguage()
	{
		OnPropertyChanged("Title");
	}
}

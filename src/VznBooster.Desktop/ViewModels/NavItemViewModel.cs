using System;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class NavItemViewModel : ObservableObject
{
	private readonly Func<PageViewModel> _factory;

	private readonly Action<NavItemViewModel> _onSelected;

	private PageViewModel? _page;

	private bool _isSelected;

	public string Id { get; }

	public string Title => Loc.T("Nav." + Id);

	public string Glyph { get; }

	public PageViewModel Page => _page ?? (_page = _factory());

	public bool IsSelected
	{
		get
		{
			return _isSelected;
		}
		set
		{
			if (SetProperty(ref _isSelected, value, "IsSelected") && value)
			{
				_onSelected(this);
			}
		}
	}

	public NavItemViewModel(string id, string glyph, Func<PageViewModel> factory, Action<NavItemViewModel> onSelected)
	{
		Id = id;
		Glyph = glyph;
		_factory = factory;
		_onSelected = onSelected;
	}

	public void RefreshLanguage()
	{
		OnPropertyChanged("Title");
	}
}

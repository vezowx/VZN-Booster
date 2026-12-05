using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace VznBooster.Desktop.ViewModels;

public sealed class TweakGroupViewModel
{
	public string Title { get; }

	public ObservableCollection<TweakCardViewModel> Cards { get; }

	public TweakGroupViewModel(string title, IEnumerable<TweakCardViewModel> cards)
	{
		Title = title;
		Cards = new ObservableCollection<TweakCardViewModel>(cards);
	}
}

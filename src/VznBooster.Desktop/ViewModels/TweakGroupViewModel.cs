using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace VznBooster.Desktop.ViewModels;

public sealed class TweakGroupViewModel
{
	public string Title { get; }

	public ObservableCollection<TweakCardViewModel> Cards { get; }

	/// <summary>Why the category has no tweak, and where to go instead.</summary>
	public string? Note { get; }

	public bool HasNote => !string.IsNullOrWhiteSpace(Note);

	public TweakGroupViewModel(string title, IEnumerable<TweakCardViewModel> cards, string? note = null)
	{
		Title = title;
		Cards = new ObservableCollection<TweakCardViewModel>(cards);
		Note = note;
	}
}

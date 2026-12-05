using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace VznBooster.Desktop.ViewModels;

public sealed class ToolGroupViewModel
{
	public string Title { get; }

	public ObservableCollection<ToolItem> Items { get; }

	public ToolGroupViewModel(string title, IEnumerable<ToolItem> items)
	{
		Title = title;
		Items = new ObservableCollection<ToolItem>(items);
	}
}

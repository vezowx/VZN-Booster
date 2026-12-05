using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace VznBooster.Desktop.ViewModels;

public sealed class CleanGroupViewModel
{
	public string Title { get; }

	public ObservableCollection<CleanCategoryRow> Rows { get; }

	public CleanGroupViewModel(string title, IEnumerable<CleanCategoryRow> rows)
	{
		Title = title;
		Rows = new ObservableCollection<CleanCategoryRow>(rows);
	}
}

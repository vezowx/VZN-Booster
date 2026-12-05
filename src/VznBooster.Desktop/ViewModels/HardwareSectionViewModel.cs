using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace VznBooster.Desktop.ViewModels;

public sealed class HardwareSectionViewModel
{
	public string Title { get; }

	public ObservableCollection<HardwareRowData> Rows { get; }

	public HardwareSectionViewModel(string title, IEnumerable<HardwareRowData> rows)
	{
		Title = title;
		Rows = new ObservableCollection<HardwareRowData>(rows);
	}
}

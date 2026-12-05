using System;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class FilterOption<T> : ObservableObject
{
	private readonly Action<FilterOption<T>> _onSelected;

	private bool _isSelected;

	public string Label { get; }

	public T Value { get; }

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

	public FilterOption(string label, T value, Action<FilterOption<T>> onSelected, bool selected = false)
	{
		Label = label;
		Value = value;
		_onSelected = onSelected;
		_isSelected = selected;
	}
}

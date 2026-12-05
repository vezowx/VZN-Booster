using System;
using VznBooster.Core.Networking;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class RegionOption : ObservableObject
{
	private readonly Action<RegionOption> _onSelected;

	private bool _isSelected;

	public GameRegion Region { get; }

	public string Name => Region.Name;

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

	public RegionOption(GameRegion region, Action<RegionOption> onSelected)
	{
		Region = region;
		_onSelected = onSelected;
	}
}

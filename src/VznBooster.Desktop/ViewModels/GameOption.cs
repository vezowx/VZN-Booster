using System;
using VznBooster.Core.Networking;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class GameOption : ObservableObject
{
	private readonly Action<GameOption> _onSelected;

	private bool _isSelected;

	public GameProfile Profile { get; }

	public string Name => Profile.Name;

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

	public GameOption(GameProfile profile, Action<GameOption> onSelected)
	{
		Profile = profile;
		_onSelected = onSelected;
	}
}

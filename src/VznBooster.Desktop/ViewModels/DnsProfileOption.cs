using System;
using VznBooster.Core.Dns;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class DnsProfileOption : ObservableObject
{
	private readonly Action<DnsProfileOption> _onSelected;

	private bool _isSelected;

	public DnsProfile Profile { get; }

	public string Label => Profile.Name + " — " + Profile.Variant;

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

	public DnsProfileOption(DnsProfile profile, Action<DnsProfileOption> onSelected)
	{
		Profile = profile;
		_onSelected = onSelected;
	}
}

using System;
using VznBooster.Core.Networking;
using VznBooster.Desktop.Mvvm;

namespace VznBooster.Desktop.ViewModels;

public sealed class DnsAdapterOption : ObservableObject
{
	private readonly Action<DnsAdapterOption> _onSelected;

	private bool _isSelected;

	public NetworkAdapterInfo Info { get; }

	public string Label { get; }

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

	public DnsAdapterOption(NetworkAdapterInfo info, string label, Action<DnsAdapterOption> onSelected)
	{
		Info = info;
		Label = label;
		_onSelected = onSelected;
	}
}

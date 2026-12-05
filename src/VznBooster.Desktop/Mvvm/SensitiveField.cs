using System;
using VznBooster.Core.Privacy;
using VznBooster.Desktop.Localization;
using VznBooster.Desktop.Services;

namespace VznBooster.Desktop.Mvvm;

public sealed class SensitiveField : ObservableObject
{
	private readonly PrivacyService _privacy;

	private readonly SensitiveCategory _category;

	private readonly Func<string?> _raw;

	public RelayCommand ToggleCommand { get; }

	public string Display => _privacy.Display(_category, _raw());

	public string Icon
	{
		get
		{
			if (!_privacy.IsRevealed(_category))
			{
				return "\ue7b3";
			}
			return "\ued1a";
		}
	}

	public string ToolTipText => Loc.T(_privacy.IsRevealed(_category) ? "Common.HideAgain" : "Common.ShowTemporarily");

	public SensitiveField(PrivacyService privacy, SensitiveCategory category, Func<string?> raw)
	{
		_privacy = privacy;
		_category = category;
		_raw = raw;
		ToggleCommand = new RelayCommand(delegate
		{
			_privacy.Toggle(_category);
		});
		_privacy.Changed += Refresh;
		Loc.LanguageChanged += Refresh;
	}

	public void RefreshPublic()
	{
		Refresh();
	}

	private void Refresh()
	{
		OnPropertyChanged("Display");
		OnPropertyChanged("Icon");
		OnPropertyChanged("ToolTipText");
	}
}

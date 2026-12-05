using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using VznBooster.Core.Privacy;
using VznBooster.Core.Settings;

namespace VznBooster.Desktop.Services;

public sealed class PrivacyService
{
	private readonly SettingsService _settings;

	private readonly HashSet<SensitiveCategory> _revealed = new HashSet<SensitiveCategory>();

	private readonly Dictionary<SensitiveCategory, DispatcherTimer> _timers = new Dictionary<SensitiveCategory, DispatcherTimer>();

	public event Action? Changed;

	public PrivacyService(SettingsService settings)
	{
		_settings = settings ?? throw new ArgumentNullException("settings");
		_settings.Changed += delegate
		{
			HideAll();
		};
	}

	public bool IsRevealed(SensitiveCategory category)
	{
		return _revealed.Contains(category);
	}

	private bool ShouldMask(SensitiveCategory category)
	{
		if (_settings.Current.HideSensitiveData)
		{
			return !_revealed.Contains(category);
		}
		return false;
	}

	public void Toggle(SensitiveCategory category)
	{
		if (_revealed.Contains(category))
		{
			Hide(category);
		}
		else
		{
			Reveal(category);
		}
		this.Changed?.Invoke();
	}

	public void HideAll()
	{
		if (_revealed.Count == 0)
		{
			return;
		}
		foreach (SensitiveCategory item in _revealed.ToList())
		{
			Hide(item);
		}
		this.Changed?.Invoke();
	}

	public void OnNavigated()
	{
		if (_settings.Current.RevealMode != RevealMode.KeepForSession)
		{
			HideAll();
		}
	}

	public string Display(SensitiveCategory category, string? raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return string.Empty;
		}
		if (!ShouldMask(category))
		{
			return raw;
		}
		switch (category)
		{
		case SensitiveCategory.IpAddress:
		case SensitiveCategory.Gateway:
		case SensitiveCategory.PublicIp:
			return DataMasker.MaskAddress(raw);
		case SensitiveCategory.MacAddress:
			return DataMasker.MaskMac(raw);
		case SensitiveCategory.FilePath:
			return DataMasker.MaskPath(raw, Environment.UserName);
		default:
			return DataMasker.MaskName(raw);
		}
	}

	private void Reveal(SensitiveCategory category)
	{
		_revealed.Add(category);
		if (_settings.Current.RevealMode == RevealMode.AutoHideAfterDelay)
		{
			StopTimer(category);
			DispatcherTimer dispatcherTimer = new DispatcherTimer
			{
				Interval = TimeSpan.FromSeconds(_settings.Current.RevealSeconds)
			};
			dispatcherTimer.Tick += delegate
			{
				Hide(category);
				this.Changed?.Invoke();
			};
			_timers[category] = dispatcherTimer;
			dispatcherTimer.Start();
		}
	}

	private void Hide(SensitiveCategory category)
	{
		_revealed.Remove(category);
		StopTimer(category);
	}

	private void StopTimer(SensitiveCategory category)
	{
		if (_timers.Remove(category, out DispatcherTimer value))
		{
			value.Stop();
		}
	}
}

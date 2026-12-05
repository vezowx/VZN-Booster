using System;
using VznBooster.Core.Settings;

namespace VznBooster.Desktop.Services;

public sealed class SettingsService
{
	private readonly SettingsStore _store;

	public AppSettings Current { get; private set; }

	public string? LoadWarning { get; }

	public event Action? Changed;

	public SettingsService(SettingsStore store)
	{
		_store = store ?? throw new ArgumentNullException("store");
		Current = store.Load();
		LoadWarning = store.LastLoadWarning;
	}

	public void Update(Func<AppSettings, AppSettings> change)
	{
		AppSettings appSettings = change(Current).Normalize();
		if (!(appSettings == Current))
		{
			_store.Save(appSettings);
			Current = appSettings;
			this.Changed?.Invoke();
		}
	}
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Settings;

public sealed record AppSettings
{
	public bool HideSensitiveData { get; init; } = true;


	public RevealMode RevealMode { get; init; }

	public int RevealSeconds { get; init; } = 30;


	public bool ReduceAnimations { get; init; }

	public bool SmoothScroll { get; init; } = true;


	public bool SidebarCollapsed { get; init; }

	public string Language { get; init; } = "en";


	public bool StartWithWindows { get; init; } = true;


	public bool StartMinimized { get; init; }

	public bool CloseToTray { get; init; }

	public int MonitorIntervalSeconds { get; init; } = 1;


	public string? PreviousPowerPlanGuid { get; init; }

	public IReadOnlyList<CustomGameProfileSetting> CustomGameProfiles { get; init; } = Array.Empty<CustomGameProfileSetting>();


	public UpdateMode UpdateMode { get; init; }

	public static AppSettings Default { get; } = new AppSettings();


	public AppSettings Normalize() => this with
	{
		RevealSeconds = Math.Clamp(RevealSeconds, 5, 300),
		MonitorIntervalSeconds = Math.Clamp(MonitorIntervalSeconds, 1, 10),
		RevealMode = Enum.IsDefined(RevealMode) ? RevealMode : RevealMode.AutoHideAfterDelay,
		UpdateMode = Enum.IsDefined(UpdateMode) ? UpdateMode : UpdateMode.Ask,
		Language = string.IsNullOrWhiteSpace(Language) ? "en" : Language.Trim(),
		CustomGameProfiles = (CustomGameProfiles ?? Array.Empty<CustomGameProfileSetting>())
			.Where(p => p is not null && !string.IsNullOrWhiteSpace(p.Id) && !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Host))
			.Take(20)
			.Select(p => p with { Name = p.Name.Trim()[..Math.Min(p.Name.Trim().Length, 40)], Host = p.Host.Trim() })
			.ToArray()
	};

}

using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tweaker;

/// <summary>
/// The tweak catalog. Rules for every entry:
/// - The registry value is a documented Windows setting (the Settings app, Control Panel or a Microsoft policy), never a guess.
/// - It is reversible: the engine saves the original value (or its absence) and restores it.
/// - It does not touch security features (Defender, firewall, SmartScreen, UAC), Windows Update or services.
/// - It does not promise FPS or latency gains.
/// The order of Changes inside a tweak is part of the backup format. Never reorder or edit it for an existing id:
/// add a new id and mark the old one Retired, so older backups can still be restored.
/// </summary>
public static class TweakCatalog
{
	public const string Performance = "Performance";
	public const string CpuScheduling = "CPU and scheduling";
	public const string Memory = "Memory";
	public const string Gaming = "Gaming";
	public const string WindowsUi = "Windows UI";
	public const string Privacy = "Privacy";
	public const string BackgroundServices = "Background services";
	public const string Startup = "Startup";
	public const string Storage = "Storage";
	public const string Network = "Network";
	public const string Power = "Power";
	public const string Responsiveness = "Responsiveness";

	public static IReadOnlyList<string> CategoryOrder { get; } = new[]
	{
		Performance, CpuScheduling, Memory, Gaming, WindowsUi, Privacy,
		BackgroundServices, Startup, Storage, Network, Power, Responsiveness
	};

	/// <summary>
	/// Why a category has no registry tweak. These areas are covered by measured tools elsewhere in the app,
	/// or the popular registry tweaks for them are undocumented or have no measurable effect.
	/// </summary>
	public static IReadOnlyDictionary<string, string> CategoryNotes { get; } = new Dictionary<string, string>
	{
		[Performance] = "Windows has no documented global \"performance\" switch. Use the Performance page: the power plan and memory tools there measure before and after.",
		[CpuScheduling] = "Processor scheduling already favors foreground programs on Windows desktops. Common tweaks such as Win32PrioritySeparation values or turning off power throttling through the registry are not documented by Microsoft, so they are not offered.",
		[Memory] = "Paging, prefetch and large system cache tweaks are undocumented or can make things slower. Use Performance > Free memory, which reports the measured result.",
		[Startup] = "Manage startup programs on the Startup page. Every change there is reversible.",
		[Storage] = "Use the Cleaner page. It previews sizes before deleting and never touches personal files or browser profiles.",
		[Network] = "Use the Network page for DNS, diagnostics and repairs. Registry tweaks such as NetworkThrottlingIndex or turning off Nagle are not documented to lower game latency, so they are not offered.",
		[Power] = "Use the power plan controls on the Performance page. The previous plan is saved and can be restored.",
	};

	/// <summary>Categories with no registry tweak. See <see cref="CategoryNotes"/> for the reason.</summary>
	public static IReadOnlyList<string> UnavailableCategories => CategoryNotes.Keys.ToArray();

	/// <summary>Every definition, retired ones included. The UI shows <see cref="Visible"/>.</summary>
	public static IReadOnlyList<TweakDefinition> All { get; }

	public static IReadOnlyList<TweakDefinition> Visible => All.Where(t => !t.Retired).ToArray();

	public static IReadOnlyList<TweakProfile> Profiles { get; }

	public static TweakDefinition? Find(string id) => All.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal));

	private const string SettingsPrivacyDoc = "https://learn.microsoft.com/windows/privacy/manage-connections-from-windows-operating-system-components-to-microsoft-services";

	private static RegistryChange D(string key, string name, string value) => new(key, name, RegKind.DWord, value);

	private static RegistryChange S(string key, string name, string value) => new(key, name, RegKind.String, value);

	static TweakCatalog()
	{
		const string Advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
		const string Cdm = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

		All = new TweakDefinition[]
		{
			// ---------------- Gaming ----------------
			new("gaming.gamemode", "Game Mode", Gaming,
				"Keeps Windows Game Mode explicitly on.",
				@"Sets AutoGameModeEnabled = 1 and AllowAutoGameMode = 1 in HKCU\Software\Microsoft\GameBar. This is the switch in Settings > Gaming > Game Mode.",
				"Make sure the built-in game prioritization is on.",
				"Game Mode gives the foreground game priority and pauses some background work, such as Windows Update installs and driver installs, during play. The gain depends on the game and hardware and is not guaranteed.",
				"Modest PCs with many background programs running during games.",
				"In rare cases Game Mode causes stutter in a specific game. Undo the tweak to return to the previous state.",
				TweakRisk.Low, TweakBenefit.Expected, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", "1"), D(@"Software\Microsoft\GameBar", "AllowAutoGameMode", "1") },
				CompatibilityNote: "Game Mode is on by default in recent Windows builds. When the value is missing Windows uses its default, so this tweak only makes the choice explicit."),

			new("gaming.gamedvr", "Background recording (game capture)", Gaming,
				"Turns off continuous background recording of clips by Xbox Game Bar.",
				@"Sets GameDVR_Enabled = 0 in HKCU\System\GameConfigStore and AppCaptureEnabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR. This is the ""Record what happened"" and capture switch in Settings > Gaming > Captures.",
				"Stop background capture while you play.",
				"Removes the cost of keeping a rolling video buffer. The FPS impact is usually small and depends on the hardware.",
				"You don't use Game Bar clip capture.",
				"Game Bar stops recording clips (\"record the last minutes\"). Recorders from other programs keep working. Restart open games to apply.",
				TweakRisk.Low, TweakBenefit.Expected, RestartRequirement.None,
				new[] { D(@"System\GameConfigStore", "GameDVR_Enabled", "0"), D(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", "0") }),

			new("gaming.fullscreenoptimizations", "Fullscreen optimizations", Gaming,
				"Turns off Windows fullscreen optimizations for games globally.",
				@"Sets GameDVR_FSEBehavior = 2 in HKCU\System\GameConfigStore. Per game, the same option is in the executable's Properties > Compatibility tab.",
				"Compare a game's behavior with classic exclusive fullscreen.",
				"Helps some games with capture or Alt+Tab problems and hurts others. The result depends on the game and hardware.",
				"Only to test games that stutter or misbehave in fullscreen.",
				"Alt+Tab, overlays and screen capture can behave differently, and some games lose performance. Undo it if you notice no improvement.",
				TweakRisk.Moderate, TweakBenefit.Expected, RestartRequirement.None,
				new[] { D(@"System\GameConfigStore", "GameDVR_FSEBehavior", "2") }),

			new("gaming.mouseprecision", "Mouse acceleration (enhance pointer precision)", Gaming,
				"Turns off pointer acceleration so cursor movement matches hand movement.",
				@"Sets MouseSpeed, MouseThreshold1 and MouseThreshold2 to ""0"" in HKCU\Control Panel\Mouse. This equals clearing ""Enhance pointer precision"" in Mouse Properties.",
				"Keep the same ratio between physical movement and cursor travel, which helps muscle memory.",
				"Changes consistency and control. It does not reduce mouse latency.",
				"Players who prefer aiming without Windows acceleration. Games that use raw input ignore this setting.",
				"The cursor feels slower or different outside games. Sign out and back in so every program picks up the change.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { S(@"Control Panel\Mouse", "MouseSpeed", "0"), S(@"Control Panel\Mouse", "MouseThreshold1", "0"), S(@"Control Panel\Mouse", "MouseThreshold2", "0") }),

			// ---------------- Windows UI ----------------
			new("ui.transparency", "Transparency effects", WindowsUi,
				"Turns off transparency in Start, the taskbar and windows.",
				@"Sets EnableTransparency = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize. This is Settings > Personalization > Colors > Transparency effects.",
				"A solid interface and slightly less GPU work on modest PCs.",
				"Mostly visual. GPU savings on weak integrated graphics are small and not reliably measurable.",
				"PCs with a weak integrated GPU, or when you prefer solid surfaces.",
				"Start, the taskbar and windows lose the translucent effect.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", "0") }),

			new("ui.minanimate", "Minimize and maximize animation", WindowsUi,
				"Turns off the window animation when minimizing and maximizing.",
				@"Sets MinAnimate = ""0"" (string) in HKCU\Control Panel\Desktop\WindowMetrics. This is ""Animate windows when minimizing and maximizing"" in Performance Options.",
				"Windows respond without waiting for the animation.",
				"Behavioral. The sense of speed varies from person to person.",
				"You prefer a more direct interface.",
				"Windows minimize and maximize without animation, which feels abrupt to some people. Sign out and back in to apply.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { S(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0") }),

			new("ui.taskbaranimations", "Taskbar animations", WindowsUi,
				"Turns off taskbar animations.",
				@"Sets TaskbarAnimations = 0 in HKCU\" + Advanced + @". This is ""Animations in the taskbar"" in Performance Options.",
				"A taskbar that responds without motion.",
				"Mostly visual. No performance gain is promised.",
				"You prefer less motion.",
				"The taskbar loses some animations. Sign out and back in, or restart Explorer, to apply.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { D(Advanced, "TaskbarAnimations", "0") }),

			new("ui.dragfullwindows", "Show window contents while dragging", WindowsUi,
				"Shows only an outline while you drag a window.",
				@"Sets DragFullWindows = ""0"" (string) in HKCU\Control Panel\Desktop. This is ""Show window contents while dragging"" in Performance Options.",
				"Less redraw work while moving windows.",
				"Lighter dragging on very modest GPUs. The benefit varies.",
				"Old PCs, or when dragging windows stutters.",
				"You see an outline instead of the window while dragging. Sign out and back in to apply.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { S(@"Control Panel\Desktop", "DragFullWindows", "0") }),

			new("ui.listviewalphaselect", "Translucent selection rectangle", WindowsUi,
				"Turns off the translucent selection box in File Explorer.",
				@"Sets ListviewAlphaSelect = 0 in HKCU\" + Advanced + @". This is ""Show translucent selection rectangle"" in Performance Options.",
				"Simpler visuals in File Explorer.",
				"Visual only. No measurable performance gain is promised.",
				"You prefer a solid selection box.",
				"The selection box loses its translucent fill. Sign out and back in, or restart Explorer, to apply.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { D(Advanced, "ListviewAlphaSelect", "0") }),

			new("ui.fileextensions", "Show file name extensions", WindowsUi,
				"Shows extensions such as .exe and .pdf in File Explorer.",
				@"Sets HideFileExt = 0 in HKCU\" + Advanced + @". This is View > Show > File name extensions in File Explorer.",
				"See the real type of every file.",
				"No performance effect. It makes disguised files such as \"invoice.pdf.exe\" easy to spot.",
				"Always useful, and recommended if you open files from email or downloads.",
				"File names are longer, and renaming a file can change its extension by mistake. Windows asks before it does.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(Advanced, "HideFileExt", "0") }),

			// ---------------- Privacy ----------------
			new("privacy.adid", "Advertising ID", Privacy,
				"Stops apps from using your account's advertising ID.",
				@"Sets Enabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo. This is Settings > Privacy > General > ""Let apps show me personalized ads by using my advertising ID"".",
				"Less ad tracking across apps.",
				"Privacy only, no performance effect. Ads keep appearing, less targeted.",
				"You prefer less ad personalization.",
				"Apps stop using the ID for personalized ads. No Windows feature stops working.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", "0") },
				Source: SettingsPrivacyDoc),

			new("privacy.tailored", "Tailored experiences", Privacy,
				"Stops Windows from using diagnostic data for personalized tips and ads.",
				@"Sets TailoredExperiencesWithDiagnosticDataEnabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\Privacy. This is Settings > Privacy > Diagnostics & feedback > Tailored experiences.",
				"Less personalization based on diagnostic data.",
				"Privacy only, no performance effect. It does not turn off telemetry itself.",
				"You prefer less personalized Windows suggestions.",
				"Windows tips, suggestions and ads become less personalized.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", "0") }),

			// Retired: the 1.5.x build wrote DisableSearchBoxSuggestions under ...\CurrentVersion\Search,
			// where Windows does not read it. Kept only so those backups can be restored. Replaced by privacy.websearch.
			new("privacy.searchsuggestions", "Web results in Start search (old version)", Privacy,
				"Old version of the web search tweak. Undo it, then apply the new one.",
				@"Sets BingSearchEnabled = 0 and DisableSearchBoxSuggestions = 1 in HKCU\Software\Microsoft\Windows\CurrentVersion\Search. The second value has no effect in that key.",
				"Restore backups made by older versions.",
				"Only BingSearchEnabled had an effect.",
				"Only to undo a change made by an older version.",
				"None beyond the new version.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", "0"), D(@"Software\Microsoft\Windows\CurrentVersion\Search", "DisableSearchBoxSuggestions", "1") },
				Retired: true),

			new("privacy.websearch", "Web results in Start search", Privacy,
				"Keeps Start menu search local: no Bing results or web suggestions.",
				@"Sets BingSearchEnabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\Search and the user policy DisableSearchBoxSuggestions = 1 in HKCU\Software\Policies\Microsoft\Windows\Explorer.",
				"Search only your PC and stop sending what you type in Start to Bing.",
				"Privacy and behavior. Not a performance tweak.",
				"You don't use web results in Windows search.",
				"Start search stops showing web results and suggestions. The policy also hides recent search entries in the File Explorer search box.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.SignOut,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", "0"), D(@"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", "1") },
				MinBuild: 19041,
				CompatibilityNote: "Windows 10 version 2004 or later and Windows 11. Some Windows 11 builds honor only one of the two values. The tweak sets both."),

			new("privacy.toastnotifications", "App notifications", Privacy,
				"Turns off pop-up notifications from apps for your account.",
				@"Sets ToastEnabled = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\PushNotifications. This is the main switch in Settings > System > Notifications.",
				"Fewer interruptions.",
				"Behavioral. No FPS or performance gain is promised.",
				"During games, or when you prefer no pop-ups.",
				"You can miss important app alerts, messages and reminders. Undo restores the previous setting.",
				TweakRisk.Moderate, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", "0") }),

			// Earlier versions labeled this value as "Start menu suggestions". 338389 is the
			// "Get tips and suggestions when using Windows" switch. The id stays for backup compatibility.
			new("privacy.startsuggestions", "Tips and suggestions notifications", Privacy,
				"Stops Windows from showing tips, tricks and suggestions as you use it.",
				@"Sets SubscribedContent-338389Enabled = 0 in HKCU\" + Cdm + @". This is ""Get tips and suggestions when using Windows"" in Settings > System > Notifications.",
				"Fewer promotional and tip notifications.",
				"Privacy and preference. No performance effect.",
				"You already know Windows and don't want tips.",
				"Windows stops showing tips. Installed apps are not removed.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(Cdm, "SubscribedContent-338389Enabled", "0") }),

			new("privacy.languagelist", "Language list for websites", Privacy,
				"Stops websites from reading your language list to show local content.",
				@"Sets HttpAcceptLanguageOptOut = 1 in HKCU\Control Panel\International\User Profile. This is ""Let websites show me locally relevant content by accessing my language list"" in Settings > Privacy > General.",
				"Share less about you with websites.",
				"Privacy only. No performance effect.",
				"You prefer sites not to tailor content by your language list.",
				"Some sites show content in a default language until you choose one.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(@"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", "1") },
				Source: SettingsPrivacyDoc),

			new("privacy.trackapplaunches", "App launch tracking", Privacy,
				"Stops Windows from tracking app launches to improve Start and search.",
				@"Sets Start_TrackProgs = 0 in HKCU\" + Advanced + @". This is ""Let Windows improve Start and search results by tracking app launches"" in Settings > Privacy > General.",
				"Keep a local history of which apps you open out of Start and search.",
				"Privacy only. No performance effect.",
				"You don't use the \"Most used\" list in Start.",
				"The \"Most used\" apps list in Start stays empty, and search results are less personalized.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(Advanced, "Start_TrackProgs", "0") },
				Source: SettingsPrivacyDoc),

			new("privacy.onlinespeech", "Online speech recognition", Privacy,
				"Turns off cloud-based speech recognition for your account.",
				@"Sets HasAccepted = 0 in HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy. This is Settings > Privacy > Speech > Online speech recognition.",
				"Keep your voice off Microsoft's speech service.",
				"Privacy only. No performance effect.",
				"You don't use voice typing or voice commands.",
				"Voice typing (Win+H), Cortana voice input and other apps that use online speech stop working. Offline speech recognition in Windows Speech Recognition is not affected.",
				TweakRisk.Low, TweakBenefit.NotMeasurable, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", "0") },
				Source: SettingsPrivacyDoc),

			// ---------------- Background services ----------------
			new("privacy.bgapps", "Microsoft Store apps in the background", BackgroundServices,
				"Stops Store apps from running in the background (Windows 10).",
				@"Sets GlobalUserDisabled = 1 in HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications and BackgroundAppGlobalToggle = 0 in HKCU\Software\Microsoft\Windows\CurrentVersion\Search, the values used by the Windows 10 Settings page. Windows services are not touched.",
				"Less activity from Store apps when they are closed.",
				"Expected and situational: fewer background tasks and, on laptops, possibly longer battery life. Not measured on this PC.",
				"PCs with many Store apps and few resources.",
				"Store apps stop updating tiles, syncing and receiving notifications in the background. Mail, Calendar and Store messengers can deliver alerts late.",
				TweakRisk.Moderate, TweakBenefit.Expected, RestartRequirement.None,
				new[] { D(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", "1"), D(@"Software\Microsoft\Windows\CurrentVersion\Search", "BackgroundAppGlobalToggle", "0") },
				MaxBuild: 21999,
				CompatibilityNote: "Windows 10 only. Windows 11 sets this permission per app, in each app's advanced options."),

			// ---------------- Responsiveness ----------------
			new("ui.menudelay", "Submenu open delay", Responsiveness,
				"Cuts the delay before submenus open from 400 ms (default) to 100 ms.",
				@"Sets MenuShowDelay = ""100"" (string) in HKCU\Control Panel\Desktop. This is the value behind SPI_SETMENUSHOWDELAY.",
				"Menus react faster when you hover.",
				"Behavioral: submenus open sooner.",
				"Menus feel slow to open.",
				"Submenus can open by accident when you move the mouse quickly. Sign out and back in to apply.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { S(@"Control Panel\Desktop", "MenuShowDelay", "100") }),

			new("gaming.keyboardrepeat", "Keyboard repeat response", Responsiveness,
				"Shortens the wait before a held key repeats and raises the repeat rate.",
				@"Sets KeyboardDelay = ""0"" and KeyboardSpeed = ""31"" in HKCU\Control Panel\Keyboard. These are the shortest delay and fastest rate in Keyboard Properties.",
				"Make held keys repeat sooner, useful in menus and text.",
				"Changes key repeat only. It does not change the first keypress latency or the keyboard polling rate.",
				"You want faster repeat when holding a key.",
				"Characters repeat sooner than you expect. This is not an input lag tweak.",
				TweakRisk.Low, TweakBenefit.Visual, RestartRequirement.SignOut,
				new[] { S(@"Control Panel\Keyboard", "KeyboardDelay", "0"), S(@"Control Panel\Keyboard", "KeyboardSpeed", "31") }),
		};

		Profiles = new TweakProfile[]
		{
			new("balanced", "Balanced", "Simple, low-risk tweaks: explicit Game Mode, visible file extensions and less ad personalization.",
				new[] { "gaming.gamemode", "ui.fileextensions", "privacy.adid", "privacy.tailored" }),
			new("gaming", "Gaming", "Less background activity during games. Does not touch Defender, the firewall or updates, and promises no FPS or ping gains.",
				new[] { "gaming.gamemode", "gaming.gamedvr", "privacy.bgapps" }),
			new("privacy", "Privacy", "Less personalization and fewer data-sharing switches. No security features are changed.",
				new[] { "privacy.adid", "privacy.tailored", "privacy.websearch", "privacy.languagelist", "privacy.trackapplaunches", "privacy.startsuggestions" }),
			new("lowbackground", "Low background interference", "Less capture, personalization and background app activity.",
				new[] { "gaming.gamedvr", "privacy.adid", "privacy.tailored", "privacy.bgapps" }),
			new("custom", "Custom", "Pick the tweaks you want by hand.", Array.Empty<string>()),
		};
	}
}

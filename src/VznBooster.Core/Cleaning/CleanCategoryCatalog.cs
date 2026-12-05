using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VznBooster.Core.Cleaning;

public static class CleanCategoryCatalog
{
	private static readonly (string Key, string Name, string[] UserData)[] Chromium = new(string, string, string[])[4]
	{
		("chrome", "Google Chrome", new string[3] { "Google", "Chrome", "User Data" }),
		("edge", "Microsoft Edge", new string[3] { "Microsoft", "Edge", "User Data" }),
		("brave", "Brave", new string[3] { "BraveSoftware", "Brave-Browser", "User Data" }),
		("vivaldi", "Vivaldi", new string[2] { "Vivaldi", "User Data" })
	};

	private static readonly string[] ChromiumCacheDirs = new string[3] { "Cache", "Code Cache", "GPUCache" };

	private const string ShaderNote = "Shader caches are rebuilt: games and programs can take longer to start or stutter on the first run after cleaning, until the cache is rebuilt.";

	public static IReadOnlyList<CleanCategory> Build(CleanEnvironment env)
	{
		ArgumentNullException.ThrowIfNull(env, "env");
		string localAppData = env.LocalAppData;
		_ = env.RoamingAppData;
		_ = env.ProgramFilesX86;
		List<CleanCategory> list = new List<CleanCategory>();
		list.Add(new CleanCategory("temp.user", "User temporary files", "Contents of the user's TEMP folder.", Safe(env.UserTemp), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: true));
		list.Add(new CleanCategory("temp.windows", "Windows temporary files", "Contents of Windows\\Temp. Deleting usually requires administrator rights. Without them, protected items are skipped.", Safe(Combine(env.WindowsDir, "Temp")), "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false));
		list.Add(new CleanCategory("cache.thumbnails", "Thumbnail cache", "Explorer thumbcache files. Windows recreates them. Explorer can keep them in use.", Safe(Combine(localAppData, "Microsoft", "Windows", "Explorer")), "thumbcache_*.db", Recursive: false, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Windows cache"));
		list.Add(new CleanCategory("cache.shaders", "DirectX shader cache", "Rebuildable, but games can take longer to open next time while the cache is rebuilt.", Safe(Combine(localAppData, "D3DSCache")), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Windows cache"));
		list.Add(new CleanCategory("cache.inetcache", "Windows web content cache", "Temporary internet files (INetCache) used by Windows components. They are recreated when needed.", Safe(Combine(localAppData, "Microsoft", "Windows", "INetCache")), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Windows cache"));
		AddBrowsers(list, localAppData);
		AddGpuCaches(list, env);
		AddGaming(list, env);
		AddApps(list, env);
		AddSystem(list, env, localAppData);
		AddAdvanced(list, env);
		return list;
	}

	private static void AddBrowsers(List<CleanCategory> list, string local)
	{
		(string, string, string[])[] chromium = Chromium;
		for (int i = 0; i < chromium.Length; i++)
		{
			(string, string, string[]) tuple = chromium[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			string[] item3 = tuple.Item3;
			string path = Combine(local, item3);
			if (!Directory.Exists(path))
			{
				continue;
			}
			foreach (string profile in Directory.EnumerateDirectories(path).OrderBy<string, string>((string p) => p, StringComparer.OrdinalIgnoreCase))
			{
				string fileName = Path.GetFileName(profile);
				if (!(fileName != "Default") || fileName.StartsWith("Profile ", StringComparison.Ordinal))
				{
					List<string> roots = ChromiumCacheDirs.Select((string sub) => Path.Combine(profile, sub)).Where(Directory.Exists).ToList();
					AddBrowser(list, item, item2, fileName, roots);
				}
			}
		}
		string path2 = Combine(local, "Mozilla", "Firefox", "Profiles");
		if (!Directory.Exists(path2))
		{
			return;
		}
		foreach (string item4 in Directory.EnumerateDirectories(path2).OrderBy<string, string>((string p) => p, StringComparer.OrdinalIgnoreCase))
		{
			string text = Path.Combine(item4, "cache2");
			if (Directory.Exists(text))
			{
				AddBrowser(list, "firefox", "Mozilla Firefox", Path.GetFileName(item4), new List<string> { text });
			}
		}
	}

	private static void AddGpuCaches(List<CleanCategory> list, CleanEnvironment env)
	{
		string local = env.LocalAppData;
		IReadOnlyList<string> readOnlyList = Existing(new string[3] { "DXCache", "GLCache", "ComputeCache" }.Select((string s) => Combine(local, "NVIDIA", s)));
		if (readOnlyList.Count > 0)
		{
			list.Add(new CleanCategory("gpu.nvidia.user", "NVIDIA shader cache (user)", "DXCache, GLCache and ComputeCache from the NVIDIA driver. Shader caches are rebuilt: games and programs can take longer to start or stutter on the first run after cleaning, until the cache is rebuilt.", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Graphics driver caches"));
		}
		IReadOnlyList<string> readOnlyList2 = Existing(new string[1] { Combine(env.CommonAppData, "NVIDIA Corporation", "NV_Cache") });
		if (readOnlyList2.Count > 0)
		{
			list.Add(new CleanCategory("gpu.nvidia.system", "NVIDIA NV_Cache (system)", "Shared NVIDIA driver shader cache in ProgramData. Requires administrator. Shader caches are rebuilt: games and programs can take longer to start or stutter on the first run after cleaning, until the cache is rebuilt.", readOnlyList2, "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Graphics driver caches"));
		}
		IReadOnlyList<string> readOnlyList3 = Existing(new string[3] { "DxCache", "GLCache", "VkCache" }.Select((string s) => Combine(local, "AMD", s)));
		if (readOnlyList3.Count > 0)
		{
			list.Add(new CleanCategory("gpu.amd", "AMD shader caches", "DxCache, GLCache and VkCache from the AMD driver. Shader caches are rebuilt: games and programs can take longer to start or stutter on the first run after cleaning, until the cache is rebuilt.", readOnlyList3, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Graphics driver caches"));
		}
		IReadOnlyList<string> readOnlyList4 = Existing(new string[1] { Combine(local, "Intel", "ShaderCache") });
		if (readOnlyList4.Count > 0)
		{
			list.Add(new CleanCategory("gpu.intel", "Intel shader cache", "Intel graphics driver shader cache. Shader caches are rebuilt: games and programs can take longer to start or stutter on the first run after cleaning, until the cache is rebuilt.", readOnlyList4, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Graphics driver caches"));
		}
	}

	private static void AddGaming(List<CleanCategory> list, CleanEnvironment env)
	{
		string localAppData = env.LocalAppData;
		string first = Combine(env.ProgramFilesX86, "Steam");
		IReadOnlyList<string> readOnlyList = Existing(new string[1] { Combine(first, "appcache", "httpcache") });
		if (readOnlyList.Count > 0)
		{
			list.Add(new CleanCategory("steam.httpcache", "Steam web cache (httpcache)", "Store and library page and image cache. Steam recreates it. Games, saves and downloads are not touched.", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Close Steam before cleaning.", SelectedByDefault: false, "Applications", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { "steam" }));
		}
		IReadOnlyList<string> readOnlyList2 = Existing(new string[1] { Combine(first, "steamapps", "shadercache") });
		if (readOnlyList2.Count > 0)
		{
			list.Add(new CleanCategory("steam.shadercache", "Steam game shader cache", "Precompiled shaders for every game (can take several GB). Shader caches are rebuilt: games and programs can take longer to start or stutter on the first run after cleaning, until the cache is rebuilt.", readOnlyList2, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Close Steam before cleaning.", SelectedByDefault: false, "Applications", CleanRisk.Moderate, "Each game recompiles its shaders on the next run, so the first session after cleaning can stutter or take longer to open. This does not improve FPS or ping. Use it only to free space or fix a corrupted shader cache.", IsRecycleBin: false, new string[1] { "steam" }));
		}
		string text = Combine(localAppData, "EpicGamesLauncher", "Saved");
		List<string> list2 = new List<string>();
		list2.Add(Combine(text, "webcache"));
		list2.Add(Combine(text, "webcache_443"));
		list2.Add(Combine(text, "webcache_4147"));
		List<string> list3 = list2;
		if (Directory.Exists(text))
		{
			try
			{
				list3.AddRange(Directory.EnumerateDirectories(text, "webcache*", SearchOption.TopDirectoryOnly));
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
		}
		IReadOnlyList<string> readOnlyList3 = Existing(list3.Distinct<string>(StringComparer.OrdinalIgnoreCase));
		if (readOnlyList3.Count > 0)
		{
			list.Add(new CleanCategory("epic.webcache", "Epic Games Launcher — cache web", "Store interface cache. The launcher recreates it. Detects webcache* variants and does not touch installed games or saves.", readOnlyList3, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Close the Epic Games Launcher before cleaning.", SelectedByDefault: false, "Applications", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { "EpicGamesLauncher" }));
		}
	}

	private static void AddApps(List<CleanCategory> list, CleanEnvironment env)
	{
		string roaming = env.RoamingAppData;
		(string, string, string)[] array = new(string, string, string)[3]
		{
			("discord", "Discord", "Discord"),
			("discordptb", "Discord PTB", "DiscordPTB"),
			("discordcanary", "Discord Canary", "DiscordCanary")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, string) tuple = array[i];
			string folder = tuple.Item1;
			string item = tuple.Item2;
			string item2 = tuple.Item3;
			IReadOnlyList<string> readOnlyList = Existing(ChromiumCacheDirs.Select((string s) => Combine(roaming, folder, s)));
			if (readOnlyList.Count != 0)
			{
				list.Add(new CleanCategory("app." + folder, item + " — caches", "Cache, Code Cache and GPUCache folders. Messages, servers, sign-in and settings are not removed.", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Close " + item + " before cleaning.", SelectedByDefault: false, "Applications", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { item2 }));
			}
		}
		IReadOnlyList<string> readOnlyList2 = Existing(new string[3] { "Cache", "Code Cache", "GPUCache" }.Select((string s) => Combine(roaming, "Microsoft", "Teams", s)));
		if (readOnlyList2.Count > 0)
		{
			list.Add(new CleanCategory("app.teams", "Microsoft Teams (classic) caches", "Classic Teams caches. Account, chats and files are not removed. New Teams (packaged) is not covered in this version.", readOnlyList2, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Close Teams before cleaning.", SelectedByDefault: false, "Applications", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { "Teams" }));
		}
	}

	private static void AddSystem(List<CleanCategory> list, CleanEnvironment env, string local)
	{
		string local2 = local;
		CleanEnvironment env2 = env;
		list.Add(new CleanCategory("sys.recyclebin", "Recycle Bin", "Empties the Recycle Bin on all drives.", Array.Empty<string>(), "*", Recursive: false, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "System and storage", CleanRisk.Moderate, "Items in the Recycle Bin are deleted permanently and cannot be restored. The operation cannot be stopped once it starts.", IsRecycleBin: true));
		list.Add(new CleanCategory("sys.deliveryopt", "Delivery Optimization cache", "Update files downloaded for sharing (Delivery Optimization). Windows downloads them again if needed. Requires administrator.", Safe(Combine(env2.WindowsDir, "ServiceProfiles", "NetworkService", "AppData", "Local", "Microsoft", "Windows", "DeliveryOptimization", "Cache")), "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "System and storage"));
		list.Add(new CleanCategory("diag.wer.user", "Windows Error Reporting (user)", "Error reports already sent or queued for the user (WER).", SafeMany(new string[3] { "ReportArchive", "ReportQueue", "Temp" }.Select((string s) => Combine(local2, "Microsoft", "Windows", "WER", s))), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "System and storage"));
		list.Add(new CleanCategory("diag.wer.system", "Windows Error Reporting (system)", "System error reports in ProgramData. Requires administrator.", SafeMany(new string[2] { "ReportArchive", "ReportQueue" }.Select((string s) => Combine(env2.CommonAppData, "Microsoft", "Windows", "WER", s))), "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "System and storage"));
		list.Add(new CleanCategory("diag.crashdumps", "Application crash dumps", ".dmp files created when applications crash (user CrashDumps folder).", Safe(Combine(local2, "CrashDumps")), "*.dmp", Recursive: false, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "System and storage", CleanRisk.Moderate, "These files are used to investigate application crashes. Once removed, past crashes cannot be analyzed."));
		list.Add(new CleanCategory("diag.minidump", "Windows minidumps", ".dmp files from serious failures (blue screens) in Windows\\Minidump. Requires administrator.", Safe(Combine(env2.WindowsDir, "Minidump")), "*.dmp", Recursive: false, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "System and storage", CleanRisk.Moderate, "These files are used to diagnose blue screens. Once removed, past failures cannot be analyzed."));
	}

	private static void AddAdvanced(List<CleanCategory> list, CleanEnvironment env)
	{
		list.Add(new CleanCategory("adv.prefetch", "Windows Prefetch", ".pf files in Windows\\Prefetch. Only .pf files. No other folder or file is touched. Requires administrator.", Safe(Combine(env.WindowsDir, "Prefetch")), "*.pf", Recursive: false, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Advanced cleaning", CleanRisk.Advanced, "Prefetch is part of how Windows speeds up application loading. Routine cleaning is usually NOT recommended: the first launches after cleaning tend to be slower until Windows rebuilds this data. It does not raise FPS or lower ping."));
	}

	private static void AddBrowser(List<CleanCategory> list, string key, string browser, string profile, List<string> roots)
	{
		IReadOnlyList<string> readOnlyList = SafeMany(roots);
		if (readOnlyList.Count != 0)
		{
			list.Add(new CleanCategory("browser." + key + "." + profile, browser + ", profile " + profile, "Cache only (does not remove passwords, cookies, sessions, history, bookmarks or extensions).", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Close " + browser + " before cleaning.", SelectedByDefault: false, "Browsers"));
		}
	}

	private static string Combine(string first, params string[] rest)
	{
		if (!string.IsNullOrWhiteSpace(first))
		{
			return Path.Combine(new string[1] { first }.Concat(rest).ToArray());
		}
		return string.Empty;
	}

	private static IReadOnlyList<string> Safe(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return Array.Empty<string>();
		}
		string text = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
		string pathRoot = Path.GetPathRoot(text);
		if (pathRoot == null || !(Path.TrimEndingDirectorySeparator(pathRoot) == text))
		{
			return new string[1] { text };
		}
		return Array.Empty<string>();
	}

	private static IReadOnlyList<string> SafeMany(IEnumerable<string> paths)
	{
		return paths.SelectMany(Safe).ToList();
	}

	private static IReadOnlyList<string> Existing(IEnumerable<string> paths)
	{
		return SafeMany(paths).Where(Directory.Exists).ToList();
	}
}

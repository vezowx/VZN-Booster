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

	private const string ShaderNote = "Caches de shader são reconstruídos: jogos e programas podem demorar mais ou engasgar na primeira execução após a limpeza, até o cache ser refeito.";

	public static IReadOnlyList<CleanCategory> Build(CleanEnvironment env)
	{
		ArgumentNullException.ThrowIfNull(env, "env");
		string localAppData = env.LocalAppData;
		_ = env.RoamingAppData;
		_ = env.ProgramFilesX86;
		List<CleanCategory> list = new List<CleanCategory>();
		list.Add(new CleanCategory("temp.user", "Arquivos temporários do usuário", "Conteúdo da pasta TEMP do usuário.", Safe(env.UserTemp), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: true));
		list.Add(new CleanCategory("temp.windows", "Arquivos temporários do Windows", "Conteúdo de Windows\\Temp. A exclusão costuma exigir administrador; sem ele, itens protegidos são ignorados.", Safe(Combine(env.WindowsDir, "Temp")), "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false));
		list.Add(new CleanCategory("cache.thumbnails", "Cache de miniaturas", "Arquivos thumbcache do Explorer; o Windows os recria. O Explorer pode mantê-los em uso.", Safe(Combine(localAppData, "Microsoft", "Windows", "Explorer")), "thumbcache_*.db", Recursive: false, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Cache do Windows"));
		list.Add(new CleanCategory("cache.shaders", "Cache de shaders do DirectX", "Reconstruível, mas jogos podem demorar mais na próxima abertura enquanto o cache é refeito.", Safe(Combine(localAppData, "D3DSCache")), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Cache do Windows"));
		list.Add(new CleanCategory("cache.inetcache", "Cache de conteúdo da web do Windows", "Arquivos temporários de internet (INetCache) usados por componentes do Windows; são recriados quando necessário.", Safe(Combine(localAppData, "Microsoft", "Windows", "INetCache")), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Cache do Windows"));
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
			list.Add(new CleanCategory("gpu.nvidia.user", "NVIDIA — cache de shaders (usuário)", "Caches DXCache/GLCache/ComputeCache do driver NVIDIA. Caches de shader são reconstruídos: jogos e programas podem demorar mais ou engasgar na primeira execução após a limpeza, até o cache ser refeito.", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Caches de placa de vídeo"));
		}
		IReadOnlyList<string> readOnlyList2 = Existing(new string[1] { Combine(env.CommonAppData, "NVIDIA Corporation", "NV_Cache") });
		if (readOnlyList2.Count > 0)
		{
			list.Add(new CleanCategory("gpu.nvidia.system", "NVIDIA — NV_Cache (sistema)", "Cache de shaders compartilhado do driver NVIDIA em ProgramData. Requer administrador. Caches de shader são reconstruídos: jogos e programas podem demorar mais ou engasgar na primeira execução após a limpeza, até o cache ser refeito.", readOnlyList2, "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Caches de placa de vídeo"));
		}
		IReadOnlyList<string> readOnlyList3 = Existing(new string[3] { "DxCache", "GLCache", "VkCache" }.Select((string s) => Combine(local, "AMD", s)));
		if (readOnlyList3.Count > 0)
		{
			list.Add(new CleanCategory("gpu.amd", "AMD — caches de shaders", "Caches DxCache/GLCache/VkCache do driver AMD. Caches de shader são reconstruídos: jogos e programas podem demorar mais ou engasgar na primeira execução após a limpeza, até o cache ser refeito.", readOnlyList3, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Caches de placa de vídeo"));
		}
		IReadOnlyList<string> readOnlyList4 = Existing(new string[1] { Combine(local, "Intel", "ShaderCache") });
		if (readOnlyList4.Count > 0)
		{
			list.Add(new CleanCategory("gpu.intel", "Intel — cache de shaders", "Cache de shaders do driver gráfico Intel. Caches de shader são reconstruídos: jogos e programas podem demorar mais ou engasgar na primeira execução após a limpeza, até o cache ser refeito.", readOnlyList4, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Caches de placa de vídeo"));
		}
	}

	private static void AddGaming(List<CleanCategory> list, CleanEnvironment env)
	{
		string localAppData = env.LocalAppData;
		string first = Combine(env.ProgramFilesX86, "Steam");
		IReadOnlyList<string> readOnlyList = Existing(new string[1] { Combine(first, "appcache", "httpcache") });
		if (readOnlyList.Count > 0)
		{
			list.Add(new CleanCategory("steam.httpcache", "Steam — cache web (httpcache)", "Cache de páginas e imagens da loja/biblioteca. A Steam o recria; não toca em jogos, saves ou downloads.", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Feche a Steam antes de limpar.", SelectedByDefault: false, "Aplicativos", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { "steam" }));
		}
		IReadOnlyList<string> readOnlyList2 = Existing(new string[1] { Combine(first, "steamapps", "shadercache") });
		if (readOnlyList2.Count > 0)
		{
			list.Add(new CleanCategory("steam.shadercache", "Steam — cache de shaders dos jogos", "Shaders pré-compilados de todos os jogos (pode ocupar vários GB). Caches de shader são reconstruídos: jogos e programas podem demorar mais ou engasgar na primeira execução após a limpeza, até o cache ser refeito.", readOnlyList2, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Feche a Steam antes de limpar.", SelectedByDefault: false, "Aplicativos", CleanRisk.Moderate, "Cada jogo vai recompilar seus shaders na próxima execução: a primeira partida após a limpeza pode engasgar ou demorar mais para abrir. Isso não melhora FPS nem ping — serve apenas para liberar espaço ou resolver shader corrompido.", IsRecycleBin: false, new string[1] { "steam" }));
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
			list.Add(new CleanCategory("epic.webcache", "Epic Games Launcher — cache web", "Cache da interface da loja; o launcher o recria. Detecta as variações webcache* e não toca em jogos instalados nem saves.", readOnlyList3, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Feche a Epic Games antes de limpar.", SelectedByDefault: false, "Aplicativos", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { "EpicGamesLauncher" }));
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
				list.Add(new CleanCategory("app." + folder, item + " — caches", "Caches Cache/Code Cache/GPUCache. Não remove mensagens, servidores, login nem configurações.", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Feche o " + item + " antes de limpar.", SelectedByDefault: false, "Aplicativos", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { item2 }));
			}
		}
		IReadOnlyList<string> readOnlyList2 = Existing(new string[3] { "Cache", "Code Cache", "GPUCache" }.Select((string s) => Combine(roaming, "Microsoft", "Teams", s)));
		if (readOnlyList2.Count > 0)
		{
			list.Add(new CleanCategory("app.teams", "Microsoft Teams (clássico) — caches", "Caches do Teams clássico. Não remove conta, chats nem arquivos. O novo Teams (de pacote) não é coberto nesta versão.", readOnlyList2, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Feche o Teams antes de limpar.", SelectedByDefault: false, "Aplicativos", CleanRisk.Low, null, IsRecycleBin: false, new string[1] { "Teams" }));
		}
	}

	private static void AddSystem(List<CleanCategory> list, CleanEnvironment env, string local)
	{
		string local2 = local;
		CleanEnvironment env2 = env;
		list.Add(new CleanCategory("sys.recyclebin", "Lixeira", "Esvazia a Lixeira de todas as unidades.", Array.Empty<string>(), "*", Recursive: false, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Sistema e armazenamento", CleanRisk.Moderate, "Os itens da Lixeira serão excluídos permanentemente e não poderão ser restaurados. A operação não pode ser interrompida depois de iniciada.", IsRecycleBin: true));
		list.Add(new CleanCategory("sys.deliveryopt", "Cache da Otimização de Entrega", "Arquivos de atualizações baixados para compartilhamento (Delivery Optimization); o Windows baixa de novo se precisar. Requer administrador.", Safe(Combine(env2.WindowsDir, "ServiceProfiles", "NetworkService", "AppData", "Local", "Microsoft", "Windows", "DeliveryOptimization", "Cache")), "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Sistema e armazenamento"));
		list.Add(new CleanCategory("diag.wer.user", "Relatórios de erro do Windows (usuário)", "Relatórios de erro já enviados ou na fila do usuário (WER).", SafeMany(new string[3] { "ReportArchive", "ReportQueue", "Temp" }.Select((string s) => Combine(local2, "Microsoft", "Windows", "WER", s))), "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Sistema e armazenamento"));
		list.Add(new CleanCategory("diag.wer.system", "Relatórios de erro do Windows (sistema)", "Relatórios de erro do sistema em ProgramData. Requer administrador.", SafeMany(new string[2] { "ReportArchive", "ReportQueue" }.Select((string s) => Combine(env2.CommonAppData, "Microsoft", "Windows", "WER", s))), "*", Recursive: true, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Sistema e armazenamento"));
		list.Add(new CleanCategory("diag.crashdumps", "Despejos de falha de aplicativos", "Arquivos .dmp gerados quando aplicativos travam (pasta CrashDumps do usuário).", Safe(Combine(local2, "CrashDumps")), "*.dmp", Recursive: false, NeedsAdmin: false, NeedsAppClosed: false, null, SelectedByDefault: false, "Sistema e armazenamento", CleanRisk.Moderate, "Esses arquivos são usados para investigar travamentos de aplicativos. Depois de removidos, não será possível analisar falhas passadas."));
		list.Add(new CleanCategory("diag.minidump", "Minidumps do Windows", "Arquivos .dmp de falhas graves (telas azuis) em Windows\\Minidump. Requer administrador.", Safe(Combine(env2.WindowsDir, "Minidump")), "*.dmp", Recursive: false, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Sistema e armazenamento", CleanRisk.Moderate, "Esses arquivos são usados para diagnosticar telas azuis. Depois de removidos, falhas passadas não poderão ser analisadas."));
	}

	private static void AddAdvanced(List<CleanCategory> list, CleanEnvironment env)
	{
		list.Add(new CleanCategory("adv.prefetch", "Prefetch do Windows", "Arquivos .pf em Windows\\Prefetch. Somente .pf; nenhuma outra pasta ou arquivo é tocado. Requer administrador.", Safe(Combine(env.WindowsDir, "Prefetch")), "*.pf", Recursive: false, NeedsAdmin: true, NeedsAppClosed: false, null, SelectedByDefault: false, "Limpeza avançada", CleanRisk.Advanced, "O Prefetch faz parte dos mecanismos que o Windows usa para otimizar o carregamento de aplicativos. A limpeza rotineira normalmente NÃO é recomendada: os primeiros carregamentos depois da limpeza tendem a ficar mais lentos até o Windows refazer esses dados. Não há promessa de mais FPS nem de menos ping."));
	}

	private static void AddBrowser(List<CleanCategory> list, string key, string browser, string profile, List<string> roots)
	{
		IReadOnlyList<string> readOnlyList = SafeMany(roots);
		if (readOnlyList.Count != 0)
		{
			list.Add(new CleanCategory("browser." + key + "." + profile, browser + " — perfil " + profile, "Somente cache (não remove senhas, cookies, sessões, histórico, favoritos nem extensões).", readOnlyList, "*", Recursive: true, NeedsAdmin: false, NeedsAppClosed: true, "Feche o " + browser + " antes de limpar.", SelectedByDefault: false, "Navegadores"));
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

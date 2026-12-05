using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace VznBooster.Core.Startup;

public sealed class StartupEnumerator
{
	public const string RunPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	public const string ApprovedRunPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";

	public const string ApprovedFolderPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\StartupFolder";

	public const string MachineRunPath = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";

	public const string MachineRun32Path = "SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Run";

	public const string MachineApprovedRunPath = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";

	public const string MachineApprovedRun32Path = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run32";

	private static readonly string[] SecurityKeywords = new string[16]
	{
		"defender", "security", "antivirus", "antimalware", "firewall", "avast", "avg", "bitdefender", "kaspersky", "norton",
		"mcafee", "eset", "malwarebytes", "sophos", "trend micro", "windows security"
	};

	private readonly IStartupRegistry _registry;

	private readonly Func<string, IReadOnlyList<string>> _listFolderFiles;

	private readonly string? _userStartupFolder;

	private readonly Func<string, bool> _fileExists;

	private readonly Func<string, string?> _publisherOf;

	public StartupEnumerator(IStartupRegistry registry, Func<string, IReadOnlyList<string>>? listFolderFiles = null, string? userStartupFolder = null, Func<string, bool>? fileExists = null, Func<string, string?>? publisherOf = null)
	{
		_registry = registry ?? throw new ArgumentNullException("registry");
		_listFolderFiles = listFolderFiles ?? ((Func<string, IReadOnlyList<string>>)((string f) => DefaultList(f)));
		_userStartupFolder = userStartupFolder;
		_fileExists = fileExists ?? ((Func<string, bool>)((string f) => File.Exists(f)));
		_publisherOf = publisherOf ?? ((Func<string, string>)((string f) => DefaultPublisher(f)));
	}

	public IReadOnlyList<StartupEntry> Enumerate()
	{
		List<StartupEntry> list = new List<StartupEntry>();
		AddRegistry(list, StartupHive.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\Run", "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", StartupSource.CurrentUserRun, canChange: true, null);
		AddRegistry(list, StartupHive.LocalMachine, "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run", StartupSource.MachineRun, canChange: false, "Requires administrator to change. Not supported in this version.");
		AddRegistry(list, StartupHive.LocalMachine, "SOFTWARE\\WOW6432Node\\Microsoft\\Windows\\CurrentVersion\\Run", "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run32", StartupSource.MachineRun32, canChange: false, "Requires administrator to change. Not supported in this version.");
		if (!string.IsNullOrWhiteSpace(_userStartupFolder))
		{
			foreach (string item in _listFolderFiles(_userStartupFolder).OrderBy<string, string>((string f) => f, StringComparer.OrdinalIgnoreCase))
			{
				int num = item.LastIndexOfAny(new char[2] { '\\', '/' });
				string text = item;
				int num2 = num + 1;
				string text2 = text.Substring(num2, text.Length - num2);
				if (!text2.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
				{
					byte[] binary = _registry.GetBinary(StartupHive.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\StartupFolder", text2);
					list.Add(new StartupEntry($"{StartupSource.UserStartupFolder}|{text2}", Path.GetFileNameWithoutExtension(text2), StartupSource.UserStartupFolder, item, null, ExecutableExists: true, null, StartupApprovedState.IsEnabled(binary), CanChange: true, LooksSecurity(text2), "Shortcut in the Startup folder. The shortcut target is not read in this version."));
				}
			}
		}
		return list;
	}

	private void AddRegistry(List<StartupEntry> list, StartupHive hive, string runPath, string approvedPath, StartupSource source, bool canChange, string? note)
	{
		foreach (string item in _registry.ValueNames(hive, runPath).OrderBy<string, string>((string n) => n, StringComparer.OrdinalIgnoreCase))
		{
			if (!string.IsNullOrEmpty(item))
			{
				string text = _registry.GetString(hive, runPath, item) ?? string.Empty;
				string text2 = StartupCommandParser.ExtractExecutable(text);
				bool flag = text2 != null && _fileExists(text2);
				string text3 = ((flag && text2 != null) ? _publisherOf(text2) : null);
				bool enabled = StartupApprovedState.IsEnabled(_registry.GetBinary(hive, approvedPath, item));
				string note2 = ((!flag && text2 != null) ? "The executable was not found: the entry may be broken (program removed)." : note);
				list.Add(new StartupEntry($"{source}|{item}", item, source, text, text2, flag, text3, enabled, canChange, LooksSecurity(item, text, text3), note2));
			}
		}
	}

	private static bool LooksSecurity(params string?[] texts)
	{
		string @object = string.Join(' ', texts.Where((string t) => t != null)).ToLowerInvariant();
		return SecurityKeywords.Any(@object.Contains);
	}

	private static IReadOnlyList<string> DefaultList(string folder)
	{
		try
		{
			IReadOnlyList<string> result;
			if (!Directory.Exists(folder))
			{
				IReadOnlyList<string> readOnlyList = Array.Empty<string>();
				result = readOnlyList;
			}
			else
			{
				IReadOnlyList<string> readOnlyList = Directory.EnumerateFiles(folder).ToList();
				result = readOnlyList;
			}
			return result;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return Array.Empty<string>();
		}
	}

	private static string? DefaultPublisher(string path)
	{
		try
		{
			string companyName = FileVersionInfo.GetVersionInfo(path).CompanyName;
			return (companyName != null && companyName.Length > 0) ? companyName : null;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			return null;
		}
	}
}

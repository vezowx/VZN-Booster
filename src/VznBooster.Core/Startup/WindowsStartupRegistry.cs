using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace VznBooster.Core.Startup;

public sealed class WindowsStartupRegistry : IStartupRegistry
{
	private static void CheckPath(string path)
	{
		if (string.IsNullOrWhiteSpace(path) || path.StartsWith("HKEY", StringComparison.OrdinalIgnoreCase) || path.Contains(".."))
		{
			throw new ArgumentException("Caminho de registro inválido.", "path");
		}
	}

	private static RegistryKey? Open(StartupHive hive, string path, bool writable = false)
	{
		CheckPath(path);
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		return ((hive == StartupHive.CurrentUser) ? Registry.CurrentUser : Registry.LocalMachine).OpenSubKey(path, writable);
	}

	public IReadOnlyList<string> ValueNames(StartupHive hive, string path)
	{
		if (!OperatingSystem.IsWindows())
		{
			return Array.Empty<string>();
		}
		try
		{
			using RegistryKey registryKey = Open(hive, path);
			return registryKey?.GetValueNames() ?? Array.Empty<string>();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			return Array.Empty<string>();
		}
	}

	public string? GetString(StartupHive hive, string path, string name)
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		try
		{
			using RegistryKey registryKey = Open(hive, path);
			return registryKey?.GetValue(name, null) as string;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public byte[]? GetBinary(StartupHive hive, string path, string name)
	{
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		try
		{
			using RegistryKey registryKey = Open(hive, path);
			return registryKey?.GetValue(name, null) as byte[];
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public void SetBinary(string path, string name, byte[] data)
	{
		CheckPath(path);
		ArgumentNullException.ThrowIfNull(data, "data");
		if (!OperatingSystem.IsWindows())
		{
			throw new PlatformNotSupportedException("O registro só existe no Windows.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(path, writable: true) ?? throw new IOException("Não foi possível abrir a chave de registro para escrita.");
		registryKey.SetValue(name, data, RegistryValueKind.Binary);
	}

	public void DeleteValue(string path, string name)
	{
		CheckPath(path);
		if (!OperatingSystem.IsWindows())
		{
			throw new PlatformNotSupportedException("O registro só existe no Windows.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(path, writable: true);
		registryKey?.DeleteValue(name, throwOnMissingValue: false);
	}
}

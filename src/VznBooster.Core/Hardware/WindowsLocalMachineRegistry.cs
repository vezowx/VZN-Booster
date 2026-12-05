using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace VznBooster.Core.Hardware;

public sealed class WindowsLocalMachineRegistry : ILocalMachineRegistry
{
	private static bool Valid(string path)
	{
		if (!string.IsNullOrWhiteSpace(path) && !path.StartsWith("HKEY", StringComparison.OrdinalIgnoreCase))
		{
			return !path.Contains("..");
		}
		return false;
	}

	private static object? Value(string path, string name)
	{
		if (!Valid(path))
		{
			return null;
		}
		if (!OperatingSystem.IsWindows())
		{
			return null;
		}
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(path);
			return registryKey?.GetValue(name, null);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public string? GetString(string keyPath, string valueName)
	{
		object obj = Value(keyPath, valueName);
		if (!(obj is string text))
		{
			if (obj is string[] value)
			{
				return string.Join(" ", value);
			}
			return null;
		}
		return text.Trim().TrimEnd('\0');
	}

	public long? GetNumber(string keyPath, string valueName)
	{
		object obj = Value(keyPath, valueName);
		if (!(obj is int num))
		{
			if (!(obj is long value))
			{
				if (obj is byte[] array)
				{
					if (array.Length == 8)
					{
						return BitConverter.ToInt64(array, 0);
					}
					byte[] array2 = array;
					if (array2.Length == 4)
					{
						return BitConverter.ToUInt32(array2, 0);
					}
				}
				return null;
			}
			return value;
		}
		return (uint)num;
	}

	public IReadOnlyList<string> GetSubKeyNames(string keyPath)
	{
		if (!Valid(keyPath) || !OperatingSystem.IsWindows())
		{
			return Array.Empty<string>();
		}
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey(keyPath);
			return registryKey?.GetSubKeyNames() ?? Array.Empty<string>();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			return Array.Empty<string>();
		}
	}
}

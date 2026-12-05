using System;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace VznBooster.Core.Tweaker;

public sealed class CurrentUserRegistry : IRegistryAccessor
{
	private static void CheckPath(string keyPath)
	{
		if (string.IsNullOrWhiteSpace(keyPath) || keyPath.StartsWith("HKEY", StringComparison.OrdinalIgnoreCase) || keyPath.Contains(".."))
		{
			throw new ArgumentException("Caminho de registro inválido.", "keyPath");
		}
	}

	public ValueSnapshot Read(string keyPath, string valueName)
	{
		CheckPath(keyPath);
		if (!OperatingSystem.IsWindows())
		{
			throw new PlatformNotSupportedException("O registro só existe no Windows.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(keyPath);
		object obj = registryKey?.GetValue(valueName, null);
		if (registryKey == null || obj == null)
		{
			return ValueSnapshot.Absent;
		}
		RegistryValueKind valueKind = registryKey.GetValueKind(valueName);
		return valueKind switch
		{
			RegistryValueKind.DWord => new ValueSnapshot(Exists: true, RegKind.DWord, Convert.ToString(obj, CultureInfo.InvariantCulture)), 
			RegistryValueKind.String => new ValueSnapshot(Exists: true, RegKind.String, (string)obj), 
			_ => throw new NotSupportedException($"Tipo de valor de registro não suportado: {valueKind}."), 
		};
	}

	public void Write(string keyPath, string valueName, RegKind kind, string value)
	{
		CheckPath(keyPath);
		if (!OperatingSystem.IsWindows())
		{
			throw new PlatformNotSupportedException("O registro só existe no Windows.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(keyPath, writable: true) ?? throw new IOException("Não foi possível abrir a chave de registro para escrita.");
		if (kind == RegKind.DWord)
		{
			registryKey.SetValue(valueName, int.Parse(value, CultureInfo.InvariantCulture), RegistryValueKind.DWord);
		}
		else
		{
			registryKey.SetValue(valueName, value, RegistryValueKind.String);
		}
	}

	public void Delete(string keyPath, string valueName)
	{
		CheckPath(keyPath);
		if (!OperatingSystem.IsWindows())
		{
			throw new PlatformNotSupportedException("O registro só existe no Windows.");
		}
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
		registryKey?.DeleteValue(valueName, throwOnMissingValue: false);
	}
}

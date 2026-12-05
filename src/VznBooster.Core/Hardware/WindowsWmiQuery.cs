using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace VznBooster.Core.Hardware;

public sealed class WindowsWmiQuery : IWmiQuery
{
	public IReadOnlyList<WmiRow> Query(string className, string scope = "root\\cimv2")
	{
		if (!OperatingSystem.IsWindows())
		{
			return Array.Empty<WmiRow>();
		}
		if (string.IsNullOrWhiteSpace(className) || className.Any((char c) => !char.IsLetterOrDigit(c) && c != '_'))
		{
			return Array.Empty<WmiRow>();
		}
		try
		{
			List<WmiRow> list = new List<WmiRow>();
			using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("\\\\.\\" + scope, "SELECT * FROM " + className);
			foreach (ManagementObject item in managementObjectSearcher.Get())
			{
				using (item)
				{
					Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
					foreach (PropertyData property in item.Properties)
					{
						dictionary[property.Name] = Convert(property.Value);
					}
					list.Add(new WmiRow(dictionary));
				}
			}
			return list;
		}
		catch (Exception ex) when (((ex is ManagementException || ex is UnauthorizedAccessException || ex is COMException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			return Array.Empty<WmiRow>();
		}
	}

	[SupportedOSPlatform("windows")]
	private static object? Convert(object? value)
	{
		if (!(value is ManagementBaseObject[] source))
		{
			if (value is ManagementBaseObject obj)
			{
				return ConvertEmbedded(obj);
			}
			return value;
		}
		return source.Select(ConvertEmbedded).Cast<WmiRow>().ToList();
	}

	[SupportedOSPlatform("windows")]
	private static WmiRow ConvertEmbedded(ManagementBaseObject obj)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
		foreach (PropertyData property in obj.Properties)
		{
			dictionary[property.Name] = property.Value;
		}
		return new WmiRow(dictionary);
	}
}

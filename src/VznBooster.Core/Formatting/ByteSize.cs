using System;
using System.Globalization;

namespace VznBooster.Core.Formatting;

public static class ByteSize
{
	public static string Format(long bytes, IFormatProvider? provider = null)
	{
		string[] array = new string[5] { "B", "KB", "MB", "GB", "TB" };
		double num = bytes;
		int num2 = 0;
		while (num >= 1024.0 && num2 < array.Length - 1)
		{
			num /= 1024.0;
			num2++;
		}
		if (num2 != 0)
		{
			return string.Format(provider ?? CultureInfo.CurrentCulture, "{0:0.##} {1}", num, array[num2]);
		}
		return $"{bytes} B";
	}
}

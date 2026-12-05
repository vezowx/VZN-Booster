using System;

namespace VznBooster.Core.Startup;

public static class StartupApprovedState
{
	public static bool IsEnabled(byte[]? value)
	{
		if (value != null && value.Length != 0)
		{
			return (value[0] & 1) == 0;
		}
		return true;
	}

	public static byte[] Enabled()
	{
		return new byte[12]
		{
			2, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0
		};
	}

	public static byte[] Disabled(DateTimeOffset when)
	{
		byte[] array = new byte[12]
		{
			3, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0
		};
		BitConverter.GetBytes(when.UtcDateTime.ToFileTimeUtc()).CopyTo(array, 4);
		return array;
	}
}

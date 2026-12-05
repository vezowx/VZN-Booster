using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VznBooster.Core.Hardware;

public sealed record WmiRow(IReadOnlyDictionary<string, object?> Values)
{
	private bool TryGet(string name, out object? value)
	{
		if (Values.TryGetValue(name, out value))
		{
			return value != null;
		}
		return false;
	}

	public string? GetString(string name)
	{
		if (!TryGet(name, out object value))
		{
			return null;
		}
		string text = (value as string) ?? value?.ToString();
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text.Trim().TrimEnd('\0');
		}
		return null;
	}

	public long? GetInt64(string name)
	{
		if (!TryGet(name, out object value))
		{
			return null;
		}
		object obj = value;
		if (!(obj is long value2))
		{
			if (!(obj is int num))
			{
				if (!(obj is uint num2))
				{
					if (!(obj is short num3))
					{
						if (!(obj is ushort num4))
						{
							if (!(obj is byte b))
							{
								if (!(obj is sbyte b2))
								{
									if (!(obj is ulong num5))
									{
										if (obj is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
										{
											return result;
										}
									}
									else
									{
										ulong num6 = num5;
										if (num6 <= long.MaxValue)
										{
											return (long)num6;
										}
									}
									return null;
								}
								return b2;
							}
							return b;
						}
						return num4;
					}
					return num3;
				}
				return num2;
			}
			return num;
		}
		return value2;
	}

	public string? GetUInt16String(string name)
	{
		if (!TryGet(name, out object value))
		{
			return null;
		}
		ushort[] array2 = ((value is ushort[] array) ? array : ((!(value is IEnumerable<object> source)) ? null : source.Select((object o) => Convert.ToUInt16(o, CultureInfo.InvariantCulture)).ToArray()));
		ushort[] array3 = array2;
		if (array3 == null)
		{
			return null;
		}
		string text = new string((from c in array3.TakeWhile((ushort c) => c != 0)
			select (char)c).ToArray()).Trim();
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text;
		}
		return null;
	}

	public IReadOnlyList<WmiRow> GetRows(string name)
	{
		if (!TryGet(name, out object value) || !(value is IReadOnlyList<WmiRow> result))
		{
			return Array.Empty<WmiRow>();
		}
		return result;
	}
}

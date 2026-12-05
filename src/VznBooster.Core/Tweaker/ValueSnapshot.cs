using System;
using System.Runtime.CompilerServices;

namespace VznBooster.Core.Tweaker;

public sealed record ValueSnapshot(bool Exists, RegKind? Kind, string? Value)
{
	public static ValueSnapshot Absent { get; } = new ValueSnapshot(Exists: false, null, null);


	public string Encode()
	{
		if (!Exists)
		{
			return "absent";
		}
		return $"{Kind}|{Value}";
	}

	public static ValueSnapshot Decode(string text)
	{
		ArgumentNullException.ThrowIfNull(text, "text");
		if (text == "absent")
		{
			return Absent;
		}
		int num = text.IndexOf('|');
		if (num <= 0 || !Enum.TryParse<RegKind>(text.Substring(0, num), out var result) || !Enum.IsDefined(result))
		{
			throw new FormatException("Valor de backup inválido.");
		}
		RegKind? kind = result;
		int num2 = num + 1;
		return new ValueSnapshot(Exists: true, kind, text.Substring(num2, text.Length - num2));
	}

	public string Describe()
	{
		object obj;
		if (Exists)
		{
			if (Kind.GetValueOrDefault() == RegKind.String)
			{
				return "\"" + Value + "\"";
			}
			obj = Value;
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = "não definido";
		}
		return (string)obj;
	}

	[CompilerGenerated]
	private ValueSnapshot(ValueSnapshot original)
	{
		Exists = original.Exists;
		Kind = original.Kind;
		Value = original.Value;
	}
}

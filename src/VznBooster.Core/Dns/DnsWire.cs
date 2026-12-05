using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace VznBooster.Core.Dns;

public static class DnsWire
{
	public static byte[] BuildQuery(string name, ushort id)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name, "name");
		string text = name.TrimEnd('.');
		string[] array = text.Split('.');
		if (text.Length > 253 || array.Any(delegate(string l)
		{
			int length = l.Length;
			return ((length > 63 || length == 0) ? true : false) || !l.All((char c) => char.IsAsciiLetterOrDigit(c) || c == '-');
		}))
		{
			throw new ArgumentException("Nome de domínio inválido.", "name");
		}
		List<byte> list = new List<byte>
		{
			(byte)(id >> 8),
			(byte)(id & 0xFFu),
			1,
			0,
			0,
			1,
			0,
			0,
			0,
			0,
			0,
			0
		};
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			list.Add((byte)text2.Length);
			list.AddRange(Encoding.ASCII.GetBytes(text2));
		}
		list.Add(0);
		list.AddRange(new byte[4] { 0, 1, 0, 1 });
		return list.ToArray();
	}

	public static DnsResponse Parse(ReadOnlySpan<byte> data, ushort expectedId)
	{
		if (data.Length < 12)
		{
			return new DnsResponse(Valid: false, -1, 0, "Resposta curta demais.");
		}
		if ((ushort)((data[0] << 8) | data[1]) != expectedId)
		{
			return new DnsResponse(Valid: false, -1, 0, "Identificador diferente do esperado.");
		}
		int num = (data[2] << 8) | data[3];
		if ((num & 0x8000) == 0)
		{
			return new DnsResponse(Valid: false, -1, 0, "O pacote não é uma resposta.");
		}
		return new DnsResponse(Valid: true, num & 0xF, (data[6] << 8) | data[7], null);
	}
}

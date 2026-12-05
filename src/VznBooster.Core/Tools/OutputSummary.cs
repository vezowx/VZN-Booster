using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Tools;

public static class OutputSummary
{
	public static string LastLines(string? text, int maxLines = 12)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		List<string> list = (from l in text.Replace("\0", string.Empty).Split(new string[3] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
			select l.Trim() into l
			where l.Length > 0
			select l).ToList();
		return string.Join("\n", list.Skip(Math.Max(0, list.Count - maxLines)));
	}
}

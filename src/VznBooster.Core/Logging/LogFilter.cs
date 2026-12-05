using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Logging;

public sealed record LogFilter(string? Text = null, OperationResult? Result = null, string? Category = null, DateTimeOffset? SinceUtc = null)
{
	public IEnumerable<OperationLogEntry> Apply(IEnumerable<OperationLogEntry> entries)
	{
		ArgumentNullException.ThrowIfNull(entries, "entries");
		return entries.Where(Matches);
	}

	public bool Matches(OperationLogEntry e)
	{
		ArgumentNullException.ThrowIfNull(e, "e");
		OperationResult? result = Result;
		if (result.HasValue)
		{
			OperationResult valueOrDefault = result.GetValueOrDefault();
			if (e.Result != valueOrDefault)
			{
				return false;
			}
		}
		if (!string.IsNullOrEmpty(Category) && !string.Equals(e.Category, Category, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		DateTimeOffset? sinceUtc = SinceUtc;
		if (sinceUtc.HasValue)
		{
			DateTimeOffset valueOrDefault2 = sinceUtc.GetValueOrDefault();
			if (e.TimestampUtc < valueOrDefault2)
			{
				return false;
			}
		}
		string term = Text?.Trim();
		if (string.IsNullOrEmpty(term))
		{
			return true;
		}
		if (!Contains(e.Operation, term) && !Contains(e.Category, term) && !Contains(e.Command, term) && !Contains(LogExporter.ResultText(e.Result), term) && !Contains(e.Result.ToString(), term) && !Contains(e.StdOut, term) && !Contains(e.StdErr, term) && !Contains(e.BackupId, term))
		{
			return e.Arguments.Any((string a) => Contains(a, term));
		}
		return true;
	}

	private static bool Contains(string? text, string term)
	{
		return text?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false;
	}
}

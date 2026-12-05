using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VznBooster.Core.Cleaning;

public sealed class CleanPathValidator
{
	private static readonly StringComparison Cmp = (OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

	private readonly string[] _roots;

	public CleanPathValidator(IEnumerable<string> allowedRoots)
	{
		ArgumentNullException.ThrowIfNull(allowedRoots, "allowedRoots");
		_roots = allowedRoots.Select(delegate(string r)
		{
			string text = Path.TrimEndingDirectorySeparator(Path.GetFullPath(r));
			string pathRoot = Path.GetPathRoot(text);
			if (pathRoot != null && Path.TrimEndingDirectorySeparator(pathRoot) == text)
			{
				throw new ArgumentException("A drive root cannot be authorized: " + r, "allowedRoots");
			}
			return text;
		}).ToArray();
		if (_roots.Length == 0)
		{
			throw new ArgumentException("No authorized root.", "allowedRoots");
		}
	}

	public bool IsAllowed(string? path, out string reason)
	{
		reason = string.Empty;
		if (string.IsNullOrWhiteSpace(path) || path.Contains('\0'))
		{
			reason = "Empty or invalid path.";
			return false;
		}
		string text;
		try
		{
			text = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) ? 1 : 0) != 0)
		{
			reason = "The path could not be normalized.";
			return false;
		}
		string[] roots = _roots;
		foreach (string text2 in roots)
		{
			if (string.Equals(text, text2, Cmp))
			{
				reason = "The root folder itself cannot be deleted.";
				return false;
			}
			ReadOnlySpan<char> readOnlySpan = text2;
			char reference = Path.DirectorySeparatorChar;
			if (text.StartsWith(string.Concat(readOnlySpan, new ReadOnlySpan<char>(ref reference)), Cmp))
			{
				return true;
			}
		}
		reason = "Path is outside the authorized folders.";
		return false;
	}
}

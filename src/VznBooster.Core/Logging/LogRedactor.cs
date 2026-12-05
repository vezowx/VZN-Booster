using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using VznBooster.Core.Privacy;

namespace VznBooster.Core.Logging;

public static class LogRedactor
{
	private const string Octet = "(?:25[0-5]|2[0-4]\\d|1\\d\\d|[1-9]?\\d)";

	private static readonly Regex Ipv4 = new Regex("\\b(?:25[0-5]|2[0-4]\\d|1\\d\\d|[1-9]?\\d)(?:\\.(?:25[0-5]|2[0-4]\\d|1\\d\\d|[1-9]?\\d)){3}\\b", RegexOptions.Compiled);

	private const string Hex = "[0-9A-Fa-f]{1,4}";

	private static readonly Regex Ipv6 = new Regex("(?<![\\w:])(?:(?:[0-9A-Fa-f]{1,4}:){7}[0-9A-Fa-f]{1,4}|(?:[0-9A-Fa-f]{1,4}:){1,6}:(?:[0-9A-Fa-f]{1,4}:){0,5}[0-9A-Fa-f]{1,4})(?:%\\d+)?(?![\\w:])", RegexOptions.Compiled);

	private static readonly Regex Mac = new Regex("\\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\\b", RegexOptions.Compiled);

	private static readonly Regex Secret = new Regex("\\b(password|passwd|senha|token|secret|apikey)\\b\\s*[=:]\\s*\\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	public static string Redact(string input, out bool changed)
	{
		ArgumentNullException.ThrowIfNull(input, "input");
		string input2 = Secret.Replace(input, "$1=[segredo oculto]");
		input2 = Mac.Replace(input2, (Match m) => DataMasker.MaskMac(m.Value));
		input2 = Ipv6.Replace(input2, (Match m) => DataMasker.MaskIPv6(m.Value));
		input2 = Ipv4.Replace(input2, (Match m) => DataMasker.MaskIPv4(m.Value));
		changed = !string.Equals(input2, input, StringComparison.Ordinal);
		return input2;
	}

	public static OperationLogEntry RedactSensitiveData(this OperationLogEntry e)
	{
		ArgumentNullException.ThrowIfNull(e, "e");
		bool changed = false;
		List<string> arguments = e.Arguments.Select((string a) => Apply(a)).ToList();
		return e with
		{
			Command = Apply(e.Command),
			Arguments = arguments,
			StdOut = Apply(e.StdOut),
			StdErr = Apply(e.StdErr),
			Redacted = (e.Redacted || changed)
		};
		string? Apply(string? v)
		{
			if (!string.IsNullOrEmpty(v))
			{
				bool changed2;
				string result = Redact(v, out changed2);
				changed |= changed2;
				return result;
			}
			return v;
		}
	}
}

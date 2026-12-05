using System;

namespace VznBooster.Core.Commands;

public sealed record CommandResult(int ExitCode, string StdOut, string StdErr, TimeSpan Duration, bool TimedOut);

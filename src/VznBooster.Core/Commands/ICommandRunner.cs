using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Commands;

public interface ICommandRunner
{
	Task<CommandResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken ct);
}

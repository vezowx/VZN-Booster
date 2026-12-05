using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Logging;

public interface IOperationLog
{
	Task WriteAsync(OperationLogEntry entry, CancellationToken ct = default(CancellationToken));

	Task<IReadOnlyList<OperationLogEntry>> ReadAllAsync(CancellationToken ct = default(CancellationToken));
}

using System;
using System.Collections.Generic;

namespace VznBooster.Core.Commands;

public sealed record AllowedOperation(string Id, string Category, string Description, string FileName, IReadOnlyList<string> Arguments, RiskLevel Risk, bool RequiresAdmin, bool RequiresRestart, string Warning, TimeSpan Timeout);

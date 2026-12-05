using System.Collections.Generic;

namespace VznBooster.Core.Hardware;

public sealed record HardwareSection(string Title, IReadOnlyList<HardwareValue> Items);

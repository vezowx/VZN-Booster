using System.Collections.Generic;

namespace VznBooster.Core.Hardware;

public sealed record HardwareInventory(IReadOnlyList<HardwareSection> Sections);

using System.Collections.Generic;

namespace VznBooster.Core.Hardware;

public interface ILocalMachineRegistry
{
	string? GetString(string keyPath, string valueName);

	long? GetNumber(string keyPath, string valueName);

	IReadOnlyList<string> GetSubKeyNames(string keyPath);
}

using System.Collections.Generic;

namespace VznBooster.Core.Startup;

public interface IStartupRegistry
{
	IReadOnlyList<string> ValueNames(StartupHive hive, string path);

	string? GetString(StartupHive hive, string path, string name);

	byte[]? GetBinary(StartupHive hive, string path, string name);

	void SetBinary(string path, string name, byte[] data);

	void DeleteValue(string path, string name);
}

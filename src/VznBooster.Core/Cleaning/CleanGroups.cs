using System.Collections.Generic;

namespace VznBooster.Core.Cleaning;

public static class CleanGroups
{
	public const string Temporary = "Temporary files";

	public const string WindowsCache = "Windows cache";

	public const string Browsers = "Browsers";

	public const string GpuCaches = "Graphics driver caches";

	public const string Apps = "Applications";

	public const string System = "System and storage";

	public const string Advanced = "Advanced cleaning";

	public static IReadOnlyList<string> Order { get; } = new string[7] { "Temporary files", "Windows cache", "Browsers", "Graphics driver caches", "Applications", "System and storage", "Advanced cleaning" };

}

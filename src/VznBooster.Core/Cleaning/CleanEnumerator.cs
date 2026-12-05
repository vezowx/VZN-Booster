namespace VznBooster.Core.Cleaning;

/// <summary>
/// The single file enumeration used by both scan and delete, so what the preview shows is exactly what can be deleted.
/// It does not follow symbolic links or junctions and it skips system files.
/// </summary>
public static class CleanEnumerator
{
	public static IEnumerable<FileInfo> EnumerateFiles(CleanCategory category, CleanPathValidator validator, CancellationToken ct)
	{
		ArgumentNullException.ThrowIfNull(category);
		ArgumentNullException.ThrowIfNull(validator);
		return Iterate(category, validator, ct);
	}

	private static IEnumerable<FileInfo> Iterate(CleanCategory category, CleanPathValidator validator, CancellationToken ct)
	{
		var options = new EnumerationOptions
		{
			RecurseSubdirectories = category.Recursive,
			IgnoreInaccessible = true,
			AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
			ReturnSpecialDirectories = false
		};

		foreach (string root in category.Roots)
		{
			if (!Directory.Exists(root) || (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
			{
				continue;
			}
			foreach (string path in Directory.EnumerateFiles(root, category.FilePattern, options))
			{
				ct.ThrowIfCancellationRequested();
				if (validator.IsAllowed(path, out _))
				{
					yield return new FileInfo(path);
				}
			}
		}
	}
}

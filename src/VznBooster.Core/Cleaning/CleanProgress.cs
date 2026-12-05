namespace VznBooster.Core.Cleaning;

public sealed record CleanProgress(string Category, int FilesDeleted, long BytesDeleted);

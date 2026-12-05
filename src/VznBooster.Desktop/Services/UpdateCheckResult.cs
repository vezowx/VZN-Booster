using Velopack;

namespace VznBooster.Desktop.Services;

public sealed record UpdateCheckResult(UpdateCheckStatus Status, UpdateInfo? Info, string? ErrorMessage)
{
	public string? NewVersion => Info?.TargetFullRelease.Version.ToString();
}

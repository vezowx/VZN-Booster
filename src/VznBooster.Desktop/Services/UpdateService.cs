using System;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace VznBooster.Desktop.Services;

public sealed class UpdateService
{
	public const string RepositoryUrl = "https://github.com/vezowx/VZN-Booster-Updates";

	private readonly Func<IUpdateSource> _sourceFactory;

	public bool IsInstalled
	{
		get
		{
			try
			{
				return new UpdateManager(_sourceFactory()).IsInstalled;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	public UpdateService(string? repositoryUrl = null, Func<IUpdateSource>? sourceFactory = null) : base()
	{
		string repositoryUrl2 = repositoryUrl;
		_sourceFactory = sourceFactory ?? ((Func<IUpdateSource>)(() => new GithubSource(repositoryUrl2 ?? "https://github.com/vezowx/VZN-Booster-Updates", null, prerelease: false)));
	}

	public async Task<UpdateCheckResult> CheckAsync()
	{
		try
		{
			UpdateManager updateManager = new UpdateManager(_sourceFactory());
			if (!updateManager.IsInstalled)
			{
				return new UpdateCheckResult(UpdateCheckStatus.NotInstalled, null, null);
			}
			UpdateInfo updateInfo = await updateManager.CheckForUpdatesAsync().ConfigureAwait(continueOnCapturedContext: false);
			return (updateInfo == null) ? new UpdateCheckResult(UpdateCheckStatus.UpToDate, null, null) : new UpdateCheckResult(UpdateCheckStatus.UpdateAvailable, updateInfo, null);
		}
		catch (Exception ex)
		{
			return new UpdateCheckResult(UpdateCheckStatus.Failed, null, ex.Message);
		}
	}

	public async Task DownloadAsync(UpdateInfo info, Action<int> progress)
	{
		ArgumentNullException.ThrowIfNull(info, "info");
		await new UpdateManager(_sourceFactory()).DownloadUpdatesAsync(info, progress).ConfigureAwait(continueOnCapturedContext: false);
	}

	public void ApplyAndRestart(UpdateInfo info)
	{
		ArgumentNullException.ThrowIfNull(info, "info");
		new UpdateManager(_sourceFactory()).ApplyUpdatesAndRestart(info);
	}

	public void ApplyOnExit(UpdateInfo info)
	{
		ArgumentNullException.ThrowIfNull(info, "info");
		new UpdateManager(_sourceFactory()).WaitExitThenApplyUpdates(info);
	}
}

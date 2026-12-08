using System;
using System.Threading;
using System.Threading.Tasks;
using Velopack;
using Velopack.Locators;

namespace AkvazyrOptimizer.Services;

public sealed class UpdateService
{
	public const string FeedUrl = "https://updates.akvazyr.ro";

	private readonly UpdateManager _manager;

	private UpdateInfo? _availableUpdate;

	public bool IsInstalled => _manager.IsInstalled;

	public string CurrentVersion => ((object)_manager.CurrentVersion)?.ToString() ?? AppVersion.Current;

	public string? AvailableVersion
	{
		get
		{
			UpdateInfo? availableUpdate = _availableUpdate;
			if (availableUpdate == null)
			{
				return null;
			}
			return ((object)availableUpdate.TargetFullRelease.Version).ToString();
		}
	}

	public UpdateService()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		_manager = new UpdateManager("https://updates.akvazyr.ro", (UpdateOptions)null, (IVelopackLocator)null);
	}

	public async Task<AkzUpdateCheckResult> CheckForUpdatesAsync()
	{
		if (!_manager.IsInstalled)
		{
			_availableUpdate = null;
			return new AkzUpdateCheckResult(AkzUpdateState.DevelopmentBuild, AppVersion.Current);
		}
		try
		{
			_availableUpdate = await _manager.CheckForUpdatesAsync();
			if (_availableUpdate == null)
			{
				return new AkzUpdateCheckResult(AkzUpdateState.UpToDate, CurrentVersion, CurrentVersion);
			}
			return new AkzUpdateCheckResult(AkzUpdateState.UpdateAvailable, CurrentVersion, ((object)_availableUpdate.TargetFullRelease.Version).ToString());
		}
		catch (Exception ex)
		{
			_availableUpdate = null;
			return new AkzUpdateCheckResult(AkzUpdateState.Error, CurrentVersion, null, ex.Message);
		}
	}

	public async Task DownloadAvailableUpdateAsync(Action<int>? progress = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (_availableUpdate == null)
		{
			throw new InvalidOperationException("No AKZ update has been selected. Check for updates first.");
		}
		await _manager.DownloadUpdatesAsync(_availableUpdate, progress, cancellationToken);
	}

	public void ApplyAvailableUpdateAndRestart()
	{
		if (_availableUpdate == null)
		{
			throw new InvalidOperationException("No AKZ update has been downloaded.");
		}
		_manager.ApplyUpdatesAndRestart((Velopack.VelopackAsset)(_availableUpdate), (string[])null);
	}
}

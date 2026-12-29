using Velopack;
using Velopack.Sources;

namespace Restforcer;

/// <summary>Downloads new versions from GitHub. Velopack installs them when the app starts next time, see <see cref="Program"/>.</summary>
public static class Updates
{
    /// <summary>The version it has just downloaded, or null if there is nothing new.</summary>
    public static async Task<string?> DownloadAsync()
    {
        try
        {
#if UPDATE_TEST
            var source = new SimpleFileSource(new(Environment.GetEnvironmentVariable("RESTFORCER_FEED")!));
#else
            var source = new GithubSource("https://github.com/gberikov/Restforcer", accessToken: null, prerelease: false);
#endif
            var manager = new UpdateManager(source);
            // Built and copied by hand
            if (!manager.IsInstalled) return null;

            var update = await manager.CheckForUpdatesAsync();
            if (update is null || manager.UpdatePendingRestart?.Version >= update.TargetFullRelease.Version) return null;
            await manager.DownloadUpdatesAsync(update);
            return update.TargetFullRelease.Version.ToString();
        }
        catch (Exception)
        {
            // Offline, GitHub is down, the disk is full: breaks go on, and the next check tries again
            return null;
        }
    }
}

using System.Reflection;
using Velopack;
using Velopack.Sources;

namespace Soundboard.App.Services;

/// <summary>New versions. Only works when the application is installed, not when run from source.</summary>
internal sealed class Updates
{
    private UpdateManager? _manager;
    private UpdateInfo? _found;

    public static string CurrentVersion { get; } =
        typeof(Updates).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    /// <summary>Returns the number of the new version, or null if there is none or it cannot be known.</summary>
    public async Task<string?> CheckAsync()
    {
        try
        {
            string source = typeof(Updates).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "UpdateSource").Value!;
            _manager = source.StartsWith("https://github.com/", StringComparison.Ordinal)
                ? new UpdateManager(new GithubSource(source, null, prerelease: false))
                : new UpdateManager(source);
            if (!_manager.IsInstalled) return null;
            _found = await _manager.CheckForUpdatesAsync();
            return _found?.TargetFullRelease.Version.ToString();
        }
        catch (Exception)
        {
            // No connection or no access: not the user's problem; it is checked again next time the app opens.
            return null;
        }
    }

    /// <summary>Downloads the new version and leaves it ready to install when the application closes.</summary>
    public async Task<bool> PrepareAsync()
    {
        try
        {
            await _manager!.DownloadUpdatesAsync(_found!);
            _manager.WaitExitThenApplyUpdates(_found!.TargetFullRelease, silent: false, restart: true, Environment.GetCommandLineArgs()[1..]);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

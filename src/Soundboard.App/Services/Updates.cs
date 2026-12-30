using System.Reflection;
using Velopack;
using Velopack.Sources;

namespace Soundboard.App.Services;

/// <summary>Versiones nuevas. Solo funciona con la aplicación instalada, no al ejecutarla desde el código.</summary>
internal sealed class Updates
{
    private UpdateManager? _manager;
    private UpdateInfo? _found;

    public static string CurrentVersion { get; } =
        typeof(Updates).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    /// <summary>Devuelve el número de la versión nueva, o null si no hay o no se puede saber.</summary>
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
            // Sin conexión o sin acceso: no es un problema del usuario; se volverá a mirar al abrir la app.
            return null;
        }
    }

    /// <summary>Descarga la versión nueva y la deja lista para instalarse al cerrar la aplicación.</summary>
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

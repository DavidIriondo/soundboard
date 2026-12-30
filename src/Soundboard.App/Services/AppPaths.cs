using System.IO;

namespace Soundboard.App.Services;

/// <summary>
/// The only place that decides which folders the application works in. None of them may be inside
/// %LOCALAPPDATA%\DavidIriondo.Soundboard: that one belongs to the program and is deleted on uninstall.
/// </summary>
internal sealed class AppPaths(string? dataFolder = null)
{
    /// <summary>User settings.</summary>
    public string DataFolder { get; } = dataFolder ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Soundboard");

    public string SettingsFile => Path.Combine(DataFolder, "settings.json");

    /// <summary>Library used until the user picks another one.</summary>
    public string DefaultLibraryFolder { get; } = dataFolder != null
        ? Path.Combine(dataFolder, "Library")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Soundboard");

    /// <summary>Creates the default library. Returns null if it cannot, and then the user picks one.</summary>
    public string? CreateDefaultLibrary()
    {
        try
        {
            return Directory.CreateDirectory(DefaultLibraryFolder).FullName;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

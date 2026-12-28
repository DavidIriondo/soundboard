using System.IO;

namespace Soundboard.App.Services;

/// <summary>
/// Único sitio donde se decide en qué carpetas trabaja la aplicación. El futuro instalador
/// solo tendrá que cambiar estos valores.
/// </summary>
internal sealed class AppPaths(string? dataFolder = null)
{
    /// <summary>Configuración del usuario.</summary>
    public string DataFolder { get; } = dataFolder ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Soundboard");

    public string SettingsFile => Path.Combine(DataFolder, "settings.json");

    /// <summary>Biblioteca que se usa si el usuario no ha elegido ninguna. De momento, no hay.</summary>
    public string? DefaultLibraryFolder => null;
}

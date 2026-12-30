using System.IO;

namespace Soundboard.App.Services;

/// <summary>
/// Único sitio donde se decide en qué carpetas trabaja la aplicación. Ninguna puede estar en
/// %LOCALAPPDATA%\DavidIriondo.Soundboard: es la del programa y se borra al desinstalar.
/// </summary>
internal sealed class AppPaths(string? dataFolder = null)
{
    /// <summary>Configuración del usuario.</summary>
    public string DataFolder { get; } = dataFolder ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Soundboard");

    public string SettingsFile => Path.Combine(DataFolder, "settings.json");

    /// <summary>Biblioteca que se usa mientras el usuario no elija otra.</summary>
    public string DefaultLibraryFolder { get; } = dataFolder != null
        ? Path.Combine(dataFolder, "Biblioteca")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "Soundboard");

    /// <summary>Crea la biblioteca por defecto. Devuelve null si no se puede, y entonces la elige el usuario.</summary>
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

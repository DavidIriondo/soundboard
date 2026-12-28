using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Soundboard.App.Services;

/// <summary>Un dispositivo elegido. El nombre sirve para mencionarlo cuando no está conectado.</summary>
internal sealed record SavedDevice(string Id, string Name);

internal enum AppLanguage { System, Spanish, English }

internal enum AppTheme { System, Light, Dark }

internal sealed class AppSettings
{
    public const int NormalBufferMs = 40, HighBufferMs = 80;

    public SavedDevice? Mic { get; set; }
    public SavedDevice? Cable { get; set; }
    public SavedDevice? Headphones { get; set; }
    public string? LibraryFolder { get; set; }
    public int MicVolume { get; set; } = 100;
    public int CableVolume { get; set; } = 100;
    public int HeadphonesVolume { get; set; } = 100;
    public bool MicMuted { get; set; }
    public bool HighProtection { get; set; }
    public AppLanguage Language { get; set; }
    public AppTheme Theme { get; set; }

    /// <summary>Rutas completas de los sonidos favoritos.</summary>
    public HashSet<string> Favorites { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Atajo de teclado de cada sonido, por su ruta completa.</summary>
    public Dictionary<string, Shortcut> Shortcuts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonIgnore]
    public TimeSpan Buffer => TimeSpan.FromMilliseconds(HighProtection ? HighBufferMs : NormalBufferMs);
}

/// <summary>Guarda los ajustes en un archivo JSON.</summary>
internal sealed class SettingsStore(AppPaths paths)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(paths.SettingsFile)) return new AppSettings();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(paths.SettingsFile), Options) ?? new AppSettings();
            // El lector de JSON crea las colecciones sin el comparador que ignora mayúsculas.
            settings.Favorites = new HashSet<string>(settings.Favorites ?? [], StringComparer.OrdinalIgnoreCase);
            settings.Shortcuts = new Dictionary<string, Shortcut>(settings.Shortcuts ?? [], StringComparer.OrdinalIgnoreCase);
            settings.MicVolume = Math.Clamp(settings.MicVolume, 0, 200);
            settings.CableVolume = Math.Clamp(settings.CableVolume, 0, 200);
            settings.HeadphonesVolume = Math.Clamp(settings.HeadphonesVolume, 0, 200);
            return settings;
        }
        catch (JsonException)
        {
            // Archivo dañado: se aparta para no perderlo y se empieza de cero.
            File.Move(paths.SettingsFile, paths.SettingsFile + ".bak", overwrite: true);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(paths.DataFolder);
        string temporary = paths.SettingsFile + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, Options));
        File.Move(temporary, paths.SettingsFile, overwrite: true);
    }
}

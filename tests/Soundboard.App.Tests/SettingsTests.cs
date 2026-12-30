using System.IO;
using Soundboard.App.Services;

namespace Soundboard.App.Tests;

public class SettingsTests : TempFolder
{
    private SettingsStore Store => new(new AppPaths(At("datos")));

    [Fact]
    public void Sin_archivo_usa_los_valores_por_defecto()
    {
        var settings = Store.Load();
        Assert.Equal(100, settings.CableVolume);
        Assert.Null(settings.LibraryFolder);
        Assert.False(Directory.Exists(At("datos")));
    }

    [Fact]
    public void Recuerda_lo_guardado()
    {
        Store.Save(new AppSettings
        {
            Mic = new SavedDevice("id", "Micrófono"), LibraryFolder = @"C:\Música", HeadphonesVolume = 65,
            MicMuted = true, HighProtection = true, Language = AppLanguage.English, Favorites = { @"C:\Música\Grillos.mp3" }
        });
        var settings = Store.Load();
        Assert.Equal(new SavedDevice("id", "Micrófono"), settings.Mic);
        Assert.Equal(65, settings.HeadphonesVolume);
        Assert.True(settings.MicMuted);
        Assert.Equal(80, settings.Buffer.TotalMilliseconds);
        Assert.Equal(AppLanguage.English, settings.Language);
        Assert.Contains(@"c:\música\GRILLOS.mp3", settings.Favorites);
    }

    [Fact]
    public void Un_archivo_danado_se_aparta_y_no_impide_arrancar()
    {
        Directory.CreateDirectory(At("datos"));
        File.WriteAllText(At("datos", "settings.json"), "{ roto");
        Assert.Equal(100, Store.Load().MicVolume);
        Assert.Equal("{ roto", File.ReadAllText(At("datos", "settings.json.bak")));
    }
}

public sealed class PathsTests : TempFolder
{
    [Fact]
    public void La_biblioteca_y_los_ajustes_no_estan_en_la_carpeta_que_borra_el_desinstalador()
    {
        string program = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DavidIriondo.Soundboard");
        var paths = new AppPaths();
        Assert.DoesNotContain(program, paths.DefaultLibraryFolder, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(program, paths.DataFolder, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Crea_la_biblioteca_por_defecto()
    {
        string? library = new AppPaths(Folder).CreateDefaultLibrary();
        Assert.True(Directory.Exists(library));
    }
}

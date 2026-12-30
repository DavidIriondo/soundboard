using System.IO;
using Soundboard.App.Services;

namespace Soundboard.App.Tests;

public class SettingsTests : TempFolder
{
    private SettingsStore Store => new(new AppPaths(At("data")));

    [Fact]
    public void Without_a_file_it_uses_the_defaults()
    {
        var settings = Store.Load();
        Assert.Equal(100, settings.CableVolume);
        Assert.Null(settings.LibraryFolder);
        Assert.False(Directory.Exists(At("data")));
    }

    [Fact]
    public void Remembers_what_was_saved()
    {
        Store.Save(new AppSettings
        {
            Mic = new SavedDevice("id", "Microphone"), LibraryFolder = @"C:\Café", HeadphonesVolume = 65,
            MicMuted = true, HighProtection = true, Language = AppLanguage.English, Favorites = { @"C:\Café\Crickets.mp3" }
        });
        var settings = Store.Load();
        Assert.Equal(new SavedDevice("id", "Microphone"), settings.Mic);
        Assert.Equal(65, settings.HeadphonesVolume);
        Assert.True(settings.MicMuted);
        Assert.Equal(80, settings.Buffer.TotalMilliseconds);
        Assert.Equal(AppLanguage.English, settings.Language);
        Assert.Contains(@"c:\café\CRICKETS.mp3", settings.Favorites);
    }

    [Fact]
    public void A_damaged_file_is_set_aside_and_does_not_prevent_starting()
    {
        Directory.CreateDirectory(At("data"));
        File.WriteAllText(At("data", "settings.json"), "{ broken");
        Assert.Equal(100, Store.Load().MicVolume);
        Assert.Equal("{ broken", File.ReadAllText(At("data", "settings.json.bak")));
    }
}

public sealed class PathsTests : TempFolder
{
    [Fact]
    public void The_library_and_the_settings_are_not_in_the_folder_deleted_by_the_uninstaller()
    {
        string program = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DavidIriondo.Soundboard");
        var paths = new AppPaths();
        Assert.DoesNotContain(program, paths.DefaultLibraryFolder, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(program, paths.DataFolder, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Creates_the_default_library()
    {
        string? library = new AppPaths(Folder).CreateDefaultLibrary();
        Assert.True(Directory.Exists(library));
    }
}

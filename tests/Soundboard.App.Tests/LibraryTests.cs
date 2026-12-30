using System.IO;
using Soundboard.App.Services;
using Soundboard.Windows;

namespace Soundboard.App.Tests;

public class LibraryTests : TempFolder
{
    private readonly SoundLibrary _library;

    public LibraryTests()
    {
        Directory.CreateDirectory(At("library"));
        Directory.CreateDirectory(At("outside"));
        _library = new SoundLibrary(At("library"));
    }

    private string Outside(string name, double seconds = 1)
    {
        SoundFile.SaveWav(Silence(seconds), At("outside", name));
        return At("outside", name);
    }

    [Fact]
    public void Only_shows_MP3_and_WAV()
    {
        _library.SaveClip(Silence(), "a");
        File.WriteAllText(At("library", "note.txt"), "");
        Assert.Equal([At("library", "a.wav")], _library.List());
        Assert.Empty(new SoundLibrary(At("missing")).List());
    }

    [Fact]
    public void Importing_copies_without_moving_or_overwriting()
    {
        string source = Outside("Crickets.wav");
        Assert.Equal(At("library", "Crickets.wav"), _library.Import(source));
        Assert.Equal(At("library", "Crickets (2).wav"), _library.Import(source));
        Assert.True(File.Exists(source));
        Assert.Equal(2, Directory.GetFiles(At("library")).Length);
    }

    [Fact]
    public void Importing_something_already_in_the_library_does_not_duplicate_it()
    {
        string path = _library.SaveClip(Silence(), "a");
        Assert.Equal(path, _library.Import(path));
        Assert.Single(_library.List());
    }

    [Fact]
    public void Importing_rejects_unusable_files_and_leaves_nothing_behind()
    {
        File.WriteAllText(At("outside", "broken.mp3"), "not audio");
        Assert.Equal(SoundFileError.Unreadable, Assert.Throws<SoundFileException>(() => _library.Import(At("outside", "broken.mp3"))).Error);
        Assert.Equal(SoundFileError.TooLong, Assert.Throws<SoundFileException>(() => _library.Import(Outside("long.wav", 602))).Error);
        Assert.Empty(Directory.GetFiles(At("library")));
    }

    [Theory]
    [InlineData("  ", NameProblem.Empty)]
    [InlineData("a/b", NameProblem.InvalidCharacters)]
    [InlineData("what?", NameProblem.InvalidCharacters)]
    [InlineData("end.", NameProblem.InvalidCharacters)]
    [InlineData("nul", NameProblem.Reserved)]
    [InlineData("com1.txt", NameProblem.Reserved)]
    [InlineData(" CRICKETS ", NameProblem.Taken)]
    [InlineData("Portals, the entrance", NameProblem.None)]
    public void Checks_names(string name, object expected)
    {
        _library.SaveClip(Silence(), "Crickets");
        Assert.Equal((NameProblem)expected, _library.Check(name));
    }

    [Fact]
    public void The_cache_returns_the_same_sound_until_the_file_changes()
    {
        string path = _library.SaveClip(Silence(), "a");
        var cache = new ClipCache();
        var first = cache.Load(path);
        Assert.Same(first, cache.Load(path));
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Assert.NotSame(first, cache.Load(path));
    }
}

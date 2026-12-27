using System.IO;
using Soundboard.App.Services;
using Soundboard.Windows;

namespace Soundboard.App.Tests;

public class LibraryTests : TempFolder
{
    private readonly SoundLibrary _library;

    public LibraryTests()
    {
        Directory.CreateDirectory(At("biblioteca"));
        Directory.CreateDirectory(At("fuera"));
        _library = new SoundLibrary(At("biblioteca"));
    }

    private string Outside(string name, double seconds = 1)
    {
        SoundFile.SaveWav(Silence(seconds), At("fuera", name));
        return At("fuera", name);
    }

    [Fact]
    public void Solo_muestra_MP3_y_WAV()
    {
        _library.SaveClip(Silence(), "a");
        File.WriteAllText(At("biblioteca", "nota.txt"), "");
        Assert.Equal([At("biblioteca", "a.wav")], _library.List());
        Assert.Empty(new SoundLibrary(At("no existe")).List());
    }

    [Fact]
    public void Importar_copia_sin_mover_ni_sobrescribir()
    {
        string source = Outside("Grillos.wav");
        Assert.Equal(At("biblioteca", "Grillos.wav"), _library.Import(source));
        Assert.Equal(At("biblioteca", "Grillos (2).wav"), _library.Import(source));
        Assert.True(File.Exists(source));
        Assert.Equal(2, Directory.GetFiles(At("biblioteca")).Length);
    }

    [Fact]
    public void Importar_algo_que_ya_esta_en_la_biblioteca_no_lo_duplica()
    {
        string path = _library.SaveClip(Silence(), "a");
        Assert.Equal(path, _library.Import(path));
        Assert.Single(_library.List());
    }

    [Fact]
    public void Importar_rechaza_lo_que_no_sirve_sin_dejar_restos()
    {
        File.WriteAllText(At("fuera", "roto.mp3"), "no es audio");
        Assert.Equal(SoundFileError.Unreadable, Assert.Throws<SoundFileException>(() => _library.Import(At("fuera", "roto.mp3"))).Error);
        Assert.Equal(SoundFileError.TooLong, Assert.Throws<SoundFileException>(() => _library.Import(Outside("largo.wav", 602))).Error);
        Assert.Empty(Directory.GetFiles(At("biblioteca")));
    }

    [Theory]
    [InlineData("  ", NameProblem.Empty)]
    [InlineData("a/b", NameProblem.InvalidCharacters)]
    [InlineData("¿qué?", NameProblem.InvalidCharacters)]
    [InlineData("fin.", NameProblem.InvalidCharacters)]
    [InlineData("nul", NameProblem.Reserved)]
    [InlineData("com1.algo", NameProblem.Reserved)]
    [InlineData(" GRILLOS ", NameProblem.Taken)]
    [InlineData("Portals, la entrada", NameProblem.None)]
    public void Comprueba_los_nombres(string name, object expected)
    {
        _library.SaveClip(Silence(), "Grillos");
        Assert.Equal((NameProblem)expected, _library.Check(name));
    }

    [Fact]
    public void La_cache_devuelve_el_mismo_sonido_hasta_que_cambia_el_archivo()
    {
        string path = _library.SaveClip(Silence(), "a");
        var cache = new ClipCache();
        var first = cache.Load(path);
        Assert.Same(first, cache.Load(path));
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Assert.NotSame(first, cache.Load(path));
    }
}

using NAudio.Wave;
using Soundboard.Core;

namespace Soundboard.Windows.Tests;

public sealed class SoundFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("soundboard-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string File(string name) => Path.Combine(_folder, name);

    private static AudioClip Tone(double seconds, int rate = 44100)
    {
        var left = new float[(int)(seconds * rate)];
        for (int i = 0; i < left.Length; i++) left[i] = 0.5f * MathF.Sin(2 * MathF.PI * 440 * i / rate);
        return new AudioClip("tono", rate, left, new float[left.Length]);
    }

    private SoundFileError ErrorOf(string name) =>
        Assert.Throws<SoundFileException>(() => SoundFile.Load(File(name))).Error;

    [Fact]
    public void Un_WAV_guardado_se_vuelve_a_leer_igual()
    {
        var clip = Tone(1.5);
        SoundFile.SaveWav(clip, File("tono.wav"));
        var copy = SoundFile.Load(File("tono.wav"));
        Assert.Equal(clip.Frames, copy.Frames);
        Assert.Equal("tono", copy.Name);
        for (int i = 0; i < clip.Frames; i++) Assert.Equal(clip.Left[i], copy.Left[i], 0.0001f);
        Assert.Equal(0, copy.Right[1000]);
        Assert.Equal(1.5, SoundFile.ReadDuration(File("tono.wav")).TotalSeconds, 0.01);
    }

    [Fact]
    public void Lee_MP3()
    {
        SoundFile.SaveWav(Tone(2), File("tono.wav"));
        using (var reader = new WaveFileReader(File("tono.wav")))
            MediaFoundationEncoder.EncodeToMp3(reader, File("tono.mp3"), 192000);
        Assert.InRange(SoundFile.Load(File("tono.mp3")).Duration.TotalSeconds, 1.95, 2.15);
        Assert.InRange(SoundFile.ReadDuration(File("tono.mp3")).TotalSeconds, 1.95, 2.15);
    }

    [Fact]
    public void Guardar_no_sobrescribe_ni_deja_restos()
    {
        SoundFile.SaveWav(Tone(1), File("a.wav"));
        long size = new FileInfo(File("a.wav")).Length;
        Assert.Throws<IOException>(() => SoundFile.SaveWav(Tone(2), File("a.wav")));
        Assert.Equal(size, new FileInfo(File("a.wav")).Length);
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void Cada_problema_tiene_su_error()
    {
        System.IO.File.WriteAllText(File("roto.mp3"), "esto no es audio");
        System.IO.File.WriteAllText(File("nota.txt"), "hola");
        SoundFile.SaveWav(Tone(605, 8000), File("largo.wav"));
        Assert.Equal(SoundFileError.Unreadable, ErrorOf("roto.mp3"));
        Assert.Equal(SoundFileError.UnsupportedFormat, ErrorOf("nota.txt"));
        Assert.Equal(SoundFileError.NotFound, ErrorOf("nada.wav"));
        Assert.Equal(SoundFileError.TooLong, ErrorOf("largo.wav"));
    }
}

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
        return new AudioClip("tone", rate, left, new float[left.Length]);
    }

    private SoundFileError ErrorOf(string name) =>
        Assert.Throws<SoundFileException>(() => SoundFile.Load(File(name))).Error;

    [Fact]
    public void A_saved_WAV_reads_back_the_same()
    {
        var clip = Tone(1.5);
        SoundFile.SaveWav(clip, File("tone.wav"));
        var copy = SoundFile.Load(File("tone.wav"));
        Assert.Equal(clip.Frames, copy.Frames);
        Assert.Equal("tone", copy.Name);
        for (int i = 0; i < clip.Frames; i++) Assert.Equal(clip.Left[i], copy.Left[i], 0.0001f);
        Assert.Equal(0, copy.Right[1000]);
        Assert.Equal(1.5, SoundFile.ReadDuration(File("tone.wav")).TotalSeconds, 0.01);
    }

    [Fact]
    public void Reads_MP3()
    {
        SoundFile.SaveWav(Tone(2), File("tone.wav"));
        using (var reader = new WaveFileReader(File("tone.wav")))
            MediaFoundationEncoder.EncodeToMp3(reader, File("tone.mp3"), 192000);
        Assert.InRange(SoundFile.Load(File("tone.mp3")).Duration.TotalSeconds, 1.95, 2.15);
        Assert.InRange(SoundFile.ReadDuration(File("tone.mp3")).TotalSeconds, 1.95, 2.15);
    }

    [Fact]
    public void Saving_does_not_overwrite_or_leave_anything_behind()
    {
        SoundFile.SaveWav(Tone(1), File("a.wav"));
        long size = new FileInfo(File("a.wav")).Length;
        Assert.Throws<IOException>(() => SoundFile.SaveWav(Tone(2), File("a.wav")));
        Assert.Equal(size, new FileInfo(File("a.wav")).Length);
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void Each_problem_has_its_own_error()
    {
        System.IO.File.WriteAllText(File("broken.mp3"), "this is not audio");
        System.IO.File.WriteAllText(File("note.txt"), "hello");
        SoundFile.SaveWav(Tone(605, 8000), File("long.wav"));
        Assert.Equal(SoundFileError.Unreadable, ErrorOf("broken.mp3"));
        Assert.Equal(SoundFileError.UnsupportedFormat, ErrorOf("note.txt"));
        Assert.Equal(SoundFileError.NotFound, ErrorOf("missing.wav"));
        Assert.Equal(SoundFileError.TooLong, ErrorOf("long.wav"));
    }
}

using NAudio.Wave;
using Soundboard.Core;

namespace Soundboard.Windows;

/// <summary>Reads MP3 and WAV with the Windows codecs (Media Foundation) and writes WAV.</summary>
public static class SoundFile
{
    /// <summary>Sounds are loaded whole into memory: 10 minutes already take about 230 MB.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(10);

    public static bool IsSupported(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".wav";

    /// <summary>Duration according to the file, without reading all of it.</summary>
    /// <exception cref="SoundFileException"/>
    public static TimeSpan ReadDuration(string path) => Read(path, reader =>
        reader.TotalTime > TimeSpan.Zero ? reader.TotalTime : throw new SoundFileException(SoundFileError.Empty, path));

    /// <exception cref="SoundFileException"/>
    public static AudioClip Load(string path) => Read(path, reader =>
    {
        var samples = reader.ToSampleProvider();
        int rate = samples.WaveFormat.SampleRate, channels = samples.WaveFormat.Channels;
        long maxFrames = (long)((MaxDuration.TotalSeconds + 1) * rate);
        if (reader.TotalTime > MaxDuration + TimeSpan.FromSeconds(1))
            throw new SoundFileException(SoundFileError.TooLong, path);

        // The declared duration may be approximate: good for allocating, not for stopping.
        int frames = 0;
        var left = new float[(int)Math.Min(maxFrames, (reader.TotalTime.TotalSeconds + 0.5) * rate)];
        var right = new float[left.Length];
        var block = new float[rate / 4 * channels];
        int read;
        while ((read = samples.Read(block)) > 0)
        {
            int count = read / channels;
            if (frames + count > maxFrames) throw new SoundFileException(SoundFileError.TooLong, path);
            if (frames + count > left.Length)
            {
                Array.Resize(ref left, Math.Max(left.Length * 2, frames + count));
                Array.Resize(ref right, left.Length);
            }
            for (int i = 0; i < count; i++, frames++)
            {
                left[frames] = block[i * channels];
                right[frames] = block[i * channels + (channels > 1 ? 1 : 0)];
            }
        }
        if (frames == 0) throw new SoundFileException(SoundFileError.Empty, path);
        Array.Resize(ref left, frames);
        Array.Resize(ref right, frames);
        return new AudioClip(Path.GetFileNameWithoutExtension(path), rate, left, right);
    });

    /// <summary>Writes a 16-bit WAV. Never overwrites: if the file exists, it throws IOException.</summary>
    public static void SaveWav(AudioClip clip, string path)
    {
        // Written separately and renamed at the end, so as not to leave a half-written file.
        string temporary = path + ".tmp";
        try
        {
            using (var writer = new WaveFileWriter(temporary, new WaveFormat(clip.SampleRate, 16, 2)))
            {
                var block = new float[8192];
                for (int done = 0; done < clip.Frames;)
                {
                    int count = Math.Min(block.Length / 2, clip.Frames - done);
                    for (int i = 0; i < count; i++)
                    {
                        block[2 * i] = Math.Clamp(clip.Left[done + i], -1, 1);
                        block[2 * i + 1] = Math.Clamp(clip.Right[done + i], -1, 1);
                    }
                    writer.WriteSamples(block, 0, count * 2);
                    done += count;
                }
            }
            File.Move(temporary, path, overwrite: false);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static T Read<T>(string path, Func<MediaFoundationReader, T> use)
    {
        if (!IsSupported(path)) throw new SoundFileException(SoundFileError.UnsupportedFormat, path);
        if (!File.Exists(path)) throw new SoundFileException(SoundFileError.NotFound, path);
        try
        {
            using var reader = new MediaFoundationReader(path,
                new MediaFoundationReader.MediaFoundationReaderSettings { RequestFloatOutput = true });
            return use(reader);
        }
        catch (Exception e) when (e is not SoundFileException and not OutOfMemoryException)
        {
            throw new SoundFileException(SoundFileError.Unreadable, path, e);
        }
    }
}

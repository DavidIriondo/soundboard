using NAudio.Wave;
using Soundboard.Core;

namespace Soundboard.Windows;

/// <summary>Carga MP3 y WAV con los códecs de Windows (Media Foundation).</summary>
public static class ClipLoader
{
    /// <summary>Los sonidos se cargan enteros en memoria: 10 minutos ya son unos 230 MB.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(10);

    public static AudioClip Load(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"No existe el archivo: {path}");
        if (Path.GetExtension(path).ToLowerInvariant() is not (".mp3" or ".wav"))
            throw new NotSupportedException("Solo se admiten archivos MP3 y WAV.");

        using var reader = new MediaFoundationReader(path,
            new MediaFoundationReader.MediaFoundationReaderSettings { RequestFloatOutput = true });
        var samples = reader.ToSampleProvider();
        int rate = samples.WaveFormat.SampleRate, channels = samples.WaveFormat.Channels;
        long maxFrames = (long)(MaxDuration.TotalSeconds * rate);

        var left = new List<float>();
        var right = new List<float>();
        var block = new float[rate * channels];
        int read;
        while ((read = samples.Read(block)) > 0)
        {
            for (int i = 0; i + channels <= read; i += channels)
            {
                left.Add(block[i]);
                right.Add(block[channels > 1 ? i + 1 : i]);
            }
            if (left.Count > maxFrames)
                throw new NotSupportedException($"El sonido dura más de {MaxDuration.TotalMinutes:0} minutos.");
        }
        if (left.Count == 0) throw new InvalidDataException("El archivo no contiene audio.");
        return new AudioClip(Path.GetFileName(path), rate, left.ToArray(), right.ToArray());
    }
}

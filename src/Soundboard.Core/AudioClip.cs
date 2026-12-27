namespace Soundboard.Core;

/// <summary>Un sonido completo en memoria, en estéreo.</summary>
public sealed class AudioClip
{
    private readonly float[] _left, _right;

    public AudioClip(string name, int sampleRate, float[] left, float[] right)
    {
        if (left.Length != right.Length) throw new ArgumentException("Los dos canales deben medir lo mismo.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        (Name, SampleRate, _left, _right) = (name, sampleRate, left, right);
    }

    public string Name { get; }
    public int SampleRate { get; }
    public int Frames => _left.Length;
    public TimeSpan Duration => TimeSpan.FromSeconds((double)Frames / SampleRate);
    public ReadOnlySpan<float> Left => _left;
    public ReadOnlySpan<float> Right => _right;

    /// <summary>Convierte el sonido de antemano para no gastar CPU en el hilo de audio.</summary>
    public AudioClip ResampleTo(int sampleRate)
    {
        if (sampleRate == SampleRate) return this;
        var kernel = new SincKernel(SampleRate, sampleRate);
        return new AudioClip(Name, sampleRate,
            Resample(_left, kernel, SampleRate, sampleRate),
            Resample(_right, kernel, SampleRate, sampleRate));
    }

    private static float[] Resample(float[] input, SincKernel kernel, int from, int to)
    {
        var padded = new float[input.Length + kernel.Taps * 2];
        input.CopyTo(padded, kernel.Half - 1);
        var output = new float[checked((int)((long)input.Length * to / from))];
        for (int i = 0; i < output.Length; i++)
        {
            long position = (long)i * from;
            output[i] = kernel.Interpolate(padded.AsSpan((int)(position / to)), (double)(position % to) / to);
        }
        return output;
    }
}

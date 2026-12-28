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

    /// <summary>
    /// Copia el tramo entre dos tiempos. Los bordes se suavizan durante unos milisegundos
    /// para que el corte no haga "clic".
    /// </summary>
    public AudioClip Slice(TimeSpan start, TimeSpan end)
    {
        int from = Math.Clamp((int)Math.Round(start.TotalSeconds * SampleRate), 0, Frames);
        int to = Math.Clamp((int)Math.Round(end.TotalSeconds * SampleRate), 0, Frames);
        if (to <= from) throw new ArgumentException("El final debe ir después del inicio.");

        float[] left = _left[from..to], right = _right[from..to];
        int fade = Math.Min(SampleRate / 200, left.Length / 2);
        for (int i = 0; i < fade; i++)
        {
            float gain = (float)i / fade;
            // El principio y el final del archivo original ya son como deben ser.
            if (from > 0)
            {
                left[i] *= gain;
                right[i] *= gain;
            }
            if (to < Frames)
            {
                left[^(i + 1)] *= gain;
                right[^(i + 1)] *= gain;
            }
        }
        return new AudioClip(Name, SampleRate, left, right);
    }
}

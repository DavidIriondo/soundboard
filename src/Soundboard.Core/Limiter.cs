namespace Soundboard.Core;

/// <summary>Evita que el audio sature: baja al instante ante un pico y se recupera en ~100 ms.</summary>
internal sealed class Limiter(int sampleRate)
{
    private const float Ceiling = 0.98f;
    private readonly float _release = 1 - MathF.Exp(-1f / (0.1f * sampleRate));
    private float _gain = 1;
    private float _peak;

    /// <summary>Pico de salida desde la última consulta.</summary>
    public float TakePeak() => Interlocked.Exchange(ref _peak, 0);

    public void Apply(Span<float> stereo)
    {
        float peak = 0;
        for (int i = 0; i + 1 < stereo.Length; i += 2)
        {
            float loudest = Math.Max(Math.Abs(stereo[i]), Math.Abs(stereo[i + 1]));
            _gain += (1 - _gain) * _release;
            if (loudest * _gain > Ceiling) _gain = Ceiling / loudest;
            stereo[i] *= _gain;
            stereo[i + 1] *= _gain;
            peak = Math.Max(peak, loudest * _gain);
        }
        if (peak > Volatile.Read(ref _peak)) Volatile.Write(ref _peak, peak);
    }
}

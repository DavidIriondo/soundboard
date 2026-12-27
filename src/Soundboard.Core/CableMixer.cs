namespace Soundboard.Core;

/// <summary>Mezcla el micro (mono) con el sonido (estéreo) y evita que la suma sature.</summary>
internal sealed class CableMixer(DriftCompensatedBuffer mic, ClipPlayer clip, int sampleRate) : IAudioSource
{
    private const float Ceiling = 0.98f;
    private readonly float[] _mic = new float[sampleRate];
    private readonly float _release = 1 - MathF.Exp(-1f / (0.1f * sampleRate));
    private float _limiterGain = 1;
    private float _micPeak;

    public SmoothGain MicGain { get; } = new();

    /// <summary>Pico del micro desde la última consulta, ya con su volumen aplicado.</summary>
    public float TakeMicPeak() => Interlocked.Exchange(ref _micPeak, 0);

    public void Read(Span<float> stereo)
    {
        while (stereo.Length > _mic.Length * 2)
        {
            Read(stereo[..(_mic.Length * 2)]);
            stereo = stereo[(_mic.Length * 2)..];
        }

        var voice = _mic.AsSpan(0, stereo.Length / 2);
        mic.Read(voice);
        MicGain.Apply(voice, channels: 1);
        clip.Read(stereo);

        float peak = 0;
        for (int i = 0; i < voice.Length; i++)
        {
            peak = Math.Max(peak, Math.Abs(voice[i]));
            float left = stereo[2 * i] + voice[i], right = stereo[2 * i + 1] + voice[i];

            // Limitador: baja al instante si hay un pico y se recupera en ~100 ms.
            float loudest = Math.Max(Math.Abs(left), Math.Abs(right));
            _limiterGain += (1 - _limiterGain) * _release;
            if (loudest * _limiterGain > Ceiling) _limiterGain = Ceiling / loudest;

            stereo[2 * i] = left * _limiterGain;
            stereo[2 * i + 1] = right * _limiterGain;
        }
        if (peak > Volatile.Read(ref _micPeak)) Volatile.Write(ref _micPeak, peak);
    }
}

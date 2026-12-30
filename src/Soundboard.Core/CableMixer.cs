namespace Soundboard.Core;

/// <summary>Mixes the mic (mono) with the sound (stereo) and keeps the sum from clipping.</summary>
internal sealed class CableMixer(ClipPlayer clip, SmoothGain micGain, Limiter limiter, int sampleRate) : IAudioSource
{
    private readonly float[] _voice = new float[sampleRate];
    private volatile DriftCompensatedBuffer? _mic;
    private float _micPeak;

    /// <summary>The mic can be changed or removed without stopping the output.</summary>
    public DriftCompensatedBuffer? Mic
    {
        get => _mic;
        set => _mic = value;
    }

    /// <summary>Mic peak since the last query, with its volume already applied.</summary>
    public float TakeMicPeak() => Interlocked.Exchange(ref _micPeak, 0);

    public void Read(Span<float> stereo)
    {
        while (stereo.Length > _voice.Length * 2)
        {
            Read(stereo[..(_voice.Length * 2)]);
            stereo = stereo[(_voice.Length * 2)..];
        }

        clip.Read(stereo);
        if (_mic is { } mic)
        {
            var voice = _voice.AsSpan(0, stereo.Length / 2);
            mic.Read(voice);
            micGain.Apply(voice, channels: 1);

            float peak = 0;
            for (int i = 0; i < voice.Length; i++)
            {
                peak = Math.Max(peak, Math.Abs(voice[i]));
                stereo[2 * i] += voice[i];
                stereo[2 * i + 1] += voice[i];
            }
            if (peak > Volatile.Read(ref _micPeak)) Volatile.Write(ref _micPeak, peak);
        }
        limiter.Apply(stereo);
    }
}

/// <summary>What the user hears: only the sound, without their mic.</summary>
internal sealed class HeadphonesMixer(ClipPlayer clip, Limiter limiter) : IAudioSource
{
    public void Read(Span<float> stereo)
    {
        clip.Read(stereo);
        limiter.Apply(stereo);
    }
}

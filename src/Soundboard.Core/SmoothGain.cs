namespace Soundboard.Core;

/// <summary>Volumen que cambia en rampa a lo largo de un bloque, sin chasquidos.</summary>
internal sealed class SmoothGain
{
    private volatile float _target = 1;
    private float _current = 1;

    public float Target
    {
        get => _target;
        set => _target = value;
    }

    public void Apply(Span<float> samples, int channels)
    {
        float target = _target;
        int frames = samples.Length / channels;
        if (frames == 0) return;
        float step = (target - _current) / frames;
        for (int f = 0; f < frames; f++)
        {
            float gain = _current + step * (f + 1);
            for (int c = 0; c < channels; c++) samples[f * channels + c] *= gain;
        }
        _current = target;
    }
}

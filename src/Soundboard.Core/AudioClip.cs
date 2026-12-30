namespace Soundboard.Core;

/// <summary>A whole sound in memory, in stereo.</summary>
public sealed class AudioClip
{
    private readonly float[] _left, _right;

    public AudioClip(string name, int sampleRate, float[] left, float[] right)
    {
        if (left.Length != right.Length) throw new ArgumentException("Both channels must have the same length.");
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
    /// Copies the range between two times. The edges are smoothed over a few milliseconds
    /// so that the cut does not click.
    /// </summary>
    public AudioClip Slice(TimeSpan start, TimeSpan end)
    {
        int from = Math.Clamp((int)Math.Round(start.TotalSeconds * SampleRate), 0, Frames);
        int to = Math.Clamp((int)Math.Round(end.TotalSeconds * SampleRate), 0, Frames);
        if (to <= from) throw new ArgumentException("The end must come after the start.");

        float[] left = _left[from..to], right = _right[from..to];
        int fade = Math.Min(SampleRate / 200, left.Length / 2);
        for (int i = 0; i < fade; i++)
        {
            float gain = (float)i / fade;
            // The start and end of the original file are already as they should be.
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

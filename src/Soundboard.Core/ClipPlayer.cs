namespace Soundboard.Core;

/// <summary>
/// Plays a sound with its own cursor and volume. Each output has its own player, so the
/// cable and the headphones each follow their own clock and need no synchronization.
/// The sound is converted to the output's sample rate as it plays.
/// </summary>
internal sealed class ClipPlayer(int outputRate, SmoothGain gain) : IAudioSource
{
    private readonly int _fadeFrames = outputRate / 100;

    /// <summary>A sound in progress. Whoever gives the order creates it, and only the audio thread advances it.</summary>
    private sealed class Voice
    {
        private readonly AudioClip _clip;
        private readonly int _outputRate;
        private readonly SincKernel? _kernel;
        private readonly float[] _edge;
        private readonly long _frames;
        private long _position;

        public Voice(AudioClip clip, int outputRate)
        {
            (_clip, _outputRate) = (clip, outputRate);
            _kernel = clip.SampleRate == outputRate ? null : new SincKernel(clip.SampleRate, outputRate);
            _edge = new float[_kernel?.Taps ?? 0];
            _frames = (long)clip.Frames * outputRate / clip.SampleRate;
        }

        public bool Ended => _position >= _frames;
        public TimeSpan Position => TimeSpan.FromSeconds((double)Volatile.Read(ref _position) / _outputRate);

        /// <summary>Adds the sound to the output, with a volume that falls from fadeLeft to zero.</summary>
        public int AddTo(Span<float> stereo, int fadeLeft, int fadeLength)
        {
            int count = (int)Math.Min(stereo.Length / 2, _frames - _position);
            if (fadeLength > 0) count = Math.Min(count, fadeLeft);
            for (int i = 0; i < count; i++)
            {
                float fade = fadeLength > 0 ? (float)(fadeLeft - i - 1) / fadeLength : 1;
                long scaled = (_position + i) * _clip.SampleRate;
                int index = (int)(scaled / _outputRate);
                double fraction = (double)(scaled % _outputRate) / _outputRate;
                stereo[2 * i] += Sample(_clip.Left, index, fraction) * fade;
                stereo[2 * i + 1] += Sample(_clip.Right, index, fraction) * fade;
            }
            Volatile.Write(ref _position, _position + count);
            return count;
        }

        private float Sample(ReadOnlySpan<float> channel, int index, double fraction)
        {
            if (_kernel == null) return channel[index];
            int start = index - (_kernel.Half - 1);
            if (start >= 0 && start + _kernel.Taps <= channel.Length)
                return _kernel.Interpolate(channel.Slice(start, _kernel.Taps), fraction);

            // Near the edges, whatever is missing from the sound is silence.
            for (int i = 0; i < _edge.Length; i++)
                _edge[i] = (uint)(start + i) < (uint)channel.Length ? channel[start + i] : 0;
            return _kernel.Interpolate(_edge, fraction);
        }
    }

    /// <summary>An order to play (Voice) or to stop (null).</summary>
    private sealed record Command(Voice? Voice);

    private Command? _pending;
    private Voice? _current, _ending;
    private int _fadeLeft;
    private volatile Voice? _playing;

    public bool IsPlaying => _playing != null;
    public TimeSpan Position => _playing?.Position ?? TimeSpan.Zero;

    public void Play(AudioClip clip)
    {
        var voice = new Voice(clip, outputRate);
        _playing = voice;
        Interlocked.Exchange(ref _pending, new Command(voice));
    }

    public void Stop()
    {
        _playing = null;
        Interlocked.Exchange(ref _pending, new Command(null));
    }

    public void Read(Span<float> stereo)
    {
        stereo.Clear();
        if (Interlocked.Exchange(ref _pending, null) is { } command)
        {
            // Whatever was playing fades out in 10 ms so that it does not click.
            if (_current != null) (_ending, _fadeLeft) = (_current, _fadeFrames);
            _current = command.Voice;
        }

        if (_current != null)
        {
            _current.AddTo(stereo, 0, 0);
            if (_current.Ended)
            {
                // The end is only announced if nobody has given another order in the meantime.
                Interlocked.CompareExchange(ref _playing, null, _current);
                _current = null;
            }
        }

        if (_ending != null)
        {
            _fadeLeft -= _ending.AddTo(stereo, _fadeLeft, _fadeFrames);
            if (_fadeLeft == 0 || _ending.Ended) _ending = null;
        }

        gain.Apply(stereo, channels: 2);
    }
}

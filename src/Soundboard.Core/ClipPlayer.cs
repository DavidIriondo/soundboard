namespace Soundboard.Core;

/// <summary>
/// Reproduce un sonido con su propio cursor y volumen. Cada salida tiene el suyo, así que
/// el cable y los auriculares van cada uno con su reloj y no necesitan sincronizarse.
/// </summary>
internal sealed class ClipPlayer : IAudioSource
{
    private const int FadeFrames = 480;

    /// <summary>Una orden de reproducir (Clip) o de parar (null).</summary>
    private sealed record Command(AudioClip? Clip);

    private Command? _pending;
    private AudioClip? _current, _ending;
    private int _position, _endingPosition, _fadeLeft;
    private volatile bool _isPlaying;

    public SmoothGain Gain { get; } = new();
    public bool IsPlaying => _isPlaying;

    public void Play(AudioClip clip)
    {
        _isPlaying = true;
        Interlocked.Exchange(ref _pending, new Command(clip));
    }

    public void Stop() => Interlocked.Exchange(ref _pending, new Command(null));

    public void Read(Span<float> stereo)
    {
        stereo.Clear();
        if (Interlocked.Exchange(ref _pending, null) is { } command)
        {
            // Lo que sonaba se apaga en 10 ms para que no haga "clic".
            if (_current != null) (_ending, _endingPosition, _fadeLeft) = (_current, _position, FadeFrames);
            (_current, _position) = (command.Clip, 0);
        }

        if (_current != null)
        {
            int frames = Math.Min(stereo.Length / 2, _current.Frames - _position);
            var left = _current.Left.Slice(_position, frames);
            var right = _current.Right.Slice(_position, frames);
            for (int i = 0; i < frames; i++)
            {
                stereo[2 * i] = left[i];
                stereo[2 * i + 1] = right[i];
            }
            _position += frames;
            if (_position >= _current.Frames) _current = null;
        }

        if (_ending != null)
        {
            int frames = Math.Min(Math.Min(stereo.Length / 2, _fadeLeft), _ending.Frames - _endingPosition);
            for (int i = 0; i < frames; i++, _endingPosition++, _fadeLeft--)
            {
                float fade = (float)_fadeLeft / FadeFrames;
                stereo[2 * i] += _ending.Left[_endingPosition] * fade;
                stereo[2 * i + 1] += _ending.Right[_endingPosition] * fade;
            }
            if (_fadeLeft == 0 || _endingPosition >= _ending.Frames) _ending = null;
        }

        Gain.Apply(stereo, channels: 2);
        _isPlaying = _current != null || Volatile.Read(ref _pending)?.Clip != null;
    }
}

namespace Soundboard.Core;

/// <summary>
/// Counts the times an output took longer to read than its buffer lasts,
/// which causes a dropout that the rest of the engine cannot see.
/// </summary>
internal sealed class LateReadDetector(IAudioSource source, IAudioOutput output, TimeProvider time) : IAudioSource
{
    private long _lastRead;
    private int _lateReads;

    public int LateReads => Volatile.Read(ref _lateReads);

    public void Read(Span<float> stereo)
    {
        long now = time.GetTimestamp();
        if (_lastRead != 0 && time.GetElapsedTime(_lastRead, now) > output.BufferDuration)
            Volatile.Write(ref _lateReads, _lateReads + 1);
        _lastRead = now;
        source.Read(stereo);
    }
}

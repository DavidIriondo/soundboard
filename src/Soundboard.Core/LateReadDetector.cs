namespace Soundboard.Core;

/// <summary>
/// Cuenta las veces que una salida tardó en leer más de lo que dura su búfer,
/// que es cuando se produce un corte que el resto del motor no puede ver.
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

namespace Soundboard.Core;

/// <summary>Fuente continua de audio estéreo intercalado (L, R, L, R...).</summary>
public interface IAudioSource
{
    /// <summary>
    /// Rellena todo el búfer; donde no hay audio escribe silencio.
    /// Se llama desde el hilo de audio: no debe bloquear ni reservar memoria.
    /// </summary>
    void Read(Span<float> stereo);
}

/// <summary>Un destino de audio. La salida marca el ritmo: pide muestras cuando las necesita.</summary>
public interface IAudioOutput : IDisposable
{
    string Name { get; }

    /// <summary>Frecuencia a la que la salida pide las muestras.</summary>
    int SampleRate { get; }

    /// <summary>Audio que la salida guarda por delante. Si pasa más tiempo sin leer, hay un corte.</summary>
    TimeSpan BufferDuration { get; }

    void Start(IAudioSource source);
    void Stop();

    /// <summary>La salida se ha parado sola, por ejemplo al desconectar el dispositivo.</summary>
    event Action<Exception?>? Failed;
}

/// <summary>Recibe audio mono. El span solo es válido durante la llamada.</summary>
public delegate void AudioCapturedHandler(ReadOnlySpan<float> mono);

/// <summary>Una entrada de audio, normalmente un micrófono.</summary>
public interface IAudioInput : IDisposable
{
    string Name { get; }
    int SampleRate { get; }

    void Start(AudioCapturedHandler onCaptured);
    void Stop();

    event Action<Exception?>? Failed;
}

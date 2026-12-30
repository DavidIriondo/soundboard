namespace Soundboard.Core;

/// <summary>Continuous source of interleaved stereo audio (L, R, L, R...).</summary>
public interface IAudioSource
{
    /// <summary>
    /// Fills the whole buffer, writing silence where there is no audio.
    /// Called from the audio thread: it must not block or allocate memory.
    /// </summary>
    void Read(Span<float> stereo);
}

/// <summary>An audio destination. The output sets the pace: it asks for samples when it needs them.</summary>
public interface IAudioOutput : IDisposable
{
    string Name { get; }

    /// <summary>Rate at which the output asks for samples.</summary>
    int SampleRate { get; }

    /// <summary>Audio the output keeps queued. If it goes longer than this without reading, there is a dropout.</summary>
    TimeSpan BufferDuration { get; }

    void Start(IAudioSource source);
    void Stop();

    /// <summary>The output stopped by itself, for example because the device was unplugged.</summary>
    event Action<Exception?>? Failed;
}

/// <summary>Receives mono audio. The span is only valid during the call.</summary>
public delegate void AudioCapturedHandler(ReadOnlySpan<float> mono);

/// <summary>An audio input, usually a microphone.</summary>
public interface IAudioInput : IDisposable
{
    string Name { get; }
    int SampleRate { get; }

    void Start(AudioCapturedHandler onCaptured);
    void Stop();

    event Action<Exception?>? Failed;
}

namespace Soundboard.Core;

/// <param name="MicDelay">Espera media del micro dentro del motor (sin contar Windows ni el cable).</param>
/// <param name="ClockDriftPpm">Diferencia de reloj que se está corrigiendo.</param>
/// <param name="MicUnderruns">Cortes porque el audio del micro no llegó a tiempo.</param>
/// <param name="MicResyncs">Saltos por descartar audio atrasado.</param>
public sealed record EngineStatus(
    bool IsPlaying, TimeSpan MicDelay, double ClockDriftPpm, float MicPeak,
    int MicUnderruns, int MicResyncs, int CableLateReads, int HeadphonesLateReads)
{
    public int Glitches => MicUnderruns + MicResyncs + CableLateReads + HeadphonesLateReads;
}

/// <summary>
/// Motor de la soundboard: micro + sonido al cable virtual y solo el sonido a los auriculares.
/// </summary>
public sealed class SoundboardEngine : IDisposable
{
    public const float MaxVolume = 2;

    private readonly IAudioInput _mic;
    private readonly IAudioOutput _cable, _headphones;
    private readonly DriftCompensatedBuffer _micBuffer;
    private readonly ClipPlayer _cableClip = new(), _headphonesClip = new();
    private readonly CableMixer _mixer;
    private readonly LateReadDetector _cableSource, _headphonesSource;
    private AudioClip? _forCable, _forHeadphones;

    /// <summary>El motor pasa a ser dueño de los tres dispositivos y los libera al cerrarse.</summary>
    /// <param name="micBuffer">Margen del micro. Más margen aguanta más tirones, con más retraso.</param>
    public SoundboardEngine(IAudioInput mic, IAudioOutput cable, IAudioOutput headphones,
        TimeSpan micBuffer, TimeProvider? time = null)
    {
        time ??= TimeProvider.System;
        (_mic, _cable, _headphones) = (mic, cable, headphones);
        _micBuffer = new DriftCompensatedBuffer(mic.SampleRate, cable.SampleRate, micBuffer, time);
        _mixer = new CableMixer(_micBuffer, _cableClip, cable.SampleRate);
        _cableSource = new LateReadDetector(_mixer, cable, time);
        _headphonesSource = new LateReadDetector(_headphonesClip, headphones, time);

        mic.Failed += e => DeviceFailed?.Invoke(mic.Name, e);
        cable.Failed += e => DeviceFailed?.Invoke(cable.Name, e);
        headphones.Failed += e => DeviceFailed?.Invoke(headphones.Name, e);
    }

    /// <summary>Un dispositivo ha dejado de funcionar. Puede llegar desde un hilo de audio.</summary>
    public event Action<string, Exception?>? DeviceFailed;

    /// <summary>Volumen del sonido hacia el cable (lo que oyen los demás).</summary>
    public float CableVolume
    {
        get => _cableClip.Gain.Target;
        set => _cableClip.Gain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Volumen del sonido en los auriculares (lo que oyes tú).</summary>
    public float HeadphonesVolume
    {
        get => _headphonesClip.Gain.Target;
        set => _headphonesClip.Gain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Volumen de tu voz hacia el cable.</summary>
    public float MicVolume
    {
        get => _mixer.MicGain.Target;
        set => _mixer.MicGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    public void Start()
    {
        _cable.Start(_cableSource);
        _headphones.Start(_headphonesSource);
        _mic.Start(_micBuffer.Write);
    }

    /// <summary>Prepara un sonido. No interrumpe lo que esté sonando.</summary>
    public void Load(AudioClip clip)
    {
        var forCable = clip.ResampleTo(_cable.SampleRate);
        _forHeadphones = _headphones.SampleRate == _cable.SampleRate
            ? forCable
            : clip.ResampleTo(_headphones.SampleRate);
        _forCable = forCable;
    }

    /// <summary>Reproduce desde el principio el sonido cargado.</summary>
    public void Play()
    {
        if (_forCable == null || _forHeadphones == null)
            throw new InvalidOperationException("No hay ningún sonido cargado.");
        _cableClip.Play(_forCable);
        _headphonesClip.Play(_forHeadphones);
    }

    /// <summary>Para el sonido. El micro sigue saliendo por el cable.</summary>
    public void StopSound()
    {
        _cableClip.Stop();
        _headphonesClip.Stop();
    }

    public EngineStatus GetStatus() => new(
        _cableClip.IsPlaying || _headphonesClip.IsPlaying,
        _micBuffer.Level, _micBuffer.CorrectionPpm, _mixer.TakeMicPeak(),
        _micBuffer.Underruns, _micBuffer.Resyncs, _cableSource.LateReads, _headphonesSource.LateReads);

    public void Dispose()
    {
        _mic.Dispose();
        _cable.Dispose();
        _headphones.Dispose();
    }
}

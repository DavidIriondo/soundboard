namespace Soundboard.Core;

public enum DeviceRole { Mic, Cable, Headphones }

/// <param name="IsPlaying">Hay un sonido en marcha, ya sea para todos o en escucha privada.</param>
/// <param name="Position">Tiempo reproducido del sonido.</param>
/// <param name="CablePeak">Pico enviado al cable desde la última consulta, de 0 a 1.</param>
/// <param name="MicDelay">Espera media del micro dentro del motor (sin contar Windows ni el cable).</param>
/// <param name="ClockDriftPpm">Diferencia de reloj que se está corrigiendo.</param>
/// <param name="MicUnderruns">Cortes porque el audio del micro no llegó a tiempo.</param>
/// <param name="MicResyncs">Saltos por descartar audio atrasado.</param>
public sealed record EngineStatus(
    bool IsPlaying, TimeSpan Position, float CablePeak, float MicPeak, TimeSpan MicDelay, double ClockDriftPpm,
    int MicUnderruns, int MicResyncs, int CableLateReads, int HeadphonesLateReads)
{
    public int Glitches => MicUnderruns + MicResyncs + CableLateReads + HeadphonesLateReads;
}

/// <summary>
/// Motor de la soundboard: micro + sonido al cable virtual y solo el sonido a los auriculares.
/// Cada dispositivo se puede poner, cambiar o quitar sin parar los demás.
/// </summary>
public sealed class SoundboardEngine : IDisposable
{
    public const float MaxVolume = 2;

    /// <summary>Una salida abierta y lo que suena por ella.</summary>
    private sealed record Channel(IAudioOutput Output, ClipPlayer Player, Limiter Limiter, LateReadDetector Source);

    private readonly Lock _gate = new();
    private readonly TimeProvider _time;
    private readonly SmoothGain _cableGain = new(), _headphonesGain = new(), _micGain = new();
    private IAudioInput? _mic;
    private Channel? _cable, _headphones;
    private CableMixer? _mixer;
    private volatile DriftCompensatedBuffer? _micBuffer;
    private TimeSpan _micDelay;
    private bool _disposed;

    /// <param name="micBuffer">Margen del micro. Más margen aguanta más tirones, con más retraso.</param>
    public SoundboardEngine(TimeSpan micBuffer, TimeProvider? time = null)
    {
        _micDelay = micBuffer;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// Un dispositivo ha dejado de funcionar y el motor ya lo ha soltado; los demás siguen.
    /// Puede llegar desde un hilo de audio.
    /// </summary>
    public event Action<DeviceRole, Exception?>? DeviceFailed;

    /// <summary>Volumen del sonido hacia el cable (lo que oyen los demás).</summary>
    public float CableVolume
    {
        get => _cableGain.Target;
        set => _cableGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Volumen del sonido en los auriculares (lo que oyes tú).</summary>
    public float HeadphonesVolume
    {
        get => _headphonesGain.Target;
        set => _headphonesGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Volumen de tu voz hacia el cable.</summary>
    public float MicVolume
    {
        get => _micGain.Target;
        set => _micGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Margen del micro. Se aplica al momento, con un corte mínimo en la voz.</summary>
    public TimeSpan MicBuffer
    {
        get => _micDelay;
        set
        {
            lock (_gate)
            {
                if (value == _micDelay) return;
                _micDelay = value;
                ConnectMic();
            }
        }
    }

    /// <summary>Pone un micro en marcha y cierra el anterior. Con null se queda sin micro.</summary>
    /// <remarks>El motor pasa a ser dueño del dispositivo, también si falla al arrancarlo.</remarks>
    public void SetMic(IAudioInput? mic)
    {
        lock (_gate)
        {
            Own(mic);
            _mic?.Dispose();
            _mic = mic;
            ConnectMic();
            if (mic == null) return;
            mic.Failed += e => OnMicFailed(mic, e);
            try
            {
                mic.Start(samples => _micBuffer?.Write(samples));
            }
            catch
            {
                _mic = null;
                ConnectMic();
                mic.Dispose();
                throw;
            }
        }
    }

    /// <inheritdoc cref="SetMic"/>
    /// <summary>Pone en marcha la salida virtual y cierra la anterior.</summary>
    public void SetCable(IAudioOutput? cable)
    {
        lock (_gate)
        {
            Own(cable);
            _cable?.Output.Dispose();
            (_cable, _mixer) = (null, null);
            ConnectMic();
            if (cable == null) return;

            var player = new ClipPlayer(cable.SampleRate, _cableGain);
            var limiter = new Limiter(cable.SampleRate);
            _mixer = new CableMixer(player, _micGain, limiter, cable.SampleRate);
            _cable = Open(cable, player, limiter, _mixer, DeviceRole.Cable);
            ConnectMic();
        }
    }

    /// <inheritdoc cref="SetMic"/>
    /// <summary>Pone en marcha los auriculares y cierra los anteriores.</summary>
    public void SetHeadphones(IAudioOutput? headphones)
    {
        lock (_gate)
        {
            Own(headphones);
            _headphones?.Output.Dispose();
            _headphones = null;
            if (headphones == null) return;

            var player = new ClipPlayer(headphones.SampleRate, _headphonesGain);
            var limiter = new Limiter(headphones.SampleRate);
            _headphones = Open(headphones, player, limiter, new HeadphonesMixer(player, limiter), DeviceRole.Headphones);
        }
    }

    /// <summary>Reproduce un sonido desde el principio para todos, en lugar del que estuviera sonando.</summary>
    public void Play(AudioClip clip)
    {
        lock (_gate)
        {
            _cable?.Player.Play(clip);
            _headphones?.Player.Play(clip);
        }
    }

    /// <summary>Reproduce un sonido solo en los auriculares; los demás no lo oyen.</summary>
    public void PlayPrivately(AudioClip clip)
    {
        lock (_gate)
        {
            _cable?.Player.Stop();
            _headphones?.Player.Play(clip);
        }
    }

    /// <summary>Para el sonido. El micro sigue saliendo por el cable.</summary>
    public void StopSound()
    {
        lock (_gate)
        {
            _cable?.Player.Stop();
            _headphones?.Player.Stop();
        }
    }

    public EngineStatus GetStatus()
    {
        lock (_gate)
        {
            var playing = _cable?.Player is { IsPlaying: true } c ? c
                : _headphones?.Player is { IsPlaying: true } h ? h : null;
            var mic = _micBuffer;
            return new EngineStatus(playing != null, playing?.Position ?? TimeSpan.Zero,
                _cable?.Limiter.TakePeak() ?? 0, _mixer?.TakeMicPeak() ?? 0,
                mic?.Level ?? TimeSpan.Zero, mic?.CorrectionPpm ?? 0, mic?.Underruns ?? 0, mic?.Resyncs ?? 0,
                _cable?.Source.LateReads ?? 0, _headphones?.Source.LateReads ?? 0);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _mic?.Dispose();
            _cable?.Output.Dispose();
            _headphones?.Output.Dispose();
            (_mic, _cable, _headphones, _mixer, _micBuffer) = (null, null, null, null, null);
        }
    }

    private void Own(IDisposable? device)
    {
        if (!_disposed) return;
        device?.Dispose();
        throw new ObjectDisposedException(nameof(SoundboardEngine));
    }

    private Channel Open(IAudioOutput output, ClipPlayer player, Limiter limiter, IAudioSource mix, DeviceRole role)
    {
        var source = new LateReadDetector(mix, output, _time);
        output.Failed += e => OnOutputFailed(role, output, e);
        try
        {
            output.Start(source);
        }
        catch
        {
            if (role == DeviceRole.Cable) _mixer = null;
            output.Dispose();
            throw;
        }
        return new Channel(output, player, limiter, source);
    }

    /// <summary>Une el micro actual con el cable actual mediante un búfer nuevo.</summary>
    private void ConnectMic()
    {
        var buffer = _mic != null && _mixer != null && _cable != null
            ? new DriftCompensatedBuffer(_mic.SampleRate, _cable.Output.SampleRate, _micDelay, _time)
            : null;
        _micBuffer = buffer;
        if (_mixer != null) _mixer.Mic = buffer;
    }

    // Los avisos llegan desde el hilo de audio del propio dispositivo, que no puede esperar a
    // cerrarse a sí mismo ni a un cambio de dispositivo en curso: se atienden en otro hilo.
    private void OnMicFailed(IAudioInput mic, Exception? error) => Task.Run(() =>
    {
        lock (_gate)
        {
            if (_mic != mic) return;
            _mic = null;
            ConnectMic();
        }
        mic.Dispose();
        DeviceFailed?.Invoke(DeviceRole.Mic, error);
    });

    private void OnOutputFailed(DeviceRole role, IAudioOutput output, Exception? error) => Task.Run(() =>
    {
        lock (_gate)
        {
            if (role == DeviceRole.Cable)
            {
                if (_cable?.Output != output) return;
                (_cable, _mixer) = (null, null);
                ConnectMic();
            }
            else
            {
                if (_headphones?.Output != output) return;
                _headphones = null;
            }
        }
        output.Dispose();
        DeviceFailed?.Invoke(role, error);
    });
}

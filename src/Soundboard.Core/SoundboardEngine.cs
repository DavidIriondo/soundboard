namespace Soundboard.Core;

public enum DeviceRole { Mic, Cable, Headphones }

/// <param name="IsPlaying">A sound is playing, either for everyone or in private listening.</param>
/// <param name="Position">Time played of the sound.</param>
/// <param name="CablePeak">Peak sent to the cable since the last query, from 0 to 1.</param>
/// <param name="MicDelay">Average wait of the mic inside the engine (not counting Windows or the cable).</param>
/// <param name="ClockDriftPpm">Clock difference being corrected.</param>
/// <param name="MicUnderruns">Dropouts because the mic audio did not arrive in time.</param>
/// <param name="MicResyncs">Jumps caused by dropping late audio.</param>
public sealed record EngineStatus(
    bool IsPlaying, TimeSpan Position, float CablePeak, float MicPeak, TimeSpan MicDelay, double ClockDriftPpm,
    int MicUnderruns, int MicResyncs, int CableLateReads, int HeadphonesLateReads)
{
    public int Glitches => MicUnderruns + MicResyncs + CableLateReads + HeadphonesLateReads;
}

/// <summary>
/// Soundboard engine: mic + sound to the virtual cable, and only the sound to the headphones.
/// Each device can be set, changed or removed without stopping the others.
/// </summary>
public sealed class SoundboardEngine : IDisposable
{
    public const float MaxVolume = 2;

    /// <summary>An open output and what is playing through it.</summary>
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

    /// <param name="micBuffer">Mic margin. A larger margin survives more stutters, with more delay.</param>
    public SoundboardEngine(TimeSpan micBuffer, TimeProvider? time = null)
    {
        _micDelay = micBuffer;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// A device has stopped working and the engine has already released it; the others carry on.
    /// It may arrive from an audio thread.
    /// </summary>
    public event Action<DeviceRole, Exception?>? DeviceFailed;

    /// <summary>Volume of the sound towards the cable (what the others hear).</summary>
    public float CableVolume
    {
        get => _cableGain.Target;
        set => _cableGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Volume of the sound in the headphones (what you hear).</summary>
    public float HeadphonesVolume
    {
        get => _headphonesGain.Target;
        set => _headphonesGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Volume of your voice towards the cable.</summary>
    public float MicVolume
    {
        get => _micGain.Target;
        set => _micGain.Target = Math.Clamp(value, 0, MaxVolume);
    }

    /// <summary>Mic margin. Applied at once, with a minimal gap in the voice.</summary>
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

    /// <summary>Starts a mic and closes the previous one. With null there is no mic.</summary>
    /// <remarks>The engine takes ownership of the device, even if starting it fails.</remarks>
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
    /// <summary>Starts the virtual output and closes the previous one.</summary>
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
    /// <summary>Starts the headphones and closes the previous ones.</summary>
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

    /// <summary>Plays a sound from the start for everyone, replacing whatever was playing.</summary>
    public void Play(AudioClip clip)
    {
        lock (_gate)
        {
            _cable?.Player.Play(clip);
            _headphones?.Player.Play(clip);
        }
    }

    /// <summary>Plays a sound only in the headphones; the others do not hear it.</summary>
    public void PlayPrivately(AudioClip clip)
    {
        lock (_gate)
        {
            _cable?.Player.Stop();
            _headphones?.Player.Play(clip);
        }
    }

    /// <summary>Stops the sound. The mic keeps going out through the cable.</summary>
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

    /// <summary>Joins the current mic and the current cable with a new buffer.</summary>
    private void ConnectMic()
    {
        var buffer = _mic != null && _mixer != null && _cable != null
            ? new DriftCompensatedBuffer(_mic.SampleRate, _cable.Output.SampleRate, _micDelay, _time)
            : null;
        _micBuffer = buffer;
        if (_mixer != null) _mixer.Mic = buffer;
    }

    // Notifications arrive from the device's own audio thread, which cannot wait for itself
    // to close or for a device change in progress, so they are handled on another thread.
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

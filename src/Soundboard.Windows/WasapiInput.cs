using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Soundboard.Core;

namespace Soundboard.Windows;

/// <summary>Captura WASAPI en modo compartido, convertida a mono.</summary>
public sealed class WasapiInput : IAudioInput
{
    private const int BufferMilliseconds = 100;

    private readonly MMDevice _device;
    private readonly WasapiRecorder _recorder;
    private readonly int _channels;
    private readonly float[] _mono;
    private AudioCapturedHandler? _onCaptured;
    private volatile bool _stopping;

    public WasapiInput(string deviceId)
    {
        _device = AudioDevices.Open(deviceId);
        try
        {
            Name = _device.FriendlyName;
            using (var client = _device.CreateAudioClient())
            {
                SampleRate = client.MixFormat.SampleRate;
                _channels = Math.Min(client.MixFormat.Channels, 2);
            }
            _mono = new float[SampleRate];
            _recorder = new WasapiRecorderBuilder()
                .WithDevice(_device)
                .WithSharedMode()
                .WithEventSync()
                .WithBufferLength(BufferMilliseconds)
                .WithFormat(WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, _channels))
                .WithMmcssThreadPriority("Pro Audio")
                .Build();
        }
        catch
        {
            _device.Dispose();
            throw;
        }
        _recorder.DataAvailable += OnDataAvailable;
        _recorder.RecordingStopped += (_, e) =>
        {
            if (!_stopping) Failed?.Invoke(e.Exception);
        };
    }

    public string Name { get; }
    public int SampleRate { get; }
    public event Action<Exception?>? Failed;

    public void Start(AudioCapturedHandler onCaptured)
    {
        _onCaptured = onCaptured;
        _recorder.StartRecording();
    }

    public void Stop()
    {
        _stopping = true;
        _recorder.StopRecording();
    }

    public void Dispose()
    {
        _stopping = true;
        _recorder.Dispose();
        _device.Dispose();
    }

    private void OnDataAvailable(ReadOnlySpan<byte> buffer, AudioClientBufferFlags flags, long devicePosition, long qpcPosition)
    {
        var samples = MemoryMarshal.Cast<byte, float>(buffer);
        int frames = Math.Min(samples.Length / _channels, _mono.Length);
        var mono = _mono.AsSpan(0, frames);

        // Con la marca Silent, Windows no garantiza el contenido del búfer.
        if (flags.HasFlag(AudioClientBufferFlags.Silent)) mono.Clear();
        else if (_channels == 1) samples[..frames].CopyTo(mono);
        else
            for (int i = 0; i < frames; i++) mono[i] = (samples[2 * i] + samples[2 * i + 1]) * 0.5f;

        _onCaptured?.Invoke(mono);
    }
}

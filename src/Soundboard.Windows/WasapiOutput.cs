using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Soundboard.Core;

namespace Soundboard.Windows;

/// <summary>Salida WASAPI en modo compartido, a la frecuencia propia del dispositivo.</summary>
public sealed class WasapiOutput : IAudioOutput
{
    private readonly MMDevice _device;
    private readonly WasapiPlayer _player;
    private volatile bool _stopping;

    public WasapiOutput(string deviceId, TimeSpan buffer)
    {
        _device = AudioDevices.Open(deviceId);
        try
        {
            Name = _device.FriendlyName;
            SampleRate = AudioDevices.MixSampleRate(_device);
            _player = new WasapiPlayerBuilder()
                .WithDevice(_device)
                .WithSharedMode()
                .WithEventSync()
                .WithLatency((int)buffer.TotalMilliseconds)
                .WithMmcssThreadPriority("Pro Audio")
                .Build();
        }
        catch
        {
            _device.Dispose();
            throw;
        }
        _player.PlaybackStopped += (_, e) =>
        {
            if (!_stopping) Failed?.Invoke(e.Exception);
        };
    }

    public string Name { get; }
    public int SampleRate { get; }
    public TimeSpan BufferDuration => TimeSpan.FromMilliseconds(_player.LatencyMilliseconds);
    public event Action<Exception?>? Failed;

    public void Start(IAudioSource source)
    {
        _player.Init(new Adapter(source, SampleRate));
        _player.Play();
    }

    public void Stop()
    {
        _stopping = true;
        _player.Stop();
    }

    public void Dispose()
    {
        _stopping = true;
        _player.Dispose();
        _device.Dispose();
    }

    private sealed class Adapter(IAudioSource source, int sampleRate) : IWaveProvider
    {
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);

        public int Read(Span<byte> buffer)
        {
            source.Read(MemoryMarshal.Cast<byte, float>(buffer));
            return buffer.Length;
        }
    }
}

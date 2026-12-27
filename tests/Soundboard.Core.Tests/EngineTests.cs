using Soundboard.Core;

namespace Soundboard.Core.Tests;

public class EngineTests
{
    private sealed class FakeOutput(int rate = 48000) : IAudioOutput
    {
        private IAudioSource? _source;
        public string Name => "salida";
        public int SampleRate => rate;
        public TimeSpan BufferDuration => TimeSpan.FromHours(1);
        public event Action<Exception?>? Failed;
        public void Start(IAudioSource source) => _source = source;
        public void Stop() => Failed?.Invoke(null);
        public void Dispose() { }

        public float[] Pull(int frames = 480)
        {
            var data = new float[frames * 2];
            _source!.Read(data);
            return data;
        }
    }

    private sealed class FakeInput : IAudioInput
    {
        private AudioCapturedHandler? _handler;
        public string Name => "micro";
        public int SampleRate => 48000;
        public event Action<Exception?>? Failed;
        public void Start(AudioCapturedHandler onCaptured) => _handler = onCaptured;
        public void Stop() => Failed?.Invoke(null);
        public void Dispose() { }

        public void Push(float value, int frames = 4800)
        {
            var data = new float[frames];
            Array.Fill(data, value);
            _handler!(data);
        }
    }

    private readonly FakeInput _mic = new();
    private readonly FakeOutput _cable = new(), _headphones = new();
    private readonly SoundboardEngine _engine;

    public EngineTests()
    {
        _engine = new SoundboardEngine(_mic, _cable, _headphones, TimeSpan.FromMilliseconds(40));
        _engine.Start();
    }

    private static AudioClip Constant(float value, int frames = 48000, int rate = 48000)
    {
        var data = new float[frames];
        Array.Fill(data, value);
        return new AudioClip("prueba", rate, data, data);
    }

    [Fact]
    public void El_cable_lleva_micro_y_sonido_y_los_auriculares_solo_sonido()
    {
        _engine.Load(Constant(0.25f));
        _engine.Play();
        _mic.Push(0.5f);
        Assert.Equal(0.75f, _cable.Pull()[^1], 0.001f);
        Assert.All(_headphones.Pull(), x => Assert.Equal(0.25f, x, 0.001f));
    }

    [Fact]
    public void Los_volumenes_son_independientes()
    {
        _engine.CableVolume = 0.5f;
        _engine.HeadphonesVolume = 0.1f;
        _engine.Load(Constant(0.4f));
        _engine.Play();
        _cable.Pull();
        _headphones.Pull();
        Assert.Equal(0.2f, _cable.Pull()[0], 0.001f);
        Assert.Equal(0.04f, _headphones.Pull()[0], 0.001f);
    }

    [Fact]
    public void Parar_apaga_el_sonido_sin_salto_y_deja_el_micro()
    {
        _engine.Load(Constant(0.4f));
        _engine.Play();
        _headphones.Pull();
        _cable.Pull();
        _engine.StopSound();
        var fade = _headphones.Pull();
        Assert.InRange(fade[0], 0.39f, 0.4f);
        Assert.Equal(0, fade[^1], 0.001f);
        _cable.Pull();
        _mic.Push(0.3f);
        Assert.Equal(0.3f, _cable.Pull()[^1], 0.001f);
        _headphones.Pull();
        Assert.False(_engine.GetStatus().IsPlaying);
    }

    [Fact]
    public void La_mezcla_nunca_satura()
    {
        _engine.Load(Constant(1f));
        _engine.CableVolume = 2;
        _engine.Play();
        _mic.Push(0.9f);
        Assert.All(_cable.Pull(), x => Assert.InRange(x, -0.981f, 0.981f));
    }

    [Fact]
    public void Un_sonido_a_44100_conserva_duracion_y_nivel()
    {
        var clip = Constant(0.5f, 44100, 44100).ResampleTo(48000);
        Assert.Equal(48000, clip.Frames);
        Assert.Equal(0.5f, clip.Left[24000], 0.0001f);
    }
}

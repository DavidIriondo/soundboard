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
        public void Stop() { }
        public void Fail() => Failed?.Invoke(null);
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;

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
        public void Stop() { }
        public void Fail() => Failed?.Invoke(null);
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;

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
        _engine = new SoundboardEngine(TimeSpan.FromMilliseconds(40));
        _engine.SetCable(_cable);
        _engine.SetHeadphones(_headphones);
        _engine.SetMic(_mic);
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
                _engine.Play(Constant(0.25f));
        _mic.Push(0.5f);
        Assert.Equal(0.75f, _cable.Pull()[^1], 0.001f);
        Assert.All(_headphones.Pull(), x => Assert.Equal(0.25f, x, 0.001f));
    }

    [Fact]
    public void Los_volumenes_son_independientes()
    {
        _engine.CableVolume = 0.5f;
        _engine.HeadphonesVolume = 0.1f;
                _engine.Play(Constant(0.4f));
        _cable.Pull();
        _headphones.Pull();
        Assert.Equal(0.2f, _cable.Pull()[0], 0.001f);
        Assert.Equal(0.04f, _headphones.Pull()[0], 0.001f);
    }

    [Fact]
    public void Parar_apaga_el_sonido_sin_salto_y_deja_el_micro()
    {
                _engine.Play(Constant(0.4f));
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
                _engine.CableVolume = 2;
        _engine.Play(Constant(1f));
        _mic.Push(0.9f);
        Assert.All(_cable.Pull(), x => Assert.InRange(x, -0.981f, 0.981f));
    }

    [Fact]
    public void Un_sonido_a_44100_conserva_duracion_y_forma()
    {
        // 1 s de un tono de 1 kHz a 44100 debe salir como 1 s del mismo tono a 48000.
        var data = new float[44100];
        for (int i = 0; i < data.Length; i++) data[i] = 0.5f * (float)Math.Sin(2 * Math.PI * 1000 * i / 44100);
        _engine.Play(new AudioClip("tono", 44100, data, data));

        var output = new List<float>();
        while (output.Count < 48000) output.AddRange(_headphones.Pull().Where((_, i) => i % 2 == 0));
        for (int i = 100; i < 47900; i++)
            Assert.Equal(0.5 * Math.Sin(2 * Math.PI * 1000 * i / 48000), output[i], 0.001);
        _headphones.Pull();
        _cable.Pull(48000);
        Assert.False(_engine.GetStatus().IsPlaying);
    }

    [Fact]
    public void La_escucha_privada_no_llega_al_cable()
    {
        _engine.Play(Constant(0.4f));
        _cable.Pull();
        _engine.PlayPrivately(Constant(0.25f));
        _cable.Pull();
        Assert.All(_cable.Pull(), x => Assert.Equal(0, x));
        Assert.Equal(0.25f, _headphones.Pull()[^1], 0.001f);
        Assert.True(_engine.GetStatus().IsPlaying);
    }

    [Fact]
    public void Los_auriculares_tampoco_saturan()
    {
        _engine.HeadphonesVolume = 2;
        _engine.Play(Constant(1f));
        Assert.All(_headphones.Pull(), x => Assert.InRange(x, -0.981f, 0.981f));
    }

    [Fact]
    public void Informa_de_la_posicion_y_del_nivel_del_cable()
    {
        _engine.Play(Constant(0.5f));
        _cable.Pull(24000);
        var status = _engine.GetStatus();
        Assert.Equal(0.5, status.Position.TotalSeconds, 0.001);
        Assert.Equal(0.5f, status.CablePeak, 0.001f);
        Assert.Equal(0, _engine.GetStatus().CablePeak);
    }

    [Fact]
    public async Task Si_fallan_los_auriculares_el_cable_sigue_y_se_pueden_cambiar()
    {
        var failed = new TaskCompletionSource<DeviceRole>();
        _engine.DeviceFailed += (role, _) => failed.TrySetResult(role);
        _engine.Play(Constant(0.4f));
        _headphones.Fail();
        Assert.Equal(DeviceRole.Headphones, await failed.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(_headphones.Disposed);
        Assert.False(_cable.Disposed);
        Assert.Equal(0.4f, _cable.Pull()[^1], 0.001f);

        var other = new FakeOutput(96000);
        _engine.SetHeadphones(other);
        _engine.Play(Constant(0.3f));
        Assert.Equal(0.3f, other.Pull()[1000 % 960], 0.001f);
    }

    [Fact]
    public void Cambiar_el_cable_mantiene_micro_y_volumenes()
    {
        _engine.MicVolume = 0.5f;
        var other = new FakeOutput(44100);
        _engine.SetCable(other);
        Assert.True(_cable.Disposed);
        _mic.Push(0.6f);
        other.Pull();
        Assert.Equal(0.3f, other.Pull()[^1], 0.005f);
    }

    [Fact]
    public void Sin_micro_el_sonido_sigue_llegando_al_cable()
    {
        _engine.SetMic(null);
        Assert.True(_mic.Disposed);
        _engine.Play(Constant(0.4f));
        Assert.Equal(0.4f, _cable.Pull()[^1], 0.001f);
    }

    [Fact]
    public void Un_tramo_mide_lo_pedido_y_no_empieza_ni_acaba_con_un_salto()
    {
        var slice = Constant(0.5f).Slice(TimeSpan.FromSeconds(0.2), TimeSpan.FromSeconds(0.7));
        Assert.Equal(24000, slice.Frames);
        Assert.Equal(0, slice.Left[0]);
        Assert.Equal(0, slice.Left[^1]);
        Assert.Equal(0.5f, slice.Left[12000]);

        var whole = Constant(0.5f).Slice(TimeSpan.Zero, TimeSpan.FromSeconds(5));
        Assert.Equal(48000, whole.Frames);
        Assert.Equal(0.5f, whole.Left[0]);
    }
}

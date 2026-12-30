using System.Collections.Concurrent;
using Soundboard.App.Services;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Tests;

public sealed class AudioSessionTests : IDisposable
{
    private readonly FakeDevices _devices = new();
    private readonly AppSettings _settings = new();
    private AudioSession? _session;

    public void Dispose() => _session?.Dispose();

    [Fact]
    public async Task The_first_time_it_picks_devices_that_do_not_clash_and_remembers_them()
    {
        await StartAsync();

        Assert.Equal("mic", _settings.Mic?.Id);
        Assert.Equal("cable", _settings.Cable?.Id);
        Assert.Equal("headphones", _settings.Headphones?.Id);
        Assert.Equal(["cable", "headphones", "mic"], _devices.Open.Keys.Order());
    }

    [Fact]
    public async Task If_the_headphones_are_unplugged_the_rest_carry_on_and_they_come_back_by_themselves()
    {
        await StartAsync();
        var cable = _devices.Open["cable"];

        _devices.Unplug("headphones");
        await UntilAsync(() => _session![DeviceRole.Headphones].Problem == DeviceProblem.Disconnected);
        Assert.Equal("Headphones", _session![DeviceRole.Headphones].Name);
        Assert.Equal(DeviceProblem.None, _session[DeviceRole.Cable].Problem);
        Assert.Same(cable, _devices.Open["cable"]);

        _devices.Plug("headphones");
        await UntilAsync(() => _session[DeviceRole.Headphones].Problem == DeviceProblem.None);
        Assert.True(_devices.Open.ContainsKey("headphones"));
        Assert.Same(cable, _devices.Open["cable"]);
    }

    [Theory]
    [InlineData("mic", DeviceRole.Mic)]
    [InlineData("cable", DeviceRole.Cable)]
    public async Task The_microphone_and_the_cable_also_come_back_by_themselves(string id, DeviceRole role)
    {
        await StartAsync();
        _devices.Unplug(id);
        await UntilAsync(() => _session![role].Problem == DeviceProblem.Disconnected);
        _devices.Plug(id);
        await UntilAsync(() => _session![role].Problem == DeviceProblem.None && _devices.Open.ContainsKey(id));
    }

    [Fact]
    public async Task A_busy_device_opens_once_it_is_free()
    {
        _devices.Blocked = "mic";
        await StartAsync();
        Assert.Equal(DeviceProblem.Blocked, _session![DeviceRole.Mic].Problem);
        Assert.Equal(DeviceProblem.None, _session[DeviceRole.Cable].Problem);

        _devices.Blocked = null;
        await UntilAsync(() => _session[DeviceRole.Mic].Problem == DeviceProblem.None);
    }

    [Fact]
    public async Task Without_the_cable_installed_it_warns_and_the_rest_works()
    {
        _devices.Unplug("cable");
        await StartAsync();
        Assert.Equal(new DeviceState(null, DeviceProblem.NotFound), _session![DeviceRole.Cable]);
        Assert.Equal(DeviceProblem.None, _session[DeviceRole.Headphones].Problem);
        Assert.Null(_settings.Cable);
    }

    [Fact]
    public async Task Recognizes_the_cable_by_name_after_a_reinstall()
    {
        _settings.Cable = new SavedDevice("old-cable", "CABLE Input (VB-Audio Virtual Cable)");
        await StartAsync();
        Assert.Equal(DeviceProblem.None, _session![DeviceRole.Cable].Problem);
        Assert.Equal("cable", _settings.Cable.Id);
    }

    [Fact]
    public async Task Changing_the_protection_reopens_the_outputs_but_not_the_microphone()
    {
        await StartAsync();
        var (mic, cable) = (_devices.Open["mic"], _devices.Open["cable"]);
        _settings.HighProtection = true;
        await _session!.ApplyAsync();
        Assert.Same(mic, _devices.Open["mic"]);
        Assert.NotSame(cable, _devices.Open["cable"]);
        Assert.Equal(TimeSpan.FromMilliseconds(AppSettings.HighBufferMs), _devices.Open["cable"].BufferDuration);
    }

    private Task StartAsync()
    {
        _session = new AudioSession(_settings, _devices, TimeSpan.FromMilliseconds(40));
        return _session.ApplyAsync();
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        for (int i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition());
    }

    private sealed class FakeDevices : IDeviceSource
    {
        private static readonly AudioDevice[] Known =
        [
            new("cable", "CABLE Input (VB-Audio Virtual Cable)", true), new("headphones", "Headphones", false),
            new("cable-output", "CABLE Output (VB-Audio Virtual Cable)", true), new("mic", "Mic", false)
        ];

        private readonly ConcurrentDictionary<string, bool> _missing = new();

        public ConcurrentDictionary<string, FakeDevice> Open { get; } = new();
        public string? Blocked { get; set; }

        public IReadOnlyList<AudioDevice> Outputs() => Present("cable", "headphones");
        public IReadOnlyList<AudioDevice> Inputs() => Present("cable-output", "mic");
        public IAudioInput OpenInput(string id) => Create(id, default);
        public IAudioOutput OpenOutput(string id, TimeSpan buffer) => Create(id, buffer);

        public void Plug(string id) => _missing.TryRemove(id, out _);

        public void Unplug(string id)
        {
            _missing[id] = true;
            if (Open.TryGetValue(id, out var device)) device.Fail();
        }

        private AudioDevice[] Present(params string[] ids) =>
            Known.Where(d => ids.Contains(d.Id) && !_missing.ContainsKey(d.Id)).ToArray();

        private FakeDevice Create(string id, TimeSpan buffer) =>
            id == Blocked ? throw new InvalidOperationException("Busy") : Open[id] = new FakeDevice(id, buffer, d => Open.TryRemove(new(id, d)));
    }

    private sealed class FakeDevice(string name, TimeSpan buffer, Action<FakeDevice> closed) : IAudioInput, IAudioOutput
    {
        public string Name => name;
        public int SampleRate => 48000;
        public TimeSpan BufferDuration => buffer;
        public event Action<Exception?>? Failed;
        public void Start(IAudioSource source) { }
        public void Start(AudioCapturedHandler onCaptured) { }
        public void Stop() { }
        public void Fail() => Failed?.Invoke(new InvalidOperationException("Unplugged"));
        public void Dispose() => closed(this);
    }
}

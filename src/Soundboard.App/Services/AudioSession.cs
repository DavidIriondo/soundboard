using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Services;

/// <summary>NotFound: there is none to use. Disconnected: the chosen one is missing. Blocked: it is there but does not open.</summary>
internal enum DeviceProblem { None, NotFound, Disconnected, Blocked }

internal sealed record DeviceState(string? Name, DeviceProblem Problem);

/// <summary>Where the devices come from. It can be replaced in tests.</summary>
internal interface IDeviceSource
{
    IReadOnlyList<AudioDevice> Inputs();
    IReadOnlyList<AudioDevice> Outputs();
    IAudioInput OpenInput(string id);
    IAudioOutput OpenOutput(string id, TimeSpan buffer);
}

internal sealed class WindowsDevices : IDeviceSource
{
    public IReadOnlyList<AudioDevice> Inputs() => AudioDevices.Inputs();
    public IReadOnlyList<AudioDevice> Outputs() => AudioDevices.Outputs();
    public IAudioInput OpenInput(string id) => new WasapiInput(id);
    public IAudioOutput OpenOutput(string id, TimeSpan buffer) => new WasapiOutput(id, buffer);
}

/// <summary>
/// Keeps the devices chosen in the settings open. If one is missing or fails, the others
/// carry on and it is reopened by itself as soon as it is available.
/// </summary>
internal sealed class AudioSession : IDisposable
{
    private static readonly DeviceRole[] Roles = [DeviceRole.Cable, DeviceRole.Headphones, DeviceRole.Mic];

    private readonly AppSettings _settings;
    private readonly IDeviceSource _devices;
    private readonly TimeSpan _retryInterval;
    private readonly SemaphoreSlim _busy = new(1, 1);
    private readonly CancellationTokenSource _closing = new();
    private readonly Dictionary<DeviceRole, (string Id, TimeSpan Buffer)?> _open = Roles.ToDictionary(r => r, _ => ((string, TimeSpan)?)null);
    private volatile IReadOnlyDictionary<DeviceRole, DeviceState> _states =
        Roles.ToDictionary(r => r, _ => new DeviceState(null, DeviceProblem.None));

    public AudioSession(AppSettings settings, IDeviceSource? devices = null, TimeSpan? retryInterval = null)
    {
        _devices = devices ?? new WindowsDevices();
        _retryInterval = retryInterval ?? TimeSpan.FromSeconds(2);
        _settings = settings;
        Engine = new SoundboardEngine(settings.Buffer);
        Engine.DeviceFailed += OnDeviceFailed;
        _ = RetryLoopAsync();
    }

    public SoundboardEngine Engine { get; }

    public DeviceState this[DeviceRole role] => _states[role];

    /// <summary>Some device has changed. It may arrive from any thread.</summary>
    public event Action? Changed;

    /// <summary>Opens what is missing and changes what no longer matches the settings.</summary>
    public Task ApplyAsync() => Task.Run(async () =>
    {
        try
        {
            await _busy.WaitAsync(_closing.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        try
        {
            Engine.MicBuffer = _settings.Buffer;
            var inputs = _devices.Inputs();
            var outputs = _devices.Outputs();
            var states = Roles.ToDictionary(r => r, r => Connect(r, inputs, outputs));
            bool changed = Roles.Any(r => states[r] != _states[r]);
            _states = states;
            if (changed) Changed?.Invoke();
        }
        catch (ObjectDisposedException)
        {
            // The application is closing.
        }
        finally
        {
            _busy.Release();
        }
    });

    public void Dispose()
    {
        _closing.Cancel();
        Engine.Dispose();
    }

    private DeviceState Connect(DeviceRole role, IReadOnlyList<AudioDevice> inputs, IReadOnlyList<AudioDevice> outputs)
    {
        var (device, missing) = Resolve(role, inputs, outputs);
        if (device == null)
        {
            if (_open[role] != null) Set(role, null);
            return missing!;
        }

        var wanted = (device.Id, _settings.Buffer);
        if (_open[role] is { } open && open.Id == wanted.Id && (role == DeviceRole.Mic || open.Buffer == wanted.Buffer))
            return new DeviceState(device.Name, DeviceProblem.None);
        try
        {
            Set(role, device);
            _open[role] = wanted;
            return new DeviceState(device.Name, DeviceProblem.None);
        }
        catch (Exception e) when (e is not ObjectDisposedException)
        {
            return new DeviceState(device.Name, DeviceProblem.Blocked);
        }
    }

    private void Set(DeviceRole role, AudioDevice? device)
    {
        _open[role] = null;
        switch (role)
        {
            case DeviceRole.Mic:
                Engine.SetMic(null);
                if (device != null) Engine.SetMic(_devices.OpenInput(device.Id));
                break;
            case DeviceRole.Cable:
                Engine.SetCable(null);
                if (device != null) Engine.SetCable(_devices.OpenOutput(device.Id, _settings.Buffer));
                break;
            default:
                Engine.SetHeadphones(null);
                if (device != null) Engine.SetHeadphones(_devices.OpenOutput(device.Id, _settings.Buffer));
                break;
        }
    }

    private (AudioDevice? Device, DeviceState? Missing) Resolve(DeviceRole role,
        IReadOnlyList<AudioDevice> inputs, IReadOnlyList<AudioDevice> outputs)
    {
        var saved = role switch
        {
            DeviceRole.Mic => _settings.Mic,
            DeviceRole.Cable => _settings.Cable,
            _ => _settings.Headphones
        };
        if (saved != null)
        {
            var match = (role == DeviceRole.Mic ? inputs : outputs).FirstOrDefault(d => d.Id == saved.Id);
            if (match == null && role == DeviceRole.Cable && outputs.FirstOrDefault(d => d.Name == saved.Name) is { } reinstalled)
            {
                // When VB-CABLE is reinstalled, Windows gives it another identifier.
                _settings.Cable = new SavedDevice(reinstalled.Id, reinstalled.Name);
                match = reinstalled;
            }
            return (match, new DeviceState(saved.Name, DeviceProblem.Disconnected));
        }

        // First time: one is proposed and remembered, so that it does not change later without warning.
        var suggested = role switch
        {
            DeviceRole.Mic => Default(inputs.Where(d => !d.IsVirtualCable)),
            DeviceRole.Cable => outputs.FirstOrDefault(d => d.IsCableInput),
            _ => Default(outputs.Where(d => !d.IsVirtualCable && d.Id != _settings.Cable?.Id))
        };
        if (suggested == null) return (null, new DeviceState(null, DeviceProblem.NotFound));
        var choice = new SavedDevice(suggested.Id, suggested.Name);
        switch (role)
        {
            case DeviceRole.Mic: _settings.Mic = choice; break;
            case DeviceRole.Cable: _settings.Cable = choice; break;
            default: _settings.Headphones = choice; break;
        }
        return (suggested, null);

        static AudioDevice? Default(IEnumerable<AudioDevice> devices)
        {
            var list = devices.ToList();
            return list.FirstOrDefault(d => d.IsDefault) ?? list.FirstOrDefault();
        }
    }

    private async void OnDeviceFailed(DeviceRole role, Exception? error)
    {
        // A pause avoids endlessly reopening a device that fails right after starting.
        await Task.Delay(_retryInterval / 4);
        await _busy.WaitAsync();
        _open[role] = null;
        _busy.Release();
        await ApplyAsync();
        // If the device is listed but has just failed, the loop will try it again.
    }

    private async Task RetryLoopAsync()
    {
        using var timer = new PeriodicTimer(_retryInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(_closing.Token))
                if (_states.Values.Any(s => s.Problem != DeviceProblem.None)) await ApplyAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }
}

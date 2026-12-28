using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Services;

/// <summary>NotFound: no hay ninguno que usar. Disconnected: falta el elegido. Blocked: está, pero no se abre.</summary>
internal enum DeviceProblem { None, NotFound, Disconnected, Blocked }

internal sealed record DeviceState(string? Name, DeviceProblem Problem);

/// <summary>De dónde salen los dispositivos. Se puede sustituir en las pruebas.</summary>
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
/// Mantiene abiertos los dispositivos elegidos en los ajustes. Si uno falta o falla, los demás
/// siguen y este se vuelve a abrir solo en cuanto está disponible.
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

    /// <summary>Ha cambiado algún dispositivo. Puede llegar desde cualquier hilo.</summary>
    public event Action? Changed;

    /// <summary>Abre lo que falte y cambia lo que ya no coincida con los ajustes.</summary>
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
            // La aplicación se está cerrando.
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
                // Al reinstalar VB-CABLE, Windows le da otro identificador.
                _settings.Cable = new SavedDevice(reinstalled.Id, reinstalled.Name);
                match = reinstalled;
            }
            return (match, new DeviceState(saved.Name, DeviceProblem.Disconnected));
        }

        // Primera vez: se propone uno y se recuerda, para no cambiar luego sin avisar.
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
        // Una pausa evita reabrir sin descanso un dispositivo que falla nada más arrancar.
        await Task.Delay(_retryInterval / 4);
        await _busy.WaitAsync();
        _open[role] = null;
        _busy.Release();
        await ApplyAsync();
        // Si el dispositivo aparece en la lista pero acaba de fallar, el bucle lo reintentará.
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

using NAudio.CoreAudioApi;

namespace Soundboard.Windows;

public sealed record AudioDevice(string Id, string Name, bool IsDefault)
{
    /// <summary>Cualquiera de los extremos de VB-CABLE.</summary>
    public bool IsVirtualCable =>
        Name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase) ||
        Name.StartsWith("CABLE ", StringComparison.OrdinalIgnoreCase);

    public bool IsCableInput => Name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Dispositivos de audio conectados y activos.</summary>
public static class AudioDevices
{
    public static IReadOnlyList<AudioDevice> Inputs() => List(DataFlow.Capture);
    public static IReadOnlyList<AudioDevice> Outputs() => List(DataFlow.Render);

    private static List<AudioDevice> List(DataFlow flow)
    {
        using var enumerator = new MMDeviceEnumerator();
        string? defaultId = null;
        if (enumerator.TryGetDefaultAudioEndpoint(flow, Role.Multimedia, out var defaultDevice))
            using (defaultDevice) defaultId = defaultDevice.ID;

        var result = new List<AudioDevice>();
        foreach (var device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
            using (device) result.Add(new AudioDevice(device.ID, device.FriendlyName, device.ID == defaultId));
        return result;
    }

    internal static MMDevice Open(string id)
    {
        using var enumerator = new MMDeviceEnumerator();
        return enumerator.GetDevice(id);
    }

    internal static int MixSampleRate(MMDevice device)
    {
        using var client = device.CreateAudioClient();
        return client.MixFormat.SampleRate;
    }
}

using System.Runtime;
using System.Text;
using Soundboard.Cli;
using Soundboard.Core;
using Soundboard.Windows;

Console.OutputEncoding = Encoding.UTF8;
GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;

try
{
    var options = Options.Parse(args);
    if (options.Help)
    {
        Console.WriteLine(Options.Usage);
        return 0;
    }

    using var engine = CreateEngine(options);
    string? failure = null;
    engine.DeviceFailed += (role, error) =>
        Volatile.Write(ref failure, $"{RoleName(role)} stopped working{(error == null ? "" : $": {error.Message}")}");

    if (options.DiagnosticMinutes is { } minutes)
        return Diagnostic.Run(engine, TimeSpan.FromMinutes(minutes), () => Volatile.Read(ref failure));

    var ui = new ConsoleUi(engine, () => Volatile.Read(ref failure));
    if (options.File != null) ui.Load(options.File);
    return ui.Run();
}
catch (OperationCanceledException)
{
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine($"Error: {e.Message}");
    return 1;
}

static SoundboardEngine CreateEngine(Options options)
{
    // Combinations that would create a loop are hidden: capturing from the cable or listening through it.
    var mics = AudioDevices.Inputs().Where(d => !d.IsVirtualCable).ToList();
    var outputs = AudioDevices.Outputs();
    if (!outputs.Any(d => d.IsVirtualCable))
        Console.WriteLine("Warning: VB-CABLE was not found. Install it from https://vb-audio.com/Cable/");

    var mic = DevicePicker.Pick("Microphone", mics, options.Mic, mics.FirstOrDefault(d => d.IsDefault));
    var cable = DevicePicker.Pick("Virtual output (what Discord will hear)", outputs, options.Cable,
        outputs.FirstOrDefault(d => d.IsCableInput));
    var others = outputs.Where(d => d.Id != cable.Id && !d.IsVirtualCable).ToList();
    var headphones = DevicePicker.Pick("Headphones (you will only hear the sounds)", others, options.Headphones,
        others.FirstOrDefault(d => d.IsDefault));

    var buffer = TimeSpan.FromMilliseconds(options.BufferMs);
    var opened = new List<IDisposable>();
    try
    {
        T Open<T>(T device) where T : IDisposable
        {
            opened.Add(device);
            return device;
        }
        var input = Open(new WasapiInput(mic.Id));
        var cableOut = Open(new WasapiOutput(cable.Id, buffer));
        var headphonesOut = Open(new WasapiOutput(headphones.Id, buffer));

        Console.WriteLine();
        Console.WriteLine($"Mic:         {input.Name} ({input.SampleRate} Hz)");
        Console.WriteLine($"Cable:       {cableOut.Name} ({cableOut.SampleRate} Hz)");
        Console.WriteLine($"Headphones:  {headphonesOut.Name} ({headphonesOut.SampleRate} Hz)");
        var engine = new SoundboardEngine(buffer);
        try
        {
            engine.SetCable(cableOut);
            engine.SetHeadphones(headphonesOut);
            engine.SetMic(input);
            return engine;
        }
        catch
        {
            engine.Dispose();
            throw;
        }
    }
    catch
    {
        opened.ForEach(d => d.Dispose());
        throw;
    }
}

static string RoleName(DeviceRole role) => role switch
{
    DeviceRole.Mic => "The microphone",
    DeviceRole.Cable => "The virtual cable",
    _ => "The headphones"
};

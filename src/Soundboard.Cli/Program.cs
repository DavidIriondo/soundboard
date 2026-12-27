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
        Volatile.Write(ref failure, $"{RoleName(role)} ha dejado de funcionar{(error == null ? "" : $": {error.Message}")}");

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
    // Se ocultan las combinaciones que harían un bucle: capturar del cable o escucharse por él.
    var mics = AudioDevices.Inputs().Where(d => !d.IsVirtualCable).ToList();
    var outputs = AudioDevices.Outputs();
    if (!outputs.Any(d => d.IsVirtualCable))
        Console.WriteLine("Aviso: no se encuentra VB-CABLE. Instálalo desde https://vb-audio.com/Cable/");

    var mic = DevicePicker.Pick("Micrófono", mics, options.Mic, mics.FirstOrDefault(d => d.IsDefault));
    var cable = DevicePicker.Pick("Salida virtual (lo que oirá Discord)", outputs, options.Cable,
        outputs.FirstOrDefault(d => d.IsCableInput));
    var others = outputs.Where(d => d.Id != cable.Id && !d.IsVirtualCable).ToList();
    var headphones = DevicePicker.Pick("Auriculares (solo oirás los sonidos)", others, options.Headphones,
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
        Console.WriteLine($"Micro:       {input.Name} ({input.SampleRate} Hz)");
        Console.WriteLine($"Cable:       {cableOut.Name} ({cableOut.SampleRate} Hz)");
        Console.WriteLine($"Auriculares: {headphonesOut.Name} ({headphonesOut.SampleRate} Hz)");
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
    DeviceRole.Mic => "El micrófono",
    DeviceRole.Cable => "El cable virtual",
    _ => "Los auriculares"
};

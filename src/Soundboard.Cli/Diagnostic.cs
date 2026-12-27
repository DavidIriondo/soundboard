using System.Diagnostics;
using Soundboard.Core;

namespace Soundboard.Cli;

/// <summary>Prueba de larga duración con los dispositivos reales, sin emitir voz ni sonido.</summary>
internal static class Diagnostic
{
    private static readonly TimeSpan Settling = TimeSpan.FromSeconds(30);

    public static int Run(SoundboardEngine engine, TimeSpan duration, Func<string?> failure)
    {
        engine.MicVolume = engine.CableVolume = engine.HeadphonesVolume = 0;
        engine.Start();
        Console.WriteLine($"\nDiagnóstico de {duration.TotalMinutes:0.#} min en silencio. Ctrl+C para cancelar.");
        Console.WriteLine("tiempo    retraso   deriva    cortes (micro/saltos/cable/auriculares)");

        var clock = Stopwatch.StartNew();
        double min = double.MaxValue, max = double.MinValue;
        var nextLine = TimeSpan.Zero;
        while (clock.Elapsed < duration)
        {
            Thread.Sleep(200);
            if (failure() is { } message)
            {
                Console.WriteLine(message);
                return 1;
            }
            var s = engine.GetStatus();
            double delay = s.MicDelay.TotalMilliseconds;
            if (clock.Elapsed > Settling) (min, max) = (Math.Min(min, delay), Math.Max(max, delay));
            if (clock.Elapsed < nextLine) continue;
            nextLine += TimeSpan.FromSeconds(duration.TotalMinutes > 5 ? 60 : 10);
            Console.WriteLine($"{clock.Elapsed:hh\\:mm\\:ss}  {delay,5:0.0} ms  {s.ClockDriftPpm,5:+0;-0;0} ppm  {Describe(s)}");
        }

        var end = engine.GetStatus();
        Console.WriteLine($"\nCortes: {end.Glitches} ({Describe(end)})");
        if (max >= min) Console.WriteLine($"Retraso del búfer tras los primeros 30 s: de {min:0.0} a {max:0.0} ms");
        Console.WriteLine($"Deriva corregida al final: {end.ClockDriftPpm:+0;-0;0} ppm");
        return end.Glitches == 0 && end.MicDelay > TimeSpan.Zero ? 0 : 2;
    }

    private static string Describe(EngineStatus s) =>
        $"{s.MicUnderruns}/{s.MicResyncs}/{s.CableLateReads}/{s.HeadphonesLateReads}";
}

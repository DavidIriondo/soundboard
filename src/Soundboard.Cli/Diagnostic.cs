using System.Diagnostics;
using Soundboard.Core;

namespace Soundboard.Cli;

/// <summary>Long test with the real devices, without sending voice or sound.</summary>
internal static class Diagnostic
{
    private static readonly TimeSpan Settling = TimeSpan.FromSeconds(30);

    public static int Run(SoundboardEngine engine, TimeSpan duration, Func<string?> failure)
    {
        engine.MicVolume = engine.CableVolume = engine.HeadphonesVolume = 0;
        Console.WriteLine($"\nSilent diagnostic of {duration.TotalMinutes:0.#} min. Ctrl+C to cancel.");
        Console.WriteLine("time      delay     drift     dropouts (mic/jumps/cable/headphones)");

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
        Console.WriteLine($"\nDropouts: {end.Glitches} ({Describe(end)})");
        if (max >= min) Console.WriteLine($"Buffer delay after the first 30 s: {min:0.0} to {max:0.0} ms");
        Console.WriteLine($"Drift corrected at the end: {end.ClockDriftPpm:+0;-0;0} ppm");
        return end.Glitches == 0 && end.MicDelay > TimeSpan.Zero ? 0 : 2;
    }

    private static string Describe(EngineStatus s) =>
        $"{s.MicUnderruns}/{s.MicResyncs}/{s.CableLateReads}/{s.HeadphonesLateReads}";
}

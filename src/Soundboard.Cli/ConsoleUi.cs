using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.Cli;

internal sealed class ConsoleUi(SoundboardEngine engine, Func<string?> failure)
{
    private const float VolumeStep = 0.05f;
    private AudioClip? _clip;

    public void Load(string path)
    {
        path = CleanPath(path);
        if (path == "") return;
        try
        {
            var clip = SoundFile.Load(path);
            _clip = clip;
            Console.WriteLine($"Loaded: {clip.Name} ({clip.Duration:mm\\:ss\\.f})");
        }
        catch (SoundFileException e)
        {
            Console.WriteLine("Could not load: " + e.Error switch
            {
                SoundFileError.NotFound => $"the file {path} does not exist",
                SoundFileError.UnsupportedFormat => "only MP3 and WAV files are supported.",
                SoundFileError.TooLong => $"it is longer than {SoundFile.MaxDuration.TotalMinutes:0} minutes.",
                SoundFileError.Empty => "the file contains no audio.",
                _ => "Windows cannot read the file."
            });
        }
    }

    /// <summary>
    /// Removes what the terminal adds when dragging a file: "path", 'path' or &amp; 'path'.
    /// </summary>
    private static string CleanPath(string path)
    {
        path = path.Trim();
        if (path.StartsWith("& ")) path = path[2..].TrimStart();
        if (path.Length < 2 || path[0] != path[^1]) return path;
        return path[0] switch
        {
            '"' => path[1..^1],
            '\'' => path[1..^1].Replace("''", "'"), // PowerShell doubles apostrophes.
            _ => path
        };
    }

    public int Run()
    {
        Console.WriteLine("""

            O  open MP3 or WAV          P  play from the start              S  stop
            ↑ ↓  volume in Discord      ← →  volume in headphones            + -  your mic
            Q  quit

            """);
        if (_clip == null) AskFile();

        while (true)
        {
            if (failure() is { } message)
            {
                Console.WriteLine($"\n{message}. Reconnect it and open the application again.");
                return 1;
            }
            DrawStatus();
            for (int i = 0; i < 10 && !Console.KeyAvailable; i++) Thread.Sleep(20);
            while (Console.KeyAvailable)
                if (!Handle(Console.ReadKey(intercept: true)))
                {
                    Console.WriteLine();
                    return 0;
                }
        }
    }

    private bool Handle(ConsoleKeyInfo key)
    {
        switch (key.Key)
        {
            case ConsoleKey.Q: return false;
            case ConsoleKey.O: AskFile(); break;
            case ConsoleKey.P when _clip != null: engine.Play(_clip); break;
            case ConsoleKey.P: AskFile(); break;
            case ConsoleKey.S: engine.StopSound(); break;
            case ConsoleKey.UpArrow: engine.CableVolume = Step(engine.CableVolume, 1); break;
            case ConsoleKey.DownArrow: engine.CableVolume = Step(engine.CableVolume, -1); break;
            case ConsoleKey.RightArrow: engine.HeadphonesVolume = Step(engine.HeadphonesVolume, 1); break;
            case ConsoleKey.LeftArrow: engine.HeadphonesVolume = Step(engine.HeadphonesVolume, -1); break;
            default:
                if (key.KeyChar == '+') engine.MicVolume = Step(engine.MicVolume, 1);
                if (key.KeyChar == '-') engine.MicVolume = Step(engine.MicVolume, -1);
                break;
        }
        return true;
    }

    // Rounding keeps the error from building up and never reaching exactly 0.
    private static float Step(float volume, int direction) =>
        MathF.Round(volume / VolumeStep + direction) * VolumeStep;

    private void AskFile()
    {
        Console.WriteLine();
        Console.Write("Path of the MP3 or WAV (you can drag it here): ");
        Load(Console.ReadLine() ?? "");
    }

    private void DrawStatus()
    {
        var s = engine.GetStatus();
        string meter = new string('#', (int)Math.Min(10, MathF.Sqrt(s.MicPeak) * 10)).PadRight(10, '.');
        string line = $"{(s.IsPlaying ? "Playing" : "Stopped")} | Discord {engine.CableVolume,4:P0} | Phones {engine.HeadphonesVolume,4:P0}" +
                      $" | Mic {engine.MicVolume,4:P0} [{meter}] | {s.MicDelay.TotalMilliseconds:0} ms {s.ClockDriftPpm:+0;-0;0} ppm | Dropouts {s.Glitches}";
        int width = Math.Max(20, Console.WindowWidth - 1);
        Console.Write('\r' + (line.Length > width ? line[..width] : line.PadRight(width)));
    }
}

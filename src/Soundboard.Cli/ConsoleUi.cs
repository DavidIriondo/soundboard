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
            Console.WriteLine($"Cargado: {clip.Name} ({clip.Duration:mm\\:ss\\.f})");
        }
        catch (SoundFileException e)
        {
            Console.WriteLine("No se ha podido cargar: " + e.Error switch
            {
                SoundFileError.NotFound => $"no existe el archivo {path}",
                SoundFileError.UnsupportedFormat => "solo se admiten archivos MP3 y WAV.",
                SoundFileError.TooLong => $"dura más de {SoundFile.MaxDuration.TotalMinutes:0} minutos.",
                SoundFileError.Empty => "el archivo no contiene audio.",
                _ => "Windows no puede leer el archivo."
            });
        }
    }

    /// <summary>
    /// Quita lo que añade la terminal al arrastrar un archivo: "ruta", 'ruta' o &amp; 'ruta'.
    /// </summary>
    private static string CleanPath(string path)
    {
        path = path.Trim();
        if (path.StartsWith("& ")) path = path[2..].TrimStart();
        if (path.Length < 2 || path[0] != path[^1]) return path;
        return path[0] switch
        {
            '"' => path[1..^1],
            '\'' => path[1..^1].Replace("''", "'"), // PowerShell duplica los apóstrofos.
            _ => path
        };
    }

    public int Run()
    {
        Console.WriteLine("""

            A  abrir MP3 o WAV          P  reproducir desde el principio     S  parar
            ↑ ↓  volumen en Discord     ← →  volumen en auriculares          + -  tu micro
            Q  salir

            """);
        if (_clip == null) AskFile();

        while (true)
        {
            if (failure() is { } message)
            {
                Console.WriteLine($"\n{message}. Vuelve a conectarlo y abre la aplicación de nuevo.");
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
            case ConsoleKey.A: AskFile(); break;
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

    // Redondear evita que se acumule el error y no se llegue nunca a 0 exacto.
    private static float Step(float volume, int direction) =>
        MathF.Round(volume / VolumeStep + direction) * VolumeStep;

    private void AskFile()
    {
        Console.WriteLine();
        Console.Write("Ruta del MP3 o WAV (puedes arrastrarlo aquí): ");
        Load(Console.ReadLine() ?? "");
    }

    private void DrawStatus()
    {
        var s = engine.GetStatus();
        string meter = new string('#', (int)Math.Min(10, MathF.Sqrt(s.MicPeak) * 10)).PadRight(10, '.');
        string line = $"{(s.IsPlaying ? "Sonando" : "Parado ")} | Discord {engine.CableVolume,4:P0} | Auric. {engine.HeadphonesVolume,4:P0}" +
                      $" | Micro {engine.MicVolume,4:P0} [{meter}] | {s.MicDelay.TotalMilliseconds:0} ms {s.ClockDriftPpm:+0;-0;0} ppm | Cortes {s.Glitches}";
        int width = Math.Max(20, Console.WindowWidth - 1);
        Console.Write('\r' + (line.Length > width ? line[..width] : line.PadRight(width)));
    }
}

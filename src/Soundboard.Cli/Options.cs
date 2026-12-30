using System.Globalization;

namespace Soundboard.Cli;

internal sealed record Options
{
    public string? Mic { get; private set; }
    public string? Cable { get; private set; }
    public string? Headphones { get; private set; }
    public string? File { get; private set; }
    public int BufferMs { get; private set; } = 40;
    public double? DiagnosticMinutes { get; private set; }
    public bool Help { get; private set; }

    public const string Usage = """
        Usage: soundboard [options]
          --mic <text>           Microphone whose name contains that text
          --cable <text>         Virtual output (usually "CABLE Input")
          --headphones <text>    Device where you hear the sounds
          --file <path>          MP3 or WAV loaded at startup
          --buffer <ms>          Margin against dropouts, from 20 to 200 (default: 40)
          --diagnostic <min>     Silent test: measures dropouts, delay and drift
          --help                 Shows this help
        Anything you leave out is asked at startup.
        """;

    public static Options Parse(string[] args)
    {
        var options = new Options();
        for (int i = 0; i < args.Length; i++)
        {
            string name = args[i];
            string Value() => ++i < args.Length ? args[i] : throw new ArgumentException($"Missing value for {name}.");
            switch (name)
            {
                case "--mic": options.Mic = Value(); break;
                case "--cable": options.Cable = Value(); break;
                case "--headphones": options.Headphones = Value(); break;
                case "--file": options.File = Value(); break;
                case "--buffer":
                    options.BufferMs = int.TryParse(Value(), out int ms) && ms is >= 20 and <= 200
                        ? ms : throw new ArgumentException("--buffer must be between 20 and 200.");
                    break;
                case "--diagnostic":
                    options.DiagnosticMinutes =
                        double.TryParse(Value().Replace(',', '.'), CultureInfo.InvariantCulture, out double min) && min is > 0 and <= 1440
                            ? min : throw new ArgumentException("--diagnostic needs a number of minutes.");
                    break;
                case "--help" or "-h": options.Help = true; break;
                default: throw new ArgumentException($"Unknown option: {name}");
            }
        }
        return options;
    }
}

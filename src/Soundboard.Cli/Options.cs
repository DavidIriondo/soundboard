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
        Uso: soundboard [opciones]
          --mic <texto>          Micrófono cuyo nombre contenga ese texto
          --cable <texto>        Salida virtual (normalmente "CABLE Input")
          --auriculares <texto>  Dispositivo donde oyes los sonidos
          --archivo <ruta>       MP3 o WAV que se carga al empezar
          --bufer <ms>           Margen contra cortes, de 20 a 200 (por defecto, 40)
          --diagnostico <min>    Prueba en silencio: mide cortes, retraso y deriva
          --ayuda                Muestra esta ayuda
        Lo que no indiques se pregunta al empezar.
        """;

    public static Options Parse(string[] args)
    {
        var options = new Options();
        for (int i = 0; i < args.Length; i++)
        {
            string name = args[i];
            string Value() => ++i < args.Length ? args[i] : throw new ArgumentException($"Falta el valor de {name}.");
            switch (name)
            {
                case "--mic": options.Mic = Value(); break;
                case "--cable": options.Cable = Value(); break;
                case "--auriculares": options.Headphones = Value(); break;
                case "--archivo": options.File = Value(); break;
                case "--bufer":
                    options.BufferMs = int.TryParse(Value(), out int ms) && ms is >= 20 and <= 200
                        ? ms : throw new ArgumentException("--bufer debe estar entre 20 y 200.");
                    break;
                case "--diagnostico":
                    options.DiagnosticMinutes =
                        double.TryParse(Value().Replace(',', '.'), CultureInfo.InvariantCulture, out double min) && min is > 0 and <= 1440
                            ? min : throw new ArgumentException("--diagnostico necesita un número de minutos.");
                    break;
                case "--ayuda" or "-h" or "--help": options.Help = true; break;
                default: throw new ArgumentException($"Opción desconocida: {name}");
            }
        }
        return options;
    }
}

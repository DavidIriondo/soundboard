using Soundboard.Windows;

namespace Soundboard.Cli;

internal static class DevicePicker
{
    /// <summary>Usa el dispositivo pedido por argumento o, si no hay, lo pregunta.</summary>
    public static AudioDevice Pick(string title, IReadOnlyList<AudioDevice> devices, string? filter, AudioDevice? suggested)
    {
        if (devices.Count == 0) throw new InvalidOperationException($"{title}: no hay ningún dispositivo disponible.");
        if (filter != null)
        {
            var matches = devices.Where(d => d.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
            return matches.Count switch
            {
                1 => matches[0],
                0 => throw new ArgumentException($"{title}: ningún dispositivo contiene \"{filter}\"."),
                _ => throw new ArgumentException($"{title}: \"{filter}\" coincide con varios: {string.Join("; ", matches.Select(d => d.Name))}")
            };
        }

        Console.WriteLine();
        Console.WriteLine(title);
        for (int i = 0; i < devices.Count; i++)
            Console.WriteLine($"  {i + 1}. {devices[i].Name}{(devices[i] == suggested ? "  <- Intro" : "")}");
        while (true)
        {
            Console.Write("Número: ");
            string? answer = Console.ReadLine() ?? throw new OperationCanceledException();
            if (answer.Trim() == "" && suggested != null) return suggested;
            if (int.TryParse(answer, out int n) && n >= 1 && n <= devices.Count) return devices[n - 1];
            Console.WriteLine($"Escribe un número del 1 al {devices.Count}.");
        }
    }
}

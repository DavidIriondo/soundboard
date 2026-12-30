using Soundboard.Windows;

namespace Soundboard.Cli;

internal static class DevicePicker
{
    /// <summary>Uses the device requested by argument or, if there is none, asks for it.</summary>
    public static AudioDevice Pick(string title, IReadOnlyList<AudioDevice> devices, string? filter, AudioDevice? suggested)
    {
        if (devices.Count == 0) throw new InvalidOperationException($"{title}: no device is available.");
        if (filter != null)
        {
            var matches = devices.Where(d => d.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
            return matches.Count switch
            {
                1 => matches[0],
                0 => throw new ArgumentException($"{title}: no device contains \"{filter}\"."),
                _ => throw new ArgumentException($"{title}: \"{filter}\" matches several: {string.Join("; ", matches.Select(d => d.Name))}")
            };
        }

        Console.WriteLine();
        Console.WriteLine(title);
        for (int i = 0; i < devices.Count; i++)
            Console.WriteLine($"  {i + 1}. {devices[i].Name}{(devices[i] == suggested ? "  <- Enter" : "")}");
        while (true)
        {
            Console.Write("Number: ");
            string? answer = Console.ReadLine() ?? throw new OperationCanceledException();
            if (answer.Trim() == "" && suggested != null) return suggested;
            if (int.TryParse(answer, out int n) && n >= 1 && n <= devices.Count) return devices[n - 1];
            Console.WriteLine($"Type a number from 1 to {devices.Count}.");
        }
    }
}

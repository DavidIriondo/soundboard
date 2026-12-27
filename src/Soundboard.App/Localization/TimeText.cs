using System.Globalization;
using System.Text.RegularExpressions;

namespace Soundboard.App.Localization;

/// <summary>Tiempos como «3:23» o, con décimas, «1:12,5» (o «1:12.5» en inglés).</summary>
internal static partial class TimeText
{
    public static string Short(TimeSpan time)
    {
        long seconds = (long)time.TotalSeconds;
        return $"{seconds / 60}:{seconds % 60:00}";
    }

    public static string Precise(TimeSpan time, CultureInfo culture)
    {
        long tenths = (long)Math.Round(time.TotalSeconds * 10);
        return $"{tenths / 600}:{tenths / 10 % 60:00}{culture.NumberFormat.NumberDecimalSeparator}{tenths % 10}";
    }

    /// <summary>Acepta «72», «1:12», «1:12,5» y «1:12.5», sea cual sea el idioma.</summary>
    public static TimeSpan? Parse(string text)
    {
        var match = Pattern().Match(text.Trim());
        if (!match.Success) return null;
        bool hasMinutes = match.Groups[1].Success;
        int minutes = hasMinutes ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        int seconds = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        int tenths = match.Groups[3].Success ? match.Groups[3].Value[0] - '0' : 0;
        if (hasMinutes && seconds > 59) return null;
        return TimeSpan.FromMilliseconds((minutes * 60L + seconds) * 1000 + tenths * 100);
    }

    [GeneratedRegex(@"^(?:([0-9]{1,4}):)?([0-9]{1,5})(?:[.,]([0-9])[0-9]*)?$")]
    private static partial Regex Pattern();
}

using System.Globalization;
using System.Text.RegularExpressions;

namespace Soundboard.App.Localization;

/// <summary>Times such as "3:23" or, with tenths, "1:12.5" ("1:12,5" in Spanish).</summary>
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

    /// <summary>Accepts "72", "1:12", "1:12,5" and "1:12.5", whatever the language.</summary>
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

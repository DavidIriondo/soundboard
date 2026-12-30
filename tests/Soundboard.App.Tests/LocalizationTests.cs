using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Soundboard.App.Localization;
using Soundboard.App.Services;

namespace Soundboard.App.Tests;

public class LocalizationTests
{
    private static string AppFolder([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "Soundboard.App"));

    private static Dictionary<string, string> Texts(string file) =>
        XDocument.Load(Path.Combine(AppFolder(), "Localization", file)).Root!.Elements("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value);

    private static readonly Dictionary<string, string> English = Texts("Strings.resx"), Spanish = Texts("Strings.es.resx");

    [Fact]
    public void Both_languages_have_the_same_texts_and_placeholders()
    {
        Assert.Equal(English.Keys.Order(), Spanish.Keys.Order());
        static string Placeholders(string text) => string.Join(",", Regex.Matches(text, @"\{\d\}").Select(m => m.Value).Distinct().Order());
        foreach (var (key, text) in English)
        {
            Assert.False(string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(Spanish[key]), key);
            Assert.True(Placeholders(text) == Placeholders(Spanish[key]), $"Different placeholders in {key}");
        }
    }

    [Fact]
    public void Every_text_used_exists_and_none_is_left_over()
    {
        string source = string.Join("\n", Directory.EnumerateFiles(AppFolder(), "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".xaml"))
            .Where(f => !f.Contains(@"\obj\") && !f.Contains(@"\bin\")).Select(File.ReadAllText));

        var used = Regex.Matches(source, @"\{l:T (\w+)\}").Select(m => m.Groups[1].Value).ToHashSet();
        Assert.Equal("", string.Join(", ", used.Where(k => !English.ContainsKey(k))));
        var unused = English.Keys.Where(k => !used.Contains(k) && !source.Contains($"\"{k}\"") && !source.Contains($"\"{k.Split('_')[0]}\""));
        Assert.Equal("", string.Join(", ", unused));
    }

    [Fact]
    public void The_language_follows_Windows_or_the_choice()
    {
        static CultureInfo C(string name) => CultureInfo.GetCultureInfo(name);
        Assert.Equal("es-MX", Localizer.Resolve(AppLanguage.System, C("es-MX")).Name);
        Assert.Equal("en-US", Localizer.Resolve(AppLanguage.System, C("fr-FR")).Name);
        Assert.Equal("es-ES", Localizer.Resolve(AppLanguage.Spanish, C("en-US")).Name);
    }

    [Fact]
    public void Translates_and_picks_singular_or_plural()
    {
        var localizer = new Localizer();
        localizer.SetLanguage(AppLanguage.Spanish);
        Assert.Equal("Ajustes", localizer["Settings"]);
        Assert.Equal("3 sonidos se han añadido a tu biblioteca.", localizer.Format("Added_Other", 3));
        localizer.SetLanguage(AppLanguage.English);
        Assert.Equal("Settings", localizer["Settings"]);
    }

    [Theory]
    [InlineData("1:12", 72.0)]
    [InlineData("1:12,5", 72.5)]
    [InlineData("1:12.5", 72.5)]
    [InlineData(" 72 ", 72.0)]
    [InlineData("0:05,25", 5.2)]
    [InlineData("1:75", null)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    public void Understands_typed_times(string text, double? seconds) =>
        Assert.Equal(seconds, TimeText.Parse(text)?.TotalSeconds);

    [Fact]
    public void Shows_times_according_to_the_language()
    {
        Assert.Equal("1:12,5", TimeText.Precise(TimeSpan.FromSeconds(72.5), CultureInfo.GetCultureInfo("es-ES")));
        Assert.Equal("1:00.0", TimeText.Precise(TimeSpan.FromSeconds(59.96), CultureInfo.GetCultureInfo("en-US")));
        Assert.Equal("3:23", TimeText.Short(TimeSpan.FromSeconds(203.9)));
    }
}

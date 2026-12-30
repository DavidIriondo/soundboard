using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Windows.Data;
using System.Windows.Markup;
using Soundboard.App.Services;

namespace Soundboard.App.Localization;

/// <summary>
/// Interface texts in the chosen language. They live in Strings.resx (English) and Strings.es.resx.
/// When the language changes, open windows update by themselves.
/// </summary>
internal sealed class Localizer : INotifyPropertyChanged
{
    private static readonly ResourceManager Resources = new("Soundboard.App.Localization.Strings", typeof(Localizer).Assembly);
    private static readonly CultureInfo WindowsLanguage = CultureInfo.CurrentUICulture;

    public static Localizer Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public CultureInfo Culture { get; private set; } = Resolve(AppLanguage.System, WindowsLanguage);

    public string this[string key] => Resources.GetString(key, Culture) ?? $"[{key}]";

    public string Format(string key, params object[] args) => string.Format(Culture, this[key], args);

    /// <summary>Picks between the "key_One" and "key_Other" texts. The number is the {0} placeholder.</summary>
    public string Count(string key, int count, params object[] more) =>
        Format(key + (count == 1 ? "_One" : "_Other"), [count, .. more]);

    public void SetLanguage(AppLanguage language)
    {
        Culture = Resolve(language, WindowsLanguage);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
    }

    internal static CultureInfo Resolve(AppLanguage language, CultureInfo windows) => language switch
    {
        AppLanguage.Spanish => CultureInfo.GetCultureInfo("es-ES"),
        AppLanguage.English => CultureInfo.GetCultureInfo("en-US"),
        _ => windows.TwoLetterISOLanguageName is "es" or "en" ? windows : CultureInfo.GetCultureInfo("en-US")
    };
}

/// <summary>Translated text in XAML: <c>Text="{l:T Settings}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
internal sealed class TExtension(string key) : MarkupExtension
{
    [ConstructorArgument("key")]
    public string Key { get; } = key;

    public override object ProvideValue(IServiceProvider services) =>
        new Binding($"[{Key}]") { Source = Localizer.Instance, Mode = BindingMode.OneWay }.ProvideValue(services);
}

using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Windows.Data;
using System.Windows.Markup;
using Soundboard.App.Services;

namespace Soundboard.App.Localization;

/// <summary>
/// Textos de la interfaz en el idioma elegido. Están en Strings.resx (inglés) y Strings.es.resx.
/// Al cambiar de idioma, las ventanas abiertas se actualizan solas.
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

    /// <summary>Elige entre los textos «clave_One» y «clave_Other». El número es el hueco {0}.</summary>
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

/// <summary>Texto traducido en XAML: <c>Text="{l:T Settings}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
internal sealed class TExtension(string key) : MarkupExtension
{
    [ConstructorArgument("key")]
    public string Key { get; } = key;

    public override object ProvideValue(IServiceProvider services) =>
        new Binding($"[{Key}]") { Source = Localizer.Instance, Mode = BindingMode.OneWay }.ProvideValue(services);
}

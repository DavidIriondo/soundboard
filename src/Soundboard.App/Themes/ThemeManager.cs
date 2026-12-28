using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Soundboard.App.Themes;

/// <summary>Sigue el tema de Windows: Fluent pone los controles y aquí se eligen los colores propios.</summary>
internal static class ThemeManager
{
    private static readonly string[] AccentKeys =
    [
        "SliderThumbBackground", "SliderThumbBackgroundPointerOver", "ComboBoxItemPillFillBrush", "TextControlFocusedBorderBrush",
        "RadioButtonOuterEllipseCheckedFill", "RadioButtonOuterEllipseCheckedFillPointerOver",
        "RadioButtonOuterEllipseCheckedStroke", "RadioButtonOuterEllipseCheckedStrokePointerOver"
    ];

    private static ResourceDictionary? _palette;

    public static void Start(Application app)
    {
        app.ThemeMode = ThemeMode.System;
        Apply(app);
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.Accessibility)
                app.Dispatcher.BeginInvoke(() => Apply(app));
        };
    }

    private static void Apply(Application app)
    {
        string name = SystemParameters.HighContrast ? "HighContrast" : UsesDarkTheme() ? "Dark" : "Light";
        var palette = new ResourceDictionary { Source = new Uri($"/Soundboard;component/Themes/{name}.xaml", UriKind.Relative) };
        var merged = app.Resources.MergedDictionaries;
        if (_palette != null) merged.Remove(_palette);
        merged.Add(_palette = palette);

        // Los controles de Fluent usan el color de acento de Windows; aquí, el de la aplicación.
        if (name == "HighContrast") return;
        var accent = ((SolidColorBrush)palette["AccentBrush"]).Color;
        foreach (var (key, opacity) in new[] { ("Default", 1.0), ("Secondary", 0.9), ("Tertiary", 0.8) })
            palette[$"AccentFillColor{key}Brush"] = new SolidColorBrush(accent) { Opacity = opacity };
        foreach (string key in new[] { "Primary", "Secondary" })
            palette[$"TextOnAccentFillColor{key}Brush"] = palette["OnAccentBrush"];
        foreach (string key in AccentKeys) palette[key] = palette["AccentBrush"];
        foreach (string key in new[] { "SliderTrackFill", "SliderTrackFillPointerOver" }) palette[key] = palette["ControlBrush"];
        palette["ProgressBarBackground"] = palette["LineBrush"];
    }

    private static bool UsesDarkTheme() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;
}

using System.Windows.Input;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.App.ViewModels;

namespace Soundboard.App.Tests;

public sealed class ShortcutTests : TempFolder
{
    [Theory]
    [InlineData(ModifierKeys.Alt, Key.D1, "None")]
    [InlineData(ModifierKeys.Control, Key.NumPad1, "None")]
    [InlineData(ModifierKeys.None, Key.F9, "None")]
    [InlineData(ModifierKeys.None, Key.W, "NeedsModifier")]
    [InlineData(ModifierKeys.Shift, Key.W, "NeedsModifier")]
    [InlineData(ModifierKeys.None, Key.F12, "Reserved")]
    [InlineData(ModifierKeys.Control, Key.V, "Reserved")]
    [InlineData(ModifierKeys.Alt, Key.F4, "Reserved")]
    [InlineData(ModifierKeys.Windows, Key.D1, "Reserved")]
    public void Solo_acepta_combinaciones_que_no_estorban(ModifierKeys modifiers, Key key, string expected) =>
        Assert.Equal(expected, new Shortcut(modifiers, key).Check().ToString());

    [Fact]
    public void Los_propuestos_son_cinco_y_todos_valen()
    {
        Assert.Equal(5, Shortcut.Suggested.Count);
        Assert.All(Shortcut.Suggested, s => Assert.Equal(ShortcutProblem.None, s.Check()));
    }

    [Fact]
    public void Se_guardan_y_se_recuperan_sin_distinguir_mayusculas_en_la_ruta()
    {
        var store = new SettingsStore(new AppPaths(Folder));
        var settings = new AppSettings { Theme = AppTheme.Dark };
        settings.Shortcuts[@"C:\a.wav"] = new Shortcut(ModifierKeys.Control | ModifierKeys.Shift, Key.NumPad3);
        store.Save(settings);

        var loaded = store.Load();
        Assert.Equal(settings.Shortcuts[@"C:\a.wav"], loaded.Shortcuts[@"C:\A.WAV"]);
        Assert.Equal(AppTheme.Dark, loaded.Theme);
    }

    [Fact]
    public void No_deja_repetir_el_de_otro_sonido_ni_el_de_otro_programa()
    {
        var (ours, theirs, free) = (Shortcut.Suggested[0], Shortcut.Suggested[1], Shortcut.Suggested[2]);
        var model = new ShortcutViewModel("Prueba", null, s => s == ours ? "Grillos" : null, s => s != theirs);
        Assert.False(model.CanSave);
        Assert.False(model.Suggested[0].IsFree);
        model.Try(ours);
        Assert.Contains("Grillos", model.Error);
        model.Try(theirs);
        Assert.NotNull(model.Error);
        Assert.False(model.CanSave);
        model.Try(free);
        Assert.Null(model.Error);
        Assert.True(model.CanSave);
        Assert.Equal(free.ToText(Localizer.Instance), model.Text);
    }
}

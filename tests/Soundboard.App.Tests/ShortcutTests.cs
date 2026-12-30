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
    public void Only_accepts_combinations_that_do_not_get_in_the_way(ModifierKeys modifiers, Key key, string expected) =>
        Assert.Equal(expected, new Shortcut(modifiers, key).Check().ToString());

    [Fact]
    public void There_are_five_suggestions_and_all_are_valid()
    {
        Assert.Equal(5, Shortcut.Suggested.Count);
        Assert.All(Shortcut.Suggested, s => Assert.Equal(ShortcutProblem.None, s.Check()));
    }

    [Fact]
    public void They_are_saved_and_loaded_ignoring_case_in_the_path()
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
    public void Does_not_allow_one_used_by_another_sound_or_program()
    {
        var (ours, theirs, free) = (Shortcut.Suggested[0], Shortcut.Suggested[1], Shortcut.Suggested[2]);
        var model = new ShortcutViewModel("Test", null, s => s == ours ? "Crickets" : null, s => s != theirs);
        Assert.False(model.CanSave);
        Assert.False(model.Suggested[0].IsFree);
        model.Try(ours);
        Assert.Contains("Crickets", model.Error);
        model.Try(theirs);
        Assert.NotNull(model.Error);
        Assert.False(model.CanSave);
        model.Try(free);
        Assert.Null(model.Error);
        Assert.True(model.CanSave);
        Assert.Equal(free.ToText(Localizer.Instance), model.Text);
    }
}

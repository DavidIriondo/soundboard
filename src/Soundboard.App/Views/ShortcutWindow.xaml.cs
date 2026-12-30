using System.Windows;
using System.Windows.Input;
using Soundboard.App.Services;
using Soundboard.App.ViewModels;

namespace Soundboard.App.Views;

internal partial class ShortcutWindow : Window
{
    private readonly ShortcutViewModel _model;

    public ShortcutWindow(ShortcutViewModel model)
    {
        InitializeComponent();
        DataContext = _model = model;
    }

    /// <summary>The chosen shortcut; null if it was removed. It only counts if accepted.</summary>
    public Shortcut? Result { get; private set; }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var key = e.Key switch
        {
            // With Alt, WPF delivers the key separately; the same with dead keys.
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };
        var modifiers = Keyboard.Modifiers;
        // On their own, these keys still move around the window and close it.
        if (key is Key.Tab or Key.Enter or Key.Escape && (modifiers & ~ModifierKeys.Shift) == 0) return;
        e.Handled = true;
        if (!Shortcut.IsModifier(key)) _model.Try(new Shortcut(modifiers, key));
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        Result = _model.Shortcut;
        DialogResult = true;
    }

    private void OnRemove(object sender, RoutedEventArgs e) => DialogResult = true;
}

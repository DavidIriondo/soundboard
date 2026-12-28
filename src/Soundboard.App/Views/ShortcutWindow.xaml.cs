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

    /// <summary>El atajo elegido; null si se ha quitado. Solo cuenta si se ha aceptado.</summary>
    public Shortcut? Result { get; private set; }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var key = e.Key switch
        {
            // Con Alt, WPF entrega la tecla aparte; igual con las teclas muertas.
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key
        };
        var modifiers = Keyboard.Modifiers;
        // Solas, estas teclas siguen sirviendo para moverse por la ventana y cerrarla.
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

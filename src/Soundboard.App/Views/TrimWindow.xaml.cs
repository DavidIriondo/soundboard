using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Soundboard.App.ViewModels;

namespace Soundboard.App.Views;

internal partial class TrimWindow : Window
{
    private readonly TrimViewModel _model;

    public TrimWindow(TrimViewModel model)
    {
        InitializeComponent();
        DataContext = _model = model;
        Closed += (_, _) => model.Dispose();
    }

    public string? SavedPath { get; private set; }

    private void OnListen(object sender, RoutedEventArgs e) => _model.ToggleListening();

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        SavedPath = await _model.SaveAsync();
        if (SavedPath != null && IsVisible)
        {
            DialogResult = true;
            return;
        }
        NameBox.Focus();
        NameBox.SelectAll();
    }

    // Enter confirms the typed time, it does not save the clip.
    private void OnTimeKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var box = (TextBox)sender;
        box.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
        box.SelectAll();
        e.Handled = true;
    }

    private void OnTimeFocus(object sender, KeyboardFocusChangedEventArgs e) => ((TextBox)sender).SelectAll();
}

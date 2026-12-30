using System.Windows;
using Soundboard.App.ViewModels;

namespace Soundboard.App.Views;

internal partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _model;

    public SettingsWindow(MainViewModel main)
    {
        InitializeComponent();
        // On short screens the content scrolls instead of running off the screen.
        MaxHeight = SystemParameters.WorkArea.Height;
        DataContext = _model = new SettingsViewModel(main);
        Closed += (_, _) => _model.Dispose();
    }

    // Something may have been connected since the window was opened.
    private void OnOpened(object? sender, EventArgs e) => _model.ReadDevices();

    private void OnChangeFolder(object sender, RoutedEventArgs e) => _model.ChangeFolder();
}

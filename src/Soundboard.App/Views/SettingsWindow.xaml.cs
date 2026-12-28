using System.Windows;
using Soundboard.App.ViewModels;

namespace Soundboard.App.Views;

internal partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _model;

    public SettingsWindow(MainViewModel main)
    {
        InitializeComponent();
        // En pantallas bajas se desplaza el contenido en vez de salirse.
        MaxHeight = SystemParameters.WorkArea.Height;
        DataContext = _model = new SettingsViewModel(main);
        Closed += (_, _) => _model.Dispose();
    }

    // Puede haberse conectado algo desde que se abrió la ventana.
    private void OnOpened(object? sender, EventArgs e) => _model.ReadDevices();

    private void OnChangeFolder(object sender, RoutedEventArgs e) => _model.ChangeFolder();
}

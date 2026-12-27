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
        // Con un problema en el cable, lo que hay que cambiar tiene que estar a la vista.
        AdvancedExpander.IsExpanded = _model.CableProblem != null;
        // Al desplegar, crece hacia arriba y hacia abajo para no salirse de la pantalla.
        SizeChanged += (_, e) =>
        {
            if (e.PreviousSize.Height > 0) Top -= (e.NewSize.Height - e.PreviousSize.Height) / 2;
        };
        Closed += (_, _) => _model.Dispose();
    }

    // Puede haberse conectado algo desde que se abrió la ventana.
    private void OnOpened(object? sender, EventArgs e) => _model.ReadDevices();

    private void OnChangeFolder(object sender, RoutedEventArgs e) => _model.ChangeFolder();
}

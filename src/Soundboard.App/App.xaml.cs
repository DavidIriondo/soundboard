using System.Runtime;
using System.Windows;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.App.Themes;
using Soundboard.App.ViewModels;
using Soundboard.App.Views;

namespace Soundboard.App;

public partial class App : Application
{
    private Mutex? _instance;
    private MainViewModel? _model;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;

        // --datos <carpeta> usa otra configuración; sirve para hacer pruebas sin tocar la del usuario.
        int option = Array.IndexOf(e.Args, "--datos");
        string? dataFolder = option >= 0 && option + 1 < e.Args.Length ? e.Args[option + 1] : null;
        var paths = new AppPaths(dataFolder);
        var store = new SettingsStore(paths);
        var settings = store.Load();
        Localizer.Instance.SetLanguage(settings.Language);

        ThemeManager.Start(this, settings.Theme);
        // Después del tema, porque los estilos propios parten de los de Fluent.
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Soundboard;component/Themes/Controls.xaml", UriKind.Relative) });

        // Dos copias a la vez enviarían la voz por duplicado.
        _instance = new Mutex(true, dataFolder == null ? "Soundboard.SingleInstance" : "Soundboard.SingleInstance.Test", out bool isFirst);
        if (!isFirst)
        {
            // Se suelta ya: si no, este aviso abierto impediría volver a abrir la aplicación.
            _instance.Dispose();
            MessageBox.Show(Localizer.Instance["AlreadyOpen"], "Soundboard", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        _model = new MainViewModel(paths, settings, store, new WindowsHotkeys());
        MainWindow = new MainWindow(_model);
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _model?.Dispose();
        base.OnExit(e);
    }
}

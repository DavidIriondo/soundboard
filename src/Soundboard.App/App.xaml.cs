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

        // --data <folder> uses another configuration, to run tests without touching the user's.
        int option = Array.IndexOf(e.Args, "--data");
        string? dataFolder = option >= 0 && option + 1 < e.Args.Length ? e.Args[option + 1] : null;
        var paths = new AppPaths(dataFolder);
        var store = new SettingsStore(paths);
        var settings = store.Load();
        Localizer.Instance.SetLanguage(settings.Language);

        ThemeManager.Start(this, settings.Theme);
        // After the theme, because our own styles build on the Fluent ones.
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Soundboard;component/Themes/Controls.xaml", UriKind.Relative) });

        // Two copies at once would send the voice twice.
        _instance = new Mutex(true, dataFolder == null ? "Soundboard.SingleInstance" : "Soundboard.SingleInstance.Test", out bool isFirst);
        if (!isFirst)
        {
            // Released now: otherwise this open message would prevent the application from being opened again.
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

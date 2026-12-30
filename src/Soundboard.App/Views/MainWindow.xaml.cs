using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.App.ViewModels;
using Soundboard.Core;

namespace Soundboard.App.Views;

internal partial class MainWindow : Window, IDialogs
{
    private readonly MainViewModel _model;
    private GuideWindow? _guide;

    public MainWindow(MainViewModel model)
    {
        InitializeComponent();
        DataContext = _model = model;
        Loaded += (_, _) => model.Start(this);
        model.PropertyChanged += OnModelChanged;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && SearchBox.IsVisible)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }

    public string? PickFolder(string? current)
    {
        var dialog = new OpenFolderDialog { Title = Localizer.Instance["FirstRunTitle"], InitialDirectory = current ?? "" };
        return dialog.ShowDialog(this) == true ? dialog.FolderName : null;
    }

    public IReadOnlyList<string> PickSounds()
    {
        var dialog = new OpenFileDialog
        {
            Title = Localizer.Instance["ChooseSoundsTitle"],
            Filter = $"{Localizer.Instance["AudioFiles"]} (*.mp3; *.wav)|*.mp3;*.wav",
            Multiselect = true
        };
        return dialog.ShowDialog(this) == true ? dialog.FileNames : [];
    }

    public bool ConfirmDelete(string name, bool permanently) => Open(new DeleteWindow(name, permanently)).DialogResult == true;

    public string? Trim(SoundItem item, AudioClip clip) =>
        Open(new TrimWindow(new TrimViewModel(_model.Engine, _model.Library!, clip, item.Name, _model.HasHeadphones))).SavedPath;

    public bool PickShortcut(ShortcutViewModel model, out Shortcut? shortcut)
    {
        var window = Open(new ShortcutWindow(model));
        shortcut = window.Result;
        return window.DialogResult == true;
    }

    public void ShowSettings() => Open(new SettingsWindow(_model));

    // It does not block the application, so the steps can be followed with the guide in view.
    public void ShowGuide()
    {
        if (_guide == null)
        {
            _guide = new GuideWindow { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            _guide.Closed += (_, _) => _guide = null;
            _guide.Show();
        }
        _guide.Activate();
    }

    private T Open<T>(T window) where T : Window
    {
        window.Owner = this;
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        window.ShowDialog();
        return window;
    }

    // Wait for the list to have created the tile.
    public void Reveal(SoundItem item) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
    {
        if (LibraryList.ItemContainerGenerator.ContainerFromItem(item) is not ContentPresenter cell) return;
        cell.BringIntoView();
        FindButton(cell)?.Focus();
    });

    private static Button? FindButton(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child as Button is { } button) return button;
            if (FindButton(child) is { } inside) return inside;
        }
        return null;
    }

    private void OnMore(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var cell = (FrameworkElement)((FrameworkElement)button.Parent).Parent;
        var menu = cell.ContextMenu!;
        // Placed under the button only this time: with a right click it must appear next to the mouse.
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Bottom;
        menu.Closed += Restore;
        menu.IsOpen = true;

        void Restore(object _, RoutedEventArgs __)
        {
            menu.Closed -= Restore;
            menu.ClearValue(ContextMenu.PlacementTargetProperty);
            menu.ClearValue(ContextMenu.PlacementProperty);
        }
    }

    private void OnResetVolume(object sender, MouseButtonEventArgs e)
    {
        ((Slider)sender).Value = 100;
        e.Handled = true;
    }

    // Screen readers announce the message even though it does not have the focus.
    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.Message) || _model.Message == null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            UIElementAutomationPeer.CreatePeerForElement(MessageText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged));
    }
}

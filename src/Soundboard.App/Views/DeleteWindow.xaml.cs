using System.Windows;
using Soundboard.App.Localization;

namespace Soundboard.App.Views;

internal partial class DeleteWindow : Window
{
    public DeleteWindow(string name, bool permanently)
    {
        InitializeComponent();
        SoundName.Text = name;
        Consequence.Text = Localizer.Instance[permanently ? "DeleteForever" : "DeleteRecycle"];
    }

    private void OnDelete(object sender, RoutedEventArgs e) => DialogResult = true;
}

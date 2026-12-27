using System.Windows;
using System.Windows.Input;

namespace Soundboard.App.Views;

internal partial class GuideWindow : Window
{
    public GuideWindow() => InitializeComponent();

    private void OnClose(object sender, ExecutedRoutedEventArgs e) => Close();
}

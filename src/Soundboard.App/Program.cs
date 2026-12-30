using Velopack;

namespace Soundboard.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // This goes first: on install, update or uninstall, Velopack starts the app and ends it here.
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}

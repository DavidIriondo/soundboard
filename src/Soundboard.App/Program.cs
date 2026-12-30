using Velopack;

namespace Soundboard.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Lo primero: al instalar, actualizar o desinstalar, Velopack arranca la app y termina aquí.
        VelopackApp.Build().Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}

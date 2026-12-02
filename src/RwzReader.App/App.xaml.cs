using System.Windows;
using RwzReader.App.Services;
using RwzReader.Core.Logging;

namespace RwzReader.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.ApplyInitialTheme();
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error("Unbehandelter UI-Fehler", args.Exception);
            MessageBox.Show(args.Exception.Message, "RWZReader", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}

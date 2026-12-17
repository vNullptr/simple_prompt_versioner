using System.Windows;
using PromptVault.Desktop.Services;

namespace PromptVault.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var apiClient = new PromptApiClient();
        var window = new MainWindow();
        window.Show();
    }
}

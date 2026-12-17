using System.Windows;
using PromptVault.Desktop.Services;
using PromptVault.Desktop.ViewModels;

namespace PromptVault.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var apiClient = new PromptApiClient();
        var viewModel = new MainViewModel(apiClient, new DialogService());
        var window = new MainWindow(viewModel);
        window.Show();
    }
}

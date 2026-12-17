using PromptVault.Shared.Dtos;
using Wpf.Ui.Controls;

namespace PromptVault.Desktop.Views;

public partial class VersionWindow : FluentWindow
{
    public VersionWindow(string promptName, VersionDto version)
    {
        InitializeComponent();
        Title = $"{promptName} · v{version.VersionNumber}";
        TitleBar.Title = Title;
        DataContext = version;
    }
}

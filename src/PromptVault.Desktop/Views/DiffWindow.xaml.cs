using PromptVault.Desktop.ViewModels;
using Wpf.Ui.Controls;

namespace PromptVault.Desktop.Views;

public partial class DiffWindow : FluentWindow
{
    public DiffWindow(string promptName, VersionDiffViewModel diff)
    {
        InitializeComponent();
        Title = $"{promptName}: {diff.Heading}";
        TitleBar.Title = Title;
        DataContext = diff;
    }
}

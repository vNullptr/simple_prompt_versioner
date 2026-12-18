using System.Windows;
using PromptVault.Desktop.ViewModels;
using PromptVault.Desktop.Views;
using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.Services;

public class DialogService
{
    public async Task<bool> ConfirmAsync(string title, string message)
    {
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = message,
            PrimaryButtonText = "Yes",
            CloseButtonText = "No"
        };
        var result = await box.ShowDialogAsync();
        return result == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }

    public CreatePromptDto? AskNewPrompt()
    {
        var viewModel = new NewPromptViewModel();
        var dialog = new NewPromptDialog(viewModel) { Owner = Application.Current.MainWindow };
        return dialog.ShowDialog() == true ? viewModel.ToDto() : null;
    }

    public void ShowDiff(string promptName, VersionDto older, VersionDto newer)
    {
        var window = new DiffWindow(promptName, new VersionDiffViewModel(older, newer)) { Owner = Application.Current.MainWindow };
        window.Show();
    }

    public void ShowVersion(string promptName, VersionDto version)
    {
        var window = new VersionWindow(promptName, version) { Owner = Application.Current.MainWindow };
        window.Show();
    }
}

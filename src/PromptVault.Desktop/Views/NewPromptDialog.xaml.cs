using System.Windows;
using PromptVault.Desktop.ViewModels;
using Wpf.Ui.Controls;

namespace PromptVault.Desktop.Views;

public partial class NewPromptDialog : FluentWindow
{
    public NewPromptDialog(NewPromptViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnCreateClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}

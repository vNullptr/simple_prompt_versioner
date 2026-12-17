using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using PromptVault.Desktop.ViewModels;
using PromptVault.Shared.Dtos;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace PromptVault.Desktop;

public partial class MainWindow : FluentWindow
{
    private readonly MainViewModel _viewModel;
    private Point _dragStart;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.LoadAsync();
    }

    private void OnTagMouseDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(this);
    }

    private void OnTagMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement { DataContext: TagDto tag } element)
        {
            return;
        }

        var moved = e.GetPosition(this) - _dragStart;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        DragDrop.DoDragDrop(element, tag.Name, DragDropEffects.Copy);
    }

    private async void OnCardDrop(object sender, DragEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PromptCardViewModel card }
            && e.Data.GetData(DataFormats.StringFormat) is string tag)
        {
            await _viewModel.AddTagAsync(card, tag);
        }
    }

    private void OnVersionDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is Selector { SelectedItem: VersionDto version })
        {
            _viewModel.Editor.OpenVersionCommand.Execute(version);
        }
    }

    private void OnThemeToggleClick(object sender, RoutedEventArgs e)
    {
        var theme = ThemeToggle.IsChecked == true ? ApplicationTheme.Dark : ApplicationTheme.Light;
        ApplicationThemeManager.Apply(theme, WindowBackdropType.Mica);
    }
}

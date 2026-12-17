using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PromptVault.Desktop.Services;
using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly PromptApiClient _api;
    private readonly DialogService _dialogs;
    private CancellationTokenSource? _searchDelay;
    private CancellationTokenSource? _snackbarDelay;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTagFilter))]
    private string? _selectedTag;

    [ObservableProperty]
    private PromptCardViewModel? _selectedPrompt;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _snackbarMessage = "";

    [ObservableProperty]
    private bool _isSnackbarOpen;

    [ObservableProperty]
    private bool _isSnackbarError;

    public MainViewModel(PromptApiClient api, DialogService dialogs)
    {
        _api = api;
        _dialogs = dialogs;
        Editor = new EditorViewModel(api, dialogs, ShowMessage, LoadAsync);
    }

    public EditorViewModel Editor { get; }
    public ObservableCollection<PromptCardViewModel> Prompts { get; } = new();
    public ObservableCollection<TagDto> Tags { get; } = new();

    public bool HasTagFilter => SelectedTag is not null;

    public async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            await LoadTagsAsync();
            await LoadPromptsAsync();
        });
    }

    public async Task AddTagAsync(PromptCardViewModel card, string tag)
    {
        if (card.Tags.Contains(tag))
        {
            ShowMessage($"'{card.Name}' already has the tag '{tag}'", false);
            return;
        }
        await RunAsync(async () =>
        {
            var prompt = await _api.GetPromptAsync(card.Name);
            var tags = prompt.Tags.Append(tag).ToList();
            await _api.UpdatePromptAsync(card.Name, new UpdatePromptDto(prompt.Title, prompt.Description, tags));
            if (Editor.Name == card.Name)
            {
                Editor.AddTagLocally(tag);
            }
            ShowMessage($"Tag '{tag}' added to '{card.Name}'", false);
            await LoadTagsAsync();
            await LoadPromptsAsync();
        });
    }

    public void ShowMessage(string message, bool isError)
    {
        SnackbarMessage = message;
        IsSnackbarError = isError;
        IsSnackbarOpen = true;
        _ = HideSnackbarLaterAsync();
    }

    async partial void OnSearchTextChanged(string value)
    {
        _searchDelay?.Cancel();
        _searchDelay = new CancellationTokenSource();
        try
        {
            await Task.Delay(300, _searchDelay.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }
        await RunAsync(LoadPromptsAsync);
    }

    async partial void OnSelectedTagChanged(string? value)
    {
        await RunAsync(LoadPromptsAsync);
    }

    async partial void OnSelectedPromptChanged(PromptCardViewModel? value)
    {
        if (value is not null && value.Name != Editor.Name)
        {
            await Editor.LoadAsync(value.Name);
        }
    }

    [RelayCommand]
    private void SelectTag(TagDto tag)
    {
        SelectedTag = tag.Name;
    }

    [RelayCommand]
    private void ClearTagFilter()
    {
        SelectedTag = null;
    }

    [RelayCommand]
    private async Task NewPromptAsync()
    {
        var dto = _dialogs.AskNewPrompt();
        if (dto is null)
        {
            return;
        }
        await RunAsync(async () =>
        {
            await _api.CreatePromptAsync(dto);
            ShowMessage($"Created '{dto.Name}'", false);
            await LoadTagsAsync();
            await LoadPromptsAsync();
            SelectedPrompt = Prompts.FirstOrDefault(p => p.Name == dto.Name);
        });
    }

    private async Task LoadPromptsAsync()
    {
        var page = await _api.GetPromptsAsync(SearchText, SelectedTag);
        var selectedName = Editor.Name;
        Prompts.Clear();
        foreach (var summary in page.Items)
        {
            Prompts.Add(new PromptCardViewModel(summary));
        }
        SelectedPrompt = Prompts.FirstOrDefault(p => p.Name == selectedName);
    }

    private async Task LoadTagsAsync()
    {
        var tags = await _api.GetTagsAsync();
        Tags.Clear();
        foreach (var tag in tags)
        {
            Tags.Add(tag);
        }
    }

    private async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        try
        {
            await action();
        }
        catch (ApiException ex)
        {
            ShowMessage(ex.Message, true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task HideSnackbarLaterAsync()
    {
        _snackbarDelay?.Cancel();
        _snackbarDelay = new CancellationTokenSource();
        try
        {
            await Task.Delay(3000, _snackbarDelay.Token);
            IsSnackbarOpen = false;
        }
        catch (TaskCanceledException)
        {
        }
    }
}

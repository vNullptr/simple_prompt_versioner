using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PromptVault.Desktop.Services;
using PromptVault.Shared;
using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.ViewModels;

public partial class EditorViewModel : ObservableObject
{
    private readonly PromptApiClient _api;
    private readonly DialogService _dialogs;
    private readonly Action<string, bool> _showMessage;
    private readonly Func<Task> _onPromptChanged;
    private PromptDetailDto? _loaded;

    [ObservableProperty]
    private bool _hasPrompt;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private string _title = "";

    [ObservableProperty]
    private string? _description;

    [ObservableProperty]
    private string _template = "";

    [ObservableProperty]
    private string? _systemPrompt;

    [ObservableProperty]
    private string _model = "mistral";

    [ObservableProperty]
    private double _temperature = 0.7;

    [ObservableProperty]
    private string? _changeNote;

    [ObservableProperty]
    private string _newTag = "";

    [ObservableProperty]
    private string _preview = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunCommand))]
    private bool _isRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRunOutput))]
    private string _runOutput = "";

    [ObservableProperty]
    private string _runInfo = "";

    public bool HasRunOutput => RunOutput.Length > 0;

    public EditorViewModel(PromptApiClient api, DialogService dialogs, Action<string, bool> showMessage, Func<Task> onPromptChanged)
    {
        _api = api;
        _dialogs = dialogs;
        _showMessage = showMessage;
        _onPromptChanged = onPromptChanged;
    }

    public ObservableCollection<string> Tags { get; } = new();
    public ObservableCollection<VariableInputViewModel> Variables { get; } = new();
    public ObservableCollection<VersionDto> Versions { get; } = new();

    public async Task LoadAsync(string name)
    {
        await RunAsync(() => ReloadAsync(name));
    }

    public void Clear()
    {
        _loaded = null;
        HasPrompt = false;
        Name = "";
        Tags.Clear();
        Versions.Clear();
        Template = "";
        ClearRun();
    }

    public void AddTagLocally(string tag)
    {
        if (!Tags.Contains(tag))
        {
            Tags.Add(tag);
        }
    }

    partial void OnTemplateChanged(string value)
    {
        RefreshVariables();
    }

    [RelayCommand]
    private void AddTag()
    {
        var tag = NewTag.Trim().ToLowerInvariant();
        if (tag.Length > 0)
        {
            AddTagLocally(tag);
        }
        NewTag = "";
    }

    [RelayCommand]
    private void RemoveTag(string tag)
    {
        Tags.Remove(tag);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (_loaded is null)
        {
            return;
        }
        await RunAsync(SaveChangesAsync);
    }

    [RelayCommand]
    private async Task ArchiveAsync()
    {
        if (_loaded is null || !await _dialogs.ConfirmAsync("Archive prompt", $"Archive '{Name}'? It will be hidden from the list."))
        {
            return;
        }
        await RunAsync(async () =>
        {
            await _api.ArchivePromptAsync(Name);
            _showMessage($"Archived '{Name}'", false);
            Clear();
            await _onPromptChanged();
        });
    }

    [RelayCommand]
    private async Task RestoreAsync(VersionDto version)
    {
        var message = $"Restore v{version.VersionNumber}? This creates a new version copied from it.";
        if (!await _dialogs.ConfirmAsync("Restore version", message))
        {
            return;
        }
        await RunAsync(async () =>
        {
            var restored = await _api.RestoreVersionAsync(Name, version.VersionNumber);
            _showMessage($"Restored v{version.VersionNumber} as v{restored.VersionNumber}", false);
            await ReloadAsync(Name);
            await _onPromptChanged();
        });
    }

    [RelayCommand]
    private void OpenVersion(VersionDto version)
    {
        _dialogs.ShowVersion(Name, version);
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task RunAsync()
    {
        if (_loaded is null)
        {
            return;
        }
        if (HasVersionChanged())
        {
            _showMessage("Save first (Ctrl+S): Run uses the saved version", true);
            return;
        }

        IsRunning = true;
        RunInfo = $"Running v{_loaded.LatestVersion.VersionNumber} on {_loaded.LatestVersion.Model}...";
        try
        {
            var values = Variables.ToDictionary(v => v.Name, v => v.Value);
            var name = Name;
            var result = await _api.RunAsync(name, new RunRequestDto(values, null));
            if (name != Name)
            {
                return;
            }
            RunOutput = result.Output;
            RunInfo = $"v{result.VersionNumber} on {result.Model} in {result.DurationMs / 1000.0:0.0} s";
        }
        catch (ApiException ex)
        {
            RunInfo = "";
            _showMessage(ex.Message, true);
        }
        finally
        {
            IsRunning = false;
        }
    }

    private bool CanRun()
    {
        return !IsRunning;
    }

    [RelayCommand(CanExecute = nameof(CanCompare))]
    private void Compare(VersionDto version)
    {
        var previous = Versions
            .Where(v => v.VersionNumber < version.VersionNumber)
            .MaxBy(v => v.VersionNumber);
        if (previous is not null)
        {
            _dialogs.ShowDiff(Name, previous, version);
        }
    }

    private static bool CanCompare(VersionDto? version)
    {
        return version is { VersionNumber: > 1 };
    }

    private async Task SaveChangesAsync()
    {
        var saved = new List<string>();
        if (HasMetadataChanged())
        {
            await _api.UpdatePromptAsync(Name, new UpdatePromptDto(Title.Trim(), NullIfEmpty(Description), Tags.ToList()));
            saved.Add("Details saved");
        }
        if (HasVersionChanged())
        {
            var dto = new CreateVersionDto(Template, NullIfEmpty(SystemPrompt), Model.Trim(), Temperature, NullIfEmpty(ChangeNote));
            var version = await _api.CreateVersionAsync(Name, dto);
            saved.Add($"Saved as v{version.VersionNumber}");
        }

        if (saved.Count == 0)
        {
            _showMessage("Nothing to save", false);
            return;
        }
        _showMessage(string.Join(" · ", saved), false);
        await ReloadAsync(Name);
        await _onPromptChanged();
    }

    private async Task ReloadAsync(string name)
    {
        var prompt = await _api.GetPromptAsync(name);
        var versions = await _api.GetVersionsAsync(name);
        Apply(prompt);
        Versions.Clear();
        foreach (var version in versions)
        {
            Versions.Add(version);
        }
    }

    private void Apply(PromptDetailDto prompt)
    {
        if (prompt.Name != _loaded?.Name)
        {
            ClearRun();
        }
        _loaded = prompt;
        Name = prompt.Name;
        Title = prompt.Title;
        Description = prompt.Description;
        Tags.Clear();
        foreach (var tag in prompt.Tags)
        {
            Tags.Add(tag);
        }
        SystemPrompt = prompt.LatestVersion.SystemPrompt;
        Model = prompt.LatestVersion.Model;
        Temperature = prompt.LatestVersion.Temperature;
        Template = prompt.LatestVersion.Template;
        ChangeNote = null;
        HasPrompt = true;
    }

    private bool HasMetadataChanged()
    {
        return Title.Trim() != _loaded!.Title
            || NullIfEmpty(Description) != _loaded.Description
            || !Tags.OrderBy(t => t).SequenceEqual(_loaded.Tags.OrderBy(t => t));
    }

    private bool HasVersionChanged()
    {
        var latest = _loaded!.LatestVersion;
        return Template != latest.Template
            || NullIfEmpty(SystemPrompt) != latest.SystemPrompt
            || Model.Trim() != latest.Model
            || Math.Abs(Temperature - latest.Temperature) > 0.001;
    }

    private void RefreshVariables()
    {
        var names = TemplateRenderer.GetVariables(Template);
        if (!names.SequenceEqual(Variables.Select(v => v.Name)))
        {
            var oldValues = Variables.ToDictionary(v => v.Name, v => v.Value);
            Variables.Clear();
            foreach (var name in names)
            {
                var value = oldValues.GetValueOrDefault(name, "");
                Variables.Add(new VariableInputViewModel(name, value, RefreshPreview));
            }
        }
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        var values = Variables.ToDictionary(v => v.Name, v => v.Value);
        Preview = TemplateRenderer.Render(Template, values);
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
            _showMessage(ex.Message, true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ClearRun()
    {
        RunOutput = "";
        RunInfo = "";
    }

    private static string? NullIfEmpty(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}

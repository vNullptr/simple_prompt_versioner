using PromptVault.Shared;
using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.ViewModels;

public class VersionDiffViewModel
{
    public VersionDiffViewModel(VersionDto older, VersionDto newer)
    {
        Heading = $"v{older.VersionNumber} → v{newer.VersionNumber}";
        ChangeNote = newer.ChangeNote ?? "(no change note)";

        var settings = new List<string>();
        if (older.Model != newer.Model)
        {
            settings.Add($"Model: {older.Model} → {newer.Model}");
        }
        if (Math.Abs(older.Temperature - newer.Temperature) > 0.001)
        {
            settings.Add($"Temperature: {older.Temperature:0.0} → {newer.Temperature:0.0}");
        }
        SettingsChanges = settings;

        HasSystemPromptChanges = older.SystemPrompt != newer.SystemPrompt;
        SystemPromptLines = LineDiff.Compute(older.SystemPrompt, newer.SystemPrompt);
        TemplateLines = LineDiff.Compute(older.Template, newer.Template);
        AddedCount = TemplateLines.Count(l => l.Kind == DiffKind.Added) + SystemPromptLines.Count(l => l.Kind == DiffKind.Added);
        RemovedCount = TemplateLines.Count(l => l.Kind == DiffKind.Removed) + SystemPromptLines.Count(l => l.Kind == DiffKind.Removed);
    }

    public string Heading { get; }
    public string ChangeNote { get; }
    public IReadOnlyList<string> SettingsChanges { get; }
    public bool HasSettingsChanges => SettingsChanges.Count > 0;
    public bool HasSystemPromptChanges { get; }
    public IReadOnlyList<DiffLine> SystemPromptLines { get; }
    public IReadOnlyList<DiffLine> TemplateLines { get; }
    public int AddedCount { get; }
    public int RemovedCount { get; }
}

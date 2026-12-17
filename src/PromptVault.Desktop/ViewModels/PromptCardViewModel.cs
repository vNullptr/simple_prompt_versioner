using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.ViewModels;

public class PromptCardViewModel
{
    public PromptCardViewModel(PromptSummaryDto summary)
    {
        Name = summary.Name;
        Title = summary.Title;
        Tags = summary.Tags;
        LatestVersion = summary.LatestVersion;
        UpdatedAt = summary.UpdatedAt;
    }

    public string Name { get; }
    public string Title { get; }
    public IReadOnlyList<string> Tags { get; }
    public int LatestVersion { get; }
    public DateTime UpdatedAt { get; }
}

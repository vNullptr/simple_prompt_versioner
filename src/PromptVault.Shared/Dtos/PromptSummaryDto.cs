namespace PromptVault.Shared.Dtos;

public record PromptSummaryDto(
    string Name,
    string Title,
    string? Description,
    IReadOnlyList<string> Tags,
    int LatestVersion,
    DateTime UpdatedAt);

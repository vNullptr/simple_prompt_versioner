namespace PromptVault.Shared.Dtos;

public record PromptDetailDto(
    string Name,
    string Title,
    string? Description,
    IReadOnlyList<string> Tags,
    VersionDto LatestVersion,
    IReadOnlyList<string> Variables,
    DateTime CreatedAt,
    DateTime UpdatedAt);

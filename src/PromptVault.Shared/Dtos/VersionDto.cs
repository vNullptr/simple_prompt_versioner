namespace PromptVault.Shared.Dtos;

public record VersionDto(
    int VersionNumber,
    string Template,
    string? SystemPrompt,
    string Model,
    double Temperature,
    string? ChangeNote,
    DateTime CreatedAt);

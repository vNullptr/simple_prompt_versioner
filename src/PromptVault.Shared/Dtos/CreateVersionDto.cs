using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record CreateVersionDto(
    [property: Required] string Template,
    string? SystemPrompt,
    [property: Required, MaxLength(64)] string Model,
    [property: Range(0.0, 2.0)] double Temperature,
    [property: MaxLength(200)] string? ChangeNote);

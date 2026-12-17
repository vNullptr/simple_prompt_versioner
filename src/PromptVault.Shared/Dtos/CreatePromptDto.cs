using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record CreatePromptDto(
    [property: Required, MaxLength(64), RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Name must contain only lowercase letters, digits and dashes.")] string Name,
    [property: Required, MaxLength(120)] string Title,
    [property: MaxLength(500)] string? Description,
    IReadOnlyList<string>? Tags,
    [property: Required] string Template,
    string? SystemPrompt,
    [property: MaxLength(64)] string? Model,
    [property: Range(0.0, 2.0)] double? Temperature);

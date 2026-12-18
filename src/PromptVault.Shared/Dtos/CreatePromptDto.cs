using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record CreatePromptDto(
    [Required, MaxLength(64), RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Name must contain only lowercase letters, digits and dashes.")] string Name,
    [Required, MaxLength(120)] string Title,
    [MaxLength(500)] string? Description,
    IReadOnlyList<string>? Tags,
    [Required] string Template,
    string? SystemPrompt,
    [MaxLength(64)] string? Model,
    [Range(0.0, 2.0)] double? Temperature);

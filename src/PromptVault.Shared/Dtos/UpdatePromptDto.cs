using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record UpdatePromptDto(
    [property: Required, MaxLength(120)] string Title,
    [property: MaxLength(500)] string? Description,
    IReadOnlyList<string>? Tags);

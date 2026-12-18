using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record UpdatePromptDto(
    [Required, MaxLength(120)] string Title,
    [MaxLength(500)] string? Description,
    IReadOnlyList<string>? Tags);

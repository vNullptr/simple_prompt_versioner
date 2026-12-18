using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record CreateVersionDto(
    [Required] string Template,
    string? SystemPrompt,
    [Required, MaxLength(64)] string Model,
    [Range(0.0, 2.0)] double Temperature,
    [MaxLength(200)] string? ChangeNote);

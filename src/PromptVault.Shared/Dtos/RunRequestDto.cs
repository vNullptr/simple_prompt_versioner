using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record RunRequestDto(
    [Required] Dictionary<string, string> Variables,
    int? VersionNumber);

using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record PreviewRequestDto(
    [Required] Dictionary<string, string> Variables,
    int? VersionNumber);

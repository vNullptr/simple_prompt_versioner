using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record PreviewRequestDto(
    [property: Required] Dictionary<string, string> Variables,
    int? VersionNumber);

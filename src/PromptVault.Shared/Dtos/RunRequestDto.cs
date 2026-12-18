using System.ComponentModel.DataAnnotations;

namespace PromptVault.Shared.Dtos;

public record RunRequestDto(
    [property: Required] Dictionary<string, string> Variables,
    int? VersionNumber);

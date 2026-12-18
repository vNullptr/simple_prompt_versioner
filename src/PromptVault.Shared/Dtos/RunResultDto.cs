namespace PromptVault.Shared.Dtos;

public record RunResultDto(int VersionNumber, string Model, string RenderedPrompt, string Output, long DurationMs);

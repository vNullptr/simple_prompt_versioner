namespace PromptVault.Desktop.Services;

public record ApiProblem(string? Title, string? Detail, Dictionary<string, string[]>? Errors);

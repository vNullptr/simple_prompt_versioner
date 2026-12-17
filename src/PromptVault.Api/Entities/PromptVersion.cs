namespace PromptVault.Api.Entities;

public class PromptVersion
{
    public Guid Id { get; set; }
    public Guid PromptId { get; set; }
    public Prompt? Prompt { get; set; }
    public int VersionNumber { get; set; }
    public string Template { get; set; } = "";
    public string? SystemPrompt { get; set; }
    public string Model { get; set; } = "mistral";
    public double Temperature { get; set; } = 0.7;
    public string? ChangeNote { get; set; }
    public DateTime CreatedAt { get; set; }
}

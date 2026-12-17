namespace PromptVault.Api.Entities;

public class Prompt
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<PromptVersion> Versions { get; set; } = new();
    public List<Tag> Tags { get; set; } = new();
}

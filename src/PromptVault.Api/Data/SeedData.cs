using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Entities;

namespace PromptVault.Api.Data;

public static class SeedData
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Prompts.AnyAsync())
        {
            return;
        }

        var writing = new Tag { Name = "writing" };
        var email = new Tag { Name = "email" };
        var language = new Tag { Name = "language" };
        var productivity = new Tag { Name = "productivity" };

        db.Prompts.Add(CreatePrompt(
            "summarize",
            "Summarize text",
            "Short summary of any text.",
            new List<Tag> { writing, email },
            "Summarize the following text in a few sentences:\n\n{{text}}",
            "Summarize the following text in {{sentences}} sentences, in a {{tone}} tone:\n\n{{text}}",
            "Choose length and tone"));

        db.Prompts.Add(CreatePrompt(
            "translate",
            "Translate text",
            "Translate text to another language.",
            new List<Tag> { language },
            "Translate this text to {{lang}}:\n\n{{text}}",
            "Translate this text to {{lang}}. Keep the original formatting.\n\n{{text}}",
            "Keep formatting"));

        db.Prompts.Add(CreatePrompt(
            "extract-todos",
            "Extract to-dos",
            "Turn meeting notes into a task list.",
            new List<Tag> { productivity, email },
            "List every action item in these notes:\n\n{{notes}}",
            "List every action item in these notes as a checklist, with the owner when known:\n\n{{notes}}",
            "Checklist with owners"));

        await db.SaveChangesAsync();
    }

    private static Prompt CreatePrompt(string name, string title, string description, List<Tag> tags,
        string firstTemplate, string secondTemplate, string secondNote)
    {
        var now = DateTime.UtcNow;
        var prompt = new Prompt
        {
            Name = name,
            Title = title,
            Description = description,
            Tags = tags,
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now
        };
        prompt.Versions.Add(new PromptVersion
        {
            VersionNumber = 1,
            Template = firstTemplate,
            SystemPrompt = "You are a helpful assistant.",
            ChangeNote = "First version",
            CreatedAt = now.AddDays(-2)
        });
        prompt.Versions.Add(new PromptVersion
        {
            VersionNumber = 2,
            Template = secondTemplate,
            SystemPrompt = "You are a helpful assistant.",
            ChangeNote = secondNote,
            CreatedAt = now
        });
        return prompt;
    }
}

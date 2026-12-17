using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Data;
using PromptVault.Api.Entities;
using PromptVault.Api.Exceptions;
using PromptVault.Shared.Dtos;

namespace PromptVault.Api.Services;

public class TagService
{
    private readonly AppDbContext _db;

    public TagService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<TagDto>> ListAsync()
    {
        return await _db.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Name, t.Prompts.Count(p => !p.IsArchived)))
            .ToListAsync();
    }

    public async Task<List<Tag>> GetOrCreateAsync(IEnumerable<string>? names)
    {
        var normalized = Normalize(names);
        var tags = await _db.Tags.Where(t => normalized.Contains(t.Name)).ToListAsync();
        foreach (var name in normalized)
        {
            if (tags.All(t => t.Name != name))
            {
                var tag = new Tag { Name = name };
                _db.Tags.Add(tag);
                tags.Add(tag);
            }
        }
        return tags;
    }

    private static List<string> Normalize(IEnumerable<string>? names)
    {
        var result = new List<string>();
        foreach (var raw in names ?? Enumerable.Empty<string>())
        {
            var name = raw.Trim().ToLowerInvariant();
            if (name.Length > 32)
            {
                throw new ValidationException($"Tag '{name}' is longer than 32 characters.");
            }
            if (name.Length > 0 && !result.Contains(name))
            {
                result.Add(name);
            }
        }
        return result;
    }
}

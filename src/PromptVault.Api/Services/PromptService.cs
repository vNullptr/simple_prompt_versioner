using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OllamaSharp;
using OllamaSharp.Models;
using PromptVault.Api.Data;
using PromptVault.Api.Entities;
using PromptVault.Api.Exceptions;
using PromptVault.Shared;
using PromptVault.Shared.Dtos;

namespace PromptVault.Api.Services;

public class PromptService
{
    private const string DefaultModel = "mistral";
    private const double DefaultTemperature = 0.7;

    private readonly AppDbContext _db;
    private readonly TagService _tagService;
    private readonly OllamaApiClient _ollama;

    public PromptService(AppDbContext db, TagService tagService, OllamaApiClient ollama)
    {
        _db = db;
        _tagService = tagService;
        _ollama = ollama;
    }

    public async Task<PagedResult<PromptSummaryDto>> ListAsync(string? search, string? tag, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = _db.Prompts.Where(p => !p.IsArchived);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(p => EF.Functions.ILike(p.Name, pattern) || EF.Functions.ILike(p.Title, pattern));
        }
        if (!string.IsNullOrWhiteSpace(tag))
        {
            var tagName = tag.Trim().ToLowerInvariant();
            query = query.Where(p => p.Tags.Any(t => t.Name == tagName));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PromptSummaryDto(
                p.Name,
                p.Title,
                p.Description,
                p.Tags.OrderBy(t => t.Name).Select(t => t.Name).ToList(),
                p.Versions.Max(v => v.VersionNumber),
                p.UpdatedAt))
            .ToListAsync();

        return new PagedResult<PromptSummaryDto>(items, page, pageSize, total);
    }

    public async Task<PromptDetailDto> GetAsync(string name)
    {
        var prompt = await FindPromptAsync(name);
        var latest = await GetLatestVersionAsync(prompt.Id);
        return ToDetailDto(prompt, latest);
    }

    public async Task<PromptDetailDto> CreateAsync(CreatePromptDto dto)
    {
        if (await _db.Prompts.AnyAsync(p => p.Name == dto.Name))
        {
            throw new ConflictException($"A prompt named '{dto.Name}' already exists.");
        }

        var now = DateTime.UtcNow;
        var prompt = new Prompt
        {
            Name = dto.Name,
            Title = dto.Title,
            Description = dto.Description,
            CreatedAt = now,
            UpdatedAt = now,
            Tags = await _tagService.GetOrCreateAsync(dto.Tags)
        };
        var version = new PromptVersion
        {
            VersionNumber = 1,
            Template = dto.Template,
            SystemPrompt = dto.SystemPrompt,
            Model = string.IsNullOrWhiteSpace(dto.Model) ? DefaultModel : dto.Model,
            Temperature = dto.Temperature ?? DefaultTemperature,
            ChangeNote = "First version",
            CreatedAt = now
        };
        prompt.Versions.Add(version);

        _db.Prompts.Add(prompt);
        await _db.SaveChangesAsync();
        return ToDetailDto(prompt, version);
    }

    public async Task<PromptDetailDto> UpdateAsync(string name, UpdatePromptDto dto)
    {
        var prompt = await FindPromptAsync(name);
        prompt.Title = dto.Title;
        prompt.Description = dto.Description;
        prompt.Tags = await _tagService.GetOrCreateAsync(dto.Tags);
        prompt.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var latest = await GetLatestVersionAsync(prompt.Id);
        return ToDetailDto(prompt, latest);
    }

    public async Task ArchiveAsync(string name)
    {
        var prompt = await FindPromptAsync(name);
        prompt.IsArchived = true;
        prompt.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<List<VersionDto>> GetVersionsAsync(string name)
    {
        var prompt = await FindPromptAsync(name);
        return await _db.PromptVersions
            .Where(v => v.PromptId == prompt.Id)
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new VersionDto(v.VersionNumber, v.Template, v.SystemPrompt, v.Model, v.Temperature, v.ChangeNote, v.CreatedAt))
            .ToListAsync();
    }

    public async Task<VersionDto> GetVersionAsync(string name, int versionNumber)
    {
        var prompt = await FindPromptAsync(name);
        var version = await FindVersionAsync(prompt, versionNumber);
        return ToVersionDto(version);
    }

    public async Task<VersionDto> CreateVersionAsync(string name, CreateVersionDto dto)
    {
        var prompt = await FindPromptAsync(name);
        var latest = await GetLatestVersionAsync(prompt.Id);
        if (IsSameContent(latest, dto))
        {
            throw new ValidationException("Nothing changed since the latest version.");
        }

        var version = new PromptVersion
        {
            Template = dto.Template,
            SystemPrompt = dto.SystemPrompt,
            Model = dto.Model,
            Temperature = dto.Temperature,
            ChangeNote = dto.ChangeNote
        };
        return await AddVersionAsync(prompt, latest.VersionNumber + 1, version);
    }

    public async Task<VersionDto> RestoreAsync(string name, int versionNumber)
    {
        var prompt = await FindPromptAsync(name);
        var source = await FindVersionAsync(prompt, versionNumber);
        var latest = await GetLatestVersionAsync(prompt.Id);

        var version = new PromptVersion
        {
            Template = source.Template,
            SystemPrompt = source.SystemPrompt,
            Model = source.Model,
            Temperature = source.Temperature,
            ChangeNote = $"Restored from v{versionNumber}"
        };
        return await AddVersionAsync(prompt, latest.VersionNumber + 1, version);
    }

    public async Task<PreviewResultDto> PreviewAsync(string name, PreviewRequestDto dto)
    {
        var prompt = await FindPromptAsync(name);
        var version = dto.VersionNumber is int number
            ? await FindVersionAsync(prompt, number)
            : await GetLatestVersionAsync(prompt.Id);
        var rendered = TemplateRenderer.Render(version.Template, dto.Variables);
        return new PreviewResultDto(rendered);
    }

    public async Task<RunResultDto> RunAsync(string name, RunRequestDto dto)
    {
        var prompt = await FindPromptAsync(name);
        var version = dto.VersionNumber is int number
            ? await FindVersionAsync(prompt, number)
            : await GetLatestVersionAsync(prompt.Id);
        var rendered = TemplateRenderer.Render(version.Template, dto.Variables);
        var request = new GenerateRequest
        {
            Model = version.Model,
            System = version.SystemPrompt,
            Prompt = rendered,
            Options = new RequestOptions { Temperature = (float)version.Temperature }
        };

        var stopwatch = Stopwatch.StartNew();
        var output = new StringBuilder();
        try
        {
            await EnsureModelInstalledAsync(version.Model);
            await foreach (var chunk in _ollama.GenerateAsync(request))
            {
                output.Append(chunk?.Response);
            }
        }
        catch (HttpRequestException)
        {
            throw new ModelUnavailableException($"Cannot reach Ollama at {_ollama.Uri}. Is it running?");
        }
        return new RunResultDto(version.VersionNumber, version.Model, rendered, output.ToString().Trim(), stopwatch.ElapsedMilliseconds);
    }

    private async Task EnsureModelInstalledAsync(string model)
    {
        var installed = await _ollama.ListLocalModelsAsync();
        if (!installed.Any(m => m.Name == model || m.Name == $"{model}:latest"))
        {
            throw new ValidationException($"The model '{model}' is not installed in Ollama. Run 'ollama pull {model}' or pick another model.");
        }
    }

    private async Task<VersionDto> AddVersionAsync(Prompt prompt, int versionNumber, PromptVersion version)
    {
        var now = DateTime.UtcNow;
        version.PromptId = prompt.Id;
        version.VersionNumber = versionNumber;
        version.CreatedAt = now;
        prompt.UpdatedAt = now;
        _db.PromptVersions.Add(version);
        await _db.SaveChangesAsync();
        return ToVersionDto(version);
    }

    private async Task<Prompt> FindPromptAsync(string name)
    {
        var prompt = await _db.Prompts
            .Include(p => p.Tags)
            .FirstOrDefaultAsync(p => p.Name == name && !p.IsArchived);
        return prompt ?? throw new NotFoundException($"Prompt '{name}' was not found.");
    }

    private async Task<PromptVersion> FindVersionAsync(Prompt prompt, int versionNumber)
    {
        var version = await _db.PromptVersions
            .FirstOrDefaultAsync(v => v.PromptId == prompt.Id && v.VersionNumber == versionNumber);
        return version ?? throw new NotFoundException($"Version {versionNumber} of '{prompt.Name}' was not found.");
    }

    private async Task<PromptVersion> GetLatestVersionAsync(Guid promptId)
    {
        return await _db.PromptVersions
            .Where(v => v.PromptId == promptId)
            .OrderByDescending(v => v.VersionNumber)
            .FirstAsync();
    }

    private static bool IsSameContent(PromptVersion latest, CreateVersionDto dto)
    {
        return latest.Template == dto.Template
            && latest.SystemPrompt == dto.SystemPrompt
            && latest.Model == dto.Model
            && latest.Temperature.Equals(dto.Temperature);
    }

    private static PromptDetailDto ToDetailDto(Prompt prompt, PromptVersion latest)
    {
        var tags = prompt.Tags.Select(t => t.Name).OrderBy(t => t).ToList();
        return new PromptDetailDto(
            prompt.Name,
            prompt.Title,
            prompt.Description,
            tags,
            ToVersionDto(latest),
            TemplateRenderer.GetVariables(latest.Template),
            prompt.CreatedAt,
            prompt.UpdatedAt);
    }

    private static VersionDto ToVersionDto(PromptVersion version)
    {
        return new VersionDto(
            version.VersionNumber,
            version.Template,
            version.SystemPrompt,
            version.Model,
            version.Temperature,
            version.ChangeNote,
            version.CreatedAt);
    }
}

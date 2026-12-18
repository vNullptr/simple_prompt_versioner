using Microsoft.AspNetCore.Mvc;
using PromptVault.Api.Services;
using PromptVault.Shared.Dtos;

namespace PromptVault.Api.Controllers;

[ApiController]
[Route("api/prompts")]
public class PromptsController : ControllerBase
{
    private readonly PromptService _service;

    public PromptsController(PromptService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<PagedResult<PromptSummaryDto>> List(string? search, string? tag, int page = 1, int pageSize = 20)
    {
        return await _service.ListAsync(search, tag, page, pageSize);
    }

    [HttpPost]
    public async Task<ActionResult<PromptDetailDto>> Create(CreatePromptDto dto)
    {
        var prompt = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(Get), new { name = prompt.Name }, prompt);
    }

    [HttpGet("{name}")]
    public async Task<PromptDetailDto> Get(string name)
    {
        return await _service.GetAsync(name);
    }

    [HttpPut("{name}")]
    public async Task<PromptDetailDto> Update(string name, UpdatePromptDto dto)
    {
        return await _service.UpdateAsync(name, dto);
    }

    [HttpDelete("{name}")]
    public async Task<IActionResult> Archive(string name)
    {
        await _service.ArchiveAsync(name);
        return NoContent();
    }

    [HttpGet("{name}/versions")]
    public async Task<List<VersionDto>> GetVersions(string name)
    {
        return await _service.GetVersionsAsync(name);
    }

    [HttpGet("{name}/versions/{n:int}")]
    public async Task<VersionDto> GetVersion(string name, int n)
    {
        return await _service.GetVersionAsync(name, n);
    }

    [HttpPost("{name}/versions")]
    public async Task<ActionResult<VersionDto>> CreateVersion(string name, CreateVersionDto dto)
    {
        var version = await _service.CreateVersionAsync(name, dto);
        return CreatedAtAction(nameof(GetVersion), new { name, n = version.VersionNumber }, version);
    }

    [HttpPost("{name}/versions/{n:int}/restore")]
    public async Task<ActionResult<VersionDto>> Restore(string name, int n)
    {
        var version = await _service.RestoreAsync(name, n);
        return CreatedAtAction(nameof(GetVersion), new { name, n = version.VersionNumber }, version);
    }

    [HttpPost("{name}/preview")]
    public async Task<PreviewResultDto> Preview(string name, PreviewRequestDto dto)
    {
        return await _service.PreviewAsync(name, dto);
    }

    [HttpPost("{name}/run")]
    public async Task<RunResultDto> Run(string name, RunRequestDto dto)
    {
        return await _service.RunAsync(name, dto);
    }
}

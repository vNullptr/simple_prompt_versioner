using Microsoft.AspNetCore.Mvc;
using PromptVault.Api.Services;
using PromptVault.Shared.Dtos;

namespace PromptVault.Api.Controllers;

[ApiController]
[Route("api/tags")]
public class TagsController : ControllerBase
{
    private readonly TagService _service;

    public TagsController(TagService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<List<TagDto>> List()
    {
        return await _service.ListAsync();
    }
}

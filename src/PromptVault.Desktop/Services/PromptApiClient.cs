using System.Net.Http;
using System.Net.Http.Json;
using PromptVault.Shared.Dtos;

namespace PromptVault.Desktop.Services;

public class PromptApiClient
{
    private readonly HttpClient _http = new() { BaseAddress = new Uri("http://localhost:5080"), Timeout = TimeSpan.FromMinutes(5) };

    public Task<PagedResult<PromptSummaryDto>> GetPromptsAsync(string? search, string? tag)
    {
        var url = $"api/prompts?search={Uri.EscapeDataString(search ?? "")}&tag={Uri.EscapeDataString(tag ?? "")}&pageSize=100";
        return SendAsync<PagedResult<PromptSummaryDto>>(() => _http.GetAsync(url));
    }

    public Task<PromptDetailDto> GetPromptAsync(string name)
    {
        return SendAsync<PromptDetailDto>(() => _http.GetAsync($"api/prompts/{name}"));
    }

    public Task<PromptDetailDto> CreatePromptAsync(CreatePromptDto dto)
    {
        return SendAsync<PromptDetailDto>(() => _http.PostAsJsonAsync("api/prompts", dto));
    }

    public Task<PromptDetailDto> UpdatePromptAsync(string name, UpdatePromptDto dto)
    {
        return SendAsync<PromptDetailDto>(() => _http.PutAsJsonAsync($"api/prompts/{name}", dto));
    }

    public async Task ArchivePromptAsync(string name)
    {
        await SendAsync(() => _http.DeleteAsync($"api/prompts/{name}"));
    }

    public Task<List<VersionDto>> GetVersionsAsync(string name)
    {
        return SendAsync<List<VersionDto>>(() => _http.GetAsync($"api/prompts/{name}/versions"));
    }

    public Task<VersionDto> CreateVersionAsync(string name, CreateVersionDto dto)
    {
        return SendAsync<VersionDto>(() => _http.PostAsJsonAsync($"api/prompts/{name}/versions", dto));
    }

    public Task<VersionDto> RestoreVersionAsync(string name, int versionNumber)
    {
        return SendAsync<VersionDto>(() => _http.PostAsync($"api/prompts/{name}/versions/{versionNumber}/restore", null));
    }

    public Task<RunResultDto> RunAsync(string name, RunRequestDto dto)
    {
        return SendAsync<RunResultDto>(() => _http.PostAsJsonAsync($"api/prompts/{name}/run", dto));
    }

    public Task<List<TagDto>> GetTagsAsync()
    {
        return SendAsync<List<TagDto>>(() => _http.GetAsync("api/tags"));
    }

    private async Task<T> SendAsync<T>(Func<Task<HttpResponseMessage>> request)
    {
        var response = await SendAsync(request);
        var result = await response.Content.ReadFromJsonAsync<T>();
        return result ?? throw new ApiException("The API returned an empty response.");
    }

    private static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> request)
    {
        HttpResponseMessage response;
        try
        {
            response = await request();
        }
        catch (HttpRequestException)
        {
            throw new ApiException("Cannot reach the API.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("The request timed out.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new ApiException(await ReadErrorAsync(response));
        }
        return response;
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ApiProblem>();
            if (problem?.Errors is { Count: > 0 })
            {
                return string.Join(" ", problem.Errors.Values.SelectMany(messages => messages));
            }
            return problem?.Detail ?? problem?.Title ?? $"Request failed ({(int)response.StatusCode}).";
        }
        catch (System.Text.Json.JsonException)
        {
            return $"Request failed ({(int)response.StatusCode}).";
        }
    }
}

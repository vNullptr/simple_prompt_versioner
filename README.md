# PromptVault

A prompt library: store prompts with `{{variables}}`, organize them with tags, and every edit creates a new version you can open and restore.

WPF desktop app talking to an ASP.NET Core API over HTTP. See [SPEC.md](SPEC.md).

## Projects

- `src/PromptVault.Shared`: DTOs and `TemplateRenderer`, used by both apps
- `src/PromptVault.Api`: ASP.NET Core Web API, EF Core + PostgreSQL, Swagger
- `src/PromptVault.Desktop`: WPF app (WPF-UI, CommunityToolkit.Mvvm)

## Run it

Requires the .NET 8 SDK (or newer) and Docker.

```
docker run -d --name pv-db -e POSTGRES_PASSWORD=dev -p 5432:5432 postgres:16
dotnet tool restore
dotnet ef database update --project src/PromptVault.Api
dotnet run --project src/PromptVault.Api
```

The API listens on http://localhost:5080 and Swagger is at http://localhost:5080/swagger. On first start it seeds three prompts (`summarize`, `translate`, `extract-todos`).

Then, in a second terminal:

```
dotnet run --project src/PromptVault.Desktop
```

If port 5432 is already taken by a local PostgreSQL, map the container to another port (`-p 5433:5432`) and set `ConnectionStrings__Default` to `Host=localhost;Port=5433;Database=promptvault;Username=postgres;Password=dev` before running the two `dotnet` commands for the API.

## Shortcuts

- Ctrl+N: new prompt
- Ctrl+S: save (details, and a new version when the template, system prompt, model or temperature changed)
- Drag a tag from the sidebar onto a prompt card to add it
- Double-click a version in History to open it

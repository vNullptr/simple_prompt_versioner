# PromptVault

A small desktop app for keeping your AI prompts in one place. Write prompts with `{{variables}}`, organize them with tags, preview the result, and never lose an old version: every edit is saved as a new one you can open or restore.

Built as a demo project with a WPF desktop client and an ASP.NET Core API.

## Features

- Prompt templates with `{{variables}}` and a live preview
- Version history with restore
- Diff between a version and the previous one
- Run a prompt on a local model with [Ollama](https://ollama.com)
- Tags with drag and drop onto prompt cards
- Search and tag filtering
- REST API with Swagger docs

## Tech stack

- .NET 8
- ASP.NET Core Web API, EF Core, PostgreSQL
- Ollama with [OllamaSharp](https://github.com/awaescher/OllamaSharp)
- WPF with [WPF-UI](https://github.com/lepoco/wpfui) and [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)

## Project structure

```
src/
  PromptVault.Shared    DTOs and template rendering, used by both apps
  PromptVault.Api       Web API and database
  PromptVault.Desktop   WPF client
```

## Getting started

You need the .NET 8 SDK (or newer) and Docker.

Start the database and the API:

```
docker run -d --name pv-db -e POSTGRES_PASSWORD=dev -p 5432:5432 postgres:16
dotnet tool restore
dotnet ef database update --project src/PromptVault.Api
dotnet run --project src/PromptVault.Api
```

The API runs on http://localhost:5080 (Swagger at `/swagger`) and adds a few sample prompts on first start.

To use Run, have Ollama running with the model set on the prompt (the samples use `mistral`):

```
ollama pull mistral
```

Then start the desktop app in a second terminal:

```
dotnet run --project src/PromptVault.Desktop
```

If port 5432 is already in use, map the container to `5433:5432` and set `ConnectionStrings__Default` to `Host=localhost;Port=5433;Database=promptvault;Username=postgres;Password=dev` before running the API.

## Shortcuts

| Key | Action |
|---|---|
| Ctrl+N | New prompt |
| Ctrl+S | Save |
| Double-click a version | Open it |
| Drag a tag onto a card | Add the tag |

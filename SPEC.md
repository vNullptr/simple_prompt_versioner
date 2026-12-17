# PromptVault — build spec

Dec 16, 2026 · @Ryn

## Overview

PromptVault is a prompt library: you store prompts with `{{variables}}`, organize them with tags, and every edit creates a new version you can open and restore. It is a WPF desktop app talking to an ASP.NET Core API over HTTP. Running prompts against an LLM is an extra, built only if the MVP is done early.

The deadline is 2 days, so the scope is cut hard. A small app that works fully and that you can explain line by line beats a big app that half works.

**In scope (must work at the demo)**

- Prompt CRUD: create, list, search, edit, archive
- Tags: add and remove tags (including by drag and drop), filter the list by tag
- Automatic versioning: history, open any version, restore an old one
- Variable detection and a live preview that fills the variables as you type (no LLM)
- A WPF desktop app with a modern Fluent look, plus Swagger for the API

**Extras, in this order (only once the MVP works)**

- E1: compare two versions side by side
- E2: run prompts on Ollama and log every run (see the last section)
- E3: rate runs and show per-version stats
- E4: Docker Compose for the whole stack, API keys
- Never in this project: user accounts, streaming, several LLM providers

## Tech stack

Everything is standard Microsoft tooling, with the local LLM left for extra E2. No library is there just to look impressive.

| Piece | Choice | Why |
| --- | --- | --- |
| Runtime | .NET 8 (`net8.0` for the API, `net8.0-windows` for the desktop app) | LTS, and WPF runs on it |
| Backend | ASP.NET Core Web API (controllers) | What the course covered, Swagger out of the box |
| Database | PostgreSQL 16 in Docker | Real SGBD, one `docker run` to start. SQL Server LocalDB works too: only the EF provider line changes |
| ORM | EF Core + Npgsql provider, code-first migrations | Schema lives in C#, migrations are versioned in Git |
| Desktop UI | WPF (XAML) | The .NET GUI technology from the course: data binding, styles, events |
| UI theme | WPF-UI (NuGet `WPF-UI`) | Windows 11 Fluent look (rounded cards, Mica background, dark mode) with almost no extra code |
| MVVM | CommunityToolkit.Mvvm | `[ObservableProperty]` and `[RelayCommand]` remove the boilerplate, so ViewModels stay short and readable |
| API calls | `HttpClient` + `System.Net.Http.Json` | `GetFromJsonAsync` / `PostAsJsonAsync`, no extra library |
| Shared code | A `PromptVault.Shared` class library | DTOs and `TemplateRenderer` are written once and used by both the API and the desktop app |
| Tests (optional) | xUnit | `TemplateRenderer` tests, the easiest code to test |
| AI (extra E2 only) | Ollama + `mistral`, called with `HttpClient` behind an `ILlmClient` interface | Not installed or coded for the MVP |

**Why WPF and not React/Electron:** the grade is about .NET, including its GUI. React or Electron would move half the project out of C#. WPF with a Fluent theme looks modern enough for a demo and keeps every line in a language you can defend.

## Architecture

*Diagram: The desktop app only talks to the API; only the API touches the database (architecture · Web, Infrastructure, Core)*

Controllers stay thin and every rule lives in the services. The desktop app never touches the database: it only calls the API, so anything the app can do, Swagger can do too. The dashed line shows that both apps reference Shared. With extra E2, an OllamaLlmClient is added next to AppDbContext.

## Data model

The MVP has three tables plus one join table: Prompt, PromptVersion, Tag and PromptTag. A Prompt has many immutable PromptVersions, so history never lies. The Run table is only added with extra E2.

*Diagram: Every run points to the exact version it used (database schema · 5 tables)*

Prompt and Tag are many-to-many through PromptTag; everything else is one-to-many.

### Prompt

The stable identity of a prompt. Its content lives in versions.

| Column | Type | Rules |
| --- | --- | --- |
| Id | Guid | PK |
| Name | string(64) | Unique, slug format `^[a-z0-9-]+$` (e.g. `summarize-email`). This is what the API uses |
| Title | string(120) | Required, human name |
| Description | string(500)? | Optional |
| IsArchived | bool | Soft delete: archived prompts are hidden and cannot run |
| CreatedAt / UpdatedAt | DateTime (UTC) | Set by the service, never by the client |

### PromptVersion

One snapshot of the prompt. **Never updated after insert.**

| Column | Type | Rules |
| --- | --- | --- |
| Id | Guid | PK |
| PromptId | Guid | FK → Prompt, cascade delete |
| VersionNumber | int | 1, 2, 3… Unique together with PromptId |
| Template | text | Required, contains `{{variables}}` |
| SystemPrompt | text? | Optional system message |
| Model | string(64) | e.g. `mistral` |
| Temperature | double | 0.0 to 2.0, default 0.7 |
| ChangeNote | string(200)? | “Shorter output”, “Restored from v2” |
| CreatedAt | DateTime (UTC) |  |

**Active version = the highest VersionNumber.** Restoring v2 creates v4 as a copy of v2. This avoids a circular foreign key and keeps history append-only, like a git revert.

Variables are **not stored**: they are parsed from the template when needed. Stored data that can be derived goes stale.

### Run (extra E2 only)

Not part of the MVP: create this table and its migration only when you build E2. One execution of one version; failed runs are saved too.

| Column | Type | Rules |
| --- | --- | --- |
| Id | Guid | PK |
| PromptVersionId | Guid | FK → PromptVersion, restrict delete |
| Variables | jsonb | The input values, e.g. `{"text": "...", "lang": "fr"}` |
| RenderedPrompt | text | The final text sent to the model |
| Output | text? | Null when failed |
| Status | enum (Success, Failed) | Stored as string |
| ErrorMessage | string(500)? | Filled when failed |
| LatencyMs | int | Measured with `Stopwatch` |
| PromptTokens / OutputTokens | int? | From Ollama’s `prompt_eval_count` / `eval_count` |
| Rating | int? | 1 to 5, set later by the user |
| Source | enum (Playground, Api) | Stored as string |
| CreatedAt | DateTime (UTC) | Indexed (history is sorted by it) |

### Tag and PromptTag

Tag: `Id`, `Name` (string(32), unique, lowercase). PromptTag: `PromptId` + `TagId` as composite PK. This is your many-to-many relation; EF Core can manage the join table for you.

### Indexes and constraints

- Unique: `Prompt.Name`, `Tag.Name`, `(PromptVersion.PromptId, VersionNumber)`
- Index: `Prompt.UpdatedAt` (the list is sorted by it). EF Core indexes foreign keys by itself
- Check constraint: `Temperature BETWEEN 0 AND 2`
- With E2 only: indexes on `Run.PromptVersionId` and `Run.CreatedAt`, check `Rating BETWEEN 1 AND 5`
- Seed data: 3 prompts (`summarize`, `translate`, `extract-todos`), with 2 versions each and a few tags, so the demo starts with content

## Features

Four MVP features. Each one is done only when its “Done when” line is true in the running app.

| # | Feature | Done when |
| --- | --- | --- |
| F1 | Prompt CRUD | You can create a prompt (with its first version), list it (paged, newest update first), search by name or title, edit title and description, archive it. Duplicate `Name` returns 409 |
| F2 | Tags | Tags are added or removed when creating or editing a prompt. A new tag is created on first use and stored lowercase. The list filters by tag. `GET /api/tags` returns every tag with its prompt count |
| F3 | Versioning | Changing template, system prompt, model or temperature creates a new version with an optional change note. Editing title, description or tags creates none. History lists versions newest first, any version can be opened, and “Restore v2” creates a new version copied from v2 |
| F4 | Variables + preview | The editor lists the variables found in `{{ }}`. Preview fills them and shows the final prompt text. A missing variable returns 400 with the missing names. No LLM involved |

**Extras, only after F1–F4 work:**

| # | Extra | What it adds |
| --- | --- | --- |
| E1 | Compare versions | Two versions’ templates side by side, changed lines highlighted. Pure versioning, no AI, about 1 h |
| E2 | Run prompts | Run table, Ollama call, run history. Everything is in the last section, “Extra E2: running prompts” |
| E3 | Rating + stats | Rate runs 1–5, per-version run count, success rate, latency, average rating. Needs E2 |
| E4 | Packaging | Docker Compose for the whole stack, API keys stored hashed |

## Desktop app (WPF)

One main window with three columns, plus two small dialogs. It follows MVVM: XAML views bind to ViewModels, and ViewModels call `PromptApiClient`. Nothing in the app talks to the database.

### Screens

| Area | What it shows |
| --- | --- |
| Left sidebar | Search box, tag list with prompt counts, light/dark toggle |
| Middle column | Prompt cards: title, name, tags, “updated 2 h ago”. Archived prompts are hidden |
| Right column, Edit tab | Title, description, tags, template (monospace), detected variables as chips, one input per variable, live preview of the final text, change note, Save |
| Right column, History tab | Versions newest first (number, date, change note), Open and Restore buttons |
| New prompt dialog | Name, title, first template. Invalid name shown inline before sending |
| Version window | Read-only view of an old version’s template and settings |

Errors and confirmations appear in a snackbar at the bottom (“Saved as v3”, “Cannot reach the API”).

### Interactions to showcase

The rule: **commands for actions that change data, code-behind events only for pure UI gestures** (drag, double-click), and those handlers immediately call the ViewModel.

| Interaction | How it works | Where |
| --- | --- | --- |
| Click Save, New, Archive, Restore | `[RelayCommand]` async methods bound with `Command="{Binding ...}"` | ViewModels |
| Ctrl+S saves, Ctrl+N opens New prompt | `KeyBinding` in `Window.InputBindings` | MainWindow.xaml |
| Typing in the template | Binding with `UpdateSourceTrigger=PropertyChanged`; `OnTemplateChanged` re-detects variables and refreshes the preview with `TemplateRenderer` | EditorViewModel |
| Typing in the search box | Same binding, then a 300 ms delay before calling the API so it does not fire on every key | MainViewModel |
| Selecting a prompt card | `SelectedItem` binding; `OnSelectedPromptChanged` loads its details | MainViewModel |
| Dragging a tag onto a prompt card | `MouseMove` starts `DragDrop.DoDragDrop`; the card has `AllowDrop` and a `Drop` handler that calls `AddTagAsync` | MainWindow.xaml.cs |
| Double-clicking a version | `MouseDoubleClick` opens the Version window | MainWindow.xaml.cs |
| Window opening | `Loaded` event runs the first `LoadAsync` | MainWindow.xaml.cs |
| Archive or Restore | A Yes/No confirmation before the call | ViewModels |
| Theme toggle | `Click` applies the light or dark theme | MainWindow.xaml.cs |

### WPF concepts this covers

- Data binding (one-way and two-way) and `INotifyPropertyChanged` through `ObservableObject`
- `ObservableCollection` for lists that update the UI by themselves
- `DataTemplate` for prompt cards and tag chips
- Styles and resources in `App.xaml`
- Value converters: date to “2 h ago”, bool to `Visibility`
- `async`/`await` in commands, with an `IsBusy` flag that shows a progress ring

## Code style

These rules apply to every file, backend and desktop. The goal is code that reads like a careful student wrote it, so every line can be explained.

- No comments, no `///` XML doc comments, no `#region`. Names carry the meaning.
- Short methods, one class per file, file-scoped namespaces, `var` when the type is obvious.
- No interface or abstraction with a single use (the only exception is `ILlmClient`, in E2).
- No library beyond the ones in Tech stack.
- Plain and consistent over clever: no reflection, no generic base classes, no LINQ chains longer than about 4 calls.

## API endpoints

Prompts are addressed by `name` (the slug), not by Guid, so URLs stay readable. All errors use the ProblemDetails JSON format.

| Method | Route | Body / query | Returns |
| --- | --- | --- | --- |
| GET | `/api/prompts` | `?search=&tag=&page=1&pageSize=20` | 200, paged list of `PromptSummaryDto` |
| POST | `/api/prompts` | `CreatePromptDto` (name, title, description, tags, template, systemPrompt, model, temperature) | 201 + Location header, 409 if name taken |
| GET | `/api/prompts/{name}` |  | 200 `PromptDetailDto` (tags, latest version, detected variables), 404 |
| PUT | `/api/prompts/{name}` | `UpdatePromptDto` (title, description, tags) | 200. Metadata and tags only, no new version |
| DELETE | `/api/prompts/{name}` |  | 204. Sets `IsArchived = true` |
| GET | `/api/prompts/{name}/versions` |  | 200, list of `VersionDto`, newest first |
| GET | `/api/prompts/{name}/versions/{n}` |  | 200 one `VersionDto`, 404 |
| POST | `/api/prompts/{name}/versions` | `CreateVersionDto` (template, systemPrompt, model, temperature, changeNote) | 201, the new version |
| POST | `/api/prompts/{name}/versions/{n}/restore` |  | 201, the new version copied from n |
| POST | `/api/prompts/{name}/preview` | `PreviewRequestDto` (`variables` dictionary, optional `versionNumber`) | 200 `{ renderedPrompt }`, 400 with missing variables |
| GET | `/api/tags` |  | 200, all tags with prompt count |

The run, history, rating and stats endpoints belong to extras E2 and E3 and are listed in the last section.

### Template rendering rules

- Variable syntax: `{{name}}`, spaces allowed inside the braces (`{{ name }}`).
- Regex: `\{\{\s*([a-zA-Z_][a-zA-Z0-9_]*)\s*\}\}`
- `GetVariables(template)` returns the distinct names, in order of first appearance.
- `Render` replaces every occurrence. Values are inserted as-is, never evaluated.
- Missing value → error. Extra values → ignored. Empty string is a valid value.
- `TemplateRenderer` is a pure static class with no database and no HTTP, so it is the easiest thing to unit test.

### Error mapping (one global handler)

| Exception | HTTP status |
| --- | --- |
| `NotFoundException` | 404 |
| `MissingVariablesException`, validation errors | 400 |
| `ConflictException` (duplicate name) | 409 |
| `LlmUnavailableException` (E2 only) | 502 |
| Anything else | 500, details logged, generic message returned |

Controllers never return entities: they return DTOs (C# `record` types). This keeps the database shape private and avoids JSON cycles between Prompt and PromptVersion.

## Solution structure

Three projects plus optional tests. Api and Desktop both reference Shared and never each other: they only meet over HTTP.

```
PromptVault/
├─ PromptVault.sln
├─ SPEC.md                          # this document, exported to Markdown
├─ src/
│  ├─ PromptVault.Shared/           # class library, no NuGet packages
│  │  ├─ Dtos/                      # records used on both sides of the HTTP call
│  │  └─ TemplateRenderer.cs
│  ├─ PromptVault.Api/              # ASP.NET Core Web API
│  │  ├─ Entities/                  # Prompt, PromptVersion, Tag
│  │  ├─ Data/AppDbContext.cs
│  │  ├─ Data/SeedData.cs
│  │  ├─ Migrations/
│  │  ├─ Services/PromptService.cs  # CRUD + versioning + preview
│  │  ├─ Services/TagService.cs
│  │  ├─ Exceptions/                # NotFound, Conflict, MissingVariables
│  │  ├─ Controllers/               # PromptsController, TagsController
│  │  ├─ ExceptionHandler.cs
│  │  ├─ Program.cs
│  │  └─ appsettings.json           # ConnectionStrings:Default
│  └─ PromptVault.Desktop/          # WPF, net8.0-windows
│     ├─ App.xaml(.cs)              # theme, styles, creates the ApiClient
│     ├─ MainWindow.xaml(.cs)       # 3 columns, drag & drop, shortcuts
│     ├─ Views/NewPromptDialog.xaml, VersionWindow.xaml
│     ├─ ViewModels/                # MainViewModel, EditorViewModel, PromptCardViewModel
│     ├─ Services/PromptApiClient.cs
│     └─ Converters/                # RelativeTimeConverter, BoolToVisibilityConverter
└─ tests/
   └─ PromptVault.Tests/            # optional: TemplateRendererTests.cs

Added with E2: Entities/Run.cs, ILlmClient + OllamaLlmClient, RunService,
RunsController, a Run tab in the editor.
```

The desktop app creates one `PromptApiClient` in `App.xaml.cs` and passes it to `MainViewModel`. No dependency-injection container on the desktop side: for one window, constructor passing is easier to explain.

## Build plan: two Claude Code prompts

Prompt 1 builds the backend, prompt 2 builds the desktop app. After each one, run it, commit to Git, then fix what’s off with short follow-up prompts.

Put this doc in the repo as `SPEC.md` (export it to Markdown) before starting. Both prompts point to it.

### Setup (run these yourself)

```
docker run -d --name pv-db -e POSTGRES_PASSWORD=dev -p 5432:5432 postgres:16
dotnet tool install --global dotnet-ef
```

- `docker run -d`: starts a container in the background (`-d` = detached). `--name pv-db` names it so you can `docker stop pv-db` later. `-e POSTGRES_PASSWORD=dev` sets the password the Postgres image requires. `-p 5432:5432` maps your PC’s port to the container’s port. `postgres:16` is the image and version.
- `dotnet tool install --global dotnet-ef`: installs the EF Core command-line tool for your user (`--global`), which gives you the `dotnet ef` command for migrations.

### Prompt 1: backend

```
Read SPEC.md fully. Build the MVP backend only (F1-F4), no extras (E1-E4).
Follow the "Code style" section strictly: no comments at all.

Create PromptVault.sln with src/PromptVault.Shared (class library) and
src/PromptVault.Api (ASP.NET Core Web API with controllers), as in
"Solution structure". Api references Shared. Target net8.0.

Shared: the DTO records for every endpoint in "API endpoints" and
TemplateRenderer following "Template rendering rules".

Api: the entities Prompt, PromptVersion, Tag and the Prompt-Tag many-to-many
from "Data model" (not Run), AppDbContext with Npgsql and every unique index
and check constraint listed, configured in OnModelCreating. SeedData with the
3 seed prompts. PromptService and TagService implementing F1-F4 exactly as the
"Done when" column says. PromptsController and TagsController for every MVP
endpoint. The exceptions and one exception handler that follows "Error
mapping" with ProblemDetails. Swagger in Development. Fixed URL
http://localhost:5080 in launchSettings.json.

Do not create or run migrations: when done, give me the commands.
```

Then create the database and run the API:

```
dotnet ef migrations add Initial --project src/PromptVault.Api
dotnet ef database update --project src/PromptVault.Api
dotnet run --project src/PromptVault.Api
```

- `dotnet ef migrations add Initial`: compares your entities to the last migration and writes a new migration class named `Initial`. `--project` says which project holds the DbContext.
- `dotnet ef database update`: applies every migration not yet applied to the database.
- `dotnet run --project ...`: builds and starts that project. Open `http://localhost:5080/swagger` and test every endpoint, including the errors (duplicate name, unknown prompt, missing variable).

### Prompt 2: desktop app

```
Read SPEC.md fully. Build src/PromptVault.Desktop as described in "Desktop app
(WPF)", MVP only. Follow "Code style" strictly: no comments at all.

WPF project targeting net8.0-windows, referencing PromptVault.Shared. NuGet:
WPF-UI and CommunityToolkit.Mvvm only. Use a FluentWindow with the Mica
background and a light/dark toggle.

PromptApiClient wraps HttpClient with base address http://localhost:5080 and
uses GetFromJsonAsync / PostAsJsonAsync / PutAsJsonAsync with the Shared DTOs.
When the API returns ProblemDetails or is unreachable, show its message in the
snackbar instead of crashing.

Implement every row of "Screens" and every row of "Interactions to showcase",
using commands for data actions and code-behind only for drag & drop,
double-click, Loaded and the theme toggle. Put shared styles in App.xaml.
Add the solution reference and tell me how to start both projects.
```

Start the API first, then `dotnet run --project src/PromptVault.Desktop`. In Visual Studio, you can instead set both as startup projects (right-click the solution, Configure Startup Projects, Multiple).

### Follow-up prompts that help

- *“Remove anything in the code that SPEC.md does not ask for.”*
- *“Explain MainWindow.xaml.cs line by line.”*
- *“Drag and drop doesn’t work: when I drop a tag on a card, X happens. Fix only that.”*
- *“Add the optional tests project with TemplateRenderer tests.”*

### Understand before the demo

- **Backend:** why services are Scoped, why DTOs instead of entities, how a new version number is computed, what the unique index protects, what the migration file contains.
- **Desktop:** how a binding finds its property (`DataContext`), what `[ObservableProperty]` and `[RelayCommand]` generate for you, how `OnTemplateChanged` gets called, the full drag & drop path (`MouseMove` → `DoDragDrop` → `Drop` → ViewModel), why `await` keeps the window responsive.

## Demo and defense

A 5-minute demo that shows every must-have feature in order, then the questions most likely to come up.

### Demo script

1. Open the desktop app: prompt cards from the seed data. Type in search, then click a tag to filter.
2. Select `summarize`: tags, detected variables, template.
3. Type values in the variable inputs: the preview updates live. Add a new `{{tone}}` in the template: a new input appears.
4. Drag a tag from the sidebar onto a card: the tag is added.
5. Press Ctrl+S with a change note: “Saved as v2”. Open the History tab, double-click v1.
6. Restore v1: confirm, it becomes v3. Explain why history is append-only.
7. Stop the API and click something: the snackbar says it can’t reach the API, the app doesn’t crash.
8. Show Swagger and the tables, including PromptTag, in pgAdmin or DBeaver.
9. Toggle dark mode to finish.

### Questions to prepare

| Question | Short answer |
| --- | --- |
| Why does the desktop app call an API instead of the database? | One place owns the rules and the data. Any other client (web, mobile, Swagger) gets the same behaviour, and the DB password never leaves the server |
| What is MVVM? | The View (XAML) only displays and binds. The ViewModel holds state and commands, with no reference to the UI. That makes the logic testable and the XAML replaceable |
| How does the UI update when a property changes? | `ObservableObject` raises `PropertyChanged`; the binding listens and refreshes the control |
| Why are drag & drop handlers in code-behind? | They are pure UI gestures with mouse coordinates and visual elements. The handler only reads the dropped tag and calls the ViewModel |
| Why `async` commands? | The UI thread keeps drawing while waiting for HTTP, so the window never freezes |
| What is shared between the two apps? | The DTOs and `TemplateRenderer`, in PromptVault.Shared: the live preview and the API use the same code |
| Why not update a version in place? | Anything referring to an old version would silently change meaning. Append-only keeps history true |
| Why a Tag table instead of a text column? | No duplicate spellings, rename once, filter with an index. Many-to-many through PromptTag |
| How do you prevent duplicate version numbers? | Unique index on (PromptId, VersionNumber); a race throws instead of corrupting data |

## Extra E2: running prompts

Build this only once the MVP works. It adds the Run table (see Data model), an ILlmClient and one method: `RunService.RunAsync(name, request, source)`. A run is always saved, even when the LLM fails.

1. Load the prompt by `name`. Not found or archived → `NotFoundException` (404).
2. Pick the version: `request.VersionNumber` if given, else the highest one.
3. Render the template with `TemplateRenderer.Render(template, variables)`. Missing variables → `MissingVariablesException` (400) listing them. Nothing is saved: this is a client mistake, not a run.
4. Start a `Stopwatch`.
5. Call `ILlmClient.CompleteAsync(model, systemPrompt, renderedPrompt, temperature)` with a 60-second timeout.
6. Stop the stopwatch.
7. Build the `Run` row: Success with output and tokens, or Failed with the error message.
8. `SaveChangesAsync()`.
9. Success → return `RunResultDto` (200). Failed → throw `LlmUnavailableException`; the global handler returns 502 with the run id.

### The Ollama call

`OllamaLlmClient` implements `ILlmClient` and sends `POST http://localhost:11434/api/chat` with `model`, `messages` (system + user), `stream: false` and `options.temperature`. From the response it reads `message.content`, `prompt_eval_count` and `eval_count`. The base URL comes from `appsettings.json` (`Ollama:BaseUrl`), never hardcoded.

Register it with `builder.Services.AddHttpClient<ILlmClient, OllamaLlmClient>()`. That gives you a correctly managed `HttpClient` through dependency injection.

### E2 endpoints

| Method | Route | Body / query | Returns |
| --- | --- | --- | --- |
| POST | `/api/prompts/{name}/run` | `RunRequestDto` (`variables`, optional `versionNumber`) | 200 `RunResultDto`, 400 missing variables, 502 LLM error |
| GET | `/api/prompts/{name}/runs` | `?version=&page=1&pageSize=20` | 200, paged `RunDto` |
| PATCH | `/api/runs/{id}/rating` (E3) | `{ "rating": 4 }` | 204, 400 if not 1–5 |
| GET | `/api/prompts/{name}/stats` (E3) |  | 200, one `VersionStatsDto` per version |

### E2 setup and prompt

Run `ollama pull mistral` first: it downloads the Mistral model locally (about 4 GB).

```
Read SPEC.md. Extra E2 only. Add the Run entity and its configuration from
"Data model", then tell me the migration command. Implement ILlmClient and
OllamaLlmClient ("The Ollama call") registered with AddHttpClient and a 60 s
timeout, and RunService following the 9 steps of "Extra E2: running prompts"
exactly. Add the run and runs endpoints, and a Run tab in the desktop editor with the run history.
A failed LLM call must still save a Failed run.
```

Test it: run a prompt, then stop Ollama and run again. You should get a 502 and a Failed row in the database.

**Understand before moving on:** `async`/`await` and why every DB and HTTP call is awaited, and why the interface makes the LLM swappable and testable with a fake.

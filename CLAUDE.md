# CLAUDE.md

Guidance for AI coding agents working in this repository.

## Project

StoryBoardGenerator turns stories into illustrated storyboards. ASP.NET Core (.NET 10) Razor Pages app, EF Core + SQLite, OpenAI Images API. This is a learning project: the owner must understand and be able to explain every change.

## Layout

```
Program.cs                 DI registration, DB creation, request pipeline
Services/StoryBoardService.cs   Orchestration: split -> generate images -> save
Services/SceneSplitter/    ISceneSplitter + RuleSplitGenerator (rule-based)
Services/ImageGenerator/   IImageGenerator + OpenAiImageGenerator / PlaceholderImageGenerator
Models/                    Story, Scene (one-to-many)
Data/AppDbContext.cs       EF Core model configuration
Pages/                     Razor Pages: Index (create), Stories/Details, Gallery
StoryBoardGenerator.Tests/ xUnit tests (currently nested inside the app folder - see below)
Agents/                    Python test generation agent (separate from the .NET app)
docs/                      PRDs per version (v0, v1, v2) and agent docs
```

Known issue: `StoryBoardGenerator.Tests/` sits inside the app project folder. `DefaultItemExcludes` in `StoryBoardGenerator.csproj` keeps the test sources out of the app build. Planned fix: move to `src/` + `tests/` with a `.sln`.

## Commands

```bash
dotnet build
dotnet run                                   # http://localhost:5088
dotnet test StoryBoardGenerator.Tests        # run unit tests
dotnet user-secrets set "OpenAI:ApiKey" "..." # local API key, never commit it
```

Test generation agent (from `Agents/`):

```bash
pip install -r test_generation/requirements.txt
python -m test_generation.main   # targets come from test_generation/targets.json; needs ANTHROPIC_API_KEY in .env
```

The agent writes only to `StoryBoardGenerator.Tests/Generated/` and overwrites files there. Do not edit those files by hand. It stops if that folder has uncommitted changes.

## Rules

- Work on a branch and open a pull request. Never commit directly to `main`.
- Keep changes small: one issue per branch.
- When a task involves a design choice (library, data model, project structure, public API names, new dependencies), present 2-3 options with tradeoffs and wait for the owner's decision. Do not pick one yourself.
- Before writing code, state the plan in a few lines and wait for approval. After the change, explain what changed and why, so the owner can review and explain it in an interview.
- Prefer the existing patterns: interfaces for replaceable services, constructor injection, async with `CancellationToken`.
- Do not call real image or LLM APIs in unit tests; use `PlaceholderImageGenerator` or fakes.
- Never commit secrets, API keys, `wwwroot/uploads/` or the SQLite database file.
- Keep Razor Pages working until the React frontend reaches parity (#15).
- Update `docs/` when behaviour or plans change.

## C# work: the owner writes the code

For changes to the .NET app (not the Python agent), the owner is learning by doing:

- Do not write the implementation. Explain the concepts, point to the files involved, and review the owner's code.
- When the owner is stuck, give a hint or a small, generic example first, not the full solution. Write code only when explicitly asked.
- After each change, suggest 2-3 questions an interviewer might ask about it.

## Roadmap

See the Roadmap section in `README.md` and the GitHub Issues.

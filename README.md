# StoryBoard Generator

**Work in progress** — a personal ASP.NET Core application that turns short stories into illustrated storyboards using AI-generated images.

## What it does

1. Enter a story title and story text.
2. Split the text into scenes using a rule-based scene splitter.
3. Generate an illustration for each scene using the OpenAI Images API.
4. Store story and scene metadata in SQLite, and save generated images locally.
5. Browse saved stories and their illustrations in a gallery.

The current scene splitter uses paragraph breaks (or sentences when appropriate) and supports up to eight scenes per story.

## Tech stack

- C# / .NET 10
- ASP.NET Core Razor Pages
- Entity Framework Core with SQLite
- OpenAI Images API
- Dependency injection and `HttpClient`

## Architecture

The application separates story orchestration, scene splitting, and image generation into services. The `ISceneSplitter` and `IImageGenerator` interfaces make these responsibilities replaceable.

This is an evolving learning project, not a production-ready service.

## Run locally

**Prerequisites:** .NET 10 SDK and an OpenAI API key. Generating images uses the OpenAI API and may incur charges.

```bash
git clone https://github.com/mcyuune/StoryBoardGenerator.git
cd StoryBoardGenerator
dotnet restore
dotnet user-secrets set "OpenAI:ApiKey" "YOUR_OPENAI_API_KEY"
dotnet run
```

Open **http://localhost:5088** in your browser (using the repository's development launch profile).

The SQLite database is created automatically on startup. Generated images are saved locally under `wwwroot/uploads/`.

**Security:** Never commit API keys or other secrets. The example above uses .NET User Secrets for local development.

## Current limitations

- Scene splitting is rule-based, not AI-powered.
- Illustration generation happens as part of story creation.
- Images and the SQLite database are stored locally.
- The interface and workflow are still being developed.

## Roadmap

Planned order of work:

1. **Test generation agent** — finish a small MVP and freeze it; move to a `src/` + `tests/` solution layout.
2. **REST API** — expose the existing services over ASP.NET Core HTTP endpoints ([#15](https://github.com/mcyuune/StoryBoardGenerator/issues/15)).
3. **Background illustration generation** — queue scene jobs (`System.Threading.Channels`) with per-scene status and retry, so the user no longer waits for every image.
4. **React + TypeScript frontend** — migrate the existing pages; Razor Pages stay until parity.
5. **LLM visual prompts** — generate a structured visual prompt for each scene.
6. **Load Project** — upload a full book or a single chapter, with automatic chapter splitting.
7. **Characters** — AI character extraction, character sheets, and reference-based consistency across scenes.
8. **Later** — AI Art Director style studio, RabbitMQ and Docker, cloud deployment.

See [`docs/`](docs/) for product requirements per version and the repository's GitHub Issues for ongoing work.

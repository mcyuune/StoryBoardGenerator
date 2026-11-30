# V0 — Story to Storyboard
Status: Draft — current prototype and proposed hardening

## Product goal
Turn a short written story into sequential illustrated scenes, as an intermediate creative artifact between prose and a professional animation storyboard.

## Current functionality
- Enter a title and story text.
- Split text using rules (paragraphs or sentences, capped at eight scenes).
- Generate one illustration per scene through OpenAI Images API.
- Store stories and scenes in SQLite and images on the local filesystem.
- View the resulting story and illustrations.

## End-to-end workflow diagram

```mermaid
flowchart TD
 A["Enter title and short story"] --> B["Create story"]
 B --> C["Rule-based paragraph or sentence splitting"]
 C --> D["Up to 8 ordered scenes"]
 D --> E["Persist story and scenes in SQLite"]
 E --> F["Generate illustration for next scene via OpenAI Images API"]
 F --> G["Save image locally"]
 G --> H{"More scenes?"}
 H -->|Yes| F
 H -->|No| I["Display story and illustrated scenes"]
```

Current prototype happy path; partial failure handling remains an open question.

## Technical baseline
ASP.NET Core Razor Pages, C#, EF Core, SQLite, dependency injection, typed HttpClient and local image storage. Image generation currently runs sequentially within the create workflow and receives scene captions.

## Frontend migration — V0 completion
Move the existing short-story workflow to React + TypeScript backed by ASP.NET Core REST-style HTTP APIs ([#15](https://github.com/mcyuune/StoryBoardGenerator/issues/15)). Start with story listing, then migrate story creation, detail and illustration generation using the existing services and persistence. Establish baseline regression tests (#4) before significant changes; full AI test automation (#17) is not a prerequisite. Keep Razor Pages functional during migration and defer removal until parity is verified. Preserve existing data and images, and provide loading and error states (#5). Progressive image results (#6) remain a separate improvement.

## Proposed completion criteria
- Clear README and safe public repository (after secret/history review).
- Resolve dependency security warnings.
- Automated tests for splitting and story creation with a fake image generator.
- Document configuration and failure behavior.
- Demonstrate a complete short-story workflow through the React UI and ASP.NET Core APIs.
- Existing stories and images remain accessible and regression tests pass.

## Out of scope
Book ingestion, character extraction, character sheets, distributed processing and production cloud deployment.

## Learning goals
DI and service lifetimes, async/await, ASP.NET Core request pipeline, REST API design, React and TypeScript fundamentals, Options Pattern, EF Core and testing.

## Open questions
How should partial generation failures be represented? Which prototype improvements should be completed before V1?

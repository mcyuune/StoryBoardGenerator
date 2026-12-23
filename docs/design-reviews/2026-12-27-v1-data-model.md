# Design review: V1 part A — one chapter to storyboard

- **Date:** 2026-12-27
- **Status:** Pending
- **Related:** [V1 PRD, delivery phases](../v1-mvp/PRD.md), #3 (chapters), #36 (Load Project, first part), #33 (REST API), #29 (AI scene segmentation), #13 (illustrations for a chapter)

## 1. The question

**Product context.** StoryBoardGenerator creates a storyboard as an artistic translation of a book. It is an intermediate step between a book that exists only as text and a formal storyboard that will later become an animation.

**Goal of this step (V1 part A).** A user creates a new story by uploading a chapter. The chapter is split into scenes, each scene is sent to the image generator, and the story, chapter, scenes and images are saved.

**In scope**
- Create a new story by uploading one chapter as a `.txt` file.
- Split the chapter into ordered scenes.
- Generate one image per scene.
- Save the story, chapter and scenes in the database.
- If the image for a scene fails, mark that scene as failed and still return the other scenes.
- Read a story with its chapter, scenes and images.

**Out of scope for this step**
- Adding more chapters to an existing story. This is planned, so the design should allow it.
- Reviewing or editing scenes before generating images.
- Characters, places, character sheets and art style (part B).
- Queue, background processing, retries, whole-book upload and chapter splitting (part C).
- New UI (part D).
- File formats other than `.txt`.

**Constraints**
- REST API only. The Razor Pages keep working but get no new features.
- ASP.NET Core (.NET 10), EF Core and SQLite.
- Reuse the existing abstractions where they fit: `ISceneSplitter`, `IImageGenerator`.
- Image generation may run inside the request in this step, because only one chapter is processed at a time. The queue comes in part C.

**Open questions for the proposals**
1. **Data model:** which entities and relations (`Story` → `Chapter` → `Scene`?), and how a scene's status (for example pending, done, failed) is stored.
2. **What goes to the image generator:** the scene's raw text, or a clear visual description derived from it (for example by an LLM)? If derived, which service owns that step?
3. **Images:** stored as files with a path in the database, or in the database itself?
4. **Services:** what each one receives, returns, and does on failure.
5. **REST endpoints:** which endpoints these user actions need, with request and response shapes.

## 2. Owner proposal

_Written before reading the agent proposals._
id will be guides to have unique identifications 
story model - holds id, title, chapters (list), creation date
chapter model -> holds id, story id, title, text, scenes (list), creation date
scene model -> holds id, chapter id, story id, sequence id in chapter, caption, summarize, image path, creation date, status (new, in process, done successfully, failed, failed with retries exceeded)

a story service wrapped with rest api -> read story by guid, create story(will upload one chapter) - failure will return failure code and delete from db
a scene splitter service not exposed to rest, gets a chapter and split it into different scenes. - failure will prevent the request from moving forward, no save to db here
a scene text summarizer service that summarize the text to a meaningfull picture, not exposed to rest - failure will prevent the request from moving forwward, no save to db here
a chapter service wrapped with rest api -> read chapter by guid, create chapter, delete chapter, remove chapter, swap chapters, generate image (for all scenes)
a scene service wrapped with rest api -> read scene by guid, split chapter into scenes, generate image for scene. if scene fails it will presented as status failed and still be saved in db
a image generator service - generate image, gets the scene text and settings and generate and return an image for each request. pictures are saved in storage and not in db for now,
the scene will have a status, if a failure happens update the status accordingly, make sure to add timeout, and report exception and log

the flow should contain of 2 actions -> load story (in main page), that create it in db with chapters
in story page in specific chapter (first use will have only one chapters) -> click on generate scenes that split and generate picture

next step:
a story service wrapped with rest api -> create story will splitting into chapters automatically - logically by header , add chapter(s), delete story
a chapter service wrapped with rest api -> remove chapter, swap chapters
a scene service - , adding queue for generate image and status while generating synchronically , fix scene (not sure how to implement, if the scenes seems not valid)

## 3. Agent proposal A: simplest design that works

_Paste output here._

## 4. Agent proposal B: designed so later parts fit

_Paste output here._

## 5. Critique

_Paste the devil's advocate output here._

## 6. Discussion notes

## 7. Decision

_Summary here; full record in `docs/decisions/`._

---

## Appendix: prompts used

Run each proposal in a **separate** Claude Code session (or as separate teammates) so they don't see each other.

### Proposal A

```text
Read CLAUDE.md, the "Delivery phases" section of docs/v1-mvp/PRD.md,
section 1 of docs/design-reviews/2026-12-27-v1-data-model.md, and the
current models, services and Program.cs. Do not write or change any code.
Do not read sections 2-7 of the design review file.

Answer the open questions in section 1, staying inside its scope and
constraints.

Your angle: the SIMPLEST design that works for part A. Prefer fewer
entities, fewer services and fewer endpoints. Do not design for anything
listed as out of scope.

Answer with:
1. The proposal: entities with key fields, services (input, output,
   failure), endpoints, and your answer to each open question
2. 2-3 strengths and 2-3 weaknesses
3. What you would change with more time
4. The question you are least sure about
```

### Proposal B

```text
Read CLAUDE.md, the "Delivery phases" section of docs/v1-mvp/PRD.md,
section 1 of docs/design-reviews/2026-12-27-v1-data-model.md, and the
current models, services and Program.cs. Do not write or change any code.
Do not read sections 2-7 of the design review file.

Answer the open questions in section 1 for part A.

Your angle: keep part A small, but design so the later parts fit without
breaking the API or painful migrations: more chapters per story,
characters and art style (part B), a queue and whole books (part C).
Say explicitly which parts of your design exist only to prepare for later.

Answer with:
1. The proposal: entities with key fields, services (input, output,
   failure), endpoints, and your answer to each open question
2. 2-3 strengths and 2-3 weaknesses
3. What you would change with more time
4. The question you are least sure about
```

### Critique

```text
You are reviewing three design proposals for the same question. Do not write
code. Play devil's advocate: for EACH proposal, find the strongest objection,
a realistic scenario where it fails, and what it costs to change later.
Then list the 2-3 decisions the owner must make, with the tradeoff for each.
Do not pick a winner.

[paste the question, the owner proposal, proposal A and proposal B]
```

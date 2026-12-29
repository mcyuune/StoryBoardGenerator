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
- REST API only. The V0.5 code is preserved in the v0.5 tag. The Razor Pages, StoryBoardService, current models and existing database can be changed or deleted. No backward compatibility or data migration.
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
scene model -> holds id, chapter id, story id, sequence id in chapter, caption, summarize, image path, creation date, status (new, in process, done successfully, failed)

a story service wrapped with rest api -> read story by guid, create story(will upload one chapter) - failure will return failure code and delete from db
a scene splitter service not exposed to rest, gets a chapter and split it into different scenes. - failure will prevent the request from moving forward, no save to db here
a scene text summarizer service that summarize the text to a meaningfull picture, not exposed to rest - failure will prevent the request from moving forwward, no save to db here
a chapter service wrapped with rest api -> read chapter by guid, create chapter, generate image (for all scenes)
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

This full rewrite replaces my first proposal and is still based only on lines 1-40 of the review. I wrote no files.

# Proposal: three entities, one service, two endpoints

## 1. Entities

`Story` 1→n `Chapter` 1→n `Scene`, with cascade delete.

| Entity | Fields |
|---|---|
| `Story` | `Id`, `Title`, `CreatedAt`, `Chapters` |
| `Chapter` | `Id`, `StoryId`, `SourceText`, `Scenes` |
| `Scene` | `Id`, `ChapterId`, `Sequence`, `Text`, `Status` |

- **`Text`:** the passage from the chapter. It is not called `Caption` because the PRD treats captions as something separate.
- **`Status`:** an enum, `Pending`, `Done` or `Failed`, stored as a string.
- **No image path:** the file is always `wwwroot/uploads/{sceneId}.png`, and it exists when the status is `Done`.
- **Scene index:** unique on `(ChapterId, Sequence)`.
- **No chapter number or title:** `Id` order is enough while chapters are only appended.

`EnsureCreatedAsync` still creates the database. Delete the old `storyboard.db` and `wwwroot/uploads/` once.

## 2. Services

| Service | Input → output | On failure |
|---|---|---|
| `ISceneSplitter` (changed) | chapter text → ordered list of **strings** | Throws; nothing is saved, and the request returns 500 |
| `IImageGenerator` (unchanged) | prompt → PNG bytes | Throws; `StoryService` handles it |
| `StoryService.CreateAsync` (the only service class) | title, text → saved `Story` | See below |

**Do the interfaces still fit?**
- **`IImageGenerator`:** yes. It hides a paid external API and lets tests use a fake.
- **`ISceneSplitter`:** yes, but it should return strings. Today it returns half-filled `Scene` entities. It stays synchronous until an AI splitter (#29) needs otherwise.

**Splitter rule:** split on blank lines, or on line breaks if there are none. Then group neighbouring pieces into at most 8 scenes of similar length. No text is dropped, and 8 limits cost and waiting time. The generated splitter tests must be regenerated.

**`CreateAsync` flow**
1. Split the text, then save the story, chapter and all scenes as `Pending` in one save.
2. For each scene in turn, generate the image, write the file, set `Done` and save.
3. If generating or writing fails, log the error, set `Failed`, save and continue.

An `HttpClient` timeout counts as `Failed`. If the client disconnects, stop and leave the remaining scenes `Pending`. Error details go only to the log.

**Deleted:** all Razor Pages, their registration and `StoryBoardService`. Unhandled errors return ProblemDetails instead of the `/Error` page.

## 3. REST endpoints

Both are minimal APIs in one file and return DTOs, because the entities reference each other in cycles.

**`POST /api/stories`** takes `multipart/form-data` with `title` and `file`. It returns `201 Created` with a `Location` header:

```json
{
  "id": 12,
  "title": "The Lighthouse",
  "createdAt": "2026-12-29T10:00:00Z",
  "chapters": [{
    "id": 12,
    "sourceText": "...",
    "scenes": [
      { "id": 81, "sequence": 1, "text": "...", "status": "done", "imageUrl": "/uploads/81.png" },
      { "id": 82, "sequence": 2, "text": "...", "status": "failed", "imageUrl": null }
    ]
  }]
}
```

- **400 (ProblemDetails):** missing or over-200-character title, a file that is not `.txt`, empty text, invalid UTF-8, or a file over 100 KB (a proposed limit).
- **201 even if every image fails:** the story was created, and the scene statuses report the failures.
- **Antiforgery:** opt this endpoint out, since there is no cookie login.

**`GET /api/stories/{id}`** returns `200` with the same shape, or `404`. It queries `AppDbContext` directly, because a service method would only pass the call through.

**Which request does what:** the single `POST` uploads, splits and generates. Scene review is out of scope, so the user has nothing to do between those steps. A separate "generate" call would also need rules for being called twice or never. The PRD's "no automatic full storyboard generation on upload" rule should return together with scene review.

## 4. Answers to the open questions

1. **Data model:** `Story` → `Chapter` → `Scene`, with a status enum on `Scene`.
2. **Image input:** the scene's raw `Text`. There is no LLM step and no prompt column.
3. **Images:** files on disk, named by scene ID and served as static files. No path is stored, and no image endpoint is needed.
4. **Services:** one splitter, one image generator, and `StoryService` to coordinate them.
5. **Endpoints:** one `POST` and one `GET`.

## 5. Strengths and weaknesses

**Strengths**
- There is very little to build and explain: one service class, two endpoints, and no stored value that can be derived.
- Finished images survive a later failure or disconnect, because each scene is saved separately.
- More chapters can be added later without changing the tables or the response shape.

**Weaknesses**
- **Slow request with no recovery:** images run one after another. With the default 100-second timeout per image, 8 scenes could take over 13 minutes in the worst case. Fixing a failed scene means uploading again and paying for every image again.
- **Stories can be hard to find:** without the Gallery or a list endpoint, a client that loses the `POST` response also loses the story ID. There is also no UI until part D.
- **Weak image prompts:** a grouped passage can be long, cover several moments, or say "she" without describing her. The model's prompt length limit also needs checking.

## 6. The decision I am least sure about

**Sending raw text to the image generator.** The PRD explicitly wants to avoid "sending raw paragraphs directly to the image model". Part A could work technically and still produce poor storyboards.

To test this cheaply, take 8 scenes from one real chapter. Generate each one from its raw text and again from a short handwritten visual description. If the descriptions are clearly better, add an LLM description step between splitting and generating in part A.

## 4. Agent proposal B: designed so later parts fit

This replaces my first proposal. As before, I wrote no files, and I haven't read past line 40 of the review.

# Proposal: V1 designed fresh, small part A, stable seams

**[Later]** marks what exists only to prepare for later parts.

**Removed:** Razor Pages, `StoryBoardService`, the current models, the database and `uploads/`.

**Kept:** `IImageGenerator` as it is, because prompt in and image bytes out still fits. `ISceneSplitter` keeps its name and purpose but gets a new signature.

## 1. Entities

| Entity | Key fields |
| --- | --- |
| **Story** | `Id`, `Title`, `CreatedAt`, `Chapters` |
| **Chapter** | `Id`, `StoryId`, `Sequence`, `Title?`, `SourceText`, `Scenes`. Unique `(StoryId, Sequence)`. |
| **Scene** | `Id`, `ChapterId`, `Sequence`, `SourceText`, `ImagePrompt?`, `Status`, `ImagePath?`, `Error?`. Unique `(ChapterId, Sequence)`. |

- **`Status`** is an enum stored as a string: `Pending`, `Done`, `Failed`. Part C adds `Generating` without a schema change.
- **Chapter progress** is counted from its scenes, not stored, so the two can't disagree.
- **`Chapter.Sequence`** is always 1 in part A. **[Later]**
- **EF migrations from the first commit. [Later]** Part A alone could use `EnsureCreated`, but that can't update an existing database when part B adds tables. This needs the `EntityFrameworkCore.Design` package.

| Later need | Change |
| --- | --- |
| More chapters | New endpoint, no schema change |
| Characters, places, style | New tables, plus a nullable style on Story |
| Queue | New `Generating` value and an attempt count or job table |
| Whole books | New import endpoint that creates many chapters |

I would not add empty tables or unused columns for these now.

## 2. Services

| Service | Input → output | On failure |
| --- | --- | --- |
| `StoryService` | title, chapter title, text → Story with `Pending` scenes; also reads stories and chapters | Splits first, then saves everything in one `SaveChanges`. Any failure saves nothing. |
| `ISceneSplitter.SplitAsync` | chapter text → ordered `SceneDraft(SourceText)` | Throws, so nothing is saved |
| `IScenePromptBuilder` **[Later]** | Scene → prompt string | Throws, so that scene is marked `Failed` |
| `IImageGenerator` | prompt → PNG bytes | Throws, so that scene is marked `Failed` |
| `SceneImageService` | chapter ID → updated Chapter | Handles each scene separately, as below |

**`SceneImageService`**
- It loops over scenes that are not `Done`, one at a time, and saves after each one.
- The work for one scene is its own method, which the part C queue worker will call. **[Later]**
- If the client disconnects, it stops and leaves the current scene `Pending`. An HTTP timeout also throws a cancellation exception, but it must count as `Failed`, so check whether the request's own token was cancelled.
- It logs the full error and stores a short, safe message, because provider responses should not reach clients.

**`ISceneSplitter`**
- It returns drafts, not EF entities, so splitters don't depend on the database model.
- It is async so that an LLM splitter (#29) fits. **[Later]**
- The part A version is rule-based. It groups neighbouring paragraphs into at most N scenes and **never drops text**. The current `RuleSplitGenerator` keeps only the first eight paragraphs, so its logic should be replaced.

## 3. REST endpoints

| Request | Does | Returns |
| --- | --- | --- |
| `POST /api/stories` (multipart: `title`, `file`, `chapterTitle?`) | **Uploads, splits, saves** | `201` + Story |
| `POST /api/chapters/{id}/images` (no body) | **Generates images** for scenes that are not `Done` | `202` + Chapter |
| `GET /api/stories/{id}` | Reads story and chapter summaries | `200` + Story |
| `GET /api/chapters/{id}` | Reads chapter with scenes and images | `200` + Chapter |

```json
// Story
{ "id": 1, "title": "…", "createdAt": "…",
  "chapters": [{ "id": 4, "sequence": 1, "title": null,
                 "sceneCounts": { "pending": 0, "done": 7, "failed": 1 } }] }

// Chapter (scenes shortened to two)
{ "id": 4, "storyId": 1, "sequence": 1, "title": null,
  "sceneCounts": { "pending": 0, "done": 7, "failed": 1 },
  "scenes": [
    { "id": 31, "sequence": 1, "text": "…", "status": "done",
      "imageUrl": "/uploads/1/4/31.png", "error": null },
    { "id": 32, "sequence": 2, "text": "…", "status": "failed",
      "imageUrl": null, "error": "Image generation failed." }] }
```

Errors use `ProblemDetails`:
- `400` for a missing title, or a file that is empty, not `.txt` or not valid UTF-8
- `413` for a file that is too large
- `404` for an unknown ID

**Why two POSTs**
- Uploading is fast and either works or doesn't. Generating is slow, costs money and can partly fail.
- If generation breaks, the story is already saved. Calling generate again skips finished scenes, so they are not paid for twice.
- A later "review scenes" step fits between the two calls.

**Why `202` already in part A [Later]:** clients learn one rule: read the scene statuses, and poll the chapter while any are pending. In part A the work is already finished when the response arrives. In part C the response comes back immediately, and the same client still works.

**Why the story returns only summaries [Later]:** a whole book with every scene would be a huge response, and removing scenes from it later would break clients. The cost is that reading everything takes two GETs.

## 4. Answers to the open questions

1. **Data model:** `Story → Chapter → Scene`, with a string status on Scene and chapter progress calculated.
2. **What goes to the generator:** in part A, the scene's raw text inside a fixed template. `IScenePromptBuilder` owns this step, and the result is saved in `ImagePrompt` so you can see what was sent. Part B replaces the builder with one that uses an LLM, characters and style.
3. **Images:** files on disk, with a relative path in the database: `{storyId}/{chapterId}/{sceneId}.png`. Using IDs means reordering scenes never renames a file. The API builds `imageUrl` from the path, so storage can move later.
4. **Services:** see section 2. Creation is all or nothing, and generation succeeds or fails per scene.
5. **Endpoints:** the four in section 3.

## 5. Strengths and weaknesses

**Strengths**
- The queue changes who calls the per-scene method, not the API or the main entities.
- A failure or disconnect keeps finished images, and the same request resumes the work.
- There is one model and one way in, with no old code to work around.

**Weaknesses**
- There is no UI until part D. Until then, trying the app means using an API client and opening image URLs by hand.
- Without a `Generating` status, two simultaneous generate calls can pay for the same scene twice. I accept this for a single user until part C.
- One user action takes two calls, and `202` is slightly misleading while the request still blocks.

## 6. Least sure about

**Sending raw text to the image generator in part A.** Novel text contains dialogue, thoughts and pronouns ("he turned away"), which make poor image prompts. Part A could work technically and still produce weak storyboards.

I chose raw text because an LLM step adds a dependency, a cost and another way to fail. To test this cheaply, run 5-10 scenes from a real chapter as raw text and as hand-written descriptions, then compare the images. If raw text is clearly worse, move the LLM prompt builder into part A; only the `IScenePromptBuilder` implementation changes.

---

**If you adopt this,** three documents still describe the old constraint: the Razor Pages rule in `CLAUDE.md`, line 30 of the design review, and part D in the PRD ("Replace the Razor Pages").

## 5. Critique

# Devil's advocate review: V1 part A data model

## Owner proposal

**1. Strongest objection.** Splitting is a repeatable action with no rule for the second time. "Generate scenes" splits and generates in one click, so clicking it again could duplicate the scenes, replace them, or do nothing. The proposal doesn't say which. A and B avoid this by splitting only once, at creation.

**2. How it fails**
1. The user clicks "generate scenes". Eight scenes are summarized and saved, and images start.
2. The browser times out after image 4.
3. The user clicks again, and the chapter is split and summarized again.
4. If scenes are added, the chapter now has 16. If they are replaced, four paid images are lost.
5. The scene being generated at the timeout may also stay "in process" forever, because nothing resets it.

**3. Cost to change later.** Low now, high after part B. Once characters, places or user edits are attached to scenes, splitting again destroys that work.

**4. What it gets right that the others miss.** It turns the text into a visual description before generating. The PRD asks for this, while A and B both send raw text and name that as their biggest doubt. The catch is that one failed summary stops the whole request, including the summaries already paid for.

## Proposal A

**1. Strongest objection.** One request uploads, splits and spends money, and there is no way to continue if it stops. This also conflicts with the PRD rule "no automatic full storyboard generation on upload", which A admits it postpones.

**2. How it fails**
1. The user uploads a chapter. The story and eight `Pending` scenes are saved.
2. The connection drops during image 4, so the server stops, as designed.
3. The client never received the story ID, and there is no list endpoint.
4. Even with the ID, no endpoint can finish the remaining scenes.
5. The user uploads again, creating a duplicate story and paying again for the first three images.

**3. Cost to change later.** Low in the database, medium in the API. A generate endpoint is easy to add, but `POST /stories` would then stop returning finished images, which breaks its clients. Chapter order also relies on `Id`, so reordering chapters needs a new column.

**4. What it gets right that the others miss.** It puts numbers on the risk: 8 scenes, 100 KB, and over 13 minutes in the worst case. The others leave the limits open, so their cost and waiting time are harder to judge.

## Proposal B

**1. Strongest objection.** It publishes a polling contract that part A doesn't fulfil. `202` tells clients to poll while scenes are `Pending`. But `Pending` can mean "not started", "being worked on" or "interrupted", and the client can't tell which.

**2. How it fails**
1. The client uploads a chapter, then calls generate.
2. The connection drops during scene 4. The server stops, leaving scenes 4-8 `Pending`.
3. The client follows the rule and polls the chapter.
4. Nothing is running, so it polls forever.
5. If it calls generate again while the first call is still running, both can pay for the same scene.

**3. Cost to change later.** Low in the database, since `Generating` is just a new enum value. Medium in the API, because clients must learn a new rule. Generate also skips `Done` scenes, so redoing an image with a new style in part B needs a new endpoint or option.

**4. What it gets right that the others miss.** One call safely resumes a whole chapter: it skips finished scenes and doesn't pay for them again. A has no retry, and the owner's "generate all" doesn't say what happens to finished scenes.

## 5. Where all three agree

All three use `Story → Chapter → Scene`, store images as files, generate inside the request, and save failures per scene. Most of this is safe and matches the stated scope.

**The risky shared assumption is that a scene has exactly one current image.** All three store the image as part of the scene, with no history. The PRD says style changes must not silently alter existing images, and suggests recording which style version generated each image. Regenerating in part B would either overwrite the old image or lose track of it.

This is not urgent, because a separate images table can be added later. The files and history overwritten before then can't be recovered.

A smaller shared gap is a server crash mid-request. All three leave unfinished scenes behind, and none detects them automatically.

## 6. The three most important decisions

**Decision 1: Which user action splits, and which one spends money?**

| Option | Gain | Price |
|---|---|---|
| Upload does everything (A) | One call, simplest client | Uploading always costs money; no pause for review |
| Upload and split, then generate (B) | Scenes can be reviewed before paying | Two calls; stories can exist without images |
| Upload, then split and generate (Owner) | Upload is fast, and spending is explicit | Needs a rule for splitting twice; no review before paying |

**Decision 2: What text goes to the image model?**

| Option | Gain | Price |
|---|---|---|
| Raw scene text (A, B) | No extra cost, dependency or failure point | Dialogue and pronouns may give poor images |
| LLM visual description (Owner) | Closer to the PRD, probably better images | Extra cost, delay and failures; prompts need tuning |

If you choose the LLM, also decide whether one failed description stops the chapter or only fails that scene. Stopping everything is simpler, while failing one scene keeps the work already paid for. A and B both suggest a cheap test: generate 5-10 real scenes both ways and compare.

**Decision 3: What happens after a failure or interruption?**

| Option | Gain | Price |
|---|---|---|
| No retry, upload again (A) | Nothing to build | Pays again and creates duplicate stories |
| Resume the chapter (B) | One call, finished images are kept | Can't redo a finished image the user dislikes |
| Generate one scene (Owner) | Precise control, including redoing an image | More calls; needs a rule for overwriting |

This decision also defines your statuses. An "in process" status shows what is running but can get stuck after a crash. Without it, nothing gets stuck in that state, but interrupted work looks the same as work that never started.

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

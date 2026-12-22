# Test generation pipeline

A small Python tool that generates xUnit tests for StoryBoardGenerator classes with an LLM. Code lives in [`tools/test_generation/`](../../tools/test_generation/).

**Status:** working MVP ([#20](https://github.com/mcyuune/StoryBoardGenerator/issues/20)), frozen. Generated tests compile and pass; they run in CI with the rest of the suite.

## What it is, and what it is not

This is a **fixed workflow**, not an autonomous agent. The code decides every step and their order; the model is called once per target to write the test file. There is no tool calling, no loop and no automatic retry.

This was a deliberate choice: the steps are known in advance, so a workflow is simpler, cheaper and easier to test than an agent. See [Design decisions](#design-decisions).

## How it works

```mermaid
flowchart TD
    Targets["targets.json: source file + context files"] --> Check{"Generated/ has uncommitted changes?"}
    Check -- Yes --> Stop["List changes, exit 1 (no API call)"]
    Check -- No --> Index["Build project index (allowed files)"]
    Index --> Read["Read target and context files, validating each path"]
    Read --> Call["One model call per target: skill as system prompt, JSON schema output"]
    Call --> Write["Write Generated/ClassNameTests.cs with auto-generated header"]
```

1. **Targets.** [`targets.json`](../../tools/test_generation/targets.json) lists each source file and the files the model needs as context (interfaces, models). It is maintained by hand.
2. **Safety check.** Before any API call, the tool runs `git status` on `StoryBoardGenerator.Tests/Generated/`. If there are uncommitted changes, it lists them and exits with code 1, so a run never overwrites unreviewed work.
3. **Project index.** The tool builds a list of repository files it may read. Every path in `targets.json` is validated against it.
4. **Generation.** Each target gets an independent request: the testing guidelines in [`skill.md`](../../tools/test_generation/skill.md) as the system prompt, and the target plus its context files as the message. The response must match a JSON schema (`test_code`, `notes`); incomplete or malformed responses are rejected.
5. **Output.** The test file is written to `StoryBoardGenerator.Tests/Generated/`, overwriting the previous version, with a header saying it is generated. Output paths are derived in code; path traversal and symlinks are rejected.

The tool does not run the tests, commit or open pull requests. A human runs `dotnet test`, reviews the generated assertions and commits.

## Running it

From `tools/`:

```bash
pip install -r test_generation/requirements.txt
python -m test_generation.main    # needs ANTHROPIC_API_KEY in .env
```

Generated files live in `StoryBoardGenerator.Tests/Generated/`. Do not edit them by hand: to keep and change a generated test, move it out of that folder.

## Design decisions

- **Workflow, not agent.** The order of steps is fixed, so letting the model choose them adds cost and unpredictability without benefit.
- **Context given up front.** The model receives all the files it needs in one message instead of discovering them with tools. Fewer calls, predictable cost, and the model can only see approved files.
- **Regenerated folder.** Generated code lives in its own folder and is overwritten on every run, so reruns are idempotent and never touch handwritten tests.
- **No automatic fixing of failing tests.** When a generated test fails an assertion, either the test or the code may be wrong. An automatic fix could hide a real bug by changing the assertion, so failures go to a human.

## Possible next steps (not implemented)

Frozen; kept as issues for later:

- Derive `targets.json` automatically with deterministic code analysis (Roslyn), not an LLM ([#21](https://github.com/mcyuune/StoryBoardGenerator/issues/21), [#27](https://github.com/mcyuune/StoryBoardGenerator/issues/27)).
- Run `dotnet test` after generation and allow one fix attempt for compile errors only ([#22](https://github.com/mcyuune/StoryBoardGenerator/issues/22)).
- Provider-independent model access ([#18](https://github.com/mcyuune/StoryBoardGenerator/issues/18)).
- Run in CI and open a pull request with generated tests ([#23](https://github.com/mcyuune/StoryBoardGenerator/issues/23)).

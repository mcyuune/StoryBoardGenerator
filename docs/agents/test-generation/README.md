# Test Generation Agent

Status: Initial local Python/Claude tool-calling proof of concept reported working; remaining workflow and provider adapters are proposed.

A developer-facing agent that generates xUnit tests for StoryBoardGenerator. Related issues: [#17](https://github.com/mcyuune/StoryBoardGenerator/issues/17) and #4 (baseline tests).

## Workflow

![Proposed test generation workflow](workflow.svg)

## Output

The agent writes only to `StoryBoardGenerator.Tests/Generated/`, one `<Class>Tests.cs` file per target, and overwrites existing files on each run. Each file starts with an auto-generated header; keep handwritten tests outside this folder.

Before calling the API, the agent checks the folder with `git status`. If it has uncommitted changes, including untracked files, the agent lists them and exits with code 1. Review and commit (or discard) the generated tests before running it again. The agent does not commit or open pull requests.

## Target Index and dependency analysis

Related: [#20](https://github.com/mcyuune/StoryBoardGenerator/issues/20), [#21](https://github.com/mcyuune/StoryBoardGenerator/issues/21), and [#27](https://github.com/mcyuune/StoryBoardGenerator/issues/27).

Separate context discovery from test generation. The initial MVP uses a manually maintained `targets.json` manifest (Target Index), mapping each target source file to the context files required for its tests. Example schema (paths illustrative):

```json
[
  {
    "source": "Services/ExampleService.cs",
    "context": ["Models/Example.cs", "Services/IExampleService.cs"]
  }
]
```

The future Dependency Analysis Agent will produce the same contract using the approved Project Index and bounded repository discovery, optionally assisted by deterministic code analysis. The Project Index describes available repository files; the Target Index selects relevant context for each test target. The manifest may later be passed in memory instead of persisted as JSON.

```mermaid
flowchart TD
    Manual["Manual target configuration (MVP #20)"] --> Manifest["Target Index: source + context paths"]
    Index["Approved Project Index (#27)"] --> Analysis["Dependency Analysis Agent (future #21)"]
    Analysis --> Manifest
    Manifest --> Prep["Validate paths and read relevant files together"]
    Prep --> Generate["Test Generator + Testing Skill"]
    Generate --> Tests["New xUnit test files"]
```

Each target receives independent model context. Test generation does not repeat recursive dependency discovery by default; it consumes prepared source and dependency contents together. Valid analysis mappings may be reused across runs when relevant source/dependencies and authorization remain unchanged. File content caching is separate from mapping reuse. This design aims to reduce repeated discovery calls, latency and cost; first-run token savings are not guaranteed and should be measured. Completing the analysis agent or advanced caching is not a prerequisite for #20.

## Proposed provider-independent architecture

Related: [#18](https://github.com/mcyuune/StoryBoardGenerator/issues/18). This is a future design, not an implemented capability.

```mermaid
flowchart TD
    Config["Configuration: provider + model ID"] --> Factory["Adapter factory / composition root"]
    Factory --> Agent["Test Generation Agent"]
    Agent --> Contract["LLMProvider Protocol"]
    Agent --> Tools["Shared tools and permission checks"]
    Contract --> Anthropic["Anthropic Adapter"]
    Contract --> OpenAI["OpenAI Adapter"]
    Contract -.-> Future["Future provider adapter"]
    Anthropic --> Haiku["Claude Haiku"]
    Anthropic --> Sonnet["Claude Sonnet"]
    Anthropic --> Opus["Claude Opus"]
    OpenAI --> GPT["GPT models"]
    Future --> Other["Other supported models"]
```

- The agent depends on a shared Python protocol (similar to a C# interface), not a provider SDK.
- Shared contracts represent messages, tool definitions, tool calls, tool results and model responses.
- Each adapter translates requests and normalizes responses, preserving tool-call correlation IDs and required provider-specific conversation state.
- Model selection is configuration within a provider; changing providers selects a different adapter at the composition root.
- Tool execution, authorization and per-file context remain in the agent layer.
- Model families in the diagram are illustrative; exact supported model IDs and capabilities are configuration-dependent.

Implement this abstraction after the initial Claude-based MVP, validating it with a second provider.

## Proposed tools

- `ListFiles`: inspect repository structure.
- `ReadFile`: read relevant source and existing tests.
- `WriteTestFile`: write tests within approved paths.
- `CreateTestProject`: scaffold an xUnit project and references if missing.
- `RunTests`: execute tests and return results.

## Delivery plan

1. Complete local executable test generation with Claude and explicit Target Index context, starting with an existing test project and one source class.
2. Add automated dependency analysis using a bounded agent loop and the shared Project Index.
3. Add bounded repair attempts using build and test feedback.
4. Support missing test-project setup.
5. Integrate with GitHub Actions and reviewable pull requests.

## Guardrails

Restrict writes and command execution, protect credentials, avoid real image API calls in unit tests, and require human review before merging. Treat repository content as untrusted input.

The diagram describes the intended workflow, not current functionality. Project scaffolding and automated repair are later capabilities.

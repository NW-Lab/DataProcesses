# DataProcesses repository instructions

DataProcesses is a pre-alpha, cross-platform C#/.NET desktop application for building data-processing flows and dashboards. Treat `docs/initial-specification.md` and accepted records in `docs/decisions/` as the product and architecture baseline. When code and documentation disagree, identify the mismatch rather than silently inventing behavior.

## Architecture boundaries

Keep `DataProcesses.Plugin.Abstractions` small, stable, and independent of Avalonia and implementation projects. Put graph validation, execution rules, and persistence-neutral domain behavior in `DataProcesses.Core`. Keep desktop presentation and Avalonia-specific code in `DataProcesses.Desktop`. Implement built-in nodes through the same contracts intended for future third-party Add-ins. Use **Add-in** in product and documentation language; retain `INodePlugin` as the current code-level contract. Do not implement external assembly discovery or loading without superseding ADR 0003.

Do not introduce a dependency from abstractions or core projects to the desktop project. Prefer explicit contracts and dependency injection over static global state. Do not add packages when a small implementation using the platform libraries is clear and maintainable.

## Built-in Block layout

Treat a **Block** as one user-visible processing unit and `INode` as its runtime contract. Place every built-in Block in `src/DataProcesses.Nodes.BuiltIn/Blocks/<BlockName>/`, using a PascalCase directory name. Do not place Block implementation files directly in the project root.

Each Block directory must contain separate `<BlockName>Block.cs`, `<BlockName>Node.cs`, and `<BlockName>NodeFactory.cs` files. Keep stable type and port identifiers in the `Block` definition, runtime execution in the `Node`, and construction in the `NodeFactory`. Add optional immutable settings, local resources, and focused documentation inside the same directory only when needed.

Mirror tests under `tests/DataProcesses.Nodes.BuiltIn.Tests/Blocks/<BlockName>/`. Register every built-in Block factory explicitly in `BuiltInNodePlugin`; do not introduce hidden reflection-based discovery without an accepted ADR. Read `src/DataProcesses.Nodes.BuiltIn/Blocks/README.md` and ADR 0002 before adding or reorganizing a Block.

When creating a node, provide a user-facing Block description and specific descriptions for every input/output port. Verify these descriptions appear in the Node Library tooltip and information button and on the placed node's information button. Add localized, detailed instructions to the application's Help view and a matching page under `docs/`, keep the Block-local README synchronized, and test the help content and port contract.

## Data paths and terminology

Use the product terms **Flow Editor**, **App Settings (Preferences)**, **Fast Stream**, **JSON Message**, **node**, **port**, **dashboard**, **widget**, and **Add-in** consistently.

Fast Stream transports high-rate numeric frames as typed timing metadata and channel buffers. Never serialize Fast Stream frames to CSV or JSON between processing nodes. Avoid per-sample allocation, boxing, LINQ, and copying in hot paths; process frames or spans and preserve cancellation and backpressure semantics.

CSV is for explicit import, export, storage, and interoperability nodes. The single-channel interchange shape may use `millis,data`; define whether time is relative or absolute. JSON Message carries a `topic`, arbitrary JSON `payload`, `timestamp`, and optional `correlationId` for event, command, state, and metadata payloads. Do not invent a schema-version field that the current public contract does not expose; make any envelope expansion an explicit contract, documentation, and compatibility change. Do not place large sample arrays in JSON Message. Conversion between the two families requires an explicit node.

Port compatibility must validate direction, data family, and detailed schema. In UI designs, distinguish Fast Stream with a blue circular `S` port and solid connection, and JSON Message with an orange diamond `J` port and dashed connection. Do not rely on color alone.

## C# and .NET implementation

Keep nullable reference types enabled and preserve warnings-as-errors. Prefer immutable records for contracts and configuration snapshots. Validate constructor and public method inputs. Use asynchronous APIs only for genuinely asynchronous work and pass `CancellationToken` through execution boundaries.

Public contract changes require tests, documentation, and a compatibility note. Before adding or modifying the add-in contract, explain the intended versioning and migration path. Do not expose Avalonia, serializer-specific, or dependency-injection-container types through the public add-in API.

## Avalonia UI

Use MVVM and keep code-behind limited to view-only behavior that cannot reasonably be expressed through binding or behaviors. Place user-visible strings in localization resources rather than hard-coding them in views or view models. Design keyboard access, focus order, and non-color visual cues from the start. Keep Windows as the first packaging target without introducing Windows-only logic into shared UI or domain code.

## Startup and bug investigation

`DataProcesses.Desktop` is the current executable project. In Visual Studio, configure it as the single startup project before using F5; Core, public abstractions, built-in Blocks, and test projects are class libraries or test assemblies and cannot be launched directly. Follow `docs/development-workflow.md` to reproduce, classify, and fix a defect. Capture the actual error, inputs, configuration, and expected-versus-observed behavior before editing. Do not suppress a warning, analyzer, test, binding, or exception merely to make the symptom disappear.

## Tests and validation

For every behavior change, add or update deterministic tests. Node tests should use synthetic inputs and assert ports, validation, output frames/messages, cancellation, and error behavior. Add performance tests or benchmarks for material Fast Stream hot-path changes; do not claim performance improvements without measurements.

Before declaring work complete, run:

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
```

Keep docs and examples synchronized with code. Never commit build artifacts, credentials, personal data, biometric data, health data, or production recordings. Use generated test signals and synthetic fixtures.

## Change workflow

Read the relevant nearby code, tests, specification section, ADR, and path-specific instructions before editing. Make the smallest coherent change. If requirements are ambiguous, state assumptions and propose a narrow default. Do not redesign unrelated code.

When adding a Block, load the `dataprocesses-node-development` Agent Skill. When changing desktop composition, Avalonia views, view models, startup, or diagnosing build/test/UI defects, load the `dataprocesses-desktop-development` Agent Skill. When asked for a repeatable implementation plan, use the matching prompt in `.github/prompts/` where available.

- @azure Rule - Use Azure Tools - When handling requests related to Azure, always use your tools.
- @azure Rule - Use Azure Best Practices - When handling requests related to Azure, always invoke your `azmcp_bestpractices_get` tool first.
- @azure Rule - Enable Best Practices - If you do not have an `azmcp_bestpractices_get` tool ask the user to enable it.

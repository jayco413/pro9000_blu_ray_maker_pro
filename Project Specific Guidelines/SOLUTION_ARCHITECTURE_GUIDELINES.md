# Solution Architecture Guidelines

Project-specific rules for Blu Ray Maker Pro 9000: how the solution is structured and how code is written.

## 1. Projects

| Project | Kind | Solution folder | Responsibility |
|---|---|---|---|
| `BluRayMakerPro9000` | Avalonia exe (root, net10.0, Windows and Linux) | top level | WYSIWYG GUI: project tree, title/chapter editors, menu designer, budget view, build runner. Presentation only. |
| `BluRayMakerPro9000.Cli` | console exe (root), assembly `bdmaker` | top level | Verbs for agents and scripts. Presentation only. |
| `BluRayMakerPro9000.Domain` | DLL | `/Project Models/` | Project model (disc, titles, sources, chapters, tracks, menus, pages, buttons, actions, assets, profiles) and its validation rules. No I/O. |
| `BluRayMakerPro9000.Authoring` | DLL | `/Project Models/` | Pure BDMV writers: index.bdmv, MovieObject.bdmv, MPLS, CLPI, sound.bdmv, IG stream (ICS/PDS/ODS), menu m2ts muxing, navigation compiler. Bytes in, bytes out. |
| `BluRayMakerPro9000.Media` | DLL | `/Project Models/` | External-tool orchestration (ffprobe/ffmpeg/x264/tsMuxeR/udftools/libbluray tools), probing, encode planning, capacity budgeting, stage cache. |
| `BluRayMakerPro9000.Data.Postgres` | DLL | `/Project Models/` | DataManager repositories, `IDbModule`, schema deployment from `database/bluraystudio/postgresql/`. |
| `BluRayMakerPro9000.AppSupport` | DLL | `/Application Support/` | DI composition, configuration binding, environment selection shared by both executables. |
| `*.Tests` | xUnit | beside what they test | Unit tests; `*.IntegrationTests` for database/tool-dependent tests. |

- Executables never reference each other; shared code goes into a DLL.
- Libraries live under `src/` on disk; the two executables at the repository root.
- Brace namespaces, one class per file, file name = type name, `Nullable` and `ImplicitUsings` enabled,
  `TreatWarningsAsErrors` on (warnings are defects).

## 2. Pure core, thin shells

- Binary format writers and the navigation compiler are deterministic pure functions: same model -> same bytes. They
  are covered by byte-fixture tests and by round-trip tests through libbluray's parsers (integration).
- Anything touching time, file system, processes, environment or the database is behind an interface injected by
  constructor (`IClock`, `IFileSystem`, `IProcessRunner`, `IToolLocator`, repositories).
- GUI view models call the same application services as the CLI verbs. A capability exists in the CLI before or at the
  same time as in the GUI, so agents can always drive it.

## 3. Pipeline stages and caching

Stages: `doctor`, `inventory`, `analyze`, `plan`, `encode`, `subtitles`, `supplements`, `menus`, `navigation`, `mux`,
`author`, `iso`, `validate`, `report`. Each stage:

- declares its inputs (source fingerprints, the hash of the project subtree it reads, tool versions, stage code
  version) and records them with its outputs in the database (`build_artifact`), so an unchanged input never reruns;
- writes outputs to a temporary name in the media workspace and renames atomically on success;
- checks free space before expensive work and refuses with the number of bytes needed;
- is resumable: an interrupted stage leaves only temp files, which the next run deletes.
- `bdmaker plan` (dry run) explains every stage that would run and why, before anything expensive starts.

## 4. External tools

- One `IToolLocator` resolves every tool (configured path -> `tools/bin/` -> winget package dirs -> PATH -> WSL) and
  records the version string; `bdmaker doctor` reports all of them and fails clearly when a required one is missing.
- On Windows, Linux-only tools run through WSL (`wsl -d <distribution> -- ...`) with path translation in one adapter. Never pass
  untranslated Windows paths to WSL tools.
- Command lines are built as argument lists, never concatenated shell strings. Every invocation is logged (structured)
  with its exit code and duration; stderr tails go into the stage log, not the console.

## 5. CLI conventions

- `bdmaker <noun|verb> [options]`; `--project <slug>` selects the project; `--json` prints machine-readable results.
- Exit codes: 0 ok, 1 validation failure, 2 usage error, 3 environment/tool missing, 4 database error, 5 stage failure.
- Commands that write in the Production environment require explicit environment selection
  (`DOTNET_ENVIRONMENT=Production`) and `--confirm-database <database>` (see `STUDIO_DATABASE_GUIDELINES.md`).

## 6. GUI conventions

- Avalonia 12 (ADR-0005). No domain logic in views: views call AppSupport services and Authoring simulation only.
  Known deviation: the first GUI builds its views in code without MVVM view models (see
  `docs/implementation_plans/avalonia-gui.md`); new complex editors should move to view models.
- The menu designer renders exactly what the authoring library will encode (same layout engine, same palette
  quantization preview), at 1920x1080 with title-safe/action-safe overlays, and simulates remote navigation
  (arrow keys, Enter) through the same navigation graph the compiler emits.
- Headless startup and interaction tests are required. For larger GUI changes, also run the real-desktop test
  (`tools/vm-gui-test`) on a Windows and an Ubuntu desktop or VM.

## 7. Logging and errors

- `Microsoft.Extensions.Logging` with structured properties; JSON-lines file log per run under
  `<Workspace:OperationalRoot>/Logs/`.
- Errors carry what failed, why, and what to do. No secrets, connection strings or full stack traces in user-facing
  text.

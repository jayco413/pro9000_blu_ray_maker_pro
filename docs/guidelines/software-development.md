# Software development (Blu Ray Maker Pro 9000)

## Scope

Must-dos for the C# tool that produces the disc, from the disc format's point of view. Code conventions are in
`Project Specific Guidelines/` (`SOLUTION_ARCHITECTURE_GUIDELINES.md`, `STUDIO_DATABASE_GUIDELINES.md`,
`MEDIA_AND_SOURCE_GUIDELINES.md`); branch flow, tests and pull requests are in `CONTRIBUTING.md`.

## Requirements

1. **[RECOMMENDED]** .NET 10 solution `BluRayMakerPro9000.slnx`; layering per SOLUTION_ARCHITECTURE_GUIDELINES.md
   (Domain, Authoring, Media, Data.Postgres, AppSupport; Avalonia GUI `BluRayMakerPro9000` and CLI `bdmaker` are presentation only).
2. **[RECOMMENDED]** **Build with 0 warnings**: `TreatWarningsAsErrors` stays on; warnings are defects.
3. **[DECISION]** (ADR-0001) **Pure writers**: BDMV file writers, IG encoder (ICS/PDS/ODS), PG/sound writers and the
   navigation compiler are deterministic pure functions (same model -> same bytes), with no I/O, clock or environment.
4. **[RECOMMENDED]** **Byte-fixture tests** for every writer: expected bytes checked in as fixtures (derived from
   documented layouts and tsMuxer/libbluray-verified examples), covering exact lengths, reserved bits and big-endian fields.
5. **[RECOMMENDED]** **libbluray round trips**: integration tests parse every generated file with libbluray tools (on
   Linux, or in WSL from Windows; `scripts/disc/build-libbluray-tools.sh` builds them into `/opt/libbluray/bin`: `index_dump`, `mobj_dump`, `mpls_dump`, `clpi_dump`, `sound_dump`, `bd_info`) and compare to the
   model. A parser error is a test failure.
6. **[RECOMMENDED]** Anything touching time, file system, processes, environment or the database is behind an
   injected interface (`IClock`, `IFileSystem`, `IProcessRunner`, `IToolLocator`, repositories).
7. **[RECOMMENDED]** External tools: resolved by one `IToolLocator`; command lines built as argument lists (never
   shell strings); every invocation logged with exit code and duration; Linux tools through one WSL adapter with path
   translation (never pass Windows paths to WSL tools).
8. **[DECISION]** Pipeline stages declare inputs (source fingerprints, project-subtree hash, tool versions, stage
   code version), write to temp names and rename atomically, check free space, are resumable, and record `build_artifact`.
   A planning verb explains what would run. (The staged pipeline is partly built; see `docs/ROADMAP.md`.)
9. **[RECOMMENDED]** Branching: `master` (releases), `develop` (integration), `feature/X` from `develop` with pull
   requests to `develop`, release pull requests from `develop` to `master` (details in `CONTRIBUTING.md`). Media, ISOs
   and binaries stay out of git.
10. **[TOOL-ENFORCED]** Tests never touch a real project database: database tests create and drop throwaway databases
    on a loopback PostgreSQL server only (non-loopback hosts are refused). Writing to a production database needs
    `DOTNET_ENVIRONMENT=Production` and `--confirm-database <name>`.
11. **[RECOMMENDED]** CLI parity: every capability exists in the CLI before or when it exists in the GUI. Exit codes:
    0 ok, 1 validation failure, 2 usage, 3 environment/tool missing, 4 database, 5 stage failure. `--json` output for agents.
12. **[RECOMMENDED]** Guideline consistency: every validation check in docs/guidelines that can be automated becomes a
    validation rule with an identifier (`bdmaker validate`, the GUI Check window); code that implements a rule cites it
    in a comment.
13. **[RECOMMENDED]** Prefer proven external tools (ffmpeg, x264, tsMuxer, udftools/xorriso) over custom code, except where
    none exists (IG, sound.bdmv, navigation, CLPI/MPLS for the tool's own menu clips).

## Recommended practices

- Write the IG ICS writer test-first from the segment tables; validate against libbluray before any hardware run (it is the
  highest-risk part: no open reference encoder exists).
- Keep byte layouts in constants tables with source comments (file:line in research), not magic numbers.
- Keep commands in the model symbolic (`Move`, `JumpTitle`) and encode 12-byte forms in one place.
- Log JSON lines per run under the configured operational workspace (`Workspace:OperationalRoot`); no secrets,
  connection strings or stacks in user-facing text.

## Prohibited / discouraged practices

- Binary I/O inside writers; clocks or random values in outputs that should be reproducible; static singletons.
- Shell-concatenated command lines; fire-and-forget processes; swallowed tool exit codes.
- Editing an applied SQL partial; editing exported JSON to change a project; tests against production.
- Hand-patching generated BDMV files; Python in the product (ADR-0001; throwaway research scripts excepted).
- Committing media, ISOs, secrets or `library/files/`.

## Rationale

The disc format is unforgiving and hardware is the only final judge, so the code that emits bytes must be the most
testable code in the repository. Determinism makes the ISO reproducible; round trips catch what unit tests assert
wrongly; consistent conventions keep the code reviewable.

## Implementation examples

Writer signature: `byte[] IndexBdmvWriter.Write(IndexModel model)` (no streams, no paths). Test:
`Assert.Equal(File.ReadAllBytes("Fixtures/index_min.bdmv"), IndexBdmvWriter.Write(model));` plus an integration test that
runs `index_dump` (directly on Linux, through `wsl -d Ubuntu -- /opt/libbluray/bin/index_dump /mnt/c/...` on Windows) through `IProcessRunner` and asserts exit 0 and the
title count.
Build and test: `dotnet build BluRayMakerPro9000.slnx -warnaserror` and `dotnet test BluRayMakerPro9000.slnx` (unit);
database tests need a loopback PostgreSQL (`scripts/wsl/setup-local-test-postgres.sh` or `BDMAKER_TEST_POSTGRES`) and
skip with a message otherwise.

## Validation procedure

1. `dotnet build` shows 0 warnings, 0 errors; `dotnet test` all pass (unit and, when the environment allows, integration).
2. Round-trip suite passes for a generated minimal disc and for each new writer feature.
3. GUI headless tests (`tests/BluRayMakerPro9000.Ui.Tests`) pass; for visible GUI changes, also check on a real Windows
   and Linux desktop (`tools/vm-gui-test` automates this for Hyper-V VMs with the shared vm-gui-test harness).
4. `bdmaker doctor` passes on a clean checkout (tools located, versions logged).
5. Pull request reviewed before merge (`CONTRIBUTING.md`); CHANGELOG.md updated.

## References

- `Project Specific Guidelines/*.md`; `CONTRIBUTING.md`; ADR-0001
  (`docs/decisions/0001-database-driven-csharp-authoring-tool.md`); [docs/architecture/overview.md](../architecture/overview.md);
  [bdmv-file-formats.md](../research/bdmv-file-formats.md), [interactive-graphics.md](../research/interactive-graphics.md), references.md (libbluray, tsMuxer).

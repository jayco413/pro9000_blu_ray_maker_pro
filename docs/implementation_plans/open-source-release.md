# Implementation Plan: open-source release (code, build, CI side)

## Objective and request summary

Prepare Blu Ray Maker Pro 9000 to become a public MIT open-source project. This plan covers the code / build / CI
side; a second agent handles the documentation (all `*.md` except this plan and
`User Documentation/CONFIGURATION.md`, `docs/`, `Project Specific Guidelines/`, issue/PR templates, `LICENSE`).

1. Vendor the MIT JayCo413.* packages into `eng/packages/` and point `nuget.config` at it (plus nuget.org).
2. Generic shipped configuration, an optional per-user / `BDMAKER_CONFIG_DIR` override layer, `CONFIGURATION.md`.
3. Remove owner-specific names, hosts and paths from code, tests, scripts and tools; move owner infrastructure
   scripts out to the maintainer's operational workspace (`reorg/to-production/`) for the private production repo.
4. Ship helper scripts (`scripts/disc/`) next to `bdmaker` in the MSI and release archives.
5. CI (`ci.yml`), release (`release.yml`), `dependabot.yml`, packaging script `eng/package.ps1`.
6. Validate on Windows and Linux; build the MSI once and check its content.

## Branch and workspace

- Branch `feature/open-source-release` in the maintainer's checkout (shared with the docs agent). This agent does not
  commit; the coordinator commits.
- Operational workspace: the maintainer's operational workspace, folder `reorg/` (owner files moved out under
  `to-production/`, restore/package/test logs under `validation/`).

## Delegation record

```yaml
- duty: open-source release, code/build/CI side
  routing: "[Model: anthropic/claude-opus-5-5]"
  delegated_by: coordinator Claude Code session, Agent tool
  harness_note: Claude Code session; no OpenCode Task tool available, so no further delegation.
  may_modify_files: yes, code/build/CI files only (not the docs agent's files)
  expected_output: uncommitted changes on feature/open-source-release; structured handoff
  verification: build 0 warnings, dotnet test on Windows and WSL Ubuntu, clean restore, package script, MSI content
```

## Applicability Summary

- [x] Applicable - `AGENTS.md` (repo + shared): read-only sources, no production database, loopback-only tests.
- [x] Applicable - `CHECKIN_GUIDELINES.md`: no commits by this agent; the coordinator commits.
- [x] Applicable (adapted) - `MODEL_DELEGATION_GUIDELINES.md`: delegated child; no OpenCode route in this harness.
- [x] Applicable - `IMPLEMENTATION_PLAN_GUIDELINES.md`: this file.
- [x] Applicable - `CSHARP_GUIDELINES.md`: brace namespaces, one type per file, XML docs, testable logic.
- [x] Applicable - `CONFIGURATION_GUIDELINES.md`: the five environment files stay; only their values become generic.
- [x] Applicable - `WINDOWS_INSTALLER_GUIDELINES.md`: MSI content changes (scripts folder); MSI built, not installed.
- [x] Conditional - `DOTNET_PROJECT_METADATA_GUIDELINES.md`: version flows from `Directory.Build.props`; tag version
  passed to packaging.
- [x] Not applicable - `DESKTOP_WPF_GUIDELINES.md`, `JAVA_DESKTOP_GUIDELINES.md`, `JAVASCRIPT_GUIDELINES.md`,
  `CSS_GUIDELINES.md`, `HTML_FRONTEND_GUIDELINES.md`, `WEB_DEVELOPMENT_GUIDELINES.md`, `SAVE_FILE_GUIDELINES.md`: no
  such code touched.
- [x] Conditional - `DATABASE_GUIDELINES.md`: no schema change; database tests only on loopback PostgreSQL.
- [x] Applicable - `USER_DOCUMENTATION_GUIDELINES.md`: `User Documentation/CONFIGURATION.md`.
- [x] Applicable - `SOLUTION_STRUCTURE_GUIDELINES.md`: pipelines listed in a `Pipelines` solution folder.

## Implementation checklist

- [x] [Model: anthropic/claude-opus-5-5] 2a Owner appsettings (GUI + CLI, all six each) copied verbatim to
  `reorg/to-production/config/bdmaker/` before any change; plus a ready-to-use `override/` folder that adds
  `StudioDatabase:ProductionDatabase` for the owner's production database.
- [x] [Model: anthropic/claude-opus-5-5] 1 Vendored `JayCo413.DataManager.Base` 2.1.1, `JayCo413.DataManager.PostgreSql`
  2.1.1 (its only JayCo413 dependency is Base) and `JayCo413.AvaloniaMdi` 1.0.0 into `eng/packages/` (byte-identical
  to the NuGet cache: SHA-512 compared), `eng/packages/README.md`, `nuget.config` (source `eng/packages` mapped to
  `JayCo413.*`; nuget.org mapped to `*` and `JayCo413.*`), `.gitattributes` `*.nupkg binary`. Clean restore proven.
- [x] [Model: anthropic/claude-opus-5-5] 2b Generic appsettings: `localhost`, `bdmaker`/`bdmaker_dev`,
  `bdmaker-db`/`bdmaker-dev-db`, `ProductionDatabase` `bdmaker`, TLS off only in LocalDevelopment, empty workspaces
  (per-user defaults at runtime), empty read-only roots, tools `ffmpeg`/`ffprobe`/`tsMuxeR` from PATH.
- [x] [Model: anthropic/claude-opus-5-5] 2c Override layer (`StudioConfigurationLoader`, `StudioUserDirectories`),
  `StudioSettings.OverrideDirectory/OverrideFiles`, doctor check "configuration overrides", unit tests,
  `User Documentation/CONFIGURATION.md`.
- [x] [Model: anthropic/claude-opus-5-5] 2d (added) Production write guard made configurable
  (`StudioDatabase:ProductionDatabase`) instead of the hard-coded owner database name.
- [x] [Model: anthropic/claude-opus-5-5] 2e (added) Doctor: bare command names looked up on PATH; on Linux the
  `Wsl*` tools are checked natively instead of through `wsl.exe`; PATH separator follows the checked platform.
- [x] [Model: anthropic/claude-opus-5-5] 3 Owner specifics removed from code/tests/scripts/tools; owner scripts and
  disc-specific tests moved to `reorg/to-production/` with `MOVED.md`; real-plan tests use `BDMAKER_REAL_PLAN`;
  UI test scratch output uses `BDMAKER_TEST_OUTPUT` or temp; `tools/vm-gui-test` driven by `BDMAKER_VM_*` (README).
- [x] [Model: anthropic/claude-opus-5-5] 4 Shippable scripts in `scripts/disc/` (`make-udf-iso.ps1` with derived
  label, `validate-libbluray.sh`, `verify-iso.sh`, `build-libbluray-tools.sh`); MSI and archives ship them as `scripts/`.
- [x] [Model: anthropic/claude-opus-5-5] 5 `.github/workflows/ci.yml`, `release.yml`, `.github/dependabot.yml`,
  `eng/package.ps1`, `eng/check-portability.sh`; `Pipelines` solution folder.
- [x] [Model: anthropic/claude-opus-5-5] 5b (added) AppSupport tests made platform-correct (they failed on Linux
  before this work: budget tests used a Windows-only root, guard tests assumed Windows separators).
- [x] [Model: anthropic/claude-opus-5-5] 6 Validation on Windows and WSL Ubuntu, MSI admin extract.
- [ ] CI run on GitHub (needs a push; the coordinator pushes).

## Design decisions

- Override folder: `BDMAKER_CONFIG_DIR` if set (must exist, else `StudioConfigurationException`), else
  `%APPDATA%\BluRayMakerPro9000` (Windows) or `$XDG_CONFIG_HOME/BluRayMakerPro9000` / `~/.config/BluRayMakerPro9000`
  (Linux; a relative `XDG_CONFIG_HOME` is ignored per the XDG spec). Files `appsettings.json` and
  `appsettings.<Environment>.json`, both optional. Order: exe-folder files, override files, `BDMAKER_` variables.
- Empty workspaces default to `<data dir>/media` and `<data dir>/work`, data dir `%LOCALAPPDATA%\BluRayMakerPro9000`
  or `$XDG_DATA_HOME`/`~/.local/share` + `BluRayMakerPro9000`; applied in `Load`, not `Bind`, so `Bind` stays pure.
- The loader takes an explicit `isWindows` (overload) and the doctor an optional `isWindows`, so both are tested for
  both platforms on any OS.
- CI database: GitHub service containers only run on Linux runners, so instead of a `services:` block in the
  windows/ubuntu matrix the Linux leg starts the runner's preinstalled PostgreSQL with the repository's own
  `scripts/wsl/setup-local-test-postgres.sh` (role `bdstudio_test`, trust on 127.0.0.1 only) and sets
  `BDMAKER_TEST_POSTGRES`. Windows legs skip the database tests as before.
- Release assets: `bdmaker-<v>-win-x64.zip`, `bdmaker-<v>-linux-x64.tar.gz`, `BluRayMakerPro9000-<v>-Setup.msi`,
  `SHA256SUMS`; archive root holds `bdmaker(.exe)`, `BluRayMakerPro9000(.exe)`, `appsettings*.json`,
  `StudioDatabasePartials/`, `scripts/`, `LICENSE`, `README.md`, `CHANGELOG.md`. Release notes are the CHANGELOG section.
- The disc-specific real-plan walk-throughs moved out; generic real-plan tests remain (lint, top menu to title).
- SQL partial comments that name the old roles were left unchanged: partials are hash-checked, and any edit would
  mark them "edited" on every existing deployment.

## Affected paths and verification

| Path | Verification |
|---|---|
| `nuget.config`, `eng/packages/*` | Clean restore into an empty `--packages` folder + `--no-incremental` build: 0 warnings |
| `StudioConfigurationLoader`, `StudioUserDirectories`, `StudioSettings` | `ConfigurationTests` (12 tests incl. override, missing dir, per-user, XDG, workspace defaults); live `bdmaker doctor` with `BDMAKER_CONFIG_DIR` (loaded / missing-folder error exit 3) |
| `StudioDoctor` | `DoctorTests` incl. `BareCommandNamesAreLookedUpOnPath`, `OnLinuxTheLinuxToolsAreCheckedNativelyWithoutWsl`, `LoadedConfigurationOverridesAreReported`; live doctor run from the unzipped release |
| `ProductionDatabaseGuard`, `WriteGuard` | `IdentityAndGuardTests.ProductionWritesNeed...`, `Cli.Tests.ProductionGuardTests` |
| appsettings (both apps) | Loader tests; live doctor; MSI/zip content |
| Test sample data renames | Full test runs (Windows, Linux) |
| Real-plan tests | Skip without `BDMAKER_REAL_PLAN` (3 skips on each OS) |
| `scripts/disc/make-udf-iso.ps1` | Parser check; built a UDF 2.50 image from a dummy folder (derived label `MY_DISC_01`) |
| `scripts/disc/*.sh`, `tests/integration-poc/make-test-media.sh`, `scripts/credentials/Test-PostgresLogin.sh` | `bash -n`; not run end to end (needs libbluray/ISO/media/network DB) |
| `scripts/wsl/setup-local-test-postgres.sh` | Run in WSL (start-before-`SHOW hba_file` order fix) |
| `tools/vm-gui-test/*` | Python AST parse, PowerShell parser, `bash -n`; not run (opt-in, needs VMs) |
| `eng/package.ps1`, wixproj, `Package.wxs` | Windows: zip + MSI built, `bdmaker --version/--help` from the unzipped folder; MSI admin extract shows `scripts\` and `LICENSE`. Linux: tar.gz built in WSL, execute bits, `bdmaker --version` |
| `ci.yml`, `release.yml`, `dependabot.yml` | YAML parse; steps exercised locally (restore/build/test, setup script, package script); not yet run on GitHub |
| `eng/check-portability.sh` | Passes on the tree |

## Validation record

- Windows, `dotnet build BluRayMakerPro9000.slnx --no-incremental`: 0 warnings, 0 errors.
- Windows, `dotnet test BluRayMakerPro9000.slnx` (loopback PostgreSQL in WSL up): AppSupport 101/101, Domain 94/94,
  Cli 28/28, Authoring 196 passed + 2 skipped (real plan), Ui 86 passed + 1 skipped (real plan), Data.Postgres 57/57.
  Total 562 passed, 3 skipped, 0 failed.
- WSL Ubuntu, SDK 10.0.404 installed user-locally (`dotnet-install.sh --jsonfile global.json`), copy without bin/obj,
  `dotnet build -c Release`: 0 warnings; `dotnet test`: AppSupport 100 + 1 skipped (Windows-only guard fact), Domain 94,
  Cli 28, Authoring 196 + 2 skipped, Ui 86 + 1 skipped (headless Avalonia runs on Linux), Data.Postgres 57. Total 561
  passed, 4 skipped, 0 failed. First Linux run found 7 AppSupport failures (2 from the doctor PATH separator, 5
  pre-existing Windows-path assumptions in tests); fixed and rerun green.
- Clean restore: `dotnet restore BluRayMakerPro9000.slnx --packages <empty folder> --no-cache` restored all 14
  projects; JayCo413 packages came from `eng/packages`.
- Packaging (Windows): `pwsh -File eng/package.ps1 -SmokeTest -Msi`: `bdmaker-0.1.0-win-x64.zip` (51.8 MB), MSI
  (42 MB), `bdmaker --version` = `0.1.0+<commit>`, `--help` exit 0, MSI build 0 warnings. `msiexec /a` admin extract
  (no install) shows `Blu Ray Maker Pro 9000\scripts\{build-libbluray-tools.sh,make-udf-iso.ps1,validate-libbluray.sh,verify-iso.sh}`.
- Packaging (Linux, pwsh 7.7.1 user-local in WSL): `bdmaker-0.1.0-linux-x64.tar.gz` (47.8 MB), `bdmaker --version` = 0.1.0.
- `bash eng/check-portability.sh`: passed.

## Deviations

- No `services: postgres` block in CI (Linux-only feature in a mixed matrix); the runner's PostgreSQL plus the repo
  setup script is used instead (same role and trust rules as local development).
- The MSI asset is named `BluRayMakerPro9000-<version>-Setup.msi` to match `User Documentation/INSTALLATION.md`.
- Added the portability check, configurable production database name, Linux-native doctor tool checks and Linux test
  fixes (not in the original task list; needed for a public, cross-platform CI).
- Small edits in docs-agent files after it finished (stale script paths, archive contents, shared-guidelines pointers):
  `AGENTS.md`, `CLAUDE.md`, `Project Specific Guidelines/README.md`, `README.md`, `User Documentation/INSTALLATION.md`,
  `docs/guidelines/software-development.md`, `docs/testing/poc-report.md`.
- Owner direction (2026-12-12): the public repository gets no internal shared guidelines. AGENTS.md now carries a short
  set of generic engineering rules (branches/PRs, tests, portability, no secrets, plans, docs); all pointers to the
  maintainer's guideline folder were removed from AGENTS.md, CLAUDE.md and `Project Specific Guidelines/`.
- `eng/check-portability.sh` keeps only generic patterns (user profile paths, internal DNS suffixes, private address
  ranges); maintainer-specific names come from the `PORTABILITY_EXTRA_PATTERNS` repository secret in CI or a
  git-ignored `eng/portability-patterns.local`, so the public script does not publish them.
- CI: the gitleaks job needed `pull-requests: read` (the action lists the PR's commits through the API).

## Lessons Learned

- Test fixtures that build "absolute" paths like `C:` + separator are only absolute on Windows; cross-platform CI
  exposes them. Use a per-OS root (or the temp folder) in tests that resolve full paths.
- Hash-checked migration partials make even comment edits breaking; keep historical names in SQL comments.
- A setup script that queries a server before starting it works only where the server is already running; CI runners
  start cold.

## Commits and pull requests

The code/CI and docs agents made no commits; the coordinating session committed on `feature/open-source-release`.
PR #1 (`feature/gui` -> `develop`, merged after local tests: 559 passed), PR #2 (this branch -> `develop`).

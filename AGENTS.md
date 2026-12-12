# AGENTS.md

Instructions for AI coding agents (and a useful summary for human contributors).

- Follow the project conventions in `Project Specific Guidelines/` (index: `Project Specific Guidelines/README.md`)
  and [CONTRIBUTING.md](CONTRIBUTING.md).
- Then read [docs/ROADMAP.md](docs/ROADMAP.md) and the active plan in `docs/implementation_plans/`, if there is one
  for your task.

## 1. What this repository is

**Blu Ray Maker Pro 9000** is an open-source (MIT), **database-driven** Blu-ray Video authoring tool (C#/.NET 10).
Projects are stored in PostgreSQL; the tool is used through a **cross-platform Avalonia GUI** (Windows and Linux;
window-in-window MDI from the `JayCo413.AvaloniaMdi` package) and the **`bdmaker` command line**, which is how agents
and scripts drive it. A disc = a project in the database + its assets + the build. It ships as an MSI for Windows and
as self-contained `bdmaker` archives for Windows and Linux.

The repository also holds the tool's **knowledge library**: Blu-ray research, engineering guidelines, ADRs and test
records in `docs/`, and an index of external references in `library/INDEX.md`.

Disc productions (films, encode and menu scripts, project exports, release checklists) live in their own
repositories and consume released builds of this tool. Do not add production-specific content here: no film titles,
media, artwork, private paths, host names or credentials.

## 2. Product requirements (never weaken)

- Output must be a standards-compliant Blu-ray Video disc (BDMV in UDF 2.50), never a data disc. **Compatibility
  beats features.** Targets: standalone players, game consoles, PC players, VLC+libbluray. Keep standards
  compliance, software validation and hardware testing distinct; never claim hardware results that were not obtained.
- No needless transcoding, no upscaling SD to advertise HD, no aggressive denoise, sharpening, frame interpolation or
  generative restoration in the default pipeline.
- The database is the source of truth for a project; JSON exports and built images are reproducible from it.
- Rules for disc content (capacity, encoding, menus, navigation, subtitles, QA, release) are in `docs/guidelines/`.

## 3. Source asset protection (hard rules)

- Source media are read-only, including every configured `MediaRoots:ReadOnly` root and other repositories. Never
  modify, move, rename, delete or overwrite originals; never let a tool write sidecars beside them.
- Processing happens only in the configured workspaces (`Workspace:MediaRoot`, `Workspace:OperationalRoot`) or in the
  repository's gitignored `workspace/`, `cache/`, `output/`.
- Tests never touch a non-loopback database and never use real media; generate synthetic media.
- No secrets in git, configuration files or logs. Configuration names a credential target; the password lives in the
  OS credential store.
- Never invent test results, hardware results or history.

## 4. Where things are

```
AGENTS.md  CLAUDE.md  README.md  CHANGELOG.md  CONTRIBUTING.md  SECURITY.md  LICENSE  BluRayMakerPro9000.slnx
Directory.Build.props  nuget.config
Assets/                        AppIcon.ico (+ source PNG) and toolbar icons
BluRayMakerPro9000/            Avalonia GUI
BluRayMakerPro9000.Cli/        command line (bdmaker)
BluRayMakerPro9000.Installer/  WiX 5 MSI; not built by the solution by default
src/                           libraries (domain, authoring, media, data, app support) and their tests
tests/                         UI tests and the proof-of-concept disc builder (tests/integration-poc/)
database/bluraystudio/postgresql/   SQL partials (DataManager migrations)
eng/                           packaging script and vendored NuGet packages
scripts/                       disc/ (image and libbluray helpers, shipped in releases), wsl/ (local test PostgreSQL),
                               credentials/ (store a database password in the OS credential store, test a login)
tools/vm-gui-test/             real-desktop GUI test config for the shared vm-gui-test harness (Windows/Ubuntu VMs)
Project Specific Guidelines/   code conventions for this solution (start at README.md)
docs/                          ROADMAP.md, architecture/, decisions/, research/, guidelines/, testing/,
                               implementation_plans/ (one plan per development endeavor)
User Documentation/            end-user docs per endpoint, installation and configuration
library/                       INDEX.md committed; library/files/ gitignored
workspace/ cache/ output/ tools/bin/   gitignored
```

## 5. Engineering rules

- **Branches and PRs:** `feature/<short-name>` from `develop`, pull request to `develop`; release PRs go `develop` to
  `master`, and a `v*` tag on `master` builds the release. Never commit straight to `develop` or `master`. Keep pull
  requests focused and say how you tested.
- **Tests:** every change comes with tests; CI (Windows and Ubuntu) must be green with zero build warnings. Run
  `dotnet build` and `dotnet test` before you push.
- **Portability:** the repository must build and test on a fresh clone on any machine. No drive letters, user
  folders, absolute paths, host names, IP addresses or machine names in code, configuration, tests, scripts or docs
  (use placeholders in examples, settings for anything machine-specific). `eng/check-portability.sh` enforces this
  in CI.
- **No secrets:** never commit passwords, keys, tokens or connection strings with credentials; never print them to
  logs or pass them on a command line. Configuration names a credential target; the secret stays in the OS store.
- **Plans:** non-trivial work gets a plan in `docs/implementation_plans/` (objective, checklist, validation record),
  kept up to date as you go.
- **Docs:** user-visible changes update `User Documentation/` and `CHANGELOG.md` (*Unreleased*).

## 6. Definition of done (for a change)

Builds with 0 warnings; all automated tests pass (database integration tests against a loopback test PostgreSQL,
`scripts/wsl/setup-local-test-postgres.sh` or `BDMAKER_TEST_POSTGRES`); user documentation and `CHANGELOG.md`
updated; the MSI builds when packaging inputs change; disc-format changes validated with the libbluray tools (and, for
navigation changes, a walk through the menus in VLC or the editor's preview).

## 7. Resuming after context loss

1. Read this file, `Project Specific Guidelines/README.md` and `CONTRIBUTING.md`.
2. Read `docs/ROADMAP.md` and the active plan in `docs/implementation_plans/`.
3. `git status`, `git log --oneline -20`, current branch.
4. `bdmaker doctor` (or `dotnet run --project BluRayMakerPro9000.Cli -- doctor`).
5. Continue the plan's first open item.

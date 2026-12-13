# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Before 1.0, minor versions may contain breaking changes.

## [Unreleased]

## [0.1.1] - 2026-12-13

### Added

- `BDMAKER_ENVIRONMENT` selects the environment when `DOTNET_ENVIRONMENT` is not set. It is read only by this
  product, so it is the variable to set for a user account; the docs no longer tell you to set `DOTNET_ENVIRONMENT`
  account-wide (every .NET program reads that one). `DOTNET_ENVIRONMENT` still works and wins when both are set.

### Changed

- The opt-in real-desktop GUI test now runs on the shared
  [vm-gui-test](https://github.com/jayco413/jayco413_vm_gui_test) harness: `tools/vm-gui-test` holds only its
  `vm-gui-test.json` and a README (the copied driver scripts are gone); the disc plan it uses is named by
  `BDMAKER_GUI_TEST_PLAN`.
- The `JayCo413.AvaloniaMdi` and `JayCo413.DataManager.*` packages now restore from nuget.org; the vendored
  `eng/packages` folder and its package source are gone. `JayCo413.DataManager.Base` and `.PostgreSql` move from
  2.1.1 to 2.1.2 (package metadata only; no API or behavior change).

## [0.1.0] - 2026-12-12

First public release, under the MIT License. Development started in December 2026 as an in-house tool that authored
a complete four-feature BD-25 collection; this release makes it a standalone open-source project.

### Added

- Project database on PostgreSQL: schema partials with hash-checked deployment (`bdmaker db deploy|status`),
  projects, assets, titles, segments, chapters, audio and subtitle tracks, menus, pages, elements and actions;
  validation (references, navigation dead ends, chapter numbering and durations); optimistic concurrency
  (`row_version`) and trigger-maintained audit columns with actor attribution.
- Deterministic project JSON export with a provenance sidecar, and transactional import (optionally with new ids).
- Pure C# authoring library: `index.bdmv`, `MovieObject.bdmv`, MPLS, CLPI, `sound.bdmv` writers, HDMV
  interactive-graphics encoder (ICS/PDS/ODS, pages, button states) and navigation compiler.
- `bdmaker disc build`: writes BDMV (with BACKUP) and CERTIFICATE from a disc plan and tsMuxeR clips.
- `bdmaker disc inject-ig`: always-on in-film menu button added to existing title clips without re-encoding or
  moving any original packet ([ADR-0004](docs/decisions/0004-in-film-menu-button.md)).
- `bdmaker` command line with `doctor`, `db`, `project`, `validate`, `asset`, `title`, `chapter` and `disc`
  commands, `--json` output, stable exit codes and a production-database write guard.
- Avalonia desktop editor for Windows and Linux ([ADR-0005](docs/decisions/0005-avalonia-gui-with-mdi.md)): project
  explorer, WYSIWYG menu designer, disc plan preview with a simulated remote, plan check, capacity budget and build
  windows.
- Database password lookup from Windows Credential Manager or, on Linux, libsecret (`secret-tool`).
- Read-only media roots: outputs under configured source roots are refused.
- Generic shipped configuration with an optional per-user override folder
  ([CONFIGURATION.md](User%20Documentation/CONFIGURATION.md)).
- Windows MSI installer, self-contained `bdmaker` archives for Windows and Linux with UDF image and libbluray check
  helper scripts, and CI on Windows and Ubuntu.
- Proof-of-concept disc and libbluray/VLC validation scripts ([poc-report.md](docs/testing/poc-report.md)).
- Research library and engineering guidelines on BDMV formats, HDMV navigation, IG menus, encoding, subtitles,
  capacity and player compatibility.

[Unreleased]: https://github.com/jayco413/pro9000_blu_ray_maker_pro/compare/v0.1.1...HEAD
[0.1.1]: https://github.com/jayco413/pro9000_blu_ray_maker_pro/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/jayco413/pro9000_blu_ray_maker_pro/releases/tag/v0.1.0

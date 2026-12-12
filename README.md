# Blu Ray Maker Pro 9000

A database-driven **Blu-ray Video authoring tool** for Windows and Linux, written in C# (.NET 10). It has two front
ends over the same services: an Avalonia desktop editor and the `bdmaker` command line, which scripts and AI coding
agents can drive. Projects live in PostgreSQL. The tool writes standards-compliant BDMV discs with HDMV
interactive-graphics menus, chapters, subtitles and an always-on in-film menu button, ready to be packed into a
UDF 2.50 image and burned.

![The Blu Ray Maker Pro 9000 main window on Windows](docs/images/main-window-windows.png)

## Status

**Early software, v0.1.0.** The disc-format core (BDMV writers, IG menu encoder, navigation compiler) has built and
validated a complete four-feature BD-25 disc with menus, checked with libbluray and VLC. The end-to-end pipeline is
not finished yet: `bdmaker disc build` currently takes a disc plan (`disc-plan.json`) plus tsMuxeR-muxed clips, and
encoding, menu rendering and muxing are done outside the tool. See [docs/ROADMAP.md](docs/ROADMAP.md) for what works
and what comes next. Expect breaking changes before 1.0.

## Features

- **Projects in PostgreSQL**: titles, source segments, chapters, audio and subtitle tracks, menus, pages, buttons and
  their actions, with validation (no dead-end navigation, chapter order, durations), optimistic concurrency and an
  audit trail. Deterministic JSON export and import for review and recovery.
- **Pure C# BDMV authoring**: `index.bdmv`, `MovieObject.bdmv`, playlists (MPLS), clip info (CLPI), `sound.bdmv`, the
  HDMV interactive-graphics (IG) encoder and a navigation compiler. Same model in, same bytes out.
- **Always-on in-film menu button** ([ADR-0004](docs/decisions/0004-in-film-menu-button.md)): added to existing
  title clips without re-encoding, so viewers with only arrows and OK (for example over HDMI-CEC) can get back to the
  menu.
- **Desktop editor** (Avalonia, classic window-in-window layout): project explorer, WYSIWYG menu designer with
  safe-area overlays and navigation arrows, disc plan preview with a simulated remote control, plan check, capacity
  budget and build windows.
- **`bdmaker` command line**: every capability is scriptable, with `--json` output and stable exit codes.
- **Safety first**: configured source media roots are treated as read-only, outputs under them are refused, and
  writes to a production database need an explicit confirmation.
- **Knowledge library**: research notes on BDMV file formats, HDMV navigation, IG menus, encoding, capacity and player
  compatibility in [docs/research/](docs/research/), with practical rules in [docs/guidelines/](docs/guidelines/).

## Install

Download a release from the [Releases page](https://github.com/jayco413/pro9000_blu_ray_maker_pro/releases):

| Platform | Download | Contents |
|---|---|---|
| Windows x64 | `BluRayMakerPro9000-<version>-Setup.msi` | Desktop app and `bdmaker`, self-contained, `bdmaker` added to `PATH` |
| Windows x64 | `bdmaker-<version>-win-x64.zip` | Desktop app and `bdmaker`, self-contained, no installer |
| Linux x64 | `bdmaker-<version>-linux-x64.tar.gz` | Desktop app and `bdmaker`, self-contained |

The archives include a `scripts/` folder with helpers for making a UDF 2.50 image and checking a disc with the
libbluray tools. Details: [User Documentation/INSTALLATION.md](User%20Documentation/INSTALLATION.md). On Linux, the
desktop app (`BluRayMakerPro9000`) needs the usual X11 or Wayland desktop libraries.

### Prerequisites

- **FFmpeg** (`ffmpeg`, `ffprobe`) and **tsMuxeR** on `PATH` or configured.
- **PostgreSQL** (13 or newer) for projects. Not needed for the disc plan windows or `bdmaker disc` commands.
- Optional, for validation: the **libbluray** command-line tools (`index_dump`, `mpls_dump`, `clpi_dump`,
  `hdmv_test`, `bd_info`; build them with `scripts/disc/build-libbluray-tools.sh`), on Windows through **WSL**;
  `mkudffs`/`xorriso` for images; VLC for playback checks.

Configuration (database host, credentials, tool paths, workspaces, read-only media roots) is described in
[User Documentation/CONFIGURATION.md](User%20Documentation/CONFIGURATION.md). `bdmaker doctor` checks all of it.

## Quick start (command line)

```sh
export DOTNET_ENVIRONMENT=Development        # PowerShell: $env:DOTNET_ENVIRONMENT = 'Development'
bdmaker doctor                               # tools, WSL, database, media roots, workspaces
bdmaker db deploy                            # create or upgrade the schema in the configured database
bdmaker project create --slug my-disc --title "My Disc"
bdmaker asset add   --project my-disc --path /media/feature.mkv --rights owned
bdmaker title add   --project my-disc --name "Feature" --asset feature.mkv
bdmaker chapter add --project my-disc --title "Feature" --name "Opening" --start 0
bdmaker validate    --project my-disc
bdmaker project export --project my-disc     # deterministic JSON snapshot

# Build a BDMV folder from a disc plan and tsMuxeR clips, then add the in-film menu button
bdmaker disc inject-ig --plan disc-plan.json --clips clips --out clips-ig
bdmaker disc build     --plan disc-plan.json --clips clips-ig --out disc
```

Run `bdmaker --help` or `bdmaker <command> --help` for every option. Command reference:
[User Documentation/BluRayMakerPro9000.Cli/INDEX.md](User%20Documentation/BluRayMakerPro9000.Cli/INDEX.md).

## Build from source

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). All NuGet dependencies restore from nuget.org and
`eng/packages/`.

```sh
dotnet build BluRayMakerPro9000.slnx
dotnet test  BluRayMakerPro9000.slnx
dotnet run --project BluRayMakerPro9000          # desktop app
dotnet run --project BluRayMakerPro9000.Cli -- --help
dotnet build BluRayMakerPro9000.Installer -c Release   # Windows MSI (WiX 5, restored by NuGet)
```

Database integration tests need a **loopback** PostgreSQL server; they skip with a message when none is reachable.
Set one up in WSL or on Linux with `scripts/wsl/setup-local-test-postgres.sh` (creates a `bdstudio_test` role with
trust on 127.0.0.1 only), or point `BDMAKER_TEST_POSTGRES` at your own loopback connection string. Tests never use a
non-loopback server.

## Documentation

| Where | What |
|---|---|
| [User Documentation/](User%20Documentation/USER_DOCUMENTATION.md) | Installing, configuring and using the editor and `bdmaker` |
| [docs/ROADMAP.md](docs/ROADMAP.md) | What works and what is planned |
| [docs/architecture/](docs/architecture/overview.md) | Architecture overview and database design |
| [docs/decisions/](docs/decisions/) | Architecture decision records |
| [docs/research/](docs/research/) | Blu-ray format research (BDMV, HDMV, IG, encoding, capacity, compatibility) |
| [docs/guidelines/](docs/guidelines/README.md) | Practical engineering rules for authoring discs |
| [docs/testing/poc-report.md](docs/testing/poc-report.md) | The proof-of-concept disc and how it was validated |
| [Project Specific Guidelines/](Project%20Specific%20Guidelines/README.md) | Code and architecture conventions |
| [library/INDEX.md](library/INDEX.md) | Index of external references (links only) |

Disc productions (the films, their encode scripts and menu artwork) live in their own repositories and use released
builds of this tool.

## Contributing

Contributions are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md).
Report security problems privately as described in [SECURITY.md](SECURITY.md). AI coding agents start with
[AGENTS.md](AGENTS.md).

## License and trademarks

Released under the [MIT License](LICENSE). Copyright (c) 2026 Slade Digital, LLC.

"Blu-ray", "Blu-ray Disc" and related marks are trademarks of the Blu-ray Disc Association. This project is not
affiliated with, endorsed by or licensed by the Blu-ray Disc Association, and it does not use its logos. Other product
names (FFmpeg, tsMuxeR, libbluray, VLC, PostgreSQL, Windows, Linux) belong to their respective owners. Authoring a
disc does not grant any right to the content on it: make sure you hold the rights to what you put on a disc.

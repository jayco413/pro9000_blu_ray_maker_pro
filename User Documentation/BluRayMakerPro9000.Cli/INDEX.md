# bdmaker (command line)

`bdmaker` is the complete scriptable interface to Blu Ray Maker Pro 9000. Everything the desktop editor does with a
project can be done here, so scripts and AI coding agents can drive it.

Before the first run, set `BDMAKER_ENVIRONMENT` and configure the database (see [INSTALLATION.md](../INSTALLATION.md)
and [CONFIGURATION.md](../CONFIGURATION.md)). `bdmaker --help` and `bdmaker <command> --help` list every option.

## Common options

| Option | Meaning |
|---|---|
| `--json` | Print machine-readable JSON instead of text. |
| `--confirm-database <name>` | Confirms an intended write in the Production environment; must name the configured database. |
| `-p, --project <slug>` | The project, by its slug (lowercase letters, digits and single hyphens). |
| `--version` | Print the version. |

Times are written `[[hh:]mm:]ss[.fff]`.

## Exit codes

| Code | Meaning |
|---|---|
| 0 | OK |
| 1 | Validation failure |
| 2 | Usage error |
| 3 | Environment or tool missing |
| 4 | Database error |
| 5 | Stage failure |

## Commands

### doctor

`bdmaker doctor` checks the external tools, WSL (on Windows), the database connection, the read-only media roots and
the workspaces, and says what to do about anything missing.

### db

| Command | What it does |
|---|---|
| `db deploy` | Applies pending schema partials (`database/bluraystudio/postgresql`) to the configured database. Refuses an edited, already-applied partial. |
| `db status` | Read-only: server, login, TLS, schema, applied and pending partials, tables, project count. |

### project

| Command | What it does |
|---|---|
| `project create --slug <slug> --title <name> [--disc-title <title>]` | Creates a project. |
| `project list` | Lists projects. |
| `project show -p <slug>` | Shows a project and what it contains. |
| `project validate -p <slug>` | Same as `validate`. |
| `project export -p <slug> [--out <file>]` | Writes the deterministic JSON export (default `projects/<slug>/project.json` under the current folder) and a `.provenance.json` sidecar. |
| `project import -f <file> [--slug <slug>] [--new-ids]` | Imports an export into a new or empty project; `--new-ids` copies a project within one database. |

### validate

`bdmaker validate -p <slug>` checks chapters, tracks, segments, menus and navigation. Exit code 1 when there are
errors.

### asset

| Command | What it does |
|---|---|
| `asset add -p <slug> --path <file> [--kind <kind>] [--name <name>] [--rights <status>] [--notes <text>]` | Registers a source file. Its size and modification time are recorded; the file is never copied or changed. Files under a read-only root are flagged. |
| `asset list -p <slug>` | Lists the project's assets. |

Kinds: `video` (default), `audio`, `subtitle`, `image`, `font`, `sound_effect`, `document`, `other`. Rights:
`unknown` (default), `owned`, `licensed`, `open_license`, `needs_clearance`, `excluded`.

### title

| Command | What it does |
|---|---|
| `title add -p <slug> --name <name> [--kind feature\|gallery\|supplement\|trailer] [--number <n>] [--year <y>] [--order <n>] [--asset <asset> [--start <t>] [--end <t>]]` | Adds a title, optionally with its first source segment (`--asset` takes an id, path or name). |
| `title list -p <slug>` | Lists the project's titles. |

### chapter

| Command | What it does |
|---|---|
| `chapter add -p <slug> -t <title> --name <name> --start <t> [--number <n>] [--thumbnail <t>]` | Adds a chapter; refused if it breaks numbering, order or the title's duration. `-t` takes an id, production number or display name. |
| `chapter list -p <slug> -t <title>` | Lists a title's chapters. |

### disc

These commands work from a **disc plan** (`disc-plan.json`, format `bluray-studio-disc-plan`): the finished disc's
titles, chapters, menus with their rendered artwork, and button actions. They need no database.

| Command | What it does |
|---|---|
| `disc build --plan <file> --clips <folder> --out <folder>` | Writes BDMV (with BACKUP) and CERTIFICATE from the plan and the tsMuxeR outputs `<clip>_bd/BDMV` in the clips folder. The output folder is replaced only if it holds nothing but a previous disc. |
| `disc inject-ig --plan <file> --clips <folder> --out <folder> [--only <ids>] [--no-verify]` | Adds the always-on in-film menu button ([ADR-0004](../../docs/decisions/0004-in-film-menu-button.md)) to copies of the title clips. The original clips are read only; every original packet is kept and each new clip is re-read and verified unless `--no-verify`. |

Outputs under a configured read-only media root are refused.

## Example

```sh
export BDMAKER_ENVIRONMENT=Development
bdmaker doctor
bdmaker db deploy
bdmaker project create --slug my-disc --title "My Disc"
bdmaker asset add   -p my-disc --path /media/feature.mkv --rights owned
bdmaker title add   -p my-disc --name "Feature" --asset feature.mkv
bdmaker chapter add -p my-disc -t "Feature" --name "Opening" --start 0
bdmaker validate    -p my-disc

bdmaker disc inject-ig --plan disc-plan.json --clips clips --out clips-ig
bdmaker disc build     --plan disc-plan.json --clips clips-ig --out disc
```

Pack the disc folder into a UDF 2.50 image with the helper in `scripts/` and check it with the libbluray tools before
burning.

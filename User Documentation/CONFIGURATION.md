# Configuration

Both programs, the desktop app (`BluRayMakerPro9000`) and the command line (`bdmaker`), read the same settings in the
same way. This page lists every setting, where settings come from, and how to keep your own values out of the install
folder.

## Where settings come from

Settings are read in layers. A later layer overrides the keys it sets and keeps everything else:

| # | Source | Required |
|---|---|---|
| 1 | `appsettings.json` in the program folder | yes |
| 2 | `appsettings.<Environment>.json` in the program folder | yes |
| 3 | `appsettings.json` in the **override folder** | no |
| 4 | `appsettings.<Environment>.json` in the override folder | no |
| 5 | Environment variables starting with `BDMAKER_` | no |

The files in the program folder are the shipped defaults. Treat them as read-only: an MSI install is under
`Program Files`, and an upgrade replaces them. Put your own values in the override folder (layers 3 and 4) or in
environment variables (layer 5).

`bdmaker doctor` (and the Doctor window of the desktop app) shows the environment and which override files were
loaded, for example:

```
  [ok  ] environment: Development
  [ok  ] configuration overrides: loaded <your %APPDATA% folder>\BluRayMakerPro9000\appsettings.json
```

## The environment

`BDMAKER_ENVIRONMENT` selects the environment and must be one of `LocalDevelopment`, `Development`, `Test`,
`Staging` or `Production` (case does not matter). `DOTNET_ENVIRONMENT`, when set, wins over it: use that for one
process (a script, a test, a debug profile), never for your whole account, because every .NET program reads it. There
is deliberately no default: without either `bdmaker` stops with a message saying so, and the desktop app starts with
only the disc plan windows working. See [INSTALLATION.md](INSTALLATION.md#first-run) for how to set it once for your
account.

## The override folder

| Platform | Folder |
|---|---|
| Any, when `BDMAKER_CONFIG_DIR` is set | the folder it names |
| Windows | `%APPDATA%\BluRayMakerPro9000` |
| Linux | `$XDG_CONFIG_HOME/BluRayMakerPro9000`, or `~/.config/BluRayMakerPro9000` when `XDG_CONFIG_HOME` is not set |

- In it, `appsettings.json` applies to every environment and `appsettings.<Environment>.json` only to that
  environment. Both are optional, and the folder itself need not exist.
- If `BDMAKER_CONFIG_DIR` is set but the folder does not exist, the programs stop with an error naming the variable
  (a mistyped path is never silently ignored). Unset the variable to use the per-user folder again.
- `BDMAKER_CONFIG_DIR` is the way to keep a production's settings in a repository of its own, next to its disc
  projects, and use them from any machine.

## Environment variables

Any setting can be set with an environment variable named `BDMAKER_<Section>__<Key>` (two underscores between levels).
List entries are numbered from 0.

```sh
export BDMAKER_StudioDatabase__Host=db.example.test
export BDMAKER_Workspace__MediaRoot=/srv/bdmaker/media
export BDMAKER_MediaRoots__ReadOnly__0=/srv/archive
```

```powershell
$env:BDMAKER_StudioDatabase__Host = 'db.example.test'
```

Other variables the programs read:

| Variable | Meaning |
|---|---|
| `BDMAKER_ENVIRONMENT` | The environment (required unless `DOTNET_ENVIRONMENT` is set, see above). |
| `DOTNET_ENVIRONMENT` | The environment for one process; wins over `BDMAKER_ENVIRONMENT`. |
| `BDMAKER_CONFIG_DIR` | The override folder (optional). |
| `BDMAKER_UI_STATE` | Desktop app only: write the open windows and named controls to this JSON file (used by GUI tests). |

## Settings

### `StudioDatabase`: the project database (PostgreSQL)

| Key | Shipped default | Meaning |
|---|---|---|
| `Host` | `localhost` | Server host name or address. |
| `Port` | `5432` | Server port. |
| `Database` | `bdmaker_dev` (LocalDevelopment, Development, Test), `bdmaker` (Production); none for Staging | Database name. |
| `Username` | as `Database` | Login role. |
| `Schema` | `studio` | Schema holding the tables (`bdmaker db deploy` creates it). |
| `CredentialTarget` | `bdmaker-dev-db` (LocalDevelopment, Development, Test), `bdmaker-db` (Production) | Name of the stored credential that holds the password (Windows Credential Manager generic credential, or a libsecret item on Linux; see [INSTALLATION.md](INSTALLATION.md#database-password)). The password itself is never configured. |
| `RequireTls` | `true` (`false` in LocalDevelopment) | Require TLS. Keep it on for any server reached over a network; LocalDevelopment assumes a server on this machine. |
| `ProductionDatabase` | `bdmaker` | The production database. Write commands refuse to touch it unless `DOTNET_ENVIRONMENT=Production` and `--confirm-database <name>` names it, whichever environment file points at it. Set it to your production database name. |
| `EditorRole` | none | Role that `bdmaker db deploy` grants table access to, when it is not the login itself. |
| `CommandTimeoutSeconds` | `300` | Database command timeout. |
| `Provider` | `PostgreSql` | Database provider (only PostgreSQL is supported). |

Staging has no database settings of its own: give it a complete `StudioDatabase` section in
`appsettings.Staging.json` in the override folder if you use it.

### `Workspace`: where the programs write

| Key | Shipped default | Meaning |
|---|---|---|
| `MediaRoot` | empty, meaning `<data folder>/media` | Heavy work: encodes, streams, BDMV and image staging. Put it on a large drive. |
| `OperationalRoot` | empty, meaning `<data folder>/work` | Logs, temporary files, build records. |

The data folder is `%LOCALAPPDATA%\BluRayMakerPro9000` on Windows and `$XDG_DATA_HOME/BluRayMakerPro9000` (or
`~/.local/share/BluRayMakerPro9000`) on Linux. `bdmaker doctor` checks that both workspaces are writable (it creates
them if needed) and that neither lies under a read-only root.

### `MediaRoots`: read-only sources

| Key | Shipped default | Meaning |
|---|---|---|
| `ReadOnly` | empty list | Folders that hold original media. Nothing is ever written under them: no outputs, no sidecar files. A path is under a root only at a folder boundary (`/archive2` is not under `/archive`). `bdmaker doctor` warns when a root is offline. |

Lists merge by position across layers: an override list with two entries replaces only the first two entries of a
longer list below it. The shipped list is empty, so this matters only when you split a list across your own files;
keep each list in one file.

### `Tools`: external programs

| Key | Shipped default | Meaning |
|---|---|---|
| `Ffmpeg` | `ffmpeg` | FFmpeg. |
| `Ffprobe` | `ffprobe` | FFprobe. |
| `TsMuxer` | `tsMuxeR` | tsMuxeR. |
| `X264` | empty | x264 (optional; the Linux x264 is used otherwise). |
| `WslDistribution` | `Ubuntu` | Windows only: the WSL distribution that runs the Linux tools. |
| `WslLibblurayBin` | `/opt/libbluray/bin` | Folder of the libbluray developer tools (built by `scripts/build-libbluray-tools.sh`). |
| `WslCommands` | `x264`, `ffmpeg`, `mkudffs`, `xorriso` | Linux commands the pipeline uses; `bdmaker doctor` checks them. |
| `WslLibblurayTools` | `index_dump`, `mobj_dump`, `mpls_dump`, `clpi_dump`, `bdjo_dump`, `hdmv_test`, `bd_info` | libbluray tools `bdmaker doctor` checks. |

A tool value is either a bare command name, looked up on `PATH` (with `.exe` on Windows), or a path to the
executable; paths may use `%VARIABLE%` references, for example `%LOCALAPPDATA%/Programs/ffmpeg/bin/ffmpeg.exe`.
On Windows the `Wsl*` tools run inside the WSL distribution; on Linux they are looked up directly (`PATH` and
`WslLibblurayBin`). The `Tools` section ships with the command line's `appsettings.json`; in the MSI and the release
archives both programs share it.

### `Logging`

`Logging:LogLevel:Default` (`Information`) is the standard .NET logging level.

## Examples

A shared database server and a media drive, for one user on Windows
(`%APPDATA%\BluRayMakerPro9000\appsettings.json`):

```json
{
  "StudioDatabase": { "Host": "db.example.test", "ProductionDatabase": "studio_prod" },
  "Workspace": { "MediaRoot": "S:/bdmaker/media", "OperationalRoot": "S:/bdmaker/work" },
  "MediaRoots": { "ReadOnly": [ "T:/Originals", "T:/Archive" ] },
  "Tools": { "TsMuxer": "%LOCALAPPDATA%/Programs/tsMuxeR/tsMuxeR.exe" }
}
```

and the production database only for the Production environment
(`%APPDATA%\BluRayMakerPro9000\appsettings.Production.json`):

```json
{
  "StudioDatabase": { "Database": "studio_prod", "Username": "studio_editor", "CredentialTarget": "studio-prod-db" }
}
```

A PostgreSQL on this Linux machine without TLS, for local development (`~/.config/BluRayMakerPro9000/appsettings.LocalDevelopment.json`):

```json
{
  "StudioDatabase": { "Host": "localhost", "RequireTls": false }
}
```

Settings kept with a production's repository:

```sh
export DOTNET_ENVIRONMENT=Production
export BDMAKER_CONFIG_DIR=~/src/my-disc-production/config/bdmaker
bdmaker doctor
```

## For developers

The test projects read a few more variables; none is needed for a normal build and test run.

| Variable | Used by | Meaning |
|---|---|---|
| `BDMAKER_TEST_POSTGRES` | database and UI tests | Connection string of the loopback test PostgreSQL (default `Host=127.0.0.1;Port=5432;Username=bdstudio_test;Database=postgres`). Any host other than loopback is refused. Without a reachable server the database tests are skipped. Set it up with `scripts/wsl/setup-local-test-postgres.sh`. |
| `BDMAKER_REAL_PLAN` | Authoring and UI tests | Path of a real `disc-plan.json` to check read-only (lint, simulated navigation, preview). Unset: those tests are skipped. |
| `BDMAKER_TEST_OUTPUT` | UI tests | Folder for screenshots and scratch files (default: the system temp folder). |

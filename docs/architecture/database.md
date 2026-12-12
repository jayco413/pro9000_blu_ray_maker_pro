# Database design

Rules: `Project Specific Guidelines/STUDIO_DATABASE_GUIDELINES.md`. Partials: `database/bluraystudio/postgresql/`.

## Entities

```
project 1─* asset            (media references + small inline design assets, probe JSON, rights status)
project 1─* encode_profile   (video/audio settings JSON, per title class)
project 1─* title ─* title_segment   (ordered source ranges / title cards / stills -> the title's program)
          title ─* chapter, audio_track, subtitle_track
project 1─* menu ─* menu_page ─* menu_element   (button | text | image; geometry, state art, neighbors, action)
project ─ first_play_menu_id, top_menu_id -> menu
project 1─* build ─* validation_result
project 1─* build_artifact   (stage cache: input fingerprint -> output path/size/hash)
```

## Notes

- **Actions** (`menu_element.action`, `title.end_action`) are JSON with a `kind`:
  `play_title {title}`, `play_chapter {title, chapter}`, `go_page {menu, page}`, `set_audio {stream}`,
  `set_subtitle {stream|off}`, `resume`, `return_to_menu`, `play_next {title}`. The navigation compiler turns them
  into HDMV commands; the domain validates every reference before a build (no dead ends).
- **Neighbors** (`up/down/left/right_element_id`) are explicit; the designer can auto-fill them geometrically, and
  validation checks each target is a button on the same page.
- **Time** is in ms of the title program; authoring converts to 45 kHz ticks and snaps chapter marks to encoded IDR
  positions (the encode stage forces IDRs at chapter times).
- **Concurrency**: `row_version` incremented by trigger; repositories update `WHERE row_version = @expected`.
- **Audit**: trigger-maintained `created_by/modified_by = session_user/actor`.
- Verified 2026-12-02: all partials apply twice on PostgreSQL 16 and PostgreSQL 18 into schema `studio`; audit +
  row_version trigger works. Any PostgreSQL 13+ server is expected to work (`gen_random_uuid()` is built in).

## Deployment (`bdmaker db deploy`)

- Code: `src/BluRayMakerPro9000.Data.Postgres/Deployment/StudioSchemaDeployer.cs`, driven by the CLI (`BluRayMakerPro9000.Cli/Commands/DbCommands.cs`).
- The connection string is built at run time (`AppSupport/Database/StudioConnectionStringBuilder.cs`): settings from
  `appsettings.<DOTNET_ENVIRONMENT>.json`, password from the Windows Credential Manager generic credential named by
  `StudioDatabase:CredentialTarget` (read in-process with `CredReadW`, never logged), `SslMode=Require`,
  `ApplicationName=bdmaker` (CLI) / `BluRayMakerPro9000` (GUI), `SearchPath=<schema>`, and the startup option
  `-c bluray_studio.actor=<actor>` read by the audit trigger. The actor is `<user>@<machine>:cli|gui`, or
  `agent:<session>` when `BDMAKER_AGENT_SESSION` is set.
- Steps: refuse schema `public` (and partial 001 refuses it again); `CREATE SCHEMA IF NOT EXISTS`; apply pending partials
  with the DataManager `DatabaseMigrator` (target `bluraystudio`, history table `database_partial_history` in the
  schema); record each partial's SHA-256 (LF-normalised) in `database_partial_hash`. A later deploy refuses to run when
  an applied partial's file no longer matches its recorded hash (DataManager has no content check; same approach as
  other DataManager-based projects). Add a new numbered partial instead of editing an applied one.
- `StudioDatabase:EditorRole` (an optional editor role for production) reaches partial 090 as
  `-c bluray_studio.editor_role=<role>`. The `bluray_studio.*` setting names are kept from the original schema.
- Partial 001 no longer runs `CREATE EXTENSION pgcrypto` (changed before any persistent deploy): `gen_random_uuid()` is
  built into PostgreSQL 13+, so deploying needs no database-level CREATE beyond the schema.
- Production guard: write-capable verbs (`db deploy`, `project create|import`, `asset add`, `title add`,
  `chapter add`) refuse any database under `DOTNET_ENVIRONMENT=Production` unless `--confirm-database <name>` names
  that database. The check runs before the credential is read.
- `bdmaker db status` (read-only) reports server, login, TLS, applied/pending/edited partials, tables, project count.

First deployed 2026-12-02 to a PostgreSQL 18.7 development database with TLS: schema `studio`, partials
001/010/020/090, 16 tables (14 model tables + history + hash). A second deploy applied nothing.

## Export and import (`bdmaker project export|import`)

- `ProjectJsonWriter` writes a deterministic snapshot: format `bluray-studio-project`, `schemaVersion: 1`,
  `sourceOfTruth: "database"`; keys sorted, LF line endings, final newline, rows sorted by order then id, nulls
  omitted, decimals normalised, JSON columns embedded as objects, inline asset content as `contentBase64`; titles nest
  segments, chapters and tracks; menus nest pages and elements. Excluded: audit columns, `row_version`, builds,
  validation results and build artifacts (they describe a run, not the project).
- Exporting the same database state twice gives byte-identical files (`Unchanged` is reported and the file is not
  rewritten). A sidecar `<file>.provenance.json` records the export hash, time, record id, row version, last modifier
  and the source database (no credential).
- Export paths under `MediaRoots:ReadOnly` are refused.
- Import (`ProjectImporter`) runs in one transaction, into a new project or an existing **empty** one (a project with
  content is refused); `--new-ids` remaps every id, including ids inside action JSON, to copy a project within one
  database.

## Tests against a local PostgreSQL

- Integration tests (`src/BluRayMakerPro9000.Data.Postgres.Tests`) use a disposable database on a **loopback** server only:
  default `Host=127.0.0.1;Port=5432;Username=bdstudio_test` (WSL Ubuntu PostgreSQL 16), override with
  `BDMAKER_TEST_POSTGRES`. A non-loopback host is refused; an unreachable server skips the tests with a message
  naming the setup script. Each test class creates `bdstudio_test_<time>_<random>`, deploys into schema
  `studio_test`, and drops the database `WITH (FORCE)` afterwards.
- One-time setup on Linux: `sudo bash scripts/wsl/setup-local-test-postgres.sh`; on Windows through WSL (from Git
  Bash): `MSYS_NO_PATHCONV=1 wsl -d Ubuntu -u root -- bash scripts/wsl/setup-local-test-postgres.sh`. It creates the
  `bdstudio_test` role with CREATEDB and trust for that role on 127.0.0.1 only. CI uses a PostgreSQL service
  container instead.
- On Windows, the WSL VM shuts down when idle, which takes the server with it (tests then skip). Keep it up during a test run with
  `wsl -d Ubuntu --exec sleep 7200` in another terminal.

# Studio Database Guidelines

Project-specific rules for the Blu Ray Maker Pro 9000 databases.

## 1. Where the data lives

Shipped defaults (override them per machine, see `User Documentation/CONFIGURATION.md`):

| Environment | Database / login | Purpose |
|---|---|---|
| `Production` | `bdmaker` / `bdmaker`, credential target `bdmaker-db` | Real release projects. Schema deploys can use a separate owner login. |
| `Development`, `Test`, `LocalDevelopment` | `bdmaker_dev` / `bdmaker_dev`, credential target `bdmaker-dev-db` | Development runs. |
| automated tests | disposable `bdstudio_test_<time>_<random>` databases on a **loopback** server | Integration tests only. |

- Any PostgreSQL 13+ server works. The tool does not need to be exposed to the internet; keep the database on a
  trusted network and use TLS (`RequireTls`, on by default) for anything that is not localhost.
- **Tests never connect to a non-loopback server.** Integration tests create and drop their own databases on
  127.0.0.1 (`BDMAKER_TEST_POSTGRES` overrides the connection string).
- Writing to production (deploying the schema, importing or editing a project from a script or agent session) happens
  only on purpose. The executables refuse to pick an environment: `DOTNET_ENVIRONMENT` (per process) or `BDMAKER_ENVIRONMENT`
  (per user; never set `DOTNET_ENVIRONMENT` account-wide) must be set; CLI writes in the
  Production environment also need `--confirm-database <database>`.

## 2. Credentials

- Passwords live only in the OS credential store: Windows Credential Manager (generic credential named by
  `StudioDatabase:CredentialTarget`) or, on Linux, the Secret Service keyring through libsecret
  (`secret-tool lookup service bluray-maker-pro-9000 target <target>`; store it with
  `secret-tool store --label=... service bluray-maker-pro-9000 target <target>`). `PlatformSecretSource` picks one by
  OS. `appsettings*.json` name the credential target, never a secret.
- Connection strings are built at run time and never logged; descriptions for logs omit the password.

## 3. Schema

- SQL partials in `database/bluraystudio/postgresql/NNN_name.sql`, applied in order by DataManager's
  `DatabaseMigrator` (`bdmaker db deploy`). Never edit a partial already applied to a persistent database; add a new
  higher-numbered one.
- Lowercase `snake_case`, singular table names, `<entity>_id` foreign keys, named constraints, audit columns
  `created_by`, `created_date`, `modified_by`, `modified_date` on every table.
- The database stores the authoring **model** (projects, titles, chapters, tracks, menus, buttons, actions, encode
  profiles), **asset references** (path + fingerprint, never media bytes except small design assets <= 16 MiB such as
  button PNGs, fonts and UI sounds, stored as `bytea` so a project is self-contained), **probe results**, and **build
  records** (stage fingerprints, artifacts, validation results).
- Concurrency: every editable aggregate row carries `row_version` (integer); updates check it and fail with a clear
  "changed by someone else" error rather than overwriting.

## 4. Actor identity

`created_by`/`modified_by` hold the authenticated PostgreSQL login (`session_user`) plus a self-reported actor
(`<user>@<machine>:cli|gui`, or `agent:<session>` when `BDMAKER_AGENT_SESSION` is set) in `actor_name`. The actor
name is attribution, not security; the database role boundary is the security.

## 5. Export and import

- `bdmaker project export --project <slug> --out projects/<slug>/project.json` writes a deterministic JSON snapshot
  (sorted keys, stable ids) with `"sourceOfTruth": "database"`, which a production can commit to its own repository
  for review and disaster recovery.
- Never edit an exported JSON to change a project: the database does not read it back. `project import` exists for
  recovery and for creating a new project from a template; it refuses to overwrite an existing project unless asked.

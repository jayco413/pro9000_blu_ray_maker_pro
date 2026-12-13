# Contributing to Blu Ray Maker Pro 9000

Thanks for your interest. Bug reports, research corrections, hardware test results and code are all welcome. By
taking part you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Before you start

- For anything bigger than a small fix, open an issue first so we can agree on the approach.
  [docs/ROADMAP.md](docs/ROADMAP.md) lists the planned work.
- Security problems: do not open a public issue; see [SECURITY.md](SECURITY.md).
- Contributions are accepted under the [MIT License](LICENSE).

## Development setup

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download). Windows or Linux both work for the libraries,
   the CLI and the desktop app. The MSI only builds on Windows.
2. Clone and build:

   ```sh
   git clone https://github.com/jayco413/pro9000_blu_ray_maker_pro.git
   cd pro9000_blu_ray_maker_pro
   dotnet build BluRayMakerPro9000.slnx
   dotnet test  BluRayMakerPro9000.slnx
   ```

3. Database integration tests need a PostgreSQL server on **loopback** (127.0.0.1). On Linux or in WSL, run
   `scripts/wsl/setup-local-test-postgres.sh` as root once (it creates the `bdstudio_test` role with trust on
   127.0.0.1 only), or set `BDMAKER_TEST_POSTGRES` to your own loopback connection string. Without a server these
   tests skip with a message; CI runs them against a PostgreSQL service.
4. Running the apps locally: set `BDMAKER_ENVIRONMENT` (`LocalDevelopment` or `Development`; the launch profiles set
   `DOTNET_ENVIRONMENT`, which wins) and see
   [User Documentation/CONFIGURATION.md](User%20Documentation/CONFIGURATION.md) for the database and tool settings.
   `dotnet run --project BluRayMakerPro9000.Cli -- doctor` shows what is missing.
5. Optional, for disc-format work: the libbluray command-line tools (`scripts/disc/build-libbluray-tools.sh`), FFmpeg,
   tsMuxeR and VLC.

## Branches and pull requests

- `master` holds released code; `develop` is the integration branch.
- Create a `feature/<short-name>` branch from `develop` and open your pull request against `develop`.
- Release pull requests go from `develop` to `master`; a `v*` tag on `master` builds the release.
- Keep pull requests focused. Describe what changed, why, and how you tested it (the template asks for this).
- CI (Windows and Ubuntu) must pass: build with zero warnings and all tests green.

## Coding conventions

The full rules are in [Project Specific Guidelines/](Project%20Specific%20Guidelines/README.md). In short:

- C# with brace-style namespaces, one type per file, file name = type name, nullable reference types on, XML doc
  comments on public API. Warnings are errors.
- Executables (`BluRayMakerPro9000`, `BluRayMakerPro9000.Cli`) are thin presentation layers; logic lives in the
  libraries under `src/`. Executables never reference each other.
- The binary format writers and the navigation compiler are pure and deterministic (same model, same bytes). Anything
  with side effects (file system, processes, clock, database) sits behind an injected interface.
- A capability is added to the CLI before or together with the GUI, so it can always be scripted.
- External tools are called with argument lists, never concatenated shell strings.
- Database changes: add a new numbered SQL partial under `database/bluraystudio/postgresql/`; never edit one that
  has been released. Lowercase `snake_case` names, audit columns on every table.
- Update the user documentation in `User Documentation/` when behaviour changes, and add a line to
  [CHANGELOG.md](CHANGELOG.md) under *Unreleased*.

## Tests

- xUnit; tests sit beside what they test (`*.Tests`). New code comes with tests: byte-fixture tests for format
  writers, round-trip tests through libbluray's parsers where possible, headless UI tests for the editor.
- **No real media in the repository or in tests.** Generate synthetic media in the test (see
  `tests/integration-poc/make-test-media.sh` for the approach) or use tiny hand-made fixtures. Never commit films,
  music, artwork or disc images you do not have the right to publish.
- Tests never connect to a non-loopback database and never write outside temporary folders.

## Research and guideline changes

The research notes in `docs/research/` cite their sources (`docs/research/references.md`). When you correct or add a
claim, cite a primary source (white paper, specification excerpt, libbluray/tsMuxeR/x264 source) or label it clearly
as forum-grade or UNVERIFIED. Hardware results are welcome: state the exact player, firmware if known, disc media and
what you did.

## Reporting bugs

Use the bug report form. Include the version (`bdmaker --version`), operating system, the command or steps, what you
expected and what happened, and `bdmaker doctor` output with any private paths or host names removed.

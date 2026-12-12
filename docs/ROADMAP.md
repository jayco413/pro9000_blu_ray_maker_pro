# Roadmap

Blu Ray Maker Pro 9000 is early software (v0.1.0). This page lists what works today and the open work, roughly in
priority order. It is a plan, not a promise: items move as contributors pick them up. Discuss bigger items in an issue
before starting.

## What works today (v0.1.0)

- PostgreSQL project database: schema deployment (`bdmaker db deploy|status`), projects, assets, titles, segments,
  chapters, menus, pages and buttons, with validation, optimistic concurrency and an audit trail.
- Deterministic JSON export and import of a project (`bdmaker project export|import`).
- Pure C# BDMV writers: `index.bdmv`, `MovieObject.bdmv`, playlists (MPLS), clip info (CLPI), `sound.bdmv`, the HDMV
  interactive-graphics (IG) encoder and the navigation compiler.
- `bdmaker disc build`: writes BDMV (with BACKUP) and CERTIFICATE from a disc plan (`disc-plan.json`) and
  tsMuxeR-muxed title clips.
- `bdmaker disc inject-ig`: adds an always-on in-film menu button to existing title clips without re-encoding
  ([ADR-0004](decisions/0004-in-film-menu-button.md)).
- Avalonia desktop editor (Windows and Linux): project explorer, menu designer, disc plan preview with a simulated
  remote, plan check, capacity budget and build windows.
- `bdmaker doctor`: checks tools, WSL, database, media roots and workspaces.
- Validation helpers: libbluray tool build script for WSL/Linux, UDF 2.50 image creation and checks.

## Next

1. **Disc plan from the database.** Today `disc build` reads a `disc-plan.json` produced outside the tool (menu
   artwork rendering and plan assembly are done by a production's own scripts). Generate the plan, menu art and
   button states directly from a database project.
2. **Document the disc plan format** (`bluray-studio-disc-plan`) so productions can write plans by hand or from
   their own tools until item 1 lands.
3. **Pipeline verbs** described in [architecture/overview.md](architecture/overview.md): `inventory`/`analyze`
   (probe and fingerprint assets), `plan` (exact-byte capacity budget and stage list), `encode` (x264/AC-3 profiles
   with IDR frames at chapter points), `menus`, `mux`, `iso`, `validate`, `report`, and a single `build` that runs
   them with a stage cache.
4. **Menu designer**: element artwork and button-state images, and a check that the designer's render matches the
   IG encoder's output.
5. **Build from the GUI with real clips**, end to end, as an automated test with synthetic media.
6. **Media library tests**: `BluRayMakerPro9000.Media.Tests` has no tests yet.

## Later

- A native, cross-platform UDF 2.50 image writer (today the image helper uses the Windows IMAPI2 image builder).
- Linux package (`.deb`) alongside the release tarball.
- View models (MVVM) for the larger editors (the first GUI builds its views in code).
- Wider hardware verification of the always-on in-film menu (standalone players, game consoles) and a public
  compatibility table; contributions of test results are welcome (say exactly what was tested and how).
- PAL (576i/50) projects end to end; today the research and tests focus on NTSC-region formats.
- Subtitle (PG) generation from SRT inside the tool instead of relying on tsMuxeR's text-to-PG rendering.

## Not planned

- BD-J (Java) menus, AACS or any copy protection, region coding. The tool authors plain HDMV Blu-ray Video discs.
- Re-encoding "enhancements" (upscaling, denoise, frame interpolation, generative restoration) in the default
  pipeline.

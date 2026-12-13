# ADR-0001: Database-driven C# authoring tool with WPF GUI and CLI

- Status: accepted (2026-12-02)
- Deciders: the maintainer.

## Context

The first disc production needed a reusable authoring framework with declarative configuration. The intended
toolchain is *AI coding agent -> Blu-ray authoring tool -> finished disc*: the tool is **database-driven** (projects in
PostgreSQL) and usable through a **C# WYSIWYG GUI** (for people) and a **command line** (for agents and scripts),
following the maintainer's existing C# conventions.

## Decision

- Build **Blu Ray Maker Pro 9000**, .NET 10, solution `BluRayMakerPro9000.slnx`, structured per
  `Project Specific Guidelines/SOLUTION_ARCHITECTURE_GUIDELINES.md`.
- Store projects in PostgreSQL on a server the user controls (a trusted network, not the public internet): a
  production and a development database; tests use throwaway databases on loopback. Access only through
  JayCo413.DataManager (PostgreSql; 2.1.1 at the time), schema via SQL partials.
- Two front ends over the same application services: WPF GUI (`BluRayMakerPro9000`; replaced by Avalonia in
  [ADR-0005](0005-avalonia-gui-with-mdi.md)) and CLI (`bdmaker`, used by agents).
- The database holds the authoring model, asset references and fingerprints, probe data and build records; media stay
  on disk. A deterministic JSON export per project can be committed (in the production's repository) for review and
  recovery.
- The disc-format code (BDMV writers, IG encoder, navigation compiler) is a pure C# library, unit- and
  round-trip-tested; heavy lifting (encode, mux of features, UDF) goes to proven external tools.

## Consequences

- Python is not used for the framework. Python may still appear in throwaway research scripts outside the product.
- Reproducibility depends on the database: the committed JSON export plus `project import` gives a recovery path.
- Production writes from the CLI need an explicit environment and `--confirm-database` (a guard against accidents).

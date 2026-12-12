# Blu-ray engineering guidelines (index)

Recommendations for any disc authored with Blu Ray Maker Pro 9000. They cover disc content and format only: code
conventions live in `Project Specific Guidelines/`, and the research behind every rule is in `docs/research/`. A
production may adopt stricter rules (or record its own decisions) in its own repository; where it does, its rules win
for that disc.

Last reviewed: 2026-12-12 (first written before any proof of concept or hardware test; updated after the first
complete disc was authored and validated with libbluray and VLC).

## Requirement tags

| Tag | Meaning | Can it be waived? |
|---|---|---|
| **[SPEC-MANDATORY]** | Blu-ray specification requirement (BDA white papers, or a hard limit the format enforces). | No. A disc that violates it is not a Blu-ray Video disc. |
| **[TOOL-ENFORCED]** | A rule Blu Ray Maker Pro 9000 enforces itself (for example read-only media roots, the production database write guard). | Only by changing the tool's configuration or code. |
| **[RECOMMENDED]** | Established practice; forum-grade sources are labeled. Follow unless a documented reason exists. | Yes, with a note in the production's encoding/QA report. |
| **[DECISION]** | An implementation decision of the tool with an ADR or research pointer. | Via a new or amended ADR. |

Research evidence labels carried over: **UNVERIFIED** = not confirmed against a primary source or a device. Anything
UNVERIFIED must be tested or kept conservative; it is never reported as a result. The normative BD-ROM Part 3
specification is licensed and not held; "spec" statements rest on BDA white papers and on libbluray/tsMuxer/x264 source.

## Priority order when rules conflict

(1) complete, compliant features; (2) compatibility; (3) feature A/V quality; (4) supplements; (5) menu decoration.
Compatibility beats features.

## Index

| File | Covers |
|---|---|
| [blu-ray-compliance.md](blu-ray-compliance.md) | BDMV structure, UDF 2.50, naming, M2TS integrity, no AACS/BD-J/region logic, structural validation. |
| [disc-capacity.md](disc-capacity.md) | Exact byte budget, overhead factor, margin, bitrate allocation, decimal vs binary. |
| [video-encoding.md](video-encoding.md) | Per-source x264 recipes, level/VBV/GOP/chapter rules, color, no-upscale policy. |
| [audio-encoding.md](audio-encoding.md) | AC-3/LPCM profiles, dialnorm, loudness checks, sound.bdmv. |
| [subtitles.md](subtitles.md) | PG subtitles, per-title plane size, languages, safe area, forced flags. |
| [menu-design.md](menu-design.md) | TV-first visual design, IG palette/limits, menu clips, audio, loops. |
| [menu-navigation.md](menu-navigation.md) | HDMV objects, GPR dispatch, button commands, return behavior, dead-end rules. |
| [asset-management.md](asset-management.md) | Read-only sources, workspaces, fingerprints, rights, manifests. |
| [archival-preservation.md](archival-preservation.md) | Fidelity to the originals, documentation of processing, no fabrication. |
| [software-development.md](software-development.md) | Disc-format rules for code changes, on top of the C# conventions. |
| [compatibility.md](compatibility.md) | Compatibility-first policy, media, platform notes, status vocabulary. |
| [quality-assurance.md](quality-assurance.md) | Structural, functional, A/V validation and the platform matrix. |
| [release-process.md](release-process.md) | Reproducible build, checksums, burning, hardware checklist. |

## Open questions and gaps (kept current; resolve in the owning file)

- Language code form: ISO 639-2 terminology codes (`fra`/`deu`) versus the bibliographic codes (`fre`/`ger`) that
  common BD practice may use (UNVERIFIED which players prefer). See subtitles.md.
- Supplement runtime is usually the largest capacity lever; decide it before allocating feature bitrates. See
  disc-capacity.md.
- No independent IG encoder reference exists, and hardware IG tests are few; ICS timing fields are UNVERIFIED on
  hardware.
- The tool does not yet write the UDF image itself; it uses external tools (see release-process.md and
  `docs/ROADMAP.md`).

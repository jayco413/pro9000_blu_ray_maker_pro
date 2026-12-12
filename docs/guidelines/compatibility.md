# Compatibility

## Scope

The compatibility policy and the platform facts the tool relies on: target devices, media, what each platform is known
or reported to do, and how claims are worded. The test procedure and matrix are in quality-assurance.md.

## Requirements

1. **[RECOMMENDED]** **Compatibility beats features.** A feature (animation, sound, pop-up, extra stream) that is
   unreliable on any tested target is cut. Priority: complete compliant features > compatibility > feature quality >
   supplements > menu decoration.
2. **[RECOMMENDED]** Targets: standalone Blu-ray players, PlayStation 3/4/5, Xbox One and Series X, PC player software,
   VLC with libbluray. Strict standalones are the limiting platform; consoles and VLC are lenient.
3. **[RECOMMENDED]** Claims use three separate evidence levels, always named: **standards-compliant** (spec rules checked),
   **software-validated** (libbluray/VLC/other software), **hardware-tested** (a named device, firmware, media, date,
   result). Never claim universal compatibility; never report a hardware result not obtained.
4. **[DECISION]** HDMV IG only; UDF 2.50; BACKUP and CERTIFICATE dirs; no AACS dir; no region logic; strict
   spec-legal stream formats (blu-ray-compliance.md, video-encoding.md). BD-J is excluded because software players need a Java
   runtime plus the libbluray jar and start slowly.
5. **[RECOMMENDED]** Target media: **BD-R single layer, 25 GB, HTL (not LTH dye) type**, reputable brand
   (Verbatim/MKM, Panasonic), session closed/finalized. Do not target BD-RE v1.0 or BD-R/RE XL (not supported by PS4/PS5 and
   many players). HTL/brand preference is forum-grade (RECOMMENDED).
6. **[RECOMMENDED]** No feature the spec marks optional for players is relied on (secondary streams, DD+/TrueHD/DTS-HD,
   3D/UHD, TextST). AC-3 or LPCM first on every title.
7. **[RECOMMENDED]** Keep all menu/film video in the 59.94 Hz family so "match source" output does not re-sync the display.

## Recommended practices

- Test at least one Sony and one non-Sony (Panasonic/LG/Samsung) standalone, one PlayStation, and an Xbox when available.
- Keep a record of exact device, firmware version, media brand and burn speed with every hardware result.
- Test the same BD-R first at full structure, then bisect by disabling features (menus, subtitles) if a device fails.
- Preserve any failing burn and its ISO checksum for diagnosis.

## Prohibited / discouraged practices

- "Plays everywhere" or "fully compatible" wording based on VLC/libbluray or on a single device.
- Generalizing: one passing PS5 says nothing about a standalone; libbluray ignores IG timestamps and several database fields.
- Adding a feature to fix one device if it risks another; relying on forum lore as a pass.
- BD-J, AACS, region logic, UDF 2.60, defective or unknown media.

## Rationale

BD-R BDMV is a spec-defined format (BDA BD-RE Part 3 v3.0 / BD-R Part 3 v2.0, personal PC-based authoring), so plain BDMV on
BD-R plays on most players from about 2008. Failures come from structure (file system, missing BACKUP/CERTIFICATE),
illegal stream formats, and media, not from missing "features".

## Implementation examples

Platform notes (all from [compatibility.md](../research/compatibility.md); statuses are research claims, not our results):

| Platform | BD-R BDMV | Notes | Evidence |
|---|---|---|---|
| Standalone players | Most from ~2008 on | Check manual for "BD-R/RE (BDMV)"; strict on stream format | spec white paper |
| PS3 | Yes (not BD-RE v1.0) | Lenient; prefer UDF 2.50 | Sony JP page |
| PS4 | Yes (BDAV, BDMV) | Disc playback must be enabled online once | Sony support |
| PS5 | Yes, same list as PS4 | Digital Edition needs external drive | Sony support |
| Xbox One S/X | BD-R/RE added to One S Nov 2016 (news) | Needs the "Blu-ray Player" app | secondary sources |
| Xbox Series X | **UNVERIFIED** (no official page) | user reports only | none |
| VLC (libbluray) | Yes; HDMV menus supported | Good menu debug reference (`LIBBLURAY_DEBUG_MASK`) | libbluray |
| PowerDVD | Reported yes | UNVERIFIED for current versions | none |
| MPC-HC/BE | Plays playlists, **no disc menus** | Stream/chapter checks only | research |
| Kodi | HDMV menus via libbluray | UNVERIFIED wording of settings | research |

Claim wording examples: "Software-validated in VLC 3.x + libbluray 1.3.4 (WSL) on 2026-MM-DD; hardware: not tested."
"Hardware-tested: PS5 (disc model, firmware x.y), Verbatim BD-R HTL, burned at 4x, 2026-MM-DD: all items passed except Z."

## Validation procedure

1. Run the structural checks (blu-ray-compliance.md) and the software checks; mark the evidence level in the matrix.
2. For each hardware device: follow quality-assurance.md section "Hardware checklist"; fill the matrix cell with
   pass/fail/not-tested plus device, firmware, media, speed, date.
3. Any failing cell opens a defect with the ISO SHA-256, the exact observation and the bisect result.
4. Before release, review all documentation for claim wording against these levels.
5. Re-verify the platform notes table against vendor pages if more than 6 months old (status UNVERIFIED rows stay so until tested).

## References

- [compatibility.md](../research/compatibility.md), [video-encoding.md](../research/video-encoding.md), [interactive-graphics.md](../research/interactive-graphics.md) section 9;
  references.md: BDA BD-RE Part 3 v3.0, Sony support pages, GameSpot/Windows Central/Digital Digest (Xbox), VideoLAN libbluray page, AACS LA.
- [quality-assurance.md](quality-assurance.md), [release-process.md](release-process.md).

# Quality assurance

## Scope

Structural, functional and audiovisual validation of the authored disc, the platform compatibility matrix, and how results
and non-results are recorded. Disc test records live with the production; the tool's own proof of concept is in
`docs/testing/`.

## Requirements

1. **[RECOMMENDED]** Three kinds of validation are kept distinct and labeled in every report: **structural**
   (spec/format rules), **functional** (navigation behavior), **audiovisual** (picture, sound, sync). Each result also has an
   evidence level: **verified** (hardware or named software run), **software-only** (libbluray/VLC/other software), or
   **unverified** (not run).
2. **[RECOMMENDED]** Never invent a test result. A cell that was not run says `unverified` with the manual procedure
   reference.
3. **[RECOMMENDED]** Successful VLC playback alone is not proof of compatibility.
4. **[RECOMMENDED]** Structural validation covers: valid ISO and UDF 2.50; directory structure; index/movie-object
   references; playlist, clip and stream references; navigation targets; chapter references (IDR-aligned); audio/subtitle
   references; codec parameters (High@4.1, VBV, slices, GOP); bitrates (video <= 40, mux <= 48 Mb/s); final ISO size
   (disc-capacity.md).
5. **[RECOMMENDED]** Functional validation covers: startup, main menu, menu audio, looping, button selection and
   activation, directional navigation, every feature, every supplement, every chapter, audio and subtitle selection,
   return-to-menu, end-of-title behavior, absence of dead ends.
6. **[RECOMMENDED]** Audiovisual validation covers: picture and audio quality, A/V sync, aspect ratio, frame rate, color,
   clipping, missing content (credits complete), menu readability and sound levels, representative playback of **every
   title**.
7. **[RECOMMENDED]** Platform matrix rows: VLC + libbluray; other software players; standalone players; PS3; PS4
   (Blu-ray-capable models); PS5 (disc models/with drive); Xbox One (Blu-ray-capable); Xbox Series X. Columns: structure,
   menus, each film, chapters, subtitles/audio switching, end-of-title return.
8. **[RECOMMENDED]** All automated tests pass before any disc test; defects found are fixed or documented as known
   limitations in the release report.
9. **[RECOMMENDED]** Burning a disc for a test is a deliberate step: record which build (ISO SHA-256) went onto which
   blank.
10. **[RECOMMENDED]** Objective measures (VMAF/SSIM/PSNR) are supporting evidence only; human review decides.

## Recommended practices

- Automate structural checks as validation rules with stable ids (`bdmaker validate`, the GUI Check window); keep the human checklist for the rest.
- Test order: structural -> libbluray parse -> VLC menus -> other software -> burned disc on hardware.
- Record media brand, burn speed, firmware, display and audio path with each hardware run; two testers when possible.
- Re-test every platform when navigation, menus or mux changes; never carry results across builds (match ISO SHA-256).

## Prohibited / discouraged practices

- Marking a row "pass" without a recorded observation; copying results from another build or device.
- Treating MPC-HC (no menus) or a "plays the m2ts" check as navigation validation.
- Skipping a title or a language because "the others worked".
- Testing only the main feature.

## Rationale

libbluray is the best available software reference but ignores timing and several fields that strict hardware enforces; only
devices decide compatibility. Separating evidence levels keeps the release honest and the unverified list actionable.

## Implementation examples

Matrix cell format: `status | device/firmware | media/speed | ISO sha256 (first 8) | date | notes`, with status in
`verified-pass`, `verified-fail`, `software-only`, `unverified`.

Initial matrix (all unverified until run):

| Platform | Structure | Menus | Films | Chapters | Subs/audio | End return |
|---|---|---|---|---|---|---|
| VLC + libbluray | unverified | unverified | unverified | unverified | unverified | unverified |
| Other software (PowerDVD etc.) | unverified | unverified | unverified | unverified | unverified | unverified |
| Standalone (Sony) / (non-Sony) | unverified | unverified | unverified | unverified | unverified | unverified |
| PS3 / PS4 / PS5 | unverified | unverified | unverified | unverified | unverified | unverified |
| Xbox One / Series X | unverified | unverified | unverified | unverified | unverified | unverified |

Hardware checklist (per device; every line pass/fail/not-run): disc loads; time to first menu; first-play; main menu
legible and correct; each button; arrow navigation on every page; each film plays from Play and from chapters 1, middle, last;
chapter skip across all marks; Menu key mid-film then resume/return; subtitles on/off and each language; audio switch
(commentary if present); each supplement; end-of-title return location; menu loop behavior (blink, audio gap); button sound
audible and subtle; picture aspect and color; A/V sync at start/middle/end; credits fully displayed; no stutter at the
highest-bitrate scenes; eject and reinsert.

## Validation procedure

1. Structural (automated + libbluray tools on Linux or WSL): `bd_info`, `index_dump`, `mobj_dump`, `mpls_dump`, `clpi_dump`, `sound_dump`, `bd_list_titles`
   from `/opt/libbluray/bin`; ffprobe on every m2ts and `-show_chapters`; BDInfo scan; file size % 6144; BACKUP identical.
2. Software functional: mount/open the BDMV folder or ISO in VLC (`bluray:///path`), enable `LIBBLURAY_DEBUG_MASK` when
   debugging, run the functional list; repeat in other software.
3. A/V review: watch each feature at least at start, middle (two chapter jumps) and end, plus every supplement briefly;
   compare to the source at sample points; check loudness consistency between films/menus.
4. Hardware (after burning the release candidate): follow the checklist; photograph/record notes; fill matrix cells.
5. Write a test record (for example `docs/testing/<date>-<build>.md` in the production's repository) with the matrix, defects, ISO SHA-256, tool versions; update the known-limitations
   report. Anything not run stays `unverified`.
6. Release gate: all automated tests pass; structural 100%; software functional 100%; hardware results as obtained; open
   items listed explicitly (release-process.md).

## References

- [compatibility.md](../research/compatibility.md) section 4 (test matrix);
  [hdmv-navigation.md](../research/hdmv-navigation.md); [interactive-graphics.md](../research/interactive-graphics.md) sections 8-9;
  guidelines: [compatibility.md](compatibility.md), [blu-ray-compliance.md](blu-ray-compliance.md), [menu-navigation.md](menu-navigation.md),
  [release-process.md](release-process.md).

# Menu design (visual, graphics and audio)

## Scope

How menus look, sound and are encoded: layout, safe areas, typography, the Interactive Graphics (IG) stream limits,
palette rules, menu background clips, menu music, button sounds, loops. Command logic is in menu-navigation.md.

## Requirements

1. **[DECISION]** HDMV Interactive Graphics menus only (no BD-J). TV-first design: judged on a television at
   about 10 ft, not on a monitor.
2. **[SPEC-MANDATORY]** The IG plane is 8-bit indexed (256-entry CLUT) and its size follows the menu clip's video format.
   **[DECISION]** Menus are authored at **1920x1080** (ICS video_descriptor 1920x1080; MPLS/CLPI video_format 4 = 1080i,
   frame_rate 7 = 59.94). The research worked example uses 23.976 (code 1); the tool's menu clips are 1080i59.94, so the ICS and
   CLPI must agree on 1080i/59.94 (hardware acceptance of this combination is UNVERIFIED).
3. **[SPEC-MANDATORY]** Palette: palette entry 0xFF is always transparent (never a visible color), so at most **255
   visible colors per palette**; one palette per page. Convention: entry 0 = fully transparent background (cheapest RLE
   run). Colors are Y, Cr, Cb, T order, **BT.709 limited range** (Y 16-235, C 16-240). Undefined entries are transparent.
4. **[DECISION]** Conservative IG budget (research: all figures UNVERIFIED limits, so stay well under): <= 8 pages,
   <= 32 BOGs and <= 32 buttons per page, 1-2 palettes per epoch, < 100 objects, total decoded object area per display
   set < 4 MiB (w x h bytes), total ICS+PDS+ODS bytes per display set < 1 MiB, objects < 1920x1080, ICS in a single
   segment (no fragmentation) where possible. Single Epoch Start display set per menu clip, one PES per segment.
5. **[RECOMMENDED]** Safe areas on the 1920x1080 plane: **action safe 93%** (inset 67 px left/right, 38 px
   top/bottom); **title safe 90%** (inset 96 px / 54 px). All text and every button inside title safe; backgrounds bleed
   to the edge. (EBU R 95 / SMPTE ST 2046-1 convention, RECOMMENDED.)
6. **[RECOMMENDED]** Legibility at 10 ft: button labels >= 40 px type height on the 1080 plane, secondary text
   >= 32 px, nothing below 28 px; sans-serif with solid weight; contrast ratio of text to its immediate background >= 7:1
   (project values, not spec). Text is baked into button objects.
7. **[RECOMMENDED]** Clear selected state: the selected button differs from normal by at least two cues (e.g. color
   change plus frame/marker or size), visible without color alone; the activated state differs from selected. Exactly one
   button is selected at all times; consistent navigation placement on every page.
8. **[RECOMMENDED]** Menu background clips are 1920x1080i59.94 (fake-interlaced 29.97p) so that players in
   "source" output mode do not switch refresh rate between menu and film (RECOMMENDED; behavior player-dependent,
   UNVERIFIED). Clips have an IDR GOP start, a valid EP_map, and an audio track (silent AC-3/LPCM if no music; video-only
   clips misbehave on some players, forum-grade UNVERIFIED).
9. **[RECOMMENDED]** Menu music is the rights holder's original work or properly licensed; rights recorded in the
   asset manifest (asset-management.md). No third-party music or imagery without established rights.
10. **[RECOMMENDED]** Button sounds are subtle, short (< 1 s, typically < 0.3 s) and reliable: they live in
    `sound.bdmv` (audio-encoding.md); sound ids 0xFF = none. Compatibility beats navigation sounds: if a sound is unreliable
    on any tested player, remove it.
11. **[RECOMMENDED]** Loops are seamless or unobtrusive: loop point at a dissolve, static frame or silence-safe
    music boundary. A loop implemented as `PlayPL` + `GoTo` restarts the playlist and may blink on hardware (UNVERIFIED);
    for static menus prefer a single PlayItem with `still_mode = 2` (infinite).
12. **[RECOMMENDED]** Menus load promptly: short clips (10-30 s loops), small ICS, no animation required to reach a
    usable state. Optional IG button animation only if the PoC shows it is reliable (animation timing table is
    inconsistent in libbluray; do not validate it there).
13. **[DECISION]** The tool authors no pop-up menus yet (SD/720p titles would need separate IG designs at 720x480/1280x720,
    UNVERIFIED stream/format coupling). During playback the Menu key returns to TopMenu.
14. **[RECOMMENDED]** Use the actual film titles and production artwork; menus should look designed, not generic.
    Fonts, artwork and audio have recorded usage rights.

## Recommended practices

- Build one design system: typography, palette, button geometry, selected/activated rules, transitions, audio identity.
- Quantize the palette in the menu designer with the same code that writes the PDS (WYSIWYG parity).
- Keep anti-aliasing: reserve 8-16 alpha ramp entries for edges; dither large gradients in the *video* background, not in IG.
- Keep a consistent focus order (left-to-right, top-to-bottom) and equal spacing; avoid diagonal-only reachability.
- Use `default_selected_button_id_ref = 0xFFFF` on pages that re-enter via loop so selection survives (menu-navigation.md).
- Generate preview PNGs (with safe-area overlays) and a short preview video for review.

## Prohibited / discouraged practices

- Text smaller than the minimums; text outside title safe; low-contrast "subtle" labels.
- Using palette index 0xFF for a visible color; more than 255 visible colors in a palette; IG objects at full-frame size.
- Any BD-J, pop-up on SD titles, `composition_time_out_pts`/`selection_time_out_pts` reliance (libbluray ignores them;
  hardware meaning of 0 is UNVERIFIED), or user timeouts that would drop to page 0 unexpectedly.
- 1080p23.976 menus beside a 59.94 Hz film set; loud or long button sounds; third-party music.
- Fragmenting ICS/ODS without need; animated buttons whose timing cannot be tested.

## Rationale

IG is the only menu technology guaranteed on every player without a Java runtime, so its limits define the design. The
conservative budgets leave room for strict hardware decoders that libbluray does not emulate (libbluray ignores IG PTS/DTS).
Safe-area and size rules protect legibility on TVs that overscan or sit far away.

## Implementation examples

Safe-area boxes on 1920x1080: action safe x 67..1853, y 38..1042; title safe x 96..1824, y 54..1026. Example main-menu
page: three 560x96 px buttons (Films, Special Features, About the Collection; no Play All) left-aligned at x = 160, y = 380 + n x 120, label type 44 px, selected state = bright fill plus 6 px left bar.

Palette sketch (YCrCbT): `[0]=(16,128,128,0) transparent`, `[1..8]` white-to-grey ramp, `[9..20]` accent ramp with alpha
steps (255/192/128/64), ..., `[255]=(16,128,128,0)` reserved transparent. Normal/selected/activated objects share the page
palette. Build objects as 8-bit indexed images, RLE as in interactive-graphics.md section 4.3 (end each line with `00 00`).

Menu clip recipe: 1920x1080i59.94 video (x264, `--tune stillimage`, fake-interlaced, GOP 30), AC-3 or LPCM audio, one IG
display set (ICS Epoch Start + PDS + ODS + END) muxed at clip start; CLPI with video + audio + IG (0x91) and EP_map;
MPLS with IG as STN IG #1.

## Validation procedure

1. Designer export: PNG with safe-area overlays; check every label inside title safe, sizes >= minimums (script-measure
   type height), contrast ratio computed from palette colors.
2. IG structural: round-trip through libbluray (`hdmv_test`/VLC debug), the checklist in interactive-graphics.md section 8
   (one segment per PES, exact lengths, page 0, valid neighbor ids, STN IG #1, no PlayPL in buttons).
3. Budget check script: counts pages, buttons, palettes, objects, decoded area, ICS+PDS+ODS bytes against item 4.
4. VLC + libbluray: open menu, move through every button, confirm selected state is visible, sounds play, selection survives
   a loop.
5. Hardware (when available): load time from disc insert, selected-state clarity at 10 ft on a TV, loop blink, audio
   level of menu music vs film. All hardware results recorded as results or as "unverified"; never inferred.

## References

- [interactive-graphics.md](../research/interactive-graphics.md) (sections 3-9), [video-encoding.md](../research/video-encoding.md) 6.6,
  [audio-encoding.md](../research/audio-encoding.md) 2, [bdmv-file-formats.md](../research/bdmv-file-formats.md) sections 3-6;
  references.md: libbluray, Panasonic patents US 7,672,570 / US 7,660,511, BDSup2Sub, EBU R 95.
- Project Specific Guidelines: SOLUTION_ARCHITECTURE_GUIDELINES.md section 6 (designer renders exactly what is encoded).

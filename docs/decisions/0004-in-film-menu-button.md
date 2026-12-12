# ADR-0004: In-film menu button (always-on IG in every title)

Date: 2026-12-04. Status: accepted; implemented 2026-12-04 (verified with libbluray and VLC on a full disc; hardware
untested). The menu design it builds on has no pop-up menu (an earlier production decision, ADR numbers 0002 and 0003,
kept in that production's repository); this ADR adds an always-on interactive-graphics button to the titles.

## Context

On a hardware test (Sony BDP-S3700, controlled by a Fire TV remote through HDMI-CEC) there was no way back to the
menu during a film. CEC passes only arrows, OK, Back, play/pause and FF/REW; the remote has no Top Menu or Pop-up
key, and HDMV discs never receive Back. Top Menu works on the disc (no title masks menu call), and a title that
ends returns to its film page, but many viewers have only an arrows-and-OK remote. The goal: make the disc as widely
usable as possible.

## Decision

Every title (films and extras) carries an always-on IG stream with two buttons:

- **Idle** (selected by default, invisible in every state; OK does nothing): the film plays with nothing on screen
  and a stray OK cannot leave it.
- **Menu** (reached from Idle with any arrow; its selected state shows a small "OK: Menu" hint in the title-safe
  area): OK runs the same commands as the title's normal end (back to its film page with the same button
  restored); any arrow returns to Idle, hiding the hint.

No reliance on IG time-outs (player support varies). Display sets repeat as acquisition points through each clip
so chapter jumps, resume and skips pick the button up. The streams are added to the existing tsMuxeR clips
without re-encoding video or audio.

## Consequences

- Works with any remote that has arrows and OK (CEC pass-through, TV remotes), plus Top Menu on Blu-ray remotes.
- The Pop-up/Menu key still does nothing: a clip's IG is either always-on or pop-up, and always-on covers more
  remotes. Back still does nothing (not available to HDMV).
- Every title clip, its CLPI and playlist change; the image is rebuilt and fully re-validated.
- Risk: always-on IG during long titles is less common on commercial discs; it must be tested on hardware (Sony
  player above first, then other players and consoles).

## Implementation notes (2026-12-04)

- `bdmaker disc inject-ig` (`IgClipInjector`, `InFilmMenuInjector`) writes new clips from the untouched tsMuxeR
  clips: IG PID 0x1400 added to the PMT and CLPI, EP map shifted, and every original packet kept byte for byte at
  its original arrival time (re-read and verified per clip).
- Buttons: Idle 4001 (8x8 transparent object: libbluray ignores keys until a button object is drawn), Menu 4002
  ("OK: Menu", Source Sans 3 cream on a translucent pill, 8.3:1). Page default_selected_button 0xFFFF and
  `SetButtonPage(4001, 0)` in each title object before PlayPLatMK.
- Acquisition Points vs. selection: libbluray re-initialises the page (`GC_CTRL_INIT_MENU`, `_select_page(0)`) on
  every complete display set. With no page default it keeps PSR10, so a showing hint stays up; with a page default
  of Idle it would hide every 5 s. Measured: the hint survives three consecutive repeats in libbluray and an 11 s hold
  in VLC (330 frames, no blink). Repeats are byte-identical to the Epoch Start except composition_state.
- Display sets: Epoch Start after the first EP entry, then every 5 s and after every chapter mark's EP entry; no
  time-outs. Graphics PES with PTS = DTS carry only the PTS.
- Recommended menu text on each film page: "During the film: press any arrow, then OK, for the menu."
- First disc built with it: a four-feature BD-25 image of 23,948,623,872 bytes; libbluray structure dumps, a
  navigation walk on the folder and on the image, and a VLC check all passed. Hardware steps are left to each
  production's checklist.
- Open: hardware behaviour on repeats (reset or blink), CEC arrows during playback, PS4 X (may pause).

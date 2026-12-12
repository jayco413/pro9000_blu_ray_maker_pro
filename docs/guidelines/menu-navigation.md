# Menu navigation (HDMV objects, GPR dispatch, return behavior)

## Scope

index.bdmv wiring, MovieObject programs, IG button commands, GPR conventions, chapter/audio/subtitle selection, return and
resume behavior, and the no-dead-end rules. Visuals are in menu-design.md.

## Requirements

1. **[RECOMMENDED]** Every visible button performs its stated action; no dead ends; the viewer can always return to
   the main menu; supplements return to an appropriate menu; defaults are sensible (default button = first action,
   "Play Film" on a film page).
2. **[SPEC-MANDATORY]** Navigation commands are the 12-byte format with exact operand count, reserved bits 0, I-flags only on
   used operands. Movie objects are 0-based indexes in `MovieObject.bdmv`; the HDMV VM aborts after 1,000,000 commands.
3. **[DECISION]** **Every movie object ends in an explicit `JumpTitle`/`JumpObject`/loop (`GoTo`)**. Never fall
   off the end or end on `Break`: libbluray just stops (`HDMV_EVENT_END`).
4. **[DECISION]** **GPR dispatch pattern.** Buttons never start playlists. A button command list sets GPRs (action,
   parameter) and ends in `JumpTitle k` or `JumpObject n`; the target object performs `PlayPL`/`PlayPLatMK`. Reason: libbluray
   rejects `PlayPL` inside button commands (spec position UNVERIFIED), and `JumpTitle` from a button discards the menu object
   cleanly.
5. **[DECISION]** Index: FirstPlay -> MObj 0; TopMenu -> MObj 1; Titles 1..N -> feature and helper objects. Flags:
   FirstPlay `resume=0, menu_call_mask=1, title_search_mask=1`; menu objects `resume=0, menu_call_mask=0,
   title_search_mask=1`; feature title objects `resume=1, masks 0`; helper titles `access_type` 1 or 3. HDMV
   playback_type: 0 features, 1 menus/FirstPlay.
6. **[DECISION]** GPR map (GPRs are not reset on title change and start at 0; initialize all in the FirstPlay object):
   r0 scratch; r1 requested chapter mark (0-based over **all** PlayListMark entries; keep only entry marks so mark = chapter
   - 1); r2 last selected button (copy of PSR10); r3 return-menu code (1 Main, 2 Films, 3 Film page k, 4 Special
   Features); r4 current film number; r5 requested playlist for the generic player; r6 audio choice; r7 subtitle choice;
   r8-r15 reserved. PSRs are read-only to commands.
7. **[RECOMMENDED]** After a feature or supplement ends (playlist ends, object continues at pc+1), return to the
   menu stored in r3 (features default to that film's page; supplements to the Special Features page), and reset r1 to 0.
8. **[DECISION]** Title end -> `JumpTitle 0` (TopMenu) is the fallback; confirmed only by libbluray semantics (title 0 =
   TopMenu). If a hardware player rejects it (UNVERIFIED that any does), register the menu also as an ordinary title and use
   `JumpTitle N+1`.
9. **[RECOMMENDED]** IG `default_selected_button_id_ref = 0xFFFF` on pages that re-enter by menu-loop restart (new DS
   re-triggers INIT_MENU and returns to page 0), so PSR10 keeps the user's selection; pages entered fresh may name an explicit
   default. Neighbor ids (up/down/left/right) must reference an existing, enabled button on the page or the button itself.
10. **[RECOMMENDED]** Menu key during playback returns to the top menu (feature objects `resume=1` so `Resume` works
    if offered); no Menu-key or Title-search UO masks on feature playlists.
11. **[DECISION]** Region-free: no PSR19/PSR20 reads. No dependence on libbluray-unimplemented features:
    navigation timer expiry (SetNVTimer), `composition_time_out_pts`, `selection_time_out_pts`,
    `default_activated_button_id_ref`, playlist random/shuffle (these do nothing in libbluray and are unverified on hardware).
12. **[RECOMMENDED]** Audio/subtitle selection uses `SetStream` (operands per hdmv-navigation.md section 2.5) from
    button commands or the object before `PlayPL`; the selection is visible in the menu (state graphic) and reliable.

## Recommended practices

- Generate objects with the navigation compiler from the project graph; run a graph check (all targets exist, reachability
  of Main from every node, no object without a terminal jump) before writing bytes.
- Initialize r1..r15 in FirstPlay; reset r1 after use so a direct title search starts at mark 0.
- Keep objects short; prefer immediate operands; add comments to the model, not the binary.
- Chapter pages: one chapter per button with thumbnail objects; chapters begin at the intended locations (marks on IDR).

## Prohibited / discouraged practices

- `PlayPL` in a button command; ending an object on `Break` or the last command without a jump.
- Falling back to a different menu silently; hidden buttons that can be selected; buttons whose neighbor id is invalid
  (libbluray writes it to PSR10 unvalidated; a bad id leaves nothing highlighted).
- Relying on PSR writes, 3D/UHD commands, BD+ commands; assuming libbluray accepting a command means hardware will.
- Region logic, parental logic, random/shuffle playlists, Play-All unless proven reliable.

## Rationale

The dispatch pattern keeps every PlayPL in a movie object (where it is legal and field-proven by tsMuxer discs) and all
menu state in GPRs, which survive title changes. libbluray is lenient about operand counts and IG timing, so rules are
stricter than its behavior, and hardware-only behaviors stay marked UNVERIFIED.

## Implementation examples

Mnemonics (opcodes from hdmv-navigation.md; JumpTitle k = `21 81 00 00 | k | 0`; PlayPLatMK with register operand 2 =
`42 82 00 00 | pl | 00000001` meaning r1):

```
Button "Chapter 7 of Film 2" (IG command list):
  Move r1, 6            ; mark index = chapter - 1
  Move r3, 3            ; return to film page
  Move r4, 2
  JumpTitle 2           ; Title 2 = Film 2

Title 2 object (resume=1):
  0: PlayPLatMK 102, r1 ; playlist 00102.mpls from mark r1
  1: Move r1, 0
  2: JumpObject 5       ; ReturnDispatcher

Button "Play Film 2":  Move r1, 0 ; Move r3, 3 ; Move r4, 2 ; JumpTitle 2

ReturnDispatcher (MObj 5, resume=0):
  0: Compare r3 == 1   ; if true run command 1, else skip it
  1: JumpObject 1      ; Main menu
  2: Compare r3 == 3
  3: JumpObject 7      ; film page menu object
  4: Compare r3 == 4
  5: JumpObject 8      ; Special Features
  6: JumpTitle 0       ; safe default: TopMenu
```
(COMPARE: if true execute the next command, otherwise skip it.) Remember-last-button: button `Move r2, PSR10`; menu object
before `PlayPL`: `SetButtonPage` with button flag, register mode, `51 40 00 03 | 80000002 | 00000000`; or ICS
`default_selected_button_id_ref = 0xFFFF`.
Menu object: `0: PlayPL <menu>  1: GoTo 0` (loop) or a still_mode=2 PlayItem with no loop.
FirstPlay: `Move r0..r15, 0 ; [PlayPL intro] ; JumpTitle 0`.
Generic supplement player (r5 = playlist number): `PlayPL r5` (register operand) then the ReturnDispatcher; hardware
acceptance of a register `PlayPL` is UNVERIFIED (tsMuxer uses it in its TopMenu object).

## Validation procedure

1. Compiler graph check: every jump target exists; Main reachable from every object and page; every object ends in a jump.
2. `mobj_dump`, `index_dump`, `mpls_dump` (libbluray tools, on Linux or in WSL): command lists match the model; marks equal the chapter
   list; no PlayPL inside IG commands (inspect with `bd_info`/an IG decode).
3. `hdmv_test` (run with no arguments for usage; syntax UNVERIFIED) and VLC/libbluray: execute every button path
   automatically where possible, otherwise by hand.
4. Manual checklist (software and each hardware device): FirstPlay then Main; every button; arrow navigation on every page;
   every film from Play and from each chapter (start frame correct); every supplement; Menu key mid-film; end-of-title return
   location; audio and subtitle selection; selection kept after a menu loop; no object hangs.
5. Record each item as pass, fail or unverified per platform in the QA matrix. Never infer hardware behavior from VLC.

## References

- [hdmv-navigation.md](../research/hdmv-navigation.md) (sections 1-6), [interactive-graphics.md](../research/interactive-graphics.md) sections 3 and 5,
  [bdmv-file-formats.md](../research/bdmv-file-formats.md) sections 1-2; references.md: libbluray, tsMuxer, Panasonic US 7,672,570.

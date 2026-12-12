# HDMV navigation: commands, registers, and title/menu wiring

Sources: **LB** = libbluray 1.5.2 (`library/files/libbluray/src/libbluray/`), **TSM** = tsMuxer
(`library/files/tsMuxer/tsMuxer/`), **PAT** = Panasonic US 7,672,570 B2 (`library/files/patents/`). See
[references.md](references.md). libbluray's VM is the reference *behaviour*. Where a hardware player may
differ, the text says so and is marked **UNVERIFIED**.

## 1. The 12-byte navigation command

Parsed by LB `hdmv/mobj_parse.c:53-75` (`mobj_parse_cmd`). The same encoding is used in
`MovieObject.bdmv` and in IG button commands (`decoders/ig_decode.c:79-84`).

| Byte | Bits (MSB to LSB) | Field |
|---|---|---|
| 0 | 3 | **operand_count** (0..2). The VM fetches only this many operands (`hdmv_vm.c:291-297`). It **must** be at least the number of operands the opcode uses. |
| 0 | 2 | **command_group**: 0 = BRANCH, 1 = COMPARE, 2 = SET |
| 0 | 3 | **command_sub_group** |
| 1 | 1 | **I-flag for operand 1** (1 = immediate value, 0 = register reference) |
| 1 | 1 | **I-flag for operand 2** |
| 1 | 2 | reserved |
| 1 | 4 | **branch_option** (BRANCH group) |
| 2 | 4 | reserved |
| 2 | 4 | **compare_option** (COMPARE group) |
| 3 | 3 | reserved |
| 3 | 5 | **set_option** (SET group) |
| 4-7 | 32 | **operand 1** (destination) |
| 8-11 | 32 | **operand 2** (source) |

**Register operands.** When the I-flag is 0:

- Values `0x00000000`-`0x00000FFF` mean GPR 0..4095.
- `0x80000000 | n` means PSR n (0..127).
- Any other value is an invalid register and reads as 0 (`hdmv_vm.c:171-212`).
- **Writes to PSRs are rejected**, so PSRs are read-only from commands (`:192-194`).

## 2. Instruction set table

Opcodes come from LB `hdmv/hdmv_insn.h:27-128`; semantics from LB `hdmv/hdmv_vm.c:1065-1230`. Mnemonics follow
LB `hdmv/mobj_print.c`. "First 4 bytes" assumes immediate operands. Clear the I-bit (`0x80` for operand 1,
`0x40` for operand 2 in byte 1) to use a register instead.

### 2.1 BRANCH group (grp=0)

| Sub-grp | branch_opt | Mnemonic | Ops | First 4 bytes (imm) | Semantics (libbluray) |
|---|---|---|---|---|---|
| 0 GOTO | 0 | NOP | 0 | `00 00 00 00` | |
| 0 | 1 | GoTo *n* | 1 | `20 81 00 00` | pc = n (an index into this object's command list) |
| 0 | 2 | Break | 0 | `00 02 00 00` | terminate the object (pc = 2^17) |
| 1 JUMP | 0 | JumpObject *id* | 1 | `21 80 00 00` | Run movie object *id* from pc 0. The suspended object is kept, and the playing playlist is stopped (`:568-589`). |
| 1 | 1 | JumpTitle *t* | 1 | `21 81 00 00` | Discards the suspended object and the PSR backup, then starts title *t* (`:591-608`). **t=0 means TopMenu, t=0xFFFF means FirstPlay**, and 1..N are index titles (`:556-566`). |
| 1 | 2 | CallObject *id* | 1 | `21 82 00 00` | Suspend (backs up PSR4-8 and 10-12) and jump to the object (`:610-622`) |
| 1 | 3 | CallTitle *t* | 1 | `21 83 00 00` | Suspend and start title *t* (`:624-639`) |
| 1 | 4 | Resume | 0 | `01 04 00 00` | Restore the suspended object and PSRs. If it was suspended inside PlayPL, playback resumes; otherwise execution continues at pc+1 (`:512-549`). |
| 2 PLAY | 0 | PlayPL *pl* | 1 | `22 80 00 00` | Start `pl.mpls` (numeric file name). The object is suspended until the playlist ends, then **continues at the next command** (`:645-668, 455-470`). **Rejected inside IG button commands** (`:647-652`). |
| 2 | 1 | PlayPLatPI *pl, pi* | 2 | `42 C1 00 00` | PlayPL starting at PlayItem *pi* (0-based) |
| 2 | 2 | PlayPLatMK *pl, mk* | 2 | `42 C2 00 00` | PlayPL starting at mark *mk*. This is 0-based over **all** marks in the PlayListMark table, not chapter numbers (`bluray.c:1931`). |
| 2 | 3 | TerminatePL | 0 | `02 03 00 00` | **Only valid in IG commands.** Stops the playlist and resumes the movie object after its PlayPL (`:694-711`). |
| 2 | 4 | LinkPI *pi* | 1 | `22 84 00 00` | **IG commands only.** Seek within the current playlist, then end the button program (`:670-692`). |
| 2 | 5 | LinkMK *mk* | 1 | `22 85 00 00` | **IG commands only.** Seek to mark *mk* (0-based, all marks). |

### 2.2 COMPARE group (grp=1, op_cnt=2)

First byte `0x48`; compare option in byte 2. "If the condition is true, execute the next command; otherwise
skip it" (`pc += !cond`, then the normal +1) (`:1135-1152`).

| cmp_opt | Mnemonic | Condition | Example `r5 == 3` (src immediate) |
|---|---|---|---|
| 1 | BC | `(src & ~dst) == 0`: all bits of src are set in dst | `48 40 01 00` |
| 2 | EQ | dst == src | `48 40 02 00 00000005 00000003` |
| 3 | NE | dst != src | `48 40 03 00` |
| 4 | GE | dst >= src | `48 40 04 00` |
| 5 | GT | dst > src | `48 40 05 00` |
| 6 | LE | dst <= src | `48 40 06 00` |
| 7 | LT | dst < src | `48 40 07 00` |

All comparisons are unsigned 32-bit.

### 2.3 SET group, sub-group 0 (arithmetic; grp=2; first byte `0x50`)

Results are stored in operand 1 (a GPR). Storing to an immediate or a PSR fails (`:236-258`).

| set_opt | Mnemonic | Semantics | e.g. `r1 = 7` |
|---|---|---|---|
| 1 | Move | dst = src | `50 40 00 01 00000001 00000007` |
| 2 | Swap | swap dst and src (both registers) | `50 00 00 02` |
| 3 | Add | saturating at `0xFFFFFFFF` | `50 40 00 03` |
| 4 | Sub | floors at 0 | `50 40 00 04` |
| 5 | Mul | saturating | |
| 6 | Div | src=0 gives `0xFFFFFFFF` | |
| 7 | Mod | src=0 gives `0xFFFFFFFF` | |
| 8 | Rnd | dst = random value in 1..src | |
| 9 | And | | |
| 10 | Or | | |
| 11 | Xor | | |
| 12 | BitSet | dst \|= 1<<src (src < 32) | |
| 13 | BitClr | dst &= ~(1<<src) (src < 32) | |
| 14 | ShiftLeft | src >= 32 gives 0 | |
| 15 | ShiftRight | src >= 32 gives 0 | |

### 2.4 SET group, sub-group 1 (SetSystem; grp=2; first byte `0x51` with 2 operands, `0x31` with 1, `0x11` with 0)

| set_opt | Mnemonic | Ops | First 4 bytes | Operand encoding and behaviour |
|---|---|---|---|---|
| 1 | SetStream | 2 | `51 C0 00 01` | See §2.5. Writes PSR1, PSR2, PSR0 and PSR3 (`:717-755`). |
| 2 | SetNVTimer | 2 | `51 C0 00 02` | op1 low 16 bits = movie object id; op2 low 16 bits = timeout in seconds (<= 300; 0 cancels). **libbluray does not implement timer expiry** (`:927-960`). |
| 3 | SetButtonPage | 2 | `51 C0 00 03` | See §2.6 |
| 4 | EnableButton | 1 | `31 80 00 04` | op1 = button id. **IG commands only; ignored in movie objects** (`:868-878`). |
| 5 | DisableButton | 1 | `31 80 00 05` | IG commands only |
| 6 | SetSecondaryStream | 2 | `51 C0 00 06` | PiP/secondary audio (not needed) |
| 7 | PopUpMenuOff | 0 | `11 00 00 07` | IG commands only. Hides a pop-up menu. |
| 8 | StillOn | 0 | `11 00 00 08` | IG commands only. Pauses video (raises a player still event). |
| 9 | StillOff | 0 | `11 00 00 09` | IG commands only |
| 10 | SetOutputMode | 1 | `31 80 00 0A` | 3D; ignored unless the player is profile 5 |
| 11 | SetStreamSS | 2 | | 3D |
| 16 | (`0x10`) | 2 | | BD+ PSR103. Not for us. |

### 2.5 SetStream operand bits (LB `:214-224, 717-755`; TSM `blurayHelper.cpp:179-204`)

| Operand | Bits | Meaning |
|---|---|---|
| op1 | 31 | primary-audio flag (1 = change audio) |
| op1 | 27..16 | primary audio stream number (1-based STN index), to PSR1 |
| op1 | 15 | PG/TextST flag (1 = change PG stream) |
| op1 | 14 | PG display flag (1 = subtitles on); always copied to PSR2 bit 31 |
| op1 | 11..0 | PG/TextST stream number, to PSR2 bits 11..0 |
| op2 | 31 | IG flag |
| op2 | 23..16 | IG stream number, to PSR0 |
| op2 | 15 | angle flag |
| op2 | 7..0 | angle number, to PSR3 |

In register mode (I-flag 0), the flag bits stay in the instruction word. The 12-bit fields hold **GPR
numbers**, and the VM substitutes those GPRs' values (`_read_setstream_regs`).

Example used by tsMuxer: "audio 1, PG 1 on" is `51 C0 00 01 | 80 01 C0 01 | 00 00 00 00`. This is built by
`makeDefaultTrackCommand`: it ORs 1-based indexes with `0x80` into bytes 4 and 6, and adds `0x40` in byte 6
for "all subtitles" mode.

### 2.6 SetButtonPage operand bits (LB `:226-234, 840-866`; `decoders/graphics_controller.c:1653-1730`)

| Operand | Bits | Meaning |
|---|---|---|
| op1 | 31 | button flag (1 = select the button in bits 15..0) |
| op1 | 15..0 | button_id |
| op2 | 31 | page flag (1 = change to the page in bits 7..0) |
| op2 | 30 | **out-effect skip flag**: 1 = do *not* play the old page's out_effects |
| op2 | 7..0 | page_id |

- **In a movie object:** this just writes PSR10 and/or PSR11 (`hdmv_vm.c` `_set_button_page`, movie-object
  branch). The PSR10 write does preselect the button for the next menu display (when the ICS uses
  `default_selected_button_id_ref = 0xFFFF`). **The PSR11 (page) write does not survive:** every IG display set
  decoded in a playing clip triggers `GC_CTRL_INIT_MENU`, which selects page 0 (`bluray.c:2125-2128`,
  `graphics_controller.c:2051-2053`). *Corrected by PoC 2026-12-02*: to return to a later page, remember a page-0
  button that leads to it (what `NavigationCompiler` does) or author the page as its own menu clip.
- **Register operands** (I-flag 0): libbluray keeps the operand's top two flag bits and takes the value from the
  GPR numbered in bits 11..0, masked to 30 bits (`_read_setbuttonpage_reg`). So `op1 = 0x80000000 | n` means "set
  button = GPR n" (verified by the PoC: return-to-menu restores the last button).
- **In an IG button:** it queues a page/button change and **ends the button's command list** (pc = 2^17).
- If the page flag is set but the page is current or invalid, the command is ignored.
- If only the button flag is set and the button is invalid or already selected, the command is ignored.

## 3. Player Status Registers (PSR) and GPRs

Source: LB `register.h:36-80`, initial values `register.c:42-118`, names `hdmv/mobj_print.c:30-160`.
PS = player setting, which is read-only for both commands and the disc.

| PSR | Meaning | Init | Notes for us |
|---|---|---|---|
| 0 | IG stream number | 1 | 1-based STN IG index. If it is 0 or greater than num_ig, libbluray resets it to 1 (`bluray.c:397-403`). **Put the menu IG at STN IG #1.** |
| 1 | Primary audio stream number | `0xFF` | If 0 or above the count, it is auto-selected by language (PSR16) at clip start (`bluray.c:372-383`) |
| 2 | PG/TextST stream (bits 11..0), PiP PG (bits 27..16), display flag (bit 31) | `0x0FFF0FFF` | auto-selected like PSR1 |
| 3 | Angle number | 1 | |
| 4 | **Title number**: 1..N; **0 = TopMenu, 0xFFFF = FirstPlay** | `0xFFFF` | Set by the player on title start (`bluray.c:3584, 3620`) |
| 5 | **Chapter number** (1-based over entry marks); `0xFFFF` = invalid | `0xFFFF` | |
| 6 | PlayList id (the mpls number) | 0 | |
| 7 | PlayItem id (0-based) | 0 | |
| 8 | Presentation time (45 kHz) | 0 | |
| 9 | Navigation timer | 0 | |
| 10 | **Selected button id** | `0xFFFF` | Written by the graphics controller. Read it in commands to know which button was used. |
| 11 | **Current IG page id** | 0 | |
| 12 | User style (TextST) | `0xFF` | |
| 13 | PS: parental level | `0xFF` | |
| 14 | Secondary audio/video | | |
| 15 | PS: audio capability | | |
| 16/17/18 | PS: audio / PG / menu language (ISO 639-2 packed) | | |
| 19/20 | PS: country, region (1 = A, 2 = B, 4 = C) | | |
| 21-31 | 3D/UHD/capabilities, profile (PSR31) | | |
| 36-44 | **Backup of PSR4-8 and PSR10-12**, written on suspend (CallTitle, CallObject, Menu Call with resume) | | `register.c:276-312` |
| 102-104 | BD+ | | |

**GPR use patterns:**

- There are 4096 32-bit GPRs, all 0 at start.
- They hold menu state: last selected button (copy PSR10 into a GPR on activation), the requested chapter,
  "first time through" flags, the language choice, and so on.
- **They are not reset on title change**, so initialise them in the FirstPlay object.
- tsMuxer uses r0, r2, r3, r4 and r10 for resume/chapter handling (§5.3).

## 4. index.bdmv wiring: how execution starts

Sources: LB `bluray.c:1100-1170` (title table build) and `3569-3631` (`_play_title`); `hdmv_vm.c:556-566`.

1. **Disc insert:** the player runs **FirstPlay** (index entry; PSR4 = `0xFFFF`). If FirstPlay is absent
   (`id_ref = 0xFFFF`), playback just sits idle in libbluray, and hardware players usually show the top menu.
   (UNVERIFIED; this is player specific.)
2. **TopMenu key** (Menu Call UO): checked against the UO masks (MOBJ `menu_call_mask`, PlayItem/AppInfo bit 0,
   IG page bit 0).
   - If the current movie object is playing a playlist and has `resume_intention_flag = 1`, it is suspended and
     the PSRs are backed up. Otherwise the playing object is discarded.
   - Then the TopMenu object runs with PSR4 = 0 (`bluray.c:3713-3735`, `hdmv_vm.c:1363-1397`).
3. **Title search / `JumpTitle t`:** the player runs `Title[t]`'s movie object with PSR4 = t.
   `access_type` bit 0 prohibits user title search (in index titles). `title_search_mask` blocks Title Search
   UOs.
4. **A movie object runs commands until** one of these happens:
   - **PlayPL\***: the object is suspended at that pc. When the playlist ends, it **continues at pc+1**
     (`bluray.c:3918-3929` calls `hdmv_vm_resume`).
   - **JumpObject/JumpTitle/CallTitle/Resume.**
   - **It runs off the end of its command list or hits Break:** `HDMV_EVENT_END`, and **nothing happens**.
     libbluray just stops (`bluray.c:3826-3829`). An object must never "fall off the end" unless stopping
     is intended.
5. **IG button activation:** the button's commands run as a temporary object (`hdmv_vm_set_object`).
   - The movie object that started the menu playlist stays "playing" underneath.
   - When the button commands end (`HDMV_EVENT_IG_END`), the menu stays up and PSR10 is re-validated.
   - Allowed in buttons:
     - JumpTitle, CallTitle, JumpObject, CallObject, Resume, Set/Compare
     - LinkPI/LinkMK, TerminatePL
     - SetButtonPage, Enable/DisableButton, PopUpOff, StillOn/Off
   - **PlayPL is rejected inside buttons** (`hdmv_vm.c:647-652`). To start a different playlist from a button,
     use JumpTitle/JumpObject to an object that does the PlayPL, or set a GPR and TerminatePL so the menu's
     movie object continues and dispatches. Whether the BD spec itself forbids PlayPL in button commands is
     **UNVERIFIED**; libbluray's behaviour is the conservative constraint.

### 4.1 Flags summary

| Flag | Where | 1 means | Recommended |
|---|---|---|---|
| resume_intention_flag | each MOBJ | Menu Call during PlayPL suspends; `Resume` returns | **1** on feature title objects, **0** on menu, FirstPlay and helper objects |
| menu_call_mask | each MOBJ | Menu Call key prohibited | 1 on FirstPlay (the intro cannot be skipped to the menu); 0 elsewhere |
| title_search_mask | each MOBJ | Title Search key prohibited | 1 on FirstPlay and menu objects; 0 on features |
| playback_type (index) | Title entries | 0 = Movie title, 1 = Interactive title | 0 for features, 1 for menu/FirstPlay (tsMuxer does this). Informational in libbluray. |
| access_type (index) | Title entries | 1 = no direct jump by the user; 3 = also hidden | 0 for features; 1 or 3 for helper titles |

## 5. Patterns

### 5.1 Recommended object layout for our disc (all immediates)

```
index.bdmv: FirstPlay -> MObj 0 ; TopMenu -> MObj 1 ; Title1..TitleN -> MObj 2..N+1

MObj 0  FirstPlay  (resume=0, menu_call_mask=1, title_search_mask=1)
  0: Move   r0, 0                 50 40 00 01  00000000 00000000   ; init GPRs we use
  1: Move   r1, 0                 50 40 00 01  00000001 00000000
  2: PlayPL 10   (optional intro) 22 80 00 00  0000000A 00000000
  3: JumpTitle 0  (-> TopMenu)    21 81 00 00  00000000 00000000

MObj 1  TopMenu    (resume=0, mask=0, title_search_mask=1)
  0: PlayPL 1   (menu loop clip)  22 80 00 00  00000001 00000000
  1: GoTo 0     (loop)            20 81 00 00  00000000 00000000

MObj k+1  Title k  (resume=1, masks=0)
  0: PlayPL 100+k                 22 80 00 00  000000xx 00000000
  1: JumpTitle 0 (back to menu)   21 81 00 00  00000000 00000000
```

**Return to menu after a title ends:** the movie object continues after PlayPL when the playlist ends, so
the next command (`JumpTitle 0`, or `JumpObject <menu obj>`) returns to the menu. tsMuxer's generated
discs use `JumpTitle 0` from FirstPlay to reach TopMenu (TSM `blurayHelper.cpp:224-228`). This is
field-proven on hardware, but the "title 0 = TopMenu" semantics are confirmed only by libbluray
(`hdmv_vm.c:558-560`).

**Fallback, if a player rejects JumpTitle 0** (UNVERIFIED that any does): also make the menu an ordinary title
(e.g. Title N+1 pointing at MObj 1), and use `JumpTitle N+1`.

### 5.2 Menu buttons

- **"Play Title k":** `JumpTitle k` (`21 81 00 00 | k | 0`).
- **"Play chapter m of title k":** `Move r1, m`, then `JumpTitle k`. Title k's object then does:
  - `PlayPLatMK pl, r1` (`42 82 00 00 | pl | 00000001`: op1 immediate, op2 register r1)
  - then `Move r1, 0` and `JumpTitle 0`

  Reset r1 to 0 after use so a direct title search starts at mark 0.
- **Remember the last button:** a button command `Move r2, PSR10` (`50 00 00 01 | 00000002 | 8000000A`). In
  the menu object, before PlayPL, `SetButtonPage` with the button flag and register mode preselects it:
  `51 40 00 03 | 80000002 | 00000000`. Here op1 is register r2 with the button flag kept in bit 31, and op2 is
  immediate 0 (no page change).

  Alternative: set `default_selected_button_id_ref = 0xFFFF` in the ICS, so that the player falls back to
  PSR10 (see [interactive-graphics.md §5](interactive-graphics.md)).

### 5.3 tsMuxer's generated MovieObject.bdmv, decoded (TSM `blurayHelper.cpp:209-228`)

**MObj 0 (Title 1):**

- `Move r10, r0`
- `Move r0, 0`
- `[SetStream ...]` or `Move r0, 0`
- `PlayPLatMK <mpls>, r10`
- `Break`

**MObj 1 (TopMenu):**

- `Move r10, r3`, then `Move r3, 0xFFFF`
- `if r10 != 0xFFFF:` `PlayPL r10`
- `Move r10, r4`, then `Move r4, 0`
- `if r10 != 0:` `JumpTitle r10`
- `JumpTitle 1`

**MObj 2 (FirstPlay):**

- `Move r0, 0`
- `Move r2, 1`
- `Move r3, 0xFFFF`
- `Move r4, 0`
- `JumpTitle 0`

All tsMuxer objects have `resume_intention_flag = 1` and masks 0 (`blurayHelper.cpp:69-71`).

## 6. Things libbluray does NOT implement (so it will not catch our mistakes)

- Navigation timer expiry (`hdmv_vm.c:951`). IG `composition_time_out_pts` and `selection_time_out_pts`
  (`graphics_controller.c:892-897`). `default_activated_button_id_ref` (never referenced).
- PlayList playback_type random/shuffle.
- Strict validation of operand counts per opcode. Too many operands only produces a log message.

Hardware players are stricter in unknown ways. Keep commands canonical: exact op_cnt, reserved bits 0, and
I-flags set only for operands that are actually used.

# HDMV Interactive Graphics (IG) stream: byte-level reference

Sources:

- **LB** = libbluray 1.5.2, `library/files/libbluray/src/libbluray/decoders/`. Files: `ig.h`, `ig_decode.c`,
  `pg.h`, `pg_decode.c`, `graphics_processor.c`, `graphics_controller.c`, `m2ts_demux.c`, `hdmv_pids.h`,
  `overlay.h`.
- **FF** = FFmpeg `pgssubdec.c` (`library/files/ffmpeg-pgs/`).
- **BS** = BDSup2Sub `SupBDWriter.java` (`library/files/bdsup2sub/`), a PGS *encoder*.
- **PAT** = Panasonic US 7,672,570 B2 and related patents (`library/files/patents/`).
- **TSM** = tsMuxer.

PG (subtitles) and IG share the segment framing, PDS, ODS, RLE and END. IG differs only in its composition
segment (ICS).

No open-source IG *encoder* was found. Everything here comes from decoders plus patents. **The ICS writer is
the highest-risk part of the project**; see §9.

## 1. Stream structure

- The IG elementary stream is a sequence of **segments**. One **Display Set (DS)** is:
  1. one **ICS**
  2. zero or more **PDS**
  3. zero or more **ODS**
  4. one **END**
- **Ordering matters in libbluray:**
  - PDS, ODS and END segments that arrive before an ICS are dropped as "orphan" (`graphics_processor.c:223-226,
    244-247, 291-294, 511-515`).
  - The DS counts as complete only when END arrives (`:516`).
  - The PG convention (BS `SupBDWriter`: PCS, WDS, PDS, ODS, END) and PAT (FIG. "ICS, PDS, ODS, END") agree.
- The `composition_state` in the ICS (2 bits):
  - 0 = Normal Case
  - 1 = Acquisition Point
  - 2 = **Epoch Start**. libbluray drops all cached objects and palettes when it sees this
    (`graphics_processor.c:341-361`).

  A menu clip carries a single DS with Epoch Start.
- **A menu = 1 ICS** holding up to 255 pages, each with BOGs and buttons. All button graphics are ODS objects
  in the same DS. Each page selects one palette.

## 2. Segment header (LB `graphics_processor.c:47-57, 487-532`; FF `pgssubdec.c:42-48`)

| Bytes | Field |
|---|---|
| 1 | segment_type: **`0x14` PDS**, **`0x15` ODS**, `0x16` PCS (PG only), `0x17` WDS (PG only), **`0x18` ICS**, **`0x80` END**. TextST uses `0x81`/`0x82`. |
| 2 | segment_length: the number of bytes that follow (max 65535) |

**Carriage rule:** each PES packet carries **exactly one segment**. libbluray treats `PES payload[0]` as the
segment type (`graphics_processor.c:487-494`), and tsMuxer/BS write one segment per PES.

## 3. ICS: Interactive Composition Segment (type `0x18`)

Parser: LB `ig_decode.c:39-353`; field semantics from PAT `US7672570B2.txt` lines 1296-1390 (§3.5).

### 3.1 ICS header (fixed offsets inside the segment)

| Seg. offset | Bits | Field | Value for us |
|---|---|---|---|
| 0 | 8 | segment_type | `0x18` |
| 1 | 16 | segment_length | |
| 3 | 16 | video_descriptor.video_width | 1920 |
| 5 | 16 | video_descriptor.video_height | 1080. Width and height define the IG plane size that libbluray opens (`graphics_controller.c:1365-1367, 1453-1457`). |
| 7 | 4 | video_descriptor.frame_rate (code as in MPLS: 1 = 23.976) | e.g. 1, so byte = `0x10` |
| 7 | 4 | reserved | |
| 8 | 16 | composition_descriptor.composition_number | 0, incremented for each new DS in the stream |
| 10 | 2 | composition_descriptor.composition_state | **2 = Epoch Start** (byte `0x80`) |
| 10 | 6 | reserved | |
| 11 | 1 | sequence_descriptor.first_in_sequence | 1 |
| 11 | 1 | sequence_descriptor.last_in_sequence | 1 (byte `0xC0` if not fragmented) |
| 11 | 6 | reserved | |
| 12 | 24 | **interactive_composition_length** | the number of bytes that follow. libbluray rejects the ICS unless this equals the remaining bytes *exactly*, after fragment joining (`ig_decode.c:278-283`). |

**Fragmentation:**

- An ICS longer than one segment is split into several `0x18` segments with the same bytes 8..10
  (composition_number + state byte).
- Set `first_in_seq` on the first fragment and `last_in_seq` on the last.
- Each continuation repeats bytes 3..11 (the header) and then continues the payload from byte 12. libbluray
  strips 12 header bytes from continuations (`graphics_processor.c:134-210`, `id_pos=8, sd_pos=11,
  data_pos=12`).
- After joining, the ICS must decode with first and last both set (`ig_decode.c:339-346`).
- Small menus fit in one segment, so **avoid fragmentation when possible**.

### 3.2 interactive_composition() (LB `ig_decode.c:274-312`)

| Bits | Field | Notes |
|---|---|---|
| 1 | stream_model | **0 = multiplexed** (IG is in the AV clip; the two timeouts follow). 1 = out-of-mux / preloaded (SubPath type 3; no timeouts). PAT calls this `loading_model`. |
| 1 | user_interface_model | **0 = Always-On** (shown as soon as the DS is decoded). 1 = **Pop-Up** (shown by the PopUp key / `GC_CTRL_POPUP`). |
| 6 | reserved | |
| *if stream_model == 0:* | | |
| 7 | reserved | |
| 33 | composition_time_out_pts | When the ICS stops being valid. **Not implemented in libbluray.** Use 0. (UNVERIFIED whether 0 means "never" on hardware. The safer choice may be the clip end PTS.) |
| 7 | reserved | |
| 33 | selection_time_out_pts | When selection ends and `default_activated_button` is auto-activated. **Not implemented in libbluray.** Use 0. |
| *end if* | | |
| 24 | user_time_out_duration (90 kHz ticks) | 0 = none. In libbluray it only acts for Pop-Up, or when the page is not 0: it hides the pop-up or returns to page 0 (`graphics_controller.c:346-358, 1919-1949`). |
| 8 | number_of_pages | at least 1. **Page 0 must exist**: menus always start on page 0 (`gc_run` `GC_CTRL_INIT_MENU`, `:2047-2050`). |
| ... | page()[number_of_pages] | |

### 3.3 page() (LB `ig_decode.c:210-245`)

| Bits | Field | Notes |
|---|---|---|
| 8 | page_id | 0..254. Looked up by id, not by position (`_find_page`). |
| 8 | page_version | Ignored by libbluray |
| 64 | UO_mask_table | Same layout as MPLS ([bdmv-file-formats.md §3.9](bdmv-file-formats.md)); ORed into the active UO mask while the page is shown |
| var | in_effects: effect_sequence() | Played before the page appears. 2 bytes `00 00` = none. |
| var | out_effects: effect_sequence() | Played when leaving the page. `00 00` = none. |
| 8 | animation_frame_rate_code | 0 = no animation (UNVERIFIED). n >= 1 means one animation frame every n video frames. libbluray's interval table looks inconsistent (`graphics_controller.c:430-441`), so do not use it to validate timing. |
| 16 | default_selected_button_id_ref | The button selected when the page appears. libbluray uses it if it is a valid, enabled button; otherwise PSR10, otherwise the first valid button (`:292-344`). **`0xFFFF` = dynamic (use PSR10).** PAT describes `0xFF` with older 8-bit ids. |
| 16 | default_activated_button_id_ref | Auto-activated at selection_time_out. Per PAT: `0xFFFF`(FF) = the currently selected button, 0 = none. Write **`0xFFFF`** if the timeout is unused (UNVERIFIED). **Unused by libbluray.** |
| 8 | palette_id_ref | The PDS palette used for all buttons on the page |
| 8 | number_of_BOGs | libbluray handles at most 256 (`ig.h:94`, `MAX_NUM_BOGS`) |
| ... | button_overlap_group()[number_of_BOGs] | |

effect_sequence() (LB `:129-184`, `pg_decode.c:61-88`):

- 8 number_of_windows, then for each window: 8 window_id, 16 x, 16 y, 16 width, 16 height (9 bytes)
- 8 number_of_effects, then for each effect:
  - 24 effect_duration (90 kHz)
  - 8 palette_id_ref
  - 8 number_of_composition_objects, then for each composition object:
    - 16 object_id_ref
    - 8 window_id_ref
    - 1 object_cropped_flag
    - 1 forced_on_flag
    - 6 reserved
    - 16 x, 16 y
    - if cropped: 16 crop_x, 16 crop_y, 16 crop_w, 16 crop_h

libbluray clears the plane and draws each effect's objects at (x,y) for `duration` (`:1357-1386, 1872-1917`).
It ignores the window geometry.

### 3.4 button_overlap_group() and button()

BOG (LB `:94-114`):

| Bits | Field |
|---|---|
| 16 | default_valid_button_id_ref: the button of this BOG shown when the page starts. `0xFFFF` = none, so the BOG area stays empty (`:409-427, 1458-1467`). |
| 8 | number_of_buttons |
| ... | button()[n] |

A BOG is a set of buttons sharing one screen area. Only one is "enabled" at a time; switch with
Enable/DisableButton. **For a normal menu, use one button per BOG.**

button() (LB `:39-87`). Fixed size: **35 bytes + 12 x number_of_navigation_commands**.

| Bits | Field | Notes |
|---|---|---|
| 16 | button_id | Unique within the ICS. This is what PSR10 holds. |
| 16 | button_numeric_select_value | Digit key 0-9 selects this button (`:1593-1597`). `0xFFFF` = no numeric select (it can never equal a digit). |
| 1 | auto_action_flag | 1 = activates immediately when selected (no Enter) |
| 7 | reserved | |
| 16 | button_horizontal_position | Top-left on the IG plane. libbluray draws objects at the button position (`:1272-1335`). |
| 16 | button_vertical_position | |
| 16 | upper_button_id_ref | Neighbor info. **Must reference an existing, enabled button on the same page, or the button's own id to ignore the key** (PAT). libbluray writes the neighbor id to PSR10 *without validating it* (`:1599-1631`); a bad id leaves nothing highlighted. |
| 16 | lower_button_id_ref | |
| 16 | left_button_id_ref | |
| 16 | right_button_id_ref | |
| 16 | normal_start_object_id_ref | `0xFFFF` = no graphic (the area is cleared) |
| 16 | normal_end_object_id_ref | If start == end the image is static. If end > start, objects start..end are played as an animation in id order (`:195-249`). |
| 1 | normal_repeat_flag | 1 = loop the animation; 0 = play once and hold the last object |
| 7 | reserved | |
| 8 | selected_sound_id_ref | Index into sound.bdmv, played on selection. **`0xFF` = none.** |
| 16 | selected_start_object_id_ref | |
| 16 | selected_end_object_id_ref | |
| 1 | selected_repeat_flag | |
| 7 | reserved | |
| 8 | activated_sound_id_ref | played on activation; `0xFF` = none |
| 16 | activated_start_object_id_ref | |
| 16 | activated_end_object_id_ref | (no repeat flag for activated) |
| 16 | number_of_navigation_commands | |
| 96 x n | navigation commands | Same 12-byte format as MovieObject ([hdmv-navigation.md](hdmv-navigation.md)) |

### 3.5 Worked example: Always-On, 1 page, 2 buttons (151 bytes)

Generated with a scratch script that follows the tables above. This is **not yet validated on a player**.

```
18 0094                     ICS, length 148
0780 0438 10                1920x1080, 23.976
0000 80 C0                  comp#0, Epoch Start, first+last
000088                      interactive_composition_length = 136
00                          stream_model 0, always-on
00 00000000 00 00000000     timeouts = 0 (10 bytes)
000000                      user_time_out_duration 0
01                          1 page
 00 00                      page_id 0, version 0
 0000000000000000           UO mask: nothing prohibited
 0000 0000                  no in/out effects
 00                         animation_frame_rate_code 0
 0000 FFFF                  default_selected=0, default_activated=FFFF
 00 02                      palette 0, 2 BOGs
 BOG0: 0000 01              default_valid=0, 1 button
  0000 FFFF 00 02F8 02BC    id0, no numeric, no auto, (760,700)
  0000 0001 0000 0001       up=0 down=1 left=0 right=1
  0000 0000 00              normal obj 0..0, no repeat
  FF 0001 0001 00           sel: no sound, obj 1..1
  FF 0002 0002              act: no sound, obj 2..2
  0001 21810000 00000001 00000000    1 cmd: JumpTitle 1
 BOG1: 0001 01
  0001 FFFF 00 02F8 0320    id1 at (760,800)
  0000 0001 0001 0001       up=0 down=1(self) left/right=self
  0003 0003 00 FF 0004 0004 00 FF 0005 0005
  0001 21810000 00000002 00000000    JumpTitle 2
```

## 4. PDS, ODS, RLE, END

### 4.1 PDS: Palette Definition Segment (type `0x14`)

Sources: LB `pg_decode.c:90-121`, `graphics_processor.c:289-339`; FF `pgssubdec.c` palette parser.

| Bits | Field |
|---|---|
| 8 | palette_id |
| 8 | palette_version_number |
| for each entry, until the end of the segment: 8 palette_entry_id, **8 Y, 8 Cr, 8 Cb, 8 T** (alpha: 0 = transparent, 255 = opaque) | |

- There are up to 256 entries (the id is 8 bits). The order **Y, Cr, Cb, T** is confirmed by both LB and FF.
- **Undefined entries are fully transparent.** libbluray zeroes the whole palette before decoding a full PDS
  (`pg_decode.c:118`).
- **Convention: entry `0xFF` is transparent** (LB `overlay.h:81`: "Entry 0xff is always transparent"; BS
  `SupBDWriter.java:88` "the last palette entry must be transparent"). Never use `0xFF` for a visible colour.
- Colour matrix: use **BT.709** for HD (FF uses 709 when height > 576) with limited range (Y 16-235,
  C 16-240, per LB `overlay.h:85-87`).
- When the ICS `composition_state` is 0 (Normal Case), a PDS with an existing id is a *partial update*
  (entries merged). Otherwise it is a full replacement (`graphics_processor.c:306-312`).
- **Limits:** at most 256 palettes per epoch for IG (Sonic HDMV decoder headers, open-source-ig-tools.md;
  the 8-palette limit belongs to PG). We use one.

### 4.2 ODS: Object Definition Segment (type `0x15`)

Sources: LB `pg_decode.c:219-254`, `graphics_processor.c:134-210, 242-287`; BS `SupBDWriter.java:59-67,
113-125`.

| Bits | Field |
|---|---|
| 16 | object_id (referenced by buttons and effects; animations use *consecutive* ids) |
| 8 | object_version_number |
| 1 | first_in_sequence |
| 1 | last_in_sequence |
| 6 | reserved |
| *first fragment only:* 24 object_data_length = **4 + RLE byte count** (it includes width and height). libbluray requires an exact match with the remaining bytes after joining. | |
| *first fragment only:* 16 object_width, 16 object_height | |
| RLE data (continues in the following fragments) | |

**Fragmenting a large object:**

- Split it across several `0x15` segments with the **same object_id and version**.
- The first fragment has the first flag set (`0x80`); the last has the last flag set (`0x40`).
- Continuations contain only `id(2) ver(1) seq(1)` followed by more RLE bytes. libbluray strips 7 bytes,
  i.e. the header plus these 4 (`data_pos = 7`).
- BS limits: a PES packet holds at most `0xFFFC` bytes, the first fragment at most `0xFFE4` RLE bytes, and
  continuations at most `0xFFEB` (`SupBDWriter.java:113-125`).

**Limits (UNVERIFIED):** object size up to 4096x4096; object ids 0..4095 for IG / 0..63 for PG per epoch.
Keep each object below 1920x1080.

### 4.3 RLE encoding (LB `pg_decode.c:144-217`; FF `decode_rle`; BS `encodeImage` :320-392)

One byte per 8-bit palette index, coded as follows:

| Code | Meaning |
|---|---|
| `CC` (CC != 0) | 1 pixel of colour CC |
| `00 0L` (L = 1..63, 6 bits) | L pixels of colour 0 |
| `00 4L LL` (14-bit L, 64..16383) | L pixels of colour 0 |
| `00 8L CC` (L = 3..63) | L pixels of colour CC |
| `00 CL LL CC` (14-bit L) | L pixels of colour CC |
| **`00 00`** | **end of line** |

**Encoder rules:**

- Runs never cross a line. Emit `00 00` after **every** line, including the last.
- The pixel total must equal width x height exactly. libbluray rejects objects with too many or missing pixels
  (`pg_decode.c:186-214`).
- Use literal bytes only for runs of 1-2 pixels with CC != 0, as BS does (BS uses the `00 8L` form for runs
  >= 3).
- Colour 0 is a normal palette entry; it is not transparent by itself. Transparency comes only from T.
  Choosing palette entry 0 as the transparent background makes RLE smallest, because `00 0L` is the cheapest
  run code.

### 4.4 END: End of Display Set (type `0x80`)

`80 00 00`: no payload. It completes the DS (`graphics_processor.c:510-518`).

## 5. Graphics controller behaviour (libbluray `graphics_controller.c`)

| Event | What happens | Lines |
|---|---|---|
| DS complete in a playing clip | `GC_CTRL_INIT_MENU` selects page 0: BOG buttons reset to `default_valid_button_id_ref`; the selected button becomes `default_selected` if valid, else PSR10, else the first valid button; the page is rendered. | `bluray.c:2125-2128`; `:2047-2050, 707-738, 409-450, 292-344` |
| Pop-Up model | Nothing is drawn until the PopUp key. Popping up always goes to page 0. PopUpOff or user timeout hides it. | `:2027-2044, 1403-1413` |
| Arrow keys | Move to the neighbor id in PSR10; play `selected_sound_id_ref`. | `:1599-1636` |
| Enter / OK | Draw the activated state; play `activated_sound_id_ref`; run the button's commands in the VM. When they finish (`GC_CTRL_IG_END`), revalidate PSR10 and redraw. | `:1616-1624, 2052-2055, 1776-1795` |
| auto_action button | Activated as soon as it becomes selected, after any single-loop animation finishes. | `:1476-1532` |
| Digit keys | Select the button whose `numeric_select_value` matches (no auto-activation unless auto_action). | `:1593-1597` |
| Mouse | Hit test on the button rectangles | `:1797-1870` |
| SetButtonPage (button cmd) | Changes page (with out-effects unless bit 30) and/or button, then ends the command list. | `:1653-1730` |
| Enable/DisableButton | Switches the visible button inside a BOG; disabling the selected button clears PSR10. | `:1732-1774` |
| Animation | Driven by `GC_CTRL_NOP` polling. Button object cycles run at `frame_interval`; effects run by `effect_duration`. | `:1872-1917` |
| Sounds | libbluray emits `BD_EVENT_SOUND_EFFECT(id)` for ids < `0xFF`; mixing the sound is up to the application. | `bluray.c:972-974` |
| Each new DS on the PID | Replaces the composition. A **looping menu clip re-triggers INIT_MENU on every loop**, returning to page 0. Use `default_selected_button_id_ref = 0xFFFF` so the user's last selection (PSR10) survives the loop. | `bluray.c:2121-2128` |
| Playlist change / stop | `GC_CTRL_RESET` drops everything | `bluray.c:2440-2444` |

**Timing:** when reading the main path, libbluray decodes IG segments as soon as they are read (`stc = -1`),
**ignoring DTS/PTS** (`bluray.c:2125`, `graphics_processor.h:73-75`). libbluray therefore cannot validate our
IG timestamps. Hardware will.

## 6. Decoder model and limits (mostly UNVERIFIED)

From PAT: the IG decoder pipeline is
**Coded Data Buffer, then Stream Graphics Processor, then Object Buffer, then Composition Buffer, then Graphics
Controller, then IG plane** (US7672570B2.txt "Coded Data Buffer 33 ...").

- The DTS of the ICS PES marks when the ICS becomes valid. composition_time_out_pts marks when it ends.
- The PTS of each ODS is when its decoding finishes.
- Exact buffer sizes and decode rates are in the licensed Part 3 spec.

Commonly quoted figures, **all UNVERIFIED** and to be confirmed against a reference disc:

| Item | Commonly quoted | Our safe target |
|---|---|---|
| IG plane | 1920x1080, 8-bit indexed, 256-colour CLUT | same |
| Decoded object buffer (IG) | 16 MiB (PG: 4 MiB) | keep the total decoded ODS area (w x h bytes) of a DS under 4 MiB |
| Coded data buffer (IG) | 1 MiB | keep the total ICS+PDS+ODS bytes of a DS under 1 MiB |
| Pages per ICS | 255 (page_id 8 bits; `0xFF` reserved) | <= 8 |
| BOGs per page | 255 | <= 32 |
| Buttons per BOG / page | 255 per BOG (8-bit count); about 255 per page | <= 32 |
| Palettes | 8 per epoch | 1-2 |
| Objects | 4096 ids | < 100 |
| Object decode rate | PG Rd = 128 Mbit/s (`PTS(ODS) = DTS(ODS) + ceil(90000 x 8 x w x h / 128e6)`) | assume 64 Mbit/s and leave margin |

### 6.1 Public sources for the decoder model (added by PoC research 2026-12-02)

The licensed Part 3 numbers are still not available. These public sources narrow them down; each is marked with
its confidence.

| Quantity | Value | Source | Confidence |
|---|---|---|---|
| TS rate / video / AC-3 | ≤ 48 / ≤ 40 Mbit/s / ≤ 640 kbit/s | BDA white paper "BD-ROM AV Application Format 2.B" (2005) pp. 16-17 | high |
| Coded data buffer (PG, and IG PID in BluFlow) | 1 MiB | cubicibo SUPer `doc/codec.md`; BluFlow `muxctx.py:244-249` | medium |
| Transport rate into it (Rx) | 16 Mbit/s | SUPer `bytestream/verifier.py`; patent US20090016705A1 example | medium |
| Object decode rate Rd | 128 or 64 Mbit/s (8 bits per pixel) | US20090016705A1; IG patent EP1641259A1 has SIZE/Rd without a number | **UNVERIFIED which** |
| Plane composition rate Rc | 256 Mbit/s (PG) | SUPer; tsMuxeR `textSubtitles.h:42-43` | medium |
| Object buffer | 4 MiB, max 64 objects (PG); 16 MB (IG, HDMV) | SUPer; blu-ray.org.uk "interactive graphics" | medium / low |
| DTS lead | PTS - 90000 < DTS (PG) | SUPer verifier; tsMuxeR `pgsStreamReader.cpp:327-365` | medium for PG, **UNVERIFIED for IG** |
| IG ordering | DTS(ICS) ≤ DTS(first ODS); PTS(ODS) = DTS(ODS) + 90000·size/Rd; PTS(ICS) ≥ last ODS PTS + plane clear + first-page write time; PDS/END DTS = PTS | EP1641259A1 | medium (the patent text is garbled in places) |
| PMT entry for PG/IG | no ES descriptor; language only in the CLPI | tsMuxeR `tsPacket.cpp:469`, `abstractStreamReader.h:61`; ffmpeg `mpegtsenc.c:740-801` | high for these muxers, UNVERIFIED for commercial discs |

What `BluRayMakerPro9000.Authoring` applies: Rd 64 Mbit/s (the slow end) and a plane term of 64 Mbit/s, which is
longer than the patent formula needs. The encoder rejects a display set over 1 MiB coded, over 4 MiB of decoded
objects, or needing more than one second of decode lead. The muxer paces IG at 16 Mbit/s and audio at 2 Mbit/s.
PoC values: main menu 48 KB coded, 0.32 s lead; chapter menu 172 KB coded, 1.6 MB decoded, 0.45 s lead.
The way to close the remaining gap is to measure a commercial disc's menu clip: its ODS DTS/PTS spacing reveals
the real Rd, and its PMT shows the IG entry.

## 7. PES and TS carriage (LB `m2ts_demux.c:131-291`; TSM `tsMuxer.cpp`, `tsPacket.cpp:375-489`)

- **PID** `0x1400` (range `0x1400`-`0x141F`), **PMT stream_type `0x91`**, PES **stream_id `0xBD`**.
- **One segment per PES packet:**
  - PES header: `00 00 01 BD`, then PES_packet_length (**must be exact and non-zero**: libbluray emits the PES
    only when the received length equals it), then `84` (marker `10` + data_alignment_indicator; correction
    2026-12-04: `81` would set original_or_copy, not data alignment, see open-source-ig-tools.md), then `C0`
    (PTS+DTS), then `0A`, then the 5-byte PTS and the 5-byte DTS. Where PTS = DTS (PDS, END) our writer sends only
    the PTS (`80`, `05`), which strict decoders prefer.
  - The **entire PES header must fit in the first TS packet** (`m2ts_demux.c:146-185`).
- **TS packets:**
  - `payload_unit_start_indicator = 1` on the first packet of each PES.
  - The continuity counter increments per PID.
  - The final packet must be padded with an **adaptation-field stuffing**, not payload stuffing. libbluray
    counts every payload byte (`:277`), so stray bytes break the length match.
- **Timestamps** (rules from PG practice; IG specifics UNVERIFIED):
  - PTS >= DTS for every segment.
  - ICS: DTS = the start of the DS. PTS = the time the menu should appear. It must be no earlier than the
    largest ODS PTS plus the plane composition time.
  - PDS: PTS = DTS.
  - ODS: PTS = DTS + decode time.
  - END: PTS = DTS = the last ODS PTS (tsMuxer PGS pattern, `pgsStreamReader.cpp:331-363`).
  - The whole DS must be delivered (by ATS) before its DTS, and after the first PCR of the clip.

**Menu clip m2ts recipe** (we must mux this ourselves; tsMuxer cannot carry IG, `tsPacket.cpp:2236`):

1. Video: H.264 `0x1B`, PID `0x1011`, 1920x1080, matching the ICS frame_rate. Short (e.g. 10-30 s) loopable
   GOPs, starting with an IDR.
2. Audio: LPCM `0x80` stereo 48 kHz 16-bit (PID `0x1100`, HDMV LPCM PES header) or AC-3 `0x81`. A silent
   track is acceptable.
3. IG: PID `0x1400`, a single DS (ICS(Epoch Start), PDS, ODS..., END), multiplexed at the very start of the
   clip with DTS just after the first PCR.
4. The PAT/PMT/SIT/PCR, 192-byte source packets, 30-bit ATS, and 6144-byte alignment from
   [bdmv-file-formats.md §6](bdmv-file-formats.md).
5. CLPI: ProgramInfo lists all three streams (IG StreamCodingInfo `0x91` + language), and the EP_map is built
   on the video PID.
6. MPLS: one PlayItem; STN lists video, audio and **IG #1** (stream_type 1, PID `0x1400`). Optionally set UO
   mask bits for chapter skip / time search.
7. Looping:
   - The menu movie object does `PlayPL menu` then `GoTo 0` ([hdmv-navigation.md §5.1](hdmv-navigation.md)).
   - For a static menu, use one PlayItem with `still_mode = 2` (infinite) instead, so playback holds on the
     last frame with the IG still active.
   - libbluray ignores PlayList playback_type for looping.

## 7.1 Fallback if our own muxer stalls

Mux video and audio with tsMuxer. Then post-process: insert IG TS packets (replacing null/stuffing
packets), patch the PMT (add `0x91`), rebuild the CLPI ProgramInfo, and write the MPLS ourselves. This is
**more** fragile (ATS and buffer scheduling) than writing a small dedicated muxer for short menu clips.

## 8. Validation checklist for our IG writer (things libbluray hard-fails on)

1. Every PES payload is exactly one segment, and PES_packet_length is exact.
2. ICS first in the DS, END last. PDS/ODS sit between them.
3. ICS: first and last flags both set (or properly fragmented); interactive_composition_length equals the
   remaining bytes exactly; byte-aligned.
4. ODS: object_data_length = 4 + RLE bytes exactly; RLE pixel count = w x h exactly; every line ends with
   `00 00`.
5. Page 0 exists. `palette_id_ref` points to a delivered PDS. Every object id referenced by a button exists,
   or is `0xFFFF`.
6. Neighbor ids are valid button ids on the same page (or the button itself).
7. The STN IG entry is #1, with PID matching the PMT and CLPI.
8. Button commands do not use PlayPL (libbluray rejects it; see [hdmv-navigation.md](hdmv-navigation.md)).

## 9. Risk notes

- **No open reference encoder for IG** exists. Only decoders (libbluray) and patents. Plan to validate with:
  - libbluray (e.g. a `bd_info`/`hdmv_test` build in WSL, or VLC + libbluray menus), which is lenient on
    timing;
  - **plus at least one hardware player** or a strict software player (PowerDVD, UNVERIFIED availability),
    which checks the decoder model;
  - plus a self-written parser round-trip.
- A strict decoder will check timing, buffer limits, and the Part 3 constraints that libbluray ignores.
  Inspecting a commercial disc's IG stream (any owned BD with an HDMV menu) as a reference is highly
  recommended, to copy real PTS/DTS spacing and field conventions (e.g. what `composition_time_out_pts=0`
  means). Not done in this research pass.

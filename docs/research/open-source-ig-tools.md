# Open-source and source-available tools for HDMV Interactive Graphics (IG)

Research date: 2026-12-04. Scope: software that encodes IG segments, muxes IG into BDAV m2ts, writes CLPI/MPLS IG
entries, or decodes and validates IG. It adds to [interactive-graphics.md](interactive-graphics.md) (byte layout,
libbluray behaviour, decoder-model figures), [bdmv-file-formats.md](bdmv-file-formats.md) and
[in-film-menu-player-compatibility.md](in-film-menu-player-compatibility.md). Facts already recorded there are not
repeated (for example: tsMuxeR never writes IG; libbluray ignores IG DTS/PTS; libbluray re-inits the menu on every
complete display set).

Source code was read from fresh clones and downloads in the session scratchpad
(`...\scratchpad\oss-ig\`). Nothing was installed or run. "UNVERIFIED" marks claims not confirmed in source.

## Summary

- **An open IG encoder does exist now: bdmvkit** (LGPL-3.0, Python, first release 2026, last push 2026-11-27). It
  writes always-on and pop-up ICS/PDS/ODS/END, and IG entries in CLPI and MPLS. It muxes IG by having **FFmpeg treat
  the stream as PGS** and then patching the PMT stream_type to 0x91. Its only check is libbluray playback, through a
  ctypes harness (`tests/bluray_sim.py`) that we can reuse. The earlier statement "no open-source IG encoder exists"
  (interactive-graphics.md §9) is now out of date.
- **bdmvkit does not model IG timing.** It sets PTS = DTS = the first picture's PTS on every segment, writes one
  Epoch Start display set and no Acquisition Points, and accepts whatever arrival times FFmpeg's muxer produces. Its
  output therefore shows that the field layout works in libbluray. It is not evidence about the decoder model or
  about repeated display sets. **No open tool injects IG into an existing m2ts while preserving its ATS.** Our
  approach has no open precedent.
- **Decoders and inspectors that can cross-check our output:** libbluray (reference decoder), igstools (Python; dumps
  IG from an m2ts to PNG and JSON), BDInfo (C#; reads IG entries in CLPI and MPLS), ScenariStream (MNU <-> Scenarist
  IES conversion) and BDedit (freeware, closed; extracts `.mnu`). Only SUPer has a T-STD-style verifier, and it covers
  PG only.
- **A hardware-player IG decoder's headers are publicly visible.** The Sonic Solutions HDMV decoder ships in Realtek
  BSP trees on GitHub. Only the headers are published, the code is proprietary, and no licence is granted. It confirms
  a 4-value `composition_state` (value 3 = **Epoch Continue**) and IG limits (4096 objects, 256 palettes). It also
  shows that the graphics controller tracks `page_version` and an ICS id per display. That suggests hardware compares
  them to recognise an unchanged repeat (UNVERIFIED: the logic is not in the headers).
- **Main risk for the in-film injector (from libbluray source):** every complete repeated display set runs
  `GC_CTRL_INIT_MENU`, which calls `_select_page(0)`. That resets the page and BOG state, clears the IG overlay and
  redraws it. The injector already uses `default_selected_button_id_ref = 0xFFFF` so PSR10 survives. Three effects
  remain: a possible redraw flicker at each interval; a reset of anything that is not page-0 state (Enable/Disable
  button, page changes); and an Acquisition Point arriving while a button's commands run. See Lessons 1-3.

## Tools

| Tool | URL | Licence | Does | Maturity | Use for us |
|---|---|---|---|---|---|
| **bdmvkit** | github.com/kajisho5/bdmvkit, PyPI `bdmvkit` 0.8.0 | LGPL-3.0-or-later | **Encodes** IG (always-on and pop-up), writes CLPI/MPLS with IG, muxes via FFmpeg + PMT patch, libbluray test harness | Young (8 releases in 2026), 3 stars, tested only on libbluray | Independent second implementation: diff ICS bytes for the same buttons; reuse `bluray_sim.py` to drive libbluray |
| **libbluray** | code.videolan.org/videolan/libbluray (copy in `library/files/libbluray`) | LGPL-2.1 | Reference **decoder** and graphics controller; ignores timing | Mature | Functional test (keys, overlays, PSR10) via `bd_user_input` / overlay callback |
| **igstools** | github.com/SAPikachu/igstools | GPL-3 / LGPL-3 files | **Decodes** IG from `.mnu` or directly from m2ts (finds stream_type 0x91 in the PMT); exports PNG per page/state and JSON | Dormant (last commit 2019); slow | Independent parse of our injected m2ts; PNG render to check palette/RLE |
| **libav IGS decoder patches** (David Girault, 2012) | patches.libav.org/patch/22445, 22446; mail-archive libav-devel msg27632 | LGPL (libav) | IGS decoder + `mnu` demuxer for avconv | **Never merged** into FFmpeg or libav | Historical only; igstools is the maintained port |
| **FFmpeg** | ffmpeg.org | LGPL/GPL | `mpegts` m2ts-mode muxer, `sup` demuxer, PGS decoder. **No IG decoder.** The demuxer's HDMV table has no 0x91 (`mpegts.c:890-903`) | Mature | `ffprobe -show_packets` on the IG PID for per-PES PTS/DTS (UNVERIFIED that the unmapped PID is exposed as a data stream); bdmvkit's mux path |
| **SUPer** (cubicibo) | github.com/cubicibo/SUPer | GPL-3 | PG **encoder** with a buffer/timing **verifier** (`SUPer/bytestream/verifier.py`) and a decoder-model write-up (`doc/codec.md`) | Active (last commit 2026-12-02) | Borrow the PG timing equations and the composition-number rule; no IG |
| **ScenariStream** (cubicibo) | github.com/cubicibo/ScenariStream | MIT | Converts MNU/IGS <-> Scenarist IES+MUI, SUP <-> PES+MUI; timestamps kept | Small, last commit 2023 | Feed our IG as `.mnu` into Scenarist-format tools, or turn a professional IES into `.mnu` for byte comparison |
| **BDInfo** | github.com/UniqProject/BDInfo (installed locally) | LGPL-2.1 | Reads CLPI/MPLS IG entries (`TSStreamClipFile.cs`, `TSPlaylistFile.cs`: `INTERACTIVE_GRAPHICS = 0x91`) and scans m2ts PIDs | Mature | Confirms that the CLPI ProgramInfo and MPLS STN IG entries parse, and that the IG PID appears in the scan with a bitrate |
| **BDSup2Sub / SubtitleEdit** | github.com/mjuhasz/BDSup2Sub; github.com/SubtitleEdit/subtitleedit | Apache-2.0 / GPL-3 | PGS encoders (RLE, PDS YCbCr) | Mature | Already used for RLE/PDS (BS in interactive-graphics.md); no IG |
| **tsMuxer** (justdan96) | github.com/justdan96/tsMuxer | Apache-2.0 | No IG. **Repository archived 2025-04-21** ("no longer under development") | Dead upstream | None for IG |
| **BDMenuSnap** | github.com/4Nest/BDMenuSnap | not checked | Rust; extracts the first complete IG display set from PID 0x1400 and exports menu pages; drives VLC/libbluray | Created 2026-11-30 | Another independent IG parser (UNVERIFIED quality) |
| **Sonic/Realtek HDMV decoder headers** | github.com/BPI-SINOVOIP/BPI-1296-Android6, path `.../InputHDMV/Players/HDMVDecoders/` | **Proprietary** (Sonic Solutions copyright), headers only | Hardware-player IG decoder structure: coded data buffer, stream graphics processor, composition buffer, graphics controller | Shipping product (2005-era code) | Read-only reference for limits and enums. **Do not copy code.** |
| BDedit | videohelp.com/software/BDedit | Freeware, closed | Edits BDMV files; saves an IG stream as `.mnu` | Old, widely used | Extract our IG as `.mnu` (or from a commercial disc) for igstools/ScenariStream |
| DVDLogic IG Editor, Blu-Disc Studio, Scenarist BD | dvd-logic.com/ig_editor etc. | Commercial | Professional IG authoring | Mature | Not OSS. Their IES output would be the gold reference if we had access. |
| blurayauthor | sourceforge.net/projects/blurayauthor | LGPL-2.0 | "Planning" status, last update 2014 | Abandoned | None |
| GStreamer, Kodi, mpv, VLC | n/a | various | Kodi/VLC/mpv use libbluray for menus; GStreamer tsdemux has no IG decoder (UNVERIFIED, not read) | n/a | Same coverage as libbluray |

No publicly downloadable sample stream with an always-on IG was found. The only realistic references are owned
commercial discs. Extract their IG with BDedit or igstools and record DTS/PTS spacing and AP practice.

## How to verify our implementation with them

All steps are read-only on our output (copies in a scratch folder). They run on Linux (or WSL), never on
source media.

1. **libbluray functional test (bdmvkit harness).** Copy `tests/bluray_sim.py` from bdmvkit (LGPL-3; keep it out of
   our shipped library, test tooling only). It loads `libbluray.so` with ctypes, plays with `bd_read_ext`, sends keys
   with `bd_user_input`, and records IG overlay events through `bd_register_overlay_proc` (`bluray_sim.py:120-311`).
   With it, play the film title with menus enabled and check:
   - an IG overlay appears near the presentation start and after a seek to each chapter;
   - OK on the Menu button runs the menu command (title/playlist event);
   - count the overlay clear/draw events per AP interval to measure the redraw caused by `GC_CTRL_INIT_MENU`;
   - selection survives an AP: press Down, wait one interval, confirm PSR10 or the selected-state overlay is unchanged.
2. **Independent IG parse with igstools.** Run `python -I -m igstools <our.m2ts>` (in a venv in a separate
   directory). It reads 192-byte packets (`ts_reader.py:16-35`), finds stream_type 0x91 in the PMT and decodes every
   display set to PNG. Then check:
   - the parse succeeds for the Epoch Start and every AP;
   - the PNGs match our button art;
   - `exportjson.py` gives a JSON dump of the ICS to diff against our own parser.
3. **Diff our ICS against bdmvkit's for the same buttons.** Build the same two buttons (same ids, positions, art,
   commands) with `bdmvkit.igs.ig_stream(...)`, which writes `"PG"`-framed segments (`igs.py:109-206`). Compare
   field by field with our ICS. Expected, deliberate differences: composition_number, state (bdmvkit always uses
   Epoch Start `0x80`, `igs.py:201`), object ids, and palette quantisation. Its ICS uses `stream_model=0`
   (multiplexed) with 10 bytes of zero time-outs and `ui_model` `0x00` for always-on and `0x40` for pop-up
   (`igs.py:198`). It also writes `default_activated_button_id_ref = 0xFFFF` and one button per BOG (`igs.py:185-196`).
4. **CLPI/MPLS cross-check with BDInfo** (installed): open the folder; the film playlist must list the IG stream with
   PID 0x1400, and the CLPI must parse. Compare our IG StreamCodingInfo with bdmvkit's (`clip.py:54-56`: coding
   0x91, 3-byte language, 1 reserved byte, 12-byte ISRC, 4 reserved bytes) and the STN entry (`playlist.py:45-47`:
   stream_entry type 1, PID, 6 bytes padding; attributes length 5 = 0x91 + language + reserved).
5. **Timing measurement.** Run `ffprobe -show_packets -select_streams <igindex>` (or our own scanner) on the injected
   clip. Then, against the SUPer formulas (`doc/codec.md` "Decoder timing"), check:
   - DTS(ICS) <= DTS(ODS);
   - PTS(ODS) - DTS(ODS) >= ceil(90000 x w x h / Rd);
   - **PTS - 90000 < DTS** for every segment;
   - the last packet arrives before the DTS.
   Treat the result as the PG model applied to IG (UNVERIFIED for IG).
6. **Scenarist round trip (optional).** Run ScenariStream to convert our IG `.mnu` (BDedit export) to IES+MUI and
   back. A bijective round trip confirms framing and timestamps. If anyone has access to Scenarist or IG Editor, an
   import of the IES is a stronger compliance check.
7. **Commercial reference (recommended, still open from §9).** On an owned disc with an always-on menu over a
   feature, use BDedit or igstools to extract the IG and record:
   - AP interval;
   - composition_number and page_version across repeats;
   - ODS PTS-DTS spacing (gives the real Rd);
   - whether DTS is coded when equal to PTS;
   - whether PDS/ODS are repeated in each AP.

## Lessons for our implementation

1. **Repeated APs re-initialise libbluray.** `bluray.c:2124-2128` runs `GC_CTRL_INIT_MENU` for every complete DS.
   That handler (`graphics_controller.c:2047-2050`) calls `_select_page(gc, 0, 0)` (`:707-738`), which:
   - writes PSR11 = 0;
   - resets page state (BOG default_valid buttons, enabled/disabled states);
   - reselects default/PSR10;
   - **clears the IG OSD** before re-rendering.

   `_decode_ics` (`graphics_processor.c:389-417`) has no duplicate check on composition_number. ADR-0004 already
   relies on 0xFFFF for PSR10. Still to test: a visible flicker at each AP in VLC/Kodi. Also, any design that uses a
   second page or Enable/DisableButton loses that state at the next AP in libbluray. Keep the in-film menu single-page,
   with all state in PSR10.
2. **Keep composition_number and page_version unchanged in identical repeats.** SUPer's checker for PG
   (`SUPer/interface.py:311-327`) allows an unchanged composition_number only when the display set is byte-identical
   apart from the state. Any change requires +1 (mod 2^16). The Sonic controller tracks `m_PageVersion` and
   `m_CompSegId` per displayed page (`IGDecoder_GraphicsController.h:51-91`). That points to hardware deciding
   "same menu, keep the user's state" from these fields (UNVERIFIED). The injector's "same composition number" choice
   fits this. Make sure the AP copy changes *only* the state bits (also `page_version`, palette/object
   `version_number`).
3. **Every AP must carry the full PDS and ODS.** Per SUPer `doc/codec.md` ("Acquisition Point"), a decoder may flush
   palettes and bitmaps when it sees an AP, so the DS must not refer to earlier data. The injector repeats the whole
   display set; keep it that way.
4. **composition_state has 4 values.** The 2-bit field includes **3 = Epoch Continue** (Sonic
   `HDMVDecoder_Types_Internal.h:96-102`). It applies across seamlessly connected PlayItems. It is not relevant while
   each film is one clip and one PlayItem; it matters if a title is ever split into seamless clips.
5. **0 means "no timeout" for both PTS time-outs in at least one hardware decoder.** Sonic stores
   `composition_time_out_pts` and `selection_time_out_pts` with the comment "0 if no timeout. (valid only if
   StreamModel is Muxed)" (`IGDecoder_GraphicsController.h:87-88`). In non-multiplexed mode it substitutes
   0x1FFFFFFFF (`HDMVDecoder_GraphicsParserUtils.h`, `g_ic__composition_time_out_pts`). This supports writing 0.
   UNVERIFIED for other vendors.
6. **IG limits from Sonic** (`HDMVDecoder_Types_Internal.h:17-42`):
   - IG objects: max 4096 (PG: 64);
   - IG palettes: 256 active (PG: 8);
   - pages: 255, with ids up to 0xFE;
   - navigation commands per button: 255;
   - page in/out effects: up to 128.

   The 8-palettes-per-epoch figure in interactive-graphics.md §6 applies to PG, not IG. Our usage is far below all of
   these limits.
7. **PTS/DTS coding.** FFmpeg writes DTS only when it differs from PTS (`mpegtsenc.c`, `if (dts != AV_NOPTS_VALUE &&
   pts != AV_NOPTS_VALUE && dts != pts)`). SUPer shifts DTS by one tick so segments never have PTS == DTS, which it
   calls forbidden by H.222.0 (`doc/codec.md` "Lastly"; UNVERIFIED reading of the standard). Our PDS/END segments are
   written with PTS = DTS and flags `C0`. libbluray accepts this. A strict decoder might not (low risk, but cheap to
   avoid: code PTS only, flags `0x80`, when DTS == PTS).
8. **PES flag byte: a documentation error.** interactive-graphics.md §7 says `81` = "marker + data_alignment_indicator".
   In ISO 13818-1, 0x81 sets *original_or_copy*; data_alignment_indicator is 0x04, so the byte would be 0x84. Our
   `PesPacketBuilder` uses 0x84 (`FlagsAligned`), which agrees with FFmpeg for subtitle/data PES (`mpegtsenc.c`,
   `val |= 0x04`). The code is right; the doc sentence should be corrected.
9. **Players start reading at the PlayItem IN_time.** The bdmvkit note (`encode.py:259-266`) says segments before the
   first picture fall before the PlayItem start and players leave them out, so bdmvkit times IG at the first picture.
   For us, the Epoch Start must sit in the 6144-byte aligned unit that contains the IN_time EP SPN, or after it.
   libbluray starts reading at the aligned unit containing that SPN (UNVERIFIED for hardware, which may start exactly
   at the SPN). Check that the injected Epoch Start's first packet is not before `floor(EP[0].SPN/32)*32` after the
   SPN shift. Chapter APs placed right after the chapter's EP SPN are correct.
10. **The FFmpeg mux route is a fallback, not a model.** bdmvkit's `add_ig_stream` (`encode.py:259-301`) remuxes the
    whole clip with `-copyts -c copy -f mpegts -mpegts_m2ts_mode 1`. That regenerates every ATS and PCR. It is known
    not to guarantee BD T-STD compliance (FFmpeg trac #7842). Our insert-into-gaps design that keeps tsMuxeR's ATS
    is the more conservative choice.
11. **Decoder rates.** SUPer now states Rd = 16e6 pixels/s and Rc = 32e6 pixels/s (8 bpp, so 128 / 256 Mbit/s) and
    a 1 MiB coded buffer for PG (`doc/codec.md`). Our Conservative model (64 Mbit/s) stays on the safe side.

## Sources

Read in source (scratchpad clones/downloads, 2026-12-04):

- bdmvkit 0.8.0 sdist from PyPI and git clone of github.com/kajisho5/bdmvkit: `bdmvkit/igs.py`, `encode.py`,
  `clip.py`, `playlist.py`, `m2ts.py`, `formats.py`, `tests/bluray_sim.py`, `pyproject.toml` (licence).
- libbluray 1.5.2 (`library/files/libbluray`): `bluray.c:2110-2135, 2407-2444`; `decoders/graphics_processor.c:290-417,
  495-532`; `decoders/graphics_controller.c:700-745, 858-900, 2040-2060`.
- FFmpeg master: `libavformat/mpegts.c:890-903`, `mpegtsenc.c` (PES header writer, m2ts PID allocation),
  `supdec.c:38-70`.
- SAPikachu/igstools (README, `ts_reader.py`, `parser.py`).
- cubicibo/SUPer (`doc/codec.md`, `SUPer/interface.py:305-343`), cubicibo/ScenariStream (README, `__init__.py`).
- Sonic/Realtek headers in BPI-SINOVOIP/BPI-1296-Android6 at commit 1ba45ab: `HDMVDecoder_Types_Internal.h`,
  `HDMVDecoder_GraphicsParserUtils.h`, `IGDecoder_GraphicsController.h` (proprietary; read only).
- UniqProject/BDInfo via GitHub code search: `BDInfo/BDROM/TSStream.cs`, `TSStreamClipFile.cs`, `TSPlaylistFile.cs`.

Web pages:

- https://pypi.org/project/bdmvkit/ ; https://github.com/kajisho5/bdmvkit
- https://github.com/SAPikachu/igstools ; https://github.com/cubicibo/ScenariStream ; https://github.com/cubicibo/SUPer
- https://mail-archive.com/libav-devel@libav.org/msg27632.html ;
  https://lists.cinelerra-gg.org/pipermail/cin/2021-December/004355.html (libav IGS patches, not merged)
- https://github.com/justdan96/tsMuxer (archived 2025-04-21)
- https://mailman.videolan.org/pipermail/libbluray-devel/2021-December/003245.html (no tool for IG encoding, 2021)
- https://lists.ffmpeg.org/pipermail/ffmpeg-trac/2019-November/051604.html (FFmpeg M2TS muxer not BD-valid)
- https://github.com/4Nest/BDMenuSnap ; https://github.com/caoccao/BDMaster ; https://sourceforge.net/projects/blurayauthor/
- https://www.videohelp.com/software/BDedit ; https://dvd-logic.com/ig_editor

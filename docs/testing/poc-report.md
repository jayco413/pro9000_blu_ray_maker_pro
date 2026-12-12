# P-04 proof-of-concept disc: validation report

Date: 2026-12-02. Scope: backlog P-01..P-04 (BluRayMakerPro9000.Authoring writers, IG encoder, menu-clip muxer,
navigation compiler) exercised end to end on a synthetic disc. **Everything below is software verification.
No hardware player has seen this disc; nothing was burned.**

## 1. What was built

Paths are relative to a scratch folder `<work>` outside the repository (for example under `Workspace:MediaRoot`).

| Item | Location |
|---|---|
| Synthetic media (titles, menu video/music, button art) | `<work>\poc\media` (from `tests/integration-poc/make-test-media.sh`) |
| BDMV folder (BDMV + BACKUP + CERTIFICATE) | `<work>\poc\disc` (from `tests/integration-poc/PocBuilder`) |
| UDF 2.50 image | `<work>\poc\poc.iso` (98,828,288 bytes; from `make-udf-iso.ps1`, now `scripts/disc/make-udf-iso.ps1`) |
| Logs, IG-plane snapshots, VLC logs | `<work>\poc\*.log`, `snapshots\`, `vlc\` |

Disc structure:

- **FirstPlay** (object 0) initialises GPRs r0..r4 and jumps to title 0. **TopMenu** (object 1) dispatches: on the Top
  Menu key it shows the main menu, and after a title ends it returns to the menu (r2) and button (r3) the title was
  started from.
- **Main menu** `00010.mpls`: 15.015 s motion loop (1080i29.97 H.264 with no B-frames, AC-3 music) and IG with 4
  buttons (Play Title 1, Play Title 2, Chapters, Play All).
- **Chapter menu** `00011.mpls`: 2 s clip with still mode infinite and 2 IG pages (4 chapters + Next/Previous +
  Main menu each).
- **Titles** `00001/00002.mpls`: 40 s tsMuxeR clips (BD x264 1080i, AC-3 192k, burnt-in title/timecode, tone) with
  4 chapters each. The CLPIs were re-written by our `ClipInfoWriter` and the MPLS files by our `MplsWriter`.
- **sound.bdmv**: 50 ms mono select tick (sound 0) and 140 ms stereo confirm (sound 1), on every button.
- Button graphics: 15 buttons × 3 states, quantised to one 255-colour palette (BT.709 limited) with mean
  premultiplied RGB error 0.12/255 (worst object 0.29).

Builder output (`build-report.txt`): CLPI rewrite byte-identical to tsMuxeR (both titles); our title MPLS
byte-identical to tsMuxeR's apart from the clip name; main menu m2ts 53,472 packets, IG display set 48,209 bytes,
preroll 445.9 ms; chapter menu 1,600 packets, IG 172,413 bytes, preroll 640.2 ms; minimum decode margin 96.8 ms
under our assumed (UNVERIFIED) IG decoder model.

## 2. Reproduce

```bash
bash tests/integration-poc/make-test-media.sh                       # Git Bash; ffmpeg 9.1, tsMuxeR from tools/bin
dotnet run -c Release --project tests/integration-poc/PocBuilder -- <work>/poc/media <work>/poc
pwsh -File scripts/disc/make-udf-iso.ps1 -Source <work>\poc\disc -Destination <work>\poc\poc.iso -VolumeName BDMAKER_POC
MSYS_NO_PATHCONV=1 wsl -d Ubuntu -u root -- bash /mnt/c/.../scripts/disc/validate-libbluray.sh <disc dir or iso>
MSYS_NO_PATHCONV=1 wsl -d Ubuntu -u root -- bash /mnt/c/.../tests/integration-poc/nav-test/build-and-run.sh <disc dir or iso> <snapshot dir>
MSYS_NO_PATHCONV=1 wsl -d Ubuntu -u root -- bash /mnt/c/.../scripts/disc/verify-iso.sh <iso> <disc dir>
```

Tool versions: .NET SDK 10.0.404; libbluray 1.5.2 (built in WSL, `/opt/libbluray`); ffmpeg/ffprobe 9.1
(gyan full build); udftools 2.3; VLC 3.0.24 (Windows); WSL kernel 6.6.123.2.

## 3. Results

### 3.1 Unit tests: `dotnet test src/BluRayMakerPro9000.Authoring.Tests`

`Passed! - Failed: 0, Passed: 88, Skipped: 0, Total: 88`. Build: 0 warnings, 0 errors (TreatWarningsAsErrors).
The byte-exact fixtures cover:

- tsMuxeR's index.bdmv, MovieObject.bdmv and MPLS reproduced byte for byte; CLPI round trip identical.
- The 151-byte ICS example in interactive-graphics.md §3.5.
- HDMV command encodings (37 cases).
- PAT/PMT/SIT and PCR packets identical to tsMuxeR.
- sound.bdmv layout.

Behavioural tests cover:

- RLE round trip through a port of libbluray's decoder; ODS/ICS fragmentation joined the way
  graphics_processor.c joins it.
- Muxer output: 6144 alignment, PSI first, IG PES reassembled by a port of m2ts_demux equal the encoder's
  segments, EP map at IDR PES, PCR ≤100 ms with ATS == PCR, deterministic output.
- Navigation compiler invariants and palette quantiser.

### 3.2 libbluray tools (folder `validate-folder.log`, ISO `validate-iso.log`)

| Command | Folder | ISO |
|---|---|---|
| `index_dump <disc>` | exit 0. FirstPlay → HDMV object 0 (Interactive), TopMenu → 1, titles 1/2 → objects 4/5 (Movie, Accessible) | n/a (file tools take a folder) |
| `mobj_dump -d MovieObject.bdmv` | exit 0. 6 objects disassemble as compiled (move/eq/goto/JUMP_TITLE/JUMP_OBJECT/PLAY_PL/PLAY_PL_MK/SET_BUTTON_PAGE r3) | n/a |
| `mpls_dump -v -c -i -l` ×4 | exit 0. Titles 0:40 with 4 Entry marks at 27000000/27450450/27900900/28351350; menus list H.264 1080i 29.97, AC-3 stereo eng and IG `0x91` PID 1400 eng | n/a |
| `clpi_dump -v -s -p -c -i` ×4 | exit 0. 1 ATC/STC, PCR PID 1001, PMT 256; IG coding info; EP coarse/fine consistent (e.g. 00011: 2 entries, SPN 968/1169) | n/a |
| `sound_dump <disc>` | exit 0. Sound 0: 16 bit 48 kHz 1 ch 2400 frames (50 ms); sound 1: 2 ch 6720 frames (140 ms) | n/a |
| `bd_info` | exit 0. BluRay detected yes, First Play yes, Top menu yes, HDMV titles 2, BD-J 0, AACS/BD+ no | same, plus `Volume Identifier: <volume label>` |
| `bd_list_titles -a` | exit 0. 4 playlists: 00001/00002 0:40, 4 chapters, V1 A1; 00010 0:15 and 00011 0:02 with IG:1 | identical |

`hdmv_test <disc>` (`hdmv-test.log`, timeout 20 s, exit 0): runs the FirstPlay object, then title 0, then
`PLAYLIST 00010.mpls` with IG_STREAM 1 and AUDIO_STREAM 1. It plays the playlist three times (the menu object's
loop) and ends with `OVERLAY CLOSE`. hdmv_test cannot press keys, so button behaviour is covered by 3.3.

### 3.3 Navigation walk-through: `tests/integration-poc/nav-test/bd_nav_test.c`

This is our own libbluray client. It reads with `bd_read_ext`, presses keys with `bd_user_input`,
`bd_mouse_select` and `bd_menu_call`, and checks events. It also renders the IG plane from libbluray's own
overlay callbacks (decoded RLE + palette) into `snapshots\folder|iso\*.png`. PSR10 is not readable through the
public API, so selection is checked by behaviour: pressing ENTER without moving must start the expected title.

**Folder: 49 passed, 0 failed. ISO (opened through libbluray's own UDF reader): 49 passed, 0 failed.**
Verified behaviours:

1. FirstPlay reaches the main menu as title 0. DOWN/UP raise sound effect 0 and ENTER raises sound effect 1.
2. Button 1 plays title 1 to the end, then returns to the main menu with button 1 still selected. The same holds
   for button 2 / title 2.
3. Menu Call (Top Menu key) during title 1 returns to the main menu.
4. The selection survives the 15 s motion-menu loop: the playlist restarted twice and ENTER then opened the
   Chapters menu.
5. Chapter menu chapter 3 starts title 1 at chapter 3, and the return keeps that button selected.
6. Next page shows page 1 with Title 2 Chapter 1 preselected. Chapter 4 of title 2 starts at chapter 4. The return
   lands on page 0 with "Title 2 Chapters >" selected, and ENTER reopens page 1 (see finding F1).
7. "Main menu" on the chapter menu returns with Chapters preselected.
8. Play All plays title 1, then title 2, then returns with Play All selected.

The snapshots were reviewed visually: buttons render with the correct normal/selected states and positions.

### 3.4 UDF 2.50 image

- `make-udf-iso.ps1` built a UDF-only image with IMAPI2FS (BD-ROM defaults, `UDFRevision 0x250`, 48,256 blocks of
  2048 bytes).
- `udfinfo` (`verify-iso.log`): `udfrev=2.50`, `udfwriterev=2.50`, `accesstype=readonly`, label `<volume label>`,
  anchors at 256/47999/48255.
- Loop mount in WSL (`mount -o loop,ro -t udf`): exit 0. The sha256 of every file matches the folder:
  25 files in image, 25 in folder, `IDENTICAL`. Unmount exit 0.
- Windows `Mount-DiskImage`: drive I:, FileSystem `UDF`, label `<volume label>`, DriveType CD-ROM. The full tree
  was listed (BDMV, BACKUP, CERTIFICATE, all 25 files with correct sizes). VLC was opened on it for the user to
  view; the user confirmed and asked for the unmount. `Dismount-DiskImage` then returned `Attached: False` and
  `I:\` no longer exists.
- **Why not mkudffs:** udftools 2.3 only allows `--udfrev=2.50` with write-once media types (`bdr`). The WSL
  kernel mounts that image read-only ("source write-protected"; touch fails), so "format, loop-mount rw, copy"
  cannot fill a 2.50 image. With `--media-type=hd` mkudffs refuses revisions above 2.01.

### 3.5 ffprobe / ffmpeg (`ffprobe.log`)

| Clip | Streams | Full decode of video + AC-3 |
|---|---|---|
| 00001 / 00002 (tsMuxeR) | h264 High L4.1 1920×1080 30000/1001; ac3 48 kHz 2 ch 192k; 40.03 s | exit 0, no errors |
| 00010 (ours) | same video/audio + PID 0x1400 codec_tag `0x0091`; 15.04 s | exit 0, no errors |
| 00011 (ours) | same; 2.02 s | exit 0, no errors |

ffprobe calls PID 0x1400 "mp3": ffmpeg has no IG mapping for stream_type 0x91, content-probes the PES and guesses
mp3. The codec tag shows that our PMT correctly declares 0x91. Decoding with `-map 0` therefore fails on that
pseudo-mp3 stream (exit 69). This is ffmpeg behaviour, not a stream defect.

### 3.6 VLC 3.0.24 (Windows, libbluray plugin; `vlc\vlc-folder.log`, `vlc\vlc-iso.log`)

Headless run (`-I dummy --vout=dummy --aout=dummy`, killed after 60 s) on the folder and the ISO. Both logs show:

- `libbluray: First play: 1, Top menu: 1`, `HDMV Titles: 2, BD-J Titles: 0`.
- HDMV registration applied to PIDs 4352 (type 0x81) and 5120 (type 0x91).
- `Adding ES 4113`/`4352` and `Initializing overlay`.

There are no libbluray navigation errors. Errors in the logs come from the dummy outputs: no audio device, and
YUVA→DX11 blending of the menu overlay unavailable with the dummy vout. No headless screenshots were captured.
The "discontinuity indicator" warnings are not from our streams: a scan of all four m2ts found 0 packets with
discontinuity_indicator set, so VLC injects them on clip changes. The interactive VLC session in 3.4 was shown
to the user; I did not observe its rendering myself.

## 4. Findings

- **F1. Page reset on menu entry.** libbluray reopens a menu on page 0 every time an IG display set is decoded
  (`GC_CTRL_INIT_MENU`, `bluray.c:2125-2128`). A PSR11 written by a movie object is therefore lost.
  `NavigationCompiler` now remembers, for buttons on page N > 0, the page-0 button that opens page N (unit test
  added; walk-through step 6). hdmv-navigation.md §2 was corrected ("Corrected by PoC 2026-12-02").
- **F2. Selection persistence works.** `default_selected_button_id_ref = 0xFFFF` plus `SetButtonPage(r3)` in the
  menu object keeps the selection across title returns and motion-menu loops in libbluray.
- **F3. tsMuxeR compatibility.** Our CLPI/MPLS writers reproduce tsMuxeR's bytes. tsMuxeR clips and our muxed menu
  clips coexist on one disc (same PIDs, 600 s timeline origin, PCR PID 0x1001).
- **F4. UDF route.** mkudffs/loop-mount cannot produce UDF 2.50 in this environment; IMAPI2FS can.
- No other discrepancy between the research docs and libbluray was found.

## 5. Not verified / risks

- **Any hardware player, PS3/PS4/PS5, Xbox, or PC software other than libbluray/VLC.** Hardware behaviour is
  unknown.
- The T-STD / IG decoder buffer model: the 16 Mbit/s IG and 2 Mbit/s audio pacing and the 64 Mbit/s decoder
  assumption are UNVERIFIED stand-ins. A strict player could reject or stutter on the menu clips.
- No ES descriptor is written for the IG stream in the PMT; whether authored discs carry one is UNVERIFIED.
- Button sounds: libbluray raises the sound events, but no audio of them was heard.
- The chapter-menu still (infinite still mode) and the motion-menu loop seam were not inspected on screen.
- Whether the UDF 2.50 image from IMAPI2FS meets BD-ROM physical-format expectations (for example the metadata
  partition) was not checked against the BD-ROM spec. Windows, Linux and libbluray all read it.
- Commercial validators (for example a BD verifier) were not available.

## 6. Requirement for the production menus (user direction, 2026-12-02)

The PoC menus use synthetic placeholder art (gradient background, plain buttons) only to prove the toolchain.
The real disc menus must look good and be well designed, built from images and video taken from the film itself
(motion backgrounds cut from the feature, stills for chapter thumbnails, film-derived typography and colour).

What the PoC shows the pipeline already supports for that:
- any full-HD motion background (H.264 from any source clip) with music, looping without losing the selection;
- arbitrary RGBA button art per state (normal/selected/activated), so chapter thumbnails or film stills can be buttons;
- palette quantisation: 255 colours shared by the whole menu, measured mean error 0.12/255 on flat art.

Still to do (not covered by P-01..P-04):
- design pass and art direction for the menus;
- extracting frames and clips from the read-only film sources into the working area;
- checking the 255-colour palette on photographic thumbnails (photos will band more than flat art; consider one
  palette per page or keeping photographic content in the video layer and only text and frames in IG).

## 7. Risk mitigation research (2026-12-02)

Two research passes (web and open-source code) plus local checks. Sources are listed in
interactive-graphics.md §6.1 and hdmv-navigation.md. Review files are in `<work>\poc\review`.

| Risk | What was done | Status |
|---|---|---|
| Decoder buffer and pacing values were guesses | Compared with public sources: tsMuxeR and SUPer (PG model), BluFlow, and patents US20090016705A1 and EP1641259A1. Our values sit at or inside the conservative end: IG Rx 16 Mbit/s, audio 2 Mbit/s, Rd 64 Mbit/s, plane term about twice what the patent formula needs, and segment ordering as the patent describes. Added encoder guards (coded display set ≤ 1 MiB, decoded objects ≤ 4 MiB, decode lead ≤ 1 s) and 2 tests (90/90 pass). The PoC disc rebuilt byte-identical. | **Reduced.** The real Rd is still UNVERIFIED. Close it by measuring a commercial disc's menu clip. |
| No IG descriptor in the stream table (PMT) | tsMuxeR (PG) and ffmpeg (m2ts) also write no ES descriptor for PG/IG, and keep language in the CLPI only. Program descriptors (HDMV + 0x88) and AC-3 descriptors and PES (0xFD/0x71) match both. | **Consistent with reference muxers.** Commercial-disc confirmation is still UNVERIFIED. |
| IMAPI2 ISO vs the BD-ROM file system | Parsed the partition maps (`tests/integration-poc/udf_partition_maps.py`). IMAPI writes UDF 2.50 with a Type 2 Metadata Partition plus a mirror (duplicate flag set, allocation unit 32, alignment 32), and a read-only partition starting at sector 288. That is the same layout as tsMuxeR's own ISO writer (reference ISO built and parsed). Every .m2ts is one contiguous extent. No ISO 9660 bridge. | **Matches the most widely played homemade-BD writer.** Not checked against the licensed spec. |
| Button sounds never listened to | Extracted to `review\sound0.wav` (50 ms mono tick, peak -12.1 dBFS) and `review\sound1.wav` (140 ms stereo confirm, peak -10.5 dBFS). Research: players mute them when "BD Audio Mix" is off or the output is bitstream/direct (Sony support note). | **Ready for listening.** Menus must not depend on them. |
| Loop seam and still not seen | Composites of the decoded video with libbluray's own rendered IG plane: `composite-main-menu.png`, `composite-chapter-still-page0/1.png`. The still renders correctly. Loop: the last and first frames differ (PSNR 21.9 dB, visible jump in `seam-last-vs-first.png`). Audio runs 25 ms past the video (15.040 vs 15.015 s); the levels are low at both ends. A 3x loop preview is in `main-menu-loop-preview.mp4`. On a player, every loop is a non-seamless playlist restart, so expect a short pause there as well. | **Problem confirmed** for the placeholder loop. For production loops: make the last frame match the first (crossfade the tail into the head), fade audio 0.25 s at both ends, trim audio to the video length, and prefer longer loops (60 s or more) so the restart pause is rare. |
| Hardware behaviour unknown | Known homemade-disc failure causes are already handled: UDF 2.50 (not 2.01), only BDMV and CERTIFICATE at the root, BACKUP present, index version 0200, 1080i29.97 legal for HDMV. | **Still open: needs real players.** Plan: burn to BD-RE at low speed and test a PS3 (strict), a PS4/PS5, an Xbox, and a cheap and a UHD standalone player, then confirm on the final BD-R brand. PowerDVD (trial) and Kodi/mpv are extra software players. Playing an ISO from USB on consoles is not a substitute. Needs user authorization to burn. |

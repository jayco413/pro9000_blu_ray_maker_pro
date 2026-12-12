# Video encoding for BD-25 (BDMV, BD-ROM Part 3 v2.x, HD only, no UHD)

Status: research, 2026-12-02. Applies to features, SD extras and menu background clips. Section 6 works through four
example sources of a typical catalogue collection (an NTSC DV feature, a progressive SD rip, a 720p web master and a
4K restoration master); file names are placeholders.

Labels used:
- **MANDATORY (spec)**: stated in a BDA white paper or enforced by a hard limit such as H.264 Level 4.1.
- **REQUIRED (tool)**: the x264 or tsMuxer source code enforces or assumes it. Lines are quoted from the local clones in `library/files/`.
- **RECOMMENDED**: established practice. Forum-grade sources are marked as such.
- **UNVERIFIED**: not confirmed against a primary source. Test it before relying on it.

The full BD-ROM Part 3 specification is licensed, so we do not have it. The primary-level sources are the BDA white papers "BD-ROM AV Application Format v2.4/2.5" and "BD-RE Part 3 v3.0", reached through the Wayback Machine (see `references.md`), plus the x264 and tsMuxer source code.

---

## 1. Allowed codecs (MANDATORY, BDA white paper 2011 §3.3.1)

| Codec | Profiles/levels allowed for primary video |
|---|---|
| MPEG-2 | MP@HL, MP@ML |
| **MPEG-4 AVC (H.264)** | **HP@4.1/4.0**, MP@4.1/4.0/3.2/3.1/3.0 |
| SMPTE VC-1 | AP@L3, AP@L2 |

- Every BD player must decode all three. We use **H.264 High@4.1, 8-bit 4:2:0**. High 10, 4:2:2 and HEVC are not allowed on a non-UHD BD.
- Maximum video bitrate is **40 Mb/s**. Maximum TS multiplex rate is **48 Mb/s** (white paper §3.1). tsMuxer hard-codes `MAX_MAIN_MUXER_RATE = 48000000` (`tsMuxer/iso_writer.h`).

## 2. Primary video formats (MANDATORY, BDA white paper 2011, Figure 3-3)

| Resolution | Allowed rates | DAR |
|---|---|---|
| 1920x1080 | 59.94i, 50i, 24p, 23.976p | 16:9 |
| 1440x1080 | 59.94i, 50i, 24p, 23.976p | 16:9 (anamorphic) |
| 1280x720 | 59.94p, 50p, 24p, 23.976p | 16:9 |
| 720x480 | **59.94i only** | 4:3 or 16:9 |
| 720x576 | 50i only | 4:3 or 16:9 |

Consequences for typical sources:
- **29.97p and 25p are not legal at any resolution.** 1080p59.94/50 are also not legal on v2 BD.
- **480p is not a legal primary format.** The white paper lists 720x480 24p/23.976p only for *secondary* (PiP) video. x264bluray.com gives no 480p29.97 primary recipe either; 480p29.97 appears only under "Secondary Stream".
- Progressive 29.97 content is therefore carried in one of two ways (both RECOMMENDED; x264bluray.com, which was Criterion- and GDMX-verified, is forum-grade but widely used):
  - **Fake-interlaced:** progressive frames coded as frame pictures, with `frame_mbs_only_flag = 0` and `pic_struct` SEI, so the stream signals 480i59.94 or 1080i59.94. Use `x264 --fake-interlaced --pic-struct`.
  - **Soft frame doubling:** for 1280x720, 29.97p becomes 720p59.94 with `pic_struct = 7` (frame doubling). Use `x264 --pulldown double`. x264 sets timebase = `fps_den / (fps_num*2)`, so the VUI says 59.94 (`x264.c` lines 1949-1958). tsMuxer reads the VUI rate (59.94), maps it to `video_format 5` (720p) and `frame_rate_index 7` (59.94), and advances the DTS by 2 frame periods for `pic_struct 7` (`tsPacket.cpp:2469`, `h264StreamReader.cpp:1189-1196`). **Do not pass `fps=29.97` to tsMuxer for such a stream.** Leave fps on auto, or give `fps=59.94`.
- **`--pulldown` exists only in the x264 CLI** (`x264.c`), not in libx264. ffmpeg `-c:v libx264` cannot produce it. Use the **x264 CLI fed by an ffmpeg y4m pipe** for every title, for consistency.
- tsMuxer derives the CLPI `video_format` from the SPS. `frame_mbs_only_flag = 0` means interlaced, so a fake-interlaced stream becomes 480i or 1080i (`H264StreamReader::getInterlaced`, `blurayStreamParams`).
- **Field order:** x264bluray.com's 480i recipe "assumes bottom field first" and uses `--bff`, so **BFF H.264 480i is acceptable** (forum-grade; Criterion-verified site). 1080i recipes are TFF. Keep native BFF for NTSC DV; do not re-field.

## 3. Hard encoder constraints

| Item | Value | Basis |
|---|---|---|
| Profile/level | High@4.1 (`--level 4.1`) | MANDATORY. Level 4.1: MaxBR 62.5 Mb/s (High), MaxDpbMbs 32768 |
| Video bitrate peak | ≤ 40 Mb/s → `--vbv-maxrate 40000` | MANDATORY (white paper) |
| VBV buffer | `--vbv-bufsize 30000` | RECOMMENDED. x264bluray.com uses it everywhere. Doom9 (sneaker_ger, 2010) says the buffer must be ≤ 1 s and bufsize ≤ maxrate (forum-grade) |
| HRD | `--nal-hrd vbr` (needs VBV) | REQUIRED (tool): `--bluray-compat` raises nal_hrd to at least VBR (`encoder.c:1045`) |
| AUD | always on | REQUIRED (tool): bluray-compat forces `b_aud = 1`. tsMuxer relies on AUDs (Doom9 shon3i, forum-grade) |
| B-frames | ≤ 3, `--b-pyramid strict` | bluray-compat clamps both. B-frames may reference only within the mini-GOP (`encoder.c:2369`) |
| Weighted P | ≤ 1 (`--weightp 1`) | bluray-compat clamps it ("broken players that don't handle dupes") |
| Reference frames | **1080: ≤ 4**; 720p: ≤ 6; 480i: ≤ 6 | Level 4.1 DPB: 32768 / 8160 MBs = 4 at 1080. bluray-compat clamps ref/DPB to 6 everywhere. x264 only *warns* on level violations, so set `--ref` explicitly |
| Slices | `--slices 4` | x264bluray uses 4 for every primary stream. A BD requirement for 1080 L4.1 per Doom9/Avidemux forum (UNVERIFIED wording). Harmless for SD/720, so always use 4 |
| GOP length | ≤ 1 s: keyint 24 (23.976/24p), 30 (29.97 coded frames: 480i, 1080i fake, 720p pulldown-double), 60 (native 720p59.94) | RECOMMENDED. x264bluray values. Longer GOPs at lower bitrates are rumoured to be allowed (UNVERIFIED), so do not rely on it |
| min-keyint | leave on auto | bluray-compat sets `i_keyint_min = 1` ("Blu-ray treats [I-frames] the same as IDR") |
| MinCR | 4 | bluray-compat forces mincr = 4 in the VBV frame-size cap (`ratecontrol.c:1470`) |
| Open GOP | allowed (x264bluray uses `--open-gop` for 480i/720p/1080i) | **We RECOMMEND closed GOP** (omit `--open-gop`). Chapter jumps and tsMuxer EP-map entry points then land on IDRs with no leading B-frames that reference the previous GOP. Costs about 1-2% efficiency |
| Intra refresh, slice-max-size | not allowed | bluray-compat disables them |
| SAR | **mandatory to set** | Doom9 shon3i: "SAR is MANDATORY option for blu-ray" (forum-grade). HD: `--sar 1:1`. 480 4:3: `--sar 10:11`. 480 16:9: `--sar 40:33` (x264bluray). Only these two SD SARs are used by the reference recipes. Do not use 8:9 or 32:27 (UNVERIFIED that players reject them, but avoid) |
| Colour (VUI) | SD: `--colorprim smpte170m --transfer smpte170m --colormatrix smpte170m`. HD: `bt709` for all three | RECOMMENDED (x264bluray). Converting matrix 601↔709 when crossing SD↔HD is mandatory for correct colour |
| Range | limited/TV (`--range tv`; input must be TV-range) | RECOMMENDED (BT.601/709 broadcast range; all BD content is limited range) |
| Bit depth | 8-bit 4:2:0 | MANDATORY (HP@4.1 only). Dither down from 10/16-bit masters |
| Container from x264 | raw Annex-B `.264` | RECOMMENDED. MKV/MP4 intermediates can alter AUD/SEI (Doom9 shon3i). tsMuxer `insertSEI, contSPS` are recommended for BD (tsMuxer USAGE.md) |

`--bluray-compat` does **not** set level, VBV, keyint, slices, SAR, colour or ref (for 1080). Set all of them on the command line.

## 4. Rate control: 2-pass, not CRF

- Use **2-pass ABR** with a per-title bitrate from the budget in `disc-capacity.md`. 2-pass hits the file size to within about 1%, and VBV keeps the peaks legal.
- CRF + VBV gives unpredictable sizes. Use it only as a probe: run CRF 17-18 on a 5-10 minute representative sample per title to learn what bitrate the content "wants", then weight the budget with it.
- Use the same `--stats` file per title. Pass 1 may use `--slow-firstpass`, or the default fast first pass.

## 5. Chapters must land on IDR frames

- PlayListMarks (chapters) should point at a random-access point (IDR, or an I-frame with recovery point) so chapter skip and entry are clean and seamless. tsMuxer builds the EP_map from I/IDR frames. A mark between entry points forces the player to decode from the previous entry point, or to start late (UNVERIFIED per player).
- **Method (x264 qpfile, x264bluray.com "Chapters", forum-grade):** for each chapter time `t` in seconds, write `frame = round(t * fps_num / fps_den)` in **input-frame units**. For 720p pulldown-double this is the 29.97 input frame, not the 59.94 field count. Then write a line `"<frame> I -1"` (`I` = IDR, `-1` = auto QP). In ascending order, pass with `--qpfile chapters.qp`.
- Then give tsMuxer exactly the same times, recomputed from the frame number (`t = frame * fps_den / fps_num`, printed to the millisecond), with `--custom-chapters=00:00:00.000;00:05:12.345;...`. Then verify in BDInfo or with libbluray that each mark's time equals an IDR PTS.
- With ffmpeg-only encodes (extras), the alternative is `-force_key_frames "t1,t2,..."` plus `-forced-idr 1` (libx264 private option). ffmpeg rounds each time to the encoder timebase and forces the first frame at or after it (ffmpeg docs).
- Always include chapter 1 at 0 (frame 0 is an IDR anyway).

## 6. Recommended pipeline and command lines

Common x264 core ("BDCORE"):
```
--preset veryslow --tune film --profile high --level 4.1 --bluray-compat
--vbv-maxrate 40000 --vbv-bufsize 30000 --nal-hrd vbr --aud
--bframes 3 --b-pyramid strict --weightp 1 --slices 4
--range tv --qpfile <title>.qp --stats <title>.stats
```
Run pass 1 with `--pass 1 -o NUL`, then pass 2 with `--pass 2 -o <title>.264`. The ffmpeg front end is `ffmpeg -i SRC <filters> -f yuv4mpegpipe -pix_fmt yuv420p - | x264 --demuxer y4m <BDCORE> ... -`.

### 6.1 Example A: NTSC DV feature (720x480i BFF, 4:3) → **720x480i59.94 BFF, native, no scaling**
- No resizing and no deinterlacing. **Keep native interlace.** BD allows 480i, and deinterlacing loses temporal resolution irreversibly, while players and TVs deinterlace at playback.
- DV NTSC chroma is 4:1:1 and must become 4:2:0 **field-aware**: `scale=interl=1` (swscale interlaced-aware chroma conversion).
- SAR: DV is tagged 8:9 or 10:11. Signal **10:11** (4:3 per ITU-R BT.601, 704-pixel active width). This is a metadata change only, with no resampling.
```
ffmpeg -i feature_a.dv -map 0:v:0 -vf "scale=interl=1:flags=accurate_rnd+full_chroma_int,format=yuv420p,setfield=bff" -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 6000 --keyint 30 --ref 6 --bff \
  --colorprim smpte170m --transfer smpte170m --colormatrix smpte170m --sar 10:11 \
  --pass 2 -o feature_a.264 -
```
- Verify field order with `ffprobe -show_frames` (DV is always BFF) and with an idet filter pass. If any section was edited progressive, keep BFF anyway.
- No denoise. If DV dropouts exist, leave them (archival intent).

### 6.2 Example B: progressive SD rip (MPEG-4 ASP 720x540 square 29.97p, picture 720x428 ≈ 1.68:1, letterboxed) → **720x480i59.94, fake-interlaced**
Never upscale to 720p: the source is SD with about 428 useful lines. Two SD options:
- **Option A (RECOMMENDED): 16:9 anamorphic, SAR 40:33.** Crop to the 720x428 picture, scale to **666x480** (display 666x40/33 = 807.3 → 807.3/480 = 1.682, which preserves the 1.68:1 aspect), and pad 27 px of black left and right. On 16:9 TVs this fills the height with no windowbox. Vertical ×1.12 and horizontal ×0.925 resample, SD to SD.
- **Option B (conservative): 4:3, SAR 10:11.** Scale the whole 720x540 frame to 704x480 and pad to 720, keeping the original windowbox. Viewers see a postage stamp on 16:9 TVs. Choose this only if a "touch the image as little as possible" rule wins over viewer experience.
```
ffmpeg -i feature_b.avi -map 0:v:0 -vf "crop=720:428:0:56,scale=666:480:flags=spline+accurate_rnd+full_chroma_int,pad=720:480:27:0:black,setsar=40/33,format=yuv420p" -r 30000/1001 -fps_mode cfr -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 5000 --keyint 30 --ref 6 --fake-interlaced --pic-struct \
  --colorprim smpte170m --transfer smpte170m --colormatrix smpte170m --sar 40:33 \
  --pass 2 -o feature_b.264 -
```
- Measure the exact crop offsets with `cropdetect` first. 56 assumes a centred picture.
- The colour matrix stays BT.601, so no matrix conversion is needed.
- The ASP blocking is baked in. Optional *mild* deblock (e.g. `deblock=filter=weak` or `pp=ha/va`) only if it is visibly blocky; it is not denoise. Default: off.

### 6.3 Example C: 720p web master (H.264 1280x720 29.97p, 2.5 Mb/s, 1.85:1 letterboxed in 16:9) → **720p59.94 via soft frame doubling, no scaling**
- Keep 1280x720 exactly, with no resize. Leave the letterbox bars in the frame (standard BD practice). Optionally force the bars to exact black (`fillborders` or crop+pad) only if they are noisy. This saves bits and is not a picture change.
- The existing stream cannot be remuxed as-is: 720p29.97 is not a legal BD format, and its level and VBV are unknown.
```
ffmpeg -i feature_c.mp4 -map 0:v:0 -vf "format=yuv420p" -r 30000/1001 -fps_mode cfr -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 6500 --fps 30000/1001 --pulldown double --keyint 30 --ref 6 \
  --colorprim bt709 --transfer bt709 --colormatrix bt709 --sar 1:1 \
  --pass 2 -o feature_c.264 -
```
- Check the source's colour tags with ffprobe. If it is untagged, assume BT.709 for 720p. If it is actually tagged 601, add `colorspace=all=bt709:iall=bt601-6-525` or a zscale matrix conversion.
- Bitrate: about 2.6× the source's 2.5 Mb/s is near-transparent to the source. Do not spend more.
- **Superseded by a later finding (2026-12-03):** tsMuxer 2.7.0 ignored the `pic_struct` doubling of this recipe and
  played the video at double speed. The guideline (`docs/guidelines/video-encoding.md`) duplicates frames instead
  (`fps=60000/1001`, `--fps 60000/1001 --keyint 60`).

### 6.4 Example D: 4K restoration master (assume 29.97p, **confirm**) → **1920x1080i59.94 fake-interlaced**
- Downscale 3840x2160 (or DCI 4096) to 1920x1080 with a good kernel (`zscale=filter=spline36`, or lanczos). Keep the master's aspect: letterbox or pillarbox inside 1920x1080 with exact black bars. Dither to 8-bit (`zscale ... dither=error_diffusion`).
- If the master turns out to be **23.976p**, encode native **1080p23.976** (`--keyint 24`, no fake-interlaced). That is the best case.
- If it is **24.000p**, encode 1080p24. If it is **25p**, use 1080i50 fake-interlaced (50 Hz support is optional in players, so avoid it if possible).
```
ffmpeg -i feature_d_master.mov -map 0:v:0 -vf "zscale=w=1920:h=-2:filter=spline36,zscale=matrix=709:primaries=709:transfer=709:range=limited:dither=error_diffusion,format=yuv420p,pad=1920:1080:(ow-iw)/2:(oh-ih)/2:black" -r 30000/1001 -fps_mode cfr -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 11500 --keyint 30 --ref 4 --fake-interlaced --pic-struct \
  --colorprim bt709 --transfer bt709 --colormatrix bt709 --sar 1:1 \
  --pass 2 -o feature_d.264 -
```
- The filter chain above assumes the master is 16:9 or wider. If it is narrower (e.g. 1.66:1 or 4:3), scale by height (`zscale=w=-2:h=1080`) and pillarbox instead.
- If the restoration has intentional grain, consider `--tune grain` only if the budget allows about 15+ Mb/s. Otherwise keep `--tune film` (grain at about 11 Mb/s turns into mush either way). Do **not** denoise.
- If the master is HDR or wide-gamut (BT.2020/PQ), it needs a proper tone-map to SDR BT.709. Flag it to the colourist, not to the encoder.

### 6.5 SD extras (DV/AVI/MOV)
- DV or other interlaced 29.97: same as 6.1 (native 480i, `--bff` or `--tff` as probed). Bitrate 3.5-5 Mb/s.
- Progressive 29.97 SD: same as 6.2 (fake-interlaced 480i).
- 23.976p SD (film-sourced): `--pulldown 32 --fake-interlaced --keyint 24` (x264bluray 480p23.976 primary recipe).
- 4:3 → `--sar 10:11`. 16:9 anamorphic → `--sar 40:33`. Square-pixel 640x480 sources: scale to 704x480 and pad to 720, with SAR 10:11.
- Extras with odd rates (15 fps, VFR phone clips): convert to 29.97 CFR by frame duplication (`-r 30000/1001 -fps_mode cfr`), then fake-interlaced.

### 6.6 Menu background clips ("still-menu video")
- All four example features output in the **59.94 Hz family** (480i59.94, 720p59.94, 1080i59.94). Author menus at **1920x1080i59.94 (fake-interlaced 29.97p)**. Then a player in "Auto/source" output mode avoids a 24↔60 Hz HDMI re-sync each time it moves between menu and film. 1080p23.976 menus are legal but cause that blink (RECOMMENDED; HDMI behaviour is player-dependent, UNVERIFIED in general).
- Still background: loop a short clip (e.g. 10-30 s) of the still image:
```
ffmpeg -loop 1 -i menu_bg.png -t 20 -vf "zscale=matrix=709:range=limited,format=yuv420p" -r 30000/1001 -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE minus qpfile> --bitrate 6000 --keyint 30 --ref 4 --fake-interlaced --pic-struct --tune stillimage \
  --colorprim bt709 --transfer bt709 --colormatrix bt709 --sar 1:1 -o menu_bg.264 -
```
- Mux a silent AC-3 2.0 (or LPCM) audio track into menu clips, or the menu loop's music. Some players reportedly misbehave on video-only clips (forum-grade, UNVERIFIED).
- **IG and PG plane resolution follows the clip's video resolution.** Pop-up menus and subtitles for the SD films must be authored at 720x480, and for a 720p title at 1280x720 (white paper: plane sizes 1920x1080/1280x720/720x480/720x576; tsMuxer requires `video-width/height` for PG). Expected but UNVERIFIED: an IG stream must match the video format of the clip it is multiplexed in. **Architecture driver:** one pop-up IG design per film resolution, or no pop-up on SD titles.

## 7. Architecture-driving constraints (summary)
1. There is no 29.97p anywhere on BD. Every 29.97p source becomes fake-interlaced 480i/1080i or pulldown-doubled 720p59.94, and needs the **x264 CLI** (not ffmpeg/libx264) for `--pulldown`.
2. SD stays SD: 480i59.94 4:3 (10:11) or 16:9 (40:33). No 480p primary.
3. Each film is its own clip and playlist with one video format. Do not mix formats in one playlist. Seamless connection requires identical formats (UNVERIFIED for non-seamless; avoid it anyway).
4. The PG/IG resolution of each title equals that title's video resolution.
5. Video ≤ 40 Mb/s and total mux ≤ 48 Mb/s. Level 4.1, slices 4, ≤ 1 s GOP, ≤ 3 B-frames, refs ≤ 4 at 1080.
6. Chapters are encoded as forced IDRs (qpfile), with identical times given to tsMuxer.

## 8. Verification checklist
- `x264` log: no "level limit" or VBV underflow warnings.
- BDInfo (Windows): each playlist reports the expected format (e.g. "MPEG-4 AVC Video ... 720p / 59.94 fps / 16:9 / High Profile 4.1"), correct duration (a halved duration means wrong pulldown fps), and chapter count.
- ffprobe: `field_order`, `sample_aspect_ratio`, `color_*` on the `.264` and the `.m2ts`.
- Playback on a VLC/libbluray build, PS3/PS4/PS5 and at least one standalone player (see `compatibility.md`).

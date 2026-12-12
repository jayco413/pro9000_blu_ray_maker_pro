# Video encoding

## Scope

All primary video: features, supplements and menu background clips. H.264 via the x264 CLI fed by ffmpeg.
Subtitles and menus that depend on video format are cross-referenced.

## Requirements

1. **[SPEC-MANDATORY]** Codec H.264 **High@4.1**, 8-bit 4:2:0 (MPEG-2 and VC-1 also legal, not used). No High 10,
   4:2:2, HEVC. Video <= 40 Mb/s, mux <= 48 Mb/s.
2. **[SPEC-MANDATORY]** Legal primary formats: 1920x1080 and 1440x1080 at 59.94i/24p/23.976p; 1280x720 at
   59.94p/24p/23.976p; 720x480 59.94i only (720x576 50i). **29.97p, 25p, 480p and 1080p59.94 are not legal primary
   formats.** Every 29.97p source is converted by signalling (below), not by resampling or interpolation.
3. **[RECOMMENDED]** SD stays SD (480i). No upscaling SD to HD. A 1280x720 source stays 1280x720. A UHD master is
   downscaled to 1080.
4. **[RECOMMENDED]** Preserve aspect ratio, framing, credits and color. No aggressive denoise, sharpening, frame
   interpolation or generative restoration. Do not remove DV dropouts or ASP blocking; mild deblock only if visibly
   needed, documented, default off.
5. **[DECISION]** Encode with the **x264 CLI** (not ffmpeg libx264) fed by an `ffmpeg ... -f yuv4mpegpipe -` pipe, for
   every title (it also has `--pulldown`, used for 23.976p SD). Output raw Annex-B `.264`; mux with tsMuxer.
6. **[DECISION]** Common settings ("BDCORE"): `--preset veryslow --tune film --profile high --level 4.1
   --bluray-compat --vbv-maxrate 40000 --vbv-bufsize 30000 --nal-hrd vbr --aud --bframes 3 --b-pyramid strict
   --weightp 1 --slices 4 --range tv --qpfile <title>.qp --stats <title>.stats`. 2-pass ABR with the per-title bitrate
   from disc-capacity.md.
7. **[SPEC-MANDATORY]** Reference frames: <= 4 at 1080 (L4.1 DPB), <= 6 at 720p/480i. Set `--ref` explicitly (x264 only
   warns on level violations).
8. **[RECOMMENDED]** GOP <= 1 second, **closed GOP** (omit `--open-gop`; costs about 1-2%): `--keyint 30` for
   all 29.97-coded-frame streams (480i, 1080i fake), 60 for 720p59.94, 24 for 23.976p.
   Leave min-keyint on auto.
9. **[RECOMMENDED]** Chapters are IDR frames: write every chapter as `<frame> I -1` in a qpfile (frame numbers in
   **input-frame units**, ascending, chapter 1 at 0) and give tsMuxer identical times (`t = frame x fps_den / fps_num`).
10. **[SPEC-MANDATORY]** SAR must be set: HD `1:1`; 480 4:3 `10:11`; 480 16:9 `40:33`. Do not use 8:9 or 32:27.
11. **[RECOMMENDED]** Color: SD BT.601 (`smpte170m` x3), HD BT.709 (`bt709` x3), limited range. A matrix
    conversion is mandatory whenever a stream crosses SD/HD; dither to 8-bit from higher depth.
12. **[RECOMMENDED]** One format per film clip; each film is its own clip and playlist.
13. **[RECOMMENDED]** Menu and extras are authored in the 59.94 Hz family (480i / 1080i59.94 / 720p59.94) to avoid HDMI
    refresh switching between menu and film (player-dependent, UNVERIFIED).

## Recommended practices

- Probe first: `ffprobe -show_streams -show_frames` for field order, SAR, color tags; `cropdetect` for exact crops.
- CRF 17-18 probe on a 5-10 minute sample to weight bitrates; final pass is 2-pass.
- Keep letterbox bars in the frame (standard practice); force exact black only if noisy.
- Verify x264 logs: no level or VBV warnings.

## Prohibited / discouraged practices

- `--open-gop`, `--intra-refresh`, `--slice-max-size`, MKV/MP4 intermediates for the elementary stream.
- 480p, 1080p29.97, 720p29.97 as stored formats.
- `--pulldown double` for 720p: tsMuxer 2.7.0 ignores the pic_struct doubling and times each coded frame as
  1/59.94 s (video at double speed: a 96:43 film played as 48:21, found 2026-12-03); `fps=29.97` fixes the speed but
  declares the illegal 720p29.97. Duplicate frames instead (below).
- Re-fielding DV by field swap or blend (the one-line shift below keeps temporal order); deinterlacing interlaced sources; frame-rate conversion that blends or interpolates.
- Remuxing an existing 720p29.97 web stream (illegal format, unknown level/VBV).
- Using `--tune grain` unless the budget allows ~15+ Mb/s; denoising a restoration's grain.
- Treating a UHD master as HDR/wide gamut (or as SDR) without probing it; if BT.2020/PQ it needs a proper SDR tone-map
  from the colorist, not the encoder.

## Rationale

BD has no progressive 29.97, so signalling is the least destructive path: fake-interlaced frames keep every source frame
intact; frame duplication keeps 720p at a legal 59.94 for almost no bits. Native interlace for DV avoids irreversible temporal loss. Closed GOPs make chapter
jumps and EP_map entries land cleanly. Level 4.1 / VBV 30000 / 4 slices follow the validated x264bluray recipes
(forum-grade, Criterion/GDMX-verified); the "slices 4 is required" claim is UNVERIFIED wording but harmless.

## Implementation examples

Run pass 1 with `--pass 1 -o NUL`, pass 2 with `--pass 2 -o <title>.264`. Front end:
`ffmpeg -i SRC <filters> -f yuv4mpegpipe -pix_fmt yuv420p - | x264 --demuxer y4m <BDCORE> ... -`. Bitrates below are the
research starting points of a worked example (a four-feature BD-25 collection, see disc-capacity.md); the final value
comes from the capacity plan. File names are placeholders.

**Example A, NTSC DV feature: DV 720x480 29.97i BFF 4:3 -> native 480i59.94, shifted one line to TFF, no scaling**
```
ffmpeg -i "feature_a.dv" -map 0:v:0 -vf "format=yuv422p,crop=720:479:0:1,pad=720:480:0:0:black,setfield=tff,scale=interl=1:flags=accurate_rnd+full_chroma_int,format=yuv420p" -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 6000 --keyint 30 --ref 6 --tff --colorprim smpte170m --transfer smpte170m --colormatrix smpte170m --sar 10:11 --pass 2 -o feature_a.264 -
```
**Example B, progressive SD rip with letterbox: 720x540 29.97p, active 720x428 -> 666x480 padded to 720x480, SAR 40:33,
fake-interlaced** (Option A; Option B 4:3 windowbox only if the production prefers minimal change)
```
ffmpeg -i feature_b.mp4 -map 0:v:0 -vf "crop=720:428:0:56,scale=666:480:flags=spline+accurate_rnd+full_chroma_int,pad=720:480:27:0:black,setsar=40/33,format=yuv420p" -r 30000/1001 -fps_mode cfr -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 5000 --keyint 30 --ref 6 --fake-interlaced --pic-struct --colorprim smpte170m --transfer smpte170m --colormatrix smpte170m --sar 40:33 --pass 2 -o feature_b.264 -
```
Measure the crop with `cropdetect` first (56 assumes a centered picture). If the rip carries non-feature material after the
feature (for example DVD trailers), limit the encode to the feature's end (`-t <seconds>`) and document the trim. Display aspect check: 666 x 40/33 / 480 = 1.682, preserving 1.68:1.

**Example C, 720p web master: 1280x720 29.97p -> 720p59.94 by frame duplication**
```
ffmpeg -i "feature_c_720p.mp4" -map 0:v:0 -vf "fps=60000/1001,format=yuv420p" -fps_mode cfr -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 6500 --fps 60000/1001 --keyint 60 --ref 6 --colorprim bt709 --transfer bt709 --colormatrix bt709 --sar 1:1 --pass 2 -o feature_c.264 -
```
If the source is untagged assume BT.709; if tagged 601 convert (`colorspace=all=bt709:iall=bt601-6-525`).

**Example D, 4K restoration master (flex title): 3840x2160 29.97p HEVC Main10 -> 1920x1080i59.94 fake-interlaced** (23.976p or 24p master would be native 1080p)
```
ffmpeg -i "feature_d_4k.mp4" -map 0:v:0 -vf "zscale=w=1920:h=-2:filter=spline36,zscale=matrix=709:primaries=709:transfer=709:range=limited:dither=error_diffusion,format=yuv420p,pad=1920:1080:(ow-iw)/2:(oh-ih)/2:black" -r 30000/1001 -fps_mode cfr -f yuv4mpegpipe - |
x264 --demuxer y4m <BDCORE> --bitrate 11500 --keyint 30 --ref 4 --fake-interlaced --pic-struct --colorprim bt709 --transfer bt709 --colormatrix bt709 --sar 1:1 --pass 2 -o feature_d.264 -
```
If the master is narrower than 16:9, scale by height and pillarbox.

**SD extras**: DV/interlaced 29.97 as Example A (BFF shifted to TFF as below, TFF as is; 3.5-5 Mb/s); progressive 29.97 as
Example B; 23.976p SD `--pulldown 32 --fake-interlaced --keyint 24`; 640x480 square pixel -> 704x480 padded to 720, SAR
10:11; odd rates (15 fps, VFR) -> 29.97 CFR by frame duplication then fake-interlaced.

**Menu clip** (1920x1080i59.94 fake-interlaced, `--tune stillimage`, `--keyint 30`, 6 Mb/s, no qpfile, mux a silent or
music audio track; see menu-design.md).

Chapter qpfile and times (29.97 input, chapter at 312.345 s -> frame round(312.345 x 30000/1001) = 9361):
`9361 I -1`; tsMuxer `--custom-chapters=00:00:00.000;00:05:12.345` using the frame-derived time
`9361 x 1001 / 30000 = 312.3454 s`, printed to the millisecond (`00:05:12.345`). Always derive the tsMuxer time from the
frame number, never from the requested time.

## Validation procedure

1. x264 log: no "level limit", VBV underflow or `ref` warnings; record average and peak bitrate.
2. `ffprobe -v error -select_streams v:0 -show_entries stream=profile,level,width,height,sample_aspect_ratio,field_order,r_frame_rate,color_space,color_primaries,color_transfer,color_range -of json X.264|X.m2ts`.
3. BDInfo: expected format string (e.g. "720p / 59.94 fps / 16:9 / High Profile 4.1"), duration not halved/doubled
   (pulldown fps error), chapter count.
4. Chapters on IDR: dump CLPI with `clpi_dump` and MPLS marks with `mpls_dump`; each mark time (45 kHz) equals an
   EP_map entry's PTS.
5. Field order: `ffprobe -show_frames` plus `ffmpeg -vf idet`; the DV source reports BFF; the shifted encode must report TFF with the same frame counts.
6. Visual: sample start/middle/end and each chapter; check aspect, black levels, color range, combing on fake-interlaced
   frames (none expected on progressive content), A/V sync at start/middle/end.
7. Optional objective: VMAF/SSIM against the source on representative scenes (supporting evidence only).

## References

- [video-encoding.md](../research/video-encoding.md) (sections 1-8), [disc-capacity.md](../research/disc-capacity.md),
  [bdmv-file-formats.md](../research/bdmv-file-formats.md); references.md: BDA white paper v2.5, x264 source,
  x264bluray.com (archived), Doom9 compliance thread, FFmpeg docs.

## Field order and tsMuxeR (found 2026-12-03)

tsMuxeR 2.7.0 writes wrong PTS for bottom-field-first H.264 (found while muxing an NTSC DV feature). Encode native
interlaced BFF sources (DV) as TFF by a one-line upward shift done in 4:2:2 before the interlace-aware 4:2:0 scale
(`crop=720:479:0:1,pad=720:480:0:0`), with `--tff`. Do not re-field by field swapping or blending. Check every muxed
clip's timing (for example compare `ffprobe` packet PTS of the m2ts with the elementary stream's frame count and
duration).

# Subtitles: Presentation Graphics (PG)

Status: research, 2026-12-02. Labels: MANDATORY / RECOMMENDED / UNVERIFIED / forum-grade.

## 1. Format facts
- BD bitmap subtitles are the **Presentation Graphics (PG)** stream: an 8-bit indexed palette (24-bit colour + 8-bit alpha), RLE-compressed. Effects are fade in/out, colour change, wipe and scroll (BDA white paper 2011, Figure 3-6).
- The PG plane size is one of 1920x1080, 1280x720, 720x480 or 720x576, and must match the title's video. tsMuxer needs `video-width`/`video-height` for PG and SRT tracks. **Per title:** SD titles: 720x480 (PAL 720x576). 720p titles: 1280x720. 1080 titles: 1920x1080.
- BD also defines **Text subtitle (TextST)** streams, but player support is weak and authoring tools rarely produce them. **Do not use TextST. Use PG.**
- A PG display set may show at most **2 composition objects / 2 windows** at once (UNVERIFIED as a spec quote; enforced by tools such as BDSup2Sub and SubtitleEdit). Keep cues to at most 2 lines in one region.
- A forced subtitle is the `forced_on_flag` on a composition object. tsMuxer writes `0x40` (forced) when the SRT cue is wrapped in `<force>…</force>` or `<f>` (tsMuxer CHANGELOG; `textSubtitles.cpp:464`).
- Language: 3-letter **ISO 639-2** code in the stream entry (`lang=eng`). tsMuxer insists on exactly 3 letters. Use the bibliographic forms where B and T differ (e.g. `fre`, `ger`) to match the common BD practice (UNVERIFIED which form players prefer; `eng`, `spa` and `jpn` are identical in both).

## 2. Route A: SRT → PG inside tsMuxer (simplest)
tsMuxer renders the SRT text to PG during muxing. Parameters (tsMuxer `docs/USAGE.md`, `metaDemuxer.cpp`):

| Param | Meaning | Suggested value (1080 / 720 / 480) |
|---|---|---|
| `font-name` | TTF font family (on Windows, installed fonts by name; on Linux/macOS only from /usr/share/fonts or /Library/Fonts) | `"Arial"` or a licensed sans with a full glyph set |
| `font-size` | pixels (default 18) | 52 / 36 / 26 |
| `font-color` | 0xAARRGGBB or 0xRRGGBB | `0xFFFFFFFF` (white). Use `0xFFEBEBEB` to soften |
| `font-border` | outline width (px) | 3 / 2 / 2 |
| `bottom-offset` | distance from bottom edge (px) | **≥ 5% of height for 90% title-safe**: 60 / 40 / 26 |
| `fadein-time`/`fadeout-time` | ms | 0 (avoid; costs PG bandwidth) |
| `line-spacing` | default 1.0 | 1.0 |
| `fps` | match video | 29.97 (480i, 1080i) / 59.94 (720p59.94) |
| `video-width`/`video-height` | plane size | as above |
| `lang` | ISO 639-2 | `eng` |
| `default` | `all` or `forced` | omit, unless subtitles should be on by default |

- The docs call the strike-out option `font-strikeout`, but the parser key is `font-strike-out`. Inline HTML-ish tags `<b> <i> <u> <font size= color= name=>` are supported.
- SRT must be **UTF-8/16/32** (tsMuxer docs).
- **Anamorphic SD caveat:** tsMuxer renders square-pixel glyphs into the 720x480 plane. On a 16:9 (SAR 40:33) title they display about 21% wider, and on 4:3 (10:11) about 9% narrower. Accept that, or use Route B with horizontally pre-squeezed rendering (UNVERIFIED whether tsMuxer compensates; assume it does not).
- Example line:
```
S_TEXT/UTF8, "feature_a.en.srt", font-name="Arial", font-size=26, font-color=0xFFFFFFFF, font-border=2, bottom-offset=26, fps=29.97, video-width=720, video-height=480, lang=eng
```

## 3. Route B: pre-rendered SUP or BDN XML (more control)
- **Subtitle Edit** (GPL; https://github.com/SubtitleEdit/subtitleedit): File → Export → "Blu-ray sup" writes a `.sup` (PG elementary stream) directly, and "BDN XML" writes XML+PNG. You set the resolution, font, outline, shadow, bottom margin, left/right margin and palette. Also handles forced flags.
- **BDSup2Sub** (Java, https://github.com/mjuhasz/BDSup2Sub; the C++ port BDSup2Sub++ also exists): converts BDN XML/PNG ↔ SUP, rescales between resolutions, edits forced flags and moves subtitles vertically ("move in/out of letterbox"). Forum-grade but the de-facto standard.
- ffmpeg can encode PGS (`-c:s pgssub`) from bitmap subtitle sources only, not from text (see `library/files/ffmpeg-pgs/`). Not useful for SRT.
- Mux: `S_HDMV/PGS, "film.en.sup", lang=eng`. Do not pass font params. `video-width/height` and `fps` still apply.
- Use Route B if we need italics/positioning fidelity, anamorphic squeeze, or a check of the 2-object limit before muxing.

## 4. Placement and style
- **Title-safe area: 90%** of the frame (EBU R 95 / SMPTE ST 2046-1 convention; RECOMMENDED). Keep text ≥ 5% from the bottom and sides. Modern flat panels overscan little, but some TVs still do on 480i/1080i.
- For letterboxed films (for example 1.85:1 in 16:9) there is too little bar to hold text, so keep subtitles in the lower picture area at the safe offset.
- White text with a 2-3 px black outline and no box. Lines of 42 characters or fewer, at most 2 lines.
- Timing: snap to frames. Minimum about 1 s on screen and a 2-frame gap between cues (Subtitle Edit "fix common errors").

## 5. Constraints that drive architecture
1. One PG stream per language **per title resolution**. SD titles need 720x480 renders, so assets cannot be shared across titles of different resolutions.
2. Forced-only tracks (if any foreign dialogue) use `<force>` cues plus `default=forced`.
3. PG adds bitrate (small: typically < 100 kb/s average) counted in the 48 Mb/s mux cap. It is negligible for the budget.

# Subtitles (Presentation Graphics)

## Scope

Bitmap subtitle (PG) streams for features and supplements: format, plane size, languages, style, placement, forced flags, and
verification. Menu text is graphics (menu-design.md), not subtitles.

## Requirements

1. **[SPEC-MANDATORY]** Subtitles are PG streams (8-bit indexed palette, RLE). Plane size equals the title's video
   resolution: SD titles **720x480** (720x576 for PAL), 720p titles **1280x720**, 1080 titles **1920x1080**.
2. **[DECISION]** Do not use TextST (weak player support). One PG stream per language **per title resolution**;
   assets are never shared across resolutions.
3. **[RECOMMENDED]** Use a fixed, documented stream order for every film of a disc (for example English SDH, Spanish
   (Latin America), Portuguese (Brazil), French, German) with ISO 639-2 codes (`eng`, `spa`, `por`, `fra`, `deu`).
   The terminology codes `fra`/`deu` and the bibliographic `fre`/`ger` both occur; the bibliographic forms are common
   BD practice and which form players prefer is UNVERIFIED. Keep the code a single project setting so it can be
   flipped without re-authoring. tsMuxer requires exactly 3 letters.
4. **[RECOMMENDED]** The main-language SDH track is the first subtitle stream but **default off** unless the
   production chooses otherwise (record the choice). No subtitle is forced on, unless a forced-only track exists for foreign dialogue.
5. **[RECOMMENDED]** Only verified captions are included; timing is checked against the exact feature source (and
   against any documented trim). Never machine-translate or edit text to fit; fix timing, not wording.
6. **[SPEC-MANDATORY]** A display set shows at most 2 composition objects/windows (UNVERIFIED as a spec quote; enforced by
   tools). Cues: at most 2 lines in one region, <= 42 characters per line.
7. **[RECOMMENDED]** Placement inside the 90% title-safe area: bottom offset >= 5% of plane height; white text, 2-3 px black
   outline, no box. Minimum cue duration about 1 s, 2-frame gap between cues, timing snapped to frames.
8. **[RECOMMENDED]** Subtitles must be selectable from a menu and remembered per the navigation rules (PSR2 /
   SetStream); the default audio/subtitle state on disc start is audio 1, subtitles off.

## Recommended practices

- Route A (simple): SRT -> PG inside tsMuxer. Route B (control): Subtitle Edit "Blu-ray sup" or BDN XML -> BDSup2Sub ->
  `.sup`, when italics, anamorphic squeeze, forced flags or the 2-object check matter.
- A letterboxed 1.85:1 film in a 16:9 frame has too little bar: keep subtitles in the lower picture at the safe offset.
- Avoid fades (cost PG bandwidth); PG bitrate is negligible (typically < 100 kb/s).
- Use a font with a full glyph set for es/pt/fr/de diacritics and verify rendering of every language.

## Prohibited / discouraged practices

- ffmpeg `-c:s pgssub` from text (bitmap sources only); TextST; subtitles burned into video.
- SRT files that are not UTF-8/16/32; cues that overlap more than two objects.
- Adding subtitle languages without verified source text; editing cue wording.
- Reusing a 1080 PG render on an SD or 720p title.

## Rationale

PG is the only subtitle format every player is required to handle. The plane must match the video or placement and scale
break. tsMuxer renders square-pixel glyphs: on 16:9 SAR 40:33 titles they appear about 21% wider, on 4:3 (10:11) about
9% narrower (assumed; UNVERIFIED that tsMuxer does not compensate). Route B can pre-squeeze if this looks wrong.

## Implementation examples

tsMuxer meta lines (size/offset values: 1080 / 720 / 480 = font-size 60 / 42 / 30, border 3 / 2 / 2, bottom-offset 64 /
42 / 30). Changed 2026-12-03 from 52 / 36 / 26 after a render test on an SD feature: 26 px on the 480
plane was too small for 10 ft viewing; 30 px (about 6 % of the picture height) reads clearly, and the same ratio is used
for 720 and 1080. Accented glyphs (fr "Arrête.") render correctly in Arial.
```
S_TEXT/UTF8, "feature_a.en.srt", font-name="Arial", font-size=26, font-color=0xFFFFFFFF, font-border=2, bottom-offset=26, fps=29.97, video-width=720, video-height=480, lang=eng
S_TEXT/UTF8, "feature_c.es-419.srt", font-name="Arial", font-size=36, font-color=0xFFFFFFFF, font-border=2, bottom-offset=40, fps=59.94, video-width=1280, video-height=720, lang=spa
S_HDMV/PGS, "feature_d.fr.sup", lang=fra, video-width=1920, video-height=1080, fps=29.97
```
`fps` matches the coded rate: 29.97 for 480i/1080i fake-interlaced, 59.94 for 720p59.94.
Forced cue: wrap the SRT text in `<force>...</force>` and use `default=forced` on that track only.
Font: use a licensed face (Arial ships with Windows; confirm the license for distribution of rendered bitmaps, UNVERIFIED).

## Validation procedure

1. Source check: SRT is valid UTF-8, cue count and last cue time within the feature runtime (after any trim).
2. Stream check: `ffprobe -show_streams` on the m2ts lists `hdmv_pgs_subtitle` streams, one per language, correct
   languages and order; `mpls_dump` STN shows PG entries; `clpi_dump` lists PG coding info with the language.
3. Render check: step through the first, a middle and the last cue of each language (VLC/libbluray, then hardware);
   confirm inside the safe area, no clipping at edges, correct diacritics, readable over bright and dark scenes.
4. Timing check: spot-check 10 cues per language against dialogue; confirm no drift end to end.
5. Switching: change subtitle language via remote/menu during playback; confirm on/off works and persists.
6. Display sets with more than 2 objects: confirm none (Subtitle Edit / BDSup2Sub warnings, or a PG parser check).

## References

- [subtitles.md](../research/subtitles.md), [video-encoding.md](../research/video-encoding.md) section 6.6 (plane sizes);
  references.md: BDA white paper v2.5 (Fig. 3-6), tsMuxer docs, Subtitle Edit, BDSup2Sub, ISO 639-2 list, EBU R 95.

# Blu-ray compliance (BDMV structure and format)

## Scope

The BDMV directory, database files (index.bdmv, MovieObject.bdmv, MPLS, CLPI, sound.bdmv), the M2TS container, the
UDF image, and the rules that make a self-burned BD-R play on standalone players, consoles and software. Stream-level
rules are in video-encoding.md, audio-encoding.md, subtitles.md; menus in menu-design.md and menu-navigation.md.

## Requirements

1. **[SPEC-MANDATORY]** The disc file system is UDF; for BDMV use **UDF 2.50**. (BDA file-system white paper;
   [compatibility.md](../research/compatibility.md) section 2.) **[DECISION]** Do not use UDF 2.60 even though BD-R permits it
   (early-PS3 failures are forum-grade, UNVERIFIED). Do not write an ISO9660/Joliet-only image.
2. **[SPEC-MANDATORY]** Layout: `BDMV/{index.bdmv, MovieObject.bdmv, PLAYLIST, CLIPINF, STREAM, AUXDATA}` and
   `BDMV/BACKUP/{index.bdmv, MovieObject.bdmv, PLAYLIST, CLIPINF}`. BACKUP copies are byte-identical to the primaries.
   `sound.bdmv` (in AUXDATA) has no backup copy.
3. **[DECISION]** Also write a `CERTIFICATE` directory with a `BACKUP` subdirectory (some players reportedly
   reject discs without it; forum-grade). Contents may be empty. **[DECISION]** No `AACS` directory, no BD+
   content, no empty or bogus `AACS` folder (libbluray treats a disc as encrypted if `AACS/Unit_Key_RO.inf` exists).
4. **[SPEC-MANDATORY]** File names: 5-digit decimal (`00000.m2ts`, `00000.clpi`, `00000.mpls`), directories upper case,
   `AUXDATA/sound.bdmv`. Every PlayItem's `Clip_Information_file_name` has a matching CLPI and M2TS.
5. **[SPEC-MANDATORY]** Database file headers: ASCII type + version. Use version `0200` (2D BD-ROM) in INDX, MOBJ,
   MPLS, CLPI, BCLK. Any other version value makes libbluray fail the parse. Set `SS_content_exist_flag = 0`; write all
   `ExtensionData_start_address = 0`; all lengths exact; multi-byte integers big-endian.
6. **[SPEC-MANDATORY]** M2TS: 192-byte source packets (4-byte TP_extra_header with 30-bit ATS + 188-byte TS packet),
   grouped in 6144-byte aligned units; file size is a multiple of 6144; total mux rate <= 48 Mb/s; one continuous STC per
   clip unless CLPI describes more. PIDs: video 0x1011, audio 0x1100+, PG 0x1200+, IG 0x1400+, PMT 0x0100, PCR 0x1001.
7. **[SPEC-MANDATORY]** Every clip has a CLPI with ProgramInfo and an EP_map on the video PID listing every IDR; the video
   PID is entry[0] (libbluray reads only entry[0]). EP_map is mandatory in practice on hardware (UNVERIFIED but standard).
8. **[SPEC-MANDATORY]** Each playlist has at least one entry mark (chapter) at IN_time. Chapter marks point at IDR
   frames (see video-encoding.md).
9. **[DECISION]** HDMV (Interactive Graphics) navigation only. No BD-J: no `BDJO`, `JAR` or `META` content.
10. **[DECISION]** Region-free means no region logic: no HDMV command reads PSR19 or PSR20 and nothing
    branches on it. BD has no region field in the database files.
11. **[RECOMMENDED]** Target media is BD-R single layer (25 GB class) unless the production needs more. Image must fit (disc-capacity.md).
12. **[RECOMMENDED]** One video format per playlist; each film is its own clip and playlist. Do not mix
    resolutions or frame rates inside a playlist (seamless connection requires identical formats; UNVERIFIED otherwise).
13. **[DECISION]** No stream or feature the spec marks optional for players is relied on: no secondary
    audio/video (PiP), no Dolby Digital Plus/TrueHD/DTS-HD as the only track, no 3D, no UHD, no TextST subtitles.
14. **[RECOMMENDED]** Use sane current file timestamps. Do not use tsMuxer `--constant-iso-hdr` for a release.

## Recommended practices

- Generate every database file from the model with the pure writers in `BluRayMakerPro9000.Authoring`; hand-edited binary
  files are not allowed in a release build.
- Use tsMuxer-proven values for fields libbluray ignores (AppInfo flags, TS_recording_rate 6,000,000 bytes/s,
  ISRC `"00" "000" "00" "00000"`) rather than inventing new ones.
- Keep commands canonical: exact operand count, reserved bits 0, I-flags only for used operands.
- Keep IG menu clips separate from feature clips so a menu defect never touches a feature stream.

## Prohibited / discouraged practices

- Any AACS directory; BD-J; region checks; ExtensionData blocks; secondary streams.
- Writing M2TS with a variable-length packet size, or truncating the last aligned unit.
- A playlist or index entry that references a missing clip, a mark outside IN/OUT, or an IG stream that is not STN IG #1.
- Declaring compliance from VLC playback alone (libbluray is lenient; it ignores IG timestamps and several fields).
- Treating 29.97p, 25p, 480p or 1080p59.94 as legal primary formats (see video-encoding.md).

## Rationale

Strict standalone players are the limiting platform, not consoles or VLC. They reject discs on fields libbluray never
checks, so the tool keeps to the conservative subset that tsMuxer-authored discs are known to use, and keeps the
spec/tool/hardware evidence levels distinct ("do not claim universal compatibility").

## Implementation examples

Minimum on-disc tree for a release:

```
BDMV/index.bdmv  MovieObject.bdmv  PLAYLIST/00001.mpls...  CLIPINF/00001.clpi...  STREAM/00001.m2ts...
BDMV/AUXDATA/sound.bdmv
BDMV/BACKUP/index.bdmv  MovieObject.bdmv  PLAYLIST/  CLIPINF/
CERTIFICATE/BACKUP/
```

index.bdmv shape for a typical disc (object ids are 0-based indexes into MovieObject.bdmv; FirstPlay/TopMenu omit
access_type): FirstPlay -> MObj 0 (interactive), TopMenu -> MObj 1 (interactive), Title 1..N -> feature objects
(playback_type 0). tsMuxer's decoded template is in [bdmv-file-formats.md](../research/bdmv-file-formats.md) section 1.5.

## Validation procedure

1. Unit: byte-fixture tests for each writer; round-trip every generated file through libbluray parsers.
2. libbluray tools (on Linux directly, or in WSL from Windows with paths translated to `/mnt/<drive>/...`):
   `wsl -d Ubuntu -- /opt/libbluray/bin/index_dump <BDMV>/index.bdmv`, and likewise `mobj_dump`, `mpls_dump`,
   `clpi_dump`, `sound_dump`; `bd_info <image-or-folder>`; `bd_list_titles <folder>`. A nonzero exit, parse error or
   "invalid" log line fails the build. (Flag syntax: run each tool with no arguments; not all flags verified.)
3. Check BACKUP copies are identical: `sha256sum` primary vs BACKUP for the four database types.
4. `ffprobe -v error -show_format -show_streams -show_chapters -of json STREAM/00001.m2ts` for each clip: codecs, PIDs,
   field_order, chapter count. File size % 6144 == 0.
5. BDInfo (Windows) scan of the final folder: each playlist reports the expected format,
   duration and chapter count.
6. Confirm absence: no `AACS`, `BDJO`, `JAR`; no PSR19/PSR20 reads in `mobj_dump` output.
7. Record results in the validation report; hardware playback is a separate step (quality-assurance.md).

## References

- [bdmv-file-formats.md](../research/bdmv-file-formats.md), [compatibility.md](../research/compatibility.md),
  [hdmv-navigation.md](../research/hdmv-navigation.md), [references.md](../research/references.md): libbluray,
  tsMuxer, lw/BluRay wiki, BDA white papers (AV application format v2.5, BD-RE Part 3 v3.0, file system).
- ADR-0001 (`docs/decisions/0001-database-driven-csharp-authoring-tool.md`): pure writers in C#.

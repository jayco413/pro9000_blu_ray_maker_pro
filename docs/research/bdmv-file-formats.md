# BDMV database file formats: byte-level reference

Scope: `index.bdmv`, `MovieObject.bdmv`, `*.mpls`, `*.clpi`, `sound.bdmv`, plus the m2ts container rules a
CLPI has to describe. This page was written for the tool's own generator (first planned in Python, implemented in C# in
`BluRayMakerPro9000.Authoring`). HDMV commands are covered in
[hdmv-navigation.md](hdmv-navigation.md) and the IG stream in [interactive-graphics.md](interactive-graphics.md).

**Sources** (full details in [references.md](references.md)):

- **LB** = libbluray 1.5.2 (commit `9a9f9c7c`), at `library/files/libbluray/src/libbluray/`. This is the
  reference *player-side* parser. "Checked" and "ignored" below always mean "by libbluray".
- **TSM** = tsMuxer (commit `c6b11862`), at `library/files/tsMuxer/tsMuxer/`. This is the reference *writer*
  that is known to produce discs that play on hardware.
- **LW** = lw/BluRay wiki (`library/files/lw-bluray-wiki/ApplicationFormat/`). Community notes taken from
  patents and libbluray.
- **WB** = Wikibooks `User:Bdinfo/mpls` (`library/files/wikibooks-bdinfo/mpls.wiki`).

The official BDA specification ("System Description Blu-ray Disc Read-Only Format Part 3: Audio Visual
Basic Specifications") is licensed and not public. Anything marked **UNVERIFIED** below could not be
confirmed from the open sources.

## 0. Common conventions

| Rule | Detail | Source |
|---|---|---|
| Endianness | All multi-byte integers are big-endian, and bit fields are packed MSB first. | WB line 3; LB `util/bits.h` (`bs_read`) |
| Header | Bytes 0..3 hold the 4-character type (`INDX`, `MOBJ`, `MPLS`, `HDMV` for CLPI, `BCLK` for sound). Bytes 4..7 hold an ASCII version. | LB `bdnav/bdmv_parse.c:34-76` |
| Accepted versions | `0100`, `0200`, `0240` and `0300`. **Any other version makes the parse fail.** Use `0200` for 2D BD-ROM (tsMuxer writes `0200` for BD and `0100` for AVCHD). | LB `bdmv_parse.c:59-69`, `bdmv_parse.h:28-31`; TSM `blurayHelper.cpp:107-121, 383` |
| Version side effects | If `index.bdmv` has version `02xx` **and** `SS_content_exist_flag=1`, libbluray switches to the 3D profile. A version of `0300` or higher switches it to the UHD profile. | LB `bluray.c:1172-1187` |
| Addresses | `*_start_address` fields are absolute byte offsets from the start of the file. | LB (every parser does `bs_seek_byte(addr)`) |
| Length fields | A length counts the bytes *after* the length field itself. libbluray seeks past many blocks using `pos+len`, so **lengths must be exact**. | LB `mpls_parse.c:150,207,405,530`, `clpi_parse.c:119` |
| Alignment | tsMuxer pads MPLS blocks to 16-bit boundaries and CLPI blocks to 32-bit boundaries. libbluray only *warns* on misalignment (`bs_is_align`). | TSM `tsPacket.cpp:1219-1228` (CLPI), `1436-1450` (MPLS) |
| Backup copies | A copy of every file is written to `BDMV/BACKUP/...`. libbluray falls back to the backup if the primary fails to parse. `sound.bdmv` has no backup. | LB `index_parse.c:309-321`, `sound_parse.c:226`; TSM `blurayHelper.cpp:253-258` |
| File names | Playlists are `PLAYLIST/xxxxx.mpls`, clip info files are `CLIPINF/xxxxx.clpi`, streams are `STREAM/xxxxx.m2ts` (5 digits each), and sounds are `AUXDATA/sound.bdmv`. | LB `navigation.c:652-661`, `sound_parse.c:228` |

### 0.1 ExtensionData block (shared by INDX, MOBJ, MPLS, CLPI)

Source: LB `bdnav/extdata_parse.c:29-74`; TSM `tsPacket.cpp:1999-2030`.

| Bits | Field |
|---|---|
| 32 | length (0 means empty; libbluray returns immediately) |
| 32 | data_block_start_address (relative to the start of this block) |
| 24 | reserved |
| 8 | number_of_ext_data_entries |
| repeat for each entry | `ID1` 16, `ID2` 16, `ext_data_start_address` 32 (relative to the block start), `ext_data_length` 32 |
| ... | the data blocks |

**Recommendation for us:** we need no extension data on a 2D HDMV disc, so write every
`ExtensionData_start_address = 0`. Known IDs, for reference only: INDX 3.1 (UHD); MPLS 1.1 (PiP metadata),
2.1 (STN_table_SS), 2.2 (SubPath extension), 3.5 (HDR static metadata); CLPI 1.2 (LPCM downmix),
2.4/2.5/2.6 (3D). Sources: LB `index_parse.c:233-248`, `mpls_parse.c:1063-1095`, `clpi_parse.c:676-705`.

---

## 1. `BDMV/index.bdmv` (INDX)

Parser: LB `bdnav/index_parse.c`. Writer: TSM `blurayHelper.cpp:14-44, 345-411`. Cross-check:
LW `INDX/*.md`.

### 1.1 File layout

| Offset | Size | Field | Value for our disc | Notes |
|---|---|---|---|---|
| 0 | 4 | type_indicator | `"INDX"` | checked |
| 4 | 4 | version_number | `"0200"` | checked (see §0) |
| 8 | 4 | Indexes_start_address | `0x0000004E` (78) | libbluray seeks here (`index_parse.c:274`) |
| 12 | 4 | ExtensionData_start_address | `0` | |
| 16 | 24 | reserved | 0 | |
| 40 | 4+34 | AppInfoBDMV | see §1.2 | libbluray seeks to byte 40 explicitly (`index_parse.c:159`) |
| 78 | 4+N | Indexes | see §1.3 | |

### 1.2 AppInfoBDMV (LB `index_parse.c:155-180`; LW `INDX/AppInfoBDMV.md`)

| Bits | Field | Our value | Checked? |
|---|---|---|---|
| 32 | length | **34** (`0x22`) | Only *logged* if it is not 34. |
| 1 | reserved | 0 | |
| 1 | initial_output_mode_preference (0=2D, 1=3D) | 0 | Used only together with the flag below. |
| 1 | SS_content_exist_flag | **0** | If 1 with version `02xx`, libbluray enters the 3D profile (`bluray.c:1181`). |
| 1 | reserved | 0 | |
| 4 | initial_dynamic_range_type | 0 | UHD only |
| 4 | video_format (1=480i, 2=576i, 3=480p, 4=1080i, 5=720p, 6=1080p, 7=576p) | 0 (tsMuxer) or 6 | Ignored by libbluray. tsMuxer writes 0. |
| 4 | frame_rate (1=23.976, 2=24, 3=25, 4=29.97, 6=50, 7=59.94) | 0 (tsMuxer) or the actual rate | Ignored |
| 8x32 | user_data (content_provider_user_data) | zeros | Ignored |

The enums come from LB `index_data.h:25-45`. tsMuxer sets byte 44 to `0x60` only for stereo discs
(`blurayHelper.cpp:392`).

### 1.3 Indexes (LB `index_parse.c:88-153`)

| Bits | Field |
|---|---|
| 32 | length = 12 + 12 + 2 + 12 x number_of_Titles |
| 96 | FirstPlayback object (§1.4, *without* access_type) |
| 96 | TopMenu object (§1.4, *without* access_type) |
| 16 | number_of_Titles |
| 96 x N | Title[i] (§1.4, *with* access_type); i = 1..N |

### 1.4 Object entry (12 bytes)

| Bits | FirstPlay / TopMenu | Title[i] |
|---|---|---|
| 2 | object_type (1=HDMV, 2=BD-J) | object_type |
| 2 | (reserved) | access_type: 0 = permitted; bit0 (value 1) = jump prohibited; bit1 (value 2) = hidden (3 = prohibited and hidden) |
| 28 | reserved | reserved |
| 2 | HDMV playback_type: 0 = Movie, 1 = Interactive (BD-J uses 2/3) | same |
| 14 | reserved | |
| 16 | id_ref (movie object number). **`0xFFFF` = absent** (FirstPlay/TopMenu only) | id_ref |
| 32 | reserved | |

For BD-J, the last 48 bits are a 5-char object name plus 8 bits reserved (LB `index_parse.c:55-69`).

What libbluray checks:

- If `object_type` is anything other than 1 or 2 for a **Title**, the whole parse fails
  (`index_parse.c:146-149`).
- On FirstPlay/TopMenu an unknown type also returns 0, so the parse fails there too (`:84-85`).
- An invalid playback_type is only logged.
- `number_of_Titles == 0` is allowed, unless FirstPlay *and* TopMenu are both `0xFFFF` ("empty index").
- Titles must fit in the remaining file (12 bytes each).

The `access_type` bits feed `accessible`/`hidden` in the title info (`bluray.c:1109-1110`). `playback_type`
only sets an "interactive" info flag (`bluray.c:1115-1127`).

### 1.5 Worked example: the tsMuxer template (decoded bytes, 120 bytes)

From TSM `blurayHelper.cpp:14-21` (comments stripped, first `0x78` bytes):

```
0000: 49 4e 44 58 30 32 30 30 00 00 00 4e 00 00 00 00   INDX 0200 idx@0x4E ext=0
0010..0027: 00 (reserved)
0028: 00 00 00 22 | 00 00 | 32 x 00                       AppInfo len 34, flags/format 0
004E: 00 00 00 26                                         Indexes length 38
0052: 40 00 00 00 40 00 00 02 00 00 00 00                 FirstPlay: HDMV, interactive, MObj #2
005E: 40 00 00 00 40 00 00 01 00 00 00 00                 TopMenu:   HDMV, interactive, MObj #1
006A: 00 01                                               1 title
006C: 40 00 00 00 00 00 00 00 00 00 00 00                 Title1: HDMV, access 0, movie, MObj #0
```

---

## 2. `BDMV/MovieObject.bdmv` (MOBJ)

Parser: LB `hdmv/mobj_parse.c:40-190`, `mobj_data.h`. Writer: TSM `blurayHelper.cpp:66-156`. Cross-check:
LW `MOBJ/*.md`.

| Offset | Size | Field | Notes |
|---|---|---|---|
| 0 | 4 | `"MOBJ"` | checked |
| 4 | 4 | `"0200"` | checked |
| 8 | 4 | ExtensionData_start_address | Write 0. Any non-zero value is only logged ("unknown extension data"). |
| 12 | 28 | reserved | |
| 40 | 4 | length (bytes after this field) | Checked: it must be <= the remaining file size (`mobj_parse.c:163`). |
| 44 | 4 | reserved | |
| 48 | 2 | number_of_mobjs | |
| 50 | ... | MovieObject[0..n-1] | No per-object length field; objects are packed back to back. |

MovieObject entry:

| Bits | Field | Meaning (libbluray behaviour) |
|---|---|---|
| 1 | resume_intention_flag | 1 means a Menu Call during PlayPL suspends this object, so `Resume` can return to it (`hdmv_vm.c:1379-1392`). 0 means a menu call discards the playback position. |
| 1 | menu_call_mask | **1 = Menu Call UO prohibited** while this object runs or plays (`hdmv_vm.c:1338-1341`, `bluray.c:627-634`) |
| 1 | title_search_mask | 1 = Title Search UO prohibited |
| 13 | reserved | |
| 16 | number_of_navigation_commands | 0 is legal (it is logged as an "empty object"). |
| 96 x n | navigation commands, 12 bytes each | see [hdmv-navigation.md](hdmv-navigation.md) |

Movie object IDs are 0-based indexes into this list, in file order. The VM is limited to 1,000,000 executed
instructions per run before it is aborted (`hdmv_vm.c:1400`). Command bytes that fall past the end of the
file make the parse fail (`mobj_parse.c:100-103`).

---

## 3. `BDMV/PLAYLIST/xxxxx.mpls` (MPLS)

Parser: LB `bdnav/mpls_parse.c` (line numbers below). Writer: TSM `tsPacket.cpp:1403-1495` (compose),
`1516-1543` (AppInfo), `1633-1657` (PlayList), `2071-2112` (PlayItem), `2146-2175` (Mark),
`2177-2353` (STN), `2687-2786` (entries and attributes). Cross-check: WB, LW `MPLS/*.md`.

### 3.1 Header (LB `_parse_header` :91-113)

| Offset | Size | Field | Value |
|---|---|---|---|
| 0 | 4 | `"MPLS"` | |
| 4 | 4 | `"0200"` | |
| 8 | 4 | PlayList_start_address | normally `0x3A` (58), right after AppInfo |
| 12 | 4 | PlayListMark_start_address | |
| 16 | 4 | ExtensionData_start_address | 0 |
| 20 | 20 | reserved (160 bits) | |
| 40 | 4+14 | AppInfoPlayList | |

### 3.2 AppInfoPlayList (LB `:52-89`; TSM `:1516-1543`)

| Bits | Field | Value / notes |
|---|---|---|
| 32 | length | **14** |
| 8 | reserved | |
| 8 | PlayList_playback_type | 1 = sequential, 2 = random, 3 = shuffle. **libbluray ignores 2 and 3** (no random/shuffle in `navigation.c`). Use 1. |
| 16 | playback_count if type is 2 or 3, otherwise reserved | 0 |
| 64 | UO_mask_table (§3.9) | all 0 = everything allowed |
| 1 | PlayList_random_access_flag | 0. Parsed, but not enforced by libbluray. |
| 1 | audio_mix_app_flag | tsMuxer writes 1 |
| 1 | lossless_may_bypass_mixer_flag | 0 |
| 1 | MVC_base_view_R_flag | 0 |
| 1 | SDR_conversion_notification_flag | 0 |
| 11 | reserved | |

### 3.3 PlayList (LB `_parse_playlist` :737-794)

| Bits | Field |
|---|---|
| 32 | length |
| 16 | reserved |
| 16 | number_of_PlayItems |
| 16 | number_of_SubPaths (0 for us) |
| ... | PlayItem[], then SubPath[] |

### 3.4 PlayItem (LB `_parse_playitem` :438-535)

| Bits | Field | Notes |
|---|---|---|
| 16 | length | **Must be >= 18, or the parse fails.** libbluray seeks to `pos+len` afterwards. |
| 8x5 | Clip_Information_file_name, e.g. `"00001"` | Used to open `CLIPINF/00001.clpi` and `STREAM/00001.m2ts`. |
| 8x4 | Clip_codec_identifier `"M2TS"` | Anything other than M2TS/FMTS is only logged. |
| 11 | reserved | |
| 1 | is_multi_angle | 0 |
| 4 | connection_condition | 1 = non-seamless, 5 = seamless with clean break, 6 = seamless. Other values are only logged. tsMuxer writes **1 for the first item and 6 for the rest**. For a non-seamless item libbluray looks up `start_pkt` from the EP map. |
| 8 | ref_to_STC_id | 0 |
| 32 | IN_time (45 kHz = PTS/2) | tsMuxer: `firstPts/2` |
| 32 | OUT_time (45 kHz) | tsMuxer: `lastPts/2` (the end of the last frame) |
| 64 | UO_mask_table (§3.9) | |
| 1 | PlayItem_random_access_flag | |
| 7 | reserved | |
| 8 | still_mode: 0 = none, 1 = time, 2 = infinite | LB `bluray.h:223-225`. At the end of the clip libbluray raises a still event (`bluray.c:2089-2099`). |
| 16 | still_time in seconds if still_mode is 1, otherwise reserved | |
| | *if is_multi_angle:* 8 number_of_angles, 6 reserved, 1 is_different_audios, 1 is_seamless_angle_change, then for each extra angle: name 5, codec 4, stc_id 8 | |
| ... | STN_table (§3.5) | |

The fixed part of a non-angle PlayItem is 2 + 32 bytes, followed by the STN_table.

### 3.5 STN_table (LB `_parse_stn` :214-410; TSM `:2177-2353`)

| Bits | Field |
|---|---|
| 16 | length (libbluray seeks to `pos+len`) |
| 16 | reserved (bit 15 is the SS Fixed_offset_during_PopUp_flag) |
| 8 | number_of_primary_video_stream_entries |
| 8 | number_of_primary_audio_stream_entries |
| 8 | number_of_PG_textST_stream_entries |
| 8 | number_of_IG_stream_entries |
| 8 | number_of_secondary_audio_stream_entries |
| 8 | number_of_secondary_video_stream_entries |
| 8 | number_of_PiP_PG_textST_stream_entries_plus |
| 8 | number_of_DolbyVision_video_stream_entries |
| 32 | reserved |
| | Each section is a list of stream_entry() + stream_attributes(), in this order: **video, audio, PG (+PiP PG), IG**, then secondary audio (+extra refs), secondary video (+extra refs), DV. |

Stream numbers are 1-based in table order, so PSR1/PSR2/PSR0 values index these lists.
**tsMuxer never writes IG entries.** Its count is hard-coded to 0, and it throws on non-PGS graphics
(`tsPacket.cpp:2223-2229, 2236`). An IG playlist therefore has to come from our own generator.

**stream_entry()** (LB `_parse_stream` :115-152; TSM `:2687-2723`). The total size is always 10 bytes:

| Bits | Field |
|---|---|
| 8 | length = **9** |
| 8 | stream_type: 1 = stream in the main-path clip, 2 = SubPath (subpath_id, subclip_id), 3/4 = SubPath (subpath_id) |
| type 1 | 16 PID, then 48 reserved |
| type 2 | 8 ref_to_SubPath_id, 8 ref_to_subClip_entry_id, 16 PID, 32 reserved |
| type 3/4 | 8 ref_to_SubPath_id, 16 PID, 40 reserved |

**stream_attributes()** (LB `:154-209`; TSM `:2754-2786`). The total size is 6 bytes for every type we use:

| coding_type | Layout after the coding_type byte (length = 5) |
|---|---|
| `0x1B` H.264/AVC (also `0x02` MPEG-2, `0xEA` VC-1) | 4 video_format, 4 frame_rate, then 24 reserved (HEVC `0x24` uses some of these for HDR) |
| `0x80` LPCM, `0x81` AC-3, `0x82` DTS, `0x83` TrueHD, `0x84` DD+, `0x85`/`0x86` DTS-HD | 4 audio_presentation_type, 4 sampling_frequency, then 24 = language code (ISO 639-2, e.g. `"eng"`) |
| `0x90` PG, **`0x91` IG** | 24 language code, then 8 reserved |
| `0x92` TextST | 8 character_code, then 24 language code |

Enums (LB `bdparse.h:23-83`):

- video_format: 1 = 480i ... 4 = 1080i, 5 = 720p, **6 = 1080p**
- frame_rate: **1 = 23.976**, 2 = 24, 3 = 25, 4 = 29.97, 6 = 50, 7 = 59.94
- audio_presentation_type: 1 = mono, **3 = stereo**, 6 = multichannel, 12 = combo
- sampling_frequency: **1 = 48 kHz**, 4 = 96, 5 = 192, 12 = 192 combo, 14 = 96 combo

**PIDs** (LB `decoders/hdmv_pids.h:24-56`):

| Stream | PID |
|---|---|
| video | `0x1011` |
| audio | `0x1100`-`0x111F` |
| PG | `0x1200`-`0x121F` |
| IG | **`0x1400`-`0x141F`** |
| TextST | `0x1800` |
| PMT | `0x0100` |
| PCR | `0x1001` |
| SIT | `0x001F` |

Example full STN for a menu PlayItem (1 video, 1 LPCM stereo audio, 1 IG):

```
STN len=0x003E, 00 00, 01 01 00 01 00 00 00 00, 00 00 00 00
  09 01 10 11 00 00 00 00 00 00 | 05 1B 61 00 00 00     (H.264 1080p 23.976)
  09 01 11 00 00 00 00 00 00 00 | 05 80 31 65 6E 67     (LPCM stereo 48k "eng")
  09 01 14 00 00 00 00 00 00 00 | 05 91 65 6E 67 00     (IG "eng")
```

The STN length is 14 + 3 x 16 = 62 (`0x3E`).

### 3.6 PlayListMark (LB `_parse_playlistmark` :692-735; TSM `:2146-2175`)

| Bits | Field |
|---|---|
| 32 | length = 2 + 14 x n |
| 16 | number_of_PlayList_marks |
| repeat n, 14 bytes each: | |
| 8 | reserved |
| 8 | mark_type: **1 = entry mark (chapter)**, 2 = link point (target of LinkMK only) |
| 16 | ref_to_PlayItem_id |
| 32 | mark_time_stamp (45 kHz, on the PlayItem's clip timeline, i.e. between IN_time and OUT_time) |
| 16 | entry_ES_PID: `0xFFFF` for entry marks (tsMuxer) |
| 32 | duration (45 kHz). tsMuxer writes 0, and libbluray then derives the chapter duration from the next mark (`navigation.c:604-623`). |

How libbluray uses marks:

- Chapters are the entry marks only, numbered 1..N. PSR5 is set to (current chapter + 1).
- `PlayPLatMark` and `LinkMK` index **all** marks, 0-based (`bluray.c:1931`, `mark_list`).
- An invalid `play_item_ref` is clamped to 0 and logged (`navigation.c:549-552`).
- The mark SPN is found through the CLPI EP map (`clpi_lookup_spn`).

Even without chapters, tsMuxer writes one mark at IN_time. **Always write at least one entry mark at
IN_time** so chapter 1 exists.

### 3.7 SubPath (only needed for out-of-mux IG/TextST; not planned)

Source: LB `:635-677` and `:544-627`.

SubPath:

- 32 length
- 8 reserved
- 8 SubPath_type (3 = IG menu, 4 = TextST, 5/6/7 = PiP, 8 = SS, 10 = DV)
- 15 reserved
- 1 is_repeat_SubPath
- 8 reserved
- 8 number_of_SubPlayItems

SubPlayItem:

- 16 length (must be >= 24)
- 5+4 clip name and codec
- 27 reserved
- 4 connection_condition
- 1 is_multi_clip
- 8 stc_id
- 32 IN
- 32 OUT
- 16 sync_PlayItem_id
- 32 sync_start_PTS

### 3.8 How the player uses MPLS fields

**Used:**

- clip name, codec "FMTS" vs "M2TS", stc_id, IN/OUT
- connection_condition (1 vs 5/6)
- still_mode/still_time, UO masks
- STN (PIDs, coding types, languages, counts)
- marks
- SubPath types 3 and 4 (preloaded)

Sources: `navigation.c:631-698`, `bluray.c:362-404, 2333-2434`.

**Ignored or informational:**

- playback_type 2/3 and playback_count
- random_access flags, audio_mix flags
- entry_ES_PID, mark duration (only used for chapter duration)
- multi-angle details beyond angle_count

### 3.9 UO_mask_table (64 bits). Same layout in MPLS AppInfo, PlayItem and the IG page.

Source: LB `bdnav/uo_mask.c:32-76`, `uo_mask_table.h`. 1 = the operation is **prohibited**.
The bit index counts from the MSB of the first byte.

| Bit | Operation | Bit | Operation |
|---|---|---|---|
| 0 | Menu Call | 17 | Move Right |
| 1 | Title Search | 18 | Select Button |
| 2 | Chapter Search | 19 | Activate Button |
| 3 | Time Search | 20 | Select And Activate |
| 4 | Skip to Next Point | 21 | Primary Audio Change |
| 5 | Skip back to Previous Point | 22 | reserved |
| 6 | Play FirstPlay | 23 | Angle Change |
| 7 | Stop | 24 | Popup On |
| 8 | Pause On | 25 | Popup Off |
| 9 | Pause Off | 26 | PG/TextST Enable/Disable |
| 10 | Still Off | 27 | PG/TextST Change |
| 11 | Forward Play | 28 | Secondary Video Enable/Disable |
| 12 | Backward Play | 29 | Secondary Video Change |
| 13 | Resume | 30 | Secondary Audio Enable/Disable |
| 14 | Move Up | 31 | Secondary Audio Change |
| 15 | Move Down | 32 | reserved |
| 16 | Move Left | 33 | PiP PG/TextST Change |
| | | 34-63 | reserved |

libbluray ORs the title (MOBJ flags), PlayItem and IG page masks together (`bluray.c:614-634`). Example:
to stop chapter skipping inside a menu clip, set bits 2, 4 and 5. A full byte-0 mask of `0x3C` prohibits
chapter search, time search, next and previous.

---

## 4. `BDMV/CLIPINF/xxxxx.clpi` (Clip Information)

Parser: LB `bdnav/clpi_parse.c`. Writer: TSM `tsPacket.cpp:491-1232` (`CLPIParser::compose` :1188-1232).
Cross-check: LW `CLPI/*.md`.

**A CLPI is mandatory for every clip.** If libbluray cannot load it, `start_pkt` and `end_pkt` are both 0 and
the clip plays nothing (`navigation.c:661-669`). tsMuxer writes CLPIs for the files it muxes. **We must write
our own CLPI for any m2ts we mux ourselves** (the IG menu clips).

### 4.1 Header (LB `_parse_header` :125-144; TSM `:1188-1205`)

| Offset | Size | Field | Typical value |
|---|---|---|---|
| 0 | 4 | `"HDMV"` | |
| 4 | 4 | `"0200"` | |
| 8 | 4 | SequenceInfo_start_address | `0xDC` |
| 12 | 4 | ProgramInfo_start_address | `0xF8` |
| 16 | 4 | CPI_start_address | |
| 20 | 4 | ClipMark_start_address | |
| 24 | 4 | ExtensionData_start_address | 0 (tsMuxer points at an empty 4-byte block, which is equivalent) |
| 28 | 12 | reserved | |
| 40 | | ClipInfo | libbluray seeks to 40 explicitly |

tsMuxer pads to a **32-bit boundary** after every block (`:1207-1228`).

### 4.2 ClipInfo (LB `_parse_clipinfo` :146-220; TSM `:708-728, 679-692`)

| Bits | Field | Value |
|---|---|---|
| 32 | length | **176** (`0xB0`) without ATC delta or font info |
| 16 | reserved | |
| 8 | Clip_stream_type | 1 (AV stream) |
| 8 | application_type | **1** = Main TS for a main-path Movie. Other values: 2 = time-based slideshow, 3 = browsable slideshow, 4/5 = sub-path, 6 = TextST sub-path (needs font info), 8 = MVC dependent. libbluray only acts on 6. |
| 31 | reserved | |
| 1 | is_ATC_delta | 0 |
| 32 | TS_recording_rate (**bytes/s**) | tsMuxer: 48,000,000/8 = **6,000,000** (`0x005B8D80`). Not used by libbluray. |
| 32 | number_of_source_packets | the m2ts size / 192. **Used** as the end-of-clip SPN. |
| 1024 | reserved (128 bytes) | |
| 16 | TS_type_info_block length | **30** (`0x1E`) |
| 8 | Validity_flags | `0x80` |
| 32 | Format_identifier | `"HDMV"` |
| 72 | Network_information | zeros |
| 128 | Stream_format_name | zeros |

ClipInfo ends at 40+4+176 = 220 = `0xDC`, so SequenceInfo starts at `0xDC`.

### 4.3 SequenceInfo (LB `_parse_sequence` :222-263; TSM `:752-774`)

| Bits | Field | Value |
|---|---|---|
| 32 | length | **22** for 1 ATC / 1 STC |
| 8 | reserved | |
| 8 | number_of_ATC_sequences | 1 |
| 32 | SPN_ATC_start | 0 |
| 8 | number_of_STC_sequences | 1 |
| 8 | offset_STC_id | 0 |
| 16 | PCR_PID | `0x1001` |
| 32 | SPN_STC_start | 0 (the SPN where this STC begins; libbluray uses it as the EP search start) |
| 32 | presentation_start_time (45 kHz) | first PTS / 2 |
| 32 | presentation_end_time (45 kHz) | last PTS / 2 (end of the last frame) |

The block ends at `0xDC`+4+22 = `0xF6`. Padding to 32 bits puts ProgramInfo at `0xF8`.

**Rule:** a clip must have one continuous STC (no PCR discontinuity) or the STC count/offsets must be
described here. Muxing each menu clip from scratch with a single STC keeps this trivial.

### 4.4 ProgramInfo (LB `_parse_program` :265-303, `_parse_stream_attr` :44-123; TSM `:626-667, 546-599`)

| Bits | Field | Value |
|---|---|---|
| 32 | length | |
| 8 | reserved | |
| 8 | number_of_program_sequences | 1 |
| 32 | SPN_program_sequence_start | 0 |
| 16 | program_map_PID | `0x0100` |
| 8 | number_of_streams_in_ps | |
| 8 | number_of_groups (reserved) | 0 |
| repeat for each stream: 16 stream_PID, then StreamCodingInfo | |

**StreamCodingInfo.** Each one is 1 length byte plus **21 bytes (length = `0x15`)**, so 24 bytes per
stream including the PID:

| coding_type | Bytes after coding_type (20) |
|---|---|
| video `0x1B` | 4 video_format, 4 frame_rate, 4 aspect_ratio (**2 = 4:3, 3 = 16:9**), 2 reserved, 1 cc_flag (libbluray calls it `oc_flag`), 1 reserved, 16 reserved/HDR (0), **ISRC 12 bytes**, 32 reserved |
| audio `0x80`-`0x86` | 4 presentation_type, 4 sampling_frequency, 24 language, ISRC 12, 32 reserved |
| PG `0x90` / **IG `0x91`** | 24 language, 8 reserved, ISRC 12, 32 reserved |
| TextST `0x92` | 8 char_code, 24 language, ISRC 12, 32 reserved |

tsMuxer writes ISRC as ASCII `"00" "000" "00" "00000"` (`tsPacket.cpp:499-505`). libbluray just copies the
12 bytes.

### 4.5 CPI / EP_map (LB `_parse_cpi` :375-415, `_parse_ep_map_stream` :315-373, lookup :446-557; TSM `:786-963`)

CPI:

| Bits | Field |
|---|---|
| 32 | length (0 means no CPI) |
| 12 | reserved |
| 4 | CPI_type = **1** (EP_map) |

The EP_map follows. All EP_map addresses are relative to **this point**, the byte after CPI_type:

| Bits | Field |
|---|---|
| 8 | reserved |
| 8 | number_of_stream_PID_entries (1: the video PID) |
| repeat for each entry, 12 bytes: 16 stream_PID, 10 reserved, 4 EP_stream_type (**1 = video**; tsMuxer uses 3 for audio-only clips), 16 number_of_EP_coarse_entries, 18 number_of_EP_fine_entries, 32 EP_map_for_one_stream_PID_start_address | |
| pad to 16 bits | |
| EP_map_for_one_stream_PID[k] | |

EP_map_for_one_stream_PID:

| Bits | Field |
|---|---|
| 32 | EP_fine_table_start_address (relative to the start of *this* EP_map_for_one_stream_PID) |
| repeat for each coarse entry, 8 bytes: 18 ref_to_EP_fine_id, 14 PTS_EP_coarse, 32 SPN_EP_coarse | |
| pad to 16 bits | |
| repeat for each fine entry, 4 bytes: 1 is_angle_change_point, 3 I_end_position_offset, 11 PTS_EP_fine, 17 SPN_EP_fine | |

**Encoding (verified against both the writer and the reader).** One EP_fine entry per random-access point,
i.e. each IDR/I picture that begins a GOP. PTS is the 33-bit 90 kHz PTS of that picture, and SPN is the
index of the source packet that carries the start of its PES packet.

- `PTS_EP_fine = (PTS >> 9) & 0x7FF`
- `SPN_EP_fine = SPN & 0x1FFFF`
- `PTS_EP_coarse = (PTS >> 19) & 0x3FFF`
- `SPN_EP_coarse = SPN` (all 32 bits)
- `ref_to_EP_fine_id` = the index of the first fine entry covered by that coarse entry.

  Sources: TSM `:875-896, 958-960`.

- tsMuxer starts a **new coarse entry** when `PTS>>19` changes or `SPN & 0xFFFE0000` changes (`:884-889`).
- The reader reconstructs PTS in 45 kHz as `((coarse & ~1) << 18) + (fine << 8)`, and SPN as
  `(coarse_SPN & ~0x1FFFF) + fine_SPN`. PTS bit 19 appears in both coarse and fine, so it is dropped from the
  coarse value (LB `clpi_parse.c:489-490, 555`).
- `I_end_position_offset` is the size class of the I picture, counted from the start SPN (TSM `:927-957`):
  - 0 = unknown
  - 1 = < 131072 bytes
  - 2 = < 262144
  - 3 = < 393216
  - 4 = < 589824
  - 5 = < 917504
  - 6 = < 1310720
  - 7 = larger
- libbluray **only uses `cpi.entry[0]`** ("assumes only one pid of interest", `:464-465`). Put the video PID
  first.
- A coarse `ref_to_EP_fine_id` >= num_fine is clamped and logged.
- With no EP entries, IN maps to SPN 0 and OUT to `number_of_source_packets` (`:457-472`). A short menu clip
  with an empty EP map would still play in libbluray. **Hardware players need valid EP maps for seeking and
  starting** (UNVERIFIED but standard), so always generate them.

### 4.6 ClipMark and ExtensionData

ClipMark is `length = 0` (4 zero bytes) (TSM `:972`). libbluray never parses it. ExtensionData: see §0.1.

### 4.7 How the player uses CLPI fields

**Used:**

- number_of_source_packets
- ATC/STC sequences (SPN_STC_start per stc_id)
- program streams (coding types and formats; used for stream info and aspect)
- EP_map entry[0]
- application_type == 6 (font info)

**Ignored:** TS_recording_rate, clip_stream_type, ISRC, TS_type_info contents, presentation times (beyond
info), ClipMark.

---

## 5. `BDMV/AUXDATA/sound.bdmv` (BCLK): button sounds

Parser: LB `bdnav/sound_parse.c:37-236`, `sound_parse.h`. No public writer was found; layout comes from the
parser only.

| Offset | Size | Field | Notes |
|---|---|---|---|
| 0 | 4 | `"BCLK"` | checked |
| 4 | 4 | `"0200"` | checked (the header parse uses `bdmv_parse_header`) |
| 8 | 4 | SoundData_start_address (absolute) | |
| 12 | 4 | ExtensionData_start_address | 0; parsed but unused |
| 16 | 24 | reserved | |
| 40 | 4 | length (of the sound index block) | **Must be >= 1** |
| 44 | 1 | reserved | |
| 45 | 1 | number_of_sound_entries | **Must be >= 1** (both checks, `:169-172`) |
| 46 | 10 x n | sound_entry[i] | |
| SoundData_start_address + offset[i] | | raw samples for sound i | |

sound_entry (10 bytes, `:56-96`):

| Bits | Field | Values understood by libbluray |
|---|---|---|
| 4 | channel_configuration | **1 = mono, 3 = stereo**. Others are logged and treated as mono. |
| 4 | sampling_frequency | **1 = 48 kHz**. Others are logged and treated as 48 kHz. |
| 2 | bits_per_sample | **1 = 16-bit**. Others are logged and treated as 16-bit. |
| 6 | reserved | |
| 32 | sound_data_start_offset (relative to SoundData_start_address) | |
| 32 | sound_data_length in **bytes** | libbluray divides by 2 x channels to get the frame count |

Sample data is **16-bit big-endian signed LPCM**, interleaved L/R for stereo (`bs_read(bs,16)` per sample,
`:118-120`). Sound ids referenced from IG buttons are 0-based indexes into this table. `0xFF` means "no sound"
(LB `bluray.c:972`).

**UNVERIFIED:**

- Whether hardware expects anything (e.g. a length word) at SoundData_start_address before the first sample.
  libbluray reads samples directly at `start + offset`.
- The maximum total size. A commonly quoted limit is 2 MB for all button sounds together.
- Whether the version must be `0200` or `0100`.

Recommended safe layout: put SoundData_start_address on a 4-byte boundary right after the index, with
offset[0] = 0 and offsets packed contiguously. Keep each sound short (< 1 s).

---

## 6. m2ts container rules a CLPI must agree with

These rules are also needed by our menu-clip muxer; see [interactive-graphics.md §7](interactive-graphics.md).

| Item | Rule | Source |
|---|---|---|
| Source packet | 192 bytes = 4-byte `TP_extra_header` + 188-byte TS packet | TSM `tsMuxer.h:98-102` |
| TP_extra_header | 2 bits copy_permission_indicator (0), then **30 bits arrival_time_stamp** (27 MHz clock, `ATS = PCR_27MHz & 0x3FFFFFFF`, interpolated per packet from the PCRs) | TSM `tsMuxer.h:98-102`, `tsMuxer.cpp:500-546` |
| Aligned unit | 6144 bytes = 32 source packets. **The file size must be a multiple of 6144.** tsMuxer pads with null packets (PID `0x1FFF`). libbluray reads in 6144-byte units and checks sync bytes. | TSM `tsMuxer.cpp:1196-1218`; LB `m2ts_demux.c:217-235` |
| SPN | Source packet number = byte offset / 192 | |
| PAT | PID 0. Program 0 maps to PID `0x001F` (SIT); program 1 maps to PMT `0x0100`. | TSM `tsMuxer.cpp:1134-1135` |
| SIT | PID `0x001F`. tsMuxer writes a fixed packet (`DefaultSitTableOne`). | TSM `tsMuxer.cpp:40-50, 1260-1275` |
| PMT | PID `0x0100`, PCR PID `0x1001`. program_info carries the HDMV registration descriptor (`05 04 'H' 'D' 'M' 'V'`) and the copy control descriptor (`88 04 0F FF FC FC`). One ES entry per stream with the stream_type from §3.5 (`0x1B`, `0x80`/`0x81`, `0x90`, **`0x91`**). | TSM `tsPacket.cpp:375-489` |
| PES stream_id | video `0xE0`; LPCM/PG/IG use **`0xBD` (private_stream_1)**. AC-3/DTS have internal ids below `0xBA`, and these are rewritten to `0xBD`, or to `0xFD` (extended) when "new-style audio PES" is enabled. | TSM `tsMuxer.cpp:239-259, 1015-1022`, `tsPacket.h:44-55` |
| Mux rate | Main TS <= 48 Mbit/s (`MAX_MAIN_MUXER_RATE`) | TSM `iso_writer.h:24` |

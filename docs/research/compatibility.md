# Playback compatibility: BDMV on BD-R

Status: research, 2026-12-02. Labels: MANDATORY / RECOMMENDED / UNVERIFIED / forum-grade.

## 1. Is BDMV on BD-R a "real" format? Yes.
- BDA **BD-RE Part 3 v3.0 / BD-R Part 3 v2.0, the "BDMV Recording specification"**, defines recording and playback of BDMV content on BD-RE and BD-R media. It is "oriented to personal PC-based BDMV authoring" and "allows both HDMV and BD-J interactivity and all audio visual streams used in BD-ROM Part3" (BDA white paper BD-RE Part 3 v3.0, July 2010, §2-2.1). BDMV on BD-R is covered by that spec since September 2006 (Wikipedia).
- **AACS is not needed on a self-burned BD-R.** Unencrypted BDMV on BD-R is the normal case for PC authoring. AACS "Prepared Video" (aacsla.com) is an *optional* scheme for protected recordable distribution. libbluray treats a disc as AACS-protected only if `AACS/Unit_Key_RO.inf` exists (`src/libbluray/disc/aacs.c`). **Do not create an AACS directory.** An empty or bogus one makes software players attempt decryption.
- **Pressed BD-ROM is different:** replicators require AACS and a ROM Mark for pressed discs. Not relevant to BD-R. If the project later goes to replication, budget for AACS licensing.

## 2. Structural pitfalls that break hardware playback
| Pitfall | Rule | Basis |
|---|---|---|
| Wrong file system | **UDF 2.50** for BDMV. BD-R may also use 2.60 (pseudo-overwrite), but some players, notably early PS3 firmware, are reported to fail on 2.60 | BDA File System white paper (UDF 2.5 for BD). Wikipedia: BD-R can use 2.50 or 2.60. PS3/2.60 reports are forum-grade, UNVERIFIED. **Use 2.50** (tsMuxer ISO writer emits 2.50) |
| Disc not closed | Finalize/close the BD-R session | RECOMMENDED |
| Directory layout | `BDMV/{index.bdmv, MovieObject.bdmv, PLAYLIST, CLIPINF, STREAM, AUXDATA, BACKUP{index.bdmv, MovieObject.bdmv, PLAYLIST, CLIPINF}}` and `CERTIFICATE/BACKUP` | **BACKUP copies are MANDATORY.** libbluray falls back to `BDMV/BACKUP/*` when a primary file fails (`index_parse.c:317`, `mpls_parse.c:1181`, `clpi_parse.c:879`, `mobj_parse.c:233`). tsMuxer always creates `BACKUP`, `CERTIFICATE/BACKUP` and `AUXDATA` (`blurayHelper.cpp`). Keep `CERTIFICATE` even if empty: some players reportedly reject discs without it (forum-grade) |
| File names | 5-digit decimal, uppercase extensions in the canonical form: `00000.m2ts`, `00000.clpi`, `00000.mpls`; dirs uppercase; sound file `AUXDATA/sound.bdmv` | MANDATORY naming (BD-ROM AV white paper §2, "zzzzz.m2ts"). Do not write a Joliet/ISO9660-only image |
| M2TS integrity | 192-byte source packets in 6144-byte aligned units, ≤ 48 Mb/s | MANDATORY (white paper §3.1) |
| Codec level violations | H.264 High@4.1, ≤ 40 Mb/s, slices, GOP, refs: see `video-encoding.md` | Players may stutter, drop or refuse. The PS3 is lenient; some Sony/Panasonic standalones are strict (forum-grade) |
| Illegal format combos | e.g. 720p29.97, 1080p29.97, 480p primary | Many players show nothing or the wrong cadence. See the video doc |
| AACS folder present but bogus | omit entirely | libbluray logic above |
| Region coding | BD has no region field in index.bdmv. Region checks are *program logic* (HDMV commands reading PSR20, or BD-J code). **Region-free = simply author no region-check commands** | Wikipedia: content providers do not have to use region codes, and checks are done by player software. PSR20 = player region (libbluray register docs, UNVERIFIED cite) |
| BD-J dependency | **Avoid BD-J. Use HDMV (IG) menus only.** BD-J needs a Java runtime in software players, a CERTIFICATE `id.bdmv`/signing for some features, and slower start-up | RECOMMENDED |
| File timestamps | Odd or future timestamps have been blamed for rare failures. Use sane current times (do not use tsMuxer `--constant-iso-hdr` for release) | UNVERIFIED (forum lore); tsMuxer docs say `--constant-iso-hdr` is for testing |
| Disc media | BD-R SL, HTL type (not LTH), reputable brand (Verbatim/MKM, Panasonic). Burn at moderate speed (4x-6x). Verify after burn | RECOMMENDED (forum-grade; LTH dye discs have poorer player compatibility) |
| BD-RE v1.0 / BD-R XL | not supported by PS4/PS5 (and many players) | Sony support page |

## 3. Per-platform notes
| Platform | BD-R BDMV | Menus | Notes |
|---|---|---|---|
| **Standalone BD players** | Most players from about 2008 on support BD-R/RE BDMV (spec above). Check the manual for "BD-R/RE (BDMV)" | HDMV and BD-J (Profile 1.1/2.0) | Test at least one Sony and one Panasonic/LG. Older Profile 1.0 players lack BONUSVIEW (irrelevant if we avoid secondary streams) |
| **PS3** | BD-ROM, BD-R and BD-RE are playable. BD-RE ver.1.0 is not (Sony JP PS3 disc page) | HDMV + BD-J (Profile 2.0) | Generally lenient. Prefer UDF 2.50 (2.60 issues are forum-grade) |
| **PS4** | "BD-R/RE (BDAV, BDMV)" supported. Not supported: BD-RE ver.1.0, BD-R/RE XL (Sony support) | HDMV + BD-J | Disc playback must be **enabled online once**. Afterwards it is offline |
| **PS5 (disc model / with drive)** | Same list as PS4: BD-R/RE (BDAV, BDMV) supported, BD-RE 1.0 and XL not (Sony support) | HDMV + BD-J | Digital Edition consoles need the external drive |
| **Xbox One S/X, Series X** | Xbox One S gained BD-R/BD-RE support in a Nov 2016 update (news reports: GameSpot, Windows Central). Series X support for BD-R is **UNVERIFIED** (no official page found; user reports say yes) | Blu-ray Player app: HDMV + BD-J (UNVERIFIED) | Requires the free "Blu-ray Player" app. The original Xbox One reportedly did not play BD-R at launch (Digital Digest 2013) |
| **VLC (libbluray)** | Reads BDMV folders, ISOs and discs. No AACS needed for unencrypted discs | **HDMV menus supported** (libbluray: "navigation, playlist parsing, menus and BD-J"; IG rendering, pop-up and sound effects in ChangeLog). **BD-J needs a Java runtime plus the `libbluray-j2se-<ver>.jar`** (`bdj.c`: searches `LIBBLURAY_CP` and standard paths, and fails with "…jar not found") | Good reference for HDMV menu debugging (`LIBBLURAY_DEBUG_MASK`). VLC's menu UX is less polished than hardware |
| **CyberLink PowerDVD** | Plays BDMV folders, ISOs and BD-R | Full HDMV + BD-J | Commercial; the closest PC analogue to a standalone player (UNVERIFIED for current versions) |
| **MPC-HC / MPC-BE** | Opens `index.bdmv`/MPLS | **No disc menus.** Plays playlists directly | Useful for checking streams and chapters, not navigation |
| **Kodi** | Uses libbluray | HDMV menus supported. BD-J limited/needs Java on desktop (UNVERIFIED) | Kodi setting "Blu-ray playback mode" (show simplified menu, play main movie, show disc menu) (UNVERIFIED wording) |

## 4. Test matrix (recommended minimum before release)
1. BDInfo scan of the image: formats, bitrates, chapters, no errors.
2. VLC + libbluray: menu navigation, every button, pop-up, audio/subtitle switching, chapter skip.
3. A burned BD-R on: PS3 or PS4/PS5, one Sony standalone, one non-Sony standalone (LG/Panasonic/Samsung), and an Xbox if available.
4. On each: first-play behaviour, top menu, pop-up during each film, resume, chapter skip across all marks, audio and subtitle selection, end-of-title return to menu.

## 5. Constraints that drive architecture
1. HDMV-only navigation (IG menus), no BD-J.
2. UDF 2.50 image with BACKUP and CERTIFICATE dirs, no AACS dir, no region logic.
3. Standard canonical naming (tsMuxer and authoring tool defaults).
4. Strict spec-legal stream formats (strict standalones are the limiting platform, not the consoles).

# Research references

All sources were retrieved on 2026-12-02. Local copies are in `library/files/`; see `library/INDEX.md`.
Other research passes may add their own sections below.

## BDMV database files, HDMV navigation, Interactive Graphics

Used by [bdmv-file-formats.md](bdmv-file-formats.md), [hdmv-navigation.md](hdmv-navigation.md) and
[interactive-graphics.md](interactive-graphics.md).

### libbluray

- **Author/org:** VideoLAN project
- **URL:** https://code.videolan.org/videolan/libbluray.git
- **Local copy:** `library/files/libbluray/`
- **Version:** commit `9a9f9c7c10c911dcf5bb95548947b5047c72159d` (2026-12-01, "Release 1.5.2")
- **License:** LGPL-2.1-or-later. Redistributable, but we only read it and copy no code.
- **Summary:** An open-source Blu-ray playback library. It contains parsers for INDX, MOBJ, MPLS, CLPI and
  BCLK, a full HDMV virtual machine, PSR handling, PG/IG segment decoders, an IG graphics controller and an
  m2ts demuxer.
- **Relevance:** **Primary source.** It is the de facto reference for which fields a player reads and checks,
  and for how navigation commands and menus behave. All "checked/ignored" statements in our docs come from it.

### tsMuxer

- **Author/org:** Roman Vasilenko (original); justdan96 and contributors
- **URL:** https://github.com/justdan96/tsMuxer
- **Local copy:** `library/files/tsMuxer/`
- **Version:** commit `c6b1186209e42c877052e762c9185f3226ef8ea2` (2025-04-21)
- **License:** Apache-2.0
- **Summary:** A BD/AVCHD muxer and authoring tool. It writes index.bdmv, MovieObject.bdmv, MPLS, CLPI (with
  EP_map) and m2ts (ATS, PAT/PMT/SIT, 6144-byte alignment).
- **Relevance:** The reference *writer*, and our tool for muxing the feature films. It gives proven byte
  layouts and EP_map encoding. Limitation: it has no IG support.

### lw/BluRay wiki

- **Author/org:** lw (GitHub user) and contributors
- **URL:** https://github.com/lw/BluRay/wiki (cloned from https://github.com/lw/BluRay.wiki.git)
- **Local copy:** `library/files/lw-bluray-wiki/`
- **Version:** commit `9d07b292dc017f7babdc3df8dbc2afc19ceca50d` (2026-03-03)
- **License:** none stated (UNVERIFIED). Use it for reference only; do not redistribute.
- **Summary:** A community syntax description of INDX, MOBJ, MPLS, CLPI, UO_mask_table, ExtensionData and
  m2ts.
- **Relevance:** Field-name cross-check against libbluray.

### lw/BluRay (code)

- **Author/org:** lw
- **URL:** https://github.com/lw/BluRay
- **Local copy:** `library/files/lw-bluray/`
- **Version:** commit `9d8f81011c862d0045389085908a41098cbbb67f` (2011-02-22)
- **License:** GPL-3.0
- **Summary:** A Vala sample parser for BDMV files.
- **Relevance:** Secondary cross-check. We copy no code because of GPL.

### BDSup2Sub

- **Author/org:** 0xdeadbeef (original); Miklos Juhasz (port)
- **URL:** https://github.com/mjuhasz/BDSup2Sub
- **Local copy:** `library/files/bdsup2sub/`
- **Version:** commit `b7d1c7dab0c55cd09d2499ac3b861efb28a0c3fc` (2013-12-28)
- **License:** Apache-2.0 / LGPL-3.0 texts are included in the repo
- **Summary:** A PGS (SUP) reader and writer in Java. `SupBDWriter.java` is a working RLE encoder and ODS
  fragmenter.
- **Relevance:** The only open *encoder* for the PDS/ODS/RLE/END segments shared by PG and IG.

### FFmpeg PGS decoder and SUP muxer/demuxer

- **Author/org:** FFmpeg developers
- **URL:** https://github.com/FFmpeg/FFmpeg. Files: `libavcodec/pgssubdec.c`, `libavformat/supdec.c`,
  `libavformat/supenc.c`
- **Local copy:** `library/files/ffmpeg-pgs/`
- **Version:** master `b43823c32ee7dced4a6775a842af9e9360009dd5`
- **License:** LGPL-2.1-or-later
- **Summary:** Decodes PGS segments, RLE and palettes (YCrCb order, BT.709 for HD).
- **Relevance:** An independent cross-check of the RLE and PDS layout.

### Wikibooks "User:Bdinfo/mpls"

- **Author/org:** Wikibooks user Bdinfo
- **URL:** https://en.wikibooks.org/wiki/User:Bdinfo/mpls
- **Local copy:** `library/files/wikibooks-bdinfo/mpls.wiki`
- **Version:** revid 4668273 (2026-09-03)
- **License:** CC BY-SA
- **Summary:** MPLS syntax tables.
- **Relevance:** Cross-check of the MPLS layout and its conventions (big-endian).

### US 7,672,570 B2

- **Author/org:** Matsushita/Panasonic
- **URL:** https://patents.google.com/patent/US7672570B2/en
- **Local copy:** `library/files/patents/US7672570B2.*`
- **Version:** granted patent
- **License:** public document
- **Summary:** Interactive Graphics stream: the ICS, page and button syntax and semantics (neighbor info,
  default buttons, timeouts), and the IG decoder model.
- **Relevance:** The only public source for IG field *semantics*. It uses older 8-bit button ids.

### US 7,660,511 B2

- **Author/org:** Matsushita/Panasonic
- **URL:** https://patents.google.com/patent/US7660511B2/en
- **Local copy:** `library/files/patents/US7660511B2.*`
- **Version:** granted patent
- **License:** public document
- **Summary:** Playlist marks; display set structure (ICS/PDS/ODS/END).
- **Relevance:** Ordering of the DS and the semantics of marks.

### US 7,881,589 B2

- **Author/org:** Matsushita/Panasonic
- **URL:** https://patents.google.com/patent/US7881589B2/en
- **Local copy:** `library/files/patents/US7881589B2.*`
- **Version:** granted patent
- **License:** public document
- **Summary:** "Playback apparatus, program, playback method" (Panasonic BD-ROM family). Only skimmed.
- **Relevance:** Background only. Nothing in our docs relies on it alone.

### US 8,559,787 B2

- **Author/org:** Panasonic
- **URL:** https://patents.google.com/patent/US8559787B2/en
- **Local copy:** `library/files/patents/US8559787B2.*`
- **Version:** granted patent
- **License:** public document
- **Summary:** "Recording method and recording medium playback system" (Panasonic BD-ROM family). Only skimmed.
- **Relevance:** Background only.

### US 2010/0008647 A1

- **Author/org:** Sony
- **URL:** https://patents.google.com/patent/US20100008647A1/en
- **Local copy:** `library/files/patents/US20100008647A1.*`
- **Version:** application publication
- **License:** public document
- **Summary:** Recording-side (AVCHD/BDAV) MPLS/CLPI syntax, including CPI/EP_map.
- **Relevance:** Cross-check of the MPLS/CLPI layout.

### Blu-ray Disc Association white paper / BD-ROM Part 3 spec

- **Author/org:** Blu-ray Disc Association (BDA)
- **URL:** https://blu-raydisc.info/format-spec/rom2-spec.php (licensing page). An unofficial copy exists
  at https://www.scribd.com/doc/84396834/blu-ray.
- **Version:** n/a
- **License:** proprietary/licensed
- **Status:** **Not obtained.** blu-raydisc.com timed out, the blu-raydisc.info white-paper URLs returned 404,
  and the Scribd copy was not downloaded.
- **Relevance:** This is the normative source. Everything we could not derive from the open sources above is
  marked UNVERIFIED in our docs.

## Video/audio encoding, subtitles, capacity, compatibility (added by the compression/compatibility research pass, 2026-12-02)

Used by [video-encoding.md](video-encoding.md), [audio-encoding.md](audio-encoding.md), [subtitles.md](subtitles.md),
[disc-capacity.md](disc-capacity.md) and [compatibility.md](compatibility.md). The libbluray and tsMuxer clones listed above are also
primary sources for these docs (tsMuxer `iso_writer.h`/`iso_writer.cpp`, `tsPacket.cpp`, `h264StreamReader.cpp`,
`metaDemuxer.cpp`, `textSubtitles.cpp`, `blurayHelper.cpp`, `docs/USAGE.md`; libbluray `sound_parse.c`, `aacs.c`, `bdj/bdj.c`,
and the BACKUP fallbacks in the `*_parse.c` files).

### BDA white paper: "Blu-ray Disc Read-Only Format, Audio Visual Application Format Specifications for BD-ROM", version 2.5 (2011-07)
- **Author/org:** Blu-ray Disc Association
- **URL:** https://web.archive.org/web/20151028131505/http://www.blu-raydisc.com/assets/Downloadablefile/BD-ROM-AV-WhitePaper_110712.pdf
  (version 2.4, July 2010: https://web.archive.org/web/20210910110114/http://www.blu-raydisc.com/assets/Downloadablefile/BD-ROM_Audio_Visual_Application_Format_Specifications-18780.pdf)
- **Retrieved:** 2026-12-02 via the Wayback Machine. The original blu-raydisc.com site is offline.
- **License:** BDA proprietary. "may not be used, copied or distributed without the written permission", so **no local copy is kept**.
- **Summary:** Covers the BDAV TS structure (192-byte source packets, 6144-byte aligned units, 48 Mb/s max mux) and the elementary stream
  types. Fig. 3-3 is the primary video table (codecs MPEG-2 MP@HL/ML, AVC HP@4.1/4.0, VC-1 AP@L3/L2; 40 Mb/s;
  1080 59.94i/50i/24p/23.976p; 720p 59.94/50/24/23.976; 480 59.94i only; 576 50i only). It also lists the secondary video formats
  (480p24/23.976), the primary and secondary audio tables, and the PG/IG/TextST plane sizes.
- **Relevance:** **Primary source** for the MANDATORY format tables in the video and audio docs.

### BDA white paper: "Blu-ray Disc Rewritable Format, Audio Visual Application Format Specifications for BD-RE Version 3.0" (2010-07)
- **Author/org:** Blu-ray Disc Association
- **URL:** https://web.archive.org/web/20130313161906/http://www.blu-raydisc.com/Assets/Downloadablefile/BD-RE_Part3_V3.0_WhitePaper-18193.pdf
- **Retrieved:** 2026-12-02 (Wayback). **License:** BDA proprietary, no local copy.
- **Summary:** Defines the "BDMV Recording specification" for BD-RE and BD-R, aimed at PC-based BDMV authoring, with HDMV and BD-J and all
  BD-ROM Part 3 streams.
- **Relevance:** Establishes that BDMV on BD-R is a spec-defined format (compatibility.md).

### BDA white papers: BD-ROM physical format (2007-03), BD-R physical format, file system (UDF)
- **URLs:** https://web.archive.org/web/20110708073320/http://www.blu-raydisc.com/Assets/Downloadablefile/BD-ROMwhitepaper20070308-15270.pdf ;
  https://web.archive.org/web/20101230061819/http://blu-raydisc.com/Assets/Downloadablefile/BD-R_physical_specifications-18326.pdf ;
  https://web.archive.org/web/20090124085517/http://www.blu-raydisc.com:80/Assets/Downloadablefile/3_filesystem-15265.pdf
- **Retrieved:** 2026-12-02 (Wayback). **License:** BDA proprietary, no local copy.
- **Summary:** SL user capacity is 25.025 GB (Table 2-1). BD-R SL is 25 GB class. "Blu-ray specifies the use of UDF 2.5".
- **Relevance:** disc-capacity.md, compatibility.md.

### x264 source (CLI and encoder)
- **Author/org:** x264 project (VideoLAN)
- **URL:** https://code.videolan.org/videolan/x264 (files `x264.c`, `encoder/encoder.c`, `encoder/ratecontrol.c`, `encoder/set.c`, `common/base.c`)
- **Local copy:** `library/files/x264/` (single files, `/` replaced by `_`)
- **Version:** master at commit `0480cb05fa188d37ae87e8f4fd8f1aea3711f7ee` (2025-09-10)
- **License:** GPL-2.0-or-later
- **Summary:** Exactly what `--bluray-compat` enforces: b-pyramid strict, ≤ 3 B-frames, AUD, NAL-HRD ≥ vbr, ref/DPB ≤ 6, keyint_min 1,
  weightp ≤ 1, no intra-refresh or slice-max, minCR 4, B refs within the mini-GOP. Also how `--pulldown` (a CLI-only feature) sets the timebase
  (fps×factor), the `--fake-interlaced` help text, and the VUI timing.
- **Relevance:** **Primary source** for the encoder settings in video-encoding.md.

### x264bluray.com: "Authoring a professional Blu-ray Disc with x264" (archived)
- **Author/org:** Kieran Kunhya et al. (x264 developers); site states Criterion compliance testing and GDMX Eclipse verification
- **URL:** https://web.archive.org/web/2022/http://www.x264bluray.com/ (subpages `/home/1080i`, `/home/1080i-p` [1080p], `/home/720p-encoding`,
  `/home/480i-ntsc`, `/home/480p-ntsc`, `/advanced-features/chapters`)
- **Retrieved:** 2026-12-02 (Wayback; the live site no longer resolves). **License:** none stated, no local copy.
- **Summary:** Per-format x264 command lines: 1080p24 (no open-gop), 1080p25/29.97 fake-interlaced + pic-struct, 1080i tff, 720p25/29.97
  `--pulldown double`, 480i `--bff` with SAR 40:33 or 10:11, 480p23.976 primary via `--pulldown 32 --fake-interlaced`, 480p29.97 secondary
  only. All use vbv 40000/30000, level 4.1, slices 4. Chapters are forced through a qpfile.
- **Relevance:** Forum-grade but industry-validated practice. It is the basis of our command lines.

### Doom9 forum thread "x264 Blu-ray compliance" (posts 2010)
- **URL:** https://forum.doom9.org/showthread.php?p=1493513
- **Retrieved:** 2026-12-02. **License:** forum content, no local copy.
- **Summary:** VBV buffer ≤ 1 s and bufsize ≤ maxrate (sneaker_ger). "SAR is MANDATORY" and "output raw .264 for tsMuxeR" (shon3i).
  Some HRD settings are not exposed through libx264 wrappers (Dark Shikari).
- **Relevance:** Forum-grade corroboration.

### FFmpeg documentation: ffmpeg, codecs
- **Author/org:** FFmpeg project
- **URLs:** https://ffmpeg.org/ffmpeg.html (`-force_key_frames`) ; https://ffmpeg.org/ffmpeg-codecs.html (AC-3 encoder options)
- **Retrieved:** 2026-12-02. **Version:** live docs (git master). **License:** LGPL/GPL docs, no local copy.
- **Summary:** `-force_key_frames` rounds to the encoder timebase and forces the first frame at or after the time. `ac3` is floating point and
  `ac3_fixed` is integer. `dialnorm` takes −31…−1, default −31. Also `dsur_mode`, `room_type`, `per_frame_metadata`.
- **Relevance:** audio-encoding.md and the chapter keyframe method.

### Wikipedia: "Blu-ray"
- **URL:** https://en.wikipedia.org/wiki/Blu-ray
- **Retrieved:** 2026-12-02. **License:** CC BY-SA 4.0. Not stored.
- **Summary:** Audio decoder requirements (LPCM, AC-3 and DTS mandatory; DD+, TrueHD and DTS-HD optional), 48 Mb/s A+V and 40 Mb/s video.
  BD-R can use UDF 2.50/2.60. Capacity is 25,025,314,816 bytes. Region checks are done in player software and content need not be coded.
- **Relevance:** Secondary source. It fills in the mandatory/optional audio status that the BDA white paper does not state.

### Sony Interactive Entertainment: "How to play video and music from discs and USB drives on PlayStation"
- **URL:** https://www.playstation.com/en-us/support/hardware/play-video-music-discs-usb-drives/
- **Retrieved:** 2026-12-02. **License:** proprietary web page, not stored.
- **Summary:** PS5 and PS4 support BD-ROM and BD-R/RE (BDAV, BDMV). Not supported: CD, BD-RE ver.1.0, BD-R/RE XL. PS4 needs a one-time
  online enable of disc playback.
- **Relevance:** compatibility.md (official vendor statement).

### Sony (Japan): "PlayStation 3 で再生できるディスクの種類"
- **URL:** https://www.playstation.com/ja-jp/support/hardware/ps3-discs-support/
- **Retrieved:** 2026-12-02 (via search summary; not fetched in full). **License:** proprietary.
- **Summary:** PS3 plays BD-ROM, BD-R and BD-RE. BD-RE ver.1.0 is not supported.
- **Relevance:** compatibility.md.

### Xbox One S BD-R/BD-RE support (news, 2016)
- **URLs:** https://www.gamespot.com/articles/xbox-one-s-update-adds-new-blu-ray-functionality/1100-6445048/ ;
  https://www.windowscentral.com/xbox-one-s-getting-support-re-writable-blu-ray-discs ;
  https://www.digital-digest.com/news-63808-Xbox-One-Doesnt-Support-BD-Rs-Has-50Hz-Framerate-Issues.html (2013)
- **Retrieved:** 2026-12-02 (search summaries). **License:** proprietary.
- **Summary:** BD-R/RE support was added to the Xbox One S in Nov 2016. The original Xbox One lacked it at launch. No official Series X|S statement
  was found.
- **Relevance:** compatibility.md (secondary source; Series X is UNVERIFIED).

### VideoLAN: libbluray developer page
- **URL:** https://www.videolan.org/developers/libbluray.html
- **Retrieved:** 2026-12-02. **License:** web page, not stored.
- **Summary:** "integrates navigation, playlist parsing, menus and BD-J". Latest release listed is 1.5.0 (the clone is at 1.5.2).
- **Relevance:** compatibility.md.

### AACS LA: "AACS Specification, BD Prepared Video Book" (Final 0.953)
- **URL:** https://aacsla.com/wp-content/uploads/2019/02/AACS_Spec_BD_Prepared_Final_0.953.pdf
- **Retrieved:** 2026-12-02 (identified via search; not downloaded). **License:** AACS LA proprietary.
- **Summary:** The optional AACS scheme for protected content on recordable BD.
- **Relevance:** Supports "BD-R needs no AACS": AACS on BD-R is an optional, separately licensed scheme.

### Dolby: "A Guide to Dolby Metadata"; ATSC A/85 (loudness)
- **URLs:** https://files.helpdocs.io/ooa6cyzgdv/other/1599609220691/18-metadata-guide.pdf (third-party-hosted copy, UNVERIFIED as current) ;
  https://www.atsc.org/wp-content/uploads/2025/06/A85-2013-with-Corrigendum-No-1.pdf
- **Retrieved:** 2026-12-02 (identified via search; not downloaded). **License:** proprietary / ATSC.
- **Summary:** dialnorm is the long-term dialogue level on a −1…−31 scale, and the decoder attenuates to the reference level. A/85 covers how to measure it.
- **Relevance:** audio-encoding.md (dialnorm setting).

### Tools referenced (not stored)
- Subtitle Edit: https://github.com/SubtitleEdit/subtitleedit (GPL-3.0). Blu-ray SUP and BDN XML export.
- BDInfo: https://github.com/UniqProject/BDInfo (LGPL-2.1). Windows; version 0.7.5.6 was used for the research.
- ISO 639-2 code list (Library of Congress): https://www.loc.gov/standards/iso639-2/php/code_list.php
- EBU R 95 (safe areas): https://tech.ebu.ch/publications/r095

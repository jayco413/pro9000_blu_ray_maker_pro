# Reference library index

Downloaded references live in `library/files/` (gitignored). One entry per download: path, source URL, retrieval
date, version, license. Citation details and summaries: `docs/research/references.md`.

This file is an index of links and citations only. Nothing under `library/files/` is committed or distributed with
this repository; fetch a reference yourself from its source URL if you need a local copy, under its own license.

## BDMV / HDMV navigation / Interactive Graphics (added by the Blu-ray format research pass, 2026-12-02)

| Path (under `library/files/`) | Source URL | Retrieved | Version | License |
|---|---|---|---|---|
| `libbluray/` (full git clone) | https://code.videolan.org/videolan/libbluray.git | 2026-12-02 | commit `9a9f9c7c10c911dcf5bb95548947b5047c72159d` (2026-12-01, "Release 1.5.2") | LGPL-2.1-or-later |
| `tsMuxer/` (full git clone) | https://github.com/justdan96/tsMuxer | 2026-12-02 | commit `c6b1186209e42c877052e762c9185f3226ef8ea2` (2025-04-21) | Apache-2.0 |
| `lw-bluray-wiki/` (git clone of the GitHub wiki) | https://github.com/lw/BluRay.wiki.git | 2026-12-02 | commit `9d07b292dc017f7babdc3df8dbc2afc19ceca50d` (2026-03-03) | none stated (UNVERIFIED) |
| `lw-bluray/` (git clone) | https://github.com/lw/BluRay | 2026-12-02 | commit `9d8f81011c862d0045389085908a41098cbbb67f` (2011-02-22) | GPL-3.0 (`COPYING`) |
| `bdsup2sub/` (git clone) | https://github.com/mjuhasz/BDSup2Sub | 2026-12-02 | commit `b7d1c7dab0c55cd09d2499ac3b861efb28a0c3fc` (2013-12-28) | Apache-2.0 + LGPL-3.0 texts in repo |
| `ffmpeg-pgs/pgssubdec.c`, `supdec.c`, `supenc.c` | https://github.com/FFmpeg/FFmpeg (`libavcodec/pgssubdec.c`, `libavformat/supdec.c`, `libavformat/supenc.c`) | 2026-12-02 | master `b43823c32ee7dced4a6775a842af9e9360009dd5` | LGPL-2.1-or-later |
| `wikibooks-bdinfo/mpls.wiki` | https://en.wikibooks.org/wiki/User:Bdinfo/mpls | 2026-12-02 | revid 4668273 (2026-09-03) | CC BY-SA |
| `patents/US7672570B2.{html,pdf,txt}` | https://patents.google.com/patent/US7672570B2/en | 2026-12-02 | granted patent | public patent document |
| `patents/US7660511B2.{html,pdf,txt}` | https://patents.google.com/patent/US7660511B2/en | 2026-12-02 | granted patent | public patent document |
| `patents/US7881589B2.{html,pdf,txt}` | https://patents.google.com/patent/US7881589B2/en | 2026-12-02 | granted patent | public patent document |
| `patents/US8559787B2.{html,pdf,txt}` | https://patents.google.com/patent/US8559787B2/en | 2026-12-02 | granted patent | public patent document |
| `patents/US20100008647A1.{html,pdf,txt}` | https://patents.google.com/patent/US20100008647A1/en | 2026-12-02 | application publication | public patent document |

`.txt` files next to the patent PDFs are text extractions made locally, so that line numbers can be cited.

Not obtainable: BDA "Blu-ray Disc Read-Only Format" white papers (blu-raydisc.com timed out; blu-raydisc.info
URLs returned 404; only a Scribd copy exists, not downloaded) and the licensed BD-ROM Part 3 specification.

## Video/audio encoding and compatibility (added by the compression/compatibility research pass, 2026-12-02)

| Path (under `library/files/`) | Source URL | Retrieved | Version | License |
|---|---|---|---|---|
| `x264/x264.c`, `x264/encoder_encoder.c`, `x264/encoder_ratecontrol.c`, `x264/encoder_set.c`, `x264/common_base.c` | https://code.videolan.org/videolan/x264/-/raw/master/{x264.c, encoder/encoder.c, encoder/ratecontrol.c, encoder/set.c, common/base.c} | 2026-12-02 | master, commit `0480cb05fa188d37ae87e8f4fd8f1aea3711f7ee` (2025-09-10) | GPL-2.0-or-later |

BDA white papers (BD-ROM AV v2.4/v2.5, BD-RE Part 3 v3.0, physical and file system) **are** retrievable via the Wayback Machine (URLs
in `docs/research/references.md`). They are **not stored**, because their notice forbids copying or distribution without BDA permission.
The x264bluray.com guides (archived) carry no license, so they are not stored either.

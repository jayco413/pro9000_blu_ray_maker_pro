# BD-25 capacity and bitrate budgeting

Status: research, 2026-12-02.

## 1. Raw capacity (MANDATORY, physical spec)
- BD single layer: **25.025 GB user data** (BDA "White Paper BD-ROM Physical Format", 2007, Table 2-1: "Single Layer 25.025 Gbytes"). BD-R SL is the same 25 GB class (BDA BD-R physical white paper).
- In sectors: **12,219,392 sectors × 2048 bytes = 25,025,314,816 bytes** = 25.03 GB (decimal) = **23.307 GiB** (binary). The byte count matches Wikipedia's Blu-ray capacity table. The sector count is that figure divided by 2048.
- **Decimal vs binary:** discs and burners use decimal GB (10^9). Windows Explorer shows GiB (2^30) labelled "GB", so a full disc shows as "23.3 GB". Do all budgeting in **bytes**.
- **BD-R spare areas:** if the burning software formats BD-R with defect management (spare areas), user capacity drops by several hundred MB (UNVERIFIED exact figure; it varies by software). **Burn without defect management** (ImgBurn's default for BD-R video is no format/no spare, UNVERIFIED) and verify the reported free capacity of the blank disc = 12,219,392 sectors before mastering.

## 2. File-system and container overheads
- **UDF 2.50** is the required BD file system (BDA File System white paper: "Blu-ray specifies the use of UDF 2.5"). tsMuxer's ISO writer emits UDF 2.50 with metadata partition (`iso_writer.cpp`: min read/write revision 0x0250). The overhead is a few MB for anchors, metadata file and mirror. Budget **50 MB** for it (generous).
- **BDAV M2TS packetisation (MANDATORY structure):** a 192-byte source packet = 4-byte TP_extra_header + 188-byte TS packet. Packets are grouped in 6144-byte Aligned Units (32 packets = 3 sectors). Every `.m2ts` is a multiple of 6144 bytes (white paper §3.1).
  - 192/188 = **+2.13%** for the extra header.
  - TS header 4/188 = **+2.2%** (payload 184 of 188).
  - PES headers (about 14-19 bytes per video frame or audio PES), adaptation fields/PCR, PAT/PMT/SIT, and the partially filled last packet of each PES: **+0.3-1%**, depending on bitrate (worse at low bitrates and for small audio PES).
  - **Planning factor: total m2ts size ≈ elementary-stream bytes × 1.05** (estimate, UNVERIFIED for any exact mix). After the first real mux, replace it with the measured `m2ts_bytes / sum(ES bytes)`. tsMuxer in `--vbr` mode adds no null-packet padding. `--cbr` or `--minbitrate` would add some.
- Navigation files (index.bdmv, MovieObject.bdmv, MPLS, CLPI, BACKUP copies), sound.bdmv and the IG menus embedded in clips: the nav files are tiny. Menu clips (§6.6 of video-encoding.md) are about 6 Mb/s × loop length, e.g. 20 s ≈ 15 MB each.

## 3. Safety margin
- Reserve **3% of capacity (≈ 750 MB)** plus **100 MB** for FS, nav, sound and menus while budgeting. 2-pass x264 lands within about 1% of target, and the margin absorbs that plus estimation error in the mux overhead.
- Do **not** fill to the last sector. The outermost zone of a BD-R is the most error-prone on marginal burns (forum-grade). The margin also leaves room for late additions such as a trailer.

## 4. Budget formula
```
usable_bytes   = 25,025,314,816 − margin(0.03 × cap) − misc(100 MB)
es_bits        = usable_bytes × 8 / overhead(1.05)
audio_bits     = Σ_tracks duration_s × audio_bps
subs_bits      ≈ 0.1e9 (reserve)
video_bits     = es_bits − audio_bits − subs_bits
fixed titles   : bits_i = duration_i × chosen_bps_i              (SD, extras: quality is source-limited)
flex title(s)  : bps_flex = (video_bits − Σ fixed bits_i) / Σ duration_flex
check          : every bps ≤ 40e6 peak (VBV) and video+audio+PG peak ≤ 48e6
```
Spreadsheet method: one row per stream, with columns `title, kind, duration_s, bps, ES_bytes = duration×bps/8, m2ts_bytes = ES_bytes × 1.05`. Then `SUM(m2ts_bytes) + misc + margin ≤ 25,025,314,816`. Put the flex title's bps in a cell computed by the formula above, so changing any other row re-balances it. After the first encodes, replace estimated `ES_bytes` with actual file sizes.

## 5. Worked example (a four-feature BD-25 collection; extras assumed 120 min)

The example titles: A, an NTSC DV feature; B, a progressive SD rip; C, a 1280x720 29.97p web master doubled to
720p59.94; D, a 4K 29.97p restoration master authored as 1080i (see video-encoding.md section 6).
| Item | Duration | Video | Audio | ≈ m2ts size |
|---|---|---|---|---|
| Example A (480i) | 79.0 min | 6.0 Mb/s | AC-3 2.0 448k | 4.01 GB |
| Example B (480i) | 87.5 min | 5.0 Mb/s | AC-3 448k | 3.75 GB |
| Example C (720p59.94 doubled) | 96.7 min | 6.5 Mb/s | AC-3 448k | 5.29 GB |
| **Example D (1080i)** | 70.0 min | **≈ 11.5 Mb/s (flex)** | AC-3 448k | 6.61 GB |
| SD extras | 120 min | 4.5 Mb/s avg | AC-3 256k | 4.49 GB |
| FS + nav + menus + margin | | | | 0.85 GB |
| **Total** | | | | **≈ 25.0 GB** |

The arithmetic: usable 24,174,555,372 B → 184.19 Gbit ES. Audio is 8.96 Gbit for the features and 1.84 Gbit for the extras. Video available is 173.29 Gbit: 32.4 Gbit for the extras and 140.89 Gbit for the features. The fixed SD and 720p titles use 92.40 Gbit, which leaves 48.48 Gbit for the 4200 s of Example D = **11.54 Mb/s**.

Sensitivities (Example D flex rate):
- LPCM 16-bit stereo instead of AC-3 on Example D: −4.57 Gbit → **10.46 Mb/s**.
- Each 1 Mb/s cut on all 120 min of extras: +7.2 Gbit → +1.7 Mb/s for Example D.
- Each AC-3 192k commentary track on a 90-min film: −1.04 Gbit → −0.25 Mb/s.
- If the extras are actually 60 min: Example D ≈ 16 Mb/s.

Recommendation: decide the extras runtime first. It is the biggest lever. Example D is the only title whose quality scales with bits (true 1080 source). The SD and 720p titles are source-limited and gain nothing above the rates shown.

## 6. Constraints that drive architecture
1. In the example, four films plus 1-2 h of extras fit on BD-25 only with AC-3 audio and modest SD rates. LPCM on more than one title, or more than about 2 h of extras, pushes the 1080 title below about 10 Mb/s.
2. The budget is in bytes against 25,025,314,816, with a 3% margin and a measured mux factor.
3. Burn BD-R without spare areas, or re-budget against the actual formatted capacity.

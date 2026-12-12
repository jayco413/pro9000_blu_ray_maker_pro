# Disc capacity and bitrate budgeting

## Scope

The byte budget for the single-layer BD-25 image, the overhead model, the safety margin, and how bitrate is allocated
across the titles and supplements. Applies to the capacity plan (the GUI Budget window today; a `bdmaker` planning
stage is on the roadmap), the encode step and the final capacity report.

## Requirements

1. **[SPEC-MANDATORY]** BD single-layer user capacity is **25,025,314,816 bytes = 12,219,392 sectors x 2048 bytes**
   (BDA physical white paper, Table 2-1: 25.025 GB; BD-R SL is the same 25 GB class).
2. **[RECOMMENDED]** All budgeting is done in **bytes**, never in "GB". Decimal GB (10^9) is what discs and
   burners use; binary GiB (2^30) is what Windows Explorer shows as "GB". The full disc is 25.03 GB decimal =
   23.307 GiB. Reports state the unit every time.
3. **[RECOMMENDED]** The final image (all UDF content) must be <= 25,025,314,816 bytes **minus the 3% safety
   margin** at plan time, and must never exceed the full capacity. The 3% margin is 750,759,444 bytes.
4. **[DECISION]** Plan with a mux overhead factor of **1.05** (m2ts bytes = elementary-stream bytes x 1.05; the initial
   estimate, UNVERIFIED for a given mix) until a real mux exists; then replace it per title with the **measured**
   `m2ts_bytes / sum(ES bytes)`. Components: 192/188 (+2.13%), TS header (+2.2%), PES/PCR/PAT/PMT and partial packets
   (+0.3-1%). See [disc-capacity.md](../research/disc-capacity.md) section 2.
5. **[DECISION]** Reserve a flat **100 MB** for UDF structures (~50 MB), nav files, sound.bdmv, IG menu clips and PG.
   Replace it with measured sizes once menus and subtitles exist.
6. **[RECOMMENDED]** Feature films have budget priority over supplements. Supplements shrink or
   drop first. Never cut credits or scenes to fit.
7. **[SPEC-MANDATORY]** Peak video <= 40 Mb/s and total mux (video + audio + PG + IG) <= 48 Mb/s; check every plan row.
8. **[RECOMMENDED]** Burn BD-R without defect management / spare areas, or re-budget against the actual
   formatted capacity of the blank (spare areas reduce capacity by hundreds of MB; exact figure UNVERIFIED). Before
   mastering, the blank's reported free sectors must be >= 12,219,392 (UNVERIFIED that every burner reports this).
9. **[RECOMMENDED]** Do not fill to the last sector; the outer zone of a BD-R is the most error-prone on marginal burns
   (forum-grade). The margin also leaves room for late additions.
10. **[RECOMMENDED]** Bitrates are per-title and content-weighted, not identical. Low-quality SD and 720p titles are
    source-limited and get fixed rates; the title with a true 1080 source is the flex title that absorbs the remainder.

## Recommended practices

- Decide the supplement runtime first; it is the biggest lever (in the worked example, about +1.7 Mb/s on the flex
  title per 1 Mb/s saved on 120 min of extras).
- Use 2-pass ABR with per-title bitrates. Use CRF 17-18 only as a probe on a 5-10 minute sample to learn what the
  content "wants", and weight the budget with it.
- Treat VMAF/SSIM/PSNR as supporting evidence only; confirm by viewing representative scenes.
- Re-run the capacity plan after every encode, switching estimated to actual sizes row by row.

## Prohibited / discouraged practices

- Budgeting from "25 GB" or from a GiB figure; subtracting GiB from GB.
- Using LPCM on more than one title, or adding more than about 2 h of extras, without re-running the budget (in the
  worked example either pushes the flex title below about 10 Mb/s).
- Filling the image beyond the margin; relying on the 1.05 factor after a real mux exists.
- Counting audio as free: it is inside the 48 Mb/s cap and the byte budget.

## Rationale

2-pass x264 lands within about 1% of target, and the mux factor is the largest estimation error; 3% (about 750 MB)
covers both with room. Old SD and 720p web masters are often low-quality sources (about 1.2 to 2.5 Mb/s originally); extra bits do not
improve them. A true 1080 master scales with bitrate.

## Implementation examples

Formula (from the research):

```
usable_bytes = 25,025,314,816 - 0.03 x 25,025,314,816 - 100,000,000 = 24,174,555,372
es_bits      = usable_bytes x 8 / 1.05            = 184.19 Gbit
video_bits   = es_bits - sum(duration_s x audio_bps) - 0.1e9 (subs reserve)
bps_flex     = (video_bits - sum(fixed title bits)) / sum(duration_flex)
per row      : m2ts_bytes = duration_s x (video_bps + audio_bps) / 8 x 1.05
check        : sum(m2ts_bytes) + 100e6 + margin <= 25,025,314,816
```

Worked example for a four-feature BD-25 collection (research assumption: 120 min of SD extras; the example titles
are described in [video-encoding.md](video-encoding.md)):

| Item | Duration | Video | Audio | m2ts |
|---|---|---|---|---|
| Example A, DV feature 480i | 79.0 min | 6.0 Mb/s | AC-3 448k | 4.01 GB |
| Example B, SD rip 480i | 87.5 min | 5.0 Mb/s | AC-3 448k | 3.75 GB |
| Example C, 720p web master as 720p59.94 | 96.7 min | 6.5 Mb/s | AC-3 448k | 5.29 GB |
| Example D, 4K restoration as 1080i (flex) | 70.0 min | about 11.5 Mb/s | AC-3 448k | 6.61 GB |
| SD extras | 120 min | 4.5 Mb/s | AC-3 256k | 4.49 GB |
| FS + nav + menus + margin | | | | 0.85 GB |

Sensitivities: LPCM 16-bit stereo on the flex title gives 10.46 Mb/s; extras of 60 min give about 16 Mb/s; each AC-3
192k commentary on a 90 min film costs 0.25 Mb/s of the flex rate. Adding a second, 89-minute SD cut of a feature at
6 Mb/s costs about 4 GB. These are research estimates, not results of an encode.

Check of the sector figure: 12,219,392 x 2048 = 25,025,314,816; / 1,073,741,824 = 23.307 GiB.

## Validation procedure

1. The capacity plan lists the per-row table, overhead factor (estimated or measured), margin and the flex bitrate,
   and fails if the sum exceeds the usable bytes. Today the GUI Budget window measures clips and built discs against
   the capacity; a `bdmaker` planning verb is on the roadmap (`docs/ROADMAP.md`).
2. After muxing: compare `STREAM/*.m2ts` sizes to ES sizes, record the measured factor, re-plan.
3. Final image: its size in bytes (`stat -c %s`, or `(Get-Item <image>).Length` in PowerShell) must be <= 25,025,314,816; the target is <= usable bytes
   (24,174,555,372 plus whatever margin is knowingly consumed, recorded in the report).
4. Cross-check by summing file sizes of the BDMV tree plus UDF overhead; `bd_info` and BDInfo report playlist sizes.
5. Peak rates: x264 log shows no VBV underflow; BDInfo per-playlist peak bitrate <= 48 Mb/s total, video <= 40 Mb/s.
6. The capacity report lists bytes, GB (decimal), GiB, percent of capacity and remaining margin.

## References

- [disc-capacity.md](../research/disc-capacity.md), [video-encoding.md](../research/video-encoding.md),
  [audio-encoding.md](../research/audio-encoding.md); references.md: BDA physical-format white papers, Wikipedia "Blu-ray".

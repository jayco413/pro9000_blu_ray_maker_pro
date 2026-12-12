# Audio encoding

## Scope

Primary audio for features, commentary, extras and menu music; button sounds in `AUXDATA/sound.bdmv`; loudness and
clipping checks. Menu audio design is in menu-design.md.

## Requirements

1. **[SPEC-MANDATORY]** Every primary audio stream must be decodable via a mandatory scheme: LPCM, Dolby Digital (AC-3,
   <= 640 kb/s, 5.1) or DTS core. The first audio stream of every title is AC-3 or LPCM.
2. **[SPEC-MANDATORY]** Mux total <= 48 Mb/s (audio counts against it); 48 kHz sample rate for all disc audio.
3. **[DECISION]** Feature audio: **AC-3 2.0, 448 kb/s**, 48 kHz, `dialnorm` set from measured loudness. (640 kb/s only if
   the budget allows.) Stereo AC-3 at 448 kb/s is regarded as transparent for dialogue-driven mixes (RECOMMENDED, not a
   spec statement).
4. **[DECISION]** LPCM 2.0 48 kHz 16-bit (1.536 Mb/s, about 0.91 GB per 79 min) is optional and only for a title whose
   source deserves it (for example a modern restoration with lossless stems) and only if the capacity plan allows. Use 24-bit
   only if the source really is 24-bit.
5. **[DECISION]** Commentary: AC-3 2.0 at 192-256 kb/s as an additional **primary** audio stream (selectable, not mixed),
   full length with silence where there is no commentary. Extras: AC-3 2.0 224-256 kb/s.
6. **[SPEC-MANDATORY]** Button sounds: `BDMV/AUXDATA/sound.bdmv`, **LPCM 48 kHz 16-bit, mono or stereo**, big-endian
   interleaved samples (libbluray accepts only channel config 1/3, 48 kHz, 16-bit). There is no BACKUP copy.
7. **[RECOMMENDED]** No clipping: true peak must not exceed -1 dBTP on the encoder input unless a mix decision is
   recorded; never let the encoder clip silently.
8. **[RECOMMENDED]** Do not normalize, compress or EQ the mix to hit a target (least-destructive rule); loudness
   correction is expressed only through `dialnorm` metadata. Menus and extras assembled for the disc are balanced to the same
   dialogue level as the features.
9. **[RECOMMENDED]** Audio sample rate and sync are verified per source: DV may be 32 kHz 12-bit; resample to 48 kHz
   with `aresample=48000:resampler=soxr`. Check sync at start, middle and end of each feature.
10. **[RECOMMENDED]** Original audio presentation: keep stereo; no upmix, no surround synthesis.
11. **[DECISION]** Do not use DTS, Dolby Digital Plus, TrueHD, DTS-HD, or secondary audio (optional or
    player-profile-dependent; no benefit for 2.0).
12. **[RECOMMENDED]** When a title's delivery master has only lossy audio but its stems survive, rebuild the mix from
    the stems (for example Dialogue + Effects + Music as float WAV, 48 kHz) plus the master's documented output chain
    (for example lowpass, limiter), so the result equals the master without a lossy generation. Verify that the sum
    equals the master within tolerance before using it; until verified, fall back to the master's audio.

## Recommended practices

- Measure with `ebur128=peak=true` on the full programme (integrated LKFS as an A/85 approximation) and set `dialnorm` to
  the rounded value (range -31..-1, ffmpeg default -31 = no attenuation). Keep DRC profiles at defaults.
- Keep one canonical 48 kHz/24-bit-float WAV mezzanine per title, and encode both AC-3 and (if used) LPCM from it.
- Put the main mix first in track order; `lang=` three letters, `default` on the main track.

## Prohibited / discouraged practices

- Loudness-normalizing or limiting the program; adding dynamic range compression in the encoder.
- Lossy-to-lossy transcodes when stems or a lossless source exist.
- Music that is not original or licensed (menu music rights are in asset-management.md).
- Long or loud button sounds; sound.bdmv larger than about 2 MB (reported limit, UNVERIFIED).
- Setting `dialnorm` without a measurement; leaving an undiscovered clipped mix.

## Rationale

AC-3 stereo at 448 kb/s plays on every device and passes through S/PDIF, at small size; the capacity plan only affords
lossless on one title in a typical multi-feature BD-25 plan. `dialnorm` keeps playback level consistent with other discs without touching the artistic mix.
sound.bdmv is a single global file, so button sounds must be short, subtle and safe on every player.

## Implementation examples

AC-3 (448 kb/s, dialnorm -24 from a measured -24 LKFS):
```
ffmpeg -i film_mix.wav -c:a ac3 -b:a 448k -ar 48000 -ac 2 -dialnorm -24 -dsur_mode notindicated film.ac3
```
Loudness and peak measurement:
```
ffmpeg -nostats -i film_mix.wav -af ebur128=peak=true -f null -
```
LPCM WAV for tsMuxer: `ffmpeg -i mix.wav -c:a pcm_s16le -ar 48000 film.wav`.
tsMuxer lines: `A_AC3, "feature_a_main.ac3", lang=eng, default` / `A_AC3, "feature_a_commentary.ac3", lang=eng` /
`A_LPCM, "film.wav", lang=eng`.
Button sound: 16-bit signed big-endian PCM, 48 kHz, mono, under 0.3 s, peak about -12 dBFS, with a 5 ms fade in/out;
sound index in the IG button's `selected_sound_id_ref` / `activated_sound_id_ref` (0xFF = none).

## Validation procedure

1. `ffprobe -v error -show_entries stream=codec_name,sample_rate,channels,bit_rate -of json film.ac3` (and on the m2ts):
   ac3, 48000, 2, 448000.
2. Re-run the ebur128 measurement on the decoded AC-3; confirm the `dialnorm` value in the stream
   (`ffprobe -show_frames` or `mediainfo`) equals the measured value.
3. Clipping: peak of the decoded output; scan for consecutive full-scale samples (`astats`).
4. Sync: view/listen at start, middle, end; for DV, compare to the source timestamps; commentary track plays in step with
   the film.
5. `wsl -d Ubuntu -- /opt/libbluray/bin/sound_dump BDMV/AUXDATA/sound.bdmv`: entries parse, mono/stereo, 48 kHz, 16-bit.
6. Hardware/VLC listening check: menu sounds audible but subtle, no pops; menu music loops cleanly (quality-assurance.md).
7. Report per-title: codec, bitrate, dialnorm, measured LKFS, true peak.

## References

- [audio-encoding.md](../research/audio-encoding.md), [bdmv-file-formats.md](../research/bdmv-file-formats.md) section 5 (sound.bdmv);
  references.md: BDA white paper v2.5, FFmpeg docs, Dolby metadata
  guide, ATSC A/85, Wikipedia "Blu-ray".
- UNVERIFIED: sound.bdmv total size limit, whether hardware needs a header word before the first sample, version string
  (`0200` vs `0100`).

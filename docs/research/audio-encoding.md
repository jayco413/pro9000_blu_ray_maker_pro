# Audio encoding for the BD-25

Status: research, 2026-12-02. Labels: MANDATORY / RECOMMENDED / UNVERIFIED, as in `video-encoding.md`.

## 1. Primary audio codecs (BDA white paper 2011, Figure 3-4; decoder status from Wikipedia "Blu-ray")

| Codec | Player decode | Max bitrate | Max channels | Notes |
|---|---|---|---|---|
| **LPCM** | **Mandatory** | 27.648 Mb/s | 8 @48/96 kHz, 6 @192 kHz | 16/20/24-bit, 48/96/192 kHz |
| **Dolby Digital (AC-3)** | **Mandatory** | 640 kb/s | 5.1 | 48 kHz, 16-24 bit input |
| **DTS (core)** | **Mandatory** | 1.524 Mb/s | 5.1 | |
| Dolby Digital Plus (E-AC-3) | Optional | 4.736 Mb/s | 7.1 | Players without it decode only an AC-3 core if present (UNVERIFIED for DD+ primary) |
| Dolby TrueHD | Optional | 18.64 Mb/s | 8 | Carried with an AC-3 core in the same PID on BD (tsMuxer `down-to-ac3` strips HD) |
| DTS-HD HR / MA | Optional | 24.5 Mb/s (MA) | 8 | Has a DTS core, so it is always playable |
| DRA / DRA Ext | China-region | 1.5 / 3.0 Mb/s | | ignore |

- **MANDATORY:** every primary audio stream must be decodable via a mandatory scheme, i.e. LPCM, AC-3, DTS, or an HD codec that carries one of those cores (Wikipedia: "BD-ROM titles must use one of the mandatory schemes for the primary soundtrack").
- Secondary audio (mixed with the primary, as for PiP commentary) may only be **DD+ or DTS-HD LBR**, at ≤ 256 kb/s and ≤ 5.1 (white paper Figure 3-5). Support depends on player profile (BONUSVIEW). **Avoid it.**
- The total TS mux rate ≤ 48 Mb/s covers audio as well. With 40 Mb/s video peaks there is about 8 Mb/s of headroom, so stereo LPCM (1.536 Mb/s at 16-bit, 2.304 Mb/s at 24-bit) is always safe.

## 2. Recommendation for stereo indie features

| Track | Codec | Setting | Rationale |
|---|---|---|---|
| Main feature audio (default) | **AC-3 2.0, 448 kb/s** (640 kb/s if the budget allows) | 48 kHz, `dialnorm` measured | Mandatory codec, universal S/PDIF passthrough, small size. Stereo AC-3 at 448 kb/s is generally regarded as transparent for dialogue-driven indie mixes (RECOMMENDED, not a spec statement) |
| Optional lossless | **LPCM 2.0 48 kHz / 16-bit** (DV sources are 16-bit) or 24-bit only if the source really is 24-bit | | Costs 1.536 Mb/s, about 0.91 GB for a 79-minute film. Use it only for the title whose source audio deserves it (e.g. the 2026 restoration), if the budget allows |
| Commentary | AC-3 2.0, 192-256 kb/s, as an **additional primary audio stream** (user-selectable, not mixed) | | Works on every player. No BONUSVIEW needed |
| Extras | AC-3 2.0, 224-256 kb/s | | |
| Menu loop music | AC-3 2.0 192-256 kb/s or LPCM, in the menu clip | | |
| Button sounds | `BDMV/AUXDATA/sound.bdmv`, **LPCM 48 kHz 16-bit, mono or stereo** | | MANDATORY format: libbluray's parser accepts only channel config 1 (mono) or 3 (stereo), 48 kHz and 16-bit (`library/files/libbluray/src/libbluray/bdnav/sound_parse.c`). There is no BACKUP copy of sound.bdmv. Keep the clips short (the total sound.bdmv size limit is UNVERIFIED; reported around 2 MB) |

Do not use DTS. ffmpeg's `dca` encoder is experimental, and AC-3 is equally mandatory. Do not use DD+/TrueHD (optional, no benefit for 2.0).

## 3. Producing the streams with ffmpeg

- Native `ac3` encoder (floating point; `ac3_fixed` is the integer variant, and the ffmpeg docs note it is never the default). Allowed AC-3 bitrates go up to 640 kb/s.
```
ffmpeg -i film_mix.wav -c:a ac3 -b:a 448k -ar 48000 -ac 2 -dialnorm -27 -dsur_mode notindicated -room_type notindicated film.ac3
```
- `dialnorm`: integer −31…−1, **default −31** (ffmpeg docs). The decoder attenuates by (31 + dialnorm) dB, so −31 means no attenuation. Measure the mix's long-term dialogue loudness (ATSC A/85 method: ffmpeg `ebur128` integrated LKFS on the full programme is an acceptable approximation for dialogue-driven films) and set `dialnorm` to that rounded value (e.g. −24 LKFS → `-dialnorm -24`). This makes playback level consistent with other discs. Do **not** loudness-normalise or compress the mix itself (least-destructive rule).
- Check the true peak (`ebur128=peak=true`). If the mix exceeds −1 dBTP, apply nothing automatically; flag it for a mix decision (AC-3 decode with dialnorm/DRC handles it, but intersample clipping can occur).
- DRC profiles (`-dynrange`/line/RF modes) are left at defaults. Stereo needs no downmix metadata.
- **LPCM**: give tsMuxer a WAV (`A_LPCM, film.wav`). It converts to BD LPCM (big-endian, with header). Use `-c:a pcm_s16le -ar 48000` (or `pcm_s24le`) WAV.
- **DV audio**: verify the sample rate. Some DV is **32 kHz 12-bit** (4-channel mode). Resample to 48 kHz with `-af aresample=48000:resampler=soxr`. A DV feature may report 48 kHz PCM while its extras do not, so check every clip individually.
- **DV audio sync**: "unlocked" DV audio can drift slightly. Encode from the demuxed and decoded audio with ffmpeg's timestamps, and check sync at the start, middle and end of each feature.
- Commentary over the film: make a full-length track (silence where no commentary) so it is a regular primary stream of the same playlist.

## 4. tsMuxer track lines (example)
```
A_AC3, "feature_a_main.ac3", lang=eng, default
A_AC3, "feature_a_commentary.ac3", lang=eng
A_LPCM, "feature_a_main_lpcm.wav", lang=eng
```
Stream order equals the audio stream number that players show. Put the main mix first. tsMuxer docs: `lang` must be exactly 3 letters (ISO 639-2), and `default` marks the default track.

## 5. Constraints that drive architecture
1. Every title's first audio stream should be AC-3 or LPCM (mandatory codecs).
2. Commentary is a second primary stream, not secondary audio.
3. Button sounds are a single global `sound.bdmv` (LPCM 48/16, ≤ 2 ch), authored with the IG menus.
4. The audio bitrate counts against the 48 Mb/s TS cap and the disc budget (`disc-capacity.md`).

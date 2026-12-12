#!/usr/bin/env bash
# Synthesizes every input of the P-04 proof-of-concept disc (Git Bash on Windows).
#
#   tests/integration-poc/make-test-media.sh <OUT_DIR>
#
# Tools: ffmpeg (FFMPEG, default: ffmpeg on PATH), tsMuxeR (TSMUXER, default: tsMuxeR on PATH), ImageMagick 7
# (magick on PATH). FONT_FILE selects the TrueType font (default: Arial Bold on Windows, DejaVu Sans Bold elsewhere).
#
# Produces, all synthetic (no source media are read):
#   title1.264/.ac3, title2.264/.ac3   40 s 1080i59.94 (fake-interlaced 29.97p) test pattern, burnt-in title name,
#                                      timecode and chapter number; AC-3 2.0 tone. Encoded per
#                                      docs/research/video-encoding.md section 3 (High@4.1, bluray-compat, VBV
#                                      40000/30000, NAL HRD, AUD, slices 4, keyint 30 closed GOP, ref 4, SAR 1:1).
#   title1_bd/, title2_bd/             tsMuxeR --blu-ray output (m2ts + CLPI used by the PoC; MPLS kept as reference)
#   menu_main.264/.ac3                 15 s motion background (no B-frames, as the menu muxer requires) + music
#   menu_chapters.264/.ac3             2 s still background + silence (still-mode menu)
#   buttons/*.rgba (+ .png previews)   button artwork, 3 states per button, raw 8-bit RGBA
#
# The script is deterministic for a given ffmpeg/ImageMagick version; rerunning overwrites OUT_DIR.
set -euo pipefail

OUT="${1:?usage: make-test-media.sh <OUT_DIR>}"
FF="${FFMPEG:-ffmpeg}"
TSMUXER="${TSMUXER:-tsMuxeR}"
# A bold TrueType font: FONT_FILE, else Arial Bold from the Windows fonts folder, else fontconfig's DejaVu Sans Bold.
MFONT="${FONT_FILE:-}"
if [ -z "$MFONT" ] && [ -n "${WINDIR:-}" ]; then MFONT="$(cygpath -m "$WINDIR" 2>/dev/null || echo "$WINDIR")/Fonts/arialbd.ttf"; fi
if [ -z "$MFONT" ]; then MFONT="$(fc-match -f '%{file}' 'DejaVu Sans:bold')"; fi
# ffmpeg filter syntax needs the drive colon escaped.
FONT="${MFONT/:/\\:}"

mkdir -p "$OUT/buttons" "$OUT/filters"
# Absolute, and in Windows form under Git Bash, because tsMuxeR reads the paths from its .meta files.
OUT="$(cd "$OUT" && (pwd -W 2>/dev/null || pwd))"
cd "$OUT"

# Common BD x264 settings (video-encoding.md section 3/6). fake-interlaced + pic-struct signals 1080i59.94.
X264_COMMON="level=4.1:bluray-compat=1:vbv-maxrate=40000:vbv-bufsize=30000:nal-hrd=vbr:aud=1:weightp=1:slices=4"
X264_COMMON="$X264_COMMON:keyint=30:min-keyint=1:scenecut=0:ref=4:fake-interlaced=1:pic-struct=1"
X264_COMMON="$X264_COMMON:colorprim=bt709:transfer=bt709:colormatrix=bt709:sar=1/1:force-cfr=1"

encode_title() {
  local n="$1" freq="$2" color="$3"
  cat > "filters/title$n.txt" <<EOF
testsrc2=size=1920x1080:rate=30000/1001:duration=40,
drawbox=x=0:y=0:w=iw:h=ih:color=$color@0.25:t=fill,
drawtext=fontfile='$FONT':text='BDMAKER PoC - TITLE $n':fontsize=84:fontcolor=white:box=1:boxcolor=black@0.7:boxborderw=20:x=(w-tw)/2:y=90,
drawtext=fontfile='$FONT':text='Chapter %{eif\:trunc(t/10.01)+1\:d} of 4':fontsize=72:fontcolor=white:box=1:boxcolor=black@0.7:boxborderw=16:x=(w-tw)/2:y=230,
drawtext=fontfile='$FONT':timecode='00\:00\:00\:00':rate=30000/1001:fontsize=120:fontcolor=yellow:box=1:boxcolor=black@0.7:boxborderw=20:x=(w-tw)/2:y=h-260,
format=yuv420p
EOF
  "$FF" -hide_banner -loglevel error -y -/filter_complex "filters/title$n.txt" \
    -c:v libx264 -preset fast -profile:v high -b:v 8000k \
    -x264-params "$X264_COMMON:bframes=3:b-pyramid=strict" -f h264 "title$n.264"
  "$FF" -hide_banner -loglevel error -y -f lavfi -i "sine=frequency=$freq:beep_factor=4:sample_rate=48000:duration=40" \
    -ac 2 -c:a ac3 -b:a 192k "title$n.ac3"
  # Chapters at frames 0/300/600/900 (IDR because keyint=30 and scenecut=0): t = frame * 1001 / 30000.
  cat > "title$n.meta" <<EOF
MUXOPT --no-pcr-on-video-pid --new-audio-pes --blu-ray --vbr --custom-chapters=00:00:00.000;00:00:10.010;00:00:20.020;00:00:30.030 --vbv-len=500
V_MPEG4/ISO/AVC, "$OUT/title$n.264", insertSEI, contSPS
A_AC3, "$OUT/title$n.ac3", lang=eng
EOF
  rm -rf "title${n}_bd"
  "$TSMUXER" "title$n.meta" "$OUT/title${n}_bd" > "title${n}_tsmuxer.log" 2>&1
}

encode_title 1 440 blue
encode_title 2 660 green

# Main menu: 450 frames (15.015 s) motion gradient, title text, no B-frames (MenuClipMuxer sends DTS == PTS).
cat > filters/menu_main.txt <<EOF
gradients=size=1920x1080:rate=30000/1001:duration=15.015:speed=0.02:c0=0x101848:c1=0x502060:c2=0x103850:nb_colors=3:seed=7,
drawtext=fontfile='$FONT':text='BLU RAY MAKER PRO 9000':fontsize=96:fontcolor=white:x=(w-tw)/2:y=140,
drawtext=fontfile='$FONT':text='Proof-of-concept disc - main menu':fontsize=48:fontcolor=0xD0D0E0:x=(w-tw)/2:y=270,
format=yuv420p
EOF
"$FF" -hide_banner -loglevel error -y -/filter_complex filters/menu_main.txt -frames:v 450 \
  -c:v libx264 -preset fast -profile:v high -b:v 6000k -x264-params "$X264_COMMON:bframes=0" -f h264 menu_main.264
# Menu music: a soft A-minor pad with a 4 s swell, faded at both ends so the 15 s loop seam is quiet.
"$FF" -hide_banner -loglevel error -y -f lavfi \
  -i "aevalsrc='(0.10*sin(2*PI*220*t)+0.07*sin(2*PI*261.63*t)+0.07*sin(2*PI*329.63*t)+0.04*sin(2*PI*440*t*(1+0.002*sin(2*PI*5*t))))*(0.7+0.3*sin(2*PI*0.25*t))|(0.10*sin(2*PI*220.5*t)+0.07*sin(2*PI*261.63*t)+0.07*sin(2*PI*329.63*t)+0.04*sin(2*PI*659.25*t))*(0.7+0.3*sin(2*PI*0.25*t))':s=48000:d=15.015" \
  -af "afade=t=in:d=0.5,afade=t=out:st=14.4:d=0.6" -c:a ac3 -b:a 192k menu_main.ac3

# Chapter menu: 60 frames (2.002 s) static background, then still mode holds the last frame.
cat > filters/menu_chapters.txt <<EOF
color=c=0x182030:size=1920x1080:rate=30000/1001:duration=2.002,
drawtext=fontfile='$FONT':text='CHAPTERS':fontsize=110:fontcolor=white:x=(w-tw)/2:y=120,
format=yuv420p
EOF
"$FF" -hide_banner -loglevel error -y -/filter_complex filters/menu_chapters.txt -frames:v 60 \
  -c:v libx264 -preset fast -profile:v high -b:v 4000k -x264-params "$X264_COMMON:bframes=0" -f h264 menu_chapters.264
"$FF" -hide_banner -loglevel error -y -f lavfi -i "anullsrc=r=48000:cl=stereo" -t 2.002 -c:a ac3 -b:a 192k menu_chapters.ac3

# Button artwork: normal / selected / activated, anti-aliased (exercises palette quantization).
button() {
  local name="$1" label="$2" w="$3" h="$4"
  local r=$((h / 4))
  magick -size "${w}x${h}" xc:none -fill "rgba(0,0,0,0.55)" -stroke "rgba(255,255,255,0.75)" -strokewidth 3 \
    -draw "roundrectangle 2,2 $((w - 3)),$((h - 3)) $r,$r" -font "$MFONT" -pointsize $((h / 2)) -stroke none \
    -fill white -gravity center -annotate +0+0 "$label" "buttons/${name}_normal.png"
  magick -size "${w}x${h}" xc:none -fill "rgba(255,196,32,0.92)" -stroke "rgba(255,255,255,1.0)" -strokewidth 3 \
    -draw "roundrectangle 2,2 $((w - 3)),$((h - 3)) $r,$r" -font "$MFONT" -pointsize $((h / 2)) -stroke none \
    -fill "rgb(20,20,30)" -gravity center -annotate +0+0 "$label" "buttons/${name}_selected.png"
  magick -size "${w}x${h}" xc:none -fill "rgba(210,40,40,0.95)" -stroke "rgba(255,255,255,1.0)" -strokewidth 3 \
    -draw "roundrectangle 2,2 $((w - 3)),$((h - 3)) $r,$r" -font "$MFONT" -pointsize $((h / 2)) -stroke none \
    -fill white -gravity center -annotate +0+0 "$label" "buttons/${name}_activated.png"
  for s in normal selected activated; do
    magick "buttons/${name}_$s.png" -depth 8 "RGBA:buttons/${name}_$s.rgba"
  done
  echo "$name $w $h" >> buttons/manifest.txt
}

rm -f buttons/manifest.txt
button main_title1 "Play Title 1" 520 80
button main_title2 "Play Title 2" 520 80
button main_chapters "Chapters" 520 80
button main_playall "Play All" 520 80
for t in 1 2; do
  for c in 1 2 3 4; do
    button "ch_t${t}_c${c}" "Title $t - Chapter $c" 600 72
  done
done
button ch_next "Title 2 Chapters >" 600 72
button ch_prev "< Title 1 Chapters" 600 72
button ch_main "Main Menu" 600 72

echo "media ready in $OUT"

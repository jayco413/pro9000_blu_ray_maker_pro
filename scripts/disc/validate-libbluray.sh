#!/usr/bin/env bash
# Runs the libbluray developer tools (built by build-libbluray-tools.sh) over a BDMV disc folder or a disc image and
# prints their output; review it for errors. Linux or WSL.
#   validate-libbluray.sh <disc folder (containing BDMV/) or image.iso>
# LIBBLURAY_PREFIX selects the libbluray install (default /opt/libbluray).
set -u
if [ $# -lt 1 ]; then
  echo "usage: $(basename "$0") <disc folder or image.iso>" >&2
  exit 2
fi
D="$1"
PREFIX="${LIBBLURAY_PREFIX:-/opt/libbluray}"
B="$PREFIX/bin"
for lib in "$PREFIX/lib/x86_64-linux-gnu" "$PREFIX/lib64" "$PREFIX/lib"; do
  if [ -d "$lib" ]; then export LD_LIBRARY_PATH="$lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"; break; fi
done
[ -x "$B/bd_info" ] || { echo "libbluray tools not found in $B (run build-libbluray-tools.sh)" >&2; exit 2; }
[ -e "$D" ] || { echo "not found: $D" >&2; exit 2; }
run() { echo; echo "\$ $*"; "$@" 2>&1; echo "[exit $?]"; }
if [ -d "$D" ]; then
  run "$B/index_dump" "$D"
  run "$B/mobj_dump" -d "$D/BDMV/MovieObject.bdmv"
  for f in "$D"/BDMV/PLAYLIST/*.mpls; do run "$B/mpls_dump" -v -c -i -l "$f"; done
  for f in "$D"/BDMV/CLIPINF/*.clpi; do run "$B/clpi_dump" -v -s -p -c -i "$f"; done
  run "$B/sound_dump" "$D"
fi
run "$B/bd_info" "$D"
run "$B/bd_list_titles" -a "$D"

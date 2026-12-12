#!/usr/bin/env bash
# Builds bd_nav_test against libbluray 1.5.2 in /opt/libbluray and runs it (WSL, root).
#   build-and-run.sh <disc root or ISO> <snapshot dir>
set -eu
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT=/tmp/bd_nav_test
gcc -O2 -Wall -Wextra -o "$OUT" "$HERE/bd_nav_test.c" -I/opt/libbluray/include -L/opt/libbluray/lib/x86_64-linux-gnu -lbluray
mkdir -p "$2"
LD_LIBRARY_PATH=/opt/libbluray/lib/x86_64-linux-gnu "$OUT" "$1" "$2"

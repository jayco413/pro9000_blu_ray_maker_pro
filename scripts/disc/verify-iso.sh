#!/usr/bin/env bash
# Verifies a UDF disc image against the disc folder it was built from: mounts the image read-only (needs root, for
# example "wsl -u root" or sudo), lists it, and compares SHA-256 hashes of every file. Prints IDENTICAL or DIFFERENT
# and exits 0 only when identical.
#   verify-iso.sh <image.iso> <disc folder>
set -u
if [ $# -lt 2 ]; then
  echo "usage: $(basename "$0") <image.iso> <disc folder>" >&2
  exit 2
fi
ISO="$1"; DIR="$2"
[ -f "$ISO" ] || { echo "image not found: $ISO" >&2; exit 2; }
[ -d "$DIR" ] || { echo "folder not found: $DIR" >&2; exit 2; }
MNT=$(mktemp -d); ISO_SHA=$(mktemp); DIR_SHA=$(mktemp)
cleanup() { umount "$MNT" 2>/dev/null; rmdir "$MNT" 2>/dev/null; rm -f "$ISO_SHA" "$DIR_SHA"; }
trap cleanup EXIT
echo "\$ udfinfo $ISO"; udfinfo "$ISO" 2>&1; echo "[exit $?]"
echo; echo "\$ mount -o loop,ro -t udf $ISO $MNT"
mount -o loop,ro -t udf "$ISO" "$MNT" || { echo "mount failed (run as root)" >&2; exit 2; }
echo; echo "\$ find $MNT | sort"; (cd "$MNT" && find . | sort)
echo; echo "== sha256 comparison (image vs folder)"
(cd "$MNT" && find . -type f -print0 | sort -z | xargs -0 sha256sum) > "$ISO_SHA"
(cd "$DIR" && find . -type f -print0 | sort -z | xargs -0 sha256sum) > "$DIR_SHA"
echo "files in image: $(wc -l < "$ISO_SHA")"
echo "files in folder: $(wc -l < "$DIR_SHA")"
if diff "$ISO_SHA" "$DIR_SHA"; then echo "IDENTICAL"; exit 0; else echo "DIFFERENT"; exit 1; fi

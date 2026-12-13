#!/usr/bin/env bash
# Fails when files in the repository contain machine-specific values: user folders, a maintainer's operational
# workspace, drive letters used as real paths, internal host names or addresses, VM names.
# The repository must build, test and read correctly on anyone's computer.
#
#   bash eng/check-portability.sh        (run from anywhere inside the repository; CI runs it on every push)
#
# Checks tracked files plus new, not yet ignored files, and the contents of vendored NuGet packages.
# The only exclusion is this script, which has to spell the patterns. Generic examples stay possible: use
# placeholders such as %APPDATA%, ~/.config, <disc folder>, db.example.test or S:/ in fake test data.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

# Extended regular expressions, matched case-insensitively. Generic patterns only: names that are specific to a
# maintainer's machines (user names, host names, drive letters, VM names) must not be published in this file. Add them
# one per line in eng/portability-patterns.local (git-ignored) or in the PORTABILITY_EXTRA_PATTERNS environment
# variable (CI passes a repository secret of that name).
PATTERNS=(
  '[a-z]:[\\/]+users[\\/]+[a-z0-9._-]+[\\/]'   # a Windows user profile path (C:\Users\name\...)
  '/(mnt/)?c/users/'                           # the same through Git Bash or WSL
  '\.home\.arpa'                               # internal DNS names (RFC 8375)
  'mshome\.net'                                # Hyper-V default-switch host names
  '(^|[^0-9.])192\.168\.[0-9]+\.[0-9]+'        # private LAN addresses
  '(^|[^0-9.])10\.[0-9]+\.[0-9]+\.[0-9]+([^0-9.]|$)'
  '(^|[^0-9.])172\.(1[6-9]|2[0-9]|3[01])\.[0-9]+\.[0-9]+'
)
EXTRA_FILE='eng/portability-patterns.local'
if [ -f "$EXTRA_FILE" ]; then
  while IFS= read -r line; do [ -n "$line" ] && [ "${line#\#}" = "$line" ] && PATTERNS+=("$line"); done < "$EXTRA_FILE"
fi
if [ -n "${PORTABILITY_EXTRA_PATTERNS:-}" ]; then
  while IFS= read -r line; do line=${line%$'\r'}; [ -n "$line" ] && PATTERNS+=("$line"); done <<< "$PORTABILITY_EXTRA_PATTERNS"
fi
echo "portability check: ${#PATTERNS[@]} patterns"

PATTERN=$(IFS='|'; echo "${PATTERNS[*]}")
SELF='eng/check-portability.sh'

if hits=$(git grep -n -I -i -E --untracked --exclude-standard "$PATTERN" -- . ":(exclude)$SELF" ":(exclude)$EXTRA_FILE"); then
  echo "Machine-specific values found (use placeholders or settings instead):"
  echo "$hits"
  exit 1
fi
# Binary packages are skipped above; look inside any committed NuGet package too (DLLs can carry build paths).
# None are committed today: every package restores from nuget.org.
for pkg in $(git ls-files --cached --others --exclude-standard -- '*.nupkg'); do
  if unzip -p "$pkg" 2>/dev/null | LC_ALL=C grep -a -i -q -E "$PATTERN"; then
    echo "Machine-specific values found inside $pkg (rebuild it deterministically)"
    exit 1
  fi
done
echo "portability check passed"

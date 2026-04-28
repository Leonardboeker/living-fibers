#!/usr/bin/env bash
# Living Fibers GH Plugin .gh size check.
# Warns when staged .gh files exceed GH_WARN_BYTES (default 5 MB).
# Never blocks: per docs/CONTRIBUTING.md and CONTEXT.md, this is warn-only.
#
# Usage: scripts/check-gh-size.sh [file1.gh file2.gh ...]
# Env:   GH_WARN_BYTES (default 5242880 = 5 MB)
# Exit:  ALWAYS 0.

set -u

THRESHOLD="${GH_WARN_BYTES:-5242880}"

for f in "$@"; do
  case "$f" in
    *.gh) ;;
    *) continue ;;
  esac
  [ -f "$f" ] || continue

  size=$(wc -c < "$f")
  # wc -c may emit leading whitespace; strip.
  size=$(echo "$size" | tr -d '[:space:]')

  if [ "$size" -gt "$THRESHOLD" ]; then
    size_mb=$((size / 1024 / 1024))
    threshold_mb=$((THRESHOLD / 1024 / 1024))
    {
      echo "WARN: $f is ${size_mb} MB (threshold ${threshold_mb} MB)."
      echo "      Possible internalized-geometry bloat. See docs/CONTRIBUTING.md (Pitfall #8)."
      echo "      Override: set GH_WARN_BYTES higher, or just continue."
    } >&2
  fi
done

exit 0

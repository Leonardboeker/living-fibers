#!/usr/bin/env bash
# Living Fibers GH Plugin C# style linter.
# Enforces docs/STYLE.md hard rules. Exits non-zero on any violation.
#
# Usage: scripts/lint-csharp.sh [file1.cs file2.cs ...]
# Exit:  0 = clean (or no .cs files given), 1 = violations found.
#
# Run by .githooks/pre-commit on staged .cs files.

set -u

violations=0

report() {
  # $1 = category, $2 = file, $3 = grep output (file:line:content)
  local category="$1"
  local file="$2"
  local line
  while IFS= read -r line; do
    [ -z "$line" ] && continue
    # grep output format is "lineno:content"; prefix with category and file.
    echo "[$category] $file:$line"
    violations=$((violations + 1))
  done <<< "$3"
}

check_file() {
  local f="$1"
  local out

  # Non-ASCII bytes (any byte > 0x7F).
  # Git for Windows' grep -P needs a UTF-8 locale; force one.
  out=$(LC_ALL=C.UTF-8 grep -nP '[^\x00-\x7F]' "$f" 2>/dev/null || true)
  [ -n "$out" ] && report "non-ascii" "$f" "$out"

  # out var
  out=$(grep -nE '\bout +var\b' "$f" 2>/dev/null || true)
  [ -n "$out" ] && report "out var" "$f" "$out"

  # Pattern matching with declaration: `is Type ident`
  out=$(grep -nE '\bis +[A-Z][A-Za-z0-9_]+ +[a-z_][A-Za-z0-9_]*\b' "$f" 2>/dev/null || true)
  [ -n "$out" ] && report "pattern-match" "$f" "$out"

  # Switch expression: any line containing both `switch` and `=>`.
  out=$(grep -nE '\bswitch\b' "$f" 2>/dev/null | grep -E '=>' || true)
  [ -n "$out" ] && report "switch-expr" "$f" "$out"

  # Record types
  out=$(grep -nE '\b(record +class|record +struct|public +record|internal +record|private +record| record +[A-Z])' "$f" 2>/dev/null || true)
  [ -n "$out" ] && report "record" "$f" "$out"

  # Dollar-string interpolation
  out=$(grep -nE '\$"' "$f" 2>/dev/null || true)
  [ -n "$out" ] && report "dollar-string" "$f" "$out"

  # Raw string literal
  out=$(grep -nE '"""' "$f" 2>/dev/null || true)
  [ -n "$out" ] && report "raw-string" "$f" "$out"
}

for arg in "$@"; do
  # Skip non-.cs and missing files silently.
  case "$arg" in
    *.cs) ;;
    *) continue ;;
  esac
  [ -f "$arg" ] || continue
  check_file "$arg"
done

if [ "$violations" -gt 0 ]; then
  echo ""
  echo "FAIL: $violations C# style violation(s). See docs/STYLE.md."
  exit 1
fi

exit 0

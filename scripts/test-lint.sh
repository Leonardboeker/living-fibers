#!/usr/bin/env bash
# Self-test for scripts/lint-csharp.sh.
# Run from repo root: bash scripts/test-lint.sh
set -e

HERE="$(cd "$(dirname "$0")" && pwd)"
LINT="$HERE/lint-csharp.sh"
GOOD="$HERE/test-fixtures/lint-good.cs"
BAD="$HERE/test-fixtures/lint-bad.cs"

# Test 1: clean fixture passes
bash "$LINT" "$GOOD" >/dev/null

# Test 2: dirty fixture fails
if bash "$LINT" "$BAD" >/dev/null 2>&1; then
  echo "FAIL: lint-bad.cs should have been rejected"
  exit 1
fi

# Test 2b: every category fires at least once
OUT=$(bash "$LINT" "$BAD" 2>&1 || true)
for cat in non-ascii "out var" pattern-match switch-expr record dollar-string raw-string; do
  if ! echo "$OUT" | grep -q "\[$cat\]"; then
    echo "FAIL: category '$cat' did not fire on lint-bad.cs"
    echo "--- output was ---"
    echo "$OUT"
    exit 1
  fi
done

# Test 3: no args is a no-op
bash "$LINT" >/dev/null

# Test 4: non-.cs file is silently skipped
bash "$LINT" "$HERE/test-lint.sh" >/dev/null

echo "lint-csharp.sh: all tests passed"

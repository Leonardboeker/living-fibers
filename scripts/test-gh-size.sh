#!/usr/bin/env bash
# Self-test for scripts/check-gh-size.sh.
# Run from repo root: bash scripts/test-gh-size.sh
set -e

CHECK="scripts/check-gh-size.sh"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

# Test 1: tiny .gh file -> no warning
printf 'x' > "$TMP/small.gh"
OUT=$(bash "$CHECK" "$TMP/small.gh" 2>&1)
if [ -n "$OUT" ]; then
  echo "FAIL: small file should not warn"
  echo "got: $OUT"
  exit 1
fi

# Test 2: 6 MB .gh file -> WARN, names file, never blocks
dd if=/dev/zero of="$TMP/big.gh" bs=1024 count=6144 >/dev/null 2>&1
OUT=$(bash "$CHECK" "$TMP/big.gh" 2>&1)
echo "$OUT" | grep -q WARN || { echo "FAIL: big file should warn"; echo "$OUT"; exit 1; }
echo "$OUT" | grep -q big.gh || { echo "FAIL: warning should name file"; exit 1; }

# Test 3: non-.gh file silently skipped
printf 'xxxx' > "$TMP/notgh.txt"
OUT=$(bash "$CHECK" "$TMP/notgh.txt" 2>&1)
if [ -n "$OUT" ]; then
  echo "FAIL: non-.gh should be silent"
  echo "got: $OUT"
  exit 1
fi

# Test 4: custom threshold makes a 2 KB file trigger warning
printf '%2048s' '' > "$TMP/two-kb.gh"
OUT=$(GH_WARN_BYTES=1024 bash "$CHECK" "$TMP/two-kb.gh" 2>&1)
echo "$OUT" | grep -q WARN || { echo "FAIL: custom threshold should trigger"; exit 1; }

# Test 5: exit code is always 0 (warn-only)
bash "$CHECK" "$TMP/big.gh" >/dev/null 2>&1
rc=$?
if [ "$rc" -ne 0 ]; then
  echo "FAIL: must exit 0 (warn-only); got $rc"
  exit 1
fi

# Test 6: missing file silently skipped (no error)
bash "$CHECK" "$TMP/does-not-exist.gh" >/dev/null 2>&1

# Test 7: no args is a no-op
bash "$CHECK" >/dev/null 2>&1

echo "check-gh-size.sh: all tests passed"

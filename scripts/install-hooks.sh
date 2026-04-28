#!/usr/bin/env bash
# Living Fibers GH Plugin git hook installer.
# Run once per clone: bash scripts/install-hooks.sh
# Idempotent.

set -e

if [ ! -d ".git" ]; then
  echo "ERROR: run from repo root (no .git/ here)."
  exit 1
fi

git config core.hooksPath .githooks

chmod +x \
  .githooks/pre-commit \
  scripts/lint-csharp.sh \
  scripts/check-gh-size.sh \
  scripts/test-lint.sh \
  scripts/test-gh-size.sh

echo "Hooks installed. Pre-commit will run docs/STYLE.md lint (blocks) and .gh size check (warns)."

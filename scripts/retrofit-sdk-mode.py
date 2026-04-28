#!/usr/bin/env python3
"""
Retrofit body-only Living Fibers .cs script-component files to full Rhino 8
SDK-Mode classes. Idempotent: skips files that already contain
'public class Script_Instance'.
"""
from __future__ import annotations
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TARGETS = [
    "lf_curve_divide_V1",
    "lf_param_along_curve_V1",
    "lf_demo_curves_V1",
    "lf_wave_line_V1",
    "lf_wave_phase_shift_V1",
    "lf_fin_loft_V1",
    "lf_loft_twist_check_V1",
    "lf_fin_array_V1",
    "lf_fin_catalog_V1",
    "lf_fin_metadata_V1",
    "lf_fin_index_tags_V1",
]
DIRS = ["templates", "projects/living-fibers"]

USING_BLOCK = """using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Rhino;
using Rhino.Geometry;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
"""

def retrofit(text: str) -> str:
    lines = text.splitlines()
    # Already retrofitted -> idempotent skip
    if any("public class Script_Instance" in ln for ln in lines):
        return text

    # Split into: header comments (// or blank) at top, then strip existing usings,
    # then everything else is the body.
    i = 0
    header: list[str] = []
    while i < len(lines):
        ln = lines[i]
        s = ln.strip()
        if s == "" or s.startswith("//"):
            header.append(ln)
            i += 1
        else:
            break

    # Strip any existing using directives before the body
    while i < len(lines):
        s = lines[i].strip()
        if s.startswith("using ") and s.endswith(";"):
            i += 1
            continue
        if s == "":
            i += 1
            continue
        break

    body = lines[i:]

    # Drop trailing blank lines from header for clean spacing
    while header and header[-1].strip() == "":
        header.pop()

    out: list[str] = []
    if header:
        out.extend(header)
        out.append("")
    out.append(USING_BLOCK.rstrip())
    out.append("")
    out.append("public class Script_Instance : GH_ScriptInstance")
    out.append("{")
    out.extend(body)
    # Ensure exactly one blank line then closing brace
    while out and out[-1].strip() == "":
        out.pop()
    out.append("}")
    out.append("")  # trailing newline
    return "\n".join(out)


def main() -> int:
    touched = 0
    skipped = 0
    for name in TARGETS:
        for d in DIRS:
            p = ROOT / d / f"{name}.cs"
            if not p.exists():
                print(f"MISSING: {p}")
                continue
            old = p.read_text(encoding="ascii", errors="strict")
            new = retrofit(old)
            if new == old:
                print(f"skip   {p.relative_to(ROOT)}")
                skipped += 1
                continue
            p.write_text(new, encoding="ascii", errors="strict", newline="\n")
            print(f"WRAP   {p.relative_to(ROOT)}")
            touched += 1
    print(f"\nDone. wrapped={touched} skipped={skipped}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

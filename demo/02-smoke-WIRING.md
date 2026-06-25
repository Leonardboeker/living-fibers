# Phase 2 Smoke Test - Wiring

How to assemble all 10 Phase-2 script components into a single Grasshopper definition that
exercises the full form-generation + catalog pipeline on each of the three demo plan curves.

## Prerequisites

- Rhino 8.20+ open
- A blank Grasshopper canvas
- The 10 .cs files from `templates/` (or `projects/living-fibers/`) ready to paste into
  C# Script components, OR installed as user objects

## Components Used (all Phase 2)

From Plan 02-01:
- lf_curve_divide_V1      - inputs (plan, count) -> (P, T, Nx^^)
- lf_param_along_curve_V1 - inputs (t_list, gmap_values, target_min, target_max) -> (V)
- lf_demo_curves_V1       - inputs none -> (C_straight, C_s, C_closed)

From Plan 02-02:
- lf_wave_line_V1         - inputs (sample_pts, tangents, t_list, heights, amps, freq, z_steps) -> (W)
- lf_wave_phase_shift_V1  - inputs (sample_pts, tangents, t_list, heights, amps, freq, z_steps, phase) -> (W)
- lf_fin_loft_V1          - inputs (wave_a, wave_b) -> (F)
- lf_loft_twist_check_V1  - inputs (fins) -> (IsValid, IsTwisted, Areas, Bad)

From Plan 02-03:
- lf_fin_array_V1         - inputs (fins, cull_pattern, max_count) -> (F, Idx)
- lf_fin_catalog_V1       - inputs (fin_tree) -> (Cat, Labels, Count)
- lf_fin_metadata_V1      - inputs (fin_tree) -> (Srf, Idx, BBox)
- lf_fin_index_tags_V1    - inputs (fin_tree, anchor) -> (T)

## Wiring Steps

### Step 1: Source curves
Place lf_demo_curves_V1. It has no inputs. Outputs: C_straight, C_s, C_closed.
Place a Stream Filter (or Value List) so you can pick which curve drives the pipeline at a time.
Wire the chosen curve to the next component as `plan`.

### Step 2: Sampling
Place lf_curve_divide_V1.
- plan  <- chosen demo curve
- count <- Slider, default 70 (per CONTEXT.md Form-Generierung Defaults)
Outputs: P (sample points), T (curve params), N (tangents).

### Step 3: Parameter modulation (height, amplitude, frequency)
Place TWO Graph-Mapper components:
- gmap_height (target [0, 2400] mm)
- gmap_amp    (target [0, 100] mm)

(freq is a single double slider for the MVP, NOT modulated per-sample.)

Place TWO lf_param_along_curve_V1 components:

  Heights:
    t_list      <- T (from Step 2)
    gmap_values <- gmap_height output
    target_min  <- 0
    target_max  <- 2400
    -> V_heights

  Amps:
    t_list      <- T
    gmap_values <- gmap_amp output
    target_min  <- 0
    target_max  <- 100
    -> V_amps

(Skip the freq instance for MVP; use a single Number Slider freq=31.)

### Step 4: Wave PolyLines
Place lf_wave_line_V1:
- sample_pts <- P
- tangents   <- N
- t_list     <- T
- heights    <- V_heights
- amps       <- V_amps
- freq       <- Number Slider (default 31)
- z_steps    <- Number Slider (default 40, must be >= 2*freq for Nyquist)
-> W_a

Place lf_wave_phase_shift_V1 (same as above plus):
- phase      <- Number Slider (default 0.5)
-> W_b

### Step 5: Loft
Place lf_fin_loft_V1:
- wave_a <- W_a
- wave_b <- W_b
-> fins (List<Brep>)

### Step 6: Twist sanity check
Place lf_loft_twist_check_V1:
- fins <- fins (from Step 5)
Watch for Warning balloon. If lit yellow with "Twisted/invalid fins at indices: ..." the loft
direction is broken; STOP and check Step 4's wave-line construction.

### Step 7: Array + catalog
Place lf_fin_array_V1:
- fins         <- fins (from Step 5)
- cull_pattern <- Panel with "true, false" booleans, OR leave unwired (defaults to alt)
- max_count    <- Number Slider (default 13, integer)
-> F (DataTree<Brep>), Idx

Place lf_fin_catalog_V1: fin_tree <- F. Outputs Cat, Labels, Count.
Place lf_fin_metadata_V1: fin_tree <- F. Outputs Srf, Idx, BBox.
Place lf_fin_index_tags_V1: fin_tree <- F, anchor <- 1. Output T (DataTree<TextDot>).

### Step 8: Visual verification
- Right-click lf_fin_catalog_V1.Cat -> Bake. Confirm fins appear in Rhino viewport.
- Enable preview on lf_fin_index_tags_V1 -> see numbered tags 0..N-1 floating above each fin.
- Check lf_loft_twist_check_V1.Bad output via Panel: should be empty list.

## Demo Curve Run Matrix

| Curve        | Source     | Expected Fin Count (default sliders) | Notes                                |
| ------------ | ---------- | ------------------------------------ | ------------------------------------ |
| Straight     | C_straight | up to max_count=13                   | Cleanest case; baseline              |
| S-curve      | C_s        | up to 13                             | Tangent flips midway; check no twist |
| Half-circle  | C_closed   | up to 13                             | Closed curve; verify seam handling   |

Run all three through the Stream Filter and confirm Step 8 visual checks for each.

## Save Location

Save the resulting smoke .gh as `demo/02-smoke.gh`.
File MUST be under 5 MB (CONTRIBUTING.md Section 4); do NOT internalize the demo curves
since they are emitted programmatically by lf_demo_curves_V1.

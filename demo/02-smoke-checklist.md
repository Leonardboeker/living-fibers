# Phase 2 Smoke Test - Verification Checklist

After following demo/02-smoke-WIRING.md, run this checklist for EACH of the three demo plan
curves (straight, S-curve, half-circle).

For each curve, set the Stream Filter to that curve's output and re-solve.

## Per-Curve Checklist

Curve under test: [ ] straight   [ ] S-curve   [ ] half-circle

- [ ] lf_curve_divide_V1.P shows ~70 sample points along the plan curve in Rhino viewport
- [ ] lf_curve_divide_V1.T panel shows 71 doubles in plan curve domain
- [ ] lf_wave_line_V1.W bakes to ~70 PolyLineCurves climbing in +Z
- [ ] lf_wave_phase_shift_V1.W bakes to ~70 PolyLineCurves visibly OFFSET from W_a
- [ ] lf_fin_loft_V1.F bakes to ~70 ruled-surface Breps (visually narrow vertical lamellae)
- [ ] lf_loft_twist_check_V1.IsTwisted is all-false (or empty Bad list)
- [ ] No yellow Warning balloon on lf_loft_twist_check_V1
- [ ] lf_fin_array_V1.F is a DataTree with paths {0}, {1}, ..., {N-1} (use Tree Statistics)
- [ ] N (number of branches) <= max_count slider value (default 13)
- [ ] lf_fin_catalog_V1.Count outputs an int matching N
- [ ] lf_fin_metadata_V1.BBox shows N bounding boxes; all non-empty
- [ ] lf_fin_index_tags_V1 preview shows numeric labels "0", "1", ... above each fin
- [ ] Graph-Mapper drag on gmap_height visibly changes fin tops (taller / shorter)
- [ ] Graph-Mapper drag on gmap_amp visibly changes wave amplitude (wider / narrower fins)

## Cross-Curve Sanity

- [ ] Switching between the three curves produces fins along EACH curve's footprint (not
  stuck on the previous curve)
- [ ] For half-circle (closed curve): the fins follow the arc, no fin appears at the
  closure-seam location twice
- [ ] For S-curve: the array survives the tangent direction reversal at the inflection point
  with no twist warning

## Pass Criteria

Phase 2 passes when ALL items above are checked for ALL three curves.

If a row fails, capture:
- Which curve
- Which component
- Screenshot of the canvas + viewport
- Output of the Bad / IsTwisted / runtime-message panels

Then file the failure against the appropriate plan (02-01/02/03) for fix.

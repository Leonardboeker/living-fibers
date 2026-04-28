# Phase 2 Test Curves

These three demo plan curves are emitted programmatically by `lf_demo_curves_V1`.

If you need to build them by hand in Rhino instead (e.g. to bake into a demo `.gh`
file), the geometry is:

| Curve         | Type                  | Geometry                                                                |
|---------------|-----------------------|-------------------------------------------------------------------------|
| C_straight    | LineCurve             | (0,0,0) -> (3000,0,0) on world XY                                       |
| C_s           | NurbsCurve degree 3   | Interpolated through (0,0,0), (1000,1000,0), (2000,-1000,0), (3000,0,0) |
| C_closed      | ArcCurve (half-circle)| Center (0,0,0), normal +Z, radius 1500, sweep PI rad                    |

Manual recreation in Rhino:

1. `_Line` 0,0,0  3000,0,0                                  -> straight
2. `_InterpCrv` then click the 4 S-curve control points     -> S-curve
3. `_Arc` Center 0,0,0  Radius 1500  Start 0deg  End 180deg -> half-circle

Units: mm (per `.planning/phases/02-form-generation-fin-catalog/02-CONTEXT.md`
> Decisions > Einheiten).

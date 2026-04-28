# Phase 2: Form Generation + Fin Catalog - Context

**Gathered:** 2026-04-28
**Status:** Ready for planning

<domain>
## Phase Boundary

Plan-Kurve (offen, geschwungen, geschlossen) → numerierte Familie vertikaler Wave-Fin-Surfaces, Graph-Mapper-modulierbar, in Rhino-Viewport inspizierbar via Text-Tag-Indizes. Atomare GH-Komponenten ("eine Aufgabe = eine Komponente"). Walking skeleton: setzt das DataTree-Path-Schema, das alle späteren Phasen erben.

</domain>

<decisions>
## Implementation Decisions

### Form-Generierung Defaults
- Divide Steps Default: 70 (aus existing `felted pattern base.gh`)
- Wave-Frequenz B Default: 31
- Höhen-Default: 2400 mm (Term-3 begehbar — knapp unter Felt-It 3000mm)
- Linear-Array Count Default: 13

### Loft & DataTree
- Loft-Typ: Degree-1 V (ruled surface) — Trade: leichte Style-Änderung gegen viel bessere Unrollbarkeit in Phase 3
- Path-Schema-Setz-Punkt: `lf_fin_array_V1` setzt `{fin_index}`; Catalog konsumiert es
- Twist-Sanity-Check: separate Komponente `lf_loft_twist_check_V1` mit Warn-Output (nicht inline im Loft)
- Phase-Versatz Default: 0.5 * Wellenlängen-Periode (Standard Coffee-Bean)

### Inputs & Catalog
- Graph-Mapper-Integration: separate Komponente `lf_param_along_curve_V1` — sampelt User-eigenen Graph-Mapper entlang Plan-Kurve und gibt Werte als List<double> aus; Höhe/Frequenz/Amplitude konsumieren diesen Output
- Einheiten: mm hart-codiert; in STYLE.md zu dokumentieren
- Catalog-Visualisierung: `lf_fin_index_tags_V1` separate Komponente, Output Text-Dots; User entscheidet via GH-Preview ob sichtbar
- Per-Fin-Metadaten: parallele Trees mit identischem `{fin_index}` Schema (Surface, Index, BoundingBox separat) — Custom IGH_Goo verboten

</decisions>

<code_context>
## Existing Code Insights

### Reference Workflow

`felted pattern base.gh` (User's Downloads-Folder, nicht im Repo) zeigt:
- Curve → Divide Curve (Steps 70, Domain 0-1)
- Range → Sine via Graph-Mapper (B=31) → Multiplication → Unit Z
- Move + PolyLine + Join Curves → zwei phasenversetzte Wellenlinien
- Curve Middle → Scale NU (X 0.59, Z 0.34) — vermutlich profile-shaping
- Linear Array Count 13 → Cull Pattern alt/even → Merge → Loft

### Established Patterns (von Phase 1)

- C# Skripte: ASCII-only, `ref object` outputs, kein `out var`, kein Pattern-Matching (siehe `docs/STYLE.md`)
- Parallel-Save: jedes Skript in `templates/` UND `projects/living-fibers/` (siehe `docs/CONTRIBUTING.md`)
- File-Naming: `{snake_case_name}_V{N}.cs`

### Integration Points

- Skripte werden als C# Script-Komponenten in einer `demo/` `.gh` Datei verbunden — Phase 7 baut die finalen Demo-Dateien.
- Output von Phase 2 wird in Phase 3 (Unroll) konsumiert: Surface-Tree `{fin_index}`.

</code_context>

<specifics>
## Specific Ideas

- Komponenten-Liste (vorläufig, Plan kann anpassen):
  1. `lf_curve_divide_V1` — Plan-Curve in N Samples (FORM-02)
  2. `lf_param_along_curve_V1` — sample Graph-Mapper-Kurve entlang Plan-Curve t (FORM-05 helper)
  3. `lf_wave_line_V1` — eine vertikale Wellenlinie pro Sample (FORM-03)
  4. `lf_wave_phase_shift_V1` — phasenversetzte zweite Wellenlinie (FORM-04)
  5. `lf_fin_loft_V1` — Loft (degree-1 V) der zwei Wellenlinien zu Fin-Surface (FORM-06)
  6. `lf_loft_twist_check_V1` — Sanity-Check für Twist/Seam (FORM-06 helper)
  7. `lf_fin_array_V1` — Linear Array entlang Plan-Curve + Cull alt/even, setzt {fin_index} Path (FORM-07)
  8. `lf_fin_catalog_V1` — emittiert numerierten DataTree (CAT-01)
  9. `lf_fin_metadata_V1` — parallele Trees: Surface, Index, BoundingBox (CAT-02)
  10. `lf_fin_index_tags_V1` — Text-Dots im Viewport (CAT-03)

- Demo-Plan-Kurven (FORM-08): drei Test-Kurven in `templates/test-curves/` als interne `.3dm` oder als hard-coded Rhino-Polyline-Inputs in einer Test-`.gh`:
  - Gerade Linie 3000mm
  - S-Kurve (Bezier mit zwei Kontrollpunkten)
  - Halbkreis Radius 1500mm

</specifics>

<deferred>
## Deferred Ideas

- Real-Loft (NURBS) anstelle ruled surface — kann später als Variante dazukommen
- Profil-Skalierung (Scale NU mit X 0.59, Z 0.34 aus felted pattern base.gh) — falls visueller Look stark abweicht, in v2-Variante
- Kompilierte `.gha` (Phase 8 / v2)

</deferred>

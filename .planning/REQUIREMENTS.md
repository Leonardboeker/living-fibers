# Requirements: Living Fibers GH Plugin

**Defined:** 2026-04-28
**Core Value:** Eine Plan-Kurve rein → Toolpaths mit modulierten Geschwindigkeiten raus.

## v1 Requirements

Requirements für initialen Release (Term-3-Scope: Skript-Pack, kein kompiliertes .gha, kein Roboter-Export).

### Foundation

- [x] **FOUND-01**: Repo-Konventionen sind dokumentiert (style guide, ASCII-only, `ref object`, kein `out var`, kein Pattern-Matching) als referenzierbare Datei im Projekt
- [x] **FOUND-02**: Verzeichnis-Struktur steht: `templates/`, `projects/living-fibers/`, `demo/`, `.planning/` — Skripte werden parallel in `templates/` und `projects/living-fibers/` gespeichert
- [x] **FOUND-03**: `MACHINE_SETUP.md` dokumentiert Rhino-8-Version-Pin und lokale Pfade, sodass Kollaborator:innen das Projekt zum Laufen bringen
- [x] **FOUND-04**: Pre-commit-Check für `.gh`-Dateigröße (Internalized-Geometry-Bloat verhindern)
- [x] **FOUND-05**: Lint-Skript prüft C#-Style-Regeln (ASCII, keine modernen Features) vor Commit

### Form Generation

- [ ] **FORM-01**: User zeichnet beliebige Plan-Kurve in Rhino — Tool akzeptiert offen, geschwungen oder geschlossen
- [ ] **FORM-02**: `lf_curve_divide_V1` — Plan-Kurve wird in N Samples zerlegt (Parameter: Steps, Domain)
- [ ] **FORM-03**: `lf_wave_line_V1` — generiert eine vertikale Wellenlinie pro Sample mit Höhe Z, Sinus-Modulation entlang Kurvenparameter t
- [ ] **FORM-04**: `lf_wave_phase_shift_V1` — produziert zweite, phasenversetzte Wellenlinie für Coffee-Bean-Loft
- [ ] **FORM-05**: Höhe (Z), Frequenz (B), Amplitude/Tiefe sind separate Inputs, jeweils Graph-Mapper-fähig
- [ ] **FORM-06**: `lf_fin_loft_V1` — loftet die zwei phasenversetzten Wellenlinien zu einem Fin-Surface; Sanity-Check für Twist/Seam
- [ ] **FORM-07**: `lf_fin_array_V1` — appliziert Linear Array entlang Plan-Kurve mit Cull-Pattern für gerade/ungerade Lamellen
- [ ] **FORM-08**: Form-Generierung funktioniert für alle drei Demo-Plan-Kurven: gerade Linie, S-Kurve, Halbkreis/geschlossen

### Fin Catalog

- [ ] **CAT-01**: `lf_fin_catalog_V1` — emittiert nummerierte DataTree-Liste aller Fin-Surfaces mit Path-Schema `{fin_index}`
- [ ] **CAT-02**: Per-Fin-Metadaten werden in parallelen Trees mit identischem Path-Schema geführt (kein Custom-IGH_Goo)
- [ ] **CAT-03**: Catalog-Komponente macht Indizes als Text-Tags in Rhino-Viewport sichtbar (zum Debuggen)

### Unroll / Flat Patterns

- [ ] **UNROLL-01**: `lf_fin_unroll_V1` — Adapter über `surface_flatten_distortion_V1`; flacht jeden Fin in 2D ab
- [ ] **UNROLL-02**: `lf_unroll_distortion_heatmap_V1` — visualisiert Verzerrung pro Punkt als Heatmap (first-class Output)
- [ ] **UNROLL-03**: `lf_kink_detect_V1` — Adapter über `surface_kink_detect_V1`; markiert Knickkanten auf flachem Pattern
- [ ] **UNROLL-04**: Unroll-Path-Schema: `{fin_index}` für Per-Fin-Trees, `{fin_index; sample_index}` für Per-Sample-Daten
- [ ] **UNROLL-05**: Distortion-Threshold-Warnung: wenn Verzerrung > X% an einem Punkt, wird Fin in Output markiert

### Material Quantification

- [ ] **MAT-01**: `lf_material_area_V1` — berechnet m² pro Fin und Gesamt-m²
- [ ] **MAT-02**: `lf_material_roll_group_V1` — gruppiert Fins nach Bahnbreite (User-Input: verfügbare Roll-Breiten in mm)
- [ ] **MAT-03**: Output: Cut-Liste als Text/CSV-formatierter String (Fin-ID, Breite, Höhe, Fläche)

### Curvature Analysis

- [ ] **CURV-01**: `lf_curvature_3d_V1` — Adapter über `surface_curvature_mesh_V4`; sampled Krümmung auf 3D-Brep (NIE auf flachem Pattern)
- [ ] **CURV-02**: `lf_curvature_to_flat_map_V1` — transportiert Krümmungs-Skalar via UV-Korrespondenz vom 3D-Brep auf 2D-Flat-Pattern (neue Komponente, ohne Vorlage)
- [ ] **CURV-03**: Re-roll-Validierungstest: Re-Projektion 2D→3D liegt innerhalb 5% Positions-Fehler vom Original (Sanity-Check-Komponente)
- [ ] **CURV-04**: `lf_curvature_heatmap_V1` — Adapter über `surface_curvature_heatmap_V1`; visualisiert Krümmung auf flachem Pattern

### Toolpath Generation

- [ ] **TOOL-01**: `lf_toolpath_contour_V1` — generiert Contour-Toolpath-Linien auf flachem Pattern (Pattern-Optionen: zigzag/spiral als spätere v2)
- [ ] **TOOL-02**: `lf_toolpath_dash_V1` — Adapter über `curve_dash_pattern_V2`; appliziert Dash-Patterns
- [ ] **TOOL-03**: `lf_speed_from_curvature_V1` — mappt Krümmungs-Skalar → Geschwindigkeit (mm/s); Mapping-Funktion ist tunbar (linear / inverse / Graph-Mapper-driven)
- [ ] **TOOL-04**: `lf_toolpath_frame_pack_V1` — packt Toolpath-Punkte zu `(Plane, double speed)` Tuples als parallele Trees, Plane mit nicht-trivialem Tool-X (Singularity-vermeidend)
- [ ] **TOOL-05**: Output ist vendor-neutral: parallele Trees `(List<Plane>, List<double>)`, konsumierbar von Robot Components ODER visose/Robots
- [ ] **TOOL-06**: Constant-Speed-Baseline-Modus für Kalibrierungs-A/B-Test ist als Parameter verfügbar

### Demo + Integration

- [ ] **DEMO-01**: `demo/demo_straight.gh` — Demo-Datei mit gerader Plan-Kurve (Raumteiler), läuft End-to-End
- [ ] **DEMO-02**: `demo/demo_s_curve.gh` — Demo-Datei mit S-Kurve (organische Wand), läuft End-to-End
- [ ] **DEMO-03**: `demo/demo_closed.gh` — Demo-Datei mit Halbkreis/geschlossener Kurve (Höhle/Kabine), läuft End-to-End
- [ ] **DEMO-04**: README.md im Repo-Root erklärt Pipeline und verweist auf Demo-Dateien

## v2 Requirements

Deferred — explizit nach Term 3.

### Plugin Compilation

- **GHA-01**: Skripte werden zu kompiliertem `.gha`-Plugin gebündelt (`dotnet new grasshopper`, `net7.0`)
- **GHA-02**: Yak-Manifest und Distribution
- **GHA-03**: Custom GH-Tab "Living Fibers" mit gruppierten Komponenten
- **GHA-04**: Help-Texte und Icons pro Komponente

### Robot Export

- **ROBO-01**: Integration mit Robot Components v4.1.0 (ABB IRB 6700)
- **ROBO-02**: RAPID-Code-Export
- **ROBO-03**: Reichweiten- und Singularity-Check
- **ROBO-04**: Tool-Frame-Definition für End-Effector

### Advanced Toolpath

- **ADV-01**: Zigzag- und Spiral-Toolpath-Pattern
- **ADV-02**: 2D-Nesting für Filz-Bahnen-Optimierung (Material-Verschnitt minimieren)
- **ADV-03**: Toolpath-Visualisierung mit Geschwindigkeits-Color-Coding

## Out of Scope

| Feature | Reason |
|---------|--------|
| RAPID-Export im MVP | Roboter-Export ist v2; MVP liefert vendor-neutralen `(Plane, speed)` Output |
| Felt-It-Höhle als Pflicht-Output | Tool ist generisch — Felt-It ist nur eine mögliche Anordnung |
| UR-Roboter-Support | Arbeitsraum zu klein für die Flächen |
| Synthetische Bindemittel / Hybrid-Materialien | Studio-Fokus ist reine Wolle |
| Mobile App / Web-UI | Reines Grasshopper-Tool |
| Mega-Komponenten / Alleskönner-Skripte | Modularitäts-Konvention: eine Aufgabe = eine Komponente |
| Mode-Switch-Flags innerhalb einer Komponente | Splitten in separate Komponenten stattdessen |
| Custom IGH_Goo Datatypes | Parallele Trees mit identischem Path-Schema |

## Traceability

(Wird durch Roadmap-Erstellung gefüllt.)

| Requirement | Phase | Status |
|-------------|-------|--------|
| FOUND-01..05 | Phase 1 | Pending |
| FORM-01..08 | Phase 2 | Pending |
| CAT-01..03 | Phase 2 | Pending |
| UNROLL-01..05 | Phase 3 | Pending |
| MAT-01..03 | Phase 4 | Pending |
| CURV-01..04 | Phase 5 | Pending |
| TOOL-01..06 | Phase 6 | Pending |
| DEMO-01..04 | Phase 7 | Pending |

**Coverage:**
- v1 requirements: 38 total
- Mapped to phases: 38
- Unmapped: 0 ✓

---
*Requirements defined: 2026-04-28*
*Last updated: 2026-04-28 after initial definition*

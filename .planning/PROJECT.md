# Living Fibers GH Plugin

## What This Is

Ein Grasshopper-Skript-Pack (später kompiliertes .gha-Plugin) für Rhino 8, das Architekt:innen und Designer:innen erlaubt, aus einer beliebigen Plan-Kurve im Grundriss (gerade, geschwungen, geschlossen) eine Familie vertikaler Wellen-Fin-Lamellen aus Wollfilz zu generieren — inklusive Unroll, Materialbedarf, Krümmungs-Analyse und modulierten Filz-Toolpaths. Entwickelt im Studio-Projekt **Living Fibers** (IAAC Barcelona, MAA/MRAC, Term 2-3 2025/2026, Gruppe 1: Brooklyn Edsall, Elias El Asmar, Nikolaos Kalaitzidis, Nisanth Anil Menon, Leo).

## Core Value

**Eine Plan-Kurve rein → Toolpaths mit modulierten Geschwindigkeiten raus.** Wenn alles andere wackelt, muss diese Pipeline durchlaufen.

## Requirements

### Validated

(None yet — ship to validate)

### Active

- [ ] User zeichnet beliebige Plan-Kurve in Rhino (offen, geschwungen, geschlossen) — Tool akzeptiert sie als Input
- [ ] Form-Generierung: zwei phasenversetzte vertikale Wellen-Linien-Sets entlang der Plan-Kurve, geloftet zu Coffee-Bean-Lamellen (siehe Felt-It-Referenz)
- [ ] Höhen-Eingabe (Z) und Amplitude/Tiefe ("wie weit ragt die Form raus") als Parameter
- [ ] Variation entlang der Plan-Kurve via Graph-Mapper: Höhe, Frequenz, Amplitude pro Parameter t
- [ ] Fin-Katalog: nummerierte Liste aller Einzel-Surfaces zum Inspizieren
- [ ] Unroll/Flatten jedes Fins zu flachem Schnittmuster (wiederverwendet aus 55_C#_GH_Editor: surface_flatten_distortion_V1, surface_uv_spine_flatten_V1)
- [ ] Material-Quantifizierung: m² Filz gesamt, pro Bahnbreite gruppiert
- [ ] Krümmungs-Analyse auf flachen Schnittmustern: pro Punkt 3D-Krümmungswert (wiederverwendet: surface_curvature_heatmap, surface_curvature_mesh, surface_kink_detect)
- [ ] Toolpath-Linien auf flachen Schnittmustern mit modulierter Geschwindigkeit: hohe 3D-Krümmung → langsam (dichter verfilzt, versteift); niedrige Krümmung → schnell (lockerer Filz)
- [ ] Demo-Plan-Kurven funktionieren: gerade Linie (Raumteiler), S-Kurve (organische Wand), Halbkreis/geschlossen (Höhle)

### Out of Scope

- **Roboter-Export (ABB IRB 6700, PRC/Robots-ABB)** — eigene spätere Phase nach Term-3-Display
- **Synthetische Bindemittel oder Hybrid-Materialien** — Projekt fokussiert auf reine katalanische Wolle
- **Mobile App / Web-UI** — reines Grasshopper-Tool
- **UR-Roboter** — Arbeitsraum zu klein für die Flächen
- **Custom-GH-Definition für eine spezifische Geometrie** — Tool muss generisch sein, nicht auf Term-3-Display-Form festgelegt
- **Term-3-Display als Pflicht-Liefergegenstand** — Fabrikation läuft parallel; Tool-Output (Toolpaths + Geschwindigkeiten) ist der harte Scope

## Context

**Studio-Projekt Living Fibers (IAAC Barcelona, 2025/2026):** Forschung an robotischem Dry-Needle-Felting mit roher katalanischer Wolle. Eigener End-Effector für 6-Achs-Roboter mit Filznadeln. Lokale Verfilzung erzeugt strukturelle Versteifung ohne synthetische Bindemittel. Drei Typologien: Linked Panels, Permanent Formwork, Deployable Tension Structures.

**Form-Sprache (rekonstruiert aus existierendem GH-Workflow `felted pattern base.gh`):**
- Plan-Kurve im Grundriss → Divide Curve (z.B. 70 Steps, Domain 0-1)
- Range → Sine via Graph-Mapper (Frequenz B≈31) → Multiplication → Unit Z (Höhe)
- Move + PolyLine + Join Curves → zwei phasenversetzte Wellen-Linien
- Curve Middle → Scale NU (z.B. X 0.59, Z 0.34) für Profil-Variation
- Linear Array (z.B. Count 13) → Cull Pattern (gerade/ungerade) → Merge → Loft
- Lampen-Variante als zweite Referenz: Circle + Range/Sine+Cosine + Rebuild/Shatter → Weave → Loft

**Felt-It-Referenz** (`01_Recherche/Felt It.png`, `Felt It.pdf`): begehbare Filz-Höhle ca. 3000mm hoch, 1500mm tief, 3019mm breit — eine von vielen möglichen Anordnungen, kein Pflicht-Output des Tools.

**Wiederverwendbare Bausteine** (in `D:\Projekte\SynologyDrive\55_C#_GH_Editor\projects\unroll-surfaces\`):
- `surface_flatten_distortion_V1.cs` — Unroll mit Verzerrungsanalyse
- `surface_curvature_heatmap_V1.cs`, `surface_curvature_mesh_V1..V4.cs` — Krümmungs-Visualisierung
- `surface_kink_detect_V1.cs`, `surface_flatten_kink_lines_V1.cs` — Knick-Erkennung
- `curve_dash_pattern_V1..V2.cs` — Dash-Patterns auf Kurven
- `surface_uv_spine_flatten_V1.cs` — UV-Spine-Flatten

**Code-Konventionen** (aus `55_C#_GH_Editor\CLAUDE.md`):
- Rhino 8 / Grasshopper, C# Script-Komponente (Roslyn-Editor)
- Vor jedem Code-Schreiben `grasshopper_csharp_learnings.md` lesen (2300+ Zeilen API-Regeln)
- Nur ASCII, kein `out var`, kein Pattern-Matching, alle Outputs als `ref object`
- Skripte doppelt speichern: `templates/` UND `projects/living-fibers/`

**Modularitäts-Konvention (HART):**
Workflow muss in **möglichst kleine Einzel-Komponenten** zerlegt werden. **Eine Aufgabe = eine Komponente.** Jeder Schritt mit eigenen In/Out-Pins zum Inspizieren in Grasshopper. Kein Alleskönner-Skript. Ziel: einfaches Debuggen, jede Zwischenstufe sichtbar und ersetzbar.

## Constraints

- **Tech-Stack**: Rhino 8 + Grasshopper, C#-Script-Komponenten (Roslyn) — MVP. GHA-Plugin später.
- **Code-Stil**: ASCII-only, keine modernen C#-Features (kein `out var`, kein Pattern-Matching), `ref object` Outputs.
- **Modularität**: kleinteilig, eine Komponente pro Aufgabe.
- **Wiederverwendung**: existierende Skripte aus `55_C#_GH_Editor` einbauen, nicht neu schreiben.
- **Speicherorte**: Skripte parallel in `templates/` und `projects/living-fibers/` (Konvention aus 55_C#_GH_Editor).
- **Roboter-Ziel (für spätere Phase)**: ABB IRB 6700, voraussichtlich via PRC oder Robots-ABB.
- **Material**: rohe katalanische Wolle, Filzbahnen (Standard-Bahnbreiten in Material-Phase festzulegen).
- **Sync**: Projekt liegt auf Synology Drive — keine Build-Artefakte (`bin/`, `obj/`, `.gha`) committen, ist in `.gitignore`.

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Skript-Pack zuerst, GHA-Plugin später | MVP schnell lauffähig, Bundling kommt nach Term 3 | — Pending |
| Plan-Kurve als einziger Geometrie-Input | Generisch genug für gerade/gekrümmte/geschlossene Anwendungen | — Pending |
| Variation via Graph-Mapper pro Parameter | Vertraut für GH-User, kein neues UI-Konzept nötig | — Pending |
| Form-Generierung übernimmt Logik aus `felted pattern base.gh` | Form-Sprache ist gefunden, nicht neu erfinden | — Pending |
| Krümmung→Geschwindigkeit-Mapping als Hypothese | Strukturelle Versteifung durch dichteres Verfilzen ist Forschungsthese, validiert sich erst durch Filzen | — Pending |
| Roboter-Export ausgeklammert | Term-3-Scope auf Tool-Output reduziert; Fabrikation parallel | — Pending |
| Modular zerlegen, eine Aufgabe = eine Komponente | User-Anforderung: einfaches Debuggen, jede Zwischenstufe inspizierbar | — Pending |

## Evolution

This document evolves at phase transitions and milestone boundaries.

**After each phase transition** (via `/gsd:transition`):
1. Requirements invalidated? → Move to Out of Scope with reason
2. Requirements validated? → Move to Validated with phase reference
3. New requirements emerged? → Add to Active
4. Decisions to log? → Add to Key Decisions
5. "What This Is" still accurate? → Update if drifted

**After each milestone** (via `/gsd:complete-milestone`):
1. Full review of all sections
2. Core Value check — still the right priority?
3. Audit Out of Scope — reasons still valid?
4. Update Context with current state

---
*Last updated: 2026-04-28 after initialization*

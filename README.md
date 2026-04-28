# 58_Living_Fibers_GH_Plugin

> Angelegt am 2026-04-28.

## Plugin development

Grasshopper C# script-pack: Plan-Kurve rein -> modulierte Toolpaths raus. Six-stage pipeline
(Plan-curve -> Wave-fins -> Unroll -> Material -> Curvature -> Toolpath), built modular so jede
Zwischenstufe in Grasshopper inspizierbar ist. MVP ist ein Skript-Pack; ein kompiliertes
`.gha`-Plugin folgt nach Term 3.

### Directory map

```
templates/              - generic reusable C# scripts
projects/living-fibers/ - project-specific copies (parallel-save)
demo/                   - demo .gh files (Phase 7)
assets/                 - plugin-functional assets (icons, manifests)
docs/                   - conventions
.planning/              - gsd planning artifacts
```

### Documentation

- C# style guide: `docs/STYLE.md`
- Machine setup (Rhino 8 pin, junction recovery): `docs/MACHINE_SETUP.md`
- Contribution rules (parallel-save, versioning): `docs/CONTRIBUTING.md`

Status: Phase 1/7 (Foundation). See `.planning/ROADMAP.md`.

---


## Projekt-Steckbrief

- **Auftraggeber:** IAAC / Studio MRAC, Term 3 (2025/2026)
- **Team:** Brooklyn Edsall, Elias El Asmar, Leonard Elias Böker, Nikolaos Kalaitzidis, Nisanth Anil Menon
- **Studio-Tutoren:** Edouard Cabay, Pit Siebenaler
- **Status:** Konzept / Plugin-Setup
- **Start:** 2026-04-28
- **Deadline / Aufbau:** Studio Term 3 (Display / Exhibition)
- **Ort:** IAAC Poble Nou, Barcelona

## Kurzbeschreibung

Grasshopper-Script-Pack (spaeter Plugin) fuer das Studio-Projekt **"The Living Fibers"** — robotisches Dry-Needle-Felting auf katalanischer Wolle.

Designer zeichnet eine **Grundriss-Kurve** in Rhino. Das Tool generiert daraus eine Reihe vertikaler Wellen-Fins (variabel ueber die Plan-Kurve), entrollt sie zu flachen Filz-Schnittmustern, quantifiziert das benoetigte Filz-Material und erzeugt entlang der Krummungs-Information **Toolpath-Linien mit modulierter Geschwindigkeit** fuer den Roboter — hohe Krummung = langsam = dichte Verfilzung = strukturelle Versteifung.

**Ziel-Roboter:** ABB IRB 6700 (grosse Flaechen, UR zu klein). Robot-Output erfolgt ueber **PRC-Plugin** oder **Robots-ABB**, kommt in einer spaeteren Phase.

## Pipeline-Skizze

```
Plan-Kurve + Hoehe + Wellen-Parameter
   |
   v
[1] Form-Generator (Wellen-Fins entlang Plan-Kurve, variabel)
[2] Fin-Katalog (Liste numerierter Einzel-Surfaces)
[3] Unroll / Flatten (♻ surface_flatten_distortion_V1)
[4] Material-Quantifizierung (m² Filz, Bounding-Box, Nesting)
[5] Curvature-Heatmap (♻ surface_curvature_heatmap_V1)
[6] Toolpath + Speed-Modulation (Speed = f(Krummung))
[7] Robot-Export ABB IRB 6700 (PRC oder Robots-ABB) — spaetere Phase
```

## Code-Speicherort

C#-Skripte gehen nach Konvention in:

- `D:\Projekte\SynologyDrive\55_C#_GH_Editor\projects\living-fibers\`
- gleichzeitig generische Bausteine in `55_C#_GH_Editor\templates\`

Dieser Projektordner (`58_…`) haelt Recherche, Referenzen, Plaene, Renders, Doku und die GSD-`.planning/`.

## Bestehende Bausteine (wiederverwenden)

In `55_C#_GH_Editor\projects\unroll-surfaces\`:
- `surface_flatten_distortion_V1.cs`
- `surface_curvature_heatmap_V1.cs`
- `surface_curvature_mesh_V1..V4.cs`
- `surface_kink_detect_V1.cs` / `surface_flatten_kink_lines_V1.cs`
- `curve_dash_pattern_V1..V2.cs`

## Referenzen

- Blog Post: `D:\Projekte\SynologyDrive\#1_Website\Leo Website\IAAC BLOG POSTS\for the website\Robotics for Ecological Buildings - IAAC BLOG.pdf`
- Form-Studie "Felt It": `01_Recherche\` (Render + technische Zeichnungen)

## Aktueller Stand / Notizen

- 2026-04-28: Projekt angelegt, Briefing in README. Naechster Schritt: `/gsd:new-project` aus diesem Ordner.
- Offene Fragen fuer GSD-Discovery:
  1. Form-Sprache der Fins (Sinus / Bezier / Sweep / "Coffee-Bean"-Profil — User zeigt das Original-Script)
  2. Wie variieren die Fins entlang der Plan-Kurve? (Hoehe, Frequenz, Amplitude, Twist?)
  3. Wo schneidet der Filz-Vorrat (Bahnbreite, Standard-Rolle)?

---

## Ordnerstruktur

| Ordner | Inhalt |
|---|---|
| `00_Admin/` | Studio-Briefing, Submission-Texte |
| `01_Recherche/` | Blog-PDF, Felt-It-Reference, Vorbilder, Felting-Studien |
| `02_Bestand/` | Materialdaten Wolle, Roboter-Specs ABB IRB 6700 |
| `03_Entwurf/` | Form-Skizzen, Fin-Profil-Studien |
| `04_3D_Modelle/` | Aktive Rhino-/GH-Dateien (.3dm, .gh). Alte Versionen → `_archiv/` |
| `05_Zeichnungen/` | Plaene, Schnitte, Material-Stuecklisten als PDF |
| `06_Fertigung/` | Schnittmuster (DXF), Robot-Code-Exports |
| `07_3D_Druck/` | End-Effector-Halterungen, Mounts |
| `08_Renderings/` | Final-Renderings |
| `09_Medien/` | Foto/Video Aufbau & Robotic Sessions. **Junction → `E:\Medien\58_Living_Fibers_GH_Plugin\`** |

<!-- plugin section added 2026-04-28 -->

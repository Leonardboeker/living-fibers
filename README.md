<div align="center">

![Living Fibers Hero](assets/branding/hero.png)

# Living Fibers

**Parametric Grasshopper plugin for robotic dry needle-felting of Catalan wool.**

One plan curve in, an interlocking wave-fin dome out — fully animatable from straight wall to closed cocoon.

[![Rhino 8](https://img.shields.io/badge/Rhino-8-orange?style=flat-square)](https://www.rhino3d.com/)
[![Grasshopper](https://img.shields.io/badge/Grasshopper-bundled-green?style=flat-square)](https://www.grasshopper3d.com/)
[![.NET 4.8](https://img.shields.io/badge/.NET-4.8-512BD4?style=flat-square)](https://dotnet.microsoft.com/)
[![IAAC MAA](https://img.shields.io/badge/IAAC-MAA%20Term%203-D93939?style=flat-square)](https://iaac.net/)

<table>
<tr>
<td align="center" width="50%">

<img src="assets/branding/qr.png" alt="QR code linking to the repo" width="200"/>

`github.com/Leonardboeker/living-fibers`

</td>
<td align="left" width="50%">

**Scan to clone, watch the demo, or download the latest release.**

Tap a phone camera against the code — it lands on the GitHub page in two seconds. Great for studio reviews and presentations.

</td>
</tr>
</table>

</div>

---

## What it does

Living Fibers turns a single plan curve in Rhino into a family of vertical wave-fin lamellae and lofts them into interlocking ribbon surfaces. Every parameter — base bend, rib bend, cross-section length, bulge, color, transparency — sits on a single master timeline `T ∈ [0..1]` that morphs the structure through 8 smoothstep-eased stages: line → ribs → stations → cross-curves → loft → bulge → bend → closed dome.

Designed for the studio project **Living Fibers** at IAAC Barcelona, MAA/MRAC Term 3 — robotic dry needle-felting on raw Catalan wool with the ABB IRB 6700.

---

## Install

**Requirements:** Rhino 8 (Windows), .NET 4.8 (bundled with Rhino 8).

**Pre-built binary** — fastest:

1. Download `LivingFibers.gha` from the [Releases](../../releases) page.
2. Drop it into:
   ```
   %APPDATA%\Grasshopper\Libraries\
   ```
3. Restart Grasshopper. A new **Living Fibers** tab appears in the toolbar.

**Build from source:**

```bash
git clone https://github.com/Leonardboeker/living-fibers.git
cd living-fibers/src/LivingFibers
dotnet build -c Release
```

The post-build step auto-copies `LivingFibers.gha` to `%APPDATA%\Grasshopper\Libraries\`. Restart Grasshopper.

---

## Pipeline

```
LF Base  ->  LF Ribs  ->  LF Stations  ->  LF CrossDir  ┐
                                                         |
                                                         v
                                              LF XSec  ->  LF Fins  ->  Custom Preview
                                                                            ^
                                              LF Matte (Color x Mix x Trans)|
              LF Anim  ----> drives all of the above + LF Gate + LF IsoCam
```

Drop the components from the **Living Fibers** tab in the order above, wire them up, and scrub `MasterT` from 0 to 1.

---

## Components

| Tab | Component | What it does |
|---|---|---|
| 01 \| Curve | ![](src/LivingFibers/Icons/LF_Base.png) **LF Base** | Plan curve morphing from straight line to closed circle |
| 02 \| Ribs | ![](src/LivingFibers/Icons/LF_Ribs.png) **LF Ribs** | 3-point NURBS cantilever ribs from base stations |
| 02 \| Ribs | ![](src/LivingFibers/Icons/LF_Stations.png) **LF Stations** | Samples each rib into S+1 stations (points + tangents + t) |
| 03 \| Frames | ![](src/LivingFibers/Icons/LF_CrossDir.png) **LF CrossDir** | Local cross direction per station (Gram-Schmidt on base) |
| 04 \| Fins | ![](src/LivingFibers/Icons/LF_XSec.png) **LF XSec** | Wavy cross-section curves with spacing-aware length and phase-flip interlock |
| 04 \| Fins | ![](src/LivingFibers/Icons/LF_Fins.png) **LF Fins** | Lofts per-rib stacks of cross-sections into Brep ribbons |
| 06 \| Animation | ![](src/LivingFibers/Icons/LF_Anim.png) **LF Anim** | Master `T` driver, 8 smoothstep stages routed to all parameters |
| 06 \| Animation | ![](src/LivingFibers/Icons/LF_IsoCam.png) **LF IsoCam** | Auto-framing isometric camera that follows the centroid |
| 06 \| Animation | ![](src/LivingFibers/Icons/LF_Gate.png) **LF Gate** | Pass-through gate: data while `T < threshold`, empty after |
| 07 \| Display | ![](src/LivingFibers/Icons/LF_Matte.png) **LF Matte** | Two-color matte material with animated mix + transparency |

---

## Variants

The same component chain produces wildly different forms depending on the base curve and bend parameters. Four examples generated from a single Grasshopper definition:

<table>
<tr>
<td align="center" width="25%"><img src="assets/branding/variants/variant_1_straight.png" alt="Straight wall"/><br/><sub><b>Straight wall</b><br/>BaseBend = 0, BendA = 0</sub></td>
<td align="center" width="25%"><img src="assets/branding/variants/variant_2_quarter_arc.png" alt="90 degree arc"/><br/><sub><b>90 degree arc</b><br/>BaseBend = 0.25</sub></td>
<td align="center" width="25%"><img src="assets/branding/variants/variant_3_s_curve.png" alt="S-curve"/><br/><sub><b>S-curve</b><br/>Custom NURBS spine</sub></td>
<td align="center" width="25%"><img src="assets/branding/variants/variant_4_dome.png" alt="Closed dome"/><br/><sub><b>Closed dome</b><br/>BaseBend = 0.95, BendA = R</sub></td>
</tr>
</table>

---

## Animation stages

The `LF Anim` schedule routes `T in [0..1]` through eight equal-length, smoothstep-eased stages:

| T | Stage |
|---|---|
| 0.000 - 0.125 | Base curve grows |
| 0.125 - 0.250 | Ribs distribute |
| 0.250 - 0.375 | Stations populate |
| 0.375 - 0.500 | Cross-curves grow |
| 0.500 - 0.625 | Loft settles (red transparent -> opaque, then fades to sand) |
| 0.625 - 0.750 | Bulge wave appears |
| 0.750 - 0.875 | Cantilever Bend A applies |
| 0.875 - 1.000 | Base rounds to closed dome |

---

## Project context

| | |
|---|---|
| **Studio** | IAAC Barcelona, MAA/MRAC, Term 3 (2025/2026) |
| **Team** | Brooklyn Edsall, Elias El Asmar, Leonard Elias Boeker, Nikolaos Kalaitzidis, Nisanth Anil Menon |
| **Tutors** | Edouard Cabay, Pit Siebenaler |
| **Target robot** | ABB IRB 6700 |
| **Material** | Raw Catalan wool, dry needle-felted |
| **Output (deferred)** | Toolpaths with curvature-modulated speed via Robot Components |

---

## Repo layout

```
src/LivingFibers/             C# source, builds to LivingFibers.gha
  Components/
    Base/      LF Base
    Ribs/      LF Ribs, LF Stations
    Frames/    LF CrossDir
    Fins/      LF XSec, LF Fins
    Animation/ LF Anim, LF IsoCam, LF Gate
    Display/   LF Matte
  Icons/         24x24 PNG icons (embedded resources)
  LivingFibers.csproj
  LivingFibersInfo.cs

templates/                   Reusable C# script snippets
projects/living-fibers/      Earlier C# Script-component sources
demo/                        Demo .gh files
docs/                        Conventions, machine setup
.planning/                   GSD project planning artifacts
```

---

## License

Studio project - license TBD before public release.

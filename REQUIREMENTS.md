# GraphVG Requirements

Vision: a functional F# charting library similar to D3.js, Plotly.NET, FSharp.Charting, and XPlot built on SharpVG's primitives. The API should feel idiomatic to both F# and SharpVG — pipeline-friendly, immutable records, discriminated unions for variants, and `create`/`with*`/`to*` module patterns throughout.

## REQ-24: Gantt Chart

Timeline bars showing task start and end positions for project scheduling and schedule visualization.

```fsharp
// (yRow, xStart, xEnd) triples — yRow is the task row position
Series.gantt : (float * float * float) list -> Series
// SeriesKind: GanttBar of ends: float list
// Points stored as (xStart, yRow); ends stored in kind

let tasks =
    Series.gantt [
        1.0, 0.0,  3.0   // Task A: days 0–3
        2.0, 2.0,  7.0   // Task B: days 2–7
        3.0, 5.0, 10.0   // Task C: days 5–10
    ]
    |> Series.withLabel "Phase 1"
```

**Acceptance criteria:**

- Each task renders as a horizontal filled rectangle from xStart to xEnd at yRow.
- Bar height derived from `withPointRadius` (default ~40px canvas units).
- Multiple `GanttBar` series group correctly (each series is a phase/resource category, colored distinctly).
- Works with standard axis labels and tick formatting to show dates or day numbers.


## Gap analysis backlog (2026-12-24)

GraphVG has no formal release until this list is feature complete, so breaking API changes are fine.

From comparing GraphVG with the demo galleries of Plotly.NET, Vega-Lite, Chart.js, Observable Plot, ECharts, Matplotlib, and ScottPlot. Listed in priority order within each group.

### Chart basics

- **REQ-38: Value labels.** Show values on bars, stacked bars, and heatmap cells without one annotation per value.
- **REQ-39: Subplot titles and shared axes.** A title per panel, and an option for panels to share scales. Panels should also honor category and date axes, which they ignore today.
- **REQ-40: Accessibility text.** SVG `<title>` and `<desc>` for screen readers.

### Series

- **REQ-41: Horizontal stacked bars**, including diverging bars for survey results.
- **REQ-42: Box plot outliers.** Whiskers at 1.5 times the interquartile range, with outliers as points.
- **REQ-43: Smooth lines, density curves, and trend lines** as ready-made series.
- **REQ-44: Polar line, scatter, and rose charts.**
- **REQ-45: Contour plots.**
- **REQ-46: Sankey diagrams.**
- **REQ-47: Tree and network diagrams.**

Out of scope: 3D charts, maps, zooming and brushing, and animation. They do not fit a small library that outputs plain SVG without JavaScript.

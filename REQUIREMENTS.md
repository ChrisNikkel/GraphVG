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


## REQ-30: Calendar Heatmap

Day-of-week × week-of-year grid colored by value — the GitHub contribution graph pattern, useful for any daily time-series data.

```fsharp
// Input: (date, value) pairs — dates need not be contiguous
Series.calendarHeatmap : (System.DateTime * float) list -> Series
// SeriesKind: CalendarHeatmap
// Auto-lays out into week columns (X) × day-of-week rows (Y = 0..6, Mon–Sun)
// Missing days render as empty (no fill)

let activity =
    activityData
    |> Series.calendarHeatmap
    |> Graph.createWithSeries
    |> Graph.withTitle "Daily Commit Activity"
```

**Acceptance criteria:**

- Each day renders as a small square cell; cell size fills the canvas proportionally to the date span.
- X axis shows month abbreviations at the first week of each month.
- Y axis labels show day-of-week abbreviations (Mon–Sun).
- Color scale: white (zero/minimum) → accent color (maximum), using the theme's heatmap color scale.
- Color ramp rendered in right margin.
- Cells with missing data rendered as the background color.

## Gap analysis backlog (2026-12-24)

From comparing GraphVG with the demo galleries of Plotly.NET, Vega-Lite, Chart.js, Observable Plot, ECharts, Matplotlib, and ScottPlot. Listed in priority order within each group.

### Bugs

- **REQ-31: Area baseline.** `Series.area` closes the polygon from the last point straight to the first instead of filling down to zero, so areas can cross themselves (visible in the subplot gallery example).
- **REQ-32: Top legend overlap.** `LegendTop` draws over the title, and entries overlap each other.
- **REQ-33: Readable large numbers.** Default tick labels show `1e+06`; prefer `1,000,000` or `1M`.
- **REQ-34: Log scales in subplots.** Panels always use linear scales and ignore `Graph.withXScale` / `withYScale`.
- **REQ-48: Clip to the plot area.** Series that exceed an explicit range draw over the title and margins (visible in the dual-axis gallery example).

### Chart basics

- **REQ-35: Chart width and height.** Charts are always square. Allow a wide or tall aspect ratio.
- **REQ-36: Category axis.** Name the categories directly instead of writing a tick formatter over numeric positions.
- **REQ-37: Date axis.** Accept `DateTime` and tick on days, months, or years.
- **REQ-38: Value labels.** Show values on bars, stacked bars, and heatmap cells without one annotation per value.
- **REQ-39: Subplot titles and shared axes.** A title per panel, and an option for panels to share scales.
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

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



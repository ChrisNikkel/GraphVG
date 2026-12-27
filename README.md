# GraphVG

A .NET library for F# to generate graph and chart visuals as SVG using SharpVG.

_[Pull requests](https://github.com/ChrisNikkel/GraphVG/pulls) and [suggestions](https://github.com/ChrisNikkel/GraphVG/issues) are greatly appreciated._

[Source code on GitHub](https://github.com/ChrisNikkel/GraphVG)

[![CI](https://github.com/ChrisNikkel/GraphVG/actions/workflows/dotnet-ci.yml/badge.svg)](https://github.com/ChrisNikkel/GraphVG/actions/workflows/dotnet-ci.yml)

## Why GraphVG?

- Build graphs with an F#-first API instead of writing raw SVG by hand.
- Generate clean SVG output that can be embedded anywhere HTML/SVG is supported.
- Compose charts from reusable pieces: scales, axes, series, themes, annotations, and legends.
- Supports many chart types out of the box, from line, scatter, area, and bar charts to heatmaps, treemaps, and radar charts.
- Supports linear and logarithmic scales.
- Small dependency footprint: SharpVG for rendering and MathNet.Symbolics for plotting expressions.

## Installation

```bash
dotnet add package GraphVG
```

## GraphVG Goals

- Make graph generation in F# simple and pipeline-friendly.
- Keep rendering deterministic and testable.
- Use strong types to reduce invalid chart state.
- Keep visual customization explicit and composable.

## Gallery

<!-- GALLERY:START -->
<table>
<tr><td align="center" width="320"><img src="docs/examples/centered-axes.svg" width="280" alt="Centered Axes" /><br /><b>Centered Axes</b></td><td align="center" width="320"><img src="docs/examples/axis-styles.svg" width="280" alt="Axis Styling" /><br /><b>Axis Styling</b></td><td align="center" width="320"><img src="docs/examples/series-styles.svg" width="280" alt="Series Styling" /><br /><b>Series Styling</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/step-line.svg" width="280" alt="Step Line" /><br /><b>Step Line</b></td><td align="center" width="320"><img src="docs/examples/confidence-band.svg" width="280" alt="Confidence Band" /><br /><b>Confidence Band</b></td><td align="center" width="320"><img src="docs/examples/date-axis.svg" width="280" alt="Date Axis" /><br /><b>Date Axis</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/log-scale.svg" width="280" alt="Log Scale" /><br /><b>Log Scale</b></td><td align="center" width="320"><img src="docs/examples/stacked-area.svg" width="280" alt="Stacked Area" /><br /><b>Stacked Area</b></td><td align="center" width="320"><img src="docs/examples/stacked-area-percent.svg" width="280" alt="Normalized Stacked Area" /><br /><b>Normalized Stacked Area</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/streamgraph.svg" width="280" alt="Streamgraph" /><br /><b>Streamgraph</b></td><td align="center" width="320"><img src="docs/examples/bar-chart.svg" width="280" alt="Grouped Bar Chart" /><br /><b>Grouped Bar Chart</b></td><td align="center" width="320"><img src="docs/examples/waterfall.svg" width="280" alt="Waterfall Chart" /><br /><b>Waterfall Chart</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/pie-chart.svg" width="280" alt="Pie Chart" /><br /><b>Pie Chart</b></td><td align="center" width="320"><img src="docs/examples/parallel-sets.svg" width="280" alt="Parallel Sets" /><br /><b>Parallel Sets</b></td><td align="center" width="320"><img src="docs/examples/horizontal-bar.svg" width="280" alt="Horizontal Bar Chart" /><br /><b>Horizontal Bar Chart</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/tooltips.svg" width="280" alt="Tooltips" /><br /><b>Tooltips</b></td><td align="center" width="320"><img src="docs/examples/bubble-chart.svg" width="280" alt="Bubble Chart" /><br /><b>Bubble Chart</b></td><td align="center" width="320"><img src="docs/examples/heatmap.svg" width="280" alt="Heatmap" /><br /><b>Heatmap</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/calendar-heatmap.svg" width="280" alt="Calendar Heatmap" /><br /><b>Calendar Heatmap</b></td><td align="center" width="320"><img src="docs/examples/histogram.svg" width="280" alt="Histogram" /><br /><b>Histogram</b></td><td align="center" width="320"><img src="docs/examples/violin-plot.svg" width="280" alt="Violin Plot" /><br /><b>Violin Plot</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/box-plot.svg" width="280" alt="Box Plot" /><br /><b>Box Plot</b></td><td align="center" width="320"><img src="docs/examples/radar-chart.svg" width="280" alt="Radar Chart" /><br /><b>Radar Chart</b></td><td align="center" width="320"><img src="docs/examples/pie-chart-standalone.svg" width="280" alt="Pie Chart" /><br /><b>Pie Chart</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/donut-chart.svg" width="280" alt="Donut Chart" /><br /><b>Donut Chart</b></td><td align="center" width="320"><img src="docs/examples/plot-trig.svg" width="280" alt="Trig Functions" /><br /><b>Trig Functions</b></td><td align="center" width="320"><img src="docs/examples/plot-tan.svg" width="280" alt="tan(x) — Discontinuities" /><br /><b>tan(x) — Discontinuities</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/plot-gaussian.svg" width="280" alt="Gaussian + Derivative" /><br /><b>Gaussian + Derivative</b></td><td align="center" width="320"><img src="docs/examples/theme-gameboy-green.svg" width="280" alt="Theme: Game Boy Green" /><br /><b>Theme: Game Boy Green</b></td><td align="center" width="320"><img src="docs/examples/theme-crispy-commodore.svg" width="280" alt="Theme: Crispy Commodore" /><br /><b>Theme: Crispy Commodore</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/theme-ti-hue.svg" width="280" alt="Theme: TI Hue" /><br /><b>Theme: TI Hue</b></td><td align="center" width="320"><img src="docs/examples/theme-nes.svg" width="280" alt="Theme: NES" /><br /><b>Theme: NES</b></td><td align="center" width="320"><img src="docs/examples/theme-turtle.svg" width="280" alt="Theme: Turtle" /><br /><b>Theme: Turtle</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/dual-axis.svg" width="280" alt="Dual Y-Axis" /><br /><b>Dual Y-Axis</b></td><td align="center" width="320"><img src="docs/examples/funnel-conversion.svg" width="280" alt="Funnel Chart" /><br /><b>Funnel Chart</b></td><td align="center" width="320"><img src="docs/examples/funnel-pipeline.svg" width="280" alt="Sales Pipeline Funnel" /><br /><b>Sales Pipeline Funnel</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/lollipop.svg" width="280" alt="Lollipop Chart" /><br /><b>Lollipop Chart</b></td><td align="center" width="320"><img src="docs/examples/lollipop-horizontal.svg" width="280" alt="Horizontal Lollipop" /><br /><b>Horizontal Lollipop</b></td><td align="center" width="320"><img src="docs/examples/lollipop-comparison.svg" width="280" alt="Overlaid Lollipop" /><br /><b>Overlaid Lollipop</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/treemap-portfolio.svg" width="280" alt="Treemap" /><br /><b>Treemap</b></td><td align="center" width="320"><img src="docs/examples/treemap-budget.svg" width="280" alt="Treemap (Dark)" /><br /><b>Treemap (Dark)</b></td><td align="center" width="320"><img src="docs/examples/bullet-kpi.svg" width="280" alt="Bullet Chart" /><br /><b>Bullet Chart</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/bullet-manufacturing.svg" width="280" alt="Bullet Chart (Dark)" /><br /><b>Bullet Chart (Dark)</b></td><td align="center" width="320"><img src="docs/examples/hexbin-seismic.svg" width="280" alt="Hexbin Chart" /><br /><b>Hexbin Chart</b></td><td align="center" width="320"><img src="docs/examples/hexbin-collision.svg" width="280" alt="Hexbin Chart (Dark)" /><br /><b>Hexbin Chart (Dark)</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/ridgeline-response.svg" width="280" alt="Ridgeline / Joy Plot" /><br /><b>Ridgeline / Joy Plot</b></td><td align="center" width="320"><img src="docs/examples/ridgeline-exams.svg" width="280" alt="Ridgeline / Joy Plot (Dark)" /><br /><b>Ridgeline / Joy Plot (Dark)</b></td><td align="center" width="320"><img src="docs/examples/dumbbell-tutoring.svg" width="280" alt="Dumbbell Chart" /><br /><b>Dumbbell Chart</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/dumbbell-commute.svg" width="280" alt="Dumbbell Chart (Dark)" /><br /><b>Dumbbell Chart (Dark)</b></td><td align="center" width="320"><img src="docs/examples/bump-sales.svg" width="280" alt="Bump Chart" /><br /><b>Bump Chart</b></td><td align="center" width="320"><img src="docs/examples/bump-languages.svg" width="280" alt="Bump Chart (Dark)" /><br /><b>Bump Chart (Dark)</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/sunburst-headcount.svg" width="280" alt="Sunburst Diagram" /><br /><b>Sunburst Diagram</b></td><td align="center" width="320"><img src="docs/examples/sunburst-energy.svg" width="280" alt="Sunburst Diagram (Dark)" /><br /><b>Sunburst Diagram (Dark)</b></td><td align="center" width="320"><img src="docs/examples/stacked-bar-revenue.svg" width="280" alt="Stacked Bar Chart" /><br /><b>Stacked Bar Chart</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/stacked-bar-energy.svg" width="280" alt="Normalized Stacked Bar" /><br /><b>Normalized Stacked Bar</b></td><td align="center" width="320"><img src="docs/examples/stacked-bar-horizontal.svg" width="280" alt="Horizontal Stacked Bar" /><br /><b>Horizontal Stacked Bar</b></td><td align="center" width="320"><img src="docs/examples/stacked-bar-diverging.svg" width="280" alt="Diverging Stacked Bar (Survey)" /><br /><b>Diverging Stacked Bar (Survey)</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/strip-plot-reaction.svg" width="280" alt="Strip Plot" /><br /><b>Strip Plot</b></td><td align="center" width="320"><img src="docs/examples/strip-plot-overlay.svg" width="280" alt="Strip Plot with Box Overlay" /><br /><b>Strip Plot with Box Overlay</b></td><td align="center" width="320"><img src="docs/examples/subplots-regional.svg" width="280" alt="Subplots / Small Multiples" /><br /><b>Subplots / Small Multiples</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/subplots-mixed.svg" width="280" alt="Subplots — Mixed Types (Dark)" /><br /><b>Subplots — Mixed Types (Dark)</b></td><td align="center" width="320"><img src="docs/examples/subplots-log.svg" width="280" alt="Subplots — Logarithmic Y Scale" /><br /><b>Subplots — Logarithmic Y Scale</b></td><td align="center" width="320"><img src="docs/examples/subplots-titled-shared.svg" width="280" alt="Subplots — Titled & Shared Axes" /><br /><b>Subplots — Titled & Shared Axes</b></td></tr>
<tr><td align="center" width="320"><img src="docs/examples/slope-satisfaction.svg" width="280" alt="Slope Chart" /><br /><b>Slope Chart</b></td><td align="center" width="320"><img src="docs/examples/slope-energy.svg" width="280" alt="Slope Chart (Dark)" /><br /><b>Slope Chart (Dark)</b></td><td></td></tr>
</table>
<!-- GALLERY:END -->

## Examples

```fsharp
open GraphVG
open SharpVG

let points =
    [
        1.0, 1.0
        2.0, 1.4
        5.0, 2.0
        10.0, 2.6
        20.0, 3.2
        50.0, 4.0
        100.0, 4.7
    ]

let response =
    points
    |> Series.line
    |> Series.withLabel "Response"
    |> Series.withStrokeWidth 3.0

let samples =
    points
    |> Series.scatter
    |> Series.withLabel "Samples"
    |> Series.withPointRadius 6.0

let xScale = Scale.log (1.0, 100.0) (0.0, CommonMath.canvasSize) 10.0
let yScale = Scale.linear (0.0, 5.0) (CommonMath.canvasSize, 0.0)

let graph =
    Graph.create [ response; samples ] (1.0, 100.0) (0.0, 5.0)
    |> Graph.withXScale xScale
    |> Graph.withYScale yScale
    |> Graph.withTitle "Log Scale"
    |> Graph.withAxes
        (
            Some (Axis.create Bottom xScale |> Axis.withLabel "Input Scale"),
            Some (Axis.create Left yScale |> Axis.withLabel "Response")
        )
    |> Graph.withLegend (Legend.create LegendRight)

let svg = GraphVG.toSvg graph
let html = GraphVG.toHtml graph
```

Simple start:

```fsharp
let html =
    Graph.create [ unitCircle; lissajous ] (-1.2, 1.2) (-1.2, 1.2)
    |> Graph.withTheme Theme.light
    |> GraphVG.toHtml
```

Layout spacing is configurable per graph:

```fsharp
let spacious =
    LayoutSpacing.create 28.0 24.0 10.0 6.0

let svg =
    Graph.create [ response; samples ] (1.0, 100.0) (0.0, 5.0)
    |> Graph.withLayoutSpacing spacious
    |> GraphVG.toSvg
```

## Building GraphVG

Clone the repository:

```bash
git clone https://github.com/ChrisNikkel/GraphVG.git
cd GraphVG
```

Build:

```bash
dotnet build
```

Run tests:

```bash
dotnet test
```

Run the example gallery generator:

```bash
dotnet run --project Examples/Example
```

## Project Structure

```text
REQUIREMENTS.md     # Planned requirements/bugs
DESIGN.md           # Architecture and design notes
GraphVG/            # Main library (net8.0)
Examples/Example/   # Executable usage demo
Tests/              # xUnit and FsCheck test suite
```

## Documentation

- Design notes: [DESIGN.md](DESIGN.md)
- Requirements/backlog: [REQUIREMENTS.md](REQUIREMENTS.md)
- Developer guidance: [AGENTS.md](AGENTS.md)
- Contributing guide: [CONTRIBUTING.md](CONTRIBUTING.md)
- Security policy: [SECURITY.md](SECURITY.md)

## Support

Please submit bugs and feature requests [here](https://github.com/ChrisNikkel/GraphVG/issues).

## Library License

The library is available under the MIT license. For more information see [LICENSE.md](LICENSE.md).

## Maintainer(s)

- [@ChrisNikkel](https://github.com/ChrisNikkel)

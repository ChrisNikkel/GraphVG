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
<tr><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/sankey-energy.html"><img src="docs/examples/sankey-energy.svg" width="280" alt="Sankey Diagram" /></a><br /><b>Sankey Diagram</b></td><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/subplots-mixed.html"><img src="docs/examples/subplots-mixed.svg" width="280" alt="Subplots — Mixed Types (Dark)" /></a><br /><b>Subplots — Mixed Types (Dark)</b></td><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/streamgraph.html"><img src="docs/examples/streamgraph.svg" width="280" alt="Streamgraph" /></a><br /><b>Streamgraph</b></td></tr>
<tr><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/ridgeline-exams.html"><img src="docs/examples/ridgeline-exams.svg" width="280" alt="Ridgeline / Joy Plot (Dark)" /></a><br /><b>Ridgeline / Joy Plot (Dark)</b></td><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/sunburst-headcount.html"><img src="docs/examples/sunburst-headcount.svg" width="280" alt="Sunburst Diagram" /></a><br /><b>Sunburst Diagram</b></td><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/contour-lines.html"><img src="docs/examples/contour-lines.svg" width="280" alt="Iso-Contour Lines (Dark)" /></a><br /><b>Iso-Contour Lines (Dark)</b></td></tr>
<tr><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/calendar-heatmap.html"><img src="docs/examples/calendar-heatmap.svg" width="280" alt="Calendar Heatmap" /></a><br /><b>Calendar Heatmap</b></td><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/plot-gaussian.html"><img src="docs/examples/plot-gaussian.svg" width="280" alt="Gaussian + Derivative" /></a><br /><b>Gaussian + Derivative</b></td><td align="center" width="320"><a href="https://chrisnikkel.github.io/GraphVG/polar-wind-rose.html"><img src="docs/examples/polar-wind-rose.svg" width="280" alt="Wind Rose (Polar)" /></a><br /><b>Wind Rose (Polar)</b></td></tr>
</table>

<p align="center"><a href="https://chrisnikkel.github.io/GraphVG/"><b>Browse all 82 interactive examples →</b></a> · <a href="https://github.com/ChrisNikkel/GraphVG/wiki"><b>Wiki &amp; API Docs</b></a></p>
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
open GraphVG

let html =
    Chart.line [ 1.0, 2.0; 2.0, 3.5; 3.0, 3.0; 4.0, 5.2 ]
    |> Chart.withTitle "Quarterly Revenue"
    |> Chart.toHtml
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

- Quick API reference for humans & LLMs: [llms.txt](llms.txt)
- Wiki & API docs: [GraphVG Wiki](https://github.com/ChrisNikkel/GraphVG/wiki)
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

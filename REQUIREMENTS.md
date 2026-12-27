# GraphVG Requirements

Vision: a functional F# charting library similar to D3.js, Plotly.NET, FSharp.Charting, and XPlot built on SharpVG's primitives. The API should feel idiomatic to both F# and SharpVG — pipeline-friendly, immutable records, discriminated unions for variants, and `create`/`with*`/`to*` module patterns throughout.

## Gap analysis backlog (2026-12-24)

GraphVG has no formal release until this list is feature complete, so breaking API changes are fine.

From comparing GraphVG with the demo galleries of Plotly.NET, Vega-Lite, Chart.js, Observable Plot, ECharts, Matplotlib, and ScottPlot. Listed in priority order within each group.

### Series

- **REQ-44: Polar line, scatter, and rose charts.**
- **REQ-45: Contour plots.**
- **REQ-46: Sankey diagrams.**
- **REQ-47: Tree and network diagrams.**

Out of scope: 3D charts, maps, zooming and brushing, and animation. They do not fit a small library that outputs plain SVG without JavaScript.

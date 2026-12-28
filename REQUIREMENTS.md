# GraphVG Requirements

Vision: a functional F# charting library similar to D3.js, Plotly.NET, FSharp.Charting, and XPlot built on SharpVG's primitives. The API should feel idiomatic to both F# and SharpVG — pipeline-friendly, immutable records, discriminated unions for variants, and `create`/`with*`/`to*` module patterns throughout.

## Backlog

All items from the 2026-12-24 gap analysis have been implemented.

Out of scope: 3D charts, maps, zooming and brushing, and animation. They do not fit a small library that outputs plain SVG without JavaScript.

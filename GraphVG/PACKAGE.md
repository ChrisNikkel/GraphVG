# GraphVG

An F# library that generates charts as plain SVG or HTML, with no JavaScript. Built on [SharpVG](https://github.com/ChrisNikkel/SharpVG).

[See the chart gallery on GitHub](https://github.com/ChrisNikkel/GraphVG#gallery)

## Install

```bash
dotnet add package GraphVG
```

## Quick Start

```fsharp
open GraphVG

let svg =
    Chart.line [ 1.0, 2.0; 2.0, 3.5; 3.0, 3.0; 4.0, 5.2 ]
    |> Chart.withTitle "Quarterly Revenue"
    |> Chart.toSvg
```

Or compose multiple series with full control over scales, axes, and themes:

```fsharp
open GraphVG

let points = [ 1.0, 2.0; 2.0, 3.5; 3.0, 3.0; 4.0, 5.2 ]

Series.smoothLine points
|> Series.withLabel "Revenue"
|> Series.withStrokeWidth 3.0
|> Graph.createWithSeries
|> Graph.addSeries (Series.trendLine points |> Series.withLabel "Trend")
|> Graph.addSeries (Series.scatter points |> Series.withPointRadius 6.0)
|> Graph.withTheme Theme.editorial
|> Graph.withTitle "Quarterly Revenue"
|> Graph.withLegend (Legend.create LegendTop)
|> GraphVG.writeHtml "revenue.html"
```

Use `GraphVG.toSvg`, `GraphVG.toSvgChecked`, or `GraphVG.toHtml` to get a string instead of writing a file.

## Chart Types

- **Trends & XY**: line, smooth cubic spline, step, trend line, area, stacked area, streamgraph, and confidence band
- **Bars & Comparisons**: bar, horizontal bar, vertical/horizontal/diverging stacked bar, Gantt, lollipop, dumbbell, waterfall, funnel, bullet, slope, and bump
- **Distributions**: histogram, box (Tukey 1.5×IQR whiskers & outliers), Gaussian KDE density, violin, ridgeline, and strip plot
- **2D & Matrix**: scatter, bubble, heatmap, calendar heatmap, hexbin, and contour / filled contour
- **Polar & Part-to-Whole**: pie, donut, radar, polar line/scatter/area, wind/Nightingale rose, sunburst, treemap, and parallel sets
- **Flow & Network**: Sankey diagrams, hierarchical trees (top-down, left-right, radial), and force-directed / circular networks
- **Financial & Math**: candlestick, stock bars, and symbolic math expressions with `Plot` (`sin(x) * x^2`, derivatives, roots)

Charts also support modern and retro themes (`Theme.editorial`, `Theme.midnight`, `Theme.nord`, `Theme.okabeIto`, and more), legends, annotations, value labels, error bars, tooltips, log/date/category axes, dual Y axes, titled shared-axis subplots, SVG `<title>`/`<desc>` accessibility, semantic `class` groups, validation diagnostics, and an included `llms.txt` API guide.

## More

- [Live Gallery](https://chrisnikkel.github.io/GraphVG/)
- [Documentation Wiki](https://github.com/ChrisNikkel/GraphVG/wiki)
- [Changelog](https://github.com/ChrisNikkel/GraphVG/blob/main/CHANGELOG.md)
- [Report a bug](https://github.com/ChrisNikkel/GraphVG/issues)

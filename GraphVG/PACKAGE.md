# GraphVG

An F# library that generates charts as plain SVG or HTML, with no JavaScript. Built on [SharpVG](https://github.com/ChrisNikkel/SharpVG).

[See the chart gallery on GitHub](https://github.com/ChrisNikkel/GraphVG#gallery)

## Install

```bash
dotnet add package GraphVG
```

## Example

```fsharp
open GraphVG

let points = [ 1.0, 2.0; 2.0, 3.5; 3.0, 3.0; 4.0, 5.2 ]

Series.line points
|> Series.withLabel "Revenue"
|> Series.withStrokeWidth 3.0
|> Graph.createWithSeries
|> Graph.addSeries (Series.scatter points |> Series.withPointRadius 8.0)
|> Graph.withTheme Theme.light
|> Graph.withTitle "Quarterly Revenue"
|> GraphVG.writeHtml "revenue.html"
```

Use `GraphVG.toSvg` or `GraphVG.toHtml` to get a string instead of a file.

## Chart types

- Line, step, area, stacked area, streamgraph, and confidence band
- Bar, stacked bar, lollipop, dumbbell, waterfall, funnel, and bullet
- Scatter, bubble, strip plot, heatmap, calendar heatmap, and hexbin
- Histogram, box, violin, and ridgeline
- Pie, donut, radar, sunburst, treemap, parallel sets, slope, and bump
- Candlestick and stock bars
- Math expressions with `Plot`, such as `sin(x) * x^2`

Graphs also support themes, legends, annotations, error bars, tooltips, log scales, dual Y axes, and subplots.

## More

- [Documentation](https://github.com/ChrisNikkel/GraphVG/wiki)
- [Changelog](https://github.com/ChrisNikkel/GraphVG/blob/main/CHANGELOG.md)
- [Report a bug](https://github.com/ChrisNikkel/GraphVG/issues)

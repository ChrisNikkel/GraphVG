module StripPlotCharts

open GraphVG

// Fictional reaction-time measurements (ms) across three experimental conditions.
let reactionTimeGraph =
    let control   = Series.stripPlot 1.0 [ 312.0; 298.0; 341.0; 287.0; 325.0; 310.0; 295.0; 333.0; 305.0; 318.0 ] |> Series.withLabel "Control"
    let caffeine  = Series.stripPlot 2.0 [ 271.0; 284.0; 263.0; 278.0; 269.0; 291.0; 258.0; 275.0; 282.0; 267.0 ] |> Series.withLabel "Caffeine"
    let placebo   = Series.stripPlot 3.0 [ 308.0; 319.0; 295.0; 327.0; 301.0; 315.0; 290.0; 323.0; 307.0; 313.0 ] |> Series.withLabel "Placebo"
    Graph.create [ control; caffeine; placebo ] (0.5, 3.5) (240.0, 360.0)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Reaction Times by Condition (ms)"
    |> Graph.withLegend (Legend.create LegendTop)

// Strip overlaid on box plot — same data showing distribution + summary together.
let overlaidGraph =
    let values = [ 312.0; 298.0; 341.0; 287.0; 325.0; 310.0; 295.0; 333.0; 305.0; 318.0
                   271.0; 284.0; 263.0; 278.0; 269.0; 291.0; 258.0; 275.0; 282.0; 267.0 ]
    let strip = Series.stripPlot 1.0 values |> Series.withOpacity 0.6
    let box   = Series.boxAt 1.0 values |> Series.withOpacity 0.4
    Graph.create [ box; strip ] (0.0, 2.0) (240.0, 360.0)
    |> Graph.withTheme Theme.midnight
    |> Graph.withTitle "Distribution with Box Overlay"

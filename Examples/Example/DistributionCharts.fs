module DistributionCharts

open System
open GraphVG
open SharpVG

let private tau = 2.0 * Math.PI

let histogramGraph =
    let rng = Random(42)
    let values =
        [ for _ in 1 .. 300 ->
            let u1 = rng.NextDouble()
            let u2 = rng.NextDouble()
            5.0 + 1.5 * Math.Sqrt(-2.0 * Math.Log u1) * Math.Cos(tau / 2.0 * u2) ]
    Series.histogram values
    |> Series.withLabel "Count"
    |> Graph.createWithSeries
    |> Graph.withTheme (Theme.editorial |> Theme.withPlotBackground (Color.ofName AliceBlue))
    |> Graph.withTitle "Histogram"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)

let violinPlotGraph =
    let rng = Random(13)
    let sample mean std n =
        [ for _ in 1 .. n ->
            let u1 = rng.NextDouble()
            let u2 = rng.NextDouble()
            mean + std * Math.Sqrt(-2.0 * Math.Log u1) * Math.Cos(tau / 2.0 * u2) ]
    let groupA = Series.violinAt 1.0 (sample 5.0 1.2 120) |> Series.withLabel "Group A"
    let groupB = Series.violinAt 2.0 (sample 7.0 0.7 120) |> Series.withLabel "Group B"
    let groupC = Series.violinAt 3.0 (sample 4.5 2.0 120) |> Series.withLabel "Group C"
    let xScale = Scale.linear (0.0, 4.0) (0.0, CommonMath.canvasSize)
    let yScale = Scale.linear (0.0, 13.0) (CommonMath.canvasSize, 0.0)
    let labelFormatter value =
        match value with
        | 1.0 -> "A"
        | 2.0 -> "B"
        | 3.0 -> "C"
        | _ -> ""
    Graph.create [ groupA; groupB; groupC ] (0.0, 4.0) (0.0, 13.0)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Violin Plot"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)
    |> Graph.withAxes (
        Some (Axis.create Bottom xScale |> Axis.withRoundTicks 3 |> Axis.withTickFormat labelFormatter |> Axis.hideBoundsTick |> Axis.hideBoundsLabel),
        Some (Axis.create Left yScale |> Axis.withTicks 6))
    |> Graph.withLegend (Legend.create LegendRight)

let boxPlotGraph =
    let rng = Random(7)
    let sample mean std n =
        [ for _ in 1 .. n ->
            let u1 = rng.NextDouble()
            let u2 = rng.NextDouble()
            mean + std * Math.Sqrt(-2.0 * Math.Log u1) * Math.Cos(tau / 2.0 * u2) ]
    let groupA = Series.boxAt 1.0 (sample 5.0 1.2 80 @ [ 1.1; 9.6 ]) |> Series.withLabel "Group A"
    let groupB = Series.boxAt 2.0 (sample 6.5 0.8 80 @ [ 10.2 ]) |> Series.withLabel "Group B"
    let groupC = Series.boxAt 3.0 (sample 4.5 1.8 80 @ [ 11.1 ]) |> Series.withLabel "Group C"
    let xScale = Scale.linear (0.0, 4.0) (0.0, CommonMath.canvasSize)
    let yScale = Scale.linear (0.0, 12.0) (CommonMath.canvasSize, 0.0)
    let labelFormatter value =
        match value with
        | 1.0 -> "A"
        | 2.0 -> "B"
        | 3.0 -> "C"
        | _ -> ""
    Graph.create [ groupA; groupB; groupC ] (0.0, 4.0) (0.0, 12.0)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Box Plot (1.5×IQR Whiskers & Outliers)"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)
    |> Graph.withAxes (
        Some (Axis.create Bottom xScale |> Axis.withRoundTicks 3 |> Axis.withTickFormat labelFormatter |> Axis.hideBoundsTick |> Axis.hideBoundsLabel),
        Some (Axis.create Left yScale |> Axis.withTicks 6))
    |> Graph.withLegend (Legend.create LegendRight)

// Fictional delivery-time distributions compared as overlaid 1D kernel density curves.
let densityCurveGraph =
    let rng = Random(29)
    let sample mean std n =
        [ for _ in 1 .. n ->
            let u1 = rng.NextDouble()
            let u2 = rng.NextDouble()
            mean + std * Math.Sqrt(-2.0 * Math.Log u1) * Math.Cos(tau / 2.0 * u2) ]
    let express = Series.density (sample 24.0 4.5 160) |> Series.withLabel "Express (hrs)" |> Series.withStrokeWidth 2.5
    let standard = Series.density (sample 40.0 7.0 160) |> Series.withLabel "Standard (hrs)" |> Series.withStrokeWidth 2.5
    Graph.createWithSeries express
    |> Graph.addSeries standard
    |> Graph.withTheme Theme.editorial
    |> Graph.withLegend (Legend.create LegendTop)
    |> Graph.withTitle "Delivery Time Density Curves"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)

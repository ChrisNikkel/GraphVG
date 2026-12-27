module SubplotCharts

open GraphVG

// Fictional 2×2 small multiples — four regional sales trends on independent axes.
let regionalTrendsGraph =
    let months = [ 1.0; 2.0; 3.0; 4.0; 5.0; 6.0 ]
    let north   = List.map2 (fun x y -> x, y) months [ 42.0; 48.0; 51.0; 47.0; 55.0; 61.0 ]
    let south   = List.map2 (fun x y -> x, y) months [ 28.0; 31.0; 35.0; 38.0; 34.0; 40.0 ]
    let east    = List.map2 (fun x y -> x, y) months [ 63.0; 59.0; 67.0; 72.0; 70.0; 78.0 ]
    let west    = List.map2 (fun x y -> x, y) months [ 19.0; 22.0; 21.0; 26.0; 29.0; 31.0 ]
    let series =
        [ Series.area north |> Series.withLabel "North" |> Series.withPanel 0 0
          Series.area south |> Series.withLabel "South" |> Series.withPanel 0 1
          Series.area east  |> Series.withLabel "East"  |> Series.withPanel 1 0
          Series.area west  |> Series.withLabel "West"  |> Series.withPanel 1 1 ]
    Graph.create series (1.0, 6.0) (0.0, 80.0)
    |> Graph.withLayout (Grid(2, 2))
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Regional Sales — Monthly (units)"

// Fictional 1×3 small multiples — three chart types side by side on dark theme.
let mixedTypesGraph =
    let scatter = Series.scatter [ 1.0,2.0; 2.0,4.0; 3.0,3.0; 4.0,5.0; 5.0,4.5 ] |> Series.withPanel 0 0
    let bar     = Series.bar     [ 1.0,30.0; 2.0,45.0; 3.0,38.0; 4.0,52.0 ]       |> Series.withPanel 0 1
    let line    = Series.line    [ 0.0,1.0; 1.0,3.0; 2.0,2.0; 3.0,5.0; 4.0,4.0 ]  |> Series.withPanel 0 2
    Graph.create [ scatter; bar; line ] (0.0, 5.0) (0.0, 55.0)
    |> Graph.withLayout (Grid(1, 3))
    |> Graph.withTheme Theme.midnight
    |> Graph.withTitle "Scatter / Bar / Line — Side by Side"

// Fictional 1×2 small multiples with a logarithmic Y axis — latency growth across scales.
let logScaleSubplotsGraph =
    let requests = [ 1.0; 2.0; 3.0; 4.0; 5.0 ]
    let cache = List.map2 (fun x y -> x, y) requests [ 2.0; 8.0; 32.0; 128.0; 512.0 ]
    let storage = List.map2 (fun x y -> x, y) requests [ 15.0; 90.0; 600.0; 4200.0; 30000.0 ]
    let series =
        [
            Series.line cache |> Series.withLabel "Cache (ms)" |> Series.withPanel 0 0
            Series.line storage |> Series.withLabel "Storage (ms)" |> Series.withPanel 0 1
        ]
    Graph.create series (1.0, 5.0) (1.0, 50000.0)
    |> Graph.withYScale (Scale.log (1.0, 50000.0) (CommonMath.canvasSize, 0.0) 10.0)
    |> Graph.withLayout (Grid(1, 2))
    |> Graph.withTheme Theme.editorial
    |> Graph.withLegend (Legend.create LegendBottom)
    |> Graph.withTitle "Response Latency — Logarithmic Y Subplots"

// Fictional 1×2 titled subplots with shared Y scale, X categories, and bar value labels.
let titledSharedCategorySubplotsGraph =
    let online =
        Series.byCategory [ 42.0; 58.0; 51.0; 69.0 ]
        |> Series.bar
        |> Series.withLabel "Online"
        |> Series.withValueLabels
        |> Series.withPanel 0 0
    let retail =
        Series.byCategory [ 29.0; 34.0; 31.0; 44.0 ]
        |> Series.bar
        |> Series.withLabel "Retail"
        |> Series.withValueLabels
        |> Series.withPanel 0 1
    Graph.create [ online; retail ] (0.5, 4.5) (0.0, 80.0)
    |> Graph.withXCategories [ "Q1"; "Q2"; "Q3"; "Q4" ]
    |> Graph.withLayout (Grid(1, 2))
    |> Graph.withSharedAxes ShareY
    |> Graph.withPanelTitle 0 0 "Online Channel"
    |> Graph.withPanelTitle 0 1 "Retail Channel"
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Quarterly Orders by Channel (Shared Y)"
    |> Graph.withDescription "Side-by-side comparison of fictional quarterly orders for Online and Retail channels on a shared Y axis."

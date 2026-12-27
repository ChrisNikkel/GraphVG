module BarCharts

open GraphVG
open SharpVG

let barChartGraph =
    // Quarterly revenue (USD millions) by product line
    let quarters = [ 1.0; 2.0; 3.0; 4.0 ]
    let mkSeries label values =
        List.zip quarters values |> Series.bar |> Series.withLabel label
    let productA = mkSeries "Product A" [ 42.0; 55.0; 61.0; 73.0 ]
    let productB = mkSeries "Product B" [ 28.0; 31.0; 45.0; 52.0 ]
    let productC = mkSeries "Product C" [ 15.0; 22.0; 38.0; 41.0 ]
    let allSeries = [ productA; productB; productC ]
    let quarterFormatter value =
        match value with
        | 1.0 -> "Q1"
        | 2.0 -> "Q2"
        | 3.0 -> "Q3"
        | 4.0 -> "Q4"
        | _ -> ""
    let xScale = Scale.linear (0.5, 4.5) (0.0, CommonMath.canvasSize)
    let yScale = Scale.linear (0.0, 90.0) (CommonMath.canvasSize, 0.0)
    Graph.create allSeries (0.5, 4.5) (0.0, 90.0)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Quarterly Revenue by Product"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)
    |> Graph.withAxes (
        Some (Axis.create Bottom xScale |> Axis.withRoundTicks 4 |> Axis.withTickFormat quarterFormatter |> Axis.hideBoundsTick |> Axis.hideBoundsLabel),
        Some (Axis.create Left yScale |> Axis.withTicks 5 |> Axis.withLabel "$M"))
    |> Graph.withLegend (Legend.create LegendTop)

let waterfallGraph =
    // Annual cash flow bridge: starting cash → operating inflows/outflows → end balance
    // Points are (period index, delta); period 5 is marked as the running total bar
    let points =
        [ 0.0, 120.0   // starting balance
          1.0,  45.0   // product revenue
          2.0,  18.0   // services revenue
          3.0, -32.0   // cost of goods
          4.0, -24.0   // operating expenses
          5.0, -15.0   // R&D
          6.0,   0.0 ] // ending balance (total bar)
    let labels = [| "Start"; "Product"; "Services"; "COGS"; "OpEx"; "Research"; "End" |]
    let labelFormatter value =
        labels |> Array.tryItem (int value) |> Option.defaultValue ""
    let xScale = Scale.linear (-0.5, 6.5) (0.0, CommonMath.canvasSize)
    let yScale = Scale.linear (0.0, 200.0) (CommonMath.canvasSize, 0.0)
    Series.waterfall points
    |> Series.withTotalAt [ 0.0; 6.0 ]
    |> Series.withLabel "Cash ($M)"
    |> Graph.createWithSeries
    |> Graph.withXScale xScale
    |> Graph.withYScale yScale
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Annual Cash Flow Bridge"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)
    |> Graph.withAxes (
        Some (Axis.create Bottom xScale |> Axis.withRoundTicks 7 |> Axis.withTickFormat labelFormatter |> Axis.hideBoundsTick |> Axis.hideBoundsLabel),
        Some (Axis.create Left yScale |> Axis.withTicks 5 |> Axis.withLabel "$M"))

let parallelSetsGraph =
    // Fictional online retailer: traffic source → device type → purchase outcome
    let flows =
        [ [ "Search";   "Desktop"; "Purchase"  ], 420.0
          [ "Search";   "Desktop"; "Abandoned" ], 310.0
          [ "Search";   "Mobile";  "Purchase"  ], 185.0
          [ "Search";   "Mobile";  "Abandoned" ], 560.0
          [ "Social";   "Desktop"; "Purchase"  ],  95.0
          [ "Social";   "Desktop"; "Abandoned" ], 130.0
          [ "Social";   "Mobile";  "Purchase"  ], 240.0
          [ "Social";   "Mobile";  "Abandoned" ], 480.0
          [ "Direct";   "Desktop"; "Purchase"  ], 310.0
          [ "Direct";   "Desktop"; "Abandoned" ], 140.0
          [ "Direct";   "Mobile";  "Purchase"  ], 120.0
          [ "Direct";   "Mobile";  "Abandoned" ], 175.0 ]
    Series.parallelSets [ "Source"; "Device"; "Outcome" ] flows
    |> Graph.createWithSeries
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Retail Traffic: Source, Device, Outcome"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)

let pieChartGraph =
    // Global electricity generation mix (approximate IEA 2023 data)
    let values = [ 36.4; 22.5; 14.3; 9.4; 7.5; 9.9 ]
    let labels = [ "Coal"; "Natural Gas"; "Hydro"; "Nuclear"; "Wind and Solar"; "Other" ]
    Series.pie values
    |> Series.withSliceLabels labels
    |> Series.withLabel "Energy Mix"
    |> Graph.createWithSeries
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Global Electricity Generation 2023"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)

let horizontalBarGraph =
    // Average daily screen time (hours) by app category — Statista 2024 approximate
    let categories = [ 7.0; 6.0; 5.0; 4.0; 3.0; 2.0; 1.0 ]
    let labels = [| "Social"; "Video"; "Games"; "Browser"; "Music"; "Shopping"; "News" |]
    let values = [ 1.8; 1.5; 0.9; 0.7; 0.5; 0.4; 0.3 ]
    let points = List.zip values categories
    let series = points |> Series.horizontalBar |> Series.withLabel "Hours/day"
    let catFormatter value =
        labels |> Array.tryItem (7 - int value) |> Option.defaultValue ""
    let xScale = Scale.linear (0.0, 2.2) (0.0, CommonMath.canvasSize)
    let yScale = Scale.linear (0.5, 7.5) (CommonMath.canvasSize, 0.0)
    Graph.create [ series ] (0.0, 2.2) (0.5, 7.5)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Daily Screen Time by Category"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)
    |> Graph.withAxes (
        Some (Axis.create Bottom xScale |> Axis.withTicks 5 |> Axis.withTickFormat (sprintf "%.1fh") |> Axis.withLabel "Hours per day"),
        Some (Axis.create Left yScale |> Axis.withRoundTicks 7 |> Axis.withTickFormat catFormatter |> Axis.hideBoundsTick |> Axis.hideBoundsLabel))

// Fictional product release timeline across three phases — Gantt chart with date X axis.
let ganttReleaseGraph =
    let d month day = System.DateTime(2025, month, day)
    let planning =
        Series.ganttByDate
            [
                1.0, d 1 6, d 1 24
                2.0, d 1 20, d 2 14
            ]
        |> Series.withLabel "Planning"
    let build =
        Series.ganttByDate
            [
                3.0, d 2 10, d 3 21
                4.0, d 2 24, d 4 4
                5.0, d 3 17, d 4 18
            ]
        |> Series.withLabel "Build"
    let launch =
        Series.ganttByDate
            [
                6.0, d 4 14, d 5 2
                7.0, d 5 1, d 5 16
            ]
        |> Series.withLabel "Launch"
    Graph.createWithSeries planning
    |> Graph.addSeries build
    |> Graph.addSeries launch
    |> Graph.withYCategories [ "Discovery"; "Architecture"; "Core API"; "Web UI"; "Integration"; "Beta QA"; "Release" ]
    |> Graph.withXDates
    |> Graph.withTheme Theme.editorial
    |> Graph.withLegend (Legend.create LegendTop)
    |> Graph.withTitle "Product Release Schedule (Gantt)"
    |> Graph.withTitleStyle (TitleStyle.create 22.0 Center)

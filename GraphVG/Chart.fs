namespace GraphVG

open System

/// Unified chart wrapper across Graph, PieChart, RadarChart, and SlopeChart with ready-to-use defaults.
type Chart =
    | GraphChart of Graph
    | Pie of PieChart
    | Radar of RadarChart
    | Slope of SlopeChart

/// High-level, single-entry-point API for building, styling, validating, and rendering charts.
module Chart =

    let private applyDefaultLegend (graph : Graph) =
        let labeledCount = graph.Series |> List.filter (fun s -> s.Label.IsSome) |> List.length
        if graph.Legend.IsNone && labeledCount >= 2 then
            graph |> Graph.withLegend (Legend.create LegendTop)
        else graph

    /// Wraps an existing Graph without modifying its settings.
    let ofGraph (graph : Graph) =
        GraphChart graph

    /// Builds a GraphChart from one or more series using Theme.editorial and auto-legend when 2+ series are labeled.
    let ofSeries (seriesList : Series list) =
        match seriesList with
        | [] ->
            Graph.create [] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withTheme Theme.editorial
            |> GraphChart
        | first :: rest ->
            rest
            |> List.fold (fun graph series -> Graph.addSeries series graph) (Graph.createWithSeries first)
            |> Graph.withTheme Theme.editorial
            |> applyDefaultLegend
            |> GraphChart

    /// Creates a line chart from (x, y) points with Theme.editorial.
    let line (points : (float * float) list) =
        ofSeries [ Series.line points ]

    /// Creates a smooth monotone cubic spline chart from (x, y) points with Theme.editorial.
    let smoothLine (points : (float * float) list) =
        ofSeries [ Series.smoothLine points ]

    /// Creates a scatter chart from (x, y) points with Theme.editorial.
    let scatter (points : (float * float) list) =
        ofSeries [ Series.scatter points ]

    /// Creates an area chart from (x, y) points with Theme.editorial.
    let area (points : (float * float) list) =
        ofSeries [ Series.area points ]

    /// Creates a 1D kernel density chart from raw float values with Theme.editorial.
    let density (values : float list) =
        ofSeries [ Series.density values ]

    /// Creates a Gantt timeline chart from (taskName, xStart, xEnd) triples with Theme.editorial.
    let gantt (tasks : (string * float * float) list) =
        let names = tasks |> List.map (fun (name, _, _) -> name)
        let indexed = tasks |> List.mapi (fun i (_, startVal, endVal) -> float (i + 1), startVal, endVal)
        Series.gantt indexed
        |> Graph.createWithSeries
        |> Graph.withYCategories names
        |> Graph.withTheme Theme.editorial
        |> GraphChart

    /// Creates a vertical bar chart with named X categories and Theme.editorial.
    let bar (categories : string list) (values : float list) =
        Series.byCategory values
        |> Series.bar
        |> Graph.createWithSeries
        |> Graph.withXCategories categories
        |> Graph.withTheme Theme.editorial
        |> GraphChart

    /// Creates a horizontal bar chart with named Y categories (top to bottom) and Theme.editorial.
    let horizontalBar (categories : string list) (values : float list) =
        Series.byRow values
        |> Series.horizontalBar
        |> Graph.createWithSeries
        |> Graph.withYCategories categories
        |> Graph.withTheme Theme.editorial
        |> GraphChart

    /// Creates an auto-binned histogram from raw float values with Theme.editorial.
    let histogram (values : float list) =
        ofSeries [ Series.histogram values ]

    /// Creates a pie chart from (label, value) slices with Theme.editorial.
    let pie (slices : (string * float) list) =
        PieChart.create slices
        |> PieChart.withTheme Theme.editorial
        |> Pie

    /// Creates a donut chart from (label, value) slices with Theme.editorial.
    let donut (slices : (string * float) list) =
        PieChart.create slices
        |> PieChart.withInnerRadius 0.55
        |> PieChart.withTheme Theme.editorial
        |> Pie

    /// Creates a radar chart from shared axis names and (seriesName, values) pairs with Theme.editorial.
    let radar (axes : string list) (namedSeries : (string * float list) list) =
        let points =
            namedSeries
            |> List.map (fun (_, values) ->
                {
                    Axes = axes
                    Values = values
                })
        let labels = namedSeries |> List.map fst
        let baseChart = RadarChart.create points |> RadarChart.withTheme Theme.editorial
        if labels |> List.exists (fun label -> not (String.IsNullOrEmpty label)) then
            baseChart |> RadarChart.withLabels labels |> Radar
        else Radar baseChart

    /// Creates a slope chart comparing left and right values with Theme.editorial.
    let slope (leftLabel : string) (rightLabel : string) (items : (string * float * float) list) =
        let slopeItems =
            items
            |> List.map (fun (label, left, right) ->
                {
                    Label = label
                    Left = left
                    Right = right
                })
        SlopeChart.create slopeItems
        |> SlopeChart.withLeftLabel leftLabel
        |> SlopeChart.withRightLabel rightLabel
        |> SlopeChart.withTheme Theme.editorial
        |> Slope

    /// Sets the visible chart title (and SVG accessibility title unless overridden).
    let withTitle (title : string) (chart : Chart) =
        match chart with
        | GraphChart graph -> GraphChart (graph |> Graph.withTitle title)
        | Pie pieChart -> Pie (pieChart |> PieChart.withTitle title)
        | Radar radarChart -> Radar (radarChart |> RadarChart.withTitle title)
        | Slope slopeChart -> Slope (slopeChart |> SlopeChart.withTitle title)

    /// Sets the SVG <title> text for screen readers.
    let withAccessibleTitle (title : string) (chart : Chart) =
        match chart with
        | GraphChart graph -> GraphChart (graph |> Graph.withAccessibleTitle title)
        | Pie pieChart -> Pie (pieChart |> PieChart.withAccessibleTitle title)
        | Radar radarChart -> Radar (radarChart |> RadarChart.withAccessibleTitle title)
        | Slope slopeChart -> Slope (slopeChart |> SlopeChart.withAccessibleTitle title)

    /// Sets the SVG <desc> text for screen readers.
    let withDescription (description : string) (chart : Chart) =
        match chart with
        | GraphChart graph -> GraphChart (graph |> Graph.withDescription description)
        | Pie pieChart -> Pie (pieChart |> PieChart.withDescription description)
        | Radar radarChart -> Radar (radarChart |> RadarChart.withDescription description)
        | Slope slopeChart -> Slope (slopeChart |> SlopeChart.withDescription description)

    /// Applies a visual theme to any chart type.
    let withTheme (theme : Theme) (chart : Chart) =
        match chart with
        | GraphChart graph -> GraphChart (graph |> Graph.withTheme theme)
        | Pie pieChart -> Pie (pieChart |> PieChart.withTheme theme)
        | Radar radarChart -> Radar (radarChart |> RadarChart.withTheme theme)
        | Slope slopeChart -> Slope (slopeChart |> SlopeChart.withTheme theme)

    /// Sets the plot area width and height when the chart is a GraphChart.
    let withSize (width : float) (height : float) (chart : Chart) =
        match chart with
        | GraphChart graph -> GraphChart (graph |> Graph.withSize width height)
        | other -> other

    /// Validates the chart and returns any configuration warnings or errors.
    let validate (chart : Chart) : Diagnostic list =
        let warn code message hint =
            {
                Severity = DiagnosticSeverity.Warning
                Code = code
                Message = message
                Hint = hint
            }
        match chart with
        | GraphChart graph -> Validation.validate graph
        | Pie pieChart ->
            let validSlices = pieChart.Slices |> List.filter (fun (_, v) -> Double.IsFinite v && v > 0.0)
            if validSlices.IsEmpty then
                [ warn "EMPTY_PIE" "PieChart has no positive finite slices." (Some "Provide at least one (label, value) pair with value > 0.") ]
            else []
        | Radar radarChart ->
            if radarChart.Series.IsEmpty then
                [ warn "EMPTY_RADAR" "RadarChart has no series." (Some "Provide at least one RadarPoint with 3 or more axes.") ]
            elif radarChart.Series.[0].Axes.Length < 3 then
                [ warn "TOO_FEW_RADAR_AXES" "RadarChart requires at least 3 axes." (Some "Provide at least 3 axis names and matching values.") ]
            else []
        | Slope slopeChart ->
            let validItems = slopeChart.Items |> List.filter (fun it -> Double.IsFinite it.Left && Double.IsFinite it.Right)
            if validItems.IsEmpty then
                [ warn "EMPTY_SLOPE" "SlopeChart has no finite items." (Some "Provide at least one SlopeItem with finite Left and Right values.") ]
            else []

    /// Renders any chart to an SVG string.
    let toSvg (chart : Chart) : string =
        match chart with
        | GraphChart graph -> GraphVG.toSvg graph
        | Pie pieChart -> PieChart.toSvg pieChart
        | Radar radarChart -> RadarChart.toSvg radarChart
        | Slope slopeChart -> SlopeChart.toSvg slopeChart

    /// Renders any chart to a standalone HTML page.
    let toHtml (chart : Chart) : string =
        match chart with
        | GraphChart graph -> GraphVG.toHtml graph
        | Pie pieChart -> PieChart.toHtml pieChart
        | Radar radarChart -> RadarChart.toHtml radarChart
        | Slope slopeChart -> SlopeChart.toHtml slopeChart

    /// Writes any chart's SVG output to a file.
    let writeSvg (path : string) (chart : Chart) =
        System.IO.File.WriteAllText(path, toSvg chart)

    /// Writes any chart's HTML output to a file.
    let writeHtml (path : string) (chart : Chart) =
        System.IO.File.WriteAllText(path, toHtml chart)

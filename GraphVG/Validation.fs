namespace GraphVG

open System
open CommonMath

/// Severity of a graph validation finding.
[<RequireQualifiedAccess>]
type DiagnosticSeverity =
    | Warning
    | Error

/// A structured validation finding with an actionable hint for callers.
type Diagnostic =
    {
        Severity : DiagnosticSeverity
        Code : string
        Message : string
        Hint : string option
    }

/// Inspects a Graph for configuration issues that cause blank, clipped, or misleading charts.
module Validation =

    let private mkDiagnostic severity code message hint =
        {
            Severity = severity
            Code = code
            Message = message
            Hint = hint
        }

    let private isSeriesEmpty (series : Series) =
        match series.Kind with
        | Bullet bullets -> bullets.IsEmpty
        | Sunburst nodes -> nodes.IsEmpty
        | ParallelSets(dimensions, flows) -> dimensions.Length < 2 || flows.IsEmpty
        | CalendarHeatmap entries -> entries.IsEmpty
        | Contour grid -> (Contour.zRange grid).IsNone
        | Candlestick bars | StockBar bars -> bars.IsEmpty
        | _ -> series.Points.IsEmpty

    let private hasSunburstCycle (nodes : SunburstNode list) =
        let parentByLabel =
            nodes
            |> List.choose (fun n ->
                if isNull n.Label then None
                else Some (n.Label, n.Parent |> Option.filter (not << isNull)))
            |> Map.ofList
        let rec walksIntoCycle visited label =
            if Set.contains label visited then true
            else
                match Map.tryFind label parentByLabel |> Option.flatten with
                | None -> false
                | Some parent -> walksIntoCycle (Set.add label visited) parent
        parentByLabel |> Map.keys |> Seq.exists (walksIntoCycle Set.empty)

    let private checkScale axisName (scale : Scale) (values : float list) =
        match scale with
        | Scale.Linear((lo, hi), _) ->
            if not (Double.IsFinite lo && Double.IsFinite hi) then
                [ mkDiagnostic DiagnosticSeverity.Error "NON_FINITE_SCALE" (sprintf "%s scale domain contains non-finite bounds (%g, %g)." axisName lo hi) (Some "Use finite minimum and maximum domain bounds.") ]
            elif abs (hi - lo) < epsilon then
                [ mkDiagnostic DiagnosticSeverity.Warning "DEGENERATE_SCALE" (sprintf "%s scale domain has zero span (%g, %g)." axisName lo hi) (Some "Provide a wider domain or use Graph.createWithSeries for automatic padding.") ]
            else []
        | Scale.Log((lo, hi), _, logBase) ->
            [
                if not (Double.IsFinite logBase) || logBase <= 1.0 then
                    yield mkDiagnostic DiagnosticSeverity.Error "INVALID_LOG_BASE" (sprintf "%s log scale base %g must be greater than 1." axisName logBase) (Some "Use a log base greater than 1 such as 10.0 or 2.0.")
                if not (Double.IsFinite lo && Double.IsFinite hi) || lo <= 0.0 || hi <= 0.0 then
                    yield mkDiagnostic DiagnosticSeverity.Error "INVALID_LOG_DOMAIN" (sprintf "%s log scale domain (%g, %g) must be strictly positive." axisName lo hi) (Some "Set positive bounds for logarithmic scales, or switch to Scale.linear.")
                if values |> List.exists (fun v -> Double.IsFinite v && v <= 0.0) then
                    yield mkDiagnostic DiagnosticSeverity.Warning "NON_POSITIVE_LOG_DATA" (sprintf "Visible series contains zero or negative values on logarithmic %s axis." axisName) (Some "Filter out values <= 0 or switch to a linear scale.")
            ]

    let private isCartesian (kind : SeriesKind) =
        match kind with
        | ParallelSets _ | Pie _ | Funnel _ | Treemap _ | Bullet _ | Sunburst _ | CalendarHeatmap _ -> false
        | _ -> true

    /// Validates a Graph and returns all warnings and errors found.
    let validate (graph : Graph) : Diagnostic list =
        let visibleSeries = graph.Series |> List.filter (fun s -> s.Visible)
        let diagnostics = ResizeArray<Diagnostic>()

        if graph.Series.IsEmpty then
            diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "EMPTY_GRAPH" "Graph has no series." (Some "Add at least one Series via Graph.create, Graph.createWithSeries, or Graph.addSeries."))
        elif visibleSeries.IsEmpty then
            diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "ALL_SERIES_HIDDEN" "All series in the graph have Visible = false." (Some "Set Series.withVisible true on at least one series."))

        if graph.Theme.Pens.IsEmpty then
            diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "EMPTY_THEME_PENS" "Theme.Pens is empty; series will fall back to AxisPen." (Some "Use a built-in theme such as Theme.light or provide at least one pen via Theme.withPens."))

        match graph.Legend with
        | Some legend when legend.Position <> LegendHidden ->
            let anyLabeled = graph.Series |> List.exists (fun s -> s.Label.IsSome)
            if not anyLabeled && not graph.Series.IsEmpty then
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "UNLABELED_LEGEND" "Legend is enabled but no series has a label." (Some "Call Series.withLabel on series you want listed in the legend."))
        | _ -> ()

        match graph.Layout with
        | SubplotLayout.Grid(rows, cols) ->
            if rows <= 0 || cols <= 0 then
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Error "INVALID_GRID_LAYOUT" (sprintf "Grid(%d, %d) requires positive row and column counts." rows cols) (Some "Pass positive dimensions such as Grid(1, 2) or Grid(2, 2)."))
            elif rows > 50 || cols > 50 then
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "LARGE_GRID_LAYOUT" (sprintf "Grid(%d, %d) exceeds the 50x50 cap and will be clamped." rows cols) (Some "Use at most 50 rows and 50 columns."))
            for index, series in graph.Series |> List.indexed do
                match series.Panel with
                | Some (r, c) when rows > 0 && cols > 0 && (r < 0 || r >= rows || c < 0 || c >= cols) ->
                    diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "PANEL_OUT_OF_RANGE" (sprintf "Series[%d] targets panel (%d, %d) outside Grid(%d, %d)." index r c rows cols) (Some "Use 0-based panel indices within the grid dimensions."))
                | _ -> ()
        | SubplotLayout.Single -> ()

        // Per-series checks
        for index, series in visibleSeries |> List.indexed do
            if isSeriesEmpty series then
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "EMPTY_SERIES" (sprintf "Visible series[%d] has no data points." index) (Some "Check that input data is non-empty and contains finite numbers."))

            match series.Kind with
            | Bubble sizes when sizes.Length <> series.Points.Length ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "MISMATCHED_SERIES_LENGTH" (sprintf "Bubble series[%d] has %d sizes for %d points." index sizes.Length series.Points.Length) (Some "Use Series.bubble with (x, y, size) triples so points and sizes stay aligned."))
            | Heatmap values when values.Length <> series.Points.Length ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "MISMATCHED_SERIES_LENGTH" (sprintf "Heatmap series[%d] has %d values for %d points." index values.Length series.Points.Length) (Some "Use Series.heatmap with (col, row, value) triples."))
            | Band highs when highs.Length <> series.Points.Length ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "MISMATCHED_SERIES_LENGTH" (sprintf "Band series[%d] has %d upper bounds for %d points." index highs.Length series.Points.Length) (Some "Use Series.band with (x, yLow, yHigh) triples."))
            | Dumbbell x2s when x2s.Length <> series.Points.Length ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "MISMATCHED_SERIES_LENGTH" (sprintf "Dumbbell series[%d] has %d end values for %d points." index x2s.Length series.Points.Length) (Some "Use Series.dumbbell with (yRow, x1, x2) triples."))
            | GanttBar ends when ends.Length <> series.Points.Length ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "MISMATCHED_SERIES_LENGTH" (sprintf "GanttBar series[%d] has %d end values for %d tasks." index ends.Length series.Points.Length) (Some "Use Series.gantt with (yRow, xStart, xEnd) triples."))
            | Hexbin radius when not (Double.IsFinite radius) || radius <= 0.0 ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Error "INVALID_HEXBIN_RADIUS" (sprintf "Hexbin series[%d] has invalid radius %g." index radius) (Some "Pass a positive finite radius to Series.hexbin."))
            | Sunburst nodes when hasSunburstCycle nodes ->
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "SUNBURST_CYCLE" (sprintf "Sunburst series[%d] contains cyclic Parent links." index) (Some "Ensure Parent links form an acyclic tree rooted at nodes with Parent = None."))
            | _ -> ()

            // Check if all points of a cartesian series fall completely outside the plot bounds in Single layout
            if graph.Layout = SubplotLayout.Single && isCartesian series.Kind && not series.Points.IsEmpty then
                let xMin, xMax = Scale.domain graph.XScale
                let yScale =
                    match series.YAxis with
                    | YLeft -> graph.YScale
                    | YRight -> graph.YScaleRight |> Option.defaultValue graph.YScale
                let yMin, yMax = Scale.domain yScale
                let xLo, xHi = min xMin xMax, max xMin xMax
                let yLo, yHi = min yMin yMax, max yMin yMax
                let anyInBounds =
                    series.Points
                    |> List.exists (fun (x, y) ->
                        Double.IsFinite x && Double.IsFinite y
                        && x >= xLo - epsilon && x <= xHi + epsilon
                        && y >= yLo - epsilon && y <= yHi + epsilon)
                if not anyInBounds then
                    let hint =
                        match series.Kind with
                        | HorizontalBar | HorizontalLollipop | HorizontalStackedBar | HorizontalNormalizedStackedBar ->
                            Some "Horizontal series use (value, row) points; pair Series.byRow with Graph.withYCategories or widen X/Y bounds."
                        | GanttBar _ ->
                            Some "GanttBar uses (yRow, xStart, xEnd) triples; pair with Graph.withYCategories or widen X/Y bounds."
                        | _ ->
                            Some "Widen the X/Y domain or use Graph.createWithSeries for automatic bounds."
                    diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "POINTS_CLIPPED" (sprintf "All points in series[%d] fall outside the visible plot domain." index) hint)

        // Check mismatched stacked series lengths
        let stackedKinds =
            [ StackedArea; NormalizedStackedArea; Streamgraph; StackedBar; NormalizedStackedBar; HorizontalStackedBar; HorizontalNormalizedStackedBar ]
        for kind in stackedKinds do
            let lengths =
                visibleSeries
                |> List.filter (fun s -> s.Kind = kind)
                |> List.map (fun s -> s.Points.Length)
                |> List.distinct
            if lengths.Length > 1 then
                diagnostics.Add(mkDiagnostic DiagnosticSeverity.Warning "MISMATCHED_STACK_LENGTHS" (sprintf "Stacked %A series have mismatched point counts (%s)." kind (lengths |> List.map string |> String.concat ", ")) (Some "Missing positions are padded with 0; align point lists for predictable stacks."))

        // Check scales
        let cartesianSeries = visibleSeries |> List.filter (fun s -> isCartesian s.Kind)
        let xValues = cartesianSeries |> List.collect (fun s -> s.Points |> List.map fst)
        let leftYValues = cartesianSeries |> List.filter (fun s -> s.YAxis = YLeft) |> List.collect (fun s -> s.Points |> List.map snd)
        let rightYValues = cartesianSeries |> List.filter (fun s -> s.YAxis = YRight) |> List.collect (fun s -> s.Points |> List.map snd)

        diagnostics.AddRange(checkScale "X" graph.XScale xValues)
        diagnostics.AddRange(checkScale "Y" graph.YScale leftYValues)
        match graph.YScaleRight with
        | Some rightScale -> diagnostics.AddRange(checkScale "Right Y" rightScale rightYValues)
        | None -> ()

        diagnostics |> Seq.toList

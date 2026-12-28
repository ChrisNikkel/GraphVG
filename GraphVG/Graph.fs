namespace GraphVG

open System
open SharpVG
open CommonMath

type DomainPolicy =
    | IncludeZero
    | Tight
    | Padded of float

type Graph =
    {
        Series : Series list
        XScale : Scale
        YScale : Scale
        YScaleRight : Scale option
        XAxis : Axis option
        YAxis : Axis option
        RightAxis : Axis option
        Theme : Theme
        Title : string option
        AccessibleTitle : string option
        Description : string option
        TitleStyle : TitleStyle
        Annotations : Annotation list
        Legend : Legend option
        DomainPolicy : DomainPolicy
        LayoutSpacing : LayoutSpacing
        Width : float
        Height : float
        Layout : SubplotLayout
        PanelTitles : Map<int * int, string>
        SharedAxes : SharedAxes
    }

module Graph =

    // ── Internal helpers ────────────────────────────────────────────────────────

    let private pixelRangeOf (scale : Scale) =
        match scale with
        | Scale.Linear(_, r) -> r
        | Scale.Log(_, r, _) -> r

    let private withScaleDomain newDomain (scale : Scale) : Scale =
        match scale with
        | Scale.Linear(_, r) -> Scale.Linear(newDomain, r)
        | Scale.Log(_, r, b) -> Scale.Log(newDomain, r, b)

    let private defaultAxes xScale yScale =
        let axisPosition crossingScale =
            let first, last = pixelRangeOf crossingScale
            let target =
                match crossingScale with
                | Scale.Linear _ -> 0.0
                | Scale.Log((lowest, _), _, _) -> lowest
            Scale.apply crossingScale target |> clamp (min first last) (max first last)
        let xAxisPosition = axisPosition yScale
        let yAxisPosition = axisPosition xScale
        Some (Axis.create (HorizontalAt xAxisPosition) xScale |> Axis.hideOrigin),
        Some (Axis.create (VerticalAt yAxisPosition) yScale |> Axis.hideOrigin)

    let private pointBounds (series : Series list) =
        match series with
        | [] -> (0.0, 1.0), (0.0, 1.0)
        | _ ->
            let allBounds = series |> List.map Series.bounds
            let domainMin = allBounds |> List.map (fst >> fst) |> List.reduce min
            let domainMax = allBounds |> List.map (fst >> snd) |> List.reduce max
            let rangeMin = allBounds |> List.map (snd >> fst) |> List.reduce min
            let rangeMax = allBounds |> List.map (snd >> snd) |> List.reduce max
            (domainMin, domainMax), (rangeMin, rangeMax)

    let private buildScales domain range =
        // Fixed for any data range: browsers cap font sizes, so text shrinks on a much larger canvas.
        Scale.linear domain (0.0, canvasSize),
        Scale.linear range (canvasSize, 0.0)

    let private applyPolicy (policy : DomainPolicy) (lo, hi) =
        let span = max (hi - lo) 1e-10
        match policy with
        | Tight -> lo, hi
        | Padded f -> lo - span * f, hi + span * f
        | IncludeZero ->
            let lo' = min 0.0 lo
            let hi' = max 0.0 hi
            let span' = max (hi' - lo') 1e-10
            let paddedLo = if lo' >= 0.0 then 0.0 else lo' - span' * 0.1
            paddedLo, hi' + span' * 0.1

    // ── Coordinate transform ────────────────────────────────────────────────────

    let toScaledSvgCoordinates graph (x, y) =
        Scale.apply graph.XScale x, Scale.apply graph.YScale y

    // ── Constructors ────────────────────────────────────────────────────────────

    /// Creates a graph with explicit X domain and Y range. Defaults to Theme.empty; call Graph.withTheme to style.
    let create (seriesList : Series list) domain range =
        let series = seriesList |> List.map Series.withoutNonFinite
        let xScale, yScale = buildScales domain range
        let xAxis, yAxis = defaultAxes xScale yScale
        {
            Series = series
            XScale = xScale
            YScale = yScale
            YScaleRight = None
            XAxis = xAxis
            YAxis = yAxis
            RightAxis = None
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleStyle = TitleStyle.defaults
            Annotations = []
            Legend = None
            DomainPolicy = Padded 0.1
            LayoutSpacing = LayoutSpacing.defaults
            Width = canvasSize
            Height = canvasSize
            Layout = SubplotLayout.Single
            PanelTitles = Map.empty
            SharedAxes = Independent
        }

    /// Creates a graph from a single series with automatic bounds and domain policy suited to the series kind.
    let createWithSeries (rawSeries : Series) =
        let series = Series.withoutNonFinite rawSeries
        match series.Kind with
        | CalendarHeatmap entries ->
            match CalendarLayout.span entries with
            | None ->
                let xScale, yScale = buildScales (0.0, 1.0) (0.0, 1.0)
                {
                    Series = [ series ]
                    XScale = xScale
                    YScale = yScale
                    YScaleRight = None
                    XAxis = None
                    YAxis = None
                    RightAxis = None
                    Theme = Theme.empty
                    Title = None
                    AccessibleTitle = None
                    Description = None
                    TitleStyle = TitleStyle.defaults
                    Annotations = []
                    Legend = None
                    DomainPolicy = Tight
                    LayoutSpacing = LayoutSpacing.defaults
                    Width = canvasSize
                    Height = canvasSize
                    Layout = SubplotLayout.Single
                    PanelTitles = Map.empty
                    SharedAxes = Independent
                }
            | Some calendar ->
                let width, height = CalendarLayout.preferredSize calendar.WeekCount
                let xScale = Scale.linear (-0.5, float calendar.WeekCount - 0.5) (0.0, width)
                let yScale = Scale.linear (-0.5, 6.5) (0.0, height)
                let cellSize = min (width / float calendar.WeekCount) (height / 7.0)
                let labelFontSize = min (canvasSize * 0.012) (cellSize * 0.72)
                let xAxis =
                    Axis.create Bottom xScale
                    |> Axis.withLabeledTicks (CalendarLayout.monthTicks calendar)
                    |> Axis.withFontSize labelFontSize
                    |> Axis.withSpine SpineStyle.Hidden
                    |> Axis.withTickLength 0.0
                let yAxis =
                    Axis.create AxisPosition.Left yScale
                    |> Axis.withLabeledTicks CalendarLayout.dayOfWeekLabels
                    |> Axis.withFontSize labelFontSize
                    |> Axis.withSpine SpineStyle.Hidden
                    |> Axis.withTickLength 0.0
                {
                    Series = [ series ]
                    XScale = xScale
                    YScale = yScale
                    YScaleRight = None
                    XAxis = Some xAxis
                    YAxis = Some yAxis
                    RightAxis = None
                    Theme = Theme.empty
                    Title = None
                    AccessibleTitle = None
                    Description = None
                    TitleStyle = TitleStyle.defaults
                    Annotations = []
                    Legend = None
                    DomainPolicy = Tight
                    LayoutSpacing = LayoutSpacing.defaults
                    Width = width
                    Height = height
                    Layout = SubplotLayout.Single
                    PanelTitles = Map.empty
                    SharedAxes = Independent
                }
        | _ ->
        let policy =
            match series.Kind with
            | Histogram _ | Bar | HorizontalBar | Waterfall _ | Lollipop | HorizontalLollipop | StackedBar | NormalizedStackedBar | HorizontalStackedBar | HorizontalNormalizedStackedBar
            | Area | Density | StackedArea | NormalizedStackedArea -> IncludeZero
            | Heatmap _ | Contour _ | ParallelSets _ | Pie _ | Funnel _ | Treemap _ | Bullet _ | Sunburst _ -> Tight
            | _ -> Padded 0.1
        let domain, range = pointBounds [ series ]
        let xScale, yScale = buildScales (applyPolicy policy domain) (applyPolicy policy range)
        let xAxis, yAxis =
            match series.Kind with
            | ParallelSets _ | Pie _ | Funnel _ | Treemap _ | Bullet _ | Sunburst _ -> None, None
            | Contour _ -> Some (Axis.create Bottom xScale), Some (Axis.create AxisPosition.Left yScale)
            | _ -> defaultAxes xScale yScale
        {
            Series = [ series ]
            XScale = xScale
            YScale = yScale
            YScaleRight = None
            XAxis = xAxis
            YAxis = yAxis
            RightAxis = None
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleStyle = TitleStyle.defaults
            Annotations = []
            Legend = None
            DomainPolicy = policy
            LayoutSpacing = LayoutSpacing.defaults
            Width = canvasSize
            Height = canvasSize
            Layout = SubplotLayout.Single
            PanelTitles = Map.empty
            SharedAxes = Independent
        }

    // ── Bounds helpers ──────────────────────────────────────────────────────────

    let addPadding padPercent graph =
        let domainMin, domainMax = Scale.domain graph.XScale
        let rangeMin, rangeMax = Scale.domain graph.YScale
        let domainPadding = (domainMax - domainMin) * padPercent
        let rangePadding = (rangeMax - rangeMin) * padPercent
        { graph with
            XScale = withScaleDomain (domainMin - domainPadding, domainMax + domainPadding) graph.XScale
            YScale = withScaleDomain (rangeMin - rangePadding, rangeMax + rangePadding) graph.YScale }

    /// Lowest and highest edge of all stacked series once stacked, or None when there are none.
    let internal stackedRange (series : Series list) =
        let edgesFor kind (edges : float list -> float list) =
            let layers = series |> List.filter (fun s -> s.Kind = kind)
            layers
            |> List.collect (fun s -> s.Points |> List.map fst)
            |> List.distinct
            |> List.collect (fun x ->
                layers
                |> List.map (fun s ->
                    s.Points
                    |> List.tryFind (fun (px, _) -> abs (px - x) < epsilon)
                    |> Option.map snd
                    |> Option.defaultValue 0.0)
                |> edges)
        let runningTotals = List.scan (+) 0.0
        let edges =
            [
                edgesFor StackedBar (fun values -> [ values |> List.sumBy (min 0.0); values |> List.sumBy (max 0.0) ])
                edgesFor StackedArea runningTotals
                edgesFor Streamgraph (fun values -> runningTotals values |> List.map (fun edge -> edge - List.sum values / 2.0))
            ]
            |> List.concat
        if edges.IsEmpty then None else Some (List.min edges, List.max edges)

    /// Lowest and highest X edge of all horizontal stacked series once stacked, or None when there are none.
    let internal stackedDomain (series : Series list) =
        let horizontalLayers = series |> List.filter (fun s -> s.Kind = HorizontalStackedBar)
        let horizontalEdges =
            horizontalLayers
            |> List.collect (fun s -> s.Points |> List.map snd)
            |> List.distinct
            |> List.collect (fun y ->
                let values =
                    horizontalLayers
                    |> List.map (fun s ->
                        s.Points
                        |> List.tryFind (fun (_, py) -> abs (py - y) < epsilon)
                        |> Option.map fst
                        |> Option.defaultValue 0.0)
                [ values |> List.sumBy (min 0.0); values |> List.sumBy (max 0.0) ])
        let normalizedEdges =
            if series |> List.exists (fun s -> s.Kind = HorizontalNormalizedStackedBar) then [ 0.0; 100.0 ]
            else []
        let edges = horizontalEdges @ normalizedEdges
        if edges.IsEmpty then None else Some (List.min edges, List.max edges)

    let private recalcBounds graph =
        let domain, _ = pointBounds graph.Series
        let adjustedDomain =
            match stackedDomain graph.Series with
            | Some (lowest, highest) -> min lowest (fst domain), max highest (snd domain)
            | None -> domain
        let leftSeries = graph.Series |> List.filter (fun s -> s.YAxis = YLeft)
        let effectiveLeft = if leftSeries.IsEmpty then graph.Series else leftSeries
        let _, leftRange = pointBounds effectiveLeft
        let adjustedRange =
            match stackedRange effectiveLeft with
            | Some (lowest, highest) -> min lowest (fst leftRange), max highest (snd leftRange)
            | None -> leftRange
        // Category and date axes were chosen for the data, so they outlive a new series.
        let isLabeled axis = match axis.Ticks with LabeledTicks _ -> true | _ -> false
        let isKept axis = isLabeled axis || (match axis.Ticks with DateTicks _ -> true | _ -> false)
        let rescale (axis : Axis option) scale newDomain =
            match axis with
            | Some labeled when isLabeled labeled -> scale
            | _ ->
                match scale with
                | Scale.Linear(_, pixelRange) -> Scale.linear (applyPolicy graph.DomainPolicy newDomain) pixelRange
                | Scale.Log(_, pixelRange, logBase) ->
                    let lo, hi = newDomain
                    if lo > 0.0 && hi > 0.0 then Scale.log (lo, hi) pixelRange logBase
                    else scale
        let newXScale = rescale graph.XAxis graph.XScale adjustedDomain
        let newYScale = rescale graph.YAxis graph.YScale adjustedRange
        let defaultXAxis, defaultYAxis = defaultAxes newXScale newYScale
        let anyKept = [ graph.XAxis; graph.YAxis ] |> List.choose id |> List.exists isKept
        let refresh (axis : Axis option) scale fallback =
            if anyKept then axis |> Option.map (fun current -> { current with Scale = scale }) else fallback
        let xAxis = refresh graph.XAxis newXScale defaultXAxis
        let yAxis = refresh graph.YAxis newYScale defaultYAxis
        {
            graph with
                XScale = newXScale
                YScale = newYScale
                XAxis = xAxis
                YAxis = yAxis
        }

    // ── Builders ────────────────────────────────────────────────────────────────

    /// Appends a series and recalculates automatic axis bounds across all series.
    let addSeries series graph =
        { graph with Series = graph.Series @ [ Series.withoutNonFinite series ] } |> recalcBounds

    /// Sets the domain padding policy (IncludeZero, Tight, or Padded) and recalculates bounds.
    let withDomainPolicy policy graph =
        { graph with DomainPolicy = policy } |> recalcBounds

    // Scales and axes always cover the whole plot, whatever pixel range they were created with.
    let withXScale xScale (graph : Graph) = { graph with XScale = Scale.withLength graph.Width xScale }
    let withYScale yScale (graph : Graph) = { graph with YScale = Scale.withLength graph.Height yScale }

    let private fitAxis (graph : Graph) = Option.map (Axis.fitTo graph.Width graph.Height)

    let withXAxis xAxis (graph : Graph) = { graph with XAxis = fitAxis graph xAxis }
    let withYAxis yAxis (graph : Graph) = { graph with YAxis = fitAxis graph yAxis }

    let withAxes (xAxis, yAxis) graph =
        {
            graph with
                XAxis = fitAxis graph xAxis
                YAxis = fitAxis graph yAxis
        }

    /// Sets the width and height of the plot area; titles, axes, and legends add to it. The default is 1000 by 1000.
    /// Text and line sizes stay the same, so a smaller plot has relatively larger text.
    let withSize width height (graph : Graph) =
        if not (Double.IsFinite width && width > 0.0) then invalidArg (nameof width) "Width must be a positive number."
        if not (Double.IsFinite height && height > 0.0) then invalidArg (nameof height) "Height must be a positive number."
        let resizeAxis (axis : Axis) =
            let position =
                match axis.Position with
                | HorizontalAt y -> HorizontalAt (y / graph.Height * height)
                | VerticalAt x -> VerticalAt (x / graph.Width * width)
                | edge -> edge
            Axis.fitTo width height { axis with Position = position }
        {
            graph with
                Width = width
                Height = height
                XScale = Scale.withLength width graph.XScale
                YScale = Scale.withLength height graph.YScale
                YScaleRight = graph.YScaleRight |> Option.map (Scale.withLength height)
                XAxis = graph.XAxis |> Option.map resizeAxis
                YAxis = graph.YAxis |> Option.map resizeAxis
                RightAxis = graph.RightAxis |> Option.map resizeAxis
        }

    /// Moves an axis that crosses the plot to its edge, where category and date labels leave it room.
    let private toEdge position (axis : Axis option) =
        axis
        |> Option.map (fun current ->
            match current.Position with
            | HorizontalAt _ | VerticalAt _ ->
                { current with
                    Position = position
                    HideOriginTick = false
                    HideOriginLabel = false }
            | _ -> current)

    let private categoryDomain (names : string list) = 0.5, float (max 1 names.Length) + 0.5

    /// Names the x positions 1, 2, 3, … and fits the x axis to them. See Series.byCategory.
    let withXCategories (names : string list) (graph : Graph) =
        let xScale = Scale.linear (categoryDomain names) (0.0, graph.Width)
        { graph with
            XScale = xScale
            XAxis = Some (Axis.create Bottom xScale |> Axis.withCategories names)
            YAxis = graph.YAxis |> toEdge AxisPosition.Left }

    /// Names the y positions 1, 2, 3, … from top to bottom and fits the y axis to them. See Series.byRow.
    let withYCategories (names : string list) (graph : Graph) =
        let yScale = Scale.linear (categoryDomain names) (0.0, graph.Height)
        { graph with
            YScale = yScale
            XAxis = graph.XAxis |> toEdge Bottom
            YAxis = Some (Axis.create AxisPosition.Left yScale |> Axis.withCategories names) }

    /// Labels the x axis with dates. The x values must come from Series.byDate or Axis.dateValue.
    let withXDates (graph : Graph) =
        { graph with
            XAxis = Some (Axis.create Bottom graph.XScale |> Axis.withDateTicks 6)
            YAxis = graph.YAxis |> toEdge AxisPosition.Left }

    /// Applies a visual theme (e.g., Theme.light, Theme.dark).
    let withTheme theme graph = { graph with Theme = theme }
    /// Alias for Graph.withTheme.
    let withDefaultTheme theme graph = { graph with Theme = theme }
    /// Sets the visible chart title (also emitted as SVG <title> unless withAccessibleTitle is set).
    let withTitle title (graph : Graph) = { graph with Title = Some title }
    /// Sets the SVG <title> element for screen readers, overriding the visible title.
    let withAccessibleTitle (title : string) (graph : Graph) = { graph with AccessibleTitle = Option.ofObj title }
    /// Sets the SVG <desc> element for screen readers.
    let withDescription (description : string) (graph : Graph) = { graph with Description = Option.ofObj description }
    /// Sets title font size and alignment.
    let withTitleStyle style (graph : Graph) = { graph with TitleStyle = style }
    /// Appends a text, line, or rectangle annotation in data coordinates.
    let addAnnotation annotation (graph : Graph) = { graph with Annotations = graph.Annotations @ [ annotation ] }
    /// Enables and positions the chart legend.
    let withLegend legend (graph : Graph) = { graph with Legend = Some legend }
    /// Overrides outer margin, title, axis-label, and tick-label padding.
    let withLayoutSpacing spacing (graph : Graph) = { graph with LayoutSpacing = spacing }
    /// Switches between SubplotLayout.Single and SubplotLayout.Grid(rows, cols).
    let withLayout (layout : SubplotLayout) (graph : Graph) = { graph with Layout = layout }

    /// Sets the title displayed above a subplot panel at (row, col).
    let withPanelTitle (row : int) (col : int) (title : string) (graph : Graph) =
        { graph with PanelTitles = Map.add (row, col) title graph.PanelTitles }

    /// Sets titles for multiple subplot panels at once.
    let withPanelTitles (titles : ((int * int) * string) list) (graph : Graph) =
        let merged = titles |> List.fold (fun acc (panel, title) -> Map.add panel title acc) graph.PanelTitles
        { graph with PanelTitles = merged }

    /// Controls whether subplot panels share X, Y, both, or independent scales.
    let withSharedAxes (sharedAxes : SharedAxes) (graph : Graph) =
        { graph with SharedAxes = sharedAxes }

    let withRightYRange range (graph : Graph) =
        let yScaleRight = Scale.linear range (graph.Height, 0.0)
        let rightAxis = Axis.create AxisPosition.Right yScaleRight
        { graph with YScaleRight = Some yScaleRight; RightAxis = Some rightAxis }

    let withRightAxis rightAxis (graph : Graph) = { graph with RightAxis = fitAxis graph rightAxis }

    // ── Rendering ───────────────────────────────────────────────────────────────

    let private alignedLayers (grouped : (int * Series) list) =
        match grouped with
        | [] -> [], []
        | (_, first) :: _ ->
            let firstLength = first.Points.Length
            let sameLength = grouped |> List.forall (fun (_, s) -> s.Points.Length = firstLength)
            if sameLength then
                first.Points |> List.map fst,
                grouped |> List.map (fun (_, s) -> s.Points |> List.map snd)
            else
                let xValues =
                    grouped
                    |> List.collect (fun (_, s) -> s.Points |> List.map fst)
                    |> List.distinct
                    |> List.sort
                let rawY =
                    grouped
                    |> List.map (fun (_, s) ->
                        xValues
                        |> List.map (fun x ->
                            s.Points
                            |> List.tryFind (fun (px, _) -> abs (px - x) < epsilon)
                            |> Option.map snd
                            |> Option.defaultValue 0.0))
                xValues, rawY

    let private stackingFor (kind : SeriesKind) (isPercent : bool) (allSeries : Series list) =
        let grouped =
            allSeries
            |> List.mapi (fun i s -> i, s)
            |> List.filter (fun (_, s) -> s.Kind = kind)
        let xValues, rawY = alignedLayers grouped
        match grouped with
        | [] -> []
        | _ when xValues.IsEmpty -> []
        | _ ->
            let n = xValues.Length
            let totals =
                [ 0 .. n - 1 ]
                |> List.map (fun k -> rawY |> List.sumBy (fun ys -> List.item k ys))
            let scaledY =
                if isPercent then
                    rawY |> List.map (fun ys ->
                        ys |> List.mapi (fun k y ->
                            if totals.[k] > 0.0 then y / totals.[k] * 100.0 else 0.0))
                else rawY
            let cumSums =
                scaledY
                |> List.scan (fun acc ys -> List.map2 (+) acc ys) (List.replicate n 0.0)
            List.zip grouped (List.pairwise cumSums)
            |> List.map (fun ((seriesIdx, _), (baselines, tops)) ->
                seriesIdx, (xValues, baselines, tops))

    /// Bars stack away from zero in both directions, so negative values never overlap positive ones.
    let private divergingBarStacking (allSeries : Series list) =
        let grouped =
            allSeries
            |> List.mapi (fun i s -> i, s)
            |> List.filter (fun (_, s) -> s.Kind = StackedBar)
        let xValues, rawY = alignedLayers grouped
        match grouped with
        | [] -> []
        | _ when xValues.IsEmpty -> []
        | _ ->
            let start = List.replicate xValues.Length (0.0, 0.0)
            List.zip grouped rawY
            |> List.mapFold (fun edges ((seriesIndex, _), ys) ->
                let segments =
                    List.map2 (fun (negativeEdge, positiveEdge) y ->
                        if y < 0.0 then negativeEdge, negativeEdge + y else positiveEdge, positiveEdge + y) edges ys
                let updatedEdges =
                    List.map2 (fun (negativeEdge, positiveEdge) y ->
                        negativeEdge + min 0.0 y, positiveEdge + max 0.0 y) edges ys
                let baselines, tops = List.unzip segments
                (seriesIndex, (xValues, baselines, tops)), updatedEdges) start
            |> fst

    let private streamgraphStacking (allSeries : Series list) =
        let grouped =
            allSeries
            |> List.mapi (fun i s -> i, s)
            |> List.filter (fun (_, s) -> s.Kind = Streamgraph)
        let xValues, rawY = alignedLayers grouped
        match grouped with
        | [] -> []
        | _ when xValues.IsEmpty -> []
        | _ ->
            let n = xValues.Length
            let totals =
                [ 0 .. n - 1 ]
                |> List.map (fun k -> rawY |> List.sumBy (fun ys -> List.item k ys))
            let offsets = totals |> List.map (fun t -> -t / 2.0)
            let cumSums =
                rawY
                |> List.scan (fun acc ys -> List.map2 (+) acc ys) (List.replicate n 0.0)
            List.zip grouped (List.pairwise cumSums)
            |> List.map (fun ((seriesIdx, _), (baselines, tops)) ->
                let shiftedBase = List.map2 (+) baselines offsets
                let shiftedTop = List.map2 (+) tops offsets
                seriesIdx, (xValues, shiftedBase, shiftedTop))

    let private computeStacking (allSeries : Series list) =
        [ stackingFor StackedArea false allSeries
          stackingFor NormalizedStackedArea true allSeries
          divergingBarStacking allSeries
          stackingFor NormalizedStackedBar true allSeries
          streamgraphStacking allSeries ]
        |> List.concat
        |> Map.ofList

    let private alignedHorizontalLayers (grouped : (int * Series) list) =
        match grouped with
        | [] -> [], []
        | (_, first) :: _ ->
            let firstLength = first.Points.Length
            let sameLength = grouped |> List.forall (fun (_, s) -> s.Points.Length = firstLength)
            if sameLength then
                first.Points |> List.map snd,
                grouped |> List.map (fun (_, s) -> s.Points |> List.map fst)
            else
                let yValues =
                    grouped
                    |> List.collect (fun (_, s) -> s.Points |> List.map snd)
                    |> List.distinct
                    |> List.sort
                let rawX =
                    grouped
                    |> List.map (fun (_, s) ->
                        yValues
                        |> List.map (fun y ->
                            s.Points
                            |> List.tryFind (fun (_, py) -> abs (py - y) < epsilon)
                            |> Option.map fst
                            |> Option.defaultValue 0.0))
                yValues, rawX

    /// Horizontal bars stack outward from zero in both directions (negative left, positive right).
    let private divergingHorizontalBarStacking (allSeries : Series list) =
        let grouped =
            allSeries
            |> List.mapi (fun i s -> i, s)
            |> List.filter (fun (_, s) -> s.Kind = HorizontalStackedBar)
        let yValues, rawX = alignedHorizontalLayers grouped
        match grouped with
        | [] -> []
        | _ when yValues.IsEmpty -> []
        | _ ->
            let start = List.replicate yValues.Length (0.0, 0.0)
            List.zip grouped rawX
            |> List.mapFold (fun edges ((seriesIndex, _), xs) ->
                let segments =
                    List.map2 (fun (negativeEdge, positiveEdge) x ->
                        if x < 0.0 then negativeEdge, negativeEdge + x else positiveEdge, positiveEdge + x) edges xs
                let updatedEdges =
                    List.map2 (fun (negativeEdge, positiveEdge) x ->
                        negativeEdge + min 0.0 x, positiveEdge + max 0.0 x) edges xs
                let baselines, ends = List.unzip segments
                (seriesIndex, (yValues, baselines, ends)), updatedEdges) start
            |> fst

    let private horizontalNormalizedBarStacking (allSeries : Series list) =
        let grouped =
            allSeries
            |> List.mapi (fun i s -> i, s)
            |> List.filter (fun (_, s) -> s.Kind = HorizontalNormalizedStackedBar)
        let yValues, rawX = alignedHorizontalLayers grouped
        match grouped with
        | [] -> []
        | _ when yValues.IsEmpty -> []
        | _ ->
            let n = yValues.Length
            let positiveX = rawX |> List.map (List.map (max 0.0))
            let totals =
                [ 0 .. n - 1 ]
                |> List.map (fun k -> positiveX |> List.sumBy (fun xs -> List.item k xs))
            let scaledX =
                positiveX |> List.map (fun xs ->
                    xs |> List.mapi (fun k x ->
                        if totals.[k] > 0.0 then x / totals.[k] * 100.0 else 0.0))
            let cumSums =
                scaledX
                |> List.scan (fun acc xs -> List.map2 (+) acc xs) (List.replicate n 0.0)
            List.zip grouped (List.pairwise cumSums)
            |> List.map (fun ((seriesIdx, _), (baselines, ends)) ->
                seriesIdx, (yValues, baselines, ends))

    let private computeHorizontalStacking (allSeries : Series list) =
        [ divergingHorizontalBarStacking allSeries
          horizontalNormalizedBarStacking allSeries ]
        |> List.concat
        |> Map.ofList

    let private inferMinSpacing (values : float list) =
        match List.sort values with
        | first :: second :: _ as sorted ->
            let spacing = sorted |> List.pairwise |> List.map (fun (a, b) -> b - a) |> List.min
            if spacing > 0.0 then spacing * 0.8 else abs (second - first) * 0.8
        | _ -> 0.8

    let private groupedBarLayout (kind : SeriesKind) (allSeries : Series list) =
        let grouped =
            allSeries
            |> List.mapi (fun i s -> i, s)
            |> List.filter (fun (_, s) -> s.Kind = kind)
        let count = grouped.Length
        grouped
        |> List.mapi (fun groupIdx (seriesIdx, _) -> seriesIdx, (groupIdx, count))
        |> Map.ofList

    let private computeBarLayouts (allSeries : Series list) =
        [ groupedBarLayout SeriesKind.Bar allSeries
          groupedBarLayout SeriesKind.HorizontalBar allSeries ]
        |> List.collect Map.toList
        |> Map.ofList

    let private expandStepPoints (mode : StepMode) (points : (float * float) list) =
        match points with
        | [] | [_] -> points
        | _ ->
            let intermediate =
                points
                |> List.pairwise
                |> List.collect (fun ((x1, y1), (x2, y2)) ->
                    match mode with
                    | After -> [ (x1, y1); (x2, y1) ]
                    | Before -> [ (x1, y1); (x1, y2) ]
                    | Mid ->
                        let xMid = (x1 + x2) / 2.0
                        [ (x1, y1); (xMid, y1); (xMid, y2) ])
            intermediate @ [ List.last points ]

    let private applyDash dash style =
        let withDashes lengths = Style.withStrokeDashArray lengths
        match dash with
        | Solid -> style
        | Dashed -> style |> withDashes [ 12.0; 6.0 ]
        | Dotted -> style |> withDashes [ 3.0; 6.0 ]
        | DashDot -> style |> withDashes [ 12.0; 6.0; 3.0; 6.0 ]

    let private errorBarElements (pen : Pen) (points : (float * float) list) (errorBar : ErrorBar) (toCoord : float * float -> float * float) =
        let capHalfWidth = canvasSize * 0.005
        let style = Style.createWithPen pen
        let errorsFor i =
            match errorBar with
            | Symmetric errors ->
                let e = errors |> List.tryItem i |> Option.defaultValue 0.0
                e, e
            | Asymmetric (lows, highs) ->
                lows |> List.tryItem i |> Option.defaultValue 0.0,
                highs |> List.tryItem i |> Option.defaultValue 0.0
        points
        |> List.mapi (fun i (x, y) ->
            let errLow, errHigh = errorsFor i
            let svgX, _ = toCoord (x, y)
            let _, svgYBottom = toCoord (x, y - errLow)
            let _, svgYTop = toCoord (x, y + errHigh)
            [
                Line.create (Point.ofFloats (svgX, svgYBottom)) (Point.ofFloats (svgX, svgYTop))
                |> Element.createWithStyle style
                Line.create (Point.ofFloats (svgX - capHalfWidth, svgYBottom)) (Point.ofFloats (svgX + capHalfWidth, svgYBottom))
                |> Element.createWithStyle style
                Line.create (Point.ofFloats (svgX - capHalfWidth, svgYTop)) (Point.ofFloats (svgX + capHalfWidth, svgYTop))
                |> Element.createWithStyle style
            ])
        |> List.concat

    let private parallelNodeWidth = canvasSize * 0.012
    let private parallelLabelGap = canvasSize * 0.006
    let private parallelLabelFontSize = canvasSize * 0.011
    let private parallelTitleFontSize = canvasSize * 0.012
    let private parallelTitleGap = canvasSize * 0.004

    /// Room outside the canvas for the outer category labels and the dimension names.
    let internal parallelSetsPadding (graph : Graph) : GraphPadding =
        let paddingFor (dimensions : string list) (flows : ParallelFlow list) =
            let lastIndex = dimensions.Length - 1
            let sideWidth index =
                let widestCategory =
                    flows
                    |> List.choose (fun flow -> List.tryItem index flow.Path)
                    |> List.map (estimatedTextWidth parallelLabelFontSize)
                    |> List.fold max 0.0
                let categoryExtent = parallelNodeWidth / 2.0 + parallelLabelGap + widestCategory
                (max categoryExtent (estimatedTextWidth parallelTitleFontSize dimensions.[index] / 2.0) + parallelLabelGap)
            {
                Top = (parallelTitleFontSize + 2.0 * parallelTitleGap)
                Right = sideWidth lastIndex
                Bottom = 0.0
                Left = sideWidth 0
            }
        graph.Series
        |> List.tryPick (fun series ->
            match series.Kind with
            | ParallelSets(dimensions, flows) when series.Visible && dimensions.Length >= 2 ->
                let validFlows = flows |> List.filter (fun f -> Double.IsFinite f.Weight && f.Weight > 0.0)
                if validFlows.IsEmpty then None else Some (paddingFor dimensions validFlows)
            | _ -> None)
        |> Option.defaultValue { Top = 0.0; Right = 0.0; Bottom = 0.0; Left = 0.0 }

    /// How far marks may extend past the plot edge before being clipped, so points and thick lines
    /// on the edge stay whole. None for charts that fill the canvas and place labels outside it.
    let private clipMargin (series : Series) =
        let radiusOr fallback = series.PointRadius |> Option.defaultValue (canvasSize * fallback)
        let halfStroke = (series.StrokeWidth |> Option.defaultValue 1.0) / 2.0
        match series.Kind with
        | ParallelSets _ | Pie _ | Funnel _ | Treemap _ | Bullet _ | Sunburst _ -> None
        | Scatter | Lollipop | HorizontalLollipop | Dumbbell _ | BumpLine | SmoothLine -> Some (max halfStroke (radiusOr 0.006))
        | SeriesKind.Box _ -> Some (max halfStroke (canvasSize * 0.006))
        | StripPlot | HorizontalStripPlot -> Some (radiusOr 0.004 * 3.5)
        | Bubble _ -> Some (radiusOr 0.04)
        | _ -> Some halfStroke

    let private formatValueLabel (format : float -> string) (value : float) =
        let formatted = format value
        if isNull formatted then "" else formatted

    let private contrastingTextColor (fill : Color) (fallback : Color) =
        let dark = Color.ofName Black
        let light = Color.ofName White
        let pickFromRgb r g b =
            if 0.299 * r + 0.587 * g + 0.114 * b > 150.0 then dark else light
        match fill with
        | Color.Values(r, g, b) -> pickFromRgb (float r) (float g) (float b)
        | Color.Hex hex ->
            let r = float ((hex >>> 16) &&& 0xFF)
            let g = float ((hex >>> 8) &&& 0xFF)
            let b = float (hex &&& 0xFF)
            pickFromRgb r g b
        | Color.SmallHex sh ->
            let r = float (((int sh >>> 8) &&& 0xF) * 17)
            let g = float (((int sh >>> 4) &&& 0xF) * 17)
            let b = float ((int sh &&& 0xF) * 17)
            pickFromRgb r g b
        | Color.Percents(r, g, b) -> pickFromRgb (r * 2.55) (g * 2.55) (b * 2.55)
        | Color.Name name ->
            match name with
            | White | Snow | Ivory | Yellow | LightYellow | LemonChiffon | Gold
            | Cyan | Aqua | Lime | Chartreuse | LightGray | LightGrey | Silver
            | Gainsboro | Beige | Wheat | LightBlue | LightGreen | LightPink
            | LightCyan | PaleGreen | PaleTurquoise | PaleGoldenRod | Khaki
            | Lavender | MintCream | HoneyDew | AliceBlue | Azure | GhostWhite
            | WhiteSmoke | FloralWhite | Linen | OldLace | SeaShell | CornSilk
            | PapayaWhip | BlanchedAlmond | Bisque | Moccasin | NavajoWhite
            | PeachPuff | MistyRose | LavenderBlush | Thistle | Pink | PowderBlue
            | SkyBlue | LightSkyBlue | Aquamarine | SpringGreen | MediumSpringGreen
            | GreenYellow | LawnGreen | YellowGreen | Turquoise -> dark
            | _ -> light
        | _ -> fallback

    let private centeredValueLabel (cx : float) (cy : float) (fontSize : float) (color : Color) (text : string) =
        Text.create (Point.ofFloats (cx, cy)) text
        |> Text.withFontSize fontSize
        |> Text.withAnchor Middle
        |> Text.withBaseline CentralBaseline
        |> Element.createWithStyle (Style.empty |> Style.withFill color)

    /// Draws every series, passing each one's elements through clip with the margin to allow.
    let internal drawSeriesWith (clip : float -> Element list -> Element list) graph =
        let clipSeries series elements =
            match clipMargin series with
            | Some margin -> clip margin elements
            | None -> elements
        let stackingMap = computeStacking graph.Series
        let horizontalStackingMap = computeHorizontalStacking graph.Series
        let barLayouts = computeBarLayouts graph.Series
        let seriesToElements i (series : Series) =
            if series.Visible then
                let width, height = graph.Width, graph.Height
                let yScale =
                    match series.YAxis with
                    | YLeft -> graph.YScale
                    | YRight -> graph.YScaleRight |> Option.defaultValue graph.YScale
                let toCoord (x, y) = Scale.apply graph.XScale x, Scale.apply yScale y
                let toSvgPoint pt = toCoord pt |> Point.ofFloats
                let scaleBaseline scale =
                    match scale with
                    | Scale.Linear _ -> 0.0
                    | Scale.Log((lowest, _), _, _) -> lowest
                let seriesPen = Theme.penForSeries i graph.Theme |> Pen.withOpacity series.Opacity
                match series.Kind with
                | Scatter ->
                    let r = series.PointRadius |> Option.defaultValue (canvasSize * 0.003)
                    let fillStyle = Style.empty |> Style.withFillPen seriesPen
                    let crossPen = series.StrokeWidth |> Option.map (fun w -> seriesPen |> Pen.withWidth (Length.ofFloat w)) |> Option.defaultValue seriesPen
                    let crossStyle = Style.createWithPen crossPen |> Style.withFillOpacity 0.0
                    series.Points
                    |> List.collect (fun pt ->
                        let svgPt = toSvgPoint pt
                        let cx, cy = Point.toFloats svgPt
                        let polygon unit =
                            Polygon.ofList (centerPolygon (cx, cy) r unit |> List.map Point.ofFloats)
                            |> Element.createWithStyle fillStyle
                        match series.PointShape with
                        | PointShape.Circle ->
                            [ Circle.create svgPt (Length.ofFloat r) |> Element.createWithStyle fillStyle ]
                        | Square ->
                            [ polygon squareUnit ]
                        | Diamond ->
                            [ polygon diamondUnit ]
                        | Triangle ->
                            [ polygon triangleUnit ]
                        | Cross ->
                            centerLines (cx, cy) r crossUnit
                            |> List.map (fun (from', to') -> Line.create (Point.ofFloats from') (Point.ofFloats to') |> Element.createWithStyle crossStyle))
                | StripPlot | HorizontalStripPlot ->
                    let r = series.PointRadius |> Option.defaultValue (canvasSize * 0.004)
                    let jitterSpread = r * 2.5
                    let fillStyle = Style.empty |> Style.withFillPen seriesPen
                    let crossStyle = Style.createWithPen seriesPen |> Style.withFillOpacity 0.0
                    let deterministicJitter idx =
                        let h = (idx * 1664525 + 1013904223) &&& System.Int32.MaxValue
                        (float h / float System.Int32.MaxValue - 0.5) * 2.0 * jitterSpread
                    series.Points
                    |> List.mapi (fun idx (x, y) ->
                        let svgX, svgY = toCoord (x, y)
                        let jitter = deterministicJitter idx
                        let cx, cy =
                            match series.Kind with
                            | StripPlot -> svgX + jitter, svgY
                            | _ -> svgX, svgY + jitter
                        let polygon unit =
                            Polygon.ofList (centerPolygon (cx, cy) r unit |> List.map Point.ofFloats)
                            |> Element.createWithStyle fillStyle
                        match series.PointShape with
                        | PointShape.Circle ->
                            [ Circle.create (Point.ofFloats (cx, cy)) (Length.ofFloat r) |> Element.createWithStyle fillStyle ]
                        | Square -> [ polygon squareUnit ]
                        | Diamond -> [ polygon diamondUnit ]
                        | Triangle -> [ polygon triangleUnit ]
                        | Cross ->
                            centerLines (cx, cy) r crossUnit
                            |> List.map (fun (from', to') -> Line.create (Point.ofFloats from') (Point.ofFloats to') |> Element.createWithStyle crossStyle))
                    |> List.concat
                | SeriesKind.Line ->
                    let strokePen = series.StrokeWidth |> Option.map (fun width -> seriesPen |> Pen.withWidth (Length.ofFloat width)) |> Option.defaultValue seriesPen
                    let style =
                        Style.createWithPen strokePen
                        |> Style.withFillOpacity 0.0
                        |> applyDash series.StrokeDash
                    [ Polyline.ofList (series.Points |> List.map toSvgPoint) |> Element.createWithStyle style ]
                | SeriesKind.SmoothLine ->
                    let strokePen = series.StrokeWidth |> Option.map (fun width -> seriesPen |> Pen.withWidth (Length.ofFloat width)) |> Option.defaultValue seriesPen
                    let curveStyle =
                        Style.createWithPen strokePen
                        |> Style.withFillOpacity 0.0
                        |> applyDash series.StrokeDash
                    let dotStyle = Style.empty |> Style.withFillPen seriesPen
                    let svgCoords = series.Points |> List.map toCoord
                    let curveEls =
                        match svgCoords with
                        | [] | [ _ ] -> []
                        | first :: _ ->
                            let segments = CommonMath.monotoneCubicBeziers svgCoords
                            let path =
                                segments
                                |> List.fold (fun currentPath (c1, c2, targetPt) ->
                                    currentPath
                                    |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats c1) (Point.ofFloats c2) (Point.ofFloats targetPt))
                                    (Path.empty |> Path.addMoveTo Absolute (Point.ofFloats first))
                            [ path |> Element.createWithStyle curveStyle ]
                    let dotEls =
                        let dotRadius = series.PointRadius |> Option.defaultValue 0.0
                        if dotRadius <= 0.0 then []
                        else
                            svgCoords
                            |> List.map (fun coord ->
                                Circle.create (Point.ofFloats coord) (Length.ofFloat dotRadius)
                                |> Element.createWithStyle dotStyle)
                    curveEls @ dotEls
                | SeriesKind.SegmentedLine ->
                    let strokePen = series.StrokeWidth |> Option.map (fun width -> seriesPen |> Pen.withWidth (Length.ofFloat width)) |> Option.defaultValue seriesPen
                    let style =
                        Style.createWithPen strokePen
                        |> Style.withFillOpacity 0.0
                        |> applyDash series.StrokeDash
                    let isBreak (x, y) = Double.IsNaN x || Double.IsNaN y
                    let path =
                        series.Points
                        |> List.fold (fun (path, started) pt ->
                            if isBreak pt then path, false
                            elif not started then Path.addMoveTo Absolute (toSvgPoint pt) path, true
                            else Path.addLineTo Absolute (toSvgPoint pt) path, true) (Path.empty, false)
                        |> fst
                    [ path |> Element.createWithStyle style ]
                | StepLine mode ->
                    let strokePen = series.StrokeWidth |> Option.map (fun width -> seriesPen |> Pen.withWidth (Length.ofFloat width)) |> Option.defaultValue seriesPen
                    let style =
                        Style.createWithPen strokePen
                        |> Style.withFillOpacity 0.0
                        |> applyDash series.StrokeDash
                    let stepPoints = expandStepPoints mode series.Points
                    [ Polyline.ofList (stepPoints |> List.map toSvgPoint) |> Element.createWithStyle style ]
                | BumpLine ->
                    let strokePen = series.StrokeWidth |> Option.map (fun width -> seriesPen |> Pen.withWidth (Length.ofFloat width)) |> Option.defaultValue seriesPen
                    let curveStyle =
                        Style.createWithPen strokePen
                        |> Style.withFillOpacity 0.0
                        |> applyDash series.StrokeDash
                    let dotStyle = Style.empty |> Style.withFillPen seriesPen
                    let curveEls =
                        match series.Points with
                        | [] | [_] -> []
                        | _ ->
                            let path =
                                series.Points
                                |> List.pairwise
                                |> List.fold (fun (p, isFirst) (pt1, pt2) ->
                                    let svgPt1 = toSvgPoint pt1
                                    let svgPt2 = toSvgPoint pt2
                                    let px1, py1 = Point.toFloats svgPt1
                                    let px2, py2 = Point.toFloats svgPt2
                                    let midX = (px1 + px2) / 2.0
                                    let p' =
                                        if isFirst then
                                            p
                                            |> Path.addMoveTo Absolute svgPt1
                                            |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats (midX, py1)) (Point.ofFloats (midX, py2)) svgPt2
                                        else
                                            p
                                            |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats (midX, py1)) (Point.ofFloats (midX, py2)) svgPt2
                                    p', false) (Path.empty, true)
                                |> fst
                            [ path |> Element.createWithStyle curveStyle ]
                    let dotEls =
                        let dotRadius = series.PointRadius |> Option.defaultValue 0.0
                        if dotRadius <= 0.0 then []
                        else
                            let r = dotRadius
                            series.Points
                            |> List.map (fun pt ->
                                Circle.create (toSvgPoint pt) (Length.ofFloat r)
                                |> Element.createWithStyle dotStyle)
                    curveEls @ dotEls
                | Area ->
                    let strokePen = series.StrokeWidth |> Option.map (fun width -> seriesPen |> Pen.withWidth (Length.ofFloat width)) |> Option.defaultValue seriesPen
                    let style =
                        Style.createWithPen strokePen
                        |> Style.withFillPen strokePen
                        |> applyDash series.StrokeDash
                    let isFunctionOfX = series.Points |> List.pairwise |> List.forall (fun ((x1, _), (x2, _)) -> x1 <= x2)
                    let baseline =
                        match yScale with
                        | Scale.Linear _ -> 0.0
                        | Scale.Log((lowest, _), _, _) -> lowest
                    // Points that double back in x already describe a closed shape, so they are drawn as given.
                    let outline =
                        match series.Points with
                        | (firstX, _) :: _ when isFunctionOfX -> series.Points @ [ fst (List.last series.Points), baseline; firstX, baseline ]
                        | points -> points
                    [ Polygon.ofList (outline |> List.map toSvgPoint) |> Element.createWithStyle style ]
                | Density ->
                    if series.Points.IsEmpty then []
                    else
                        let strokePen = series.StrokeWidth |> Option.map (fun w -> seriesPen |> Pen.withWidth (Length.ofFloat w)) |> Option.defaultValue seriesPen
                        let baseline = scaleBaseline yScale
                        let curvePts = series.Points |> List.map toSvgPoint
                        let firstX = fst (List.head series.Points)
                        let lastX = fst (List.last series.Points)
                        let fillStyle =
                            Style.empty
                            |> Style.withFillPen (seriesPen |> Pen.withOpacity (series.Opacity * 0.3))
                        let strokeStyle =
                            Style.createWithPen strokePen
                            |> Style.withFillOpacity 0.0
                            |> applyDash series.StrokeDash
                        let fillEl =
                            Polygon.ofList (toSvgPoint (firstX, baseline) :: curvePts @ [ toSvgPoint (lastX, baseline) ])
                            |> Element.createWithStyle fillStyle
                        let strokeEl =
                            Polyline.ofList curvePts
                            |> Element.createWithStyle strokeStyle
                        [ fillEl; strokeEl ]
                | Band highs ->
                    let count = min series.Points.Length highs.Length
                    if count = 0 then []
                    else
                        let pairedPoints = series.Points |> List.take count
                        let pairedHighs = highs |> List.take count
                        let xs = pairedPoints |> List.map fst
                        let yLows = pairedPoints |> List.map snd
                        let fillPen = seriesPen |> Pen.withOpacity (series.Opacity * 0.3)
                        let baseStyle =
                            Style.empty
                            |> Style.withFillPen fillPen
                            |> applyDash series.StrokeDash
                        let style =
                            match series.StrokeWidth with
                            | Some w -> baseStyle |> Style.withStrokePen (seriesPen |> Pen.withWidth (Length.ofFloat w))
                            | None -> baseStyle
                        let topPts = List.map2 (fun x yHigh -> toSvgPoint (x, yHigh)) xs pairedHighs
                        let botPts = List.map2 (fun x yLow -> toSvgPoint (x, yLow)) xs yLows
                        [ Polygon.ofList (topPts @ List.rev botPts) |> Element.createWithStyle style ]
                | Histogram binWidth ->
                    let fillStyle = Style.createWithPen seriesPen |> Style.withFillPen seriesPen
                    let baseline = scaleBaseline yScale
                    series.Points
                    |> List.collect (fun (binLeft, count) ->
                        let svgX1, svgY1 = toCoord (binLeft, count)
                        let svgX2, svgY2 = toCoord (binLeft + binWidth, baseline)
                        let rectLeft = min svgX1 svgX2
                        let rectTop = min svgY1 svgY2
                        let rectW = abs (svgX2 - svgX1)
                        let rectH = abs (svgY2 - svgY1)
                        let rectEl =
                            Rect.create
                                (Point.ofFloats (rectLeft, rectTop))
                                (Area.ofFloats (rectW, rectH))
                            |> Element.createWithStyle fillStyle
                        let labelEls =
                            match series.ValueLabels with
                            | Some format when count > 0.0 ->
                                let text = formatValueLabel format count
                                if text = "" then []
                                else
                                    let fontSize = min (canvasSize * 0.011) (max (canvasSize * 0.008) (rectW * 0.45))
                                    let gap = canvasSize * 0.005
                                    let cx = rectLeft + rectW / 2.0
                                    if rectTop - gap - fontSize >= 0.0 then
                                        [ Text.create (Point.ofFloats (cx, rectTop - gap)) text
                                          |> Text.withFontSize fontSize
                                          |> Text.withAnchor Middle
                                          |> Text.withBaseline AlphabeticBaseline
                                          |> Element.createWithStyle (Style.empty |> Style.withFillPen graph.Theme.AxisPen) ]
                                    elif rectH >= fontSize * 1.4 then
                                        [ centeredValueLabel cx (rectTop + fontSize * 0.9) fontSize (contrastingTextColor seriesPen.Color graph.Theme.AxisPen.Color) text ]
                                    else []
                            | _ -> []
                        rectEl :: labelEls)
                | SeriesKind.Box outliers ->
                    match series.Points with
                    | [ (xPos, yMin); (_, q1); (_, median); (_, q3); (_, yMax) ] ->
                        let halfWidth = series.PointRadius |> Option.defaultValue (canvasSize * 0.04)
                        let svgX = fst (toCoord (xPos, 0.0))
                        let svgY value = snd (toCoord (0.0, value))
                        let svgMin = svgY yMin
                        let svgQ1 = svgY q1
                        let svgMedian = svgY median
                        let svgQ3 = svgY q3
                        let svgMax = svgY yMax
                        let fillStyle =
                            Style.createWithPen seriesPen
                            |> Style.withFillPen seriesPen
                            |> Style.withFillOpacity 0.2
                        let strokeStyle = Style.createWithPen seriesPen
                        let outlierRadius = min (canvasSize * 0.0045) (max (canvasSize * 0.0025) (halfWidth * 0.18))
                        let outlierStyle =
                            Style.createWithPen (seriesPen |> Pen.withWidth (Length.ofFloat (canvasSize * 0.0018)))
                            |> Style.withFillOpacity 0.0
                        let outlierEls =
                            outliers
                            |> List.filter Double.IsFinite
                            |> List.map (fun value ->
                                Circle.create (Point.ofFloats (svgX, svgY value)) (Length.ofFloat outlierRadius)
                                |> Element.createWithStyle outlierStyle)
                        [
                            Rect.create
                                (Point.ofFloats (svgX - halfWidth, svgQ3))
                                (Area.ofFloats (halfWidth * 2.0, svgQ1 - svgQ3))
                            |> Element.createWithStyle fillStyle
                            Line.create (Point.ofFloats (svgX - halfWidth, svgMedian)) (Point.ofFloats (svgX + halfWidth, svgMedian))
                            |> Element.createWithStyle strokeStyle
                            Line.create (Point.ofFloats (svgX, svgQ1)) (Point.ofFloats (svgX, svgMin))
                            |> Element.createWithStyle strokeStyle
                            Line.create (Point.ofFloats (svgX, svgQ3)) (Point.ofFloats (svgX, svgMax))
                            |> Element.createWithStyle strokeStyle
                            Line.create (Point.ofFloats (svgX - halfWidth / 2.0, svgMin)) (Point.ofFloats (svgX + halfWidth / 2.0, svgMin))
                            |> Element.createWithStyle strokeStyle
                            Line.create (Point.ofFloats (svgX - halfWidth / 2.0, svgMax)) (Point.ofFloats (svgX + halfWidth / 2.0, svgMax))
                            |> Element.createWithStyle strokeStyle
                        ] @ outlierEls
                    | _ -> []
                | Violin rawValues ->
                    let finiteValues = rawValues |> List.filter Double.IsFinite
                    match series.Points with
                    | [ (xPos, yMin); (_, q1); (_, median); (_, q3); (_, yMax) ] when not finiteValues.IsEmpty ->
                        let halfWidth = series.PointRadius |> Option.defaultValue (canvasSize * 0.04)
                        let bandwidth = silvermanBandwidth finiteValues
                        let nSamples = 100
                        let extent = 2.0 * bandwidth
                        let yStep = (yMax - yMin + 2.0 * extent) / float (nSamples - 1)
                        let yStart = yMin - extent
                        let ySamples = [ for k in 0 .. nSamples - 1 -> yStart + float k * yStep ]
                        let densities = ySamples |> List.map (gaussianKde bandwidth finiteValues)
                        let maxDensity = densities |> List.max |> max epsilon
                        let svgX = fst (toCoord (xPos, 0.0))
                        let svgY y = snd (toCoord (0.0, y))
                        let rightPts =
                            List.map2 (fun y d ->
                                Point.ofFloats (svgX + (d / maxDensity) * halfWidth, svgY y))
                                ySamples densities
                        let leftPts =
                            List.map2 (fun y d ->
                                Point.ofFloats (svgX - (d / maxDensity) * halfWidth, svgY y))
                                ySamples densities
                        let violinStyle =
                            Style.empty
                            |> Style.withFillPen seriesPen
                            |> Style.withFillOpacity (series.Opacity * 0.3)
                            |> Style.withStrokePen seriesPen
                        let boxHalf = halfWidth * 0.25
                        let svgYQ1 = svgY q1
                        let svgYQ3 = svgY q3
                        let svgYMedian = svgY median
                        let svgYMin = svgY yMin
                        let svgYMax = svgY yMax
                        let strokeStyle = Style.createWithPen seriesPen
                        let boxFillStyle =
                            Style.createWithPen seriesPen
                            |> Style.withFillPen seriesPen
                            |> Style.withFillOpacity (series.Opacity * 0.6)
                        [
                            Polygon.ofList (rightPts @ List.rev leftPts)
                            |> Element.createWithStyle violinStyle
                            Rect.create
                                (Point.ofFloats (svgX - boxHalf, svgYQ3))
                                (Area.ofFloats (boxHalf * 2.0, svgYQ1 - svgYQ3))
                            |> Element.createWithStyle boxFillStyle
                            Line.create (Point.ofFloats (svgX - boxHalf, svgYMedian)) (Point.ofFloats (svgX + boxHalf, svgYMedian))
                            |> Element.createWithStyle strokeStyle
                            Line.create (Point.ofFloats (svgX, svgYQ1)) (Point.ofFloats (svgX, svgYMin))
                            |> Element.createWithStyle strokeStyle
                            Line.create (Point.ofFloats (svgX, svgYQ3)) (Point.ofFloats (svgX, svgYMax))
                            |> Element.createWithStyle strokeStyle
                        ]
                    | _ -> []
                | SeriesKind.Bar ->
                    match Map.tryFind i barLayouts with
                    | None -> []
                    | Some (groupIdx, groupCount) ->
                        let fillStyle = Style.createWithPen seriesPen |> Style.withFillPen seriesPen
                        let groupWidth = inferMinSpacing (series.Points |> List.map fst)
                        let barWidth = groupWidth / float groupCount
                        let xOffset = (float groupIdx - float (groupCount - 1) / 2.0) * barWidth
                        let baseline = scaleBaseline yScale
                        series.Points
                        |> List.collect (fun (catX, value) ->
                            let svgX1, svgY1 = toCoord (catX + xOffset - barWidth / 2.0, value)
                            let svgX2, svgY2 = toCoord (catX + xOffset + barWidth / 2.0, baseline)
                            let rectLeft = min svgX1 svgX2
                            let rectTop = min svgY1 svgY2
                            let rectW = abs (svgX2 - svgX1)
                            let rectH = abs (svgY2 - svgY1)
                            let rectEl =
                                Rect.create
                                    (Point.ofFloats (rectLeft, rectTop))
                                    (Area.ofFloats (rectW, rectH))
                                |> Element.createWithStyle fillStyle
                            let labelEls =
                                match series.ValueLabels with
                                | Some format ->
                                    let text = formatValueLabel format value
                                    if text = "" then []
                                    else
                                        let fontSize = min (canvasSize * 0.011) (max (canvasSize * 0.008) (rectW * 0.45))
                                        let gap = canvasSize * 0.005
                                        let cx = rectLeft + rectW / 2.0
                                        if value >= baseline then
                                            if rectTop - gap - fontSize >= 0.0 then
                                                [ Text.create (Point.ofFloats (cx, rectTop - gap)) text
                                                  |> Text.withFontSize fontSize
                                                  |> Text.withAnchor Middle
                                                  |> Text.withBaseline AlphabeticBaseline
                                                  |> Element.createWithStyle (Style.empty |> Style.withFillPen graph.Theme.AxisPen) ]
                                            elif rectH >= fontSize * 1.4 then
                                                [ centeredValueLabel cx (rectTop + fontSize * 0.9) fontSize (contrastingTextColor seriesPen.Color graph.Theme.AxisPen.Color) text ]
                                            else []
                                        else
                                            let rectBottom = rectTop + rectH
                                            if rectBottom + gap + fontSize <= height then
                                                [ Text.create (Point.ofFloats (cx, rectBottom + gap)) text
                                                  |> Text.withFontSize fontSize
                                                  |> Text.withAnchor Middle
                                                  |> Text.withBaseline HangingBaseline
                                                  |> Element.createWithStyle (Style.empty |> Style.withFillPen graph.Theme.AxisPen) ]
                                            elif rectH >= fontSize * 1.4 then
                                                [ centeredValueLabel cx (rectBottom - fontSize * 0.9) fontSize (contrastingTextColor seriesPen.Color graph.Theme.AxisPen.Color) text ]
                                            else []
                                | None -> []
                            rectEl :: labelEls)
                | SeriesKind.HorizontalBar ->
                    match Map.tryFind i barLayouts with
                    | None -> []
                    | Some (groupIdx, groupCount) ->
                        let fillStyle = Style.createWithPen seriesPen |> Style.withFillPen seriesPen
                        let groupHeight = inferMinSpacing (series.Points |> List.map snd)
                        let barHeight = groupHeight / float groupCount
                        let yOffset = (float groupIdx - float (groupCount - 1) / 2.0) * barHeight
                        let baseline = scaleBaseline graph.XScale
                        series.Points
                        |> List.collect (fun (value, catY) ->
                            let svgX1, svgY1 = toCoord (baseline, catY + yOffset + barHeight / 2.0)
                            let svgX2, svgY2 = toCoord (value, catY + yOffset - barHeight / 2.0)
                            let rectLeft = min svgX1 svgX2
                            let rectRight = max svgX1 svgX2
                            let rectTop = min svgY1 svgY2
                            let rectW = abs (svgX2 - svgX1)
                            let rectH = abs (svgY2 - svgY1)
                            let rectEl =
                                Rect.create
                                    (Point.ofFloats (rectLeft, rectTop))
                                    (Area.ofFloats (rectW, rectH))
                                |> Element.createWithStyle fillStyle
                            let labelEls =
                                match series.ValueLabels with
                                | Some format ->
                                    let text = formatValueLabel format value
                                    if text = "" then []
                                    else
                                        let fontSize = min (canvasSize * 0.011) (max (canvasSize * 0.008) (rectH * 0.55))
                                        let gap = canvasSize * 0.006
                                        let textWidth = estimatedTextWidth fontSize text
                                        let cy = rectTop + rectH / 2.0
                                        if value >= baseline then
                                            if rectRight + gap + textWidth <= width then
                                                [ Text.create (Point.ofFloats (rectRight + gap, cy)) text
                                                  |> Text.withFontSize fontSize
                                                  |> Text.withAnchor Start
                                                  |> Text.withBaseline CentralBaseline
                                                  |> Element.createWithStyle (Style.empty |> Style.withFillPen graph.Theme.AxisPen) ]
                                            elif rectW >= textWidth + 2.0 * gap then
                                                [ Text.create (Point.ofFloats (rectRight - gap, cy)) text
                                                  |> Text.withFontSize fontSize
                                                  |> Text.withAnchor End
                                                  |> Text.withBaseline CentralBaseline
                                                  |> Element.createWithStyle (Style.empty |> Style.withFill (contrastingTextColor seriesPen.Color graph.Theme.AxisPen.Color)) ]
                                            else []
                                        else
                                            if rectLeft - gap - textWidth >= 0.0 then
                                                [ Text.create (Point.ofFloats (rectLeft - gap, cy)) text
                                                  |> Text.withFontSize fontSize
                                                  |> Text.withAnchor End
                                                  |> Text.withBaseline CentralBaseline
                                                  |> Element.createWithStyle (Style.empty |> Style.withFillPen graph.Theme.AxisPen) ]
                                            elif rectW >= textWidth + 2.0 * gap then
                                                [ Text.create (Point.ofFloats (rectLeft + gap, cy)) text
                                                  |> Text.withFontSize fontSize
                                                  |> Text.withAnchor Start
                                                  |> Text.withBaseline CentralBaseline
                                                  |> Element.createWithStyle (Style.empty |> Style.withFill (contrastingTextColor seriesPen.Color graph.Theme.AxisPen.Color)) ]
                                            else []
                                | None -> []
                            rectEl :: labelEls)
                | GanttBar ends ->
                    let count = min series.Points.Length ends.Length
                    if count = 0 then []
                    else
                        let fillStyle =
                            Style.createWithPen seriesPen
                            |> Style.withFillPen seriesPen
                            |> Style.withFillOpacity series.Opacity
                        let fullBarHeight = series.PointRadius |> Option.defaultValue (canvasSize * 0.04)
                        let visibleGanttSeries =
                            graph.Series
                            |> List.mapi (fun idx s -> idx, s)
                            |> List.filter (fun (_, s) ->
                                s.Visible && (match s.Kind with | GanttBar _ -> true | _ -> false))
                        List.zip (series.Points |> List.take count) (ends |> List.take count)
                        |> List.collect (fun ((xStart, yRow), xEnd) ->
                            let sharingIndices =
                                visibleGanttSeries
                                |> List.choose (fun (idx, s) ->
                                    if s.Points |> List.exists (fun (_, py) -> abs (py - yRow) < epsilon) then Some idx
                                    else None)
                            let slotCount = max 1 sharingIndices.Length
                            let slotIndex =
                                sharingIndices
                                |> List.tryFindIndex ((=) i)
                                |> Option.defaultValue 0
                            let barHeight = fullBarHeight / float slotCount
                            let svgX1, svgY = toCoord (xStart, yRow)
                            let svgX2, _ = toCoord (xEnd, yRow)
                            let centerY = svgY + (float slotIndex - float (slotCount - 1) / 2.0) * barHeight
                            let rectLeft = min svgX1 svgX2
                            let rectW = max 1.0 (abs (svgX2 - svgX1))
                            let rectTop = centerY - barHeight / 2.0
                            let rectEl =
                                Rect.create
                                    (Point.ofFloats (rectLeft, rectTop))
                                    (Area.ofFloats (rectW, barHeight))
                                |> Element.createWithStyle fillStyle
                            let labelEls =
                                match series.ValueLabels with
                                | Some format ->
                                    let duration = abs (xEnd - xStart)
                                    let text = formatValueLabel format duration
                                    if text = "" then []
                                    else
                                        let fontSize = min (canvasSize * 0.011) (barHeight * 0.55)
                                        let textW = estimatedTextWidth fontSize text
                                        let gap = canvasSize * 0.006
                                        if textW + 2.0 * gap <= rectW && barHeight >= canvasSize * 0.014 then
                                            [ centeredValueLabel (rectLeft + rectW / 2.0) centerY fontSize (contrastingTextColor seriesPen.Color (Color.ofName White)) text ]
                                        elif rectLeft + rectW + gap + textW <= width then
                                            [ Text.create (Point.ofFloats (rectLeft + rectW + gap, centerY)) text
                                              |> Text.withFontSize fontSize
                                              |> Text.withAnchor Start
                                              |> Text.withBaseline CentralBaseline
                                              |> Element.createWithStyle (Style.empty |> Style.withFillPen graph.Theme.AxisPen) ]
                                        else []
                                | None -> []
                            rectEl :: labelEls)
                | SeriesKind.Lollipop ->
                    let stemWidth = series.StrokeWidth |> Option.defaultValue (canvasSize * 0.0015)
                    let dotRadius = series.PointRadius |> Option.defaultValue (canvasSize * 0.006)
                    let stemStyle = Style.createWithPen (seriesPen |> Pen.withWidth (Length.ofFloat stemWidth)) |> Style.withFillOpacity 0.0
                    let dotStyle = Style.empty |> Style.withFillPen seriesPen
                    let crossStyle = Style.createWithPen seriesPen |> Style.withFillOpacity 0.0
                    let baseline = scaleBaseline yScale
                    series.Points
                    |> List.collect (fun (x, y) ->
                        let svgX, svgY = toCoord (x, y)
                        let _, svgY0 = toCoord (x, baseline)
                        let stem = Line.create (Point.ofFloats (svgX, svgY0)) (Point.ofFloats (svgX, svgY)) |> Element.createWithStyle stemStyle
                        let cap =
                            match series.PointShape with
                            | PointShape.Circle -> [ Circle.create (Point.ofFloats (svgX, svgY)) (Length.ofFloat dotRadius) |> Element.createWithStyle dotStyle ]
                            | Square -> [ Polygon.ofList (centerPolygon (svgX, svgY) dotRadius squareUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                            | Diamond -> [ Polygon.ofList (centerPolygon (svgX, svgY) dotRadius diamondUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                            | Triangle -> [ Polygon.ofList (centerPolygon (svgX, svgY) dotRadius triangleUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                            | Cross -> centerLines (svgX, svgY) dotRadius crossUnit |> List.map (fun (from', to') -> Line.create (Point.ofFloats from') (Point.ofFloats to') |> Element.createWithStyle crossStyle)
                        stem :: cap)
                | SeriesKind.HorizontalLollipop ->
                    let stemWidth = series.StrokeWidth |> Option.defaultValue (canvasSize * 0.0015)
                    let dotRadius = series.PointRadius |> Option.defaultValue (canvasSize * 0.006)
                    let stemStyle = Style.createWithPen (seriesPen |> Pen.withWidth (Length.ofFloat stemWidth)) |> Style.withFillOpacity 0.0
                    let dotStyle = Style.empty |> Style.withFillPen seriesPen
                    let crossStyle = Style.createWithPen seriesPen |> Style.withFillOpacity 0.0
                    let baseline = scaleBaseline graph.XScale
                    series.Points
                    |> List.collect (fun (x, y) ->
                        let svgX, svgY = toCoord (x, y)
                        let svgX0, _ = toCoord (baseline, y)
                        let stem = Line.create (Point.ofFloats (svgX0, svgY)) (Point.ofFloats (svgX, svgY)) |> Element.createWithStyle stemStyle
                        let cap =
                            match series.PointShape with
                            | PointShape.Circle -> [ Circle.create (Point.ofFloats (svgX, svgY)) (Length.ofFloat dotRadius) |> Element.createWithStyle dotStyle ]
                            | Square -> [ Polygon.ofList (centerPolygon (svgX, svgY) dotRadius squareUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                            | Diamond -> [ Polygon.ofList (centerPolygon (svgX, svgY) dotRadius diamondUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                            | Triangle -> [ Polygon.ofList (centerPolygon (svgX, svgY) dotRadius triangleUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                            | Cross -> centerLines (svgX, svgY) dotRadius crossUnit |> List.map (fun (from', to') -> Line.create (Point.ofFloats from') (Point.ofFloats to') |> Element.createWithStyle crossStyle)
                        stem :: cap)
                | Heatmap values ->
                    let count = min series.Points.Length values.Length
                    if count = 0 then []
                    else
                        let pairedPoints = series.Points |> List.take count
                        let pairedValues = values |> List.take count
                        let minVal = List.min pairedValues
                        let maxVal = List.max pairedValues
                        let colorScale = series.ColorScale |> Option.defaultValue (Theme.defaultHeatmapColorScale minVal maxVal)
                        let xs = pairedPoints |> List.map fst
                        let ys = pairedPoints |> List.map snd
                        let minSpacing vs =
                            let sorted = vs |> List.sort |> List.distinct
                            match sorted |> List.pairwise |> List.map (fun (a, b) -> b - a) with
                            | spacings when not spacings.IsEmpty -> List.min spacings
                            | _ -> 1.0
                        let cellWidth = minSpacing xs
                        let cellHeight = minSpacing ys
                        List.zip pairedPoints pairedValues
                        |> List.collect (fun ((col, row), value) ->
                            let svgX1, svgY1 = toCoord (col - cellWidth / 2.0, row + cellHeight / 2.0)
                            let svgX2, svgY2 = toCoord (col + cellWidth / 2.0, row - cellHeight / 2.0)
                            let color = colorScale value
                            let rectLeft = min svgX1 svgX2
                            let rectTop = min svgY1 svgY2
                            let rectW = abs (svgX2 - svgX1)
                            let rectH = abs (svgY2 - svgY1)
                            let rectEl =
                                Rect.create
                                    (Point.ofFloats (rectLeft, rectTop))
                                    (Area.ofFloats (rectW + 1.0, rectH + 1.0))
                                |> Element.createWithStyle (Style.empty |> Style.withFill color |> Style.withFillOpacity series.Opacity)
                            let labelEls =
                                match series.ValueLabels with
                                | Some format ->
                                    let text = formatValueLabel format value
                                    if text = "" then []
                                    else
                                        let maxFontByH = rectH * 0.45
                                        let maxFontByW = rectW * 0.80 / (float text.Length * 0.6)
                                        let fontSize = min (canvasSize * 0.012) (min maxFontByH maxFontByW)
                                        if fontSize >= canvasSize * 0.006 then
                                            [ centeredValueLabel (rectLeft + rectW / 2.0) (rectTop + rectH / 2.0) fontSize (contrastingTextColor color graph.Theme.AxisPen.Color) text ]
                                        else []
                                | None -> []
                            rectEl :: labelEls)
                | CalendarHeatmap entries ->
                    match CalendarLayout.span entries with
                    | None -> []
                    | Some calendar ->
                        let values = calendar.ValueByDate |> Map.values |> List.ofSeq
                        let minValue = List.min values
                        let maxValue = List.max values
                        let colorScale = series.ColorScale |> Option.defaultValue (Theme.defaultHeatmapColorScale minValue maxValue)
                        let cellWidth = abs (fst (toCoord (1.0, 0.0)) - fst (toCoord (0.0, 0.0)))
                        let cellHeight = abs (snd (toCoord (0.0, 1.0)) - snd (toCoord (0.0, 0.0)))
                        let side = min cellWidth cellHeight
                        let drawSide = max 1.0 (side * 0.86)
                        let borderColor =
                            graph.Theme.GridPen
                            |> Option.map (fun pen -> pen.Color)
                            |> Option.defaultValue (Color.ofName LightGray)
                        let borderWidth = Length.ofFloat (max 0.5 (side * 0.04))
                        CalendarLayout.allDays calendar
                        |> List.map (fun day ->
                            let column = float (CalendarLayout.weekColumn calendar.StartMonday day)
                            let row = float (CalendarLayout.dayOfWeekIndex day)
                            let centerX, centerY = toCoord (column, row)
                            let cellRect =
                                Rect.create
                                    (Point.ofFloats (centerX - drawSide / 2.0, centerY - drawSide / 2.0))
                                    (Area.ofFloats (drawSide, drawSide))
                            match Map.tryFind day calendar.ValueByDate with
                            | Some value ->
                                let style =
                                    Style.empty
                                    |> Style.withStroke borderColor
                                    |> Style.withStrokeWidth borderWidth
                                    |> Style.withFill (colorScale value)
                                    |> Style.withFillOpacity series.Opacity
                                cellRect |> Element.createWithStyle style
                            | None ->
                                let style =
                                    Style.empty
                                    |> Style.withStroke borderColor
                                    |> Style.withStrokeWidth borderWidth
                                    |> Style.withFill graph.Theme.Background
                                cellRect |> Element.createWithStyle style)
                | Contour grid ->
                    match Contour.zRange grid with
                    | None -> []
                    | Some (zMin, zMax) ->
                        let colorScale = series.ColorScale |> Option.defaultValue (Theme.defaultHeatmapColorScale zMin zMax)
                        let levels = Contour.effectiveLevels grid
                        let toRoundedSvgPoint pt =
                            let sx, sy = toCoord pt
                            Point.ofFloats (Math.Round(sx, 1), Math.Round(sy, 1))
                        let bandEls =
                            if not grid.Filled then []
                            else
                                Contour.filledBands grid
                                |> List.groupBy fst
                                |> List.sortBy fst
                                |> List.choose (fun (midZ, polys) ->
                                    let bandPath =
                                        polys
                                        |> List.fold (fun path (_, poly) ->
                                            match poly with
                                            | first :: rest ->
                                                let moved = path |> Path.addMoveTo Absolute (toRoundedSvgPoint first)
                                                let lined = rest |> List.fold (fun p pt -> p |> Path.addLineTo Absolute (toRoundedSvgPoint pt)) moved
                                                lined |> Path.addClosePath
                                            | [] -> path) Path.empty
                                    if polys.IsEmpty then None
                                    else
                                        let fillColor = colorScale midZ
                                        let style =
                                            Style.empty
                                            |> Style.withFill fillColor
                                            |> Style.withFillOpacity series.Opacity
                                            |> Style.withStroke fillColor
                                            |> Style.withStrokeWidth (Length.ofFloat 0.6)
                                        Some (bandPath |> Element.createWithStyle style))
                        let lineWidth = series.StrokeWidth |> Option.defaultValue (if grid.Filled then 0.9 else 1.8)
                        let lineEls =
                            levels
                            |> List.choose (fun level ->
                                let segments = Contour.isoSegments grid level
                                if segments.IsEmpty then None
                                else
                                    let lineColor =
                                        if grid.Filled then graph.Theme.AxisPen.Color
                                        else colorScale level
                                    let lineOpacity = if grid.Filled then series.Opacity * 0.45 else series.Opacity
                                    let linePen = Pen.create lineColor |> Pen.withWidth (Length.ofFloat lineWidth) |> Pen.withOpacity lineOpacity
                                    let lineStyle = Style.createWithPen linePen |> Style.withFillOpacity 0.0 |> applyDash series.StrokeDash
                                    let levelPath =
                                        segments
                                        |> List.fold (fun path (p1, p2) ->
                                            path
                                            |> Path.addMoveTo Absolute (toRoundedSvgPoint p1)
                                            |> Path.addLineTo Absolute (toRoundedSvgPoint p2)) Path.empty
                                    Some (levelPath |> Element.createWithStyle lineStyle))
                        bandEls @ lineEls
                | Bubble sizes ->
                    // Radius is area-proportional: a point with twice the size value renders with twice the area.
                    // The largest bubble has radius maxRadiusPx (default 40 px, or set via withPointRadius).
                    let maxSize = sizes |> List.fold max 0.0
                    let maxRadiusPx = series.PointRadius |> Option.defaultValue (canvasSize * 0.04)
                    let fillStyle = Style.empty |> Style.withFillPen seriesPen |> Style.withFillOpacity 0.5
                    series.Points
                    |> List.mapi (fun idx pt ->
                        let svgPt = toSvgPoint pt
                        let size = sizes |> List.tryItem idx |> Option.defaultValue 0.0
                        let radius =
                            if maxSize <= 0.0 || size <= 0.0 then 0.0
                            else maxRadiusPx * sqrt (size / maxSize)
                        if radius > 0.0 then
                            [ Circle.create svgPt (Length.ofFloat radius) |> Element.createWithStyle fillStyle ]
                        else [])
                    |> List.concat
                | Candlestick priceBars | StockBar priceBars ->
                    if List.isEmpty priceBars then []
                    else
                        let isStockBarStyle = match series.Kind with | StockBar _ -> true | _ -> false
                        let halfBar = priceBars |> List.map (fun b -> b.X) |> inferMinSpacing |> fun s -> s * 0.4
                        let wickWidth = series.StrokeWidth |> Option.defaultValue (canvasSize * 0.0015)
                        priceBars
                        |> List.collect (fun bar ->
                            let svgCX, _ = toCoord (bar.X, 0.0)
                            let svgLeft, _ = toCoord (bar.X - halfBar, 0.0)
                            let svgRight, _ = toCoord (bar.X + halfBar, 0.0)
                            let svgOpen = snd (toCoord (0.0, bar.Open))
                            let svgClose = snd (toCoord (0.0, bar.Close))
                            let svgHigh = snd (toCoord (0.0, bar.High))
                            let svgLow = snd (toCoord (0.0, bar.Low))
                            let fillColor = if bar.Close >= bar.Open then graph.Theme.UpColor else graph.Theme.DownColor
                            let colorPen = Pen.create fillColor |> Pen.withOpacity series.Opacity
                            let wickStyle = Style.createWithPen (colorPen |> Pen.withWidth (Length.ofFloat wickWidth)) |> Style.withFillOpacity 0.0
                            if isStockBarStyle then
                                [
                                    Line.create (Point.ofFloats (svgCX, svgHigh)) (Point.ofFloats (svgCX, svgLow))
                                    |> Element.createWithStyle wickStyle
                                    Line.create (Point.ofFloats (svgLeft, svgOpen)) (Point.ofFloats (svgCX, svgOpen))
                                    |> Element.createWithStyle wickStyle
                                    Line.create (Point.ofFloats (svgCX, svgClose)) (Point.ofFloats (svgRight, svgClose))
                                    |> Element.createWithStyle wickStyle
                                ]
                            else
                                let svgBodyTop = min svgOpen svgClose
                                let svgBodyBottom = max svgOpen svgClose
                                let bodyHeight = max 1.0 (svgBodyBottom - svgBodyTop)
                                let bodyStyle = Style.empty |> Style.withFill fillColor |> Style.withFillOpacity series.Opacity
                                [
                                    Line.create (Point.ofFloats (svgCX, svgHigh)) (Point.ofFloats (svgCX, svgBodyTop))
                                    |> Element.createWithStyle wickStyle
                                    Line.create (Point.ofFloats (svgCX, svgBodyBottom)) (Point.ofFloats (svgCX, svgLow))
                                    |> Element.createWithStyle wickStyle
                                    Rect.create
                                        (Point.ofFloats (svgLeft, svgBodyTop))
                                        (Area.ofFloats (svgRight - svgLeft, bodyHeight))
                                    |> Element.createWithStyle bodyStyle
                                ])
                | Waterfall totalXValues ->
                    if series.Points.IsEmpty then []
                    else
                        let totalSet = Set.ofList totalXValues
                        let barHalfWidth =
                            series.Points |> List.map fst |> inferMinSpacing |> fun s -> s * 0.4
                        let barData, _ =
                            series.Points
                            |> List.mapFold (fun running (x, delta) ->
                                let isTotal = Set.contains x totalSet
                                let baseline = if isTotal then 0.0 else running
                                let top = running + delta
                                (x, baseline, top, isTotal), top) 0.0
                        let upColor = graph.Theme.UpColor
                        let downColor = graph.Theme.DownColor
                        let neutralPen = graph.Theme.AxisPen
                        let barElements =
                            barData
                            |> List.collect (fun (x, baseline, top, isTotal) ->
                                let svgX1, _ = toCoord (x - barHalfWidth, 0.0)
                                let svgX2, _ = toCoord (x + barHalfWidth, 0.0)
                                let _, svgTop = toCoord (0.0, max baseline top)
                                let _, svgBottom = toCoord (0.0, min baseline top)
                                let barHeight = max 1.0 (svgBottom - svgTop)
                                let color =
                                    if isTotal then neutralPen.Color
                                    elif top >= baseline then upColor
                                    else downColor
                                let rectStyle =
                                    Style.empty
                                    |> Style.withFill color
                                    |> Style.withFillOpacity series.Opacity
                                [ Rect.create
                                    (Point.ofFloats (min svgX1 svgX2, svgTop))
                                    (Area.ofFloats (abs (svgX2 - svgX1), barHeight))
                                  |> Element.createWithStyle rectStyle ])
                        let connectorStyle =
                            Style.createWithPen neutralPen
                            |> Style.withFillOpacity 0.0
                            |> Style.withStrokeDashArray [ 6.0; 4.0 ]
                        let connectors =
                            barData
                            |> List.pairwise
                            |> List.collect (fun ((x1, _, top1, _), (x2, _, _, _)) ->
                                let _, svgY = toCoord (0.0, top1)
                                let svgRight, _ = toCoord (x1 + barHalfWidth, 0.0)
                                let svgLeft, _ = toCoord (x2 - barHalfWidth, 0.0)
                                [ Line.create (Point.ofFloats (svgRight, svgY)) (Point.ofFloats (svgLeft, svgY))
                                  |> Element.createWithStyle connectorStyle ])
                        barElements @ connectors
                | StackedArea | NormalizedStackedArea | Streamgraph ->
                    match Map.tryFind i stackingMap with
                    | None -> []
                    | Some (xValues, baselines, tops) ->
                        let strokePen = series.StrokeWidth |> Option.map (fun w -> seriesPen |> Pen.withWidth (Length.ofFloat w)) |> Option.defaultValue seriesPen
                        let style =
                            Style.createWithPen strokePen
                            |> Style.withFillPen strokePen
                            |> applyDash series.StrokeDash
                        let toSvgXY x y = toCoord (x, y) |> Point.ofFloats
                        let topPts = List.map2 toSvgXY xValues tops
                        let basePts = List.map2 toSvgXY xValues baselines
                        [ Polygon.ofList (topPts @ List.rev basePts) |> Element.createWithStyle style ]
                | StackedBar | NormalizedStackedBar ->
                    match Map.tryFind i stackingMap with
                    | None -> []
                    | Some (xValues, baselines, tops) ->
                        let fillStyle = Style.createWithPen seriesPen |> Style.withFillPen seriesPen |> Style.withFillOpacity series.Opacity
                        let barHalfWidth = inferMinSpacing xValues * 0.4
                        List.zip3 xValues baselines tops
                        |> List.collect (fun (x, baseline, top) ->
                            let svgX1, svgY1 = toCoord (x - barHalfWidth, top)
                            let svgX2, svgY2 = toCoord (x + barHalfWidth, baseline)
                            let rectLeft = min svgX1 svgX2
                            let rectTop = min svgY1 svgY2
                            let rectW = abs (svgX2 - svgX1)
                            let rectH = abs (svgY2 - svgY1)
                            let rectEl =
                                Rect.create
                                    (Point.ofFloats (rectLeft, rectTop))
                                    (Area.ofFloats (rectW, max 1.0 rectH))
                                |> Element.createWithStyle fillStyle
                            let labelEls =
                                match series.ValueLabels with
                                | Some format ->
                                    let segmentValue = top - baseline
                                    if abs segmentValue <= epsilon then []
                                    else
                                        let text = formatValueLabel format segmentValue
                                        let fontSize = min (canvasSize * 0.011) (rectH * 0.65)
                                        if text <> "" && rectH >= canvasSize * 0.014 && estimatedTextWidth fontSize text + 4.0 <= rectW then
                                            [ centeredValueLabel (rectLeft + rectW / 2.0) (rectTop + rectH / 2.0) fontSize (contrastingTextColor seriesPen.Color (Color.ofName White)) text ]
                                        else []
                                | None -> []
                            rectEl :: labelEls)
                | HorizontalStackedBar | HorizontalNormalizedStackedBar ->
                    match Map.tryFind i horizontalStackingMap with
                    | None -> []
                    | Some (yValues, baselines, ends) ->
                        let fillStyle = Style.createWithPen seriesPen |> Style.withFillPen seriesPen |> Style.withFillOpacity series.Opacity
                        let barHalfHeight = inferMinSpacing yValues * 0.4
                        List.zip3 yValues baselines ends
                        |> List.collect (fun (y, baseline, finish) ->
                            let svgX1, svgY1 = toCoord (baseline, y - barHalfHeight)
                            let svgX2, svgY2 = toCoord (finish, y + barHalfHeight)
                            let rectLeft = min svgX1 svgX2
                            let rectTop = min svgY1 svgY2
                            let rectW = abs (svgX2 - svgX1)
                            let rectH = abs (svgY2 - svgY1)
                            let rectEl =
                                Rect.create
                                    (Point.ofFloats (rectLeft, rectTop))
                                    (Area.ofFloats (max 1.0 rectW, rectH))
                                |> Element.createWithStyle fillStyle
                            let labelEls =
                                match series.ValueLabels with
                                | Some format ->
                                    let segmentValue = finish - baseline
                                    if abs segmentValue <= epsilon then []
                                    else
                                        let text = formatValueLabel format segmentValue
                                        let fontSize = min (canvasSize * 0.011) (rectH * 0.65)
                                        if text <> "" && rectH >= canvasSize * 0.014 && estimatedTextWidth fontSize text + 4.0 <= rectW then
                                            [ centeredValueLabel (rectLeft + rectW / 2.0) (rectTop + rectH / 2.0) fontSize (contrastingTextColor seriesPen.Color (Color.ofName White)) text ]
                                        else []
                                | None -> []
                            rectEl :: labelEls)
                | ParallelSets(dimensions, rawFlows) ->
                    let numDims = dimensions.Length
                    let flows = rawFlows |> List.filter (fun f -> Double.IsFinite f.Weight && f.Weight > 0.0)
                    if numDims < 2 || flows.IsEmpty then []
                    else
                        let nodeWidth = parallelNodeWidth
                        let nodeGap = canvasSize * 0.006
                        let labelGap = parallelLabelGap
                        let labelFontSize = parallelLabelFontSize
                        let titleFontSize = parallelTitleFontSize

                        let dimX d = width * float d / float (numDims - 1)

                        let dimCategories =
                            [| for d in 0 .. numDims - 1 ->
                                flows
                                |> List.choose (fun f -> if d < f.Path.Length then Some f.Path.[d] else None)
                                |> List.distinct |]

                        let dimCatWeight d cat =
                            flows |> List.sumBy (fun f ->
                                if d < f.Path.Length && f.Path.[d] = cat then f.Weight else 0.0)

                        let dimNodePositions =
                            [| for d in 0 .. numDims - 1 ->
                                let cats = dimCategories.[d]
                                let total = cats |> List.sumBy (dimCatWeight d)
                                let available = max 0.0 (height - float (max 0 (cats.Length - 1)) * nodeGap)
                                cats
                                |> List.mapFold (fun y cat ->
                                    let h = if Double.IsFinite total && total > 0.0 then dimCatWeight d cat / total * available else 0.0
                                    (cat, y, y + h), y + h + nodeGap) 0.0
                                |> fst |]

                        let nodeTop d cat =
                            dimNodePositions.[d]
                            |> List.tryFind (fun (c, _, _) -> c = cat)
                            |> Option.map (fun (_, t, _) -> t)
                            |> Option.defaultValue 0.0

                        let nodeHeight d cat =
                            dimNodePositions.[d]
                            |> List.tryFind (fun (c, _, _) -> c = cat)
                            |> Option.map (fun (_, t, b) -> b - t)
                            |> Option.defaultValue 0.0

                        let sourceCategories = dimCategories.[0]
                        let colorForFlow (flow : ParallelFlow) =
                            let sourceCat = if not flow.Path.IsEmpty then flow.Path.[0] else ""
                            let idx = sourceCategories |> List.tryFindIndex (fun c -> c = sourceCat) |> Option.defaultValue 0
                            (Theme.penForSeries idx graph.Theme).Color

                        let textStyle = Style.empty |> Style.withFillPen graph.Theme.AxisPen

                        let nodeElements =
                            [ for d in 0 .. numDims - 1 do
                                let x = dimX d
                                for (cat, yTop, yBottom) in dimNodePositions.[d] do
                                    let h = yBottom - yTop
                                    if h > 0.0 then
                                        let nodeStyle =
                                            Style.empty
                                            |> Style.withFill graph.Theme.AxisPen.Color
                                            |> Style.withFillOpacity 0.85
                                        yield Rect.create
                                            (Point.ofFloats (x - nodeWidth / 2.0, yTop))
                                            (Area.ofFloats (nodeWidth, h))
                                          |> Element.createWithStyle nodeStyle
                                        let labelX, anchor =
                                            if d = 0 then x - nodeWidth / 2.0 - labelGap, End
                                            else x + nodeWidth / 2.0 + labelGap, Start
                                        yield Text.create (Point.ofFloats (labelX, yTop + h / 2.0)) cat
                                            |> Text.withFontSize labelFontSize
                                            |> Text.withBaseline CentralBaseline
                                            |> Text.withAnchor anchor
                                            |> Element.createWithStyle textStyle ]

                        let titleElements =
                            [ for d in 0 .. numDims - 1 do
                                let x = dimX d
                                yield Text.create (Point.ofFloats (x, -titleFontSize - parallelTitleGap)) dimensions.[d]
                                    |> Text.withFontSize titleFontSize
                                    |> Text.withAnchor Middle
                                    |> Text.withBaseline HangingBaseline
                                    |> Element.createWithStyle textStyle ]

                        let ribbonElements =
                            [ for d in 0 .. numDims - 2 do
                                let xLeft = dimX d + nodeWidth / 2.0
                                let xRight = dimX (d + 1) - nodeWidth / 2.0
                                let midX = (xLeft + xRight) / 2.0

                                let initLeftCursors =
                                    dimCategories.[d] |> List.map (fun cat -> cat, nodeTop d cat) |> Map.ofList
                                let initRightCursors =
                                    dimCategories.[d + 1] |> List.map (fun cat -> cat, nodeTop (d + 1) cat) |> Map.ofList

                                let sortedFlows =
                                    flows
                                    |> List.filter (fun f -> d + 1 < f.Path.Length)
                                    |> List.sortBy (fun f ->
                                        let li = dimCategories.[d] |> List.tryFindIndex (fun c -> c = f.Path.[d]) |> Option.defaultValue 0
                                        let ri = dimCategories.[d + 1] |> List.tryFindIndex (fun c -> c = f.Path.[d + 1]) |> Option.defaultValue 0
                                        li, ri)

                                let ribbons, _ =
                                    sortedFlows
                                    |> List.mapFold (fun (leftCursors : Map<string, float>, rightCursors : Map<string, float>) flow ->
                                        let leftCat = flow.Path.[d]
                                        let rightCat = flow.Path.[d + 1]
                                        let leftH = nodeHeight d leftCat
                                        let rightH = nodeHeight (d + 1) rightCat
                                        let leftTotal = dimCatWeight d leftCat
                                        let rightTotal = dimCatWeight (d + 1) rightCat
                                        if leftTotal <= 0.0 || rightTotal <= 0.0 || leftH <= 0.0 || rightH <= 0.0 then
                                            None, (leftCursors, rightCursors)
                                        else
                                            let leftRibbonH = flow.Weight / leftTotal * leftH
                                            let rightRibbonH = flow.Weight / rightTotal * rightH
                                            let curL = Map.tryFind leftCat leftCursors |> Option.defaultValue (nodeTop d leftCat)
                                            let curR = Map.tryFind rightCat rightCursors |> Option.defaultValue (nodeTop (d + 1) rightCat)
                                            let newLeftCursors = Map.add leftCat (curL + leftRibbonH) leftCursors
                                            let newRightCursors = Map.add rightCat (curR + rightRibbonH) rightCursors
                                            Some (curL, curL + leftRibbonH, curR, curR + rightRibbonH, flow),
                                            (newLeftCursors, newRightCursors)
                                    ) (initLeftCursors, initRightCursors)

                                for ribbonOpt in ribbons do
                                    match ribbonOpt with
                                    | None -> ()
                                    | Some (yLT, yLB, yRT, yRB, flow) ->
                                        let color = colorForFlow flow
                                        let fillStyle =
                                            Style.empty
                                            |> Style.withFill color
                                            |> Style.withFillOpacity (series.Opacity * 0.5)
                                        let path =
                                            Path.empty
                                            |> Path.addMoveTo Absolute (Point.ofFloats (xLeft, yLT))
                                            |> Path.addCubicBezierCurveTo Absolute
                                                (Point.ofFloats (midX, yLT))
                                                (Point.ofFloats (midX, yRT))
                                                (Point.ofFloats (xRight, yRT))
                                            |> Path.addLineTo Absolute (Point.ofFloats (xRight, yRB))
                                            |> Path.addCubicBezierCurveTo Absolute
                                                (Point.ofFloats (midX, yRB))
                                                (Point.ofFloats (midX, yLB))
                                                (Point.ofFloats (xLeft, yLB))
                                            |> Path.addClosePath
                                        yield path |> Element.createWithStyle fillStyle ]

                        titleElements @ ribbonElements @ nodeElements
                | Funnel labels ->
                    if series.Points.IsEmpty then []
                    else
                        let values = series.Points |> List.map (fun (_, v) -> if Double.IsFinite v && v > 0.0 then v else 0.0)
                        let maxValue = values |> List.fold max epsilon
                        let n = values.Length
                        let maxWidthFraction = 0.82
                        let gap = canvasSize * 0.008
                        let topPad = height * 0.04
                        let totalHeight = height - 2.0 * topPad
                        let stageHeight = (totalHeight - float (n - 1) * gap) / float n
                        let cx = width / 2.0
                        let largestLabelFontSize = canvasSize * 0.028
                        let largestValueFontSize = canvasSize * 0.018
                        let largestTextHeight = largestLabelFontSize * 2.2
                        let sideGap = canvasSize * 0.012
                        let insideStyle = Style.empty |> Style.withFill (Color.ofName White)
                        let besideStyle = Style.empty |> Style.withFill graph.Theme.AxisPen.Color
                        values
                        |> List.mapi (fun i value ->
                            let topWidth = (value / maxValue) * width * maxWidthFraction
                            let bottomValue = values |> List.tryItem (i + 1) |> Option.defaultValue value
                            let bottomWidth = (bottomValue / maxValue) * width * maxWidthFraction
                            let yTop = topPad + float i * (stageHeight + gap)
                            let yBottom = yTop + stageHeight
                            let yMid = (yTop + yBottom) / 2.0
                            let color = (Theme.penForSeries i graph.Theme).Color
                            let fillStyle =
                                Style.empty
                                |> Style.withFill color
                                |> Style.withFillOpacity series.Opacity
                            let trapezoid =
                                Polygon.ofList [
                                    Point.ofFloats (cx - topWidth / 2.0, yTop)
                                    Point.ofFloats (cx + topWidth / 2.0, yTop)
                                    Point.ofFloats (cx + bottomWidth / 2.0, yBottom)
                                    Point.ofFloats (cx - bottomWidth / 2.0, yBottom)
                                ]
                                |> Element.createWithStyle fillStyle
                            let stageName = labels |> List.tryItem i |> Option.defaultValue ""
                            let valueText = formatNumber (sprintf "%g") value
                            let textWidth =
                                max (estimatedTextWidth largestLabelFontSize stageName) (estimatedTextWidth largestValueFontSize valueText)
                                |> max epsilon
                            let narrowestWidth =
                                let textShare = min 1.0 (0.5 + largestTextHeight / stageHeight / 2.0)
                                min topWidth (topWidth + (bottomWidth - topWidth) * textShare)
                            let widestAtText = max topWidth bottomWidth
                            let insideFit = (narrowestWidth - sideGap) / textWidth
                            let besideFit = ((width - widestAtText) / 2.0 - 2.0 * sideGap) / textWidth
                            // Text goes beside a stage that is too narrow for it, where white would not show.
                            let isInside = insideFit >= 1.0 || insideFit >= besideFit
                            let fit = (if isInside then insideFit else besideFit) |> min (stageHeight / largestTextHeight) |> min 1.0
                            let labelFontSize = largestLabelFontSize * fit
                            let valueFontSize = largestValueFontSize * fit
                            let textX, anchor, textStyle =
                                if isInside then cx, Middle, insideStyle
                                else cx + widestAtText / 2.0 + sideGap, Start, besideStyle
                            let textAt y fontSize text =
                                Text.create (Point.ofFloats (textX, y)) text
                                |> Text.withFontSize fontSize
                                |> Text.withAnchor anchor
                                |> Text.withBaseline CentralBaseline
                                |> Element.createWithStyle textStyle
                            let nameEl = textAt (yMid - valueFontSize * 0.5) labelFontSize stageName
                            let valueEl = textAt (yMid + labelFontSize * 0.75) valueFontSize valueText
                            [ trapezoid; nameEl; valueEl ])
                        |> List.concat
                | Treemap labels ->
                    if series.Points.IsEmpty then []
                    else
                        let values = series.Points |> List.map snd
                        let positiveTotal = values |> List.filter (fun v -> Double.IsFinite v && v > 0.0) |> List.sum
                        let padding = canvasSize * 0.002
                        let rects = CommonMath.squarifiedTreemap 0.0 0.0 width height values
                        rects
                        |> List.collect (fun rect ->
                            let label = labels |> List.tryItem rect.Index |> Option.defaultValue ""
                            let value = values |> List.tryItem rect.Index |> Option.defaultValue 0.0
                            let color = (Theme.penForSeries rect.Index graph.Theme).Color
                            let rectStyle =
                                Style.empty
                                |> Style.withFill color
                                |> Style.withFillOpacity series.Opacity
                                |> Style.withStroke (graph.Theme.Background)
                                |> Style.withStrokeWidth (Length.ofFloat (canvasSize * 0.003))
                            let rx = rect.X + padding
                            let ry = rect.Y + padding
                            let rw = max 0.0 (rect.W - 2.0 * padding)
                            let rh = max 0.0 (rect.H - 2.0 * padding)
                            let rectEl =
                                Rect.create (Point.ofFloats (rx, ry)) (Area.ofFloats (rw, rh))
                                |> Element.createWithStyle rectStyle
                            let minDim = min rw rh
                            if minDim < canvasSize * 0.04 then [ rectEl ]
                            else
                                let fontSize = clamp (canvasSize * 0.012) (canvasSize * 0.028) (minDim * 0.18)
                                let cx = rx + rw / 2.0
                                let cy = ry + rh / 2.0
                                let textColor = Color.ofName White
                                let textStyle = Style.empty |> Style.withFill textColor
                                let pct = if Double.IsFinite positiveTotal && positiveTotal > 0.0 then value / positiveTotal * 100.0 else 0.0
                                let labelEl =
                                    Text.create (Point.ofFloats (cx, cy - fontSize * 0.4)) label
                                    |> Text.withFontSize fontSize
                                    |> Text.withAnchor Middle
                                    |> Text.withBaseline CentralBaseline
                                    |> Element.createWithStyle textStyle
                                let valueEl =
                                    Text.create (Point.ofFloats (cx, cy + fontSize * 0.9)) (sprintf "%.1f%%" pct)
                                    |> Text.withFontSize (fontSize * 0.75)
                                    |> Text.withAnchor Middle
                                    |> Text.withBaseline CentralBaseline
                                    |> Element.createWithStyle textStyle
                                [ rectEl; labelEl; valueEl ])
                | Bullet bullets ->
                    if bullets.IsEmpty then []
                    else
                        let safeNonNegative v = if Double.IsFinite v && v > 0.0 then v else 0.0
                        let n = bullets.Length
                        let rowH = height / float n
                        let largestFontSize = min (canvasSize * 0.024) (rowH * 0.22)
                        let widestLabel =
                            bullets
                            |> List.choose (fun b -> b.Label)
                            |> List.map (estimatedTextWidth largestFontSize)
                            |> List.fold max 0.0
                        // Labels get the room they need, up to 40% of the width; longer ones shrink to fit.
                        let labelAreaW = min widestLabel (width * 0.4)
                        let labelFontSize = if widestLabel > labelAreaW then largestFontSize * labelAreaW / widestLabel else largestFontSize
                        let barAreaX = labelAreaW + canvasSize * 0.02
                        let barAreaW = width - barAreaX - canvasSize * 0.02
                        let barH = rowH * 0.28
                        let actualH = rowH * 0.16
                        let tickH = rowH * 0.44
                        let maxThreshold =
                            bullets
                            |> List.collect (fun b -> b.Ranges |> List.map (fun r -> safeNonNegative r.Threshold))
                            |> List.append (bullets |> List.map (fun b -> safeNonNegative b.Actual))
                            |> List.append (bullets |> List.map (fun b -> safeNonNegative b.Target))
                            |> List.fold max epsilon
                        let toX v = barAreaX + safeNonNegative v / maxThreshold * barAreaW
                        let seriesPen = Theme.penForSeries i graph.Theme
                        bullets
                        |> List.mapi (fun i b ->
                            let cy = (float i + 0.5) * rowH
                            let rangeCount = b.Ranges.Length
                            let rangeElements =
                                b.Ranges
                                |> List.mapi (fun ri range ->
                                    let opacity = 0.2 + 0.55 * float (ri + 1) / float (max 1 rangeCount)
                                    let prevThreshold = if ri = 0 then 0.0 else b.Ranges.[ri - 1].Threshold
                                    let x0 = toX prevThreshold
                                    let x1 = toX range.Threshold
                                    let bandStyle =
                                        Style.empty
                                        |> Style.withFill seriesPen.Color
                                        |> Style.withFillOpacity opacity
                                    Rect.create
                                        (Point.ofFloats (min x0 x1, cy - barH / 2.0))
                                        (Area.ofFloats (abs (x1 - x0), barH))
                                    |> Element.createWithStyle bandStyle)
                            let actualStyle =
                                Style.empty
                                |> Style.withFill seriesPen.Color
                                |> Style.withFillOpacity series.Opacity
                            let actualEl =
                                Rect.create
                                    (Point.ofFloats (barAreaX, cy - actualH / 2.0))
                                    (Area.ofFloats (max 0.0 (toX b.Actual - barAreaX), actualH))
                                |> Element.createWithStyle actualStyle
                            let targetX = toX b.Target
                            let tickStyle =
                                Style.empty
                                |> Style.withFill seriesPen.Color
                                |> Style.withFillOpacity series.Opacity
                            let tickW = canvasSize * 0.008
                            let tickEl =
                                Rect.create
                                    (Point.ofFloats (targetX - tickW / 2.0, cy - tickH / 2.0))
                                    (Area.ofFloats (tickW, tickH))
                                |> Element.createWithStyle tickStyle
                            let labelElements =
                                match b.Label with
                                | None -> []
                                | Some lbl ->
                                    let labelStyle =
                                        Style.empty
                                        |> Style.withFill graph.Theme.AxisPen.Color
                                    [ Text.create (Point.ofFloats (labelAreaW, cy)) lbl
                                      |> Text.withFontSize (labelFontSize)
                                      |> Text.withAnchor End
                                      |> Text.withBaseline CentralBaseline
                                      |> Element.createWithStyle labelStyle ]
                            labelElements @ rangeElements @ [ actualEl; tickEl ])
                        |> List.concat
                | Hexbin radius ->
                    if not (Double.IsFinite radius) || radius <= 0.0 || series.Points.IsEmpty then []
                    else
                        let bins = CommonMath.hexbinBins radius series.Points
                        if bins.IsEmpty then []
                        else
                            let maxCount = bins |> List.map (fun (_, _, c) -> c) |> List.max
                            let colorScale =
                                series.ColorScale
                                |> Option.defaultValue (Theme.defaultHeatmapColorScale 0.0 (float maxCount))
                            bins
                            |> List.collect (fun (q, r, count) ->
                                // Vertices are placed in data units so cells tile whatever the two scales are.
                                let verts = CommonMath.hexFlatTopVertices (CommonMath.hexFlatTopCenter radius (q, r)) radius
                                let color = colorScale (float count)
                                let fillStyle =
                                    Style.empty
                                    |> Style.withFill color
                                    |> Style.withFillOpacity series.Opacity
                                let hexEl =
                                    Polygon.ofList (verts |> List.map toSvgPoint)
                                    |> Element.createWithStyle fillStyle
                                [ hexEl ])
                | RidgeLine rawValues ->
                    let finiteValues = rawValues |> List.filter Double.IsFinite
                    if finiteValues.IsEmpty then []
                    else
                        let ys = series.Points |> List.map snd
                        let yBaseline = if ys.IsEmpty then 0.0 else List.min ys
                        let bandwidthMultiplier = series.PointRadius |> Option.defaultValue 1.0
                        let bandwidth = CommonMath.silvermanBandwidth finiteValues * bandwidthMultiplier
                        let (xDomMin, xDomMax) = Scale.domain graph.XScale
                        let kdeSteps = 80
                        let kdeXs =
                            [ for i in 0 .. kdeSteps ->
                                xDomMin + float i / float kdeSteps * (xDomMax - xDomMin) ]
                        let densities = kdeXs |> List.map (CommonMath.gaussianKde bandwidth finiteValues)
                        let maxDensity = densities |> List.max |> max epsilon
                        let normHeight = 0.82
                        let svgBaseline = snd (toCoord (0.0, yBaseline))
                        let kdePts =
                            List.map2 (fun x density ->
                                let yData = yBaseline + density / maxDensity * normHeight
                                toCoord (x, yData) |> Point.ofFloats) kdeXs densities
                        let leftBase = toCoord (xDomMin, yBaseline) |> Point.ofFloats
                        let rightBase = toCoord (xDomMax, yBaseline) |> Point.ofFloats
                        let fillStyle =
                            Style.empty
                            |> Style.withFillPen (seriesPen |> Pen.withOpacity (series.Opacity * 0.55))
                        let strokeStyle =
                            Style.createWithPen seriesPen
                            |> Style.withFillOpacity 0.0
                            |> applyDash series.StrokeDash
                        let fillEl =
                            Polygon.ofList (leftBase :: kdePts @ [ rightBase ])
                            |> Element.createWithStyle fillStyle
                        let strokeEl =
                            Polyline.ofList kdePts
                            |> Element.createWithStyle strokeStyle
                        [ fillEl; strokeEl ]
                | Dumbbell x2Values ->
                    let lineWidth = series.StrokeWidth |> Option.defaultValue (canvasSize * 0.0015)
                    let dotRadius = series.PointRadius |> Option.defaultValue (canvasSize * 0.006)
                    let lineStyle = Style.createWithPen (seriesPen |> Pen.withWidth (Length.ofFloat lineWidth)) |> Style.withFillOpacity 0.0
                    let dotStyle = Style.empty |> Style.withFillPen seriesPen
                    let crossStyle = Style.createWithPen seriesPen |> Style.withFillOpacity 0.0
                    let dot cx cy =
                        match series.PointShape with
                        | PointShape.Circle ->
                            [ Circle.create (Point.ofFloats (cx, cy)) (Length.ofFloat dotRadius) |> Element.createWithStyle dotStyle ]
                        | Square ->
                            [ Polygon.ofList (centerPolygon (cx, cy) dotRadius squareUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                        | Diamond ->
                            [ Polygon.ofList (centerPolygon (cx, cy) dotRadius diamondUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                        | Triangle ->
                            [ Polygon.ofList (centerPolygon (cx, cy) dotRadius triangleUnit |> List.map Point.ofFloats) |> Element.createWithStyle dotStyle ]
                        | Cross ->
                            centerLines (cx, cy) dotRadius crossUnit
                            |> List.map (fun (from', to') -> Line.create (Point.ofFloats from') (Point.ofFloats to') |> Element.createWithStyle crossStyle)
                    series.Points
                    |> List.mapi (fun idx (x1, y) ->
                        let x2 = x2Values |> List.tryItem idx |> Option.defaultValue x1
                        let svgX1, svgY = toCoord (x1, y)
                        let svgX2, _ = toCoord (x2, y)
                        let connector =
                            Line.create (Point.ofFloats (svgX1, svgY)) (Point.ofFloats (svgX2, svgY))
                            |> Element.createWithStyle lineStyle
                        connector :: (dot svgX1 svgY @ dot svgX2 svgY))
                    |> List.concat
                | Pie sliceLabels ->
                    if series.Points.IsEmpty then []
                    else
                        let cx = width / 2.0
                        let cy = height / 2.0
                        let outerRadius = min width height * 0.42
                        let values = series.Points |> List.map (fun (_, v) -> if Double.IsFinite v && v > 0.0 then v else 0.0)
                        let total = List.sum values
                        if not (Double.IsFinite total) || total <= 0.0 then []
                        else
                            let tau = 2.0 * System.Math.PI
                            let startOffset = -System.Math.PI / 2.0
                            let cumulative = values |> List.scan (+) 0.0
                            values
                            |> List.mapi (fun sliceIdx v ->
                                let startAngle = startOffset + cumulative.[sliceIdx] / total * tau
                                let endAngle = startOffset + cumulative.[sliceIdx + 1] / total * tau
                                if endAngle - startAngle <= epsilon then []
                                else
                                let midAngle = (startAngle + endAngle) / 2.0
                                let color = (Theme.penForSeries sliceIdx graph.Theme).Color
                                let fillStyle =
                                    Style.empty
                                    |> Style.withFill color
                                    |> Style.withFillOpacity series.Opacity
                                let sliceEl =
                                    if endAngle - startAngle >= tau - 0.0001 then
                                        // Full circle: arc degenerates, use a circle element
                                        Circle.create (Point.ofFloats (cx, cy)) (Length.ofFloat outerRadius)
                                        |> Element.createWithStyle fillStyle
                                    else
                                        let sx = cx + outerRadius * cos startAngle
                                        let sy = cy + outerRadius * sin startAngle
                                        let ex = cx + outerRadius * cos endAngle
                                        let ey = cy + outerRadius * sin endAngle
                                        let largeArc = endAngle - startAngle > System.Math.PI
                                        Path.empty
                                        |> Path.addMoveTo Absolute (Point.ofFloats (cx, cy))
                                        |> Path.addLineTo Absolute (Point.ofFloats (sx, sy))
                                        |> Path.addEllipticalArcCurveTo Absolute
                                            (Point.ofFloats (outerRadius, outerRadius)) 0.0
                                            largeArc true (Point.ofFloats (ex, ey))
                                        |> Path.addClosePath
                                        |> Element.createWithStyle fillStyle
                                let labelEls =
                                    match sliceLabels |> List.tryItem sliceIdx |> Option.flatten with
                                    | None -> []
                                    | Some label ->
                                        let labelRadius = outerRadius * 0.65
                                        let lx = cx + labelRadius * cos midAngle
                                        let ly = cy + labelRadius * sin midAngle
                                        let labelStyle = Style.empty |> Style.withFill (Color.ofName White)
                                        [ Text.create (Point.ofFloats (lx, ly)) label
                                          |> Text.withFontSize (canvasSize * 0.011)
                                          |> Text.withAnchor Middle
                                          |> Text.withBaseline CentralBaseline
                                          |> Element.createWithStyle labelStyle ]
                                sliceEl :: labelEls)
                            |> List.concat
                | Sunburst nodes ->
                    if nodes.IsEmpty then []
                    else
                        let maxSunburstDepth = 64
                        let safeLabel s = if isNull s then "" else s
                        let safeValue v = if Double.IsFinite v && v > 0.0 then v else 0.0
                        let normalizedNodes =
                            nodes
                            |> List.map (fun n ->
                                {
                                    Label = safeLabel n.Label
                                    Value = safeValue n.Value
                                    Parent = n.Parent |> Option.map safeLabel
                                })
                        // One node per label (last wins, matching Map.ofList) prevents duplicate-edge DAG blowups.
                        let uniqueNodes =
                            normalizedNodes
                            |> List.rev
                            |> List.distinctBy (fun n -> n.Label)
                            |> List.rev
                        let scx = width / 2.0
                        let scy = height / 2.0
                        let innerRadius = min width height * 0.08
                        let ringWidth = min width height * 0.20
                        let tau = 2.0 * Math.PI
                        let startOffset = -Math.PI / 2.0

                        let nodeMap = uniqueNodes |> List.map (fun n -> n.Label, n) |> Map.ofList

                        let childrenMap =
                            uniqueNodes
                            |> List.choose (fun n -> n.Parent |> Option.map (fun p -> p, n.Label))
                            |> List.groupBy fst
                            |> List.map (fun (p, pairs) -> p, pairs |> List.map snd)
                            |> Map.ofList

                        let childrenOf label = childrenMap |> Map.tryFind label |> Option.defaultValue []

                        let roots = uniqueNodes |> List.filter (fun n -> n.Parent = None) |> List.map (fun n -> n.Label)

                        let rec effectiveValue visited depth label =
                            if Set.contains label visited || depth >= maxSunburstDepth then 0.0
                            else
                                match Map.tryFind label nodeMap with
                                | None -> 0.0
                                | Some n ->
                                    let nextVisited = Set.add label visited
                                    let children =
                                        childrenOf label
                                        |> List.filter (fun child -> not (Set.contains child nextVisited))
                                    if children.IsEmpty || depth + 1 >= maxSunburstDepth then n.Value
                                    else max n.Value (children |> List.sumBy (effectiveValue nextVisited (depth + 1)))

                        let rec layoutArcs visited depth startAngle endAngle rootLabel label =
                            if Set.contains label visited || depth >= maxSunburstDepth then []
                            else
                                let nextVisited = Set.add label visited
                                let children =
                                    childrenOf label
                                    |> List.filter (fun child -> not (Set.contains child nextVisited))
                                let thisArc = label, depth, startAngle, endAngle, rootLabel
                                if children.IsEmpty || depth + 1 >= maxSunburstDepth then [ thisArc ]
                                else
                                    let totalChildValue = children |> List.sumBy (effectiveValue nextVisited (depth + 1))
                                    if not (Double.IsFinite totalChildValue) || totalChildValue <= 0.0 then [ thisArc ]
                                    else
                                        let span = endAngle - startAngle
                                        let childArcs, _ =
                                            children
                                            |> List.mapFold (fun cursor child ->
                                                let ev = effectiveValue nextVisited (depth + 1) child
                                                let childSpan = ev / totalChildValue * span
                                                layoutArcs nextVisited (depth + 1) cursor (cursor + childSpan) rootLabel child,
                                                cursor + childSpan) startAngle
                                        thisArc :: List.concat childArcs

                        let totalRootValue = roots |> List.sumBy (effectiveValue Set.empty 0)
                        if not (Double.IsFinite totalRootValue) || totalRootValue <= 0.0 then []
                        else

                        let allArcs =
                            roots
                            |> List.mapFold (fun cursor root ->
                                let ev = effectiveValue Set.empty 0 root
                                let span = ev / totalRootValue * tau
                                layoutArcs Set.empty 0 cursor (cursor + span) root root,
                                cursor + span) startOffset
                            |> fst
                            |> List.concat

                        let labelFontSize = canvasSize * 0.011
                        let textStyle = Style.empty |> Style.withFill (Color.ofName White)

                        allArcs
                        |> List.collect (fun (label, depth, startAngle, endAngle, rootLabel) ->
                            let arcSpan = endAngle - startAngle
                            if arcSpan <= epsilon then []
                            else
                                let rInner = innerRadius + float depth * ringWidth
                                let rOuter = rInner + ringWidth
                                let colorIdx = roots |> List.tryFindIndex (fun r -> r = rootLabel) |> Option.defaultValue 0
                                let baseColor = (Theme.penForSeries colorIdx graph.Theme).Color
                                let opacity = series.Opacity * (1.0 - float depth * 0.18) |> max 0.25
                                let fillStyle =
                                    Style.empty
                                    |> Style.withFill baseColor
                                    |> Style.withFillOpacity opacity
                                    |> Style.withStroke graph.Theme.Background
                                    |> Style.withStrokeWidth (Length.ofFloat (canvasSize * 0.002))
                                let largeArc = arcSpan > Math.PI
                                let arcEl =
                                    if arcSpan >= tau - 0.0001 then
                                        let outerEl =
                                            Circle.create (Point.ofFloats (scx, scy)) (Length.ofFloat rOuter)
                                            |> Element.createWithStyle fillStyle
                                        let holeStyle =
                                            Style.empty
                                            |> Style.withFill graph.Theme.Background
                                            |> Style.withFillOpacity 1.0
                                        let innerEl =
                                            Circle.create (Point.ofFloats (scx, scy)) (Length.ofFloat rInner)
                                            |> Element.createWithStyle holeStyle
                                        [ outerEl; innerEl ]
                                    else
                                        let innerStartX = scx + rInner * cos startAngle
                                        let innerStartY = scy + rInner * sin startAngle
                                        let innerEndX   = scx + rInner * cos endAngle
                                        let innerEndY   = scy + rInner * sin endAngle
                                        let outerEndX   = scx + rOuter * cos endAngle
                                        let outerEndY   = scy + rOuter * sin endAngle
                                        let outerStartX = scx + rOuter * cos startAngle
                                        let outerStartY = scy + rOuter * sin startAngle
                                        [ Path.empty
                                          |> Path.addMoveTo Absolute (Point.ofFloats (innerStartX, innerStartY))
                                          |> Path.addEllipticalArcCurveTo Absolute (Point.ofFloats (rInner, rInner)) 0.0 largeArc true (Point.ofFloats (innerEndX, innerEndY))
                                          |> Path.addLineTo Absolute (Point.ofFloats (outerEndX, outerEndY))
                                          |> Path.addEllipticalArcCurveTo Absolute (Point.ofFloats (rOuter, rOuter)) 0.0 largeArc false (Point.ofFloats (outerStartX, outerStartY))
                                          |> Path.addClosePath
                                          |> Element.createWithStyle fillStyle ]
                                let midAngle = (startAngle + endAngle) / 2.0
                                let midRadius = (rInner + rOuter) / 2.0
                                let arcLen = arcSpan * midRadius
                                let labelEls =
                                    if arcLen < canvasSize * 0.05 then []
                                    else
                                        let lx = scx + midRadius * cos midAngle
                                        let ly = scy + midRadius * sin midAngle
                                        [ Text.create (Point.ofFloats (lx, ly)) label
                                          |> Text.withFontSize labelFontSize
                                          |> Text.withAnchor Middle
                                          |> Text.withBaseline CentralBaseline
                                          |> Element.createWithStyle textStyle ]
                                arcEl @ labelEls)
            else []
        let errorElements =
            graph.Series
            |> List.mapi (fun i series ->
                if series.Visible then
                    match series.ErrorBars with
                    | None -> []
                    | Some errorBar ->
                        let seriesPen = Theme.penForSeries i graph.Theme |> Pen.withOpacity series.Opacity
                        let yScale =
                            match series.YAxis with
                            | YLeft -> graph.YScale
                            | YRight -> graph.YScaleRight |> Option.defaultValue graph.YScale
                        let toCoord (x, y) = Scale.apply graph.XScale x, Scale.apply yScale y
                        errorBarElements seriesPen series.Points errorBar toCoord |> clipSeries series
                else [])
            |> List.concat
        (graph.Series |> List.mapi (fun i series -> seriesToElements i series |> clipSeries series) |> List.concat) @ errorElements

    let drawSeries graph =
        drawSeriesWith (fun _ elements -> elements) graph

    /// The distinct margins drawSeriesWith will ask for.
    let internal clipMargins graph =
        graph.Series |> List.filter (fun series -> series.Visible) |> List.choose clipMargin |> List.distinct

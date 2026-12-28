namespace GraphVG

open System
open SharpVG
open CommonMath

type SubplotLayout =
    | Single
    | Grid of rows: int * cols: int

type SharedAxes =
    | Independent
    | ShareX
    | ShareY
    | ShareBoth

type PointShape = Circle | Square | Diamond | Cross | Triangle

type StrokeDash =
    | Solid
    | Dashed
    | Dotted
    | DashDot

type StepMode = Before | After | Mid

type ErrorBar =
    | Symmetric of float list
    | Asymmetric of low: float list * high: float list

type PriceBar =
    {
        X : float
        Open : float
        High : float
        Low : float
        Close : float
    }

type ParallelFlow =
    {
        Path : string list
        Weight : float
    }

type BulletRange =
    {
        Threshold : float
        Label : string option
    }

type BulletData =
    {
        Label : string option
        Actual : float
        Target : float
        Ranges : BulletRange list
    }

type SunburstNode =
    {
        Label : string
        Value : float
        Parent : string option
    }

type SeriesKind =
    | Scatter
    | Line
    | SmoothLine
    | StepLine of StepMode
    | Area
    | Density
    | StackedArea
    | NormalizedStackedArea
    | Streamgraph
    | Histogram of binWidth: float
    | Box of outliers: float list
    | Bar
    | HorizontalBar
    | GanttBar of ends: float list
    | Bubble of sizes: float list
    | Heatmap of values: float list
    | CalendarHeatmap of entries: (DateTime * float) list
    | Contour of grid: ContourGrid
    | Band of highs: float list
    | Candlestick of bars: PriceBar list
    | StockBar of bars: PriceBar list
    | Violin of values: float list
    | Waterfall of totals: float list
    | ParallelSets of dimensions: string list * flows: ParallelFlow list
    | Pie of labels: string option list
    | SegmentedLine
    | Funnel of labels: string list
    | Lollipop
    | HorizontalLollipop
    | Treemap of labels: string list
    | Bullet of bullets: BulletData list
    | Hexbin of radius: float
    | RidgeLine of rawValues: float list
    | Dumbbell of x2Values: float list
    | BumpLine
    | Sunburst of nodes: SunburstNode list
    | StackedBar
    | NormalizedStackedBar
    | HorizontalStackedBar
    | HorizontalNormalizedStackedBar
    | StripPlot
    | HorizontalStripPlot

type YAxisSide = YLeft | YRight

type Series =
    {
        Points : (float * float) list
        Kind : SeriesKind
        Label : string option
        StrokeWidth : float option
        PointRadius : float option
        PointShape : PointShape
        StrokeDash : StrokeDash
        Visible : bool
        Opacity : float
        ColorScale : (float -> Color) option
        ErrorBars : ErrorBar option
        Tooltip : (float * float -> string) option
        ValueLabels : (float -> string) option
        YAxis : YAxisSide
        Panel : (int * int) option
    }

module Series =

    let private isFinitePoint (x : float, y : float) = Double.IsFinite x && Double.IsFinite y

    let private isFiniteBar (bar : PriceBar) =
        [ bar.X; bar.Open; bar.High; bar.Low; bar.Close ] |> List.forall Double.IsFinite

    let create kind points =
        {
            Points = points
            Kind = kind
            Label = None
            StrokeWidth = None
            PointRadius = None
            PointShape = Circle
            StrokeDash = Solid
            Visible = true
            Opacity = 1.0
            ColorScale = None
            ErrorBars = None
            Tooltip = None
            ValueLabels = None
            YAxis = YLeft
            Panel = None
        }

    let scatter points =
        create Scatter points

    let line points =
        create Line points

    /// Smooth monotone cubic spline through (x, y) points without overshoot.
    let smoothLine points =
        create SmoothLine points

    /// Ordinary least squares linear trend line fitted to (x, y) points (dashed by default).
    let trendLine (points : (float * float) list) =
        let finite = points |> List.filter isFinitePoint
        match CommonMath.linearRegression finite with
        | Some (slope, intercept) ->
            let xs = finite |> List.map fst
            let xMin = List.min xs
            let xMax = List.max xs
            create Line [ xMin, slope * xMin + intercept; xMax, slope * xMax + intercept ]
            |> fun s -> { s with StrokeDash = Dashed }
        | None ->
            create Line [] |> fun s -> { s with StrokeDash = Dashed }

    /// 1D Gaussian kernel density curve estimated from raw values using Silverman's rule.
    let density (values : float list) =
        create Density (CommonMath.kdeCurve None 120 values)

    /// 1D Gaussian kernel density curve estimated from raw values with an explicit bandwidth.
    let densityWithBandwidth (bandwidth : float) (values : float list) =
        create Density (CommonMath.kdeCurve (Some bandwidth) 120 values)

    let stepLine points =
        create (StepLine After) points

    let withStepMode mode (series : Series) =
        match series.Kind with
        | StepLine _ -> { series with Kind = StepLine mode }
        | _ -> series

    let area points =
        create Area points

    let stackedArea points =
        create StackedArea points

    let normalizedStackedArea points =
        create NormalizedStackedArea points

    let streamgraph points =
        create Streamgraph points

    /// Points for vertical charts over named categories: x is 1, 2, 3, … Pair with Graph.withXCategories.
    let byCategory (values : float list) =
        values |> List.mapi (fun index value -> float (index + 1), value)

    /// Points for horizontal charts over named categories: y is 1, 2, 3, … Pair with Graph.withYCategories.
    let byRow (values : float list) =
        values |> List.mapi (fun index value -> value, float (index + 1))

    /// Points over time: x is days since 1970-01-01. Pair with Graph.withXDates.
    let byDate (values : (System.DateTime * float) list) =
        values |> List.map (fun (date, value) -> DateTicks.toValue date, value)

    let bar points =
        create Bar points

    let horizontalBar points =
        create HorizontalBar points

    /// Horizontal Gantt timeline bars from (yRow, xStart, xEnd) triples.
    let gantt (tasks : (float * float * float) list) =
        let points = tasks |> List.map (fun (yRow, xStart, _) -> xStart, yRow)
        let ends = tasks |> List.map (fun (_, _, xEnd) -> xEnd)
        create (GanttBar ends) points

    /// Horizontal Gantt timeline bars from (yRow, startDate, endDate) triples; pair with Graph.withXDates.
    let ganttByDate (tasks : (float * DateTime * DateTime) list) =
        tasks
        |> List.map (fun (yRow, startDate, endDate) -> yRow, DateTicks.toValue startDate, DateTicks.toValue endDate)
        |> gantt

    let lollipop points =
        create Lollipop points

    let horizontalLollipop points =
        create HorizontalLollipop points

    let bubble (triples : (float * float * float) list) =
        let points = triples |> List.map (fun (x, y, _) -> x, y)
        let sizes = triples |> List.map (fun (_, _, s) -> s)
        create (Bubble sizes) points

    let withBubbleSizes (sizes : float list) (series : Series) =
        { series with Kind = Bubble sizes }

    let heatmap (triples : (float * float * float) list) =
        let points = triples |> List.map (fun (col, row, _) -> col, row)
        let values = triples |> List.map (fun (_, _, v) -> v)
        create (Heatmap values) points

    /// Daily calendar heatmap laid out into week columns (X) and Mon–Sun rows (Y = 0..6).
    let calendarHeatmap (entries : (DateTime * float) list) =
        let normalized = entries |> List.map (fun (date, value) -> date.Date, value)
        create (CalendarHeatmap normalized) (CalendarLayout.pointsOf normalized)

    let private contourSeries (filled : bool) (levels : float list) (xs : float list) (ys : float list) (zs : float list list) =
        let grid =
            {
                XValues = xs
                YValues = ys
                ZValues = zs
                Levels = levels
                Filled = filled
            }
        let finiteXs = xs |> List.filter Double.IsFinite
        let finiteYs = ys |> List.filter Double.IsFinite
        let corners =
            if finiteXs.IsEmpty || finiteYs.IsEmpty then []
            else [ List.min finiteXs, List.min finiteYs; List.max finiteXs, List.max finiteYs ]
        create (Contour grid) corners

    /// Iso-contour lines over a 2D scalar grid (ZValues.[row].[col] at XValues.[col], YValues.[row]).
    let contour (xs : float list) (ys : float list) (zs : float list list) =
        contourSeries false [] xs ys zs

    /// Iso-contour lines at explicit threshold levels over a 2D scalar grid.
    let contourWithLevels (levels : float list) (xs : float list) (ys : float list) (zs : float list list) =
        contourSeries false levels xs ys zs

    /// Filled contour bands with iso-contour outlines over a 2D scalar grid.
    let filledContour (xs : float list) (ys : float list) (zs : float list list) =
        contourSeries true [] xs ys zs

    let private sampleContourGrid (f : float -> float -> float) (xMin : float, xMax : float) (yMin : float, yMax : float) (cols : int, rows : int) =
        if not (Double.IsFinite xMin && Double.IsFinite xMax && Double.IsFinite yMin && Double.IsFinite yMax) then [], [], []
        else
            let safeCols = max 2 (min Contour.maximumGridDimension cols)
            let safeRows = max 2 (min Contour.maximumGridDimension rows)
            let dx = (xMax - xMin) / float (safeCols - 1)
            let dy = (yMax - yMin) / float (safeRows - 1)
            let xs = [ for c in 0 .. safeCols - 1 -> xMin + float c * dx ]
            let ys = [ for r in 0 .. safeRows - 1 -> yMin + float r * dy ]
            let zs = ys |> List.map (fun y -> xs |> List.map (fun x -> f x y))
            xs, ys, zs

    /// Samples a 2D function f x y onto a grid and builds an iso-contour line series.
    let contourOfFunction (f : float -> float -> float) (xDomain : float * float) (yDomain : float * float) (resolution : int * int) =
        let xs, ys, zs = sampleContourGrid f xDomain yDomain resolution
        contour xs ys zs

    /// Samples a 2D function f x y onto a grid and builds a filled contour band series.
    let filledContourOfFunction (f : float -> float -> float) (xDomain : float * float) (yDomain : float * float) (resolution : int * int) =
        let xs, ys, zs = sampleContourGrid f xDomain yDomain resolution
        filledContour xs ys zs

    let withColorScale (colorScale : float -> Color) (series : Series) =
        { series with ColorScale = Some colorScale }

    let band (triples : (float * float * float) list) =
        let points = triples |> List.map (fun (x, yLow, _) -> x, yLow)
        let highs = triples |> List.map (fun (_, _, yHigh) -> yHigh)
        create (Band highs) points

    let waterfall (points : (float * float) list) =
        create (Waterfall []) points

    let withTotalAt (xValues : float list) (series : Series) =
        match series.Kind with
        | Waterfall _ -> { series with Kind = Waterfall xValues }
        | _ -> series

    let candlestick (bars : PriceBar list) =
        let points = bars |> List.map (fun b -> b.X, b.Close)
        create (Candlestick bars) points

    let stockBar (bars : PriceBar list) =
        let points = bars |> List.map (fun b -> b.X, b.Close)
        create (StockBar bars) points

    let withLabel label (series : Series) =
        { series with Label = Some label }

    let withStrokeWidth width (series : Series) =
        { series with StrokeWidth = Some width }

    let withPointRadius radius (series : Series) =
        { series with PointRadius = Some radius }

    let withPointShape shape (series : Series) =
        { series with PointShape = shape }

    let withStrokeDash dash (series : Series) =
        { series with StrokeDash = dash }

    let withVisible visible (series : Series) =
        { series with Visible = visible }

    let withOpacity opacity (series : Series) =
        { series with Opacity = max 0.0 (min 1.0 opacity) }

    let withErrorBars (errorBar : ErrorBar) (series : Series) : Result<Series, string> =
        let n = series.Points.Length
        match errorBar with
        | Symmetric errors when errors.Length <> n ->
            Error (sprintf "Symmetric error list length %d does not match point count %d" errors.Length n)
        | Asymmetric (lows, _) when lows.Length <> n ->
            Error (sprintf "Asymmetric low list length %d does not match point count %d" lows.Length n)
        | Asymmetric (_, highs) when highs.Length <> n ->
            Error (sprintf "Asymmetric high list length %d does not match point count %d" highs.Length n)
        | _ ->
            Ok { series with ErrorBars = Some errorBar }

    let withTooltip (f : float * float -> string) (series : Series) =
        { series with Tooltip = Some f }

    let private defaultValueLabelFormat kind =
        match kind with
        | NormalizedStackedBar | HorizontalNormalizedStackedBar -> fun value -> sprintf "%.0f%%" value
        | _ -> formatNumber (sprintf "%.4g")

    /// Shows formatted numeric values directly on bars, stacked bars, histograms, and heatmap cells.
    let withValueLabels (series : Series) =
        { series with ValueLabels = Some (defaultValueLabelFormat series.Kind) }

    /// Shows value labels formatted with a custom function on bars, stacked bars, histograms, and heatmap cells.
    let withValueLabelFormat (format : float -> string) (series : Series) =
        { series with ValueLabels = Some format }

    let onRightAxis (series : Series) = { series with YAxis = YRight }

    let withPanel (row : int) (col : int) (series : Series) = { series with Panel = Some (row, col) }

    let ofFunction kind (f: float -> float * float) tMin tMax samples =
        let points =
            if samples <= 1 then
                [ f tMin ]
            else
                let step = (tMax - tMin) / float (samples - 1)
                [ for i in 0 .. samples - 1 -> f (tMin + float i * step) ]
        create kind points

    let lineOfFunction f tMin tMax samples = ofFunction Line f tMin tMax samples

    let scatterOfFunction f tMin tMax samples = ofFunction Scatter f tMin tMax samples

    // ── Histogram ─────────────────────────────────────────────────────────────

    let private maximumHistogramBins = 1000

    let private defaultBinCount (values : float list) =
        if values.IsEmpty then 1
        else max 5 (min maximumHistogramBins (int (System.Math.Ceiling(1.0 + System.Math.Log(float values.Length, 2.0)))))

    let histogramWithBins (binCount : int) (rawValues : float list) =
        let values = rawValues |> List.filter Double.IsFinite
        let safeBinCount = max 1 (min maximumHistogramBins binCount)
        match List.sort values with
        | [] -> create (Histogram 1.0) []
        | sorted ->
            let minimum = List.head sorted
            let maximum = List.last sorted
            let binWidth = (maximum - minimum) / float safeBinCount
            let counts = Array.zeroCreate<int> safeBinCount
            for v in values do
                let idx =
                    if binWidth <= 0.0 then safeBinCount - 1
                    else
                        let raw = int (floor ((v - minimum) / binWidth)) |> max 0 |> min (safeBinCount - 1)
                        if raw > 0 && v < minimum + float raw * binWidth then raw - 1
                        elif raw < safeBinCount - 1 && v >= minimum + float (raw + 1) * binWidth then raw + 1
                        else raw
                counts.[idx] <- counts.[idx] + 1
            let bins =
                [ for i in 0 .. safeBinCount - 1 -> minimum + float i * binWidth, float counts.[i] ]
            create (Histogram binWidth) bins

    let histogram (values : float list) =
        let finite = values |> List.filter Double.IsFinite
        histogramWithBins (defaultBinCount finite) finite

    // ── Box plot / Violin (shared summary) ────────────────────────────────────

    let private percentile (sorted : float array) (p : float) =
        let n = sorted.Length
        let idx = p * float (n - 1)
        let lower = int (floor idx)
        let upper = min (n - 1) (int (ceil idx))
        sorted.[lower] + (idx - float lower) * (sorted.[upper] - sorted.[lower])

    let private violinSummaryPoints (position : float) (values : float list) =
        let sorted = values |> List.filter Double.IsFinite |> List.sort |> Array.ofList
        let n = Array.length sorted
        if n = 0 || not (Double.IsFinite position) then []
        else
            [ position, sorted.[0]
              position, percentile sorted 0.25
              position, percentile sorted 0.50
              position, percentile sorted 0.75
              position, sorted.[n - 1] ]

    /// Tukey 1.5×IQR box summary: returns (5 summary points [whiskerLow; Q1; median; Q3; whiskerHigh], outliers).
    let private tukeyBoxSummary (position : float) (values : float list) =
        let sorted = values |> List.filter Double.IsFinite |> List.sort |> Array.ofList
        let n = Array.length sorted
        if n = 0 || not (Double.IsFinite position) then [], []
        else
            let q1 = percentile sorted 0.25
            let med = percentile sorted 0.50
            let q3 = percentile sorted 0.75
            let iqr = q3 - q1
            let lowerFence = q1 - 1.5 * iqr
            let upperFence = q3 + 1.5 * iqr
            let inliers = sorted |> Array.filter (fun v -> v >= lowerFence && v <= upperFence)
            let outliers = sorted |> Array.filter (fun v -> v < lowerFence || v > upperFence) |> Array.toList
            let whiskerLow = if inliers.Length > 0 then min q1 inliers.[0] else q1
            let whiskerHigh = if inliers.Length > 0 then max q3 inliers.[inliers.Length - 1] else q3
            [ position, whiskerLow
              position, q1
              position, med
              position, q3
              position, whiskerHigh ], outliers

    let boxAt (position : float) (values : float list) =
        let points, outliers = tukeyBoxSummary position values
        create (Box outliers) points

    let box (values : float list) =
        boxAt 0.5 values

    let violinAt (position : float) (values : float list) =
        create (Violin values) (violinSummaryPoints position values)

    let violin (values : float list) =
        violinAt 0.5 values

    let parallelSets (dimensions : string list) (flows : (string list * float) list) =
        let parallelFlows = flows |> List.map (fun (path, weight) -> { Path = path; Weight = weight })
        create (ParallelSets(dimensions, parallelFlows)) []

    let pie (values : float list) =
        let points = values |> List.mapi (fun i v -> float i, v)
        create (Pie (List.replicate values.Length None)) points

    let funnel (stages : (string * float) list) =
        let labels = stages |> List.map fst
        let points = stages |> List.mapi (fun i (_, v) -> float i, v)
        create (Funnel labels) points

    let treemap (items : (string * float) list) =
        let labels = items |> List.map fst
        let points = items |> List.mapi (fun i (_, v) -> float i, v)
        create (Treemap labels) points

    let bullet (bullets : BulletData list) =
        create (Bullet bullets) []

    let hexbin (radius : float) (points : (float * float) list) =
        create (Hexbin radius) points

    let ridgeLine (yBaseline : float) (values : float list) =
        let points = values |> List.map (fun v -> v, yBaseline)
        create (RidgeLine values) points

    let dumbbell (triples : (float * float * float) list) =
        let points = triples |> List.map (fun (y, x1, _) -> x1, y)
        let x2Values = triples |> List.map (fun (_, _, x2) -> x2)
        create (Dumbbell x2Values) points

    let bumpLine points =
        create BumpLine points

    let sunburst (nodes : SunburstNode list) =
        create (Sunburst nodes) []

    let stackedBar points =
        create StackedBar points

    let normalizedStackedBar points =
        create NormalizedStackedBar points

    /// Horizontal stacked bars; positive values stack rightward from zero and negative values stack leftward (diverging bars).
    /// Points are (value, yRow) pairs — pair with Series.byRow and Graph.withYCategories.
    let horizontalStackedBar points =
        create HorizontalStackedBar points

    /// Horizontal 100% stacked bars normalized per row.
    /// Points are (value, yRow) pairs — pair with Series.byRow and Graph.withYCategories.
    let horizontalNormalizedStackedBar points =
        create HorizontalNormalizedStackedBar points

    let stripPlot (xPosition : float) (values : float list) =
        let points = values |> List.map (fun v -> xPosition, v)
        create StripPlot points

    let horizontalStrip (yPosition : float) (values : float list) =
        let points = values |> List.map (fun v -> v, yPosition)
        create HorizontalStripPlot points

    let withSliceLabels (labels : string list) (series : Series) =
        match series.Kind with
        | Pie _ -> { series with Kind = Pie (labels |> List.map Some) }
        | _ -> series

    // ── Non-finite data ───────────────────────────────────────────────────────

    /// Removes NaN and infinite data so one bad value cannot corrupt the scales or the SVG.
    /// Values paired with a point are removed with it. Kinds that match points by index across
    /// series or labels keep the point and treat its value as zero. SegmentedLine gets a break.
    let internal withoutNonFinite (series : Series) =
        let pairedValues =
            match series.Kind with
            | Bubble values | Heatmap values | Band values | Dumbbell values | GanttBar values when values.Length = series.Points.Length -> Some values
            | _ -> None
        let keep =
            match pairedValues with
            | Some values -> List.map2 (fun point value -> isFinitePoint point && Double.IsFinite value) series.Points values
            | None -> series.Points |> List.map isFinitePoint
        let kept values =
            if List.length values = keep.Length then
                List.zip keep values |> List.filter fst |> List.map snd
            else values
        let finiteOrZero value = if Double.IsFinite value then value else 0.0
        let finiteNonNegative value = if Double.IsFinite value && value > 0.0 then value else 0.0
        match series.Kind with
        | Candlestick bars ->
            let finiteBars = bars |> List.filter isFiniteBar
            { series with
                Kind = Candlestick finiteBars
                Points = finiteBars |> List.map (fun b -> b.X, b.Close) }
        | StockBar bars ->
            let finiteBars = bars |> List.filter isFiniteBar
            { series with
                Kind = StockBar finiteBars
                Points = finiteBars |> List.map (fun b -> b.X, b.Close) }
        | CalendarHeatmap entries ->
            let finiteEntries = entries |> List.filter (fun (_, value) -> Double.IsFinite value)
            { series with
                Kind = CalendarHeatmap finiteEntries
                Points = CalendarLayout.pointsOf finiteEntries }
        | Contour _ -> series
        | Bullet bullets ->
            let sanitized =
                bullets
                |> List.map (fun b ->
                    {
                        Label = b.Label
                        Actual = finiteNonNegative b.Actual
                        Target = finiteNonNegative b.Target
                        Ranges =
                            b.Ranges
                            |> List.map (fun r ->
                                {
                                    Threshold = finiteNonNegative r.Threshold
                                    Label = r.Label
                                })
                    })
            { series with Kind = Bullet sanitized }
        | ParallelSets(dimensions, flows) ->
            let finiteFlows = flows |> List.filter (fun f -> Double.IsFinite f.Weight && f.Weight > 0.0)
            { series with Kind = ParallelSets(dimensions, finiteFlows) }
        | Sunburst nodes ->
            let sanitizedNodes =
                nodes
                |> List.map (fun n ->
                    {
                        Label = n.Label
                        Value = finiteNonNegative n.Value
                        Parent = n.Parent
                    })
            { series with Kind = Sunburst sanitizedNodes }
        | Hexbin radius when not (Double.IsFinite radius) || radius <= 0.0 ->
            { series with Points = [] }
        | _ when List.forall id keep ->
            match series.Kind with
            | Violin values -> { series with Kind = Violin (values |> List.filter Double.IsFinite) }
            | RidgeLine values -> { series with Kind = RidgeLine (values |> List.filter Double.IsFinite) }
            | Box outliers -> { series with Kind = Box (outliers |> List.filter Double.IsFinite) }
            | _ -> series
        | SegmentedLine ->
            { series with Points = series.Points |> List.map (fun point -> if isFinitePoint point then point else (nan, nan)) }
        | StackedArea | NormalizedStackedArea | Streamgraph | StackedBar | NormalizedStackedBar | HorizontalStackedBar | HorizontalNormalizedStackedBar | Pie _ | Funnel _ | Treemap _ ->
            { series with Points = series.Points |> List.map (fun (x, y) -> finiteOrZero x, finiteOrZero y) }
        | kind ->
            let finiteKind =
                match kind with
                | Bubble values -> Bubble (kept values)
                | Heatmap values -> Heatmap (kept values)
                | Band values -> Band (kept values)
                | Dumbbell values -> Dumbbell (kept values)
                | GanttBar values -> GanttBar (kept values)
                | Box outliers -> Box (outliers |> List.filter Double.IsFinite)
                | RidgeLine values -> RidgeLine (values |> List.filter Double.IsFinite)
                | Violin values -> Violin (values |> List.filter Double.IsFinite)
                | other -> other
            let finiteErrors =
                series.ErrorBars
                |> Option.map (fun errorBar ->
                    match errorBar with
                    | Symmetric errors -> Symmetric (kept errors)
                    | Asymmetric (lows, highs) -> Asymmetric (kept lows, kept highs))
            { series with
                Points = kept series.Points
                Kind = finiteKind
                ErrorBars = finiteErrors }

    // ── Bounds ────────────────────────────────────────────────────────────────

    /// Data-aware bounds for auto-scaling. Histogram extends x domain to cover
    /// the right edge of the last bin; Box gives a unit x span around the position.
    let bounds (series : Series) =
        match series.Kind with
        | ParallelSets _ | Pie _ | Funnel _ | Treemap _ | Bullet _ | Sunburst _ ->
            (0.0, 1.0), (0.0, 1.0)
        | _ when not (series.Points |> List.exists isFinitePoint) ->
            (0.0, 1.0), (0.0, 1.0)
        | Histogram binWidth ->
            let xs, ys = series.Points |> List.unzip
            (List.min xs, List.max xs + binWidth), (0.0, List.fold max 0.0 ys)
        | Box outliers ->
            let xs, ys = series.Points |> List.unzip
            let position = List.min xs
            let allY = ys @ (outliers |> List.filter Double.IsFinite)
            (position - 0.5, position + 0.5), (List.min allY, List.max allY)
        | Violin _ ->
            let xs, ys = series.Points |> List.unzip
            let position = List.min xs
            (position - 0.5, position + 0.5), (List.min ys, List.max ys)
        | Density ->
            let xs, ys = series.Points |> List.unzip
            (List.min xs, List.max xs), (0.0, List.fold max 0.0 ys)
        | GanttBar ends ->
            let xStarts, ys = series.Points |> List.unzip
            let allX = xStarts @ (ends |> List.filter Double.IsFinite)
            (List.min allX, List.max allX), (List.min ys - 0.5, List.max ys + 0.5)
        | Bar | Lollipop ->
            let xs, ys = series.Points |> List.unzip
            (List.min xs - 0.5, List.max xs + 0.5), (min 0.0 (List.min ys), List.max ys)
        | StackedBar ->
            let xs, ys = series.Points |> List.unzip
            (List.min xs - 0.5, List.max xs + 0.5), (List.fold min 0.0 ys, List.fold max 0.0 ys)
        | Area | StackedArea ->
            let xs, ys = series.Points |> List.unzip
            (List.min xs, List.max xs), (List.fold min 0.0 ys, List.fold max 0.0 ys)
        | NormalizedStackedArea ->
            let xs = series.Points |> List.map fst
            (List.min xs, List.max xs), (0.0, 100.0)
        | Streamgraph ->
            let xs, ys = series.Points |> List.unzip
            let halfHeight = (ys |> List.map abs |> List.max) / 2.0
            (List.min xs, List.max xs), (-halfHeight, halfHeight)
        | NormalizedStackedBar ->
            let xs, _ = series.Points |> List.unzip
            (List.min xs - 0.5, List.max xs + 0.5), (0.0, 100.0)
        | HorizontalBar | HorizontalLollipop ->
            let xs, ys = series.Points |> List.unzip
            (min 0.0 (List.min xs), List.max xs), (List.min ys - 0.5, List.max ys + 0.5)
        | HorizontalStackedBar ->
            let xs, ys = series.Points |> List.unzip
            (List.fold min 0.0 xs, List.fold max 0.0 xs), (List.min ys - 0.5, List.max ys + 0.5)
        | HorizontalNormalizedStackedBar ->
            let _, ys = series.Points |> List.unzip
            (0.0, 100.0), (List.min ys - 0.5, List.max ys + 0.5)
        | Heatmap _ ->
            let xs, ys = series.Points |> List.unzip
            let halfSpan values =
                let sorted = values |> List.sort |> List.distinct
                match sorted |> List.pairwise |> List.map (fun (a, b) -> b - a) with
                | spacings when not spacings.IsEmpty -> List.min spacings / 2.0
                | _ -> 0.5
            (List.min xs - halfSpan xs, List.max xs + halfSpan xs),
            (List.min ys - halfSpan ys, List.max ys + halfSpan ys)
        | CalendarHeatmap entries ->
            match CalendarLayout.span entries with
            | None -> (0.0, 1.0), (0.0, 1.0)
            | Some calendar -> (-0.5, float calendar.WeekCount - 0.5), (-0.5, 6.5)
        | Contour grid ->
            let finiteXs = grid.XValues |> List.filter Double.IsFinite
            let finiteYs = grid.YValues |> List.filter Double.IsFinite
            if finiteXs.IsEmpty || finiteYs.IsEmpty then (0.0, 1.0), (0.0, 1.0)
            else (List.min finiteXs, List.max finiteXs), (List.min finiteYs, List.max finiteYs)
        | Band highs ->
            let xs, yLows = series.Points |> List.unzip
            let finiteHighs = highs |> List.filter Double.IsFinite
            let yMax = List.fold max (List.max yLows) finiteHighs
            (List.min xs, List.max xs), (List.min yLows, yMax)
        | Waterfall _ ->
            let xs, deltas = series.Points |> List.unzip
            let runningTotals = deltas |> List.scan (+) 0.0
            (List.min xs - 0.5, List.max xs + 0.5), (List.min runningTotals, List.max runningTotals)
        | Candlestick bars | StockBar bars ->
            let xs = bars |> List.map (fun b -> b.X)
            let yMin = bars |> List.map (fun b -> b.Low) |> List.min
            let yMax = bars |> List.map (fun b -> b.High) |> List.max
            (List.min xs, List.max xs), (yMin, yMax)
        | RidgeLine rawValues ->
            let _, ys = series.Points |> List.unzip
            let yBaseline = if ys.IsEmpty then 0.0 else List.min ys
            let height = series.PointRadius |> Option.defaultValue 1.0
            let finiteRaw = rawValues |> List.filter Double.IsFinite
            let xMin = if finiteRaw.IsEmpty then 0.0 else List.min finiteRaw
            let xMax = if finiteRaw.IsEmpty then 1.0 else List.max finiteRaw
            (xMin, xMax), (yBaseline, yBaseline + height)
        | StripPlot ->
            let xs, ys = series.Points |> List.unzip
            let xPos = List.min xs
            (xPos - 0.5, xPos + 0.5), (List.min ys, List.max ys)
        | HorizontalStripPlot ->
            let xs, ys = series.Points |> List.unzip
            let yPos = List.min ys
            (List.min xs, List.max xs), (yPos - 0.5, yPos + 0.5)
        | Dumbbell x2Values ->
            let x1s = series.Points |> List.map fst
            let ys = series.Points |> List.map snd
            let allX = x1s @ (x2Values |> List.filter Double.IsFinite)
            (List.min allX, List.max allX), (List.min ys - 0.5, List.max ys + 0.5)
        | SegmentedLine ->
            let finite = series.Points |> List.filter (fun (x, y) -> not (Double.IsNaN x || Double.IsNaN y))
            let xs, ys = finite |> List.unzip
            (List.min xs, List.max xs), (List.min ys, List.max ys)
        | _ ->
            let xs, ys = series.Points |> List.unzip
            let yMin, yMax =
                match series.ErrorBars with
                | Some (Symmetric errors) when errors.Length = ys.Length ->
                    List.map2 (fun y e -> y - e) ys errors |> List.min,
                    List.map2 (fun y e -> y + e) ys errors |> List.max
                | Some (Asymmetric (lows, highs)) when lows.Length = ys.Length && highs.Length = ys.Length ->
                    List.map2 (fun y lo -> y - lo) ys lows |> List.min,
                    List.map2 (fun y hi -> y + hi) ys highs |> List.max
                | _ ->
                    List.min ys, List.max ys
            (List.min xs, List.max xs), (yMin, yMax)

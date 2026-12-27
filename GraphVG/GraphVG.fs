namespace GraphVG

open SharpVG
open CommonMath
open Layout

module GraphVG =

    let private tooltipHitTargets (graph : Graph) : Element list =
        let isOnCanvas (svgX, svgY) = svgX >= 0.0 && svgX <= graph.Width && svgY >= 0.0 && svgY <= graph.Height
        graph.Series
        |> List.collect (fun series ->
            match series.Tooltip with
            | None -> []
            | Some tooltipFn ->
                let yScale =
                    match series.YAxis with
                    | YLeft -> graph.YScale
                    | YRight -> graph.YScaleRight |> Option.defaultValue graph.YScale
                let toSvgCoord (x, y) = Scale.apply graph.XScale x, Scale.apply yScale y
                series.Points
                |> List.filter (fun (x, y) -> System.Double.IsFinite x && System.Double.IsFinite y)
                |> List.filter (toSvgCoord >> isOnCanvas)
                |> List.map (fun (x, y) ->
                    let svgX, svgY = toSvgCoord (x, y)
                    let text = tooltipFn (x, y)
                    let hitStyle = Style.empty |> Style.withFillOpacity 0.0
                    let circle = Circle.create (Point.ofFloats (svgX, svgY)) (Length.ofFloat (canvasSize * 0.008))
                    let content =
                        circle
                        |> Circle.toTag
                        |> Tag.insertAttribute (Attribute.createXML "pointer-events" "all")
                        |> Tag.addBody ("<title>" + Tag.escapeText text + "</title>")
                        |> TagContent
                    { Element.createWithStyle hitStyle circle with Content = content }))

    /// Part of the canvas in pixels that series may draw in.
    type private PlotArea =
        {
            Left : float
            Top : float
            Width : float
            Height : float
        }

    /// The id spells out the geometry, so equal ids in SVGs inlined on one page are interchangeable.
    let private clipId (area : PlotArea) (margin : float) =
        [ area.Left; area.Top; area.Width; area.Height; margin ]
        |> List.map (fun value -> (sprintf "%g" value).Replace('.', '_').Replace("-", "n"))
        |> String.concat "-"
        |> sprintf "graphvg-clip-%s"

    let private clipPaths (area : PlotArea) graph =
        Graph.clipMargins graph
        |> List.map (fun margin ->
            Rect.create
                (Point.ofFloats (area.Left - margin, area.Top - margin))
                (Area.ofFloats (area.Width + 2.0 * margin, area.Height + 2.0 * margin))
            |> Element.create
            |> ClipPath.ofElement (clipId area margin))

    let private clippedSeries (area : PlotArea) graph =
        let clip margin elements =
            match elements with
            | [] -> []
            | _ -> [ Group.ofList elements |> Element.createWithStyle (Style.empty |> Style.withClipPath (clipId area margin)) ]
        Graph.drawSeriesWith clip graph

    let private toSvgWithClips clips elements =
        let definitions = clips |> List.distinct |> List.fold (fun defs clip -> SvgDefinitions.addClipPath clip defs) SvgDefinitions.empty
        let svg = Svg.ofList elements
        if List.isEmpty clips then svg else svg |> Svg.withDefinitions definitions

    /// Title padding sits outside the legend's, so a top legend starts below the title.
    let private legendElements (graph : Graph) (padding : GraphPadding) =
        let legendPadding = { padding with Top = padding.Top - (titlePadding graph).Top }
        graph.Legend
        |> Option.map (fun legend ->
            Legend.toElements (fun i -> Theme.penForSeries i graph.Theme) graph.Theme.AxisPen graph.Series legend legendPadding (graph.Width, graph.Height))
        |> Option.defaultValue []

    let private layer className (elements : Element list) =
        match elements with
        | [] -> []
        | _ -> [ Group.ofList elements |> Element.createWithClass className ]

    let private buildSingleSvg (graph : Graph) =
        let size = graph.Width, graph.Height
        let padding = graphPadding graph
        let axes = [ graph.XAxis; graph.YAxis; graph.RightAxis ] |> List.choose id
        let hasCalendarHeatmap =
            graph.Series |> List.exists (fun series -> match series.Kind with | CalendarHeatmap _ -> true | _ -> false)
        let gridElements =
            if hasCalendarHeatmap then []
            else axes |> List.collect (Axis.toGridElementsOnCanvas size graph.Theme)
        let axisElements = axes |> List.collect (Axis.toElementsOnCanvas size graph.Theme graph.LayoutSpacing)
        let toSvgCoord = Graph.toScaledSvgCoordinates graph
        let plotArea =
            {
                Left = 0.0
                Top = 0.0
                Width = graph.Width
                Height = graph.Height
            }
        [
            [ backgroundElement graph.Theme.Background padding size ]
            graph.Theme.PlotBackground |> Option.map (fun c -> plotBackground c size) |> Option.toList
            layer "graphvg-grid" gridElements
            layer "graphvg-series" (clippedSeries plotArea graph)
            layer "graphvg-annotations" (Annotation.toElements toSvgCoord graph.Theme.AxisPen graph.TitleStyle.FontSize graph.Annotations)
            layer "graphvg-legend" (legendElements graph padding)
            layer "graphvg-color-ramp" (Layout.heatmapRampElements graph.Theme.AxisPen graph)
            layer "graphvg-axes" axisElements
            graph.Title |> Option.map (fun title -> titleElement title graph.TitleStyle.FontSize graph.TitleStyle.Alignment graph.Theme.AxisPen.Color padding graph.Width) |> Option.toList
            layer "graphvg-tooltips" (tooltipHitTargets graph)
        ]
        |> List.concat
        |> toSvgWithClips (clipPaths plotArea graph)
        |> Svg.withViewBox (viewBoxForPadding padding size)

    let private maximumGridDimension = 50

    let private buildGridSvg (graph : Graph) rawRows rawCols =
        let rows = max 1 (min maximumGridDimension rawRows)
        let cols = max 1 (min maximumGridDimension rawCols)
        let size = graph.Width, graph.Height
        let panelW = graph.Width / float cols
        let panelH = graph.Height / float rows
        let innerPad = min panelW panelH * 0.13

        let inPanel r c (s : Series) =
            match s.Panel with
            | None -> r = 0 && c = 0
            | Some (pr, pc) -> pr = r && pc = c

        let panelTitleAt r c =
            graph.PanelTitles
            |> Map.tryFind (r, c)
            |> Option.filter (fun title -> not (System.String.IsNullOrEmpty title))

        let axisKind (axisOpt : Axis option) =
            match axisOpt with
            | Some axis ->
                match axis.Ticks with
                | LabeledTicks labels -> Some (Choice1Of2 labels)
                | DateTicks target -> Some (Choice2Of2 target)
                | _ -> None
            | None -> None

        let xAxisSpecial = axisKind graph.XAxis
        let yAxisSpecial = axisKind graph.YAxis
        let xIsCategory = match xAxisSpecial with Some (Choice1Of2 _) -> true | _ -> false
        let yIsCategory = match yAxisSpecial with Some (Choice1Of2 _) -> true | _ -> false
        let hasEdgeAxes = xAxisSpecial.IsSome || yAxisSpecial.IsSome

        let panelTitleFontSize = min (canvasSize * 0.016) (max (canvasSize * 0.010) (innerPad * 0.42))
        let panelAxisFontSize =
            match graph.YAxis |> Option.orElse graph.XAxis with
            | Some axis -> axis.FontSize
            | None -> canvasSize * 0.012
        let yCategoryWidth =
            match yAxisSpecial with
            | Some (Choice1Of2 labels) ->
                labels
                |> List.map (snd >> estimatedTextWidth panelAxisFontSize)
                |> List.fold max 0.0
            | _ -> 0.0

        let leftPad =
            if yIsCategory then min (panelW * 0.42) (max innerPad (yCategoryWidth + canvasSize * 0.03))
            elif hasEdgeAxes then min (panelW * 0.30) (max innerPad (canvasSize * 0.055))
            else innerPad
        let rightPad =
            if yIsCategory then min (panelW * 0.20) (innerPad * 0.55)
            else innerPad
        let bottomPad = innerPad
        let topPadForRow r =
            let rowHasTitle = [ 0 .. cols - 1 ] |> List.exists (fun c -> (panelTitleAt r c).IsSome)
            if rowHasTitle then min (panelH * 0.35) (innerPad + panelTitleFontSize * 1.1)
            else innerPad

        let padded (lo, hi) =
            let span = max (hi - lo) 1e-10
            lo - span * 0.1, hi + span * 0.1

        let padLog logBase (lo, hi) =
            let logLo = System.Math.Log lo
            let logHi = System.Math.Log hi
            let logSpan = max (logHi - logLo) (System.Math.Log logBase * 0.5)
            System.Math.Exp(logLo - logSpan * 0.1), System.Math.Exp(logHi + logSpan * 0.1)

        let pixelRangeFor graphScale (loPix, hiPix) =
            let first, last =
                match graphScale with
                | Scale.Linear(_, r) -> r
                | Scale.Log(_, r, _) -> r
            if first <= last then loPix, hiPix else hiPix, loPix

        let positiveXValues (series : Series) =
            let extra =
                match series.Kind with
                | Dumbbell x2Values | GanttBar x2Values -> x2Values
                | Candlestick bars | StockBar bars -> bars |> List.map (fun bar -> bar.X)
                | _ -> []
            (series.Points |> List.map fst) @ extra
            |> List.filter (fun value -> System.Double.IsFinite value && value > 0.0)

        let positiveYValues (series : Series) =
            let extra =
                match series.Kind with
                | Band highs -> highs
                | Candlestick bars | StockBar bars -> bars |> List.collect (fun bar -> [ bar.Low; bar.High ])
                | _ -> []
            (series.Points |> List.map snd) @ extra
            |> List.filter (fun value -> System.Double.IsFinite value && value > 0.0)

        let buildPanelScale graphScale pixelBounds rawBounds includeZero (positiveValues : unit -> float list) =
            let pixelRange = pixelRangeFor graphScale pixelBounds
            match graphScale with
            | Scale.Linear _ ->
                let domain =
                    if includeZero then
                        let lo = min 0.0 (fst rawBounds)
                        let hi = max 0.0 (snd rawBounds)
                        let span = max (hi - lo) 1e-10
                        let paddedLo = if lo >= 0.0 then 0.0 else lo - span * 0.1
                        paddedLo, hi + span * 0.1
                    else
                        padded rawBounds
                Scale.linear domain pixelRange
            | Scale.Log(fallbackDomain, _, logBase) ->
                let lo, hi =
                    if fst rawBounds > 0.0 && snd rawBounds > 0.0 then rawBounds
                    else
                        match positiveValues () with
                        | [] ->
                            if fst fallbackDomain > 0.0 && snd fallbackDomain > 0.0 then fallbackDomain
                            else 1.0, logBase
                        | positives -> List.min positives, List.max positives
                Scale.log (padLog logBase (lo, hi)) pixelRange logBase

        let panelAxisPosition crossingScale (pixMin, pixMax) =
            let target =
                match crossingScale with
                | Scale.Linear _ -> 0.0
                | Scale.Log((lowest, _), _, _) -> lowest
            Scale.apply crossingScale target |> clamp pixMin pixMax

        let includeZeroYKind kind =
            match kind with
            | Bar | StackedBar | NormalizedStackedBar
            | Area | Density | StackedArea | NormalizedStackedArea
            | Lollipop | Waterfall _ | Histogram _ -> true
            | _ -> false

        let includeZeroXKind kind =
            match kind with
            | HorizontalBar | HorizontalLollipop | HorizontalStackedBar | HorizontalNormalizedStackedBar -> true
            | _ -> false

        let computeSeriesExtents (seriesList : Series list) =
            let allBounds = seriesList |> List.map Series.bounds
            let stackedXMin, stackedXMax = Graph.stackedDomain seriesList |> Option.defaultValue (infinity, -infinity)
            let domMin = allBounds |> List.map (fst >> fst) |> List.fold min stackedXMin
            let domMax = allBounds |> List.map (fst >> snd) |> List.fold max stackedXMax
            let stackedYMin, stackedYMax = Graph.stackedRange seriesList |> Option.defaultValue (infinity, -infinity)
            let rMin = allBounds |> List.map (snd >> fst) |> List.fold min stackedYMin
            let rMax = allBounds |> List.map (snd >> snd) |> List.fold max stackedYMax
            (domMin, domMax), (rMin, rMax)

        let assignedSeries =
            graph.Series
            |> List.filter (fun s ->
                match s.Panel with
                | None -> true
                | Some (pr, pc) -> pr >= 0 && pr < rows && pc >= 0 && pc < cols)

        let sharedExtents =
            if assignedSeries.IsEmpty then None
            else Some (computeSeriesExtents assignedSeries)

        let shareX = graph.SharedAxes = ShareX || graph.SharedAxes = ShareBoth
        let shareY = graph.SharedAxes = ShareY || graph.SharedAxes = ShareBoth

        let applyTemplate (template : Axis option) (special : Choice<(float * string) list, int> option) (axis : Axis) =
            let withTicks =
                match special with
                | Some (Choice1Of2 labels) ->
                    { axis with
                        Ticks = LabeledTicks labels
                        HideOriginTick = false
                        HideOriginLabel = false }
                | Some (Choice2Of2 target) ->
                    { axis with
                        Ticks = DateTicks (min 5 target)
                        HideOriginTick = false
                        HideOriginLabel = false }
                | None -> axis
            match template |> Option.bind (fun t -> t.TickFormat) with
            | Some fmt -> { withTicks with TickFormat = Some fmt }
            | None -> withTicks

        let panelClips, panelElements =
            [ for r in 0..rows-1 do
                let topPad = topPadForRow r
                for c in 0..cols-1 do
                    let panelSeries = graph.Series |> List.filter (inPanel r c)
                    let titleOpt = panelTitleAt r c
                    let xPixMin = float c * panelW + leftPad
                    let xPixMax = float c * panelW + panelW - rightPad
                    let yPixMin = float r * panelH + topPad
                    let yPixMax = float r * panelH + panelH - bottomPad
                    let panelTitleEls =
                        titleOpt
                        |> Option.map (fun title ->
                            Text.create (Point.ofFloats ((xPixMin + xPixMax) / 2.0, float r * panelH + canvasSize * 0.012)) title
                            |> Text.withFontSize panelTitleFontSize
                            |> Text.withAnchor Middle
                            |> Text.withBaseline HangingBaseline
                            |> Element.createWithStyle (Style.empty |> Style.withFill graph.Theme.AxisPen.Color))
                        |> Option.toList
                    if not panelSeries.IsEmpty then
                        let localXBounds, localYBounds = computeSeriesExtents panelSeries
                        let xSourceSeries = if shareX then assignedSeries else panelSeries
                        let ySourceSeries = if shareY then assignedSeries else panelSeries
                        let xRawBounds =
                            match shareX, sharedExtents with
                            | true, Some (sharedX, _) -> sharedX
                            | _ -> localXBounds
                        let yRawBounds =
                            match shareY, sharedExtents with
                            | true, Some (_, sharedY) -> sharedY
                            | _ -> localYBounds

                        let xScale =
                            if xIsCategory then
                                Scale.linear (Scale.domain graph.XScale) (pixelRangeFor graph.XScale (xPixMin, xPixMax))
                            else
                                buildPanelScale graph.XScale (xPixMin, xPixMax) xRawBounds
                                    (xSourceSeries |> List.exists (fun s -> includeZeroXKind s.Kind))
                                    (fun () -> xSourceSeries |> List.collect positiveXValues)
                        let yScale =
                            if yIsCategory then
                                Scale.linear (Scale.domain graph.YScale) (pixelRangeFor graph.YScale (yPixMin, yPixMax))
                            else
                                buildPanelScale graph.YScale (yPixMin, yPixMax) yRawBounds
                                    (ySourceSeries |> List.exists (fun s -> includeZeroYKind s.Kind))
                                    (fun () -> ySourceSeries |> List.collect positiveYValues)

                        let xAxis, yAxis, axisElements =
                            if hasEdgeAxes then
                                let xAxis = Axis.create Bottom xScale |> applyTemplate graph.XAxis xAxisSpecial
                                let yAxis = Axis.create AxisPosition.Left yScale |> applyTemplate graph.YAxis yAxisSpecial
                                let panelBox = xPixMin, yPixMin, xPixMax - xPixMin, yPixMax - yPixMin
                                xAxis, yAxis, [ xAxis; yAxis ] |> List.collect (Axis.toElementsInPanel panelBox graph.Theme graph.LayoutSpacing)
                            else
                                let xAxisY = panelAxisPosition yScale (yPixMin, yPixMax)
                                let yAxisX = panelAxisPosition xScale (xPixMin, xPixMax)
                                let xAxis = Axis.create (HorizontalAt xAxisY) xScale |> Axis.hideOrigin |> applyTemplate graph.XAxis None
                                let yAxis = Axis.create (VerticalAt yAxisX) yScale |> Axis.hideOrigin |> applyTemplate graph.YAxis None
                                xAxis, yAxis, [ xAxis; yAxis ] |> List.collect (Axis.toElementsOnCanvas size graph.Theme graph.LayoutSpacing)

                        let panelGraph =
                            { graph with
                                Series =
                                    graph.Series |> List.map (fun s ->
                                        // Keep a placeholder so colors match, but nothing that could stack or group.
                                        if inPanel r c s then s
                                        else { s with Visible = false; Kind = Scatter; Points = [] })
                                XScale = xScale
                                YScale = yScale
                                YScaleRight = None
                                XAxis = Some xAxis
                                YAxis = Some yAxis
                                RightAxis = None
                                Legend = None
                                Title = None }

                        let plotArea =
                            {
                                Left = xPixMin
                                Top = yPixMin
                                Width = xPixMax - xPixMin
                                Height = yPixMax - yPixMin
                            }
                        let elements =
                            [
                                layer "graphvg-grid"
                                    ((xAxis |> Axis.toGridElementsWithin (yPixMin, yPixMax) graph.Theme)
                                     @ (yAxis |> Axis.toGridElementsWithin (xPixMin, xPixMax) graph.Theme))
                                layer "graphvg-series" (clippedSeries plotArea panelGraph)
                                layer "graphvg-axes" axisElements
                                panelTitleEls
                            ]
                            |> List.concat
                            |> layer "graphvg-panel"
                        clipPaths plotArea panelGraph, elements
                    elif not panelTitleEls.IsEmpty then
                        [], layer "graphvg-panel" panelTitleEls ]
            |> List.unzip

        let sepStyle =
            Style.createWithPen (graph.Theme.AxisPen |> Pen.withOpacity 0.25)
            |> Style.withFillOpacity 0.0
        let separators =
            [ for c in 1..cols-1 do
                let x = float c * panelW
                yield Line.create (Point.ofFloats (x, 0.0)) (Point.ofFloats (x, graph.Height)) |> Element.createWithStyle sepStyle
              for r in 1..rows-1 do
                let y = float r * panelH
                yield Line.create (Point.ofFloats (0.0, y)) (Point.ofFloats (graph.Width, y)) |> Element.createWithStyle sepStyle ]

        let paddingGraph = { graph with XAxis = None; YAxis = None; RightAxis = None }
        let padding = graphPadding paddingGraph

        [
            [ backgroundElement graph.Theme.Background padding size ]
            graph.Theme.PlotBackground |> Option.map (fun c -> plotBackground c size) |> Option.toList
            layer "graphvg-separators" separators
            List.concat panelElements
            layer "graphvg-legend" (legendElements graph padding)
            graph.Title |> Option.map (fun title -> titleElement title graph.TitleStyle.FontSize graph.TitleStyle.Alignment graph.Theme.AxisPen.Color padding graph.Width) |> Option.toList
        ]
        |> List.concat
        |> toSvgWithClips (List.concat panelClips)
        |> Svg.withViewBox (viewBoxForPadding padding size)

    let private applyAccessibility (graph : Graph) (svg : Svg) =
        let effectiveTitle =
            graph.AccessibleTitle
            |> Option.orElse graph.Title
            |> Option.filter (fun text -> not (System.String.IsNullOrEmpty text))
        let withTitle =
            match effectiveTitle with
            | Some title -> svg |> Svg.withTitle title
            | None -> svg
        match graph.Description |> Option.filter (fun text -> not (System.String.IsNullOrEmpty text)) with
        | Some desc -> withTitle |> Svg.withDescription desc
        | None -> withTitle

    let private buildSvg (graph : Graph) =
        match graph.Layout with
        | SubplotLayout.Single -> buildSingleSvg graph
        | SubplotLayout.Grid(r, c) -> buildGridSvg graph r c
        |> applyAccessibility graph

    // ── Public API ────────────────────────────────────────────────────────────

    /// Checks a graph for configuration warnings and errors before rendering.
    let validate (graph : Graph) : Diagnostic list =
        Validation.validate graph

    /// Returns a raw SVG string.
    let toSvg (graph : Graph) : string =
        buildSvg graph |> Svg.toString |> XmlText.removeInvalidCharacters

    /// Validates the graph first and returns Error if any Error-severity diagnostics are found.
    let toSvgChecked (graph : Graph) : Result<string, Diagnostic list> =
        let errors =
            Validation.validate graph
            |> List.filter (fun diagnostic -> diagnostic.Severity = DiagnosticSeverity.Error)
        if errors.IsEmpty then Ok (toSvg graph)
        else Error errors

    /// Returns a full HTML page with the graph centered and fit to the viewport.
    let toHtml (graph : Graph) : string =
        let svgContent = buildSvg graph |> Svg.toString |> XmlText.removeInvalidCharacters
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100%;height:100%;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

    /// Writes the SVG output to a file, overwriting if it exists.
    let writeSvg (path : string) (graph : Graph) =
        System.IO.File.WriteAllText(path, toSvg graph)

    /// Writes the HTML output to a file, overwriting if it exists.
    let writeHtml (path : string) (graph : Graph) =
        System.IO.File.WriteAllText(path, toHtml graph)

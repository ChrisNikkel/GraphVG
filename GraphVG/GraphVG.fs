namespace GraphVG

open SharpVG
open CommonMath
open Layout

module GraphVG =

    let private tooltipHitTargets (graph : Graph) : Element list =
        let cs = Graph.canvasSizeOf graph
        let isOnCanvas (svgX, svgY) = svgX >= 0.0 && svgX <= cs && svgY >= 0.0 && svgY <= cs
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
                    let circle = Circle.create (Point.ofFloats (svgX, svgY)) (Length.ofFloat (cs * 0.008))
                    let content =
                        circle
                        |> Circle.toTag
                        |> Tag.insertAttribute (Attribute.createXML "pointer-events" "all")
                        |> Tag.addBody ("<title>" + Tag.escapeText text + "</title>")
                        |> TagContent
                    { Element.createWithStyle hitStyle circle with Content = content }))

    /// Pens and title text are sized for the default canvas, so enlarge them with it.
    let private scaleToCanvas (graph : Graph) =
        let factor = Graph.canvasSizeOf graph / canvasSize
        { graph with Theme = Theme.scalePens factor graph.Theme }, graph.TitleStyle.FontSize * factor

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
    let private legendElements (unscaledGraph : Graph) (graph : Graph) (padding : GraphPadding) cs =
        let legendPadding = { padding with Top = padding.Top - (titlePadding unscaledGraph).Top }
        graph.Legend
        |> Option.map (fun legend ->
            Legend.toElements (fun i -> Theme.penForSeries i graph.Theme) graph.Theme.AxisPen graph.Series legend legendPadding cs)
        |> Option.defaultValue []

    let private buildSingleSvg (unscaledGraph : Graph) =
        let cs = Graph.canvasSizeOf unscaledGraph
        let padding = graphPadding unscaledGraph
        let graph, titleFontSize = scaleToCanvas unscaledGraph
        let axes = [ graph.XAxis; graph.YAxis; graph.RightAxis ] |> List.choose id
        let gridElements = axes |> List.collect (Axis.toGridElements graph.Theme)
        let axisElements = axes |> List.collect (Axis.toElementsWithSpacing graph.Theme graph.LayoutSpacing)
        let toSvgCoord = Graph.toScaledSvgCoordinates graph
        let plotArea =
            {
                Left = 0.0
                Top = 0.0
                Width = cs
                Height = cs
            }
        [
            [ backgroundElement graph.Theme.Background padding cs ]
            graph.Theme.PlotBackground |> Option.map (fun c -> plotBackground c cs) |> Option.toList
            gridElements
            clippedSeries plotArea graph
            Annotation.toElements toSvgCoord graph.Theme.AxisPen titleFontSize graph.Annotations
            legendElements unscaledGraph graph padding cs
            Layout.heatmapRampElements graph.Theme.AxisPen graph
            axisElements
            graph.Title |> Option.map (fun title -> titleElement title titleFontSize graph.TitleStyle.Alignment graph.Theme.AxisPen.Color padding cs) |> Option.toList
            tooltipHitTargets graph
        ]
        |> List.concat
        |> toSvgWithClips (clipPaths plotArea graph)
        |> Svg.withViewBox (viewBoxForPadding padding cs)

    let private buildGridSvg (unscaledGraph : Graph) rows cols =
        let cs = Graph.canvasSizeOf unscaledGraph
        let graph, titleFontSize = scaleToCanvas unscaledGraph
        let panelW = cs / float cols
        let panelH = cs / float rows
        let innerPad = min panelW panelH * 0.13

        let inPanel r c (s : Series) =
            match s.Panel with
            | None -> r = 0 && c = 0
            | Some (pr, pc) -> pr = r && pc = c

        let padded (lo, hi) =
            let span = max (hi - lo) 1e-10
            lo - span * 0.1, hi + span * 0.1

        let includeZeroKind kind =
            match kind with
            | Bar | HorizontalBar | StackedBar | NormalizedStackedBar
            | Area | StackedArea | NormalizedStackedArea
            | Lollipop | HorizontalLollipop | Waterfall _ | Histogram _ -> true
            | _ -> false

        let panelClips, panelElements =
            [ for r in 0..rows-1 do
                for c in 0..cols-1 do
                    let panelSeries = graph.Series |> List.filter (inPanel r c)
                    if not panelSeries.IsEmpty then
                        let xPixMin = float c * panelW + innerPad
                        let xPixMax = float c * panelW + panelW - innerPad
                        let yPixMin = float r * panelH + innerPad
                        let yPixMax = float r * panelH + panelH - innerPad

                        let allBounds = panelSeries |> List.map Series.bounds
                        let domMin = allBounds |> List.map (fst >> fst) |> List.reduce min
                        let domMax = allBounds |> List.map (fst >> snd) |> List.reduce max
                        let stackedMin, stackedMax = Graph.stackedRange panelSeries |> Option.defaultValue (infinity, -infinity)
                        let rMin = allBounds |> List.map (snd >> fst) |> List.fold min stackedMin
                        let rMax = allBounds |> List.map (snd >> snd) |> List.fold max stackedMax

                        let xDomain = padded (domMin, domMax)
                        let yDomain =
                            if panelSeries |> List.exists (fun s -> includeZeroKind s.Kind) then
                                let lo = min 0.0 rMin
                                let hi = max 0.0 rMax
                                let span = max (hi - lo) 1e-10
                                lo - span * 0.1, hi + span * 0.1
                            else
                                padded (rMin, rMax)

                        let xScale = Scale.linear xDomain (xPixMin, xPixMax)
                        let yScale = Scale.linear yDomain (yPixMax, yPixMin)

                        let xAxisY = Scale.apply yScale 0.0 |> clamp yPixMin yPixMax
                        let yAxisX = Scale.apply xScale 0.0 |> clamp xPixMin xPixMax
                        let xAxis = Axis.create (HorizontalAt xAxisY) xScale |> Axis.hideOrigin
                        let yAxis = Axis.create (VerticalAt yAxisX) yScale |> Axis.hideOrigin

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
                                CanvasSize = cs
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
                                xAxis |> Axis.toGridElementsWithin (yPixMin, yPixMax) graph.Theme
                                yAxis |> Axis.toGridElementsWithin (xPixMin, xPixMax) graph.Theme
                                clippedSeries plotArea panelGraph
                                [ xAxis; yAxis ] |> List.collect (Axis.toElementsOnCanvas cs graph.Theme graph.LayoutSpacing)
                            ]
                            |> List.concat
                        clipPaths plotArea panelGraph, elements ]
            |> List.unzip

        let sepStyle =
            Style.createWithPen (graph.Theme.AxisPen |> Pen.withOpacity 0.25)
            |> Style.withFillOpacity 0.0
        let separators =
            [ for c in 1..cols-1 do
                let x = float c * panelW
                yield Line.create (Point.ofFloats (x, 0.0)) (Point.ofFloats (x, cs)) |> Element.createWithStyle sepStyle
              for r in 1..rows-1 do
                let y = float r * panelH
                yield Line.create (Point.ofFloats (0.0, y)) (Point.ofFloats (cs, y)) |> Element.createWithStyle sepStyle ]

        let paddingGraph = { unscaledGraph with XAxis = None; YAxis = None; RightAxis = None }
        let padding = graphPadding paddingGraph

        [
            [ backgroundElement graph.Theme.Background padding cs ]
            graph.Theme.PlotBackground |> Option.map (fun c -> plotBackground c cs) |> Option.toList
            separators
            List.concat panelElements
            legendElements unscaledGraph graph padding cs
            graph.Title |> Option.map (fun title -> titleElement title titleFontSize graph.TitleStyle.Alignment graph.Theme.AxisPen.Color padding cs) |> Option.toList
        ]
        |> List.concat
        |> toSvgWithClips (List.concat panelClips)
        |> Svg.withViewBox (viewBoxForPadding padding cs)

    let private buildSvg (graph : Graph) =
        match graph.Layout with
        | SubplotLayout.Single     -> buildSingleSvg graph
        | SubplotLayout.Grid(r, c) -> buildGridSvg graph r c

    // ── Public API ────────────────────────────────────────────────────────────

    /// Returns a raw SVG string.
    let toSvg (graph : Graph) : string =
        buildSvg graph |> Svg.toString |> XmlText.removeInvalidCharacters

    /// Returns a full HTML page with the graph centered and fit to the viewport.
    let toHtml (graph : Graph) : string =
        let svgContent = buildSvg graph |> Svg.toString |> XmlText.removeInvalidCharacters
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100vmin;height:100vmin;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

    /// Writes the SVG output to a file, overwriting if it exists.
    let writeSvg (path : string) (graph : Graph) =
        System.IO.File.WriteAllText(path, toSvg graph)

    /// Writes the HTML output to a file, overwriting if it exists.
    let writeHtml (path : string) (graph : Graph) =
        System.IO.File.WriteAllText(path, toHtml graph)

namespace GraphVG

open System
open SharpVG
open CommonMath

/// A weighted directed flow from a source node to a target node in a Sankey diagram.
type SankeyLink =
    {
        Source : string
        Target : string
        Value : float
    }

/// Standalone Sankey flow diagram laying out a weighted layered DAG with proportional nodes and curved ribbons.
type SankeyChart =
    {
        Links : SankeyLink list
        Theme : Theme
        Title : string option
        AccessibleTitle : string option
        Description : string option
        TitleFontSize : float
        NodeWidth : float
        NodePadding : float
        LinkOpacity : float
    }

/// Builders and renderers for SankeyChart.
module SankeyChart =

    /// Creates a SankeyChart from (source, target, value) triples.
    let create (links : (string * string * float) list) =
        let records =
            links
            |> List.map (fun (src, dst, value) ->
                {
                    Source = if isNull src then "" else src
                    Target = if isNull dst then "" else dst
                    Value = value
                })
        {
            Links = records
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleFontSize = canvasSize * 0.022
            NodeWidth = canvasSize * 0.018
            NodePadding = canvasSize * 0.018
            LinkOpacity = 0.45
        }

    /// Creates a SankeyChart from SankeyLink records.
    let ofLinks (links : SankeyLink list) =
        {
            Links = links
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleFontSize = canvasSize * 0.022
            NodeWidth = canvasSize * 0.018
            NodePadding = canvasSize * 0.018
            LinkOpacity = 0.45
        }

    /// Applies a visual theme.
    let withTheme (theme : Theme) (chart : SankeyChart) = { chart with Theme = theme }

    /// Sets the visible chart title (and SVG accessibility title unless overridden).
    let withTitle (title : string) (chart : SankeyChart) = { chart with Title = Option.ofObj title }

    /// Sets the SVG <title> text for screen readers.
    let withAccessibleTitle (title : string) (chart : SankeyChart) = { chart with AccessibleTitle = Option.ofObj title }

    /// Sets the SVG <desc> text for screen readers.
    let withDescription (description : string) (chart : SankeyChart) = { chart with Description = Option.ofObj description }

    /// Overrides title font size.
    let withTitleFontSize (size : float) (chart : SankeyChart) = { chart with TitleFontSize = size }

    /// Sets node rectangle width in SVG user units.
    let withNodeWidth (width : float) (chart : SankeyChart) =
        let safeWidth = if Double.IsFinite width then clamp 4.0 80.0 width else canvasSize * 0.018
        { chart with NodeWidth = safeWidth }

    /// Sets vertical spacing between nodes in the same layer.
    let withNodePadding (padding : float) (chart : SankeyChart) =
        let safePad = if Double.IsFinite padding then clamp 2.0 80.0 padding else canvasSize * 0.018
        { chart with NodePadding = safePad }

    /// Sets ribbon fill opacity, clamped to [0, 1].
    let withLinkOpacity (opacity : float) (chart : SankeyChart) =
        let safeOpacity = if Double.IsFinite opacity then clamp 0.0 1.0 opacity else 0.45
        { chart with LinkOpacity = safeOpacity }

    let private applyAccessibility (chart : SankeyChart) (svg : Svg) =
        let effectiveTitle =
            chart.AccessibleTitle
            |> Option.orElse chart.Title
            |> Option.filter (fun text -> not (String.IsNullOrEmpty text))
        let withTitle =
            match effectiveTitle with
            | Some title -> svg |> Svg.withTitle title
            | None -> svg
        match chart.Description |> Option.filter (fun text -> not (String.IsNullOrEmpty text)) with
        | Some desc -> withTitle |> Svg.withDescription desc
        | None -> withTitle

    let private layer className elements =
        match elements with
        | [] -> []
        | _ -> [ Group.ofList elements |> Element.createWithClass className ]

    /// Assigns each node to a non-negative topological layer, safely breaking any cycles.
    let private computeLayers (nodes : string list) (links : SankeyLink list) : Map<string, int> =
        let maxLayerBound = max 1 nodes.Length
        let initial = nodes |> List.map (fun n -> n, 0) |> Map.ofList
        // Relax edges up to |V| - 1 times (longest path in DAG; terminates cleanly even on cycles).
        let relaxed =
            let mutable layers = initial
            let mutable changed = true
            let mutable pass = 0
            while changed && pass < maxLayerBound do
                changed <- false
                pass <- pass + 1
                for link in links do
                    let srcLayer = Map.tryFind link.Source layers |> Option.defaultValue 0
                    let dstLayer = Map.tryFind link.Target layers |> Option.defaultValue 0
                    if dstLayer <= srcLayer && srcLayer + 1 < maxLayerBound then
                        layers <- Map.add link.Target (srcLayer + 1) layers
                        changed <- true
            layers
        let maxLayer = relaxed |> Map.values |> Seq.fold max 0
        let hasOutgoing = links |> List.map (fun l -> l.Source) |> Set.ofList
        // Align pure sink nodes to the rightmost column for balanced flow framing.
        relaxed
        |> Map.map (fun node l -> if not (Set.contains node hasOutgoing) then maxLayer else l)

    let private buildSvg (chart : SankeyChart) =
        let cs = canvasSize
        let bgEl =
            Rect.create Point.origin (Area.ofFloats (cs, cs))
            |> Element.createWithStyle (Style.empty |> Style.withFill chart.Theme.Background)

        let validLinks =
            chart.Links
            |> List.choose (fun l ->
                let src = if isNull l.Source then "" else l.Source
                let dst = if isNull l.Target then "" else l.Target
                if Double.IsFinite l.Value && l.Value > 0.0 && src <> dst then
                    Some
                        {
                            Source = src
                            Target = dst
                            Value = l.Value
                        }
                else None)

        if validLinks.IsEmpty then
            Svg.ofList [ bgEl ]
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart
        else
            let nodes =
                validLinks
                |> List.collect (fun l -> [ l.Source; l.Target ])
                |> List.distinct
            let nodeIndexMap = nodes |> List.mapi (fun i n -> n, i) |> Map.ofList
            let layersMap = computeLayers nodes validLinks
            let maxLayer = layersMap |> Map.values |> Seq.fold max 0
            let layerCount = max 1 (maxLayer + 1)

            let inflowOf node = validLinks |> List.sumBy (fun l -> if l.Target = node then l.Value else 0.0)
            let outflowOf node = validLinks |> List.sumBy (fun l -> if l.Source = node then l.Value else 0.0)
            let nodeValueMap =
                nodes
                |> List.map (fun n -> n, max (inflowOf n) (outflowOf n))
                |> Map.ofList

            let nodeWidth = chart.NodeWidth
            let nodePadding = chart.NodePadding
            let labelFontSize = cs * 0.012
            let labelGap = cs * 0.008
            let topMargin = if chart.Title.IsSome then cs * 0.085 else cs * 0.04
            let bottomMargin = cs * 0.04
            let plotHeight = cs - topMargin - bottomMargin

            // Estimate side margins so leftmost/rightmost labels stay cleanly inside the canvas
            let leftNodes = nodes |> List.filter (fun n -> layersMap.[n] = 0)
            let rightNodes = nodes |> List.filter (fun n -> layersMap.[n] = maxLayer)
            let labelText node = sprintf "%s (%s)" node (formatNumber (sprintf "%.4g") nodeValueMap.[node])
            let sideMarginFor (ns : string list) =
                let widest = ns |> List.map (labelText >> estimatedTextWidth labelFontSize) |> List.fold max 0.0
                clamp (cs * 0.04) (cs * 0.20) (widest + labelGap + cs * 0.02)
            let leftMargin = cs * 0.04
            let rightMargin = sideMarginFor rightNodes
            let plotWidth = max 100.0 (cs - leftMargin - rightMargin - nodeWidth)
            let layerX l =
                if layerCount = 1 then leftMargin + plotWidth / 2.0
                else leftMargin + float l / float (layerCount - 1) * plotWidth

            // Group nodes by layer and run barycenter relaxation to reduce crossings
            let nodesByLayer =
                Array.init layerCount (fun l -> nodes |> List.filter (fun n -> layersMap.[n] = l))

            let incomingByNode =
                validLinks |> List.groupBy (fun l -> l.Target) |> Map.ofList
            let outgoingByNode =
                validLinks |> List.groupBy (fun l -> l.Source) |> Map.ofList

            let orderIndex () =
                [ for l in 0 .. layerCount - 1 do
                    for idx, n in nodesByLayer.[l] |> List.indexed -> n, float idx ]
                |> Map.ofList

            for _ in 1 .. 6 do
                let pos = orderIndex ()
                for l in 1 .. layerCount - 1 do
                    nodesByLayer.[l] <-
                        nodesByLayer.[l]
                        |> List.sortBy (fun n ->
                            match Map.tryFind n incomingByNode with
                            | Some ls when not ls.IsEmpty ->
                                let wSum = ls |> List.sumBy (fun lk -> lk.Value)
                                if wSum > 0.0 then (ls |> List.sumBy (fun lk -> lk.Value * (Map.tryFind lk.Source pos |> Option.defaultValue 0.0))) / wSum
                                else Map.tryFind n pos |> Option.defaultValue 0.0
                            | _ -> Map.tryFind n pos |> Option.defaultValue 0.0)
                let posBack = orderIndex ()
                for l in layerCount - 2 .. -1 .. 0 do
                    nodesByLayer.[l] <-
                        nodesByLayer.[l]
                        |> List.sortBy (fun n ->
                            match Map.tryFind n outgoingByNode with
                            | Some ls when not ls.IsEmpty ->
                                let wSum = ls |> List.sumBy (fun lk -> lk.Value)
                                if wSum > 0.0 then (ls |> List.sumBy (fun lk -> lk.Value * (Map.tryFind lk.Target posBack |> Option.defaultValue 0.0))) / wSum
                                else Map.tryFind n posBack |> Option.defaultValue 0.0
                            | _ -> Map.tryFind n posBack |> Option.defaultValue 0.0)

            // Uniform pixels-per-unit scale across all layers
            let pixelsPerUnit =
                [ for l in 0 .. layerCount - 1 ->
                    let layerNodes = nodesByLayer.[l]
                    let totalVal = layerNodes |> List.sumBy (fun n -> nodeValueMap.[n])
                    let totalPad = float (max 0 (layerNodes.Length - 1)) * nodePadding
                    let available = max 20.0 (plotHeight - totalPad)
                    if totalVal > 0.0 then available / totalVal else infinity ]
                |> List.fold min infinity
                |> fun s -> if Double.IsFinite s && s > 0.0 then s else 1.0

            // Compute exact (x, yTop, height) for every node
            let nodeRects =
                [ for l in 0 .. layerCount - 1 do
                    let layerNodes = nodesByLayer.[l]
                    let heights = layerNodes |> List.map (fun n -> max 2.0 (nodeValueMap.[n] * pixelsPerUnit))
                    let totalH = List.sum heights + float (max 0 (layerNodes.Length - 1)) * nodePadding
                    let startY = topMargin + max 0.0 ((plotHeight - totalH) / 2.0)
                    let x = layerX l
                    let placed, _ =
                        List.zip layerNodes heights
                        |> List.mapFold (fun cursor (n, h) -> (n, (x, cursor, h)), cursor + h + nodePadding) startY
                    yield! placed ]
                |> Map.ofList

            let nodeCenterY n =
                let _, y, h = nodeRects.[n]
                y + h / 2.0

            // Precompute sorted link slot offsets on each source/target face
            let sourceSlots =
                outgoingByNode
                |> Map.map (fun src ls ->
                    let _, yTop, _ = nodeRects.[src]
                    let sorted = ls |> List.sortBy (fun lk -> nodeCenterY lk.Target)
                    sorted
                    |> List.mapFold (fun cursor lk ->
                        let thick = max 1.0 (lk.Value * pixelsPerUnit)
                        (lk, (cursor, cursor + thick)), cursor + thick) yTop
                    |> fst)

            let targetSlots =
                incomingByNode
                |> Map.map (fun dst ls ->
                    let _, yTop, _ = nodeRects.[dst]
                    let sorted = ls |> List.sortBy (fun lk -> nodeCenterY lk.Source)
                    sorted
                    |> List.mapFold (fun cursor lk ->
                        let thick = max 1.0 (lk.Value * pixelsPerUnit)
                        (lk, (cursor, cursor + thick)), cursor + thick) yTop
                    |> fst)

            let findSlot slotsMap node link =
                match Map.tryFind node slotsMap with
                | Some entries ->
                    entries
                    |> List.tryFind (fun (lk, _) -> lk = link)
                    |> Option.map snd
                    |> Option.defaultValue (0.0, 0.0)
                | None -> 0.0, 0.0

            let colorForNode node =
                let idx = Map.tryFind node nodeIndexMap |> Option.defaultValue 0
                (Theme.penForSeries idx chart.Theme).Color

            let ribbonEls =
                validLinks
                |> List.map (fun lk ->
                    let xSrc, _, _ = nodeRects.[lk.Source]
                    let xDst, _, _ = nodeRects.[lk.Target]
                    let y0t, y0b = findSlot sourceSlots lk.Source lk
                    let y1t, y1b = findSlot targetSlots lk.Target lk
                    let x0 = xSrc + nodeWidth
                    let x1 = xDst
                    let midX = (x0 + x1) / 2.0
                    let fillStyle =
                        Style.empty
                        |> Style.withFill (colorForNode lk.Source)
                        |> Style.withFillOpacity chart.LinkOpacity
                    Path.empty
                    |> Path.addMoveTo Absolute (Point.ofFloats (x0, y0t))
                    |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats (midX, y0t)) (Point.ofFloats (midX, y1t)) (Point.ofFloats (x1, y1t))
                    |> Path.addLineTo Absolute (Point.ofFloats (x1, y1b))
                    |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats (midX, y1b)) (Point.ofFloats (midX, y0b)) (Point.ofFloats (x0, y0b))
                    |> Path.addClosePath
                    |> Element.createWithStyle fillStyle)

            let axisPen = chart.Theme.AxisPen
            let textStyle = Style.empty |> Style.withFillPen axisPen

            let nodeEls =
                nodes
                |> List.map (fun n ->
                    let x, y, h = nodeRects.[n]
                    let style =
                        Style.empty
                        |> Style.withFill (colorForNode n)
                        |> Style.withStroke chart.Theme.Background
                        |> Style.withStrokeWidth (Length.ofFloat 1.0)
                    Rect.create (Point.ofFloats (x, y)) (Area.ofFloats (nodeWidth, h))
                    |> Element.createWithStyle style)

            let labelEls =
                nodes
                |> List.map (fun n ->
                    let x, y, h = nodeRects.[n]
                    let l = layersMap.[n]
                    let text = labelText n
                    let labelX, anchor =
                        if l = maxLayer && maxLayer > 0 then x + nodeWidth + labelGap, Start
                        elif x + nodeWidth + labelGap + estimatedTextWidth labelFontSize text <= cs - cs * 0.02 then
                            x + nodeWidth + labelGap, Start
                        else x - labelGap, End
                    Text.create (Point.ofFloats (labelX, y + h / 2.0)) text
                    |> Text.withFontSize labelFontSize
                    |> Text.withAnchor anchor
                    |> Text.withBaseline CentralBaseline
                    |> Element.createWithStyle textStyle)

            let titleEls =
                chart.Title
                |> Option.map (fun t ->
                    Text.create (Point.ofFloats (cs / 2.0, cs * 0.025)) t
                    |> Text.withFontSize chart.TitleFontSize
                    |> Text.withAnchor Middle
                    |> Text.withBaseline HangingBaseline
                    |> Element.createWithStyle textStyle)
                |> Option.toList

            [
                [ bgEl ]
                layer "graphvg-series" ribbonEls
                layer "graphvg-nodes" nodeEls
                layer "graphvg-labels" labelEls
                titleEls
            ]
            |> List.concat
            |> Svg.ofList
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart

    /// Renders the SankeyChart to an SVG string.
    let toSvg (chart : SankeyChart) =
        buildSvg chart |> Svg.toString |> XmlText.removeInvalidCharacters

    /// Renders the SankeyChart to a standalone HTML page.
    let toHtml (chart : SankeyChart) =
        let svgContent = toSvg chart
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100%;height:100%;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

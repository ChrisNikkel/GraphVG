namespace GraphVG

open System
open SharpVG
open CommonMath

/// Layout algorithm for a network (node-link) diagram.
type NetworkLayout =
    | ForceDirected
    | Circular

/// A vertex in a network diagram.
type NetworkNode =
    {
        Id : string
        Label : string
        Group : string option
        Weight : float
    }

/// An undirected or directed edge connecting two nodes in a network diagram.
type NetworkEdge =
    {
        Source : string
        Target : string
        Weight : float
    }

/// Standalone node-link network diagram with deterministic force-directed and circular layouts.
type NetworkChart =
    {
        Nodes : NetworkNode list
        Edges : NetworkEdge list
        Layout : NetworkLayout
        Theme : Theme
        Title : string option
        AccessibleTitle : string option
        Description : string option
        TitleFontSize : float
        NodeRadius : float
        ShowLabels : bool
    }

/// Builders and renderers for NetworkChart.
module NetworkChart =

    let private maximumForceNodes = 250

    /// Creates a NetworkChart from explicit nodes and edges.
    let create (nodes : NetworkNode list) (edges : NetworkEdge list) =
        {
            Nodes = nodes
            Edges = edges
            Layout = ForceDirected
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleFontSize = canvasSize * 0.022
            NodeRadius = canvasSize * 0.011
            ShowLabels = true
        }

    /// Creates a NetworkChart directly from (source, target) pairs, inferring nodes automatically.
    let ofEdges (edges : (string * string) list) =
        let clean =
            edges
            |> List.choose (fun (s, t) ->
                if isNull s || isNull t || s = t then None else Some (s, t))
        let nodes =
            clean
            |> List.collect (fun (s, t) -> [ s; t ])
            |> List.distinct
            |> List.map (fun id ->
                {
                    Id = id
                    Label = id
                    Group = None
                    Weight = 1.0
                })
        let edgeRecords =
            clean
            |> List.map (fun (s, t) ->
                {
                    Source = s
                    Target = t
                    Weight = 1.0
                })
        create nodes edgeRecords

    /// Sets the network layout algorithm (ForceDirected or Circular).
    let withLayout (layout : NetworkLayout) (chart : NetworkChart) = { chart with Layout = layout }

    /// Applies a visual theme.
    let withTheme (theme : Theme) (chart : NetworkChart) = { chart with Theme = theme }

    /// Sets the visible chart title (and SVG accessibility title unless overridden).
    let withTitle (title : string) (chart : NetworkChart) = { chart with Title = Option.ofObj title }

    /// Sets the SVG <title> text for screen readers.
    let withAccessibleTitle (title : string) (chart : NetworkChart) = { chart with AccessibleTitle = Option.ofObj title }

    /// Sets the SVG <desc> text for screen readers.
    let withDescription (description : string) (chart : NetworkChart) = { chart with Description = Option.ofObj description }

    /// Overrides title font size.
    let withTitleFontSize (size : float) (chart : NetworkChart) = { chart with TitleFontSize = size }

    /// Sets base node circle radius in SVG user units.
    let withNodeRadius (radius : float) (chart : NetworkChart) =
        let safeR = if Double.IsFinite radius then clamp 3.0 35.0 radius else canvasSize * 0.011
        { chart with NodeRadius = safeR }

    /// Controls whether node labels are rendered.
    let withShowLabels (show : bool) (chart : NetworkChart) = { chart with ShowLabels = show }

    let private applyAccessibility (chart : NetworkChart) (svg : Svg) =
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

    /// Deterministic Fruchterman–Reingold force-directed node positioning.
    let private computePositions (layout : NetworkLayout) (nodeCount : int) (edgeIndices : (int * int * float) list) (topMargin : float) =
        let cs = canvasSize
        let cx = cs / 2.0
        let cy = topMargin + (cs - topMargin - cs * 0.06) / 2.0
        let baseRadius = min (cs * 0.36) ((cs - topMargin - cs * 0.14) / 2.0)

        if nodeCount = 0 then [||]
        elif nodeCount = 1 then [| cx, cy |]
        else
            let xs = Array.init nodeCount (fun i ->
                let angle = -Math.PI / 2.0 + 2.0 * Math.PI * float i / float nodeCount
                cx + baseRadius * Math.Cos angle)
            let ys = Array.init nodeCount (fun i ->
                let angle = -Math.PI / 2.0 + 2.0 * Math.PI * float i / float nodeCount
                cy + baseRadius * Math.Sin angle)

            match layout with
            | Circular -> Array.zip xs ys
            | ForceDirected when nodeCount > maximumForceNodes -> Array.zip xs ys
            | ForceDirected ->
                let area = (baseRadius * 2.0) * (baseRadius * 2.0)
                let k = sqrt (area / float nodeCount) * 0.85
                let iterations = 120
                let dispX = Array.zeroCreate<float> nodeCount
                let dispY = Array.zeroCreate<float> nodeCount

                for iter in 0 .. iterations - 1 do
                    Array.fill dispX 0 nodeCount 0.0
                    Array.fill dispY 0 nodeCount 0.0
                    let temp = baseRadius * 0.25 * (1.0 - float iter / float iterations)

                    // Pairwise repulsion
                    for i in 0 .. nodeCount - 2 do
                        for j in i + 1 .. nodeCount - 1 do
                            let dx = xs.[i] - xs.[j]
                            let dy = ys.[i] - ys.[j]
                            let dist = max 0.5 (sqrt (dx * dx + dy * dy))
                            let force = (k * k) / dist
                            let fx = dx / dist * force
                            let fy = dy / dist * force
                            dispX.[i] <- dispX.[i] + fx
                            dispY.[i] <- dispY.[i] + fy
                            dispX.[j] <- dispX.[j] - fx
                            dispY.[j] <- dispY.[j] - fy

                    // Spring attraction along edges
                    for (u, v, weight) in edgeIndices do
                        let dx = xs.[u] - xs.[v]
                        let dy = ys.[u] - ys.[v]
                        let dist = max 0.5 (sqrt (dx * dx + dy * dy))
                        let strength = clamp 0.5 3.0 weight
                        let force = (dist * dist) / k * strength
                        let fx = dx / dist * force
                        let fy = dy / dist * force
                        dispX.[u] <- dispX.[u] - fx
                        dispY.[u] <- dispY.[u] - fy
                        dispX.[v] <- dispX.[v] + fx
                        dispY.[v] <- dispY.[v] + fy

                    // Gentle gravity toward center keeps disconnected components framed
                    for i in 0 .. nodeCount - 1 do
                        dispX.[i] <- dispX.[i] + (cx - xs.[i]) * 0.08
                        dispY.[i] <- dispY.[i] + (cy - ys.[i]) * 0.08
                        let mag = sqrt (dispX.[i] * dispX.[i] + dispY.[i] * dispY.[i])
                        if mag > epsilon then
                            let step = min mag temp
                            xs.[i] <- xs.[i] + dispX.[i] / mag * step
                            ys.[i] <- ys.[i] + dispY.[i] / mag * step

                // Fit resulting bounding box neatly inside the canvas
                let minX, maxX = Array.min xs, Array.max xs
                let minY, maxY = Array.min ys, Array.max ys
                let spanX = max (maxX - minX) 1.0
                let spanY = max (maxY - minY) 1.0
                let padX = cs * 0.11
                let padBottom = cs * 0.10
                let availW = cs - 2.0 * padX
                let availH = cs - topMargin - padBottom
                let scale = min (availW / spanX) (availH / spanY)
                let midX = (minX + maxX) / 2.0
                let midY = (minY + maxY) / 2.0
                let targetY = topMargin + availH / 2.0
                Array.init nodeCount (fun i ->
                    cx + (xs.[i] - midX) * scale,
                    targetY + (ys.[i] - midY) * scale)

    let private buildSvg (chart : NetworkChart) =
        let cs = canvasSize
        let bgEl =
            Rect.create Point.origin (Area.ofFloats (cs, cs))
            |> Element.createWithStyle (Style.empty |> Style.withFill chart.Theme.Background)

        let normalizedNodes =
            chart.Nodes
            |> List.map (fun n ->
                let id = if isNull n.Id then "" else n.Id
                let label = if isNull n.Label then id else n.Label
                let weight = if Double.IsFinite n.Weight && n.Weight > 0.0 then n.Weight else 1.0
                {
                    Id = id
                    Label = label
                    Group = n.Group |> Option.filter (fun g -> not (String.IsNullOrEmpty g))
                    Weight = weight
                })
            |> List.distinctBy (fun n -> n.Id)

        if normalizedNodes.IsEmpty then
            Svg.ofList [ bgEl ]
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart
        else
            let indexById = normalizedNodes |> List.mapi (fun i n -> n.Id, i) |> Map.ofList
            let validEdges =
                chart.Edges
                |> List.choose (fun e ->
                    let s = if isNull e.Source then "" else e.Source
                    let t = if isNull e.Target then "" else e.Target
                    match Map.tryFind s indexById, Map.tryFind t indexById with
                    | Some si, Some ti when si <> ti ->
                        let w = if Double.IsFinite e.Weight && e.Weight > 0.0 then e.Weight else 1.0
                        Some (si, ti, w)
                    | _ -> None)

            let topMargin = if chart.Title.IsSome then cs * 0.11 else cs * 0.07
            let positions = computePositions chart.Layout normalizedNodes.Length validEdges topMargin
            let groups = normalizedNodes |> List.choose (fun n -> n.Group) |> List.distinct
            let groupColorIdx g = groups |> List.tryFindIndex ((=) g) |> Option.defaultValue 0

            let maxWeight = normalizedNodes |> List.map (fun n -> n.Weight) |> List.fold max 1.0
            let maxEdgeWeight = validEdges |> List.map (fun (_, _, w) -> w) |> List.fold max 1.0
            let axisPen = chart.Theme.AxisPen

            let edgeEls =
                validEdges
                |> List.map (fun (u, v, w) ->
                    let x0, y0 = positions.[u]
                    let x1, y1 = positions.[v]
                    let strokeW = 1.0 + 2.5 * (w / maxEdgeWeight)
                    let pen = axisPen |> Pen.withOpacity 0.35 |> Pen.withWidth (Length.ofFloat strokeW)
                    let style = Style.createWithPen pen |> Style.withFillOpacity 0.0
                    match chart.Layout with
                    | Circular ->
                        let cx, cy = cs / 2.0, topMargin + (cs - topMargin - cs * 0.06) / 2.0
                        let ctrlX = (x0 + x1 + cx) / 3.0
                        let ctrlY = (y0 + y1 + cy) / 3.0
                        Path.empty
                        |> Path.addMoveTo Absolute (Point.ofFloats (x0, y0))
                        |> Path.addQuadraticBezierCurveTo Absolute (Point.ofFloats (ctrlX, ctrlY)) (Point.ofFloats (x1, y1))
                        |> Element.createWithStyle style
                    | ForceDirected ->
                        Line.create (Point.ofFloats (x0, y0)) (Point.ofFloats (x1, y1))
                        |> Element.createWithStyle style)

            let nodeRadii =
                normalizedNodes
                |> List.map (fun n -> chart.NodeRadius * (0.75 + 0.5 * sqrt (n.Weight / maxWeight)))
                |> Array.ofList

            let nodeEls =
                normalizedNodes
                |> List.mapi (fun i n ->
                    let x, y = positions.[i]
                    let colorIdx =
                        match n.Group with
                        | Some g -> groupColorIdx g
                        | None -> i
                    let color = (Theme.penForSeries colorIdx chart.Theme).Color
                    let style =
                        Style.empty
                        |> Style.withFill color
                        |> Style.withStroke chart.Theme.Background
                        |> Style.withStrokeWidth (Length.ofFloat 1.5)
                    Circle.create (Point.ofFloats (x, y)) (Length.ofFloat nodeRadii.[i])
                    |> Element.createWithStyle style)

            let textStyle = Style.empty |> Style.withFillPen axisPen
            let labelFontSize = cs * 0.011

            let labelEls =
                if not chart.ShowLabels then []
                else
                    let neighborDirs =
                        Array.init normalizedNodes.Length (fun i ->
                            let x, y = positions.[i]
                            let mutable sx, sy = 0.0, 0.0
                            for (u, v, _) in validEdges do
                                let other = if u = i then Some v elif v = i then Some u else None
                                match other with
                                | Some j ->
                                    let ox, oy = positions.[j]
                                    let dx, dy = ox - x, oy - y
                                    let d = sqrt (dx * dx + dy * dy)
                                    if d > epsilon then
                                        sx <- sx + dx / d
                                        sy <- sy + dy / d
                                | None -> ()
                            sx, sy)
                    normalizedNodes
                    |> List.mapi (fun i n ->
                        let x, y = positions.[i]
                        let r = nodeRadii.[i]
                        let lx, ly, anchor, baseline =
                            match chart.Layout with
                            | Circular ->
                                let cx, cy = cs / 2.0, topMargin + (cs - topMargin - cs * 0.06) / 2.0
                                let dx, dy = x - cx, y - cy
                                let dist = max epsilon (sqrt (dx * dx + dy * dy))
                                let nx, ny = dx / dist, dy / dist
                                let anchor = if abs nx < 0.2 then Middle elif nx > 0.0 then Start else End
                                x + nx * (r + cs * 0.010), y + ny * (r + cs * 0.010), anchor, CentralBaseline
                            | ForceDirected ->
                                let sx, sy = neighborDirs.[i]
                                let mag = sqrt (sx * sx + sy * sy)
                                let nx, ny =
                                    if mag > 0.15 then -sx / mag, -sy / mag
                                    else 0.0, -1.0
                                let gap = r + cs * 0.010
                                let anchor = if abs nx < 0.35 then Middle elif nx > 0.0 then Start else End
                                let baseline =
                                    if ny < -0.45 then AlphabeticBaseline
                                    elif ny > 0.45 then HangingBaseline
                                    else CentralBaseline
                                x + nx * gap, y + ny * gap, anchor, baseline
                        Text.create (Point.ofFloats (lx, ly)) n.Label
                        |> Text.withFontSize labelFontSize
                        |> Text.withAnchor anchor
                        |> Text.withBaseline baseline
                        |> Element.createWithStyle textStyle)

            let legendEls =
                if groups.IsEmpty then []
                else
                    let legFontSize = cs * 0.012
                    let swatchSz = cs * 0.012
                    let entryGap = cs * 0.007
                    let entryH = swatchSz + entryGap
                    let startX = cs * 0.025
                    let startY = cs - float groups.Length * entryH - cs * 0.025
                    groups
                    |> List.mapi (fun idx g ->
                        let pen = Theme.penForSeries idx chart.Theme
                        let sy = startY + float idx * entryH
                        let swatchEl =
                            Rect.create (Point.ofFloats (startX, sy)) (Area.ofFloats (swatchSz, swatchSz))
                            |> Element.createWithStyle (Style.empty |> Style.withFillPen pen)
                        let labelEl =
                            Text.create (Point.ofFloats (startX + swatchSz + entryGap, sy + swatchSz / 2.0)) g
                            |> Text.withFontSize legFontSize
                            |> Text.withBaseline CentralBaseline
                            |> Element.createWithStyle textStyle
                        [ swatchEl; labelEl ])
                    |> List.concat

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
                layer "graphvg-edges" edgeEls
                layer "graphvg-nodes" nodeEls
                layer "graphvg-labels" labelEls
                layer "graphvg-legend" legendEls
                titleEls
            ]
            |> List.concat
            |> Svg.ofList
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart

    /// Renders the NetworkChart to an SVG string.
    let toSvg (chart : NetworkChart) =
        buildSvg chart |> Svg.toString |> XmlText.removeInvalidCharacters

    /// Renders the NetworkChart to a standalone HTML page.
    let toHtml (chart : NetworkChart) =
        let svgContent = toSvg chart
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100%;height:100%;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

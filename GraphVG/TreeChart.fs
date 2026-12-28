namespace GraphVG

open System
open SharpVG
open CommonMath

/// Layout orientation for a hierarchical tree diagram.
type TreeOrientation =
    | TopDown
    | LeftRight
    | Radial

/// A single node in a hierarchical tree diagram.
type TreeNode =
    {
        Id : string
        Label : string
        Parent : string option
    }

/// Standalone hierarchical tree diagram supporting TopDown, LeftRight, and Radial layouts.
type TreeChart =
    {
        Nodes : TreeNode list
        Orientation : TreeOrientation
        Theme : Theme
        Title : string option
        AccessibleTitle : string option
        Description : string option
        TitleFontSize : float
        NodeRadius : float
    }

/// Builders and renderers for TreeChart.
module TreeChart =

    let private maximumDepth = 64

    /// Creates a TreeChart from TreeNode records.
    let create (nodes : TreeNode list) =
        {
            Nodes = nodes
            Orientation = TopDown
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleFontSize = canvasSize * 0.022
            NodeRadius = canvasSize * 0.008
        }

    /// Creates a TreeChart from (parent, child) edge pairs; roots are inferred automatically.
    let ofEdges (edges : (string * string) list) =
        let clean =
            edges
            |> List.choose (fun (p, c) ->
                if isNull p || isNull c || p = c then None else Some (p, c))
        let childrenSet = clean |> List.map snd |> Set.ofList
        let roots =
            clean
            |> List.map fst
            |> List.distinct
            |> List.filter (fun id -> not (Set.contains id childrenSet))
            |> List.map (fun id ->
                {
                    Id = id
                    Label = id
                    Parent = None
                })
        let childNodes =
            clean
            |> List.distinctBy snd
            |> List.map (fun (p, c) ->
                {
                    Id = c
                    Label = c
                    Parent = Some p
                })
        create (roots @ childNodes)

    /// Sets the tree layout orientation (TopDown, LeftRight, or Radial).
    let withOrientation (orientation : TreeOrientation) (chart : TreeChart) = { chart with Orientation = orientation }

    /// Applies a visual theme.
    let withTheme (theme : Theme) (chart : TreeChart) = { chart with Theme = theme }

    /// Sets the visible chart title (and SVG accessibility title unless overridden).
    let withTitle (title : string) (chart : TreeChart) = { chart with Title = Option.ofObj title }

    /// Sets the SVG <title> text for screen readers.
    let withAccessibleTitle (title : string) (chart : TreeChart) = { chart with AccessibleTitle = Option.ofObj title }

    /// Sets the SVG <desc> text for screen readers.
    let withDescription (description : string) (chart : TreeChart) = { chart with Description = Option.ofObj description }

    /// Overrides title font size.
    let withTitleFontSize (size : float) (chart : TreeChart) = { chart with TitleFontSize = size }

    /// Sets node circle radius in SVG user units.
    let withNodeRadius (radius : float) (chart : TreeChart) =
        let safeR = if Double.IsFinite radius then clamp 2.0 30.0 radius else canvasSize * 0.008
        { chart with NodeRadius = safeR }

    let private applyAccessibility (chart : TreeChart) (svg : Svg) =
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

    type private PlacedNode =
        {
            Node : TreeNode
            Depth : int
            Slot : float
            RootIndex : int
        }

    let private buildSvg (chart : TreeChart) =
        let cs = canvasSize
        let bgEl =
            Rect.create Point.origin (Area.ofFloats (cs, cs))
            |> Element.createWithStyle (Style.empty |> Style.withFill chart.Theme.Background)

        let normalized =
            chart.Nodes
            |> List.map (fun n ->
                let id = if isNull n.Id then "" else n.Id
                let label = if isNull n.Label then id else n.Label
                {
                    Id = id
                    Label = label
                    Parent = n.Parent |> Option.map (fun p -> if isNull p then "" else p)
                })
            |> List.rev
            |> List.distinctBy (fun n -> n.Id)
            |> List.rev

        let nodeMap = normalized |> List.map (fun n -> n.Id, n) |> Map.ofList
        let childrenMap =
            normalized
            |> List.choose (fun n -> n.Parent |> Option.map (fun p -> p, n.Id))
            |> List.groupBy fst
            |> List.map (fun (p, pairs) -> p, pairs |> List.map snd)
            |> Map.ofList
        let childrenOf id = Map.tryFind id childrenMap |> Option.defaultValue []
        let roots =
            normalized
            |> List.filter (fun n ->
                match n.Parent with
                | None -> true
                | Some p -> not (Map.containsKey p nodeMap))

        if roots.IsEmpty then
            Svg.ofList [ bgEl ]
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart
        else
            // Cycle-safe, depth-bounded tidy leaf-centered layout
            let mutable nextLeafSlot = 0.0
            let placed = ResizeArray<PlacedNode>()
            let treeEdges = ResizeArray<string * string>()

            let rec layout visited depth rootIdx id =
                if Set.contains id visited || depth >= maximumDepth then None
                else
                    match Map.tryFind id nodeMap with
                    | None -> None
                    | Some node ->
                        let nextVisited = Set.add id visited
                        let validChildren =
                            childrenOf id
                            |> List.filter (fun c -> not (Set.contains c nextVisited) && Map.containsKey c nodeMap)
                        let childSlots =
                            if depth + 1 >= maximumDepth then []
                            else
                                validChildren
                                |> List.choose (fun c ->
                                    match layout nextVisited (depth + 1) rootIdx c with
                                    | Some slot ->
                                        treeEdges.Add(id, c)
                                        Some slot
                                    | None -> None)
                        let slot =
                            match childSlots with
                            | [] ->
                                let leaf = nextLeafSlot
                                nextLeafSlot <- nextLeafSlot + 1.0
                                leaf
                            | slots -> (List.head slots + List.last slots) / 2.0
                        placed.Add(
                            {
                                Node = node
                                Depth = depth
                                Slot = slot
                                RootIndex = rootIdx
                            })
                        Some slot

            roots |> List.iteri (fun idx root -> layout Set.empty 0 idx root.Id |> ignore)

            let placedList = placed |> Seq.toList
            let maxDepth = placedList |> List.map (fun p -> p.Depth) |> List.fold max 0
            let maxSlot = max 1.0 (nextLeafSlot - 1.0)
            let labelFontSize = cs * 0.012
            let nodeRadius = chart.NodeRadius

            let toXY (p : PlacedNode) =
                match chart.Orientation with
                | TopDown ->
                    let padX = cs * 0.09
                    let padTop = if chart.Title.IsSome then cs * 0.11 else cs * 0.07
                    let padBottom = cs * 0.09
                    let x =
                        if nextLeafSlot <= 1.0 then cs / 2.0
                        else padX + p.Slot / maxSlot * (cs - 2.0 * padX)
                    let y =
                        if maxDepth = 0 then cs / 2.0
                        else padTop + float p.Depth / float maxDepth * (cs - padTop - padBottom)
                    x, y
                | LeftRight ->
                    let padLeft = cs * 0.11
                    let padRight = cs * 0.16
                    let padTop = if chart.Title.IsSome then cs * 0.09 else cs * 0.05
                    let padBottom = cs * 0.05
                    let x =
                        if maxDepth = 0 then cs / 2.0
                        else padLeft + float p.Depth / float maxDepth * (cs - padLeft - padRight)
                    let y =
                        if nextLeafSlot <= 1.0 then cs / 2.0
                        else padTop + p.Slot / maxSlot * (cs - padTop - padBottom)
                    x, y
                | Radial ->
                    let cx, cy = cs / 2.0, cs * 0.52
                    let maxR = cs * 0.34
                    if maxDepth = 0 || p.Depth = 0 then cx, cy
                    else
                        let r = float p.Depth / float maxDepth * maxR
                        let angle = -Math.PI / 2.0 + 2.0 * Math.PI * (p.Slot / max 1.0 nextLeafSlot)
                        cx + r * Math.Cos angle, cy + r * Math.Sin angle

            let coordsById = placedList |> List.map (fun p -> p.Node.Id, toXY p) |> Map.ofList
            let placedById = placedList |> List.map (fun p -> p.Node.Id, p) |> Map.ofList
            let hasChildren = treeEdges |> Seq.map fst |> Set.ofSeq

            let edgePen = chart.Theme.AxisPen |> Pen.withOpacity 0.45 |> Pen.withWidth (Length.ofFloat 1.5)
            let edgeStyle = Style.createWithPen edgePen |> Style.withFillOpacity 0.0

            let edgeEls =
                treeEdges
                |> Seq.toList
                |> List.map (fun (srcId, dstId) ->
                    let x0, y0 = coordsById.[srcId]
                    let x1, y1 = coordsById.[dstId]
                    let path =
                        match chart.Orientation with
                        | TopDown ->
                            let midY = (y0 + y1) / 2.0
                            Path.empty
                            |> Path.addMoveTo Absolute (Point.ofFloats (x0, y0))
                            |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats (x0, midY)) (Point.ofFloats (x1, midY)) (Point.ofFloats (x1, y1))
                        | LeftRight ->
                            let midX = (x0 + x1) / 2.0
                            Path.empty
                            |> Path.addMoveTo Absolute (Point.ofFloats (x0, y0))
                            |> Path.addCubicBezierCurveTo Absolute (Point.ofFloats (midX, y0)) (Point.ofFloats (midX, y1)) (Point.ofFloats (x1, y1))
                        | Radial ->
                            let cx, cy = cs / 2.0, cs * 0.52
                            let mx, my = (x0 + x1) / 2.0, (y0 + y1) / 2.0
                            let ctrlX, ctrlY = (mx + cx) / 2.0, (my + cy) / 2.0
                            Path.empty
                            |> Path.addMoveTo Absolute (Point.ofFloats (x0, y0))
                            |> Path.addQuadraticBezierCurveTo Absolute (Point.ofFloats (ctrlX, ctrlY)) (Point.ofFloats (x1, y1))
                    path |> Element.createWithStyle edgeStyle)

            let nodeEls =
                placedList
                |> List.map (fun p ->
                    let x, y = coordsById.[p.Node.Id]
                    let color = (Theme.penForSeries p.Depth chart.Theme).Color
                    let style =
                        Style.empty
                        |> Style.withFill color
                        |> Style.withStroke chart.Theme.Background
                        |> Style.withStrokeWidth (Length.ofFloat 1.5)
                    Circle.create (Point.ofFloats (x, y)) (Length.ofFloat nodeRadius)
                    |> Element.createWithStyle style)

            let axisPen = chart.Theme.AxisPen
            let textStyle = Style.empty |> Style.withFillPen axisPen
            let labelGap = nodeRadius + cs * 0.008

            let labelEls =
                placedList
                |> List.map (fun p ->
                    let x, y = coordsById.[p.Node.Id]
                    let isLeaf = not (Set.contains p.Node.Id hasChildren)
                    let lx, ly, anchor, baseline =
                        match chart.Orientation with
                        | TopDown ->
                            if isLeaf then x, y + labelGap, Middle, HangingBaseline
                            elif p.Depth = 0 then x, y - labelGap, Middle, AlphabeticBaseline
                            else x + labelGap, y, Start, CentralBaseline
                        | LeftRight ->
                            if isLeaf then x + labelGap, y, Start, CentralBaseline
                            elif p.Depth = 0 then x - labelGap, y, End, CentralBaseline
                            else x, y - labelGap, Middle, AlphabeticBaseline
                        | Radial ->
                            let cx, cy = cs / 2.0, cs * 0.52
                            let dx, dy = x - cx, y - cy
                            let dist = sqrt (dx * dx + dy * dy)
                            if dist < epsilon then x, y - labelGap, Middle, AlphabeticBaseline
                            else
                                let nx, ny = dx / dist, dy / dist
                                let anchor = if abs nx < 0.2 then Middle elif nx > 0.0 then Start else End
                                x + nx * labelGap, y + ny * labelGap, anchor, CentralBaseline
                    Text.create (Point.ofFloats (lx, ly)) p.Node.Label
                    |> Text.withFontSize labelFontSize
                    |> Text.withAnchor anchor
                    |> Text.withBaseline baseline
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
                layer "graphvg-edges" edgeEls
                layer "graphvg-nodes" nodeEls
                layer "graphvg-labels" labelEls
                titleEls
            ]
            |> List.concat
            |> Svg.ofList
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart

    /// Renders the TreeChart to an SVG string.
    let toSvg (chart : TreeChart) =
        buildSvg chart |> Svg.toString |> XmlText.removeInvalidCharacters

    /// Renders the TreeChart to a standalone HTML page.
    let toHtml (chart : TreeChart) =
        let svgContent = toSvg chart
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100%;height:100%;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

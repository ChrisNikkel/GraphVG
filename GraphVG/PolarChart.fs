namespace GraphVG

open System
open SharpVG
open CommonMath

/// Series rendering style on a polar coordinate chart.
type PolarSeriesKind =
    | PolarLine
    | PolarScatter
    | PolarArea
    | PolarRose

/// A single data series on a polar chart using (angleDegrees, radius) pairs (0° at top, clockwise).
type PolarSeries =
    {
        Kind : PolarSeriesKind
        Points : (float * float) list
        Label : string option
        Opacity : float
        StrokeWidth : float option
        PointRadius : float option
    }

/// Builders for PolarSeries values.
module PolarSeries =

    let private create kind points =
        {
            Kind = kind
            Points = points
            Label = None
            Opacity = 1.0
            StrokeWidth = None
            PointRadius = None
        }

    /// Creates a polar line series from (angleDegrees, radius) pairs.
    let line (points : (float * float) list) = create PolarLine points

    /// Creates a polar scatter series from (angleDegrees, radius) pairs.
    let scatter (points : (float * float) list) = create PolarScatter points

    /// Creates a closed filled polar area curve from (angleDegrees, radius) pairs.
    let area (points : (float * float) list) = create PolarArea points

    /// Creates a Nightingale / wind rose sector series from evenly spaced radial values.
    let rose (values : float list) =
        let n = max 1 values.Length
        let points = values |> List.mapi (fun i r -> float i * 360.0 / float n, r)
        create PolarRose points

    /// Sets the legend label for the series.
    let withLabel (label : string) (series : PolarSeries) = { series with Label = Option.ofObj label }

    /// Sets series opacity, clamped to [0, 1].
    let withOpacity (opacity : float) (series : PolarSeries) =
        let safeOpacity = if Double.IsFinite opacity then clamp 0.0 1.0 opacity else 1.0
        { series with Opacity = safeOpacity }

    /// Overrides the stroke width in SVG user units.
    let withStrokeWidth (width : float) (series : PolarSeries) = { series with StrokeWidth = Some width }

    /// Overrides scatter point radius in SVG user units.
    let withPointRadius (radius : float) (series : PolarSeries) = { series with PointRadius = Some radius }

/// Standalone polar coordinate chart supporting polar lines, scatter plots, filled polar areas, and rose charts.
type PolarChart =
    {
        Series : PolarSeries list
        Theme : Theme
        Title : string option
        AccessibleTitle : string option
        Description : string option
        TitleFontSize : float
        RingCount : int
        SectorLabels : string list option
    }

/// Builders and renderers for PolarChart.
module PolarChart =

    let private maximumRingCount = 100

    /// Creates a PolarChart from one or more polar series.
    let create (series : PolarSeries list) =
        {
            Series = series
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleFontSize = canvasSize * 0.022
            RingCount = 5
            SectorLabels = None
        }

    /// Applies a visual theme.
    let withTheme (theme : Theme) (chart : PolarChart) = { chart with Theme = theme }

    /// Sets the visible chart title (and SVG accessibility title unless overridden).
    let withTitle (title : string) (chart : PolarChart) = { chart with Title = Option.ofObj title }

    /// Sets the SVG <title> text for screen readers.
    let withAccessibleTitle (title : string) (chart : PolarChart) = { chart with AccessibleTitle = Option.ofObj title }

    /// Sets the SVG <desc> text for screen readers.
    let withDescription (description : string) (chart : PolarChart) = { chart with Description = Option.ofObj description }

    /// Overrides title font size.
    let withTitleFontSize (size : float) (chart : PolarChart) = { chart with TitleFontSize = size }

    /// Sets the number of concentric radial grid rings (clamped to 1..100).
    let withRingCount (count : int) (chart : PolarChart) = { chart with RingCount = max 1 (min maximumRingCount count) }

    /// Sets custom labels evenly distributed around the perimeter (e.g. compass directions or months).
    let withSectorLabels (labels : string list) (chart : PolarChart) = { chart with SectorLabels = Some labels }

    let private applyAccessibility (chart : PolarChart) (svg : Svg) =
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

    let private sectorWedgePath cx cy innerR outerR a1 a2 =
        let span = a2 - a1
        let largeArc = span > Math.PI
        let pt r a = Point.ofFloats (cx + r * Math.Cos a, cy + r * Math.Sin a)
        if innerR <= epsilon then
            Path.empty
            |> Path.addMoveTo Absolute (Point.ofFloats (cx, cy))
            |> Path.addLineTo Absolute (pt outerR a1)
            |> Path.addEllipticalArcCurveTo Absolute (Point.ofFloats (outerR, outerR)) 0.0 largeArc true (pt outerR a2)
            |> Path.addClosePath
        else
            Path.empty
            |> Path.addMoveTo Absolute (pt outerR a1)
            |> Path.addEllipticalArcCurveTo Absolute (Point.ofFloats (outerR, outerR)) 0.0 largeArc true (pt outerR a2)
            |> Path.addLineTo Absolute (pt innerR a2)
            |> Path.addEllipticalArcCurveTo Absolute (Point.ofFloats (innerR, innerR)) 0.0 largeArc false (pt innerR a1)
            |> Path.addClosePath

    let private buildSvg (chart : PolarChart) =
        let cs = canvasSize
        let bgEl =
            Rect.create Point.origin (Area.ofFloats (cs, cs))
            |> Element.createWithStyle (Style.empty |> Style.withFill chart.Theme.Background)

        let sanitizedSeries =
            chart.Series
            |> List.map (fun s ->
                let cleanPts =
                    s.Points
                    |> List.choose (fun (angle, radius) ->
                        if Double.IsFinite angle && Double.IsFinite radius then Some (angle, max 0.0 radius)
                        else None)
                { s with Points = cleanPts })

        let hasAnyData = sanitizedSeries |> List.exists (fun s -> not s.Points.IsEmpty)
        if not hasAnyData then
            Svg.ofList [ bgEl ]
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart
        else
            let cx = cs / 2.0
            let cy = cs * 0.52
            let outerRadius = cs * 0.34
            let labelGap = cs * 0.042
            let rings = max 1 (min maximumRingCount chart.RingCount)
            let axisPen = chart.Theme.AxisPen
            let gridPen =
                chart.Theme.GridPen
                |> Option.defaultValue (axisPen |> Pen.withOpacity 0.25 |> Pen.withWidth (Length.ofFloat 0.5))
            let gridTextStyle = Style.empty |> Style.withFillPen (axisPen |> Pen.withOpacity 0.65)
            let axisFontSize = cs * 0.013
            let ringFontSize = cs * 0.009

            // Compute rose sector totals (rose series stack radially per sector) and non-rose max
            let roseSeries =
                sanitizedSeries
                |> List.mapi (fun i s -> i, s)
                |> List.filter (fun (_, s) -> s.Kind = PolarRose && not s.Points.IsEmpty)
            let roseSectorCount =
                roseSeries
                |> List.map (fun (_, s) -> s.Points.Length)
                |> List.fold max 0
            let roseMaxTotal =
                if roseSectorCount = 0 then 0.0
                else
                    [ 0 .. roseSectorCount - 1 ]
                    |> List.map (fun sectorIdx ->
                        roseSeries
                        |> List.sumBy (fun (_, s) ->
                            s.Points |> List.tryItem sectorIdx |> Option.map snd |> Option.defaultValue 0.0))
                    |> List.fold max 0.0
            let nonRoseMax =
                sanitizedSeries
                |> List.filter (fun s -> s.Kind <> PolarRose)
                |> List.collect (fun s -> s.Points |> List.map snd)
                |> List.fold max 0.0
            let maxVal =
                let raw = max roseMaxTotal nonRoseMax
                if raw <= epsilon || not (Double.IsFinite raw) then 1.0
                else
                    let rawStep = raw / float rings
                    let mag = 10.0 ** floor (log10 rawStep)
                    let norm = rawStep / mag
                    let niceNorm =
                        if norm <= 1.0 then 1.0
                        elif norm <= 2.0 then 2.0
                        elif norm <= 2.5 then 2.5
                        elif norm <= 4.0 then 4.0
                        elif norm <= 5.0 then 5.0
                        elif norm <= 8.0 then 8.0
                        else 10.0
                    niceNorm * mag * float rings

            // 0° at top (-π/2), clockwise
            let degToRad deg = -Math.PI / 2.0 + deg * Math.PI / 180.0
            let polarToXY deg radius =
                let rad = degToRad deg
                let r = clamp 0.0 1.0 (radius / maxVal) * outerRadius
                cx + r * Math.Cos rad, cy + r * Math.Sin rad

            // Concentric circle grid
            let ringEls =
                [ 1 .. rings ]
                |> List.map (fun ring ->
                    let r = outerRadius * float ring / float rings
                    Circle.create (Point.ofFloats (cx, cy)) (Length.ofFloat r)
                    |> Element.createWithStyle (Style.createWithPen gridPen |> Style.withFillOpacity 0.0))

            // Spokes and perimeter labels
            let defaultDegrees = [ for i in 0 .. 7 -> float i * 45.0, sprintf "%d°" (i * 45) ]
            let spokeSpecs =
                match chart.SectorLabels with
                | Some labels when not labels.IsEmpty ->
                    let count = labels.Length
                    let step = 360.0 / float count
                    labels |> List.mapi (fun i lbl -> float i * step, if isNull lbl then "" else lbl)
                | _ -> defaultDegrees

            let spokeEls =
                spokeSpecs
                |> List.map (fun (deg, _) ->
                    let rad = degToRad deg
                    let ex = cx + outerRadius * Math.Cos rad
                    let ey = cy + outerRadius * Math.Sin rad
                    Line.create (Point.ofFloats (cx, cy)) (Point.ofFloats (ex, ey))
                    |> Element.createWithStyle (Style.createWithPen gridPen))

            let perimeterLabelEls =
                spokeSpecs
                |> List.map (fun (deg, label) ->
                    let rad = degToRad deg
                    let lx = cx + (outerRadius + labelGap) * Math.Cos rad
                    let ly = cy + (outerRadius + labelGap) * Math.Sin rad
                    let cosA = Math.Cos rad
                    let sinA = Math.Sin rad
                    let anchor =
                        if Math.Abs cosA < 0.15 then Middle
                        elif cosA < 0.0 then End
                        else Start
                    let baseline =
                        if sinA < -0.3 then AlphabeticBaseline
                        elif sinA > 0.3 then HangingBaseline
                        else CentralBaseline
                    Text.create (Point.ofFloats (lx, ly)) label
                    |> Text.withFontSize axisFontSize
                    |> Text.withAnchor anchor
                    |> Text.withBaseline baseline
                    |> Element.createWithStyle (Style.empty |> Style.withFillPen axisPen))

            let ringLabelEls =
                [ 1 .. rings ]
                |> List.map (fun ring ->
                    let t = float ring / float rings
                    let ly = cy - outerRadius * t
                    Text.create (Point.ofFloats (cx + cs * 0.008, ly)) (formatNumber (sprintf "%.4g") (t * maxVal))
                    |> Text.withFontSize ringFontSize
                    |> Text.withAnchor Start
                    |> Text.withBaseline CentralBaseline
                    |> Element.createWithStyle gridTextStyle)

            // Rose stacked sector baselines
            let roseBaselines =
                let init = Array.zeroCreate<float> roseSectorCount
                roseSeries
                |> List.map (fun (seriesIdx, s) ->
                    let starts = Array.copy init
                    let ends = Array.copy init
                    for sectorIdx in 0 .. roseSectorCount - 1 do
                        let v = s.Points |> List.tryItem sectorIdx |> Option.map snd |> Option.defaultValue 0.0
                        ends.[sectorIdx] <- starts.[sectorIdx] + v
                        init.[sectorIdx] <- ends.[sectorIdx]
                    seriesIdx, (starts, ends))
                |> Map.ofList

            let seriesEls =
                sanitizedSeries
                |> List.mapi (fun idx s ->
                    if s.Points.IsEmpty then []
                    else
                        let pen = Theme.penForSeries idx chart.Theme |> Pen.withOpacity s.Opacity
                        let strokePen =
                            s.StrokeWidth
                            |> Option.map (fun w -> pen |> Pen.withWidth (Length.ofFloat w))
                            |> Option.defaultValue (pen |> Pen.withWidth (Length.ofFloat 2.0))
                        match s.Kind with
                        | PolarLine ->
                            let pts = s.Points |> List.map (fun (deg, r) -> Point.ofFloats (polarToXY deg r))
                            let lineEl =
                                Polyline.ofList pts
                                |> Element.createWithStyle (Style.createWithPen strokePen |> Style.withFillOpacity 0.0)
                            let dotEls =
                                match s.PointRadius with
                                | Some r when r > 0.0 ->
                                    pts |> List.map (fun pt -> Circle.create pt (Length.ofFloat r) |> Element.createWithStyle (Style.empty |> Style.withFillPen pen))
                                | _ -> []
                            lineEl :: dotEls
                        | PolarScatter ->
                            let r = s.PointRadius |> Option.defaultValue (cs * 0.0055)
                            let fillStyle = Style.empty |> Style.withFillPen pen
                            s.Points
                            |> List.map (fun (deg, radius) ->
                                Circle.create (Point.ofFloats (polarToXY deg radius)) (Length.ofFloat r)
                                |> Element.createWithStyle fillStyle)
                        | PolarArea ->
                            let pts = s.Points |> List.map (fun (deg, r) -> Point.ofFloats (polarToXY deg r))
                            let fillEl =
                                Polygon.ofList pts
                                |> Element.createWithStyle (Style.empty |> Style.withFillPen pen |> Style.withFillOpacity (s.Opacity * 0.25))
                            let strokeEl =
                                Polyline.ofList (pts @ [ List.head pts ])
                                |> Element.createWithStyle (Style.createWithPen strokePen |> Style.withFillOpacity 0.0)
                            [ fillEl; strokeEl ]
                        | PolarRose ->
                            match Map.tryFind idx roseBaselines with
                            | None -> []
                            | Some (starts, ends) when roseSectorCount > 0 ->
                                let tau = 2.0 * Math.PI
                                let sectorAngle = tau / float roseSectorCount
                                let padAngle = min (sectorAngle * 0.06) 0.04
                                let fillStyle =
                                    Style.empty
                                    |> Style.withFill pen.Color
                                    |> Style.withFillOpacity (s.Opacity * 0.82)
                                    |> Style.withStroke chart.Theme.Background
                                    |> Style.withStrokeWidth (Length.ofFloat (cs * 0.0015))
                                [ for sectorIdx in 0 .. roseSectorCount - 1 do
                                    let r0 = clamp 0.0 1.0 (starts.[sectorIdx] / maxVal) * outerRadius
                                    let r1 = clamp 0.0 1.0 (ends.[sectorIdx] / maxVal) * outerRadius
                                    if r1 - r0 > 0.5 then
                                        let centerAngle = -Math.PI / 2.0 + float sectorIdx * sectorAngle
                                        let a1 = centerAngle - sectorAngle / 2.0 + padAngle / 2.0
                                        let a2 = centerAngle + sectorAngle / 2.0 - padAngle / 2.0
                                        yield sectorWedgePath cx cy r0 r1 a1 a2 |> Element.createWithStyle fillStyle ]
                            | _ -> [])
                |> List.concat

            let legendEls =
                let labeled =
                    sanitizedSeries
                    |> List.mapi (fun i s -> s.Label |> Option.map (fun l -> i, l))
                    |> List.choose id
                if labeled.IsEmpty then []
                else
                    let legFontSize = cs * 0.012
                    let swatchSz = cs * 0.012
                    let entryGap = cs * 0.007
                    let entryH = swatchSz + entryGap
                    let startX = cs * 0.025
                    let startY = cs - float labeled.Length * entryH - cs * 0.025
                    labeled
                    |> List.mapi (fun row (idx, label) ->
                        let pen = Theme.penForSeries idx chart.Theme
                        let sy = startY + float row * entryH
                        let swatchEl =
                            Rect.create (Point.ofFloats (startX, sy)) (Area.ofFloats (swatchSz, swatchSz))
                            |> Element.createWithStyle (Style.empty |> Style.withFillPen pen)
                        let labelEl =
                            Text.create (Point.ofFloats (startX + swatchSz + entryGap, sy + swatchSz / 2.0)) label
                            |> Text.withFontSize legFontSize
                            |> Text.withBaseline CentralBaseline
                            |> Element.createWithStyle (Style.empty |> Style.withFillPen axisPen)
                        [ swatchEl; labelEl ])
                    |> List.concat

            let titleEls =
                chart.Title
                |> Option.map (fun t ->
                    Text.create (Point.ofFloats (cx, cs * 0.02)) t
                    |> Text.withFontSize chart.TitleFontSize
                    |> Text.withAnchor Middle
                    |> Text.withBaseline HangingBaseline
                    |> Element.createWithStyle (Style.empty |> Style.withFillPen axisPen))
                |> Option.toList

            [
                [ bgEl ]
                layer "graphvg-grid" (ringEls @ spokeEls)
                layer "graphvg-series" seriesEls
                layer "graphvg-axes" (ringLabelEls @ perimeterLabelEls)
                layer "graphvg-legend" legendEls
                titleEls
            ]
            |> List.concat
            |> Svg.ofList
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart

    /// Renders the PolarChart to an SVG string.
    let toSvg (chart : PolarChart) =
        buildSvg chart |> Svg.toString |> XmlText.removeInvalidCharacters

    /// Renders the PolarChart to a standalone HTML page.
    let toHtml (chart : PolarChart) =
        let svgContent = toSvg chart
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100%;height:100%;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

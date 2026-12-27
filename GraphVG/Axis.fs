namespace GraphVG

open SharpVG
open CommonMath

type SpineStyle = Full | Hidden | Box

type AxisPosition =
    | Bottom
    | Top
    | Left
    | Right
    | HorizontalAt of float
    | VerticalAt of float

type AxisTicks =
    | TickCount    of int
    | RoundTicks of target: int // round values; the target count is approximate
    | TickInterval of float     // spacing in data units
    | LabeledTicks of (float * string) list // exact positions, each with its own text
    | DateTicks of target: int // calendar boundaries on a date axis; the target count is approximate

type Axis =
    {
        Position : AxisPosition
        Scale : Scale
        Ticks : AxisTicks
        Label : string option
        HideOriginTick : bool
        HideOriginLabel : bool
        HideBoundsTick : bool
        HideBoundsLabel : bool
        TickLength : float
        FontSize : float
        TickFormat : (float -> string) option
        SpineStyle : SpineStyle
    }

module Axis =

    type private AxisBounds =
        {
            DomainMinimum : float
            DomainMaximum : float
            StartPixel : float
            EndPixel : float
            MidPixel : float
        }

    let create position scale : Axis =
        {
            Position = position
            Scale = scale
            Ticks = RoundTicks 5
            Label = None
            HideOriginTick = false
            HideOriginLabel = false
            HideBoundsTick = false
            HideBoundsLabel = false
            TickLength = canvasSize * 0.006
            FontSize = canvasSize * 0.012
            TickFormat = None
            SpineStyle = Full
        }

    let private axisCanvasSize (axis : Axis) =
        match axis.Scale with
        | Scale.Linear(_, (r1, r2)) -> max (abs r1) (abs r2)
        | Scale.Log(_, (r1, r2), _) -> max (abs r1) (abs r2)

    let withTicks count (axis : Axis) =
        { axis with Ticks = TickCount count }

    /// Ticks at round values such as 10, 20, 30, aiming for roughly this many. This is the default.
    let withRoundTicks target (axis : Axis) =
        { axis with Ticks = RoundTicks target }

    let withTickInterval interval (axis : Axis) =
        { axis with Ticks = TickInterval interval }

    /// Ticks at exactly these positions, each with its own text.
    let withLabeledTicks labels (axis : Axis) =
        { axis with Ticks = LabeledTicks labels }

    /// Names the positions 1, 2, 3, … in order.
    let withCategories names (axis : Axis) =
        axis |> withLabeledTicks (names |> List.mapi (fun index name -> float (index + 1), name))

    /// The axis value of a date: days since 1970-01-01, ignoring any time zone.
    let dateValue (date : System.DateTime) =
        DateTicks.toValue date

    /// Ticks on round times, days, months, or years, aiming for roughly this many.
    let withDateTicks target (axis : Axis) =
        { axis with Ticks = DateTicks target }

    let withLabel label (axis : Axis) =
        { axis with Label = Some label }

    let withTickLength tickLength (axis : Axis) =
        { axis with TickLength = tickLength }

    let withFontSize fontSize (axis : Axis) =
        { axis with FontSize = fontSize }

    let withTickFormat format (axis : Axis) =
        { axis with TickFormat = Some format }

    let withSpine spineStyle (axis : Axis) =
        { axis with SpineStyle = spineStyle }

    let hideOriginTick (axis : Axis) = { axis with HideOriginTick = true }
    let hideOriginLabel (axis : Axis) = { axis with HideOriginLabel = true }
    let hideOrigin (axis : Axis) = axis |> hideOriginTick |> hideOriginLabel

    let hideBoundsTick (axis : Axis) = { axis with HideBoundsTick = true }
    let hideBoundsLabel (axis : Axis) = { axis with HideBoundsLabel = true }
    let hideBounds (axis : Axis) = axis |> hideBoundsTick |> hideBoundsLabel

    /// Shorthand for suppressing both axes: pass to Graph.withAxes.
    let none : Axis option * Axis option = None, None

    let private strokeStyle (pen : Pen) =
        Style.createWithPen pen

    let private fillStyle (pen : Pen) =
        Style.empty |> Style.withFillPen pen

    let private mkLine pen startPoint endPoint =
        Line.create startPoint endPoint |> Element.createWithStyle (strokeStyle pen)

    let private mkLabel fontSize pen anchor baseline body position =
        Text.create position body
        |> Text.withFontSize fontSize
        |> Text.withAnchor anchor
        |> Text.withBaseline baseline
        |> Element.createWithStyle (fillStyle pen)

    let private axisBounds (axis : Axis) =
        let domainMinimum, domainMaximum = Scale.domain axis.Scale
        let startPixel = Scale.apply axis.Scale domainMinimum
        let endPixel = Scale.apply axis.Scale domainMaximum
        {
            DomainMinimum = domainMinimum
            DomainMaximum = domainMaximum
            StartPixel = startPixel
            EndPixel = endPixel
            MidPixel = (startPixel + endPixel) / 2.0
        }

    let private tickValues (axis : Axis) =
        match axis.Ticks with
        | TickCount count -> Scale.ticks axis.Scale count
        | RoundTicks target -> Scale.roundTicks axis.Scale target
        | LabeledTicks labels ->
            let first, last = Scale.domain axis.Scale
            labels |> List.map fst |> List.filter (fun value -> value >= min first last && value <= max first last)
        | DateTicks target -> DateTicks.ticks target (Scale.domain axis.Scale)
        | TickInterval interval ->
            let lower, upper = Scale.domain axis.Scale
            if not (System.Double.IsFinite interval) || interval <= 0.0 || not (System.Double.IsFinite lower) || not (System.Double.IsFinite upper) then []
            else
                let domainMin, domainMax = min lower upper, max lower upper
                let span = domainMax - domainMin
                if not (System.Double.IsFinite span) then []
                else
                    let effectiveInterval =
                        let minimumInterval = span / float Scale.maximumTickCount
                        if interval < minimumInterval then minimumInterval else interval
                    let first = ceil (domainMin / effectiveInterval) * effectiveInterval
                    let rawCount = floor ((domainMax - first) / effectiveInterval)
                    if not (System.Double.IsFinite rawCount) || rawCount < 0.0 then []
                    else
                        let count = min Scale.maximumTickCount (int rawCount)
                        [ for index in 0 .. count -> first + float index * effectiveInterval ]

    let private showsTick (axis : Axis) value =
        let bounds = axisBounds axis
        let isOrigin = isNear 0.0 value
        let isBound = isNear bounds.DomainMinimum value || isNear bounds.DomainMaximum value
        not (axis.HideOriginTick && isOrigin) && not (axis.HideBoundsTick && isBound)

    let private showsLabel (axis : Axis) value =
        let bounds = axisBounds axis
        let isOrigin = isNear 0.0 value
        let isBound = isNear bounds.DomainMinimum value || isNear bounds.DomainMaximum value
        not (axis.HideOriginLabel && isOrigin) && not (axis.HideBoundsLabel && isBound)

    let private tickAndLabelElements (axis : Axis) value tickElement labelElement =
        (if showsTick axis value then [ tickElement ] else []) @
        (if showsLabel axis value then [ labelElement ] else [])

    let private spineElements (width, height) pen (axis : Axis) startPoint endPoint =
        match axis.SpineStyle with
        | Full -> [ mkLine pen startPoint endPoint ]
        | Hidden -> []
        | Box ->
            let boxRect =
                Rect.create (Point.ofFloats (0.0, 0.0)) (Area.ofFloats (width, height))
                |> Element.createWithStyle (strokeStyle pen)
            [ boxRect ]

    let private formatValue (axis : Axis) =
        let formatDefault =
            match axis.Ticks with
            | LabeledTicks labels ->
                fun value -> labels |> List.tryFind (fst >> isNear value) |> Option.map snd |> Option.defaultValue ""
            | DateTicks target -> DateTicks.format target (Scale.domain axis.Scale)
            | _ -> formatNumber (sprintf "%.4g")
        axis.TickFormat |> Option.defaultValue formatDefault

    let formattedTickLabels (axis : Axis) =
        let formatter = formatValue axis
        tickValues axis
        |> List.filter (showsLabel axis)
        |> List.map formatter

    let private estimatedTickLabelWidth (axis : Axis) =
        let formatter = formatValue axis
        let maxChars =
            tickValues axis
            |> List.map (fun v ->
                let formatted = formatter v
                if isNull formatted then 0 else formatted.Length)
            |> (fun ls -> if ls.IsEmpty then 0 else List.max ls)
        float maxChars * axis.FontSize * 0.6

    let private horizontalAxisElements size pen (axis : Axis) y tickDirection tickBaseline tickLabelOffset axisLabelBaseline axisLabelOffset =
        let bounds = axisBounds axis
        let formatter = formatValue axis
        let ticks =
            tickValues axis
            |> List.collect (fun value ->
                let x = Scale.apply axis.Scale value
                let tick = mkLine pen (Point.ofFloats (x, y)) (Point.ofFloats (x, y + tickDirection * axis.TickLength))
                let label =
                    mkLabel axis.FontSize pen Middle tickBaseline (formatter value)
                        (Point.ofFloats (x, y + tickDirection * axis.TickLength + tickLabelOffset))
                tickAndLabelElements axis value tick label)
        let axisLabel =
            axis.Label
            |> Option.map (fun body ->
                mkLabel axis.FontSize pen Middle axisLabelBaseline body (Point.ofFloats (bounds.MidPixel, y + axisLabelOffset)))
            |> Option.toList
        spineElements size pen axis (Point.ofFloats (bounds.StartPixel, y)) (Point.ofFloats (bounds.EndPixel, y)) @ ticks @ axisLabel

    let private verticalAxisElements size pen (axis : Axis) x tickDirection labelAnchor labelOffset axisLabelAnchor axisLabelOffset =
        let bounds = axisBounds axis
        let formatter = formatValue axis
        let ticks =
            tickValues axis
            |> List.collect (fun value ->
                let y = Scale.apply axis.Scale value
                let tick = mkLine pen (Point.ofFloats (x, y)) (Point.ofFloats (x + tickDirection * axis.TickLength, y))
                let label =
                    mkLabel axis.FontSize pen labelAnchor CentralBaseline (formatter value)
                        (Point.ofFloats (x + tickDirection * (axis.TickLength + labelOffset), y))
                tickAndLabelElements axis value tick label)
        let axisLabel =
            axis.Label
            |> Option.map (fun body ->
                let labelX = x + axisLabelOffset
                let labelY = bounds.MidPixel
                mkLabel axis.FontSize pen axisLabelAnchor CentralBaseline body (Point.ofFloats (labelX, labelY))
                |> Element.withTransform (Transform.createRotate (tickDirection * 90.0) (Length.ofFloat labelX) (Length.ofFloat labelY)))
            |> Option.toList
        spineElements size pen axis (Point.ofFloats (x, bounds.StartPixel)) (Point.ofFloats (x, bounds.EndPixel)) @ ticks @ axisLabel

    let private isHorizontalAxis (axis : Axis) =
        match axis.Position with
        | Bottom | Top | HorizontalAt _ -> true
        | Left | Right | VerticalAt _ -> false

    /// Stretches the axis over a plot of the given size.
    let internal fitTo width height (axis : Axis) =
        { axis with Scale = Scale.withLength (if isHorizontalAxis axis then width else height) axis.Scale }

    /// Grid lines spanning the given pixel extent of the other axis.
    let internal toGridElementsWithin (extentStart, extentEnd) theme (axis : Axis) =
        match theme.GridPen with
        | None -> []
        | Some gridPen ->
            tickValues axis
            |> List.filter (showsTick axis)
            |> List.map (fun value ->
                let pixel = Scale.apply axis.Scale value
                if isHorizontalAxis axis then mkLine gridPen (Point.ofFloats (pixel, extentStart)) (Point.ofFloats (pixel, extentEnd))
                else mkLine gridPen (Point.ofFloats (extentStart, pixel)) (Point.ofFloats (extentEnd, pixel)))

    /// Grid lines across a whole plot of the given size.
    let internal toGridElementsOnCanvas (width, height) theme (axis : Axis) =
        toGridElementsWithin (0.0, (if isHorizontalAxis axis then height else width)) theme axis

    let toGridElements theme (axis : Axis) =
        toGridElementsWithin (0.0, axisCanvasSize axis) theme axis

    /// Renders for a plot of the given size, which the axis itself may only partly cover.
    let internal toElementsOnCanvas (width, height) theme (spacing : LayoutSpacing) (axis : Axis) =
        let pen = theme.AxisPen
        let tlPad = spacing.TickLabelPadding
        let alPad = spacing.AxisLabelPadding
        match axis.Position with
        | Bottom ->
            horizontalAxisElements
                (width, height)
                pen
                axis
                height
                1.0
                HangingBaseline
                (tlPad - 2.0)
                HangingBaseline
                (axis.TickLength + axis.FontSize + alPad + 2.0)

        | Top ->
            horizontalAxisElements
                (width, height)
                pen
                axis
                0.0
                -1.0
                AlphabeticBaseline
                (-(tlPad - 1.0))
                AlphabeticBaseline
                (-axis.TickLength - axis.FontSize - alPad)

        | Left ->
            let maxTickWidth = estimatedTickLabelWidth axis
            let labelOffset = tlPad
            let gap = alPad
            verticalAxisElements (width, height) pen axis 0.0 -1.0 End labelOffset Middle (-(axis.TickLength + labelOffset + maxTickWidth + axis.FontSize / 2.0 + gap))

        | Right ->
            let maxTickWidth = estimatedTickLabelWidth axis
            let labelOffset = tlPad
            let gap = alPad
            verticalAxisElements (width, height) pen axis width 1.0 Start labelOffset Start (axis.TickLength + labelOffset + maxTickWidth + axis.FontSize / 2.0 + gap)

        | HorizontalAt y ->
            horizontalAxisElements
                (width, height)
                pen
                axis
                y
                1.0
                HangingBaseline
                (tlPad - 2.0)
                HangingBaseline
                (axis.TickLength + axis.FontSize + alPad + 2.0)

        | VerticalAt x ->
            let leftSide = x <= width / 2.0
            let anchor = if leftSide then Start else End
            let tickSign = if leftSide then 1.0 else -1.0
            let maxTickWidth = estimatedTickLabelWidth axis
            let labelOffset = tlPad
            let gap = alPad
            verticalAxisElements (width, height) pen axis x tickSign anchor labelOffset anchor (tickSign * (axis.TickLength + labelOffset + maxTickWidth + axis.FontSize / 2.0 + gap))

    /// Renders an axis aligned to a subplot panel box so edge ticks and labels point outward into panel margins.
    let internal toElementsInPanel (left, top, width, height) theme (spacing : LayoutSpacing) (axis : Axis) =
        let pen = theme.AxisPen
        let tlPad = spacing.TickLabelPadding
        let alPad = spacing.AxisLabelPadding
        match axis.Position with
        | Bottom ->
            horizontalAxisElements
                (width, height)
                pen
                axis
                (top + height)
                1.0
                HangingBaseline
                (tlPad - 2.0)
                HangingBaseline
                (axis.TickLength + axis.FontSize + alPad + 2.0)
        | Top ->
            horizontalAxisElements
                (width, height)
                pen
                axis
                top
                -1.0
                AlphabeticBaseline
                (-(tlPad - 1.0))
                AlphabeticBaseline
                (-axis.TickLength - axis.FontSize - alPad)
        | Left ->
            let maxTickWidth = estimatedTickLabelWidth axis
            verticalAxisElements (width, height) pen axis left -1.0 End tlPad Middle (-(axis.TickLength + tlPad + maxTickWidth + axis.FontSize / 2.0 + alPad))
        | Right ->
            let maxTickWidth = estimatedTickLabelWidth axis
            verticalAxisElements (width, height) pen axis (left + width) 1.0 Start tlPad Start (axis.TickLength + tlPad + maxTickWidth + axis.FontSize / 2.0 + alPad)
        | HorizontalAt _ | VerticalAt _ ->
            toElementsOnCanvas (left + width, top + height) theme spacing axis

    let toElementsWithSpacing theme (spacing : LayoutSpacing) (axis : Axis) =
        toElementsOnCanvas (axisCanvasSize axis, axisCanvasSize axis) theme spacing axis

    let toElements theme (axis : Axis) =
        toElementsWithSpacing theme LayoutSpacing.defaults axis

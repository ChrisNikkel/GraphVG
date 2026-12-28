namespace GraphVG

open System
open SharpVG
open CommonMath

type SlopeItem =
    {
        Label : string
        Left : float
        Right : float
    }

type SlopeChart =
    {
        Items : SlopeItem list
        LeftLabel : string
        RightLabel : string
        Theme : Theme
        Title : string option
        AccessibleTitle : string option
        Description : string option
        TitleFontSize : float
    }

module SlopeChart =

    let create (items : SlopeItem list) =
        {
            Items = items
            LeftLabel = ""
            RightLabel = ""
            Theme = Theme.empty
            Title = None
            AccessibleTitle = None
            Description = None
            TitleFontSize = canvasSize * 0.022
        }

    let withLeftLabel label chart = { chart with LeftLabel = label }
    let withRightLabel label chart = { chart with RightLabel = label }
    let withTheme theme (chart : SlopeChart) = { chart with Theme = theme }
    let withTitle title (chart : SlopeChart) = { chart with Title = Some title }
    let withAccessibleTitle (title : string) (chart : SlopeChart) = { chart with AccessibleTitle = Option.ofObj title }
    let withDescription (description : string) (chart : SlopeChart) = { chart with Description = Option.ofObj description }
    let withTitleFontSize sz (chart : SlopeChart) = { chart with TitleFontSize = sz }

    // ── Rendering ─────────────────────────────────────────────────────────────

    let private applyAccessibility (chart : SlopeChart) (svg : Svg) =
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

    let private buildSvg (chart : SlopeChart) =
        let cs = canvasSize

        let bg =
            Rect.create Point.origin (Area.ofFloats (cs, cs))
            |> Element.createWithStyle (Style.empty |> Style.withFill chart.Theme.Background)

        let validItems = chart.Items |> List.filter (fun it -> Double.IsFinite it.Left && Double.IsFinite it.Right)
        if validItems.IsEmpty then
            Svg.ofList [ bg ]
            |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
            |> applyAccessibility chart
        else

        let axisPen = chart.Theme.AxisPen

        // Layout constants
        let leftPoleX   = cs * 0.32
        let rightPoleX  = cs * 0.68
        let plotTop     = cs * 0.16
        let plotBottom  = cs * 0.88
        let dotRadius   = cs * 0.007
        let labelGap    = cs * 0.018
        let fontSize    = cs * 0.013
        let colFontSize = cs * 0.016
        let colHeaderY  = cs * 0.10

        // Y scale — both left and right values share one axis
        let allVals = validItems |> List.collect (fun it -> [ it.Left; it.Right ])
        let yMin = List.min allVals
        let yMax = List.max allVals
        let toY v =
            let rawSpan = yMax - yMin
            if Double.IsFinite rawSpan then
                let ySpan = max rawSpan 1e-10
                plotBottom - (v - yMin) / ySpan * (plotBottom - plotTop)
            else
                let halfMin = yMin / 2.0
                let halfMax = yMax / 2.0
                let halfSpan = max (halfMax - halfMin) 1e-10
                plotBottom - (v / 2.0 - halfMin) / halfSpan * (plotBottom - plotTop)

        // Value formatting
        let fmtVal (v : float) =
            formatNumber (if v = Math.Floor v then sprintf "%.0f" else sprintf "%.4g") v

        // Column header labels
        let colStyle = Style.empty |> Style.withFillPen axisPen
        let colEls =
            [ if not (String.IsNullOrEmpty chart.LeftLabel) then
                yield Text.create (Point.ofFloats (leftPoleX, colHeaderY)) chart.LeftLabel
                      |> Text.withFontSize colFontSize
                      |> Text.withAnchor Middle
                      |> Text.withBaseline CentralBaseline
                      |> Element.createWithStyle colStyle
              if not (String.IsNullOrEmpty chart.RightLabel) then
                yield Text.create (Point.ofFloats (rightPoleX, colHeaderY)) chart.RightLabel
                      |> Text.withFontSize colFontSize
                      |> Text.withAnchor Middle
                      |> Text.withBaseline CentralBaseline
                      |> Element.createWithStyle colStyle ]

        // Pole lines (thin vertical reference lines)
        let poleStyle =
            Style.createWithPen (axisPen |> Pen.withOpacity 0.18)
            |> Style.withFillOpacity 0.0
        let poleEls =
            [ Line.create (Point.ofFloats (leftPoleX, plotTop - cs * 0.02)) (Point.ofFloats (leftPoleX, plotBottom + cs * 0.02))
              |> Element.createWithStyle poleStyle
              Line.create (Point.ofFloats (rightPoleX, plotTop - cs * 0.02)) (Point.ofFloats (rightPoleX, plotBottom + cs * 0.02))
              |> Element.createWithStyle poleStyle ]

        // Per-item elements
        let itemEls =
            validItems
            |> List.mapi (fun idx item ->
                let pen = Theme.penForSeries idx chart.Theme
                let ly = toY item.Left
                let ry = toY item.Right
                let lineStyle =
                    Style.createWithPen pen
                    |> Style.withFillOpacity 0.0
                let dotStyle = Style.empty |> Style.withFillPen pen
                let textStyle = Style.empty |> Style.withFillPen axisPen

                // Slope line
                let lineEl =
                    Line.create (Point.ofFloats (leftPoleX, ly)) (Point.ofFloats (rightPoleX, ry))
                    |> Element.createWithStyle lineStyle

                // Dots
                let leftDot  = Circle.create (Point.ofFloats (leftPoleX,  ly)) (Length.ofFloat dotRadius) |> Element.createWithStyle dotStyle
                let rightDot = Circle.create (Point.ofFloats (rightPoleX, ry)) (Length.ofFloat dotRadius) |> Element.createWithStyle dotStyle

                // Left label: "Item  leftVal" — right-aligned next to left dot
                let leftText =
                    Text.create (Point.ofFloats (leftPoleX - dotRadius - labelGap, ly))
                        (sprintf "%s  %s" item.Label (fmtVal item.Left))
                    |> Text.withFontSize fontSize
                    |> Text.withAnchor End
                    |> Text.withBaseline CentralBaseline
                    |> Element.createWithStyle textStyle

                // Right label: "rightVal  Item" — left-aligned next to right dot
                let rightText =
                    Text.create (Point.ofFloats (rightPoleX + dotRadius + labelGap, ry))
                        (sprintf "%s  %s" (fmtVal item.Right) item.Label)
                    |> Text.withFontSize fontSize
                    |> Text.withAnchor Start
                    |> Text.withBaseline CentralBaseline
                    |> Element.createWithStyle textStyle

                [ lineEl; leftDot; rightDot; leftText; rightText ])
            |> List.concat

        // Title
        let titleEls =
            chart.Title
            |> Option.map (fun t ->
                Text.create (Point.ofFloats (cs / 2.0, cs * 0.025)) t
                |> Text.withFontSize chart.TitleFontSize
                |> Text.withAnchor Middle
                |> Text.withBaseline HangingBaseline
                |> Element.createWithStyle (Style.empty |> Style.withFillPen axisPen))
            |> Option.toList

        let layer className elements =
            match elements with
            | [] -> []
            | _ -> [ Group.ofList elements |> Element.createWithClass className ]

        [ [ bg ]; layer "graphvg-axes" (poleEls @ colEls); layer "graphvg-series" itemEls; titleEls ]
        |> List.concat
        |> Svg.ofList
        |> Svg.withViewBox (ViewBox.create Point.origin (Area.ofFloats (cs, cs)))
        |> applyAccessibility chart

    let toSvg (chart : SlopeChart) =
        buildSvg chart |> Svg.toString |> XmlText.removeInvalidCharacters

    let toHtml (chart : SlopeChart) =
        let svgContent = buildSvg chart |> Svg.toString |> XmlText.removeInvalidCharacters
        let css = "html,body{margin:0;height:100%;}body{display:flex;align-items:center;justify-content:center;background:#f5f5f5;}svg{width:100%;height:100%;}"
        "<!DOCTYPE html>\n<html>\n<head>\n<title>GraphVG</title>\n<style>" + css + "</style>\n</head>\n<body>\n" + svgContent + "\n</body>\n</html>\n"

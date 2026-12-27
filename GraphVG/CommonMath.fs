namespace GraphVG

module CommonMath =

    let canvasSize = 1000.0

    type GraphPadding =
        {
            Top : float
            Right : float
            Bottom : float
            Left : float
        }

    type LayoutSpacing =
        {
            OuterMargin : float
            TitlePadding : float
            AxisLabelPadding : float
            TickLabelPadding : float
        }

    module LayoutSpacing =

        let create outerMargin titlePadding axisLabelPadding tickLabelPadding =
            {
                OuterMargin = outerMargin
                TitlePadding = titlePadding
                AxisLabelPadding = axisLabelPadding
                TickLabelPadding = tickLabelPadding
            }

        let defaults =
            create (canvasSize * 0.020) (canvasSize * 0.016) (canvasSize * 0.004) (canvasSize * 0.004)

    let estimatedTextWidth fontSize (text : string) =
        if isNull text then 0.0
        else float text.Length * fontSize * 0.6

    let epsilon : float = 1e-10

    /// Writes values of 10,000 and up with thousands separators; smaller ones use the given format.
    let internal formatNumber (formatSmall : float -> string) (value : float) =
        if abs value >= 1e4 && abs value < 1e15 then
            value.ToString("#,##0.##", System.Globalization.CultureInfo.InvariantCulture)
        else formatSmall value

    let isNear (expected : float) (actual : float) =
        abs (actual - expected) < epsilon

    let clamp (lower : float) (upper : float) (value : float) = max lower (min upper value)

    let padRange (percent : float) (minimum : float, maximum : float) =
        let span = maximum - minimum
        minimum - span * percent, maximum + span * percent

    // ── Unit shapes (centered at origin, radius 1) ─────────────────────────────

    let squareUnit = [ -1.0, -1.0; 1.0, -1.0; 1.0, 1.0; -1.0, 1.0 ]
    let diamondUnit = [ 0.0, -1.0; 1.0, 0.0; 0.0, 1.0; -1.0, 0.0 ]
    let triangleUnit = [ 0.0, -1.0; 1.0, 1.0; -1.0, 1.0 ]
    let crossUnit = [ (-1.0, 0.0), (1.0, 0.0); (0.0, -1.0), (0.0, 1.0) ]

    // ── Generic centering ───────────────────────────────────────────────────────

    let scaleAndTranslate (cx : float, cy : float) (r : float) (dx, dy) =
        cx + dx * r, cy + dy * r

    let centerPolygon center r = List.map (scaleAndTranslate center r)

    let centerLines center r =
        List.map (fun (p1, p2) -> scaleAndTranslate center r p1, scaleAndTranslate center r p2)

    // ── Kernel density estimation ────────────────────────────────────────────────

    /// Silverman's rule-of-thumb bandwidth for a Gaussian KDE.
    let silvermanBandwidth (values : float list) =
        let n = values.Length
        if n < 2 then 1.0
        else
            let m = List.sum values / float n
            let sigma = values |> List.sumBy (fun v -> (v - m) ** 2.0) |> fun s -> sqrt (s / float n)
            let sorted = values |> List.sort |> Array.ofList
            let lerp p =
                let idx = p * float (n - 1)
                let lo = int (floor idx)
                let hi = min (n - 1) (int (ceil idx))
                sorted.[lo] + (idx - float lo) * (float sorted.[hi] - float sorted.[lo])
            let iqr = lerp 0.75 - lerp 0.25
            let s = if iqr > 0.0 then min sigma (iqr / 1.34) else sigma
            let s' = if s < epsilon then epsilon else s
            0.9 * s' * (float n ** -0.2)

    /// Evaluate a Gaussian KDE at point x given pre-computed bandwidth and data values.
    let gaussianKde (bandwidth : float) (values : float list) (x : float) =
        if values.IsEmpty then 0.0
        else
            let n = float values.Length
            let h = if bandwidth < epsilon then epsilon else bandwidth
            let twoHSq = 2.0 * h * h
            values
            |> List.sumBy (fun xi -> let d = x - xi in exp (-d * d / twoHSq))
            |> fun total -> total / (n * h * sqrt (2.0 * System.Math.PI))

    /// Samples a 1D Gaussian kernel density curve across [min - 3h, max + 3h].
    let kdeCurve (bandwidth : float option) (samples : int) (values : float list) : (float * float) list =
        let finite = values |> List.filter System.Double.IsFinite
        if finite.IsEmpty then []
        else
            let h =
                match bandwidth with
                | Some b when System.Double.IsFinite b && b > 0.0 -> b
                | _ -> silvermanBandwidth finite
            let safeSamples = max 2 (min 1000 samples)
            let lo = List.min finite - 3.0 * h
            let hi = List.max finite + 3.0 * h
            let step = (hi - lo) / float (safeSamples - 1)
            [ for i in 0 .. safeSamples - 1 ->
                let x = lo + float i * step
                x, gaussianKde h finite x ]

    /// Ordinary least squares linear regression: returns Some (slope, intercept) for 2+ finite points with non-zero x variance.
    let linearRegression (points : (float * float) list) : (float * float) option =
        let finite = points |> List.filter (fun (x, y) -> System.Double.IsFinite x && System.Double.IsFinite y)
        if finite.Length < 2 then None
        else
            let n = float finite.Length
            let meanX = (finite |> List.sumBy fst) / n
            let meanY = (finite |> List.sumBy snd) / n
            let sxx = finite |> List.sumBy (fun (x, _) -> let dx = x - meanX in dx * dx)
            if sxx <= epsilon then None
            else
                let sxy = finite |> List.sumBy (fun (x, y) -> (x - meanX) * (y - meanY))
                let slope = sxy / sxx
                let intercept = meanY - slope * meanX
                if System.Double.IsFinite slope && System.Double.IsFinite intercept then
                    Some (slope, intercept)
                else None

    /// Fritsch–Carlson monotone cubic Hermite spline segments as cubic Bezier (c1, c2, endPoint) triples.
    let monotoneCubicBeziers (points : (float * float) list) : ((float * float) * (float * float) * (float * float)) list =
        let pts = Array.ofList points
        let n = pts.Length
        if n < 2 then []
        else
            let slopes =
                Array.init (n - 1) (fun k ->
                    let x0, y0 = pts.[k]
                    let x1, y1 = pts.[k + 1]
                    let dx = x1 - x0
                    if abs dx < epsilon then 0.0 else (y1 - y0) / dx)
            let tangents = Array.zeroCreate<float> n
            tangents.[0] <- slopes.[0]
            tangents.[n - 1] <- slopes.[n - 2]
            for k in 1 .. n - 2 do
                if slopes.[k - 1] * slopes.[k] <= 0.0 then
                    tangents.[k] <- 0.0
                else
                    tangents.[k] <- (slopes.[k - 1] + slopes.[k]) / 2.0
            for k in 0 .. n - 2 do
                let d = slopes.[k]
                if abs d < epsilon then
                    tangents.[k] <- 0.0
                    tangents.[k + 1] <- 0.0
                else
                    let alpha = tangents.[k] / d
                    let beta = tangents.[k + 1] / d
                    let normSq = alpha * alpha + beta * beta
                    if normSq > 9.0 then
                        let scale = 3.0 / sqrt normSq
                        tangents.[k] <- scale * alpha * d
                        tangents.[k + 1] <- scale * beta * d
            [ for k in 0 .. n - 2 ->
                let x0, y0 = pts.[k]
                let x1, y1 = pts.[k + 1]
                let dx = x1 - x0
                let c1 = x0 + dx / 3.0, y0 + tangents.[k] * dx / 3.0
                let c2 = x1 - dx / 3.0, y1 - tangents.[k + 1] * dx / 3.0
                c1, c2, (x1, y1) ]

    // ── Flat-top hexbin ──────────────────────────────────────────────────────────

    let private sqrt3 = sqrt 3.0

    /// Convert a data-space point to flat-top axial hex coordinates (q, r).
    let private flatTopAxial (radius : float) (x : float, y : float) =
        let qf = (2.0 / 3.0 * x) / radius
        let rf = (-1.0 / 3.0 * x + sqrt3 / 3.0 * y) / radius
        let sf = -qf - rf
        let rq = round qf
        let rr = round rf
        let rs = round sf
        let dq = abs (rq - qf)
        let dr = abs (rr - rf)
        let ds = abs (rs - sf)
        if dq > dr && dq > ds then
            int (-rr - rs), int rr
        elif dr > ds then
            int rq, int (-rq - rs)
        else
            int rq, int rr

    /// Data-space center of a flat-top axial hex coordinate (q, r).
    let hexFlatTopCenter (radius : float) (q : int, r : int) : float * float =
        let x = radius * 1.5 * float q
        let y = radius * (sqrt3 / 2.0 * float q + sqrt3 * float r)
        x, y

    /// Flat-top hexagon vertices for a given center and canvas-space radius.
    let hexFlatTopVertices (cx : float, cy : float) (r : float) : (float * float) list =
        [ for i in 0 .. 5 ->
            let angle = System.Math.PI / 3.0 * float i
            cx + r * cos angle, cy + r * sin angle ]

    /// Bin a list of (x, y) points into flat-top hexagonal bins.
    /// Returns (q, r, count) triples for occupied bins only.
    let hexbinBins (radius : float) (points : (float * float) list) : (int * int * int) list =
        if not (System.Double.IsFinite radius) || radius <= 0.0 then []
        else
            points
            |> List.filter (fun (x, y) -> System.Double.IsFinite x && System.Double.IsFinite y)
            |> List.map (flatTopAxial radius)
            |> List.groupBy id
            |> List.map (fun ((q, r), vs) -> q, r, vs.Length)

    // ── Squarified treemap ───────────────────────────────────────────────────────

    type TreemapRect =
        {
            X : float
            Y : float
            W : float
            H : float
            Index : int
        }

    let squarifiedTreemap (x : float) (y : float) (w : float) (h : float) (values : float list) : TreemapRect list =
        let totalArea = w * h
        if not (System.Double.IsFinite x && System.Double.IsFinite y && System.Double.IsFinite w && System.Double.IsFinite h && System.Double.IsFinite totalArea) || w <= 0.0 || h <= 0.0 then []
        else
            let positiveItems =
                values
                |> List.mapi (fun i v -> i, v)
                |> List.filter (fun (_, v) -> System.Double.IsFinite v && v > 0.0)
            let total = positiveItems |> List.sumBy snd
            if positiveItems.IsEmpty || not (System.Double.IsFinite total) || total <= 0.0 then []
            else
                let normalised = positiveItems |> List.map (fun (i, v) -> i, (v / total) * totalArea)

                let worst (shortSide : float) (rows : float list) =
                    let s = List.sum rows
                    let maxV = List.max rows
                    let minV = List.min rows
                    if shortSide <= epsilon || s <= epsilon || minV <= epsilon then infinity
                    else max (shortSide * shortSide * maxV / (s * s)) (s * s / (shortSide * shortSide * minV))

                let layoutRow (rx : float) (ry : float) (rw : float) (rh : float) (row : (int * float) list) : TreemapRect list =
                    let rowArea = row |> List.sumBy snd
                    if rw >= rh then
                        let colW = if rh > epsilon then min rw (rowArea / rh) else 0.0
                        row
                        |> List.fold (fun (curY, acc) (idx, area) ->
                            let cellH = if rowArea > epsilon then area / rowArea * rh else 0.0
                            let rect =
                                {
                                    X = rx
                                    Y = curY
                                    W = colW
                                    H = cellH
                                    Index = idx
                                }
                            curY + cellH, rect :: acc) (ry, [])
                        |> snd
                        |> List.rev
                    else
                        let rowH = if rw > epsilon then min rh (rowArea / rw) else 0.0
                        row
                        |> List.fold (fun (curX, acc) (idx, area) ->
                            let cellW = if rowArea > epsilon then area / rowArea * rw else 0.0
                            let rect =
                                {
                                    X = curX
                                    Y = ry
                                    W = cellW
                                    H = rowH
                                    Index = idx
                                }
                            curX + cellW, rect :: acc) (rx, [])
                        |> snd
                        |> List.rev

                let rec squarify (items : (int * float) list) (row : (int * float) list) (rx : float) (ry : float) (rw : float) (rh : float) (acc : TreemapRect list) =
                    match items with
                    | [] ->
                        if row.IsEmpty then acc
                        else acc @ layoutRow rx ry rw rh row
                    | item :: rest ->
                        let shortSide = min rw rh
                        let newRow = row @ [ item ]
                        let rowVals = newRow |> List.map snd
                        if row.IsEmpty || worst shortSide (row |> List.map snd) >= worst shortSide rowVals then
                            squarify rest newRow rx ry rw rh acc
                        else
                            let placed = layoutRow rx ry rw rh row
                            let rowArea = row |> List.sumBy snd
                            let rx2, ry2, rw2, rh2 =
                                if rw >= rh then
                                    let delta = if rh > epsilon then min rw (rowArea / rh) else rw
                                    rx + delta, ry, max 0.0 (rw - delta), rh
                                else
                                    let delta = if rw > epsilon then min rh (rowArea / rw) else rh
                                    rx, ry + delta, rw, max 0.0 (rh - delta)
                            squarify items [] rx2 ry2 rw2 rh2 (acc @ placed)

                squarify normalised [] x y w h []

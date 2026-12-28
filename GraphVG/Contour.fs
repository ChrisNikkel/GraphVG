namespace GraphVG

open System
open CommonMath

/// 2D scalar field grid for contour plots (marching squares iso-lines and filled contour bands).
type ContourGrid =
    {
        XValues : float list
        YValues : float list
        ZValues : float list list
        Levels : float list
        Filled : bool
    }

/// Pure marching-squares iso-contour and symmetric triangle-band clipping algorithms.
module internal Contour =

    let maximumGridDimension = 100
    let maximumLevels = 30

    let private finiteGrid (grid : ContourGrid) =
        let cols = min maximumGridDimension grid.XValues.Length
        let rows = min maximumGridDimension (min grid.YValues.Length grid.ZValues.Length)
        if cols < 2 || rows < 2 then None
        else
            let xs = grid.XValues |> List.take cols |> Array.ofList
            let ys = grid.YValues |> List.take rows |> Array.ofList
            if not (Array.forall Double.IsFinite xs && Array.forall Double.IsFinite ys) then None
            else
                let zs =
                    Array.init rows (fun r ->
                        let row = grid.ZValues.[r]
                        Array.init cols (fun c ->
                            if c < row.Length then row.[c] else nan))
                Some (xs, ys, zs)

    /// Min and max finite Z values in the contour grid, or None when empty.
    let zRange (grid : ContourGrid) : (float * float) option =
        match finiteGrid grid with
        | None -> None
        | Some (_, _, zs) ->
            let mutable lo = infinity
            let mutable hi = -infinity
            for r in 0 .. zs.Length - 1 do
                for c in 0 .. zs.[r].Length - 1 do
                    let v = zs.[r].[c]
                    if Double.IsFinite v then
                        if v < lo then lo <- v
                        if v > hi then hi <- v
            if Double.IsFinite lo && Double.IsFinite hi then Some (lo, hi) else None

    /// Automatically chooses evenly spaced interior contour levels when none were supplied.
    let effectiveLevels (grid : ContourGrid) : float list =
        let explicit =
            grid.Levels
            |> List.filter Double.IsFinite
            |> List.distinct
            |> List.sort
            |> List.truncate maximumLevels
        if not explicit.IsEmpty then explicit
        else
            match zRange grid with
            | Some (lo, hi) when hi - lo > epsilon ->
                let count = 8
                let step = (hi - lo) / float (count + 1)
                [ for i in 1 .. count -> lo + float i * step ]
            | _ -> []

    /// Marching-squares iso-contour line segments for a single threshold level.
    let isoSegments (grid : ContourGrid) (level : float) : ((float * float) * (float * float)) list =
        if not (Double.IsFinite level) then []
        else
            match finiteGrid grid with
            | None -> []
            | Some (xs, ys, zs) ->
                let rows = ys.Length
                let cols = xs.Length
                let interp a b za zb =
                    let denom = zb - za
                    if abs denom < epsilon then (a + b) / 2.0
                    else a + clamp 0.0 1.0 ((level - za) / denom) * (b - a)
                let segments = ResizeArray<(float * float) * (float * float)>()
                for r in 0 .. rows - 2 do
                    let y0, y1 = ys.[r], ys.[r + 1]
                    for c in 0 .. cols - 2 do
                        let x0, x1 = xs.[c], xs.[c + 1]
                        let z00 = zs.[r].[c]
                        let z10 = zs.[r].[c + 1]
                        let z11 = zs.[r + 1].[c + 1]
                        let z01 = zs.[r + 1].[c]
                        if Double.IsFinite z00 && Double.IsFinite z10 && Double.IsFinite z11 && Double.IsFinite z01 then
                            let caseIdx =
                                (if z00 >= level then 1 else 0)
                                ||| (if z10 >= level then 2 else 0)
                                ||| (if z11 >= level then 4 else 0)
                                ||| (if z01 >= level then 8 else 0)
                            if caseIdx <> 0 && caseIdx <> 15 then
                                let bottom () = interp x0 x1 z00 z10, y0
                                let right () = x1, interp y0 y1 z10 z11
                                let top () = interp x0 x1 z01 z11, y1
                                let left () = x0, interp y0 y1 z00 z01
                                match caseIdx with
                                | 1 | 14 -> segments.Add(left (), bottom ())
                                | 2 | 13 -> segments.Add(bottom (), right ())
                                | 3 | 12 -> segments.Add(left (), right ())
                                | 4 | 11 -> segments.Add(right (), top ())
                                | 6 | 9 -> segments.Add(bottom (), top ())
                                | 7 | 8 -> segments.Add(left (), top ())
                                | 5 ->
                                    let center = (z00 + z10 + z11 + z01) / 4.0
                                    if center >= level then
                                        segments.Add(left (), top ())
                                        segments.Add(bottom (), right ())
                                    else
                                        segments.Add(left (), bottom ())
                                        segments.Add(right (), top ())
                                | 10 ->
                                    let center = (z00 + z10 + z11 + z01) / 4.0
                                    if center >= level then
                                        segments.Add(left (), bottom ())
                                        segments.Add(right (), top ())
                                    else
                                        segments.Add(left (), top ())
                                        segments.Add(bottom (), right ())
                                | _ -> ()
                segments |> Seq.toList

    /// Clips a 3D (x, y, z) convex polygon against the half-space z >= threshold (when keepAbove) or z <= threshold.
    let private clipPolygonByZ (threshold : float) (keepAbove : bool) (poly : (float * float * float) list) =
        let inside z = if keepAbove then z >= threshold else z <= threshold
        let cross (x1, y1, z1) (x2, y2, z2) =
            let denom = z2 - z1
            let t = if abs denom < epsilon then 0.5 else clamp 0.0 1.0 ((threshold - z1) / denom)
            x1 + t * (x2 - x1), y1 + t * (y2 - y1), threshold
        match poly with
        | [] -> []
        | _ ->
            let last = List.last poly
            let pairs =
                (last, List.head poly) :: List.pairwise poly
            pairs
            |> List.collect (fun (a, b) ->
                let (_, _, za) = a
                let (_, _, zb) = b
                match inside za, inside zb with
                | true, true -> [ b ]
                | true, false -> [ cross a b ]
                | false, true -> [ cross a b; b ]
                | false, false -> [])

    /// Symmetric 4-triangle cell subdivision clipped into exact filled contour band polygons.
    /// Returns (bandMidZ, polygonVertices) pairs.
    let filledBands (grid : ContourGrid) : (float * (float * float) list) list =
        match finiteGrid grid, zRange grid with
        | Some (xs, ys, zs), Some (zMin, zMax) when zMax - zMin > epsilon ->
            let levels = effectiveLevels grid
            let edges =
                (zMin :: levels @ [ zMax ])
                |> List.distinct
                |> List.sort
            let bands = List.pairwise edges
            let rows = ys.Length
            let cols = xs.Length
            let polygons = ResizeArray<float * (float * float) list>()
            for r in 0 .. rows - 2 do
                let y0, y1 = ys.[r], ys.[r + 1]
                let ym = (y0 + y1) / 2.0
                for c in 0 .. cols - 2 do
                    let x0, x1 = xs.[c], xs.[c + 1]
                    let xm = (x0 + x1) / 2.0
                    let z00 = zs.[r].[c]
                    let z10 = zs.[r].[c + 1]
                    let z11 = zs.[r + 1].[c + 1]
                    let z01 = zs.[r + 1].[c]
                    if Double.IsFinite z00 && Double.IsFinite z10 && Double.IsFinite z11 && Double.IsFinite z01 then
                        let zm = (z00 + z10 + z11 + z01) / 4.0
                        let p00 = x0, y0, z00
                        let p10 = x1, y0, z10
                        let p11 = x1, y1, z11
                        let p01 = x0, y1, z01
                        let pm = xm, ym, zm
                        let cellMin = min (min z00 z10) (min z11 z01)
                        let cellMax = max (max z00 z10) (max z11 z01)
                        let triangles =
                            [
                                [ p00; p10; pm ]
                                [ p10; p11; pm ]
                                [ p11; p01; pm ]
                                [ p01; p00; pm ]
                            ]
                        for (lo, hi) in bands do
                            if cellMax >= lo && cellMin <= hi then
                                let midZ = (lo + hi) / 2.0
                                if cellMin >= lo && cellMax <= hi then
                                    polygons.Add(midZ, [ x0, y0; x1, y0; x1, y1; x0, y1 ])
                                else
                                    for tri in triangles do
                                        let clipped =
                                            tri
                                            |> clipPolygonByZ lo true
                                            |> clipPolygonByZ hi false
                                        if clipped.Length >= 3 then
                                            polygons.Add(midZ, clipped |> List.map (fun (x, y, _) -> x, y))
            polygons |> Seq.toList
        | _ -> []

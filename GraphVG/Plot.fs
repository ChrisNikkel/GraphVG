namespace GraphVG

open System
open MathNet.Symbolics

/// Opaque parsed expression. Obtain values only via Plot.parse.
type PlotExpr = private PlotExpr of Expression

module Plot =

    // ── Internal helpers ──────────────────────────────────────────────────────

    let private xSym = Operators.symbol "x"
    let private maximumSamples = 10000
    let private maximumDifferentiateNodes = 5000

    let private nodeCountExceeds (limit : int) (expr : Expression) =
        let rec walk remaining node =
            if remaining < 0 then -1
            else
                let left = remaining - 1
                match node with
                | Expression.Sum items | Expression.Product items | Expression.FunctionN (_, items) ->
                    items |> List.fold (fun rem child -> if rem < 0 then -1 else walk rem child) left
                | Expression.Power (radix, exponent) ->
                    let afterRadix = walk left radix
                    if afterRadix < 0 then -1 else walk afterRadix exponent
                | Expression.Function (_, inner) -> walk left inner
                | _ -> left
        walk limit expr < 0

    let private evalAt (expr : Expression) (x : float) =
        try
            match Evaluate.evaluate (Map.ofList [ "x", FloatingPoint.Real x ]) expr with
            | FloatingPoint.Real v -> v
            | _ -> nan
        with _ -> nan

    let private sampleDense (xMin : float) (xMax : float) (n : int) (expr : Expression) =
        let dx = (xMax - xMin) / float (n - 1)
        List.init n (fun i -> xMin + float i * dx)
        |> List.map (fun x -> x, evalAt expr x)

    let private bisect (f : float -> float) (lo : float) (hi : float) (tol : float) =
        let rec loop lo hi =
            let mid = lo / 2.0 + hi / 2.0
            // The tolerance can be finer than float spacing; stop once the midpoint cannot advance.
            if hi - lo < tol || not (lo < mid && mid < hi) then mid
            else
                let yLo, yMid = f lo, f mid
                if Double.IsNaN yLo || Double.IsNaN yMid then mid
                elif sign yLo = sign yMid then loop mid hi
                else loop lo mid
        loop lo hi

    /// MathNet reads -x^2 as (-x)^2. Standard notation is -(x^2), so move the minus outside the power.
    /// An explicit (-x)^2 has a Parenthesis node and is left alone.
    let rec private bindPowerBeforeMinus (expr : VisualExpression) =
        match expr with
        | VisualExpression.Power (VisualExpression.Negative radix, exponent) ->
            VisualExpression.Negative (bindPowerBeforeMinus (VisualExpression.Power (radix, exponent)))
        | VisualExpression.Power (radix, exponent) -> VisualExpression.Power (bindPowerBeforeMinus radix, bindPowerBeforeMinus exponent)
        | VisualExpression.Fraction (top, bottom) -> VisualExpression.Fraction (bindPowerBeforeMinus top, bindPowerBeforeMinus bottom)
        | VisualExpression.Parenthesis inner -> VisualExpression.Parenthesis (bindPowerBeforeMinus inner)
        | VisualExpression.Abs inner -> VisualExpression.Abs (bindPowerBeforeMinus inner)
        | VisualExpression.Negative inner -> VisualExpression.Negative (bindPowerBeforeMinus inner)
        | VisualExpression.Root (inner, degree) -> VisualExpression.Root (bindPowerBeforeMinus inner, degree)
        | VisualExpression.Sum items -> VisualExpression.Sum (items |> List.map bindPowerBeforeMinus)
        | VisualExpression.Product items -> VisualExpression.Product (items |> List.map bindPowerBeforeMinus)
        | VisualExpression.Function (name, power, items) -> VisualExpression.Function (name, power, items |> List.map bindPowerBeforeMinus)
        | leaf -> leaf

    // ── Public API ────────────────────────────────────────────────────────────

    /// Parse an infix expression string into a PlotExpr.
    /// The only variable is "x". Returns Error with a message for invalid input, and for input
    /// that is too long, too deeply nested, or contains constants too large to compute safely.
    let parse (input : string) : Result<PlotExpr, string> =
        try
            ExpressionLimits.checkText input
            |> Result.bind Infix.parseVisual
            |> Result.bind ExpressionLimits.checkExpression
            |> Result.map (bindPowerBeforeMinus >> VisualExpression.toExpression >> PlotExpr)
        with ex -> Error ex.Message

    /// Compute the symbolic derivative d/dx.
    let derivative (PlotExpr expr) : PlotExpr =
        if nodeCountExceeds maximumDifferentiateNodes expr then PlotExpr Expression.Undefined
        else
            try PlotExpr (Calculus.differentiate xSym expr)
            with _ -> PlotExpr Expression.Undefined

    /// Sample the expression across the domain and return a SegmentedLine Series.
    /// Consecutive samples where |Δy| exceeds 1000 × (yMax − yMin) are separated
    /// by a (nan, nan) break so the SVG path lifts the pen at discontinuities.
    let toSeries (domain : float * float) (samples : int) (PlotExpr expr) : Series =
        let xMin, xMax = domain
        if not (Double.IsFinite xMin && Double.IsFinite xMax) then
            Series.create SegmentedLine []
        else
        let safeSamples = max 2 (min maximumSamples samples)
        let pts = sampleDense xMin xMax safeSamples expr

        let finite = pts |> List.choose (fun (_, y) -> if Double.IsFinite y then Some y else None)
        // Use IQR rather than full range so asymptote extremes don't inflate the threshold.
        let threshold =
            match finite |> List.sort with
            | sorted when sorted.Length >= 4 ->
                let n = sorted.Length
                let iqr = max 1.0 (sorted.[n * 3 / 4] - sorted.[n / 4])
                100.0 * iqr
            | _ -> 1000.0

        let withBreaks =
            match pts with
            | [] | [_] -> pts
            | _ ->
                let pairs = List.pairwise pts
                let body =
                    pairs
                    |> List.collect (fun ((x1, y1), (x2, y2)) ->
                        let jump = abs (y2 - y1)
                        if not (Double.IsFinite y1) || not (Double.IsFinite y2) || jump > threshold then
                            [ x1, y1; nan, nan ]
                        else
                            [ x1, y1 ])
                body @ [ snd (List.last pairs) ]

        Series.create SegmentedLine withBreaks

    /// Compute a finite (yMin, yMax) range for the expression over the domain,
    /// including critical points, with 10% padding. Safe for expressions with asymptotes.
    let autoRange (domain : float * float) (PlotExpr expr) : float * float =
        let xMin, xMax = domain
        if not (Double.IsFinite xMin && Double.IsFinite xMax) then -1.0, 1.0
        else
        let tol = (xMax - xMin) * 1e-6
        let derivOption =
            if nodeCountExceeds maximumDifferentiateNodes expr then None
            else
                try
                    let candidate = Calculus.differentiate xSym expr
                    if nodeCountExceeds (maximumDifferentiateNodes * 4) candidate then None
                    else Some candidate
                with _ -> None

        let densePts = sampleDense xMin xMax 1000 expr

        let mutable ys =
            densePts |> List.choose (fun (_, y) -> if Double.IsFinite y then Some y else None)

        match derivOption with
        | Some deriv ->
            let derivPts = sampleDense xMin xMax 1000 deriv
            derivPts
            |> List.pairwise
            |> List.iter (fun ((x1, d1), (x2, d2)) ->
                if Double.IsFinite d1 && Double.IsFinite d2 && sign d1 <> sign d2 then
                    let root = bisect (evalAt deriv) x1 x2 tol
                    let v = evalAt expr root
                    if Double.IsFinite v then ys <- v :: ys)
        | None -> ()

        match ys with
        | [] -> -1.0, 1.0
        | _ -> CommonMath.padRange 0.10 (List.min ys, List.max ys)

    /// Return real roots of the expression in the domain found by bisection
    /// on sign-change intervals in a dense sample.
    /// Roots are accurate to within 1e-6 of the domain span.
    let roots (domain : float * float) (PlotExpr expr) : float list =
        let xMin, xMax = domain
        if not (Double.IsFinite xMin && Double.IsFinite xMax) then []
        else
        let tol = (xMax - xMin) * 1e-6
        sampleDense xMin xMax 1000 expr
        |> List.pairwise
        |> List.choose (fun ((x1, y1), (x2, y2)) ->
            if Double.IsFinite y1 && Double.IsFinite y2 && sign y1 <> sign y2 then
                let root = bisect (evalAt expr) x1 x2 tol
                if Double.IsFinite (evalAt expr root) then Some root else None
            else None)

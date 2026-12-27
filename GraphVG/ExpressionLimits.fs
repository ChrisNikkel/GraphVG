namespace GraphVG

open System
open System.Numerics
open MathNet.Symbolics

/// Bounds the work an untrusted expression string can cause. Constant powers are folded with
/// exact integers and trees are walked recursively, so both must be limited before simplifying.
module internal ExpressionLimits =

    let maximumLength = 1000
    let maximumNesting = 64
    let private maximumVariablePowerNesting = 8
    let private maximumConstantBits = 65536.0

    /// Upper bounds, in bits, for the exact rational constant an expression could fold to.
    type private ConstantSize =
        {
            Value : float
            Numerator : float
            Denominator : float
        }

    let private noConstant =
        {
            Value = 0.0
            Numerator = 0.0
            Denominator = 0.0
        }

    let private children (expr : VisualExpression) =
        match expr with
        | VisualExpression.Parenthesis inner
        | VisualExpression.Abs inner
        | VisualExpression.Negative inner
        | VisualExpression.Root (inner, _) -> [ inner ]
        | VisualExpression.Sum items
        | VisualExpression.Product items
        | VisualExpression.Function (_, _, items) -> items
        | VisualExpression.Fraction (left, right)
        | VisualExpression.Power (left, right) -> [ left; right ]
        | _ -> []

    let rec private nesting expr =
        1 + (children expr |> List.map nesting |> List.fold max 0)

    let rec private unknownVariable expr =
        match expr with
        | VisualExpression.Symbol name when name <> "x" -> Some name
        | _ -> children expr |> List.tryPick unknownVariable

    let rec private containsVariable expr =
        match expr with
        | VisualExpression.Symbol _ -> true
        | _ -> children expr |> List.exists containsVariable

    let rec private variablePowerNesting expr =
        match expr with
        | VisualExpression.Power (radix, exponent) when containsVariable exponent ->
            1 + max (variablePowerNesting radix) (variablePowerNesting exponent)
        | _ ->
            children expr |> List.map variablePowerNesting |> List.fold max 0

    let private log2Sum (bits : float list) =
        let largest = List.max bits
        if Double.IsInfinity largest then largest
        else largest + Math.Log2 (bits |> List.sumBy (fun b -> 2.0 ** (b - largest)))

    let rec private constantSize expr =
        match expr with
        | VisualExpression.PositiveInteger n ->
            let bits = BigInteger.Log (n + BigInteger.One, 2.0)
            {
                Value = bits
                Numerator = bits
                Denominator = 0.0
            }
        | VisualExpression.Sum items when not items.IsEmpty ->
            let sizes = items |> List.map constantSize
            let denominator = sizes |> List.sumBy (fun s -> s.Denominator)
            {
                Value = sizes |> List.map (fun s -> s.Value) |> log2Sum
                Numerator = denominator + (sizes |> List.map (fun s -> s.Numerator) |> log2Sum)
                Denominator = denominator
            }
        | VisualExpression.Product items ->
            let sizes = items |> List.map constantSize
            {
                Value = sizes |> List.sumBy (fun s -> s.Value)
                Numerator = sizes |> List.sumBy (fun s -> s.Numerator)
                Denominator = sizes |> List.sumBy (fun s -> s.Denominator)
            }
        | VisualExpression.Fraction (top, bottom) ->
            let topSize = constantSize top
            let bottomSize = constantSize bottom
            {
                Value = topSize.Value + bottomSize.Denominator
                Numerator = topSize.Numerator + bottomSize.Denominator
                Denominator = topSize.Denominator + bottomSize.Numerator
            }
        | VisualExpression.Power (radix, exponent) ->
            let radixSize = constantSize radix
            let exponentSize = constantSize exponent
            let repeated bits = if bits = 0.0 then 0.0 else bits * 2.0 ** exponentSize.Value
            // A negative exponent swaps numerator and denominator.
            let folded = max radixSize.Numerator radixSize.Denominator |> repeated
            {
                Value = max radixSize.Value radixSize.Denominator |> repeated
                Numerator = max folded exponentSize.Numerator
                Denominator = max folded exponentSize.Denominator
            }
        | VisualExpression.Root (inner, degree) ->
            let innerSize = constantSize inner
            let degreeBits = BigInteger.Log (BigInteger.Abs degree + BigInteger.One, 2.0)
            {
                Value = innerSize.Value + degreeBits
                Numerator = innerSize.Numerator
                Denominator = innerSize.Denominator + degreeBits
            }
        | VisualExpression.Function (_, power, items) ->
            let argsSize =
                items
                |> List.map constantSize
                |> List.fold (fun total size ->
                    {
                        Value = total.Value + size.Value
                        Numerator = total.Numerator + size.Numerator
                        Denominator = total.Denominator + size.Denominator
                    }) noConstant
            let absPower = BigInteger.Abs power
            if absPower <= BigInteger.One then argsSize
            else
                let factor = float absPower
                let baseBits = max 1.0 (max argsSize.Numerator argsSize.Denominator)
                let scaled = baseBits * factor
                {
                    Value = argsSize.Value * factor
                    Numerator = if power > BigInteger.Zero then scaled else argsSize.Numerator * factor
                    Denominator = if power < BigInteger.Zero then scaled else argsSize.Denominator * factor
                }
        | _ ->
            // Single-argument wrappers never exceed their argument's bound.
            children expr
            |> List.map constantSize
            |> List.fold (fun total size ->
                {
                    Value = total.Value + size.Value
                    Numerator = total.Numerator + size.Numerator
                    Denominator = total.Denominator + size.Denominator
                }) noConstant

    let private parenthesisNesting (input : string) =
        input
        |> Seq.scan (fun depth c ->
            match c with
            | '(' -> depth + 1
            | ')' -> max 0 (depth - 1)
            | _ -> depth) 0
        |> Seq.max

    /// Absolute-value bars do not show whether they open or close, so assume the worst: all nested.
    let private absoluteValueNesting (input : string) =
        (input |> Seq.filter (fun c -> c = '|') |> Seq.length) / 2

    /// Checks that must pass before the text reaches the recursive parser.
    let checkText (input : string) =
        if isNull input then
            Error "Expression cannot be null"
        elif input.Length > maximumLength then
            Error (sprintf "Expression is longer than %d characters" maximumLength)
        elif max (parenthesisNesting input) (absoluteValueNesting input) > maximumNesting then
            Error (sprintf "Expression is nested more than %d levels deep" maximumNesting)
        else Ok input

    /// Checks that must pass before the parsed expression is simplified.
    let checkExpression (expr : VisualExpression) =
        if nesting expr > maximumNesting then
            Error (sprintf "Expression is nested more than %d levels deep" maximumNesting)
        elif variablePowerNesting expr > maximumVariablePowerNesting then
            Error (sprintf "Expression nests variable powers more than %d levels deep" maximumVariablePowerNesting)
        else
            match unknownVariable expr with
            | Some name -> Error (sprintf "Unknown variable '%s': the only variable is x" name)
            | None ->
                let size = constantSize expr
                if size.Numerator + size.Denominator <= maximumConstantBits then Ok expr
                else Error "Expression contains a constant that is too large"

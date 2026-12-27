namespace GraphVG

open System
open CommonMath

type Scale =
    | Linear of domain:(float * float) * range:(float * float)
    | Log of domain:(float * float) * range:(float * float) * base':float

module Scale =

    /// Creates a linear scale mapping a data domain to a pixel range.
    let linear domain range =
        Linear(domain, range)

    /// Creates a logarithmic scale mapping a positive data domain to a pixel range with the given base (> 1).
    let log domain range base' =
        Log(domain, range, base')

    /// Maps a data-space value to a pixel coordinate.
    let apply scale value =
        match scale with
        | Linear((domainMin, domainMax), (rangeMin, rangeMax)) ->
            rangeMin + (value - domainMin) / (domainMax - domainMin) * (rangeMax - rangeMin)
        | Log((domainMin, domainMax), (rangeMin, rangeMax), base') ->
            let logBase x = Math.Log(x) / Math.Log(base')
            rangeMin + (logBase value - logBase domainMin) / (logBase domainMax - logBase domainMin) * (rangeMax - rangeMin)

    /// Maps a pixel coordinate back to a data-space value.
    let invert scale value =
        match scale with
        | Linear((domainMin, domainMax), (rangeMin, rangeMax)) ->
            domainMin + (value - rangeMin) / (rangeMax - rangeMin) * (domainMax - domainMin)
        | Log((domainMin, domainMax), (rangeMin, rangeMax), base') ->
            let logBase x = Math.Log(x) / Math.Log(base')
            let t = (value - rangeMin) / (rangeMax - rangeMin)
            domainMin * Math.Pow(base', t * (logBase domainMax - logBase domainMin))

    /// Returns the (min, max) data domain of the scale.
    let domain scale =
        match scale with
        | Linear((d1, d2), _) -> d1, d2
        | Log((d1, d2), _, _) -> d1, d2

    /// Stretches the pixel range over the given length, keeping its direction.
    let internal withLength length scale =
        let fit (first, last) = if first <= last then 0.0, length else length, 0.0
        match scale with
        | Linear(domain, range) -> Linear(domain, fit range)
        | Log(domain, range, base') -> Log(domain, fit range, base')

    let internal maximumTickCount = 1000

    /// Generates evenly spaced ticks (linear) or power-of-base ticks (log), bounded to at most 1000 ticks.
    let ticks scale count =
        match scale with
        | Linear((domainMin, domainMax), _) ->
            if not (Double.IsFinite domainMin && Double.IsFinite domainMax) then []
            elif count <= 1 then
                [ domainMin ]
            else
                let safeCount = min maximumTickCount count
                let step = (domainMax - domainMin) / float (safeCount - 1)
                [ for i in 0 .. safeCount - 1 -> domainMin + float i * step ]
        | Log((domainMin, domainMax), _, logBase) ->
            if not (Double.IsFinite domainMin && Double.IsFinite domainMax && Double.IsFinite logBase) then []
            elif domainMin <= 0.0 || domainMax <= 0.0 || logBase <= 1.0 then []
            else
                let low, high = min domainMin domainMax, max domainMin domainMax
                let logOfBase = Math.Log logBase
                let loFloat = Math.Ceiling(Math.Log low / logOfBase - epsilon)
                let hiFloat = Math.Floor(Math.Log high / logOfBase + epsilon)
                if not (Double.IsFinite loFloat && Double.IsFinite hiFloat) || hiFloat < loFloat then []
                else
                    let span = hiFloat - loFloat
                    let stride = max 1.0 (Math.Ceiling(span / float maximumTickCount))
                    let steps = min maximumTickCount (int (Math.Floor(span / stride)))
                    [ for i in 0 .. steps -> Math.Pow(logBase, loFloat + float i * stride) ]
                    |> List.filter Double.IsFinite

    /// Ticks at round values (1, 2, or 5 times a power of ten) inside the domain.
    /// The count is a target: the result usually has a few more or fewer. Log scales tick at powers.
    let roundTicks scale count =
        match scale with
        | Log _ -> ticks scale count
        | Linear((first, last), _) ->
            if not (Double.IsFinite first && Double.IsFinite last) then []
            else
                let domainMin, domainMax = min first last, max first last
                let safeCount = max 1 (min maximumTickCount count)
                let roughStep = (domainMax - domainMin) / float safeCount
                if not (Double.IsFinite roughStep) || roughStep <= 0.0 then [ first ]
                else
                    let magnitude = Math.Pow(10.0, Math.Floor(Math.Log10 roughStep))
                    let multiple =
                        match roughStep / magnitude with
                        | ratio when ratio >= sqrt 50.0 -> 10.0
                        | ratio when ratio >= sqrt 10.0 -> 5.0
                        | ratio when ratio >= sqrt 2.0 -> 2.0
                        | _ -> 1.0
                    let step = multiple * magnitude
                    let lowest = Math.Ceiling(domainMin / step - epsilon)
                    let highest = Math.Floor(domainMax / step + epsilon)
                    let rawSpan = highest - lowest
                    if not (Double.IsFinite rawSpan) || rawSpan < 0.0 then [ first ]
                    else
                        let tickSpan = min maximumTickCount (int rawSpan)
                        // Rounding removes noise such as 0.30000000000000004.
                        let decimals = Math.Clamp(1 - int (Math.Floor(Math.Log10 step)), 0, 15)
                        [ for index in 0 .. tickSpan -> Math.Round((lowest + float index) * step, decimals) ]

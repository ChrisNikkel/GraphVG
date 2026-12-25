namespace GraphVG

open System
open CommonMath

type Scale =
    | Linear of domain:(float * float) * range:(float * float)
    | Log of domain:(float * float) * range:(float * float) * base':float

module Scale =

    let linear domain range =
        Linear(domain, range)

    let log domain range base' =
        Log(domain, range, base')

    let apply scale value =
        match scale with
        | Linear((domainMin, domainMax), (rangeMin, rangeMax)) ->
            rangeMin + (value - domainMin) / (domainMax - domainMin) * (rangeMax - rangeMin)
        | Log((domainMin, domainMax), (rangeMin, rangeMax), base') ->
            let logBase x = Math.Log(x) / Math.Log(base')
            rangeMin + (logBase value - logBase domainMin) / (logBase domainMax - logBase domainMin) * (rangeMax - rangeMin)

    let invert scale value =
        match scale with
        | Linear((domainMin, domainMax), (rangeMin, rangeMax)) ->
            domainMin + (value - rangeMin) / (rangeMax - rangeMin) * (domainMax - domainMin)
        | Log((domainMin, domainMax), (rangeMin, rangeMax), base') ->
            let logBase x = Math.Log(x) / Math.Log(base')
            let t = (value - rangeMin) / (rangeMax - rangeMin)
            domainMin * Math.Pow(base', t * (logBase domainMax - logBase domainMin))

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

    let ticks scale count =
        match scale with
        | Linear((domainMin, domainMax), _) ->
            if count <= 1 then
                [ domainMin ]
            else
                let step = (domainMax - domainMin) / float (count - 1)
                [ for i in 0 .. count - 1 -> domainMin + float i * step ]
        | Log((domainMin, domainMax), _, base') ->
            let logBase x = Math.Log x / Math.Log base'
            let lo = int (Math.Ceiling(logBase domainMin - epsilon))
            let hi = int (Math.Floor(logBase domainMax + epsilon))
            [ for i in lo .. hi -> Math.Pow(base', float i) ]

    /// Ticks at round values (1, 2, or 5 times a power of ten) inside the domain.
    /// The count is a target: the result usually has a few more or fewer. Log scales tick at powers.
    let roundTicks scale count =
        match scale with
        | Log _ -> ticks scale count
        | Linear((first, last), _) ->
            let domainMin, domainMax = min first last, max first last
            let roughStep = (domainMax - domainMin) / float (max 1 count)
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
                // Rounding removes noise such as 0.30000000000000004.
                let decimals = Math.Clamp(1 - int (Math.Floor(Math.Log10 step)), 0, 15)
                [ for index in 0 .. int (highest - lowest) -> Math.Round((lowest + float index) * step, decimals) ]

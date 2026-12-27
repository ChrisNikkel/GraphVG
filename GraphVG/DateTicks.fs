namespace GraphVG

open System
open System.Globalization

/// Dates on a numeric axis: conversion to axis values, and ticks on calendar boundaries.
module internal DateTicks =

    let private epoch = DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)

    // Leaves room for stepping past the last tick without leaving the range of DateTime.
    let private firstDate = DateTime(1, 1, 1)
    let private lastDate = DateTime(9900, 1, 1)

    /// Days since 1970-01-01. The time zone is ignored: the clock reading is what is plotted.
    let toValue (date : DateTime) =
        (DateTime.SpecifyKind(date, DateTimeKind.Unspecified) - epoch).TotalDays

    let ofValue (value : float) =
        let days = value |> max (toValue firstDate) |> min (toValue lastDate)
        // Whole milliseconds, so floating point noise cannot turn midnight into 23:59.
        epoch.AddMilliseconds(Math.Round(days * 86400000.0))

    type private Step =
        | Seconds of int
        | Minutes of int
        | Hours of int
        | Days of int
        | Weeks
        | Months of int
        | Years of int

    let private approximateDays = function
        | Seconds count -> float count / 86400.0
        | Minutes count -> float count / 1440.0
        | Hours count -> float count / 24.0
        | Days count -> float count
        | Weeks -> 7.0
        | Months count -> float count * 30.44
        | Years count -> float count * 365.25

    let private steps =
        [
            yield! [ 1; 5; 15; 30 ] |> List.map Seconds
            yield! [ 1; 5; 15; 30 ] |> List.map Minutes
            yield! [ 1; 3; 6; 12 ] |> List.map Hours
            yield! [ 1; 2 ] |> List.map Days
            Weeks
            yield! [ 1; 3; 6 ] |> List.map Months
            yield! [ 1; 2; 5; 10; 20; 50; 100; 200; 500; 1000; 2000 ] |> List.map Years
        ]

    /// The step whose tick count comes closest, as a ratio, to the target.
    let private chooseStep target (first, last) =
        let safeTarget = max 1 (min Scale.maximumTickCount target)
        let spanDays = last - first
        let idealDays = spanDays / float safeTarget
        let boundedSteps =
            steps |> List.filter (fun step -> spanDays / approximateDays step <= float Scale.maximumTickCount)
        let candidates = if boundedSteps.IsEmpty then [ List.last steps ] else boundedSteps
        candidates |> List.minBy (fun step -> abs (Math.Log(approximateDays step / idealDays)))

    let private startOf step (date : DateTime) =
        let floorTicks (unit : TimeSpan) = DateTime(date.Ticks / unit.Ticks * unit.Ticks)
        match step with
        | Seconds count -> floorTicks (TimeSpan.FromSeconds(float count))
        | Minutes count -> floorTicks (TimeSpan.FromMinutes(float count))
        | Hours count -> floorTicks (TimeSpan.FromHours(float count))
        | Days count -> floorTicks (TimeSpan.FromDays(float count))
        | Weeks -> floorTicks (TimeSpan.FromDays 7.0) // 0001-01-01 was a Monday, so weeks start on Monday
        | Months count -> DateTime(date.Year, (date.Month - 1) / count * count + 1, 1)
        | Years count -> DateTime(max 1 (date.Year / count * count), 1, 1)

    let private advance step (date : DateTime) =
        match step with
        | Seconds count -> date.AddSeconds(float count)
        | Minutes count -> date.AddMinutes(float count)
        | Hours count -> date.AddHours(float count)
        | Days count -> date.AddDays(float count)
        | Weeks -> date.AddDays 7.0
        | Months count -> date.AddMonths count
        | Years count -> DateTime(min 9999 (date.Year / count * count + count), 1, 1)

    let private isUsable (first, last) =
        Double.IsFinite first && Double.IsFinite last && last > first

    /// Ticks on calendar boundaries inside the domain, aiming for roughly the target count.
    let ticks target (domainStart, domainEnd) =
        let first, last = min domainStart domainEnd, max domainStart domainEnd
        if not (isUsable (first, last)) then []
        else
            let step = chooseStep target (first, last)
            let limit = min last (toValue lastDate)
            startOf step (ofValue first)
            |> List.unfold (fun date ->
                let value = toValue date
                if value > limit then None else Some (value, advance step date))
            |> List.filter (fun value -> value >= first)

    /// Labels a tick as precisely as the spacing between ticks needs.
    let format target (domainStart, domainEnd) value =
        let first, last = min domainStart domainEnd, max domainStart domainEnd
        let date = ofValue value
        let pattern =
            if not (isUsable (first, last)) then "yyyy-MM-dd"
            else
                match chooseStep target (first, last) with
                | Seconds _ -> "HH:mm:ss"
                | Minutes _ | Hours _ when date.TimeOfDay = TimeSpan.Zero -> "MMM d"
                | Minutes _ | Hours _ -> "HH:mm"
                | Days _ | Weeks -> "MMM d"
                | Months _ -> "MMM yyyy"
                | Years _ -> "yyyy"
        date.ToString(pattern, CultureInfo.InvariantCulture)

namespace GraphVG

open System
open System.Globalization
open CommonMath

/// Calendar grid geometry for daily time-series heatmaps (Monday = 0 .. Sunday = 6).
module internal CalendarLayout =

    type CalendarSpan =
        {
            MinDate : DateTime
            MaxDate : DateTime
            StartMonday : DateTime
            WeekCount : int
            ValueByDate : Map<DateTime, float>
        }

    /// Day of week with Monday = 0 through Sunday = 6.
    let dayOfWeekIndex (date : DateTime) =
        (int date.DayOfWeek + 6) % 7

    let dayOfWeekLabels : (float * string) list =
        [
            0.0, "Mon"
            1.0, "Tue"
            2.0, "Wed"
            3.0, "Thu"
            4.0, "Fri"
            5.0, "Sat"
            6.0, "Sun"
        ]

    /// Monday of the calendar week containing the given date.
    let startMondayOf (date : DateTime) =
        date.Date.AddDays(float -(dayOfWeekIndex date))

    /// Zero-based week column index relative to the starting Monday.
    let weekColumn (startMonday : DateTime) (date : DateTime) =
        int (Math.Floor((date.Date - startMonday).TotalDays / 7.0))

    let maximumSpanDays = 3660

    let span (entries : (DateTime * float) list) : CalendarSpan option =
        let finiteEntries =
            entries
            |> List.choose (fun (date, value) ->
                if Double.IsFinite value then Some (date.Date, value)
                else None)
        match finiteEntries with
        | [] -> None
        | _ ->
            let dates = finiteEntries |> List.map fst
            let rawMinDate = List.min dates
            let maxDate = List.max dates
            let minDate =
                if (maxDate - rawMinDate).TotalDays > float maximumSpanDays then
                    maxDate.AddDays(float -maximumSpanDays)
                else rawMinDate
            let startMonday = startMondayOf minDate
            let weeks = weekColumn startMonday maxDate + 1
            let boundedEntries = finiteEntries |> List.filter (fun (date, _) -> date >= minDate)
            Some
                {
                    MinDate = minDate
                    MaxDate = maxDate
                    StartMonday = startMonday
                    WeekCount = weeks
                    ValueByDate = Map.ofList boundedEntries
                }

    let allDays (calendar : CalendarSpan) : DateTime list =
        let totalDays =
            int (min (float maximumSpanDays) (max 0.0 (calendar.MaxDate - calendar.MinDate).TotalDays))
        [ for offset in 0 .. totalDays -> calendar.MinDate.AddDays(float offset) ]

    /// Month abbreviations placed at the first week column of each month in the span.
    let monthTicks (calendar : CalendarSpan) : (float * string) list =
        let firstOfMonths =
            allDays calendar
            |> List.groupBy (fun date -> date.Year, date.Month)
            |> List.map (fun (_, monthDays) ->
                let firstDay = List.head monthDays
                weekColumn calendar.StartMonday firstDay, firstDay.ToString("MMM", CultureInfo.InvariantCulture))
        // If two months fall in the same first week (e.g., starting on Jan 31), keep the new month to avoid overlap.
        firstOfMonths
        |> List.fold (fun accumulated (column, label) ->
            match accumulated with
            | (previousColumn, _) :: rest when previousColumn = column -> (column, label) :: rest
            | _ -> (column, label) :: accumulated) []
        |> List.rev
        |> List.map (fun (column, label) -> float column, label)

    /// Plot size proportional to week columns by 7 day rows so cells render as squares.
    let preferredSize (weekCount : int) =
        let weeks = max 1 weekCount
        if weeks >= 7 then canvasSize, canvasSize * 7.0 / float weeks
        else canvasSize * float weeks / 7.0, canvasSize

    let pointsOf (entries : (DateTime * float) list) : (float * float) list =
        match span entries with
        | None -> []
        | Some calendar ->
            entries
            |> List.choose (fun (date, value) ->
                if Double.IsFinite value && date.Date >= calendar.MinDate && date.Date <= calendar.MaxDate then
                    Some (float (weekColumn calendar.StartMonday date), float (dayOfWeekIndex date))
                else None)

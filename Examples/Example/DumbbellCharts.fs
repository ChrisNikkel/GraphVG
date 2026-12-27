module DumbbellCharts

open GraphVG

// Fictional pass rates by subject before and after a tutoring intervention.
let tutoringGraph =
    Series.dumbbell [
        1.0, 58.0, 74.0   // Mathematics
        2.0, 63.0, 81.0   // Science
        3.0, 71.0, 79.0   // History
        4.0, 55.0, 88.0   // English
        5.0, 68.0, 85.0   // Computing
    ]
    |> Series.withLabel "Pass rate (%)"
    |> Graph.createWithSeries
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Pass Rates Before and After Tutoring"

// Fictional average commute time (minutes) — morning vs evening peak by city district.
let commuteGraph =
    Series.dumbbell [
        1.0, 22.0, 41.0   // North
        2.0, 18.0, 35.0   // South
        3.0, 31.0, 52.0   // East
        4.0, 26.0, 48.0   // West
        5.0, 14.0, 28.0   // Central
        6.0, 37.0, 61.0   // Outer Ring
    ]
    |> Series.withLabel "Commute (min)"
    |> Graph.createWithSeries
    |> Graph.withTheme Theme.midnight
    |> Graph.withTitle "Morning vs Evening Commute by District"

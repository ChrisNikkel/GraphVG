module PolarCharts

open GraphVG

// Fictional athletic combine results for two teams across six performance categories.
// Values are normalised scores on a 0–100 scale invented for this example.
let radarChartGraph =
    let axes = [ "Speed"; "Endurance"; "Strength"; "Agility"; "Reaction"; "Power" ]

    let teamAlpha =
        {
            Axes = axes
            Values = [ 88.0; 72.0; 65.0; 91.0; 78.0; 60.0 ]
        }

    let teamBeta =
        {
            Axes = axes
            Values = [ 64.0; 85.0; 80.0; 70.0; 68.0; 88.0 ]
        }

    RadarChart.create [ teamAlpha; teamBeta ]
    |> RadarChart.withTheme Theme.editorial
    |> RadarChart.withTitle "Athletic Combine — Team Alpha vs Team Beta"
    |> RadarChart.withLabels [ "Team Alpha"; "Team Beta" ]
    |> RadarChart.withRingCount 5

// Fictional regional sales breakdown for Q1.
// Values are invented revenue figures (in millions) for illustration.
let pieChartGraph =
    PieChart.create [
        "North",  4.2
        "South",  2.8
        "East",   3.5
        "West",   5.1
        "Central",1.9
    ]
    |> PieChart.withTheme Theme.editorial
    |> PieChart.withTitle "Q1 Regional Sales (Fictional)"

let donutChartGraph =
    PieChart.create [
        "North",  4.2
        "South",  2.8
        "East",   3.5
        "West",   5.1
        "Central",1.9
    ]
    |> PieChart.withInnerRadius 0.55
    |> PieChart.withTheme Theme.editorial
    |> PieChart.withTitle "Q1 Regional Sales — Donut (Fictional)"

// Fictional coastal weather station wind rose — stacked sectors by wind speed band.
let windRoseGraph =
    let directions = [ "N"; "NE"; "E"; "SE"; "S"; "SW"; "W"; "NW" ]
    let lightWind = PolarSeries.rose [ 8.0; 5.0; 4.0; 6.0; 9.0; 12.0; 14.0; 11.0 ] |> PolarSeries.withLabel "5–10 kt"
    let moderateWind = PolarSeries.rose [ 6.0; 3.0; 2.0; 3.0; 5.0; 11.0; 15.0; 9.0 ] |> PolarSeries.withLabel "10–20 kt"
    let strongWind = PolarSeries.rose [ 2.0; 1.0; 0.0; 1.0; 2.0; 6.0; 9.0; 4.0 ] |> PolarSeries.withLabel "20+ kt"
    PolarChart.create [ lightWind; moderateWind; strongWind ]
    |> PolarChart.withSectorLabels directions
    |> PolarChart.withTheme Theme.editorial
    |> PolarChart.withTitle "Coastal Wind Rose (% of Observations)"

// Fictional directional antenna gain pattern — polar area curve plus measured sample points.
let polarAntennaGraph =
    let curvePts =
        [ for deg in 0 .. 10 .. 350 ->
            let rad = float deg * System.Math.PI / 180.0
            let gain = 0.25 + 0.75 * abs (System.Math.Cos rad) ** 1.5
            float deg, gain * 10.0 ]
    let measuredPts =
        [ for deg in 0 .. 30 .. 330 ->
            let rad = float deg * System.Math.PI / 180.0
            let gain = 0.25 + 0.75 * abs (System.Math.Cos rad) ** 1.5 + 0.04 * System.Math.Sin(3.0 * rad)
            float deg, gain * 10.0 ]
    let pattern = PolarSeries.area curvePts |> PolarSeries.withLabel "Model (dB)"
    let samples = PolarSeries.scatter measuredPts |> PolarSeries.withLabel "Measured" |> PolarSeries.withPointRadius 5.0
    PolarChart.create [ pattern; samples ]
    |> PolarChart.withTheme Theme.midnight
    |> PolarChart.withTitle "Directional Antenna Gain Pattern"

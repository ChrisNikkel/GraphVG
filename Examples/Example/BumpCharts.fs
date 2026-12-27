module BumpCharts

open GraphVG

// Fictional regional sales rankings across five quarters.
let salesRankGraph =
    let teams =
        [ "North",  [ 1.0, 2.0; 2.0, 1.0; 3.0, 3.0; 4.0, 2.0; 5.0, 1.0 ]
          "South",  [ 1.0, 1.0; 2.0, 3.0; 3.0, 1.0; 4.0, 4.0; 5.0, 3.0 ]
          "East",   [ 1.0, 4.0; 2.0, 2.0; 3.0, 2.0; 4.0, 1.0; 5.0, 2.0 ]
          "West",   [ 1.0, 3.0; 2.0, 4.0; 3.0, 4.0; 4.0, 3.0; 5.0, 4.0 ]
          "Central",[ 1.0, 5.0; 2.0, 5.0; 3.0, 5.0; 4.0, 5.0; 5.0, 5.0 ] ]
    let series =
        teams
        |> List.map (fun (label, pts) ->
            Series.bumpLine pts
            |> Series.withLabel label
            |> Series.withPointRadius (CommonMath.canvasSize * 0.008))
    Graph.create series (0.5, 5.5) (0.5, 5.5)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Regional Sales Rankings by Quarter"
    |> Graph.withLegend (Legend.create LegendRight)

// Fictional programming language popularity rankings over six years.
let langRankGraph =
    let langs =
        [ "Rust",   [ 2019.0, 5.0; 2020.0, 4.0; 2021.0, 3.0; 2022.0, 2.0; 2023.0, 2.0; 2024.0, 1.0 ]
          "Python", [ 2019.0, 1.0; 2020.0, 1.0; 2021.0, 1.0; 2022.0, 1.0; 2023.0, 1.0; 2024.0, 2.0 ]
          "Go",     [ 2019.0, 3.0; 2020.0, 3.0; 2021.0, 2.0; 2022.0, 3.0; 2023.0, 3.0; 2024.0, 3.0 ]
          "Kotlin", [ 2019.0, 4.0; 2020.0, 2.0; 2021.0, 4.0; 2022.0, 4.0; 2023.0, 4.0; 2024.0, 4.0 ]
          "Julia",  [ 2019.0, 2.0; 2020.0, 5.0; 2021.0, 5.0; 2022.0, 5.0; 2023.0, 5.0; 2024.0, 5.0 ] ]
    let series =
        langs
        |> List.map (fun (label, pts) ->
            Series.bumpLine pts
            |> Series.withLabel label
            |> Series.withPointRadius (CommonMath.canvasSize * 0.008)
            |> Series.withStrokeWidth (CommonMath.canvasSize * 0.003))
    Graph.create series (2018.5, 2024.5) (0.5, 5.5)
    |> Graph.withTheme Theme.midnight
    |> Graph.withTitle "Fictional Language Popularity Rankings 2019–2024"
    |> Graph.withLegend (Legend.create LegendRight)

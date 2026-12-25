module StackedBarCharts

open GraphVG

// Fictional quarterly revenue by product line.
let revenueGraph =
    let software =
        Series.stackedBar [ 1.0, 120.0; 2.0, 145.0; 3.0, 132.0; 4.0, 167.0 ]
        |> Series.withLabel "Software"
    let services =
        Series.stackedBar [ 1.0, 85.0; 2.0, 92.0; 3.0, 78.0; 4.0, 95.0 ]
        |> Series.withLabel "Services"
    let hardware =
        Series.stackedBar [ 1.0, 45.0; 2.0, 51.0; 3.0, 38.0; 4.0, 62.0 ]
        |> Series.withLabel "Hardware"
    Graph.createWithSeries software
    |> Graph.addSeries services
    |> Graph.addSeries hardware
    |> Graph.withXCategories [ "Q1"; "Q2"; "Q3"; "Q4" ]
    |> Graph.withTheme Theme.light
    |> Graph.withTitle "Quarterly Revenue by Product Line"
    |> Graph.withLegend (Legend.create LegendTop)

// Normalized stacked bar — energy mix of fictional countries (% share).
let energyMixGraph =
    let fossil =
        Series.normalizedStackedBar [ 1.0, 68.0; 2.0, 52.0; 3.0, 41.0; 4.0, 29.0; 5.0, 75.0 ]
        |> Series.withLabel "Fossil"
    let nuclear =
        Series.normalizedStackedBar [ 1.0, 12.0; 2.0, 28.0; 3.0, 8.0; 4.0, 18.0; 5.0, 4.0 ]
        |> Series.withLabel "Nuclear"
    let renewable =
        Series.normalizedStackedBar [ 1.0, 20.0; 2.0, 20.0; 3.0, 51.0; 4.0, 53.0; 5.0, 21.0 ]
        |> Series.withLabel "Renewable"
    Graph.createWithSeries fossil
    |> Graph.addSeries nuclear
    |> Graph.addSeries renewable
    |> Graph.withXCategories [ "Arden"; "Belmora"; "Corvia"; "Dalmar"; "Estara" ]
    |> Graph.withTheme Theme.dark
    |> Graph.withTitle "Energy Mix by Country (% share)"
    |> Graph.withLegend (Legend.create LegendTop)

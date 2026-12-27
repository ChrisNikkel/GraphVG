module LollipopCharts

open GraphVG

// Fictional quarterly customer satisfaction scores by department.
let satisfactionGraph =
    Series.byCategory [ 87.0; 74.0; 91.0; 68.0; 83.0; 95.0 ]
    |> Series.lollipop
    |> Series.withLabel "Score"
    |> Graph.createWithSeries
    |> Graph.withXCategories [ "Billing"; "Sales"; "Support"; "Shipping"; "Returns"; "Repairs" ]
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Customer Satisfaction by Department"

// Fictional average monthly rainfall — horizontal lollipop variant.
let rainfallGraph =
    Series.byRow [ 62.0; 54.0; 71.0; 88.0; 113.0; 97.0; 45.0; 38.0; 51.0; 73.0; 90.0; 68.0 ]
    |> Series.horizontalLollipop
    |> Series.withLabel "Rainfall (mm)"
    |> Graph.createWithSeries
    |> Graph.withYCategories [ "Jan"; "Feb"; "Mar"; "Apr"; "May"; "Jun"; "Jul"; "Aug"; "Sep"; "Oct"; "Nov"; "Dec" ]
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Average Monthly Rainfall"

// Two overlaid lollipop series — prior year vs current year scores.
let comparisonGraph =
    let prior =
        Series.lollipop [ 1.0, 78.0; 2.0, 82.0; 3.0, 71.0; 4.0, 88.0; 5.0, 65.0 ]
        |> Series.withLabel "2023"
        |> Series.withOpacity 0.5
    let current =
        Series.lollipop [ 1.0, 85.0; 2.0, 79.0; 3.0, 90.0; 4.0, 83.0; 5.0, 76.0 ]
        |> Series.withLabel "2024"
    Graph.create [ prior; current ] (0.5, 5.5) (0.0, 100.0)
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Scores 2023 vs 2024"
    |> Graph.withLegend (Legend.create LegendTop)

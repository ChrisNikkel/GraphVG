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
    |> Graph.withTheme Theme.editorial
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
    |> Graph.withTheme Theme.midnight
    |> Graph.withTitle "Energy Mix by Country (% share)"
    |> Graph.withLegend (Legend.create LegendTop)

// Fictional employee survey results — diverging horizontal stacked bars centered at zero.
let divergingSurveyGraph =
    let formatPct value = sprintf "%.0f%%" (abs value)
    let stronglyDisagree =
        Series.byRow [ -14.0; -6.0; -22.0; -9.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Strongly Disagree"
        |> Series.withValueLabelFormat formatPct
    let disagree =
        Series.byRow [ -18.0; -12.0; -25.0; -15.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Disagree"
        |> Series.withValueLabelFormat formatPct
    let agree =
        Series.byRow [ 40.0; 46.0; 33.0; 44.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Agree"
        |> Series.withValueLabelFormat formatPct
    let stronglyAgree =
        Series.byRow [ 28.0; 36.0; 20.0; 32.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Strongly Agree"
        |> Series.withValueLabelFormat formatPct
    Graph.createWithSeries stronglyDisagree
    |> Graph.addSeries disagree
    |> Graph.addSeries agree
    |> Graph.addSeries stronglyAgree
    |> Graph.withYCategories [ "Tooling"; "Mentorship"; "Meetings"; "Work-Life" ]
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Team Survey Sentiment (%)"
    |> Graph.withDescription "Diverging horizontal stacked bar chart of fictional team survey sentiment across four categories."
    |> Graph.withLegend (Legend.create LegendTop)

// Fictional quarterly support tickets by channel — horizontal stacked bars with value labels.
let horizontalChannelGraph =
    let email =
        Series.byRow [ 48.0; 52.0; 41.0; 60.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Email"
        |> Series.withValueLabels
    let chat =
        Series.byRow [ 65.0; 74.0; 82.0; 90.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Chat"
        |> Series.withValueLabels
    let phone =
        Series.byRow [ 24.0; 19.0; 22.0; 18.0 ]
        |> Series.horizontalStackedBar
        |> Series.withLabel "Phone"
        |> Series.withValueLabels
    Graph.createWithSeries email
    |> Graph.addSeries chat
    |> Graph.addSeries phone
    |> Graph.withYCategories [ "North"; "South"; "East"; "West" ]
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Support Tickets by Region and Channel"
    |> Graph.withLegend (Legend.create LegendTop)

module SlopeCharts

open GraphVG

// Fictional employee satisfaction scores before and after a workplace initiative.
let satisfactionGraph =
    SlopeChart.create [
        { Label = "Engineering"; Left = 62.0; Right = 78.0 }
        { Label = "Sales";       Left = 71.0; Right = 69.0 }
        { Label = "Design";      Left = 55.0; Right = 83.0 }
        { Label = "Support";     Left = 48.0; Right = 74.0 }
        { Label = "Marketing";   Left = 67.0; Right = 72.0 }
        { Label = "Finance";     Left = 73.0; Right = 65.0 }
    ]
    |> SlopeChart.withLeftLabel "Before"
    |> SlopeChart.withRightLabel "After"
    |> SlopeChart.withTheme Theme.editorial
    |> SlopeChart.withTitle "Employee Satisfaction Before and After Initiative"

// Fictional country rankings by renewable energy share — 2015 vs 2024.
let energyRankGraph =
    SlopeChart.create [
        { Label = "Norway";      Left = 69.0; Right = 82.0 }
        { Label = "Iceland";     Left = 85.0; Right = 91.0 }
        { Label = "Germany";     Left = 31.0; Right = 58.0 }
        { Label = "France";      Left = 19.0; Right = 27.0 }
        { Label = "USA";         Left = 14.0; Right = 22.0 }
        { Label = "Japan";       Left = 12.0; Right = 24.0 }
        { Label = "Australia";   Left = 16.0; Right = 35.0 }
    ]
    |> SlopeChart.withLeftLabel "2015"
    |> SlopeChart.withRightLabel "2024"
    |> SlopeChart.withTheme Theme.midnight
    |> SlopeChart.withTitle "Renewable Energy Share (%) — 2015 vs 2024"

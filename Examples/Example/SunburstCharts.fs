module SunburstCharts

open GraphVG

// Fictional company headcount by department and team.
let headcountGraph =
    Series.sunburst [
        { Label = "Engineering"; Value = 0.0; Parent = None }
        { Label = "Frontend";    Value = 18.0; Parent = Some "Engineering" }
        { Label = "Backend";     Value = 24.0; Parent = Some "Engineering" }
        { Label = "DevOps";      Value = 8.0;  Parent = Some "Engineering" }
        { Label = "Product";     Value = 0.0;  Parent = None }
        { Label = "Design";      Value = 12.0; Parent = Some "Product" }
        { Label = "Research";    Value = 9.0;  Parent = Some "Product" }
        { Label = "Analytics";   Value = 15.0; Parent = Some "Product" }
        { Label = "Marketing";   Value = 0.0;  Parent = None }
        { Label = "Brand";       Value = 10.0; Parent = Some "Marketing" }
        { Label = "Growth";      Value = 14.0; Parent = Some "Marketing" }
        { Label = "Content";     Value = 8.0;  Parent = Some "Marketing" }
    ]
    |> Graph.createWithSeries
    |> Graph.withTheme Theme.editorial
    |> Graph.withTitle "Company Headcount by Department"

// Fictional energy production mix by source category and technology (dark theme).
let energyGraph =
    Series.sunburst [
        { Label = "Fossil";    Value = 0.0;  Parent = None }
        { Label = "Coal";      Value = 25.0; Parent = Some "Fossil" }
        { Label = "Gas";       Value = 32.0; Parent = Some "Fossil" }
        { Label = "Oil";       Value = 18.0; Parent = Some "Fossil" }
        { Label = "Renewable"; Value = 0.0;  Parent = None }
        { Label = "Solar";     Value = 22.0; Parent = Some "Renewable" }
        { Label = "Wind";      Value = 28.0; Parent = Some "Renewable" }
        { Label = "Hydro";     Value = 15.0; Parent = Some "Renewable" }
        { Label = "Nuclear";   Value = 20.0; Parent = None }
    ]
    |> Graph.createWithSeries
    |> Graph.withTheme Theme.midnight
    |> Graph.withTitle "Energy Production by Source"

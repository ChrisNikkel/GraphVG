module DiagramCharts

open GraphVG

// Fictional municipal energy flow — multi-stage Sankey diagram with skip-layer links.
let sankeyEnergyGraph =
    let flows =
        [
            "Solar", "Grid", 34.0
            "Wind", "Grid", 28.0
            "Natural Gas", "Grid", 38.0
            "Natural Gas", "Heating", 24.0
            "Grid", "Residential", 42.0
            "Grid", "Commercial", 36.0
            "Grid", "Transit", 14.0
            "Grid", "Losses", 8.0
            "Heating", "Residential", 16.0
            "Heating", "Commercial", 8.0
        ]
    SankeyChart.create flows
    |> SankeyChart.withTheme Theme.editorial
    |> SankeyChart.withTitle "City Energy Flow (GWh)"

// Fictional engineering organization tree — hierarchical top-down layout.
let treeOrgGraph =
    let edges =
        [
            "VP Engineering", "Platform"
            "VP Engineering", "Product"
            "VP Engineering", "Data"
            "Platform", "Infra"
            "Platform", "Security"
            "Platform", "DevEx"
            "Product", "Web"
            "Product", "Mobile"
            "Data", "Analytics"
            "Data", "ML Ops"
        ]
    TreeChart.ofEdges edges
    |> TreeChart.withOrientation TopDown
    |> TreeChart.withTheme Theme.editorial
    |> TreeChart.withTitle "Engineering Organization Tree"

// Fictional radial taxonomy tree on dark theme.
let treeRadialGraph =
    let edges =
        [
            "Charts", "XY"
            "Charts", "Polar"
            "Charts", "Hierarchy"
            "XY", "Line"
            "XY", "Bar"
            "XY", "Contour"
            "Polar", "Radar"
            "Polar", "Rose"
            "Hierarchy", "Treemap"
            "Hierarchy", "Sunburst"
            "Hierarchy", "Sankey"
        ]
    TreeChart.ofEdges edges
    |> TreeChart.withOrientation Radial
    |> TreeChart.withTheme Theme.midnight
    |> TreeChart.withTitle "Chart Taxonomy (Radial Tree)"

// Fictional microservice dependency graph — force-directed network with grouped nodes.
let networkServicesGraph =
    let node id group weight =
        {
            Id = id
            Label = id
            Group = Some group
            Weight = weight
        }
    let edge s t w =
        {
            Source = s
            Target = t
            Weight = w
        }
    let nodes =
        [
            node "Gateway" "Edge" 4.0
            node "Auth" "Core" 3.0
            node "Users" "Core" 2.5
            node "Orders" "Commerce" 3.5
            node "Payments" "Commerce" 3.0
            node "Inventory" "Commerce" 2.0
            node "Search" "Discovery" 2.5
            node "Catalog" "Discovery" 3.0
            node "Notify" "Core" 1.5
        ]
    let edges =
        [
            edge "Gateway" "Auth" 3.0
            edge "Gateway" "Orders" 3.0
            edge "Gateway" "Search" 2.5
            edge "Gateway" "Catalog" 2.0
            edge "Auth" "Users" 2.5
            edge "Orders" "Payments" 3.0
            edge "Orders" "Inventory" 2.5
            edge "Orders" "Notify" 1.5
            edge "Orders" "Users" 1.5
            edge "Search" "Catalog" 3.0
            edge "Inventory" "Catalog" 2.0
            edge "Payments" "Notify" 1.5
        ]
    NetworkChart.create nodes edges
    |> NetworkChart.withLayout ForceDirected
    |> NetworkChart.withTheme Theme.editorial
    |> NetworkChart.withTitle "Service Dependency Network"

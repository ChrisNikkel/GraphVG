module GalleryModel

open System
open System.IO
open System.Text.RegularExpressions
open GraphVG

type ExampleCategory =
    | LineAndArea
    | BarAndBullet
    | ComparisonAndRanking
    | Distributions
    | ScatterAndDensity
    | PartToWholeAndFlow
    | AxesScalesAndSubplots
    | MathPlots
    | Themes

type CategoryInfo =
    {
        Category : ExampleCategory
        Slug : string
        Name : string
        Description : string
    }

let allCategories =
    [
        {
            Category = LineAndArea
            Slug = "line-area"
            Name = "Line & Area"
            Description = "Line styles, step lines, confidence bands, stacked areas, and streamgraphs."
        }
        {
            Category = BarAndBullet
            Slug = "bar-bullet"
            Name = "Bar & Bullet"
            Description = "Grouped, horizontal, stacked, normalized, diverging bars, waterfalls, and bullet KPIs."
        }
        {
            Category = ComparisonAndRanking
            Slug = "comparison-ranking"
            Name = "Comparison & Ranking"
            Description = "Lollipops, dumbbells, bump charts, slope charts, and multi-axis radar comparisons."
        }
        {
            Category = Distributions
            Slug = "distributions"
            Name = "Distributions"
            Description = "Histograms, box plots, violin plots, ridgeline density curves, and strip plots."
        }
        {
            Category = ScatterAndDensity
            Slug = "scatter-density"
            Name = "Scatter & 2D Density"
            Description = "Interactive SVG tooltips, area-scaled bubbles, heatmaps, calendar heatmaps, and hexbins."
        }
        {
            Category = PartToWholeAndFlow
            Slug = "part-to-whole"
            Name = "Part-to-Whole & Flow"
            Description = "Pie and donut charts, sunburst hierarchies, squarified treemaps, funnels, and parallel sets."
        }
        {
            Category = AxesScalesAndSubplots
            Slug = "axes-subplots"
            Name = "Axes, Scales & Subplots"
            Description = "Centered axes, custom tick styling, calendar dates, log scales, dual Y axes, and subplot grids."
        }
        {
            Category = MathPlots
            Slug = "math-plots"
            Name = "Math Plots"
            Description = "Symbolic expression parsing, asymptote discontinuity breaks, and automatic derivatives."
        }
        {
            Category = Themes
            Slug = "themes"
            Name = "Themes"
            Description = "Modern editorial, dark, colorblind-safe, and classic retro palettes ready to apply to any chart."
        }
    ]

let categoryInfo category =
    allCategories |> List.find (fun info -> info.Category = category)

type ExampleChart =
    | StandardGraph of Graph
    | RadarExample of RadarChart
    | PieExample of PieChart
    | SlopeExample of SlopeChart
    | PolarExample of PolarChart
    | SankeyExample of SankeyChart
    | TreeExample of TreeChart
    | NetworkExample of NetworkChart

type VariantGroup =
    | ThemeGroup
    | VariationGroup

type ExampleVariant =
    {
        Label : string
        Group : VariantGroup
        CodeSnippet : string
        Svg : string
    }

type SourceSnippet =
    {
        FileName : string
        StartLine : int
        Code : string
    }

type ExamplePage =
    {
        FileName : string
        Title : string
        Description : string
        Category : ExampleCategory
        SourceFile : string
        BindingName : string
        Chart : ExampleChart
    }

let renderChart chart =
    match chart with
    | StandardGraph graph -> GraphVG.toSvg graph
    | RadarExample radar -> RadarChart.toSvg radar
    | PieExample pie -> PieChart.toSvg pie
    | SlopeExample slope -> SlopeChart.toSvg slope
    | PolarExample polar -> PolarChart.toSvg polar
    | SankeyExample sankey -> SankeyChart.toSvg sankey
    | TreeExample tree -> TreeChart.toSvg tree
    | NetworkExample network -> NetworkChart.toSvg network

let private applyTheme theme chart =
    match chart with
    | StandardGraph graph -> StandardGraph (Graph.withTheme theme graph)
    | RadarExample radar -> RadarExample (RadarChart.withTheme theme radar)
    | PieExample pie -> PieExample (PieChart.withTheme theme pie)
    | SlopeExample slope -> SlopeExample (SlopeChart.withTheme theme slope)
    | PolarExample polar -> PolarExample (PolarChart.withTheme theme polar)
    | SankeyExample sankey -> SankeyExample (SankeyChart.withTheme theme sankey)
    | TreeExample tree -> TreeExample (TreeChart.withTheme theme tree)
    | NetworkExample network -> NetworkExample (NetworkChart.withTheme theme network)

let private themeCallPrefix chart =
    match chart with
    | StandardGraph _ -> "|> Graph.withTheme "
    | RadarExample _ -> "|> RadarChart.withTheme "
    | PieExample _ -> "|> PieChart.withTheme "
    | SlopeExample _ -> "|> SlopeChart.withTheme "
    | PolarExample _ -> "|> PolarChart.withTheme "
    | SankeyExample _ -> "|> SankeyChart.withTheme "
    | TreeExample _ -> "|> TreeChart.withTheme "
    | NetworkExample _ -> "|> NetworkChart.withTheme "

let private isNonAxisKind kind =
    match kind with
    | Pie _
    | Sunburst _
    | Treemap _
    | Funnel _
    | ParallelSets _
    | Bullet _
    | CalendarHeatmap _ -> true
    | _ -> false

let private supportsValueLabels kind =
    match kind with
    | Bar
    | HorizontalBar
    | StackedBar
    | NormalizedStackedBar
    | HorizontalStackedBar
    | HorizontalNormalizedStackedBar
    | Histogram _
    | Heatmap _ -> true
    | _ -> false

let private supportsPointShape kind =
    match kind with
    | Scatter
    | StripPlot
    | HorizontalStripPlot
    | Lollipop
    | HorizontalLollipop -> true
    | _ -> false

let private rebuildStacked (graph : Graph) (updatedSeries : Series list) =
    match updatedSeries with
    | [] -> None
    | first :: rest ->
        let baseGraph =
            rest
            |> List.fold (fun acc series -> Graph.addSeries series acc) (Graph.createWithSeries first)
            |> Graph.withTheme graph.Theme
        let withTitle =
            graph.Title
            |> Option.map (fun title -> Graph.withTitle title baseGraph)
            |> Option.defaultValue baseGraph
        let withLegend =
            graph.Legend
            |> Option.map (fun legend -> Graph.withLegend legend withTitle)
            |> Option.defaultValue withTitle
        Some withLegend

let private graphVariations (graph : Graph) =
    let hasNonAxis = graph.Series |> List.exists (fun s -> isNonAxisKind s.Kind)
    let isSubplot =
        match graph.Layout with
        | Grid _ -> true
        | Single -> false

    let candidates =
        [
            if not hasNonAxis then
                match graph.Theme.GridPen with
                | Some _ ->
                    let noGridTheme = { graph.Theme with GridPen = None }
                    yield "No Grid", "|> Graph.withTheme { theme with GridPen = None }", Graph.withTheme noGridTheme graph
                | None ->
                    let gridPen = Theme.editorial.GridPen |> Option.defaultValue SharpVG.Pen.lightGray
                    let withGridTheme = Theme.withGridPen gridPen graph.Theme
                    yield "With Grid", "|> Graph.withTheme (Theme.withGridPen Pen.lightGray theme)", Graph.withTheme withGridTheme graph

            match graph.Legend with
            | Some legend ->
                if legend.Position <> LegendTop then
                    yield "Legend Top", "|> Graph.withLegend (Legend.create LegendTop)", Graph.withLegend (Legend.create LegendTop) graph
                if legend.Position <> LegendBottom then
                    yield "Legend Bottom", "|> Graph.withLegend (Legend.create LegendBottom)", Graph.withLegend (Legend.create LegendBottom) graph
                yield "Hide Legend", "|> Graph.withLegend (Legend.create LegendHidden)", { graph with Legend = None }
            | None -> ()

            if isSubplot then
                if graph.SharedAxes <> ShareY then
                    yield "Share Y Axis", "|> Graph.withSharedAxes ShareY", Graph.withSharedAxes ShareY graph
                if graph.SharedAxes <> ShareBoth then
                    yield "Share Both Axes", "|> Graph.withSharedAxes ShareBoth", Graph.withSharedAxes ShareBoth graph
                if graph.SharedAxes <> Independent then
                    yield "Independent Axes", "|> Graph.withSharedAxes Independent", Graph.withSharedAxes Independent graph

            if graph.Series |> List.exists (fun s -> match s.Kind with StepLine _ -> true | _ -> false) then
                for mode, label in [ After, "All After"; Before, "All Before"; Mid, "All Mid" ] do
                    let updated =
                        graph.Series
                        |> List.map (fun s ->
                            match s.Kind with
                            | StepLine _ -> Series.withStepMode mode s
                            | _ -> s)
                    yield label, sprintf "|> Series.withStepMode %A" mode, { graph with Series = updated }

            if graph.Series |> List.exists (fun s -> s.Kind = StackedArea) then
                let normalized =
                    graph.Series
                    |> List.map (fun s -> if s.Kind = StackedArea then { s with Kind = NormalizedStackedArea } else s)
                match rebuildStacked graph normalized with
                | Some rebuilt -> yield "Normalized 100%", "Series.normalizedStackedArea points", rebuilt
                | None -> ()

            if graph.Series |> List.exists (fun s -> s.Kind = StackedBar) then
                let normalized =
                    graph.Series
                    |> List.map (fun s -> if s.Kind = StackedBar then { s with Kind = NormalizedStackedBar } else s)
                match rebuildStacked graph normalized with
                | Some rebuilt -> yield "Normalized 100%", "Series.normalizedStackedBar points", rebuilt
                | None -> ()

            if graph.Series |> List.exists (fun s -> supportsValueLabels s.Kind) then
                let anyShown = graph.Series |> List.exists (fun s -> s.ValueLabels.IsSome)
                if anyShown then
                    let hidden = graph.Series |> List.map (fun s -> { s with ValueLabels = None })
                    yield "Hide Value Labels", "// omit Series.withValueLabels", { graph with Series = hidden }
                else
                    let shown =
                        graph.Series
                        |> List.map (fun s -> if supportsValueLabels s.Kind then Series.withValueLabels s else s)
                    yield "Value Labels", "|> Series.withValueLabels", { graph with Series = shown }

            if graph.Series |> List.exists (fun s -> supportsPointShape s.Kind && s.PointShape <> Diamond) then
                let diamonds =
                    graph.Series
                    |> List.map (fun s -> if supportsPointShape s.Kind then Series.withPointShape Diamond s else s)
                yield "Diamond Markers", "|> Series.withPointShape Diamond", { graph with Series = diamonds }

            if graph.Series |> List.exists (fun s -> match s.Kind with ParallelSets _ -> true | _ -> false) then
                let boldRibbons = graph.Series |> List.map (Series.withOpacity 0.85)
                yield "Bold Ribbons (0.85)", "|> Series.withOpacity 0.85", { graph with Series = boldRibbons }

            let supportsWide =
                not isSubplot
                && abs (graph.Width - graph.Height) < 1.0
                && not (graph.Series |> List.exists (fun s ->
                    match s.Kind with
                    | Pie _ | Sunburst _ | CalendarHeatmap _ -> true
                    | _ -> false))
            if supportsWide then
                yield "Wide 16:9", "|> Graph.withSize 1400.0 780.0", Graph.withSize 1400.0 780.0 graph
        ]

    candidates
    |> List.truncate 5
    |> List.map (fun (label, code, g) ->
        {
            Label = label
            Group = VariationGroup
            CodeSnippet = code
            Svg = GraphVG.toSvg g
        })

let private radarVariations (radar : RadarChart) =
    [
        if radar.RingCount <> 3 then
            yield
                {
                    Label = "3 Rings"
                    Group = VariationGroup
                    CodeSnippet = "|> RadarChart.withRingCount 3"
                    Svg = radar |> RadarChart.withRingCount 3 |> RadarChart.toSvg
                }
        if radar.RingCount <> 8 then
            yield
                {
                    Label = "8 Rings"
                    Group = VariationGroup
                    CodeSnippet = "|> RadarChart.withRingCount 8"
                    Svg = radar |> RadarChart.withRingCount 8 |> RadarChart.toSvg
                }
        if not radar.Labels.IsEmpty then
            yield
                {
                    Label = "No Legend"
                    Group = VariationGroup
                    CodeSnippet = "// omit RadarChart.withLabels"
                    Svg = { radar with Labels = [] } |> RadarChart.toSvg
                }
    ]

let private pieVariations (pie : PieChart) =
    [
        if pie.InnerRadius > 0.01 then
            yield
                {
                    Label = "Full Pie"
                    Group = VariationGroup
                    CodeSnippet = "|> PieChart.withInnerRadius 0.0"
                    Svg = pie |> PieChart.withInnerRadius 0.0 |> PieChart.toSvg
                }
        if abs (pie.InnerRadius - 0.50) > 0.1 then
            yield
                {
                    Label = "Donut (50%)"
                    Group = VariationGroup
                    CodeSnippet = "|> PieChart.withInnerRadius 0.50"
                    Svg = pie |> PieChart.withInnerRadius 0.50 |> PieChart.toSvg
                }
        yield
            {
                Label = "Thin Ring (75%)"
                Group = VariationGroup
                CodeSnippet = "|> PieChart.withInnerRadius 0.75"
                Svg = pie |> PieChart.withInnerRadius 0.75 |> PieChart.toSvg
            }
        yield
            {
                Label = "Rotated 90°"
                Group = VariationGroup
                CodeSnippet = "|> PieChart.withStartAngle (Math.PI / 2.0)"
                Svg = pie |> PieChart.withStartAngle (Math.PI / 2.0) |> PieChart.toSvg
            }
    ]

let private slopeVariations (slope : SlopeChart) =
    let swappedItems =
        slope.Items
        |> List.map (fun item ->
            {
                Label = item.Label
                Left = item.Right
                Right = item.Left
            })
    let swapped =
        {
            slope with
                Items = swappedItems
                LeftLabel = slope.RightLabel
                RightLabel = slope.LeftLabel
        }
    [
        {
            Label = "Swap Columns"
            Group = VariationGroup
            CodeSnippet = "// swap Left and Right columns"
            Svg = SlopeChart.toSvg swapped
        }
        {
            Label = "Larger Title"
            Group = VariationGroup
            CodeSnippet = "|> SlopeChart.withTitleFontSize 34.0"
            Svg = slope |> SlopeChart.withTitleFontSize 34.0 |> SlopeChart.toSvg
        }
    ]

let private polarVariations (polar : PolarChart) =
    [
        if polar.RingCount <> 3 then
            yield
                {
                    Label = "3 Rings"
                    Group = VariationGroup
                    CodeSnippet = "|> PolarChart.withRingCount 3"
                    Svg = polar |> PolarChart.withRingCount 3 |> PolarChart.toSvg
                }
        if polar.RingCount <> 8 then
            yield
                {
                    Label = "8 Rings"
                    Group = VariationGroup
                    CodeSnippet = "|> PolarChart.withRingCount 8"
                    Svg = polar |> PolarChart.withRingCount 8 |> PolarChart.toSvg
                }
    ]

let private sankeyVariations (sankey : SankeyChart) =
    [
        {
            Label = "Bold Ribbons (0.75)"
            Group = VariationGroup
            CodeSnippet = "|> SankeyChart.withLinkOpacity 0.75"
            Svg = sankey |> SankeyChart.withLinkOpacity 0.75 |> SankeyChart.toSvg
        }
        {
            Label = "Wide Nodes"
            Group = VariationGroup
            CodeSnippet = "|> SankeyChart.withNodeWidth 30.0"
            Svg = sankey |> SankeyChart.withNodeWidth 30.0 |> SankeyChart.toSvg
        }
    ]

let private treeVariations (tree : TreeChart) =
    [
        if tree.Orientation <> TopDown then
            yield
                {
                    Label = "Top-Down"
                    Group = VariationGroup
                    CodeSnippet = "|> TreeChart.withOrientation TopDown"
                    Svg = tree |> TreeChart.withOrientation TopDown |> TreeChart.toSvg
                }
        if tree.Orientation <> LeftRight then
            yield
                {
                    Label = "Left-Right"
                    Group = VariationGroup
                    CodeSnippet = "|> TreeChart.withOrientation LeftRight"
                    Svg = tree |> TreeChart.withOrientation LeftRight |> TreeChart.toSvg
                }
        if tree.Orientation <> Radial then
            yield
                {
                    Label = "Radial"
                    Group = VariationGroup
                    CodeSnippet = "|> TreeChart.withOrientation Radial"
                    Svg = tree |> TreeChart.withOrientation Radial |> TreeChart.toSvg
                }
    ]

let private networkVariations (network : NetworkChart) =
    [
        if network.Layout <> Circular then
            yield
                {
                    Label = "Circular Layout"
                    Group = VariationGroup
                    CodeSnippet = "|> NetworkChart.withLayout Circular"
                    Svg = network |> NetworkChart.withLayout Circular |> NetworkChart.toSvg
                }
        if network.Layout <> ForceDirected then
            yield
                {
                    Label = "Force-Directed"
                    Group = VariationGroup
                    CodeSnippet = "|> NetworkChart.withLayout ForceDirected"
                    Svg = network |> NetworkChart.withLayout ForceDirected |> NetworkChart.toSvg
                }
        yield
            {
                Label = if network.ShowLabels then "Hide Labels" else "Show Labels"
                Group = VariationGroup
                CodeSnippet = sprintf "|> NetworkChart.withShowLabels %b" (not network.ShowLabels)
                Svg = network |> NetworkChart.withShowLabels (not network.ShowLabels) |> NetworkChart.toSvg
            }
    ]

let variantsFor (page : ExamplePage) (defaultSvg : string) =
    let prefix = themeCallPrefix page.Chart
    let themePresets =
        [
            "Editorial", "Theme.editorial", Theme.editorial
            "Midnight", "Theme.midnight", Theme.midnight
            "Warm Paper", "Theme.warmPaper", Theme.warmPaper
            "Nord", "Theme.nord", Theme.nord
            "Okabe-Ito", "Theme.okabeIto", Theme.okabeIto
            "Rosé Pine", "Theme.rosePine", Theme.rosePine
            "Light", "Theme.light", Theme.light
            "Dark", "Theme.dark", Theme.dark
            "High Contrast", "Theme.highContrast", Theme.highContrast
            "Game Boy", "Theme.gameboyGreen", Theme.gameboyGreen
            "Commodore", "Theme.crispyCommodore", Theme.crispyCommodore
            "TI Hue", "Theme.tiHue", Theme.tiHue
            "NES", "Theme.nes", Theme.nes
            "Turtle", "Theme.turtle", Theme.turtle
        ]
    let defaultVariant =
        {
            Label = "Default"
            Group = ThemeGroup
            CodeSnippet = "// Original example"
            Svg = defaultSvg
        }
    let themeVariants =
        themePresets
        |> List.map (fun (label, codeName, theme) ->
            {
                Label = label
                Group = ThemeGroup
                CodeSnippet = prefix + codeName
                Svg = page.Chart |> applyTheme theme |> renderChart
            })
    let customVariations =
        match page.Chart with
        | StandardGraph graph -> graphVariations graph
        | RadarExample radar -> radarVariations radar
        | PieExample pie -> pieVariations pie
        | SlopeExample slope -> slopeVariations slope
        | PolarExample polar -> polarVariations polar
        | SankeyExample sankey -> sankeyVariations sankey
        | TreeExample tree -> treeVariations tree
        | NetworkExample network -> networkVariations network
    defaultVariant :: themeVariants @ customVariations

let private findExamplesSourceDir () =
    let candidates =
        [
            Path.Combine(Directory.GetCurrentDirectory(), "Examples", "Example")
            Directory.GetCurrentDirectory()
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..")
        ]
    candidates
    |> List.tryFind (fun dir -> File.Exists(Path.Combine(dir, "Example.fs")))

let extractSourceSnippet (fileName : string) (bindingName : string) =
    let bindingPattern = Regex(sprintf @"^let\s+%s\b" (Regex.Escape bindingName))
    let isTopLevelStop (line : string) =
        line.Length > 0
        && not (Char.IsWhiteSpace line.[0])
        && not (line.StartsWith("//"))
    let rec findCommentStart (lines : string array) index =
        if index > 0 && lines.[index - 1].TrimStart().StartsWith("//") then
            findCommentStart lines (index - 1)
        else
            index
    let rec findBlockEnd (lines : string array) index =
        if index < lines.Length && not (isTopLevelStop lines.[index]) then
            findBlockEnd lines (index + 1)
        else
            index
    let rec trimTrailingBlanks (lines : string array) minEnd index =
        if index > minEnd && String.IsNullOrWhiteSpace lines.[index - 1] then
            trimTrailingBlanks lines minEnd (index - 1)
        else
            index
    match findExamplesSourceDir () with
    | None -> None
    | Some dir ->
        let fullPath = Path.Combine(dir, fileName)
        if not (File.Exists fullPath) then
            None
        else
            let lines = File.ReadAllLines fullPath
            lines
            |> Array.tryFindIndex bindingPattern.IsMatch
            |> Option.map (fun bindingIndex ->
                let startIndex = findCommentStart lines bindingIndex
                let rawEnd = findBlockEnd lines (bindingIndex + 1)
                let endIndex = trimTrailingBlanks lines (bindingIndex + 1) rawEnd
                {
                    FileName = fileName
                    StartLine = startIndex + 1
                    Code = lines.[startIndex .. endIndex - 1] |> String.concat "\n"
                })

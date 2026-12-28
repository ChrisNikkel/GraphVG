open System
open System.IO
open GalleryModel
open GalleryHtml

let examples =
    [
        // Line & Area
        {
            FileName = "series-styles.html"
            Title = "Series Styling"
            Description = "Area, line, and scatter rendering with dash styles, opacity, point radius, and custom pens."
            Category = LineAndArea
            SourceFile = "LineCharts.fs"
            BindingName = "styledSeriesGraph"
            Chart = StandardGraph LineCharts.styledSeriesGraph
        }
        {
            FileName = "smooth-trend.html"
            Title = "Smooth Line & Trend Line"
            Description = "Fictional monthly throughput — monotone cubic spline curve overlaid with an ordinary least squares dashed trend line and raw observations."
            Category = LineAndArea
            SourceFile = "LineCharts.fs"
            BindingName = "smoothTrendGraph"
            Chart = StandardGraph LineCharts.smoothTrendGraph
        }
        {
            FileName = "step-line.html"
            Title = "Step Line"
            Description = "Electricity rate tiers that change at fixed hours — three step modes (After, Before, Mid) overlaid so you can compare the geometry."
            Category = LineAndArea
            SourceFile = "LineCharts.fs"
            BindingName = "stepLineGraph"
            Chart = StandardGraph LineCharts.stepLineGraph
        }
        {
            FileName = "confidence-band.html"
            Title = "Confidence Band"
            Description = "Monthly mean temperature with a ±1σ uncertainty band layered under the mean line — a common pattern for showing forecast ranges or confidence intervals."
            Category = LineAndArea
            SourceFile = "LineCharts.fs"
            BindingName = "bandGraph"
            Chart = StandardGraph LineCharts.bandGraph
        }
        {
            FileName = "stacked-area.html"
            Title = "Stacked Area"
            Description = "US electricity generation 1990–2024 by source (EIA data): coal's mountain arc, the fracking gas surge, petroleum's near-disappearance, and renewables emerging from zero."
            Category = LineAndArea
            SourceFile = "AreaCharts.fs"
            BindingName = "stackedAreaGraph"
            Chart = StandardGraph AreaCharts.stackedAreaGraph
        }
        {
            FileName = "stacked-area-percent.html"
            Title = "Normalized Stacked Area"
            Description = "Same EIA electricity data 1990–2024 normalized to 100%, showing coal's share halving, gas doubling, and renewables rising from nothing."
            Category = LineAndArea
            SourceFile = "AreaCharts.fs"
            BindingName = "normalizedStackedAreaGraph"
            Chart = StandardGraph AreaCharts.normalizedStackedAreaGraph
        }
        {
            FileName = "streamgraph.html"
            Title = "Streamgraph"
            Description = "Annual console hardware sales 1995–2012: PS2 dominance, the Wii explosion, the DS tsunami, and Sega's dramatic exit."
            Category = LineAndArea
            SourceFile = "AreaCharts.fs"
            BindingName = "streamgraphGraph"
            Chart = StandardGraph AreaCharts.streamgraphGraph
        }

        // Bar & Bullet
        {
            FileName = "bar-chart.html"
            Title = "Grouped Bar Chart"
            Description = "Three product lines compared across four quarters — vertical grouped bars with a shared x-axis category."
            Category = BarAndBullet
            SourceFile = "BarCharts.fs"
            BindingName = "barChartGraph"
            Chart = StandardGraph BarCharts.barChartGraph
        }
        {
            FileName = "horizontal-bar.html"
            Title = "Horizontal Bar Chart"
            Description = "Average daily screen time by app category, sorted by usage — horizontal bars for easy label reading."
            Category = BarAndBullet
            SourceFile = "BarCharts.fs"
            BindingName = "horizontalBarGraph"
            Chart = StandardGraph BarCharts.horizontalBarGraph
        }
        {
            FileName = "stacked-bar-revenue.html"
            Title = "Stacked Bar Chart"
            Description = "Fictional quarterly revenue split across Software, Services, and Hardware — each bar shows total revenue with segment fill showing composition."
            Category = BarAndBullet
            SourceFile = "StackedBarCharts.fs"
            BindingName = "revenueGraph"
            Chart = StandardGraph StackedBarCharts.revenueGraph
        }
        {
            FileName = "stacked-bar-energy.html"
            Title = "Normalized Stacked Bar"
            Description = "Fictional energy mix by country normalized to 100% — shows the proportional share of Fossil, Nuclear, and Renewable sources across five countries."
            Category = BarAndBullet
            SourceFile = "StackedBarCharts.fs"
            BindingName = "energyMixGraph"
            Chart = StandardGraph StackedBarCharts.energyMixGraph
        }
        {
            FileName = "stacked-bar-horizontal.html"
            Title = "Horizontal Stacked Bar"
            Description = "Fictional regional support tickets broken down by Email, Chat, and Phone with direct value labels inside each segment."
            Category = BarAndBullet
            SourceFile = "StackedBarCharts.fs"
            BindingName = "horizontalChannelGraph"
            Chart = StandardGraph StackedBarCharts.horizontalChannelGraph
        }
        {
            FileName = "stacked-bar-diverging.html"
            Title = "Diverging Stacked Bar (Survey)"
            Description = "Fictional team survey sentiment centered at zero — negative responses stack left and positive responses stack right with percentage value labels."
            Category = BarAndBullet
            SourceFile = "StackedBarCharts.fs"
            BindingName = "divergingSurveyGraph"
            Chart = StandardGraph StackedBarCharts.divergingSurveyGraph
        }
        {
            FileName = "gantt-release.html"
            Title = "Gantt Chart"
            Description = "Fictional product release schedule across Planning, Build, and Launch phases — horizontal task bars aligned to category rows and calendar dates."
            Category = BarAndBullet
            SourceFile = "BarCharts.fs"
            BindingName = "ganttReleaseGraph"
            Chart = StandardGraph BarCharts.ganttReleaseGraph
        }
        {
            FileName = "waterfall.html"
            Title = "Waterfall Chart"
            Description = "Annual cash flow bridge showing starting balance, revenue inflows, and cost outflows — total bars drawn from zero, connector lines link consecutive bars."
            Category = BarAndBullet
            SourceFile = "BarCharts.fs"
            BindingName = "waterfallGraph"
            Chart = StandardGraph BarCharts.waterfallGraph
        }
        {
            FileName = "bullet-kpi.html"
            Title = "Bullet Chart"
            Description = "Fictional Q3 KPI dashboard — three metrics each with qualitative range bands (poor/ok/good), an actual value bar, and a target tick mark."
            Category = BarAndBullet
            SourceFile = "BulletCharts.fs"
            BindingName = "kpiGraph"
            Chart = StandardGraph BulletCharts.kpiGraph
        }
        {
            FileName = "bullet-manufacturing.html"
            Title = "Bullet Chart (Dark)"
            Description = "Fictional manufacturing quality metrics — four bullet rows on a dark theme showing actual vs target for yield, defects, uptime, and OEE."
            Category = BarAndBullet
            SourceFile = "BulletCharts.fs"
            BindingName = "manufacturingGraph"
            Chart = StandardGraph BulletCharts.manufacturingGraph
        }

        // Comparison & Ranking
        {
            FileName = "lollipop.html"
            Title = "Lollipop Chart"
            Description = "Fictional customer satisfaction scores by department — thin stems with dot caps replace bars, reducing visual weight while keeping the same categorical structure."
            Category = ComparisonAndRanking
            SourceFile = "LollipopCharts.fs"
            BindingName = "satisfactionGraph"
            Chart = StandardGraph LollipopCharts.satisfactionGraph
        }
        {
            FileName = "lollipop-horizontal.html"
            Title = "Horizontal Lollipop"
            Description = "Fictional average monthly rainfall — horizontal variant with stems extending from zero to each value."
            Category = ComparisonAndRanking
            SourceFile = "LollipopCharts.fs"
            BindingName = "rainfallGraph"
            Chart = StandardGraph LollipopCharts.rainfallGraph
        }
        {
            FileName = "lollipop-comparison.html"
            Title = "Overlaid Lollipop"
            Description = "Two overlaid lollipop series comparing fictional scores across two years — unlike grouped bars, lollipop series overlay so the comparison is direct."
            Category = ComparisonAndRanking
            SourceFile = "LollipopCharts.fs"
            BindingName = "comparisonGraph"
            Chart = StandardGraph LollipopCharts.comparisonGraph
        }
        {
            FileName = "dumbbell-tutoring.html"
            Title = "Dumbbell Chart"
            Description = "Fictional pass rates by subject before and after a tutoring intervention — a horizontal line connects the two values at each row, dots mark each endpoint."
            Category = ComparisonAndRanking
            SourceFile = "DumbbellCharts.fs"
            BindingName = "tutoringGraph"
            Chart = StandardGraph DumbbellCharts.tutoringGraph
        }
        {
            FileName = "dumbbell-commute.html"
            Title = "Dumbbell Chart (Dark)"
            Description = "Fictional morning vs evening peak commute times by city district — the connector length encodes the magnitude of the peak-hour difference."
            Category = ComparisonAndRanking
            SourceFile = "DumbbellCharts.fs"
            BindingName = "commuteGraph"
            Chart = StandardGraph DumbbellCharts.commuteGraph
        }
        {
            FileName = "bump-sales.html"
            Title = "Bump Chart"
            Description = "Fictional regional sales rankings across five quarters — smooth S-curves trace each region's rise and fall, with dots marking each ranked position."
            Category = ComparisonAndRanking
            SourceFile = "BumpCharts.fs"
            BindingName = "salesRankGraph"
            Chart = StandardGraph BumpCharts.salesRankGraph
        }
        {
            FileName = "bump-languages.html"
            Title = "Bump Chart (Dark)"
            Description = "Fictional programming language popularity rankings from 2019 to 2024 — S-curve interpolation emphasises the crossover moments between languages."
            Category = ComparisonAndRanking
            SourceFile = "BumpCharts.fs"
            BindingName = "langRankGraph"
            Chart = StandardGraph BumpCharts.langRankGraph
        }
        {
            FileName = "slope-satisfaction.html"
            Title = "Slope Chart"
            Description = "Fictional employee satisfaction scores before and after a workplace initiative — slope direction shows who improved and who didn't."
            Category = ComparisonAndRanking
            SourceFile = "SlopeCharts.fs"
            BindingName = "satisfactionGraph"
            Chart = SlopeExample SlopeCharts.satisfactionGraph
        }
        {
            FileName = "slope-energy.html"
            Title = "Slope Chart (Dark)"
            Description = "Fictional renewable energy share by country in 2015 vs 2024 — the slope reveals which countries accelerated their transition most."
            Category = ComparisonAndRanking
            SourceFile = "SlopeCharts.fs"
            BindingName = "energyRankGraph"
            Chart = SlopeExample SlopeCharts.energyRankGraph
        }
        {
            FileName = "radar-chart.html"
            Title = "Radar Chart"
            Description = "Fictional athletic combine results comparing two teams across six performance categories — filled polygons with 20% opacity overlaid on a 5-ring web."
            Category = ComparisonAndRanking
            SourceFile = "PolarCharts.fs"
            BindingName = "radarChartGraph"
            Chart = RadarExample PolarCharts.radarChartGraph
        }
        {
            FileName = "polar-wind-rose.html"
            Title = "Wind Rose (Polar)"
            Description = "Fictional coastal weather station observations — stacked Nightingale rose sectors across eight compass directions by wind speed band."
            Category = ComparisonAndRanking
            SourceFile = "PolarCharts.fs"
            BindingName = "windRoseGraph"
            Chart = PolarExample PolarCharts.windRoseGraph
        }
        {
            FileName = "polar-antenna.html"
            Title = "Polar Pattern & Scatter (Dark)"
            Description = "Fictional directional antenna gain curve rendered as a filled polar area with measured polar scatter points overlaid."
            Category = ComparisonAndRanking
            SourceFile = "PolarCharts.fs"
            BindingName = "polarAntennaGraph"
            Chart = PolarExample PolarCharts.polarAntennaGraph
        }

        // Distributions
        {
            FileName = "histogram.html"
            Title = "Histogram"
            Description = "300 normally distributed samples binned automatically using Sturges' rule."
            Category = Distributions
            SourceFile = "DistributionCharts.fs"
            BindingName = "histogramGraph"
            Chart = StandardGraph DistributionCharts.histogramGraph
        }
        {
            FileName = "box-plot.html"
            Title = "Box Plot"
            Description = "Three groups of samples showing median, quartiles, 1.5×IQR Tukey whiskers, and outlier points."
            Category = Distributions
            SourceFile = "DistributionCharts.fs"
            BindingName = "boxPlotGraph"
            Chart = StandardGraph DistributionCharts.boxPlotGraph
        }
        {
            FileName = "density-curve.html"
            Title = "Density Curve"
            Description = "Fictional Express vs Standard delivery times rendered as overlaid 1D Gaussian KDE density curves."
            Category = Distributions
            SourceFile = "DistributionCharts.fs"
            BindingName = "densityCurveGraph"
            Chart = StandardGraph DistributionCharts.densityCurveGraph
        }
        {
            FileName = "violin-plot.html"
            Title = "Violin Plot"
            Description = "Three groups of 120 samples showing KDE shape, median, IQR box, and whiskers — wider regions are where data is more concentrated."
            Category = Distributions
            SourceFile = "DistributionCharts.fs"
            BindingName = "violinPlotGraph"
            Chart = StandardGraph DistributionCharts.violinPlotGraph
        }
        {
            FileName = "ridgeline-response.html"
            Title = "Ridgeline / Joy Plot"
            Description = "Fictional server response-time distributions across five regions — overlapping KDE curves reveal the spread and shift from US-East to AP-East latency profiles."
            Category = Distributions
            SourceFile = "RidgelineCharts.fs"
            BindingName = "responseTimeGraph"
            Chart = StandardGraph RidgelineCharts.responseTimeGraph
        }
        {
            FileName = "ridgeline-exams.html"
            Title = "Ridgeline / Joy Plot (Dark)"
            Description = "Fictional exam score distributions across five annual cohorts — ridgeline stacking shows the gradual improvement in scores from 2020 to 2024."
            Category = Distributions
            SourceFile = "RidgelineCharts.fs"
            BindingName = "examScoreGraph"
            Chart = StandardGraph RidgelineCharts.examScoreGraph
        }
        {
            FileName = "strip-plot-reaction.html"
            Title = "Strip Plot"
            Description = "Fictional reaction-time measurements across three conditions — individual points jittered horizontally to reveal distribution shape without overlap."
            Category = Distributions
            SourceFile = "StripPlotCharts.fs"
            BindingName = "reactionTimeGraph"
            Chart = StandardGraph StripPlotCharts.reactionTimeGraph
        }
        {
            FileName = "strip-plot-overlay.html"
            Title = "Strip Plot with Box Overlay"
            Description = "Individual data points layered over a box plot — shows both the full distribution and the five-number summary in one view."
            Category = Distributions
            SourceFile = "StripPlotCharts.fs"
            BindingName = "overlaidGraph"
            Chart = StandardGraph StripPlotCharts.overlaidGraph
        }

        // Scatter & 2D Density
        {
            FileName = "tooltips.html"
            Title = "Tooltips"
            Description = "Scatter chart with per-point SVG title tooltips — hover any point to see temperature and pressure values. No JavaScript required."
            Category = ScatterAndDensity
            SourceFile = "ScatterCharts.fs"
            BindingName = "tooltipScatterGraph"
            Chart = StandardGraph ScatterCharts.tooltipScatterGraph
        }
        {
            FileName = "bubble-chart.html"
            Title = "Bubble Chart"
            Description = "GDP per capita vs life expectancy for 16 countries across four continents — bubble area encodes population size."
            Category = ScatterAndDensity
            SourceFile = "ScatterCharts.fs"
            BindingName = "bubbleChartGraph"
            Chart = StandardGraph ScatterCharts.bubbleChartGraph
        }
        {
            FileName = "heatmap.html"
            Title = "Heatmap"
            Description = "Weekly step counts by hour of day — white-to-steelblue color scale shows morning and evening activity peaks with a muted weekend pattern."
            Category = ScatterAndDensity
            SourceFile = "ScatterCharts.fs"
            BindingName = "heatmapGraph"
            Chart = StandardGraph ScatterCharts.heatmapGraph
        }
        {
            FileName = "calendar-heatmap.html"
            Title = "Calendar Heatmap"
            Description = "Fictional daily commit activity across 2025 — week columns by Mon–Sun rows with month labels, a right-margin color ramp, and missing vacation days in background color."
            Category = ScatterAndDensity
            SourceFile = "ScatterCharts.fs"
            BindingName = "calendarHeatmapGraph"
            Chart = StandardGraph ScatterCharts.calendarHeatmapGraph
        }
        {
            FileName = "hexbin-seismic.html"
            Title = "Hexbin Chart"
            Description = "Fictional seismic event density — 600 events binned into flat-top hexagons; color encodes count per bin using the default heatmap scale."
            Category = ScatterAndDensity
            SourceFile = "HexbinCharts.fs"
            BindingName = "densityGraph"
            Chart = StandardGraph HexbinCharts.densityGraph
        }
        {
            FileName = "hexbin-collision.html"
            Title = "Hexbin Chart (Dark)"
            Description = "Fictional particle collision density — 800 events from two overlapping Gaussian sources binned on a dark theme."
            Category = ScatterAndDensity
            SourceFile = "HexbinCharts.fs"
            BindingName = "collisionGraph"
            Chart = StandardGraph HexbinCharts.collisionGraph
        }
        {
            FileName = "contour-filled.html"
            Title = "Filled Contour Plot"
            Description = "Fictional 2D elevation surface rendered with symmetric triangle-clipped contour bands, iso-contour lines, and a right-margin color ramp."
            Category = ScatterAndDensity
            SourceFile = "ScatterCharts.fs"
            BindingName = "filledContourGraph"
            Chart = StandardGraph ScatterCharts.filledContourGraph
        }
        {
            FileName = "contour-lines.html"
            Title = "Iso-Contour Lines (Dark)"
            Description = "Marching-squares iso-contour lines colored by elevation level on a dark theme."
            Category = ScatterAndDensity
            SourceFile = "ScatterCharts.fs"
            BindingName = "contourLinesGraph"
            Chart = StandardGraph ScatterCharts.contourLinesGraph
        }

        // Part-to-Whole & Flow
        {
            FileName = "pie-chart.html"
            Title = "Pie Chart (Series)"
            Description = "Global electricity generation mix in 2023 — six sources sized by share, with inside labels."
            Category = PartToWholeAndFlow
            SourceFile = "BarCharts.fs"
            BindingName = "pieChartGraph"
            Chart = StandardGraph BarCharts.pieChartGraph
        }
        {
            FileName = "pie-chart-standalone.html"
            Title = "Pie Chart (Standalone)"
            Description = "Fictional Q1 regional sales breakdown — five regions sized proportionally with inside percentage labels and a color-keyed legend."
            Category = PartToWholeAndFlow
            SourceFile = "PolarCharts.fs"
            BindingName = "pieChartGraph"
            Chart = PieExample PolarCharts.pieChartGraph
        }
        {
            FileName = "donut-chart.html"
            Title = "Donut Chart"
            Description = "Same fictional Q1 regional sales data as a donut, with the total displayed in the center hole."
            Category = PartToWholeAndFlow
            SourceFile = "PolarCharts.fs"
            BindingName = "donutChartGraph"
            Chart = PieExample PolarCharts.donutChartGraph
        }
        {
            FileName = "sunburst-headcount.html"
            Title = "Sunburst Diagram"
            Description = "Fictional company headcount — root nodes form the inner ring (Engineering, Product, Marketing) and their teams form the outer ring, with arcs sized by headcount."
            Category = PartToWholeAndFlow
            SourceFile = "SunburstCharts.fs"
            BindingName = "headcountGraph"
            Chart = StandardGraph SunburstCharts.headcountGraph
        }
        {
            FileName = "sunburst-energy.html"
            Title = "Sunburst Diagram (Dark)"
            Description = "Fictional energy production mix — Fossil, Renewable, and Nuclear form the inner ring; individual technologies (Coal, Solar, Wind, etc.) form the outer ring."
            Category = PartToWholeAndFlow
            SourceFile = "SunburstCharts.fs"
            BindingName = "energyGraph"
            Chart = StandardGraph SunburstCharts.energyGraph
        }
        {
            FileName = "treemap-portfolio.html"
            Title = "Treemap"
            Description = "Fictional portfolio allocation by asset class — space-filling rectangles sized by value using the squarified algorithm to minimise aspect ratio."
            Category = PartToWholeAndFlow
            SourceFile = "TreemapCharts.fs"
            BindingName = "portfolioGraph"
            Chart = StandardGraph TreemapCharts.portfolioGraph
        }
        {
            FileName = "treemap-budget.html"
            Title = "Treemap (Dark)"
            Description = "Fictional federal budget breakdown by department — same squarified treemap on a dark theme."
            Category = PartToWholeAndFlow
            SourceFile = "TreemapCharts.fs"
            BindingName = "budgetGraph"
            Chart = StandardGraph TreemapCharts.budgetGraph
        }
        {
            FileName = "funnel-conversion.html"
            Title = "Funnel Chart"
            Description = "Fictional e-commerce conversion funnel: each trapezoid stage shows how many visitors remain after each step, from site visit to purchase."
            Category = PartToWholeAndFlow
            SourceFile = "FunnelCharts.fs"
            BindingName = "conversionFunnelGraph"
            Chart = StandardGraph FunnelCharts.conversionFunnelGraph
        }
        {
            FileName = "funnel-pipeline.html"
            Title = "Sales Pipeline Funnel"
            Description = "Fictional SaaS sales pipeline showing six qualification stages from initial leads to closed-won deals."
            Category = PartToWholeAndFlow
            SourceFile = "FunnelCharts.fs"
            BindingName = "salesPipelineGraph"
            Chart = StandardGraph FunnelCharts.salesPipelineGraph
        }
        {
            FileName = "parallel-sets.html"
            Title = "Parallel Sets"
            Description = "Fictional retail traffic across three categorical dimensions — acquisition source, device type, and purchase outcome — with curved ribbons sized by visitor count."
            Category = PartToWholeAndFlow
            SourceFile = "BarCharts.fs"
            BindingName = "parallelSetsGraph"
            Chart = StandardGraph BarCharts.parallelSetsGraph
        }
        {
            FileName = "sankey-energy.html"
            Title = "Sankey Diagram"
            Description = "Fictional municipal energy flow from generation sources through grid and heating to end-use sectors — layered DAG layout with proportional cubic-Bezier ribbons."
            Category = PartToWholeAndFlow
            SourceFile = "DiagramCharts.fs"
            BindingName = "sankeyEnergyGraph"
            Chart = SankeyExample DiagramCharts.sankeyEnergyGraph
        }
        {
            FileName = "tree-org.html"
            Title = "Tree Diagram"
            Description = "Fictional engineering organization hierarchy laid out with a tidy leaf-centered top-down tree."
            Category = PartToWholeAndFlow
            SourceFile = "DiagramCharts.fs"
            BindingName = "treeOrgGraph"
            Chart = TreeExample DiagramCharts.treeOrgGraph
        }
        {
            FileName = "tree-radial.html"
            Title = "Radial Tree Diagram (Dark)"
            Description = "Hierarchical taxonomy laid out radially from center to leaves on a dark theme."
            Category = PartToWholeAndFlow
            SourceFile = "DiagramCharts.fs"
            BindingName = "treeRadialGraph"
            Chart = TreeExample DiagramCharts.treeRadialGraph
        }
        {
            FileName = "network-services.html"
            Title = "Network Diagram"
            Description = "Fictional microservice dependency graph positioned with a deterministic Fruchterman–Reingold force-directed layout and color-coded service groups."
            Category = PartToWholeAndFlow
            SourceFile = "DiagramCharts.fs"
            BindingName = "networkServicesGraph"
            Chart = NetworkExample DiagramCharts.networkServicesGraph
        }

        // Axes, Scales & Subplots
        {
            FileName = "centered-axes.html"
            Title = "Centered Axes"
            Description = "HorizontalAt and VerticalAt axes with two styled line series."
            Category = AxesScalesAndSubplots
            SourceFile = "LineCharts.fs"
            BindingName = "centeredAxesGraph"
            Chart = StandardGraph LineCharts.centeredAxesGraph
        }
        {
            FileName = "axis-styles.html"
            Title = "Axis Styling"
            Description = "Custom tick intervals, formatted labels, plot background, and non-default spine styles."
            Category = AxesScalesAndSubplots
            SourceFile = "LineCharts.fs"
            BindingName = "axisStylesGraph"
            Chart = StandardGraph LineCharts.axisStylesGraph
        }
        {
            FileName = "date-axis.html"
            Title = "Date Axis"
            Description = "Fictional daily orders over six months — ticks land on calendar months, chosen automatically from the date range."
            Category = AxesScalesAndSubplots
            SourceFile = "LineCharts.fs"
            BindingName = "dailyOrdersGraph"
            Chart = StandardGraph LineCharts.dailyOrdersGraph
        }
        {
            FileName = "log-scale.html"
            Title = "Log Scale"
            Description = "Logarithmic x-axis with explicit axis configuration and tick formatting."
            Category = AxesScalesAndSubplots
            SourceFile = "LineCharts.fs"
            BindingName = "logScaleGraph"
            Chart = StandardGraph LineCharts.logScaleGraph
        }
        {
            FileName = "dual-axis.html"
            Title = "Dual Y-Axis"
            Description = "Fictional 162-game baseball season: cumulative wins on the left axis, team batting average on the right — two independent scales on one chart."
            Category = AxesScalesAndSubplots
            SourceFile = "DualAxisCharts.fs"
            BindingName = "dualAxisGraph"
            Chart = StandardGraph DualAxisCharts.dualAxisGraph
        }
        {
            FileName = "subplots-regional.html"
            Title = "Subplots / Small Multiples"
            Description = "Fictional regional sales across six months — four panels in a 2×2 grid, each with independent axes, showing North, South, East, and West trends."
            Category = AxesScalesAndSubplots
            SourceFile = "SubplotCharts.fs"
            BindingName = "regionalTrendsGraph"
            Chart = StandardGraph SubplotCharts.regionalTrendsGraph
        }
        {
            FileName = "subplots-mixed.html"
            Title = "Subplots — Mixed Types (Dark)"
            Description = "Three chart types rendered side by side in a 1×3 grid — scatter, bar, and line each occupy their own panel with independent scales."
            Category = AxesScalesAndSubplots
            SourceFile = "SubplotCharts.fs"
            BindingName = "mixedTypesGraph"
            Chart = StandardGraph SubplotCharts.mixedTypesGraph
        }
        {
            FileName = "subplots-log.html"
            Title = "Subplots — Logarithmic Y Scale"
            Description = "Fictional cache and storage latency curves in a 1×2 grid — each panel fits its own positive domain on a base-10 logarithmic Y axis."
            Category = AxesScalesAndSubplots
            SourceFile = "SubplotCharts.fs"
            BindingName = "logScaleSubplotsGraph"
            Chart = StandardGraph SubplotCharts.logScaleSubplotsGraph
        }
        {
            FileName = "subplots-titled-shared.html"
            Title = "Subplots — Titled & Shared Axes"
            Description = "Fictional quarterly orders across two channels in a 1×2 grid with per-panel titles, shared Y axis, X category labels, and direct bar value labels."
            Category = AxesScalesAndSubplots
            SourceFile = "SubplotCharts.fs"
            BindingName = "titledSharedCategorySubplotsGraph"
            Chart = StandardGraph SubplotCharts.titledSharedCategorySubplotsGraph
        }

        // Math Plots
        {
            FileName = "plot-trig.html"
            Title = "Trig Functions"
            Description = "sin(x) and cos(x) plotted from expressions — two full periods with auto-sampled points."
            Category = MathPlots
            SourceFile = "PlotCharts.fs"
            BindingName = "trigGraph"
            Chart = StandardGraph PlotCharts.trigGraph
        }
        {
            FileName = "plot-tan.html"
            Title = "tan(x) — Discontinuities"
            Description = "tan(x) with path breaks at the vertical asymptotes — no lines drawn through discontinuities."
            Category = MathPlots
            SourceFile = "PlotCharts.fs"
            BindingName = "tanGraph"
            Chart = StandardGraph PlotCharts.tanGraph
        }
        {
            FileName = "plot-gaussian.html"
            Title = "Gaussian + Derivative"
            Description = "exp(-x²) alongside its symbolic derivative — computed automatically via Plot.derivative."
            Category = MathPlots
            SourceFile = "PlotCharts.fs"
            BindingName = "gaussianGraph"
            Chart = StandardGraph PlotCharts.gaussianGraph
        }

        // Themes
        {
            FileName = "theme-editorial.html"
            Title = "Theme: Editorial"
            Description = "Clean data-journalism light palette — crisp white canvas, subtle cool plot tint, refined slate axes, and 8 balanced colors. Default for Chart.*."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "editorialGraph"
            Chart = StandardGraph RetroCharts.editorialGraph
        }
        {
            FileName = "theme-midnight.html"
            Title = "Theme: Midnight"
            Description = "Modern deep-slate dark theme — obsidian background with elevated plot panel and 8 luminous, balanced accents."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "midnightGraph"
            Chart = StandardGraph RetroCharts.midnightGraph
        }
        {
            FileName = "theme-warm-paper.html"
            Title = "Theme: Warm Paper"
            Description = "Archival ivory canvas with espresso ink and an earthy print palette inspired by editorial publications."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "warmPaperGraph"
            Chart = StandardGraph RetroCharts.warmPaperGraph
        }
        {
            FileName = "theme-nord.html"
            Title = "Theme: Nord"
            Description = "Arctic Polar Night dark canvas paired with authentic Nord Frost and Aurora series colors."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "nordGraph"
            Chart = StandardGraph RetroCharts.nordGraph
        }
        {
            FileName = "theme-okabe-ito.html"
            Title = "Theme: Okabe-Ito"
            Description = "Scientifically validated colorblind-safe light palette designed to remain distinct under common color-vision deficiencies."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "okabeItoGraph"
            Chart = StandardGraph RetroCharts.okabeItoGraph
        }
        {
            FileName = "theme-rose-pine.html"
            Title = "Theme: Rosé Pine"
            Description = "Soft twilight plum-charcoal dark canvas paired with foam, rose, gold, and iris accents."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "rosePineGraph"
            Chart = StandardGraph RetroCharts.rosePineGraph
        }
        {
            FileName = "theme-gameboy-green.html"
            Title = "Theme: Game Boy Green"
            Description = "The original DMG-001 four-shade green palette — darkest background with the two brightest greens cycling through series."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "gameboyGreenGraph"
            Chart = StandardGraph RetroCharts.gameboyGreenGraph
        }
        {
            FileName = "theme-crispy-commodore.html"
            Title = "Theme: Crispy Commodore"
            Description = "Commodore 64 default screen colors — deep blue-purple background with the C64's yellow, cyan, and light-green palette."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "crispyCommodoreGraph"
            Chart = StandardGraph RetroCharts.crispyCommodoreGraph
        }
        {
            FileName = "theme-ti-hue.html"
            Title = "Theme: TI Hue"
            Description = "TI-84 Plus CE calculator aesthetic — dark navy with the bright function colors the calc assigns to Y1 through Y6."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "tiHueGraph"
            Chart = StandardGraph RetroCharts.tiHueGraph
        }
        {
            FileName = "theme-nes.html"
            Title = "Theme: NES"
            Description = "NES PPU hardware palette — black background with authentic NES blue, red, green, yellow, sky-blue, and purple."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "nesGraph"
            Chart = StandardGraph RetroCharts.nesGraph
        }
        {
            FileName = "theme-turtle.html"
            Title = "Theme: Turtle"
            Description = "Logo turtle graphics aesthetic — single bright green on black, no grid."
            Category = Themes
            SourceFile = "RetroCharts.fs"
            BindingName = "turtleGraph"
            Chart = StandardGraph RetroCharts.turtleGraph
        }
    ]

let readmeShowcaseFiles =
    [
        "confidence-band.html"
        "subplots-mixed.html"
        "streamgraph.html"
        "ridgeline-exams.html"
        "sunburst-headcount.html"
        "hexbin-collision.html"
        "calendar-heatmap.html"
        "plot-gaussian.html"
        "radar-chart.html"
    ]

let writeGallerySite outputDirectory (renderedPages : (ExamplePage * string) list) =
    Directory.CreateDirectory(outputDirectory) |> ignore
    let examplesSvgDir = Path.Combine(outputDirectory, "examples")
    Directory.CreateDirectory(examplesSvgDir) |> ignore
    File.WriteAllText(Path.Combine(outputDirectory, ".nojekyll"), "")
    let pageArray = renderedPages |> List.toArray
    let writtenPages =
        pageArray
        |> Array.mapi (fun index (page, defaultSvg) ->
            let prevPage = if index > 0 then Some (fst pageArray.[index - 1]) else None
            let nextPage = if index + 1 < pageArray.Length then Some (fst pageArray.[index + 1]) else None
            let variants = variantsFor page defaultSvg
            let snippet = extractSourceSnippet page.SourceFile page.BindingName
            let htmlPath = Path.Combine(outputDirectory, page.FileName)
            File.WriteAllText(htmlPath, exampleDetailHtml "index.html" page variants snippet prevPage nextPage)
            let svgFileName = Path.GetFileNameWithoutExtension(page.FileName) + ".svg"
            File.WriteAllText(Path.Combine(examplesSvgDir, svgFileName), defaultSvg)
            htmlPath)
        |> Array.toList
    let indexPath = Path.Combine(outputDirectory, "index.html")
    File.WriteAllText(indexPath, galleryIndexHtml renderedPages)
    indexPath, writtenPages

let updateReadmeGallery repoRoot (renderedPages : (ExamplePage * string) list) =
    let docsExamplesDir = Path.Combine(repoRoot, "docs", "examples")
    Directory.CreateDirectory(docsExamplesDir) |> ignore
    let byFileName =
        renderedPages
        |> List.map (fun (page, svg) -> page.FileName, (page, svg))
        |> Map.ofList
    let showcasePages =
        readmeShowcaseFiles
        |> List.choose (fun fileName -> Map.tryFind fileName byFileName)
    let keepSvgs =
        showcasePages
        |> List.map (fun (page, _) -> Path.GetFileNameWithoutExtension(page.FileName) + ".svg")
        |> Set.ofList
    for existingSvg in Directory.GetFiles(docsExamplesDir, "*.svg") do
        if not (Set.contains (Path.GetFileName(existingSvg)) keepSvgs) then
            File.Delete(existingSvg)
    let showcaseItems =
        showcasePages
        |> List.map (fun (page, svg) ->
            let svgFileName = Path.GetFileNameWithoutExtension(page.FileName) + ".svg"
            let svgPath = Path.Combine(docsExamplesDir, svgFileName)
            File.WriteAllText(svgPath, svg)
            svgFileName, page.FileName, page.Title)
    let cols = 3
    let rows =
        showcaseItems
        |> List.chunkBySize cols
        |> List.map (fun rowItems ->
            let cells =
                rowItems
                |> List.map (fun (svgFileName, htmlFileName, title) ->
                    let escapedTitle = escapeHtml title
                    let detailUrl = pagesUrl + "/" + htmlFileName
                    "<td align=\"center\" width=\"320\">"
                    + "<a href=\"" + detailUrl + "\">"
                    + "<img src=\"docs/examples/" + svgFileName + "\" width=\"280\" alt=\"" + escapedTitle + "\" />"
                    + "</a>"
                    + "<br /><b>" + escapedTitle + "</b>"
                    + "</td>")
            let padded = cells @ List.replicate (cols - cells.Length) "<td></td>"
            "<tr>" + String.concat "" padded + "</tr>")
    let footer =
        "<p align=\"center\">"
        + "<a href=\"" + pagesUrl + "/\"><b>Browse all " + string renderedPages.Length + " interactive examples →</b></a>"
        + " · "
        + "<a href=\"" + wikiUrl + "\"><b>Wiki &amp; API Docs</b></a>"
        + "</p>"
    let table = "<table>\n" + String.concat "\n" rows + "\n</table>\n\n" + footer
    let readmePath = Path.Combine(repoRoot, "README.md")
    let readme = File.ReadAllText(readmePath)
    let startMarker = "<!-- GALLERY:START -->"
    let endMarker = "<!-- GALLERY:END -->"
    let startIdx = readme.IndexOf(startMarker)
    let endIdx = readme.IndexOf(endMarker)
    if startIdx >= 0 && endIdx > startIdx then
        let before = readme.[0 .. startIdx + startMarker.Length - 1]
        let after = readme.[endIdx ..]
        let updated = before + "\n" + table + "\n" + after
        File.WriteAllText(readmePath, updated)
        printfn "\nREADME.md gallery updated (%d featured of %d total charts)" showcaseItems.Length renderedPages.Length
    else
        printfn "\nWARNING: README.md gallery markers not found — skipping README update"

let parseSiteDir (args : string array) =
    let rec loop index =
        if index >= args.Length then
            None
        elif args.[index] = "--site-dir" && index + 1 < args.Length then
            Some args.[index + 1]
        else
            loop (index + 1)
    loop 0

let cliArgs = Environment.GetCommandLineArgs() |> Array.skip 1
let renderedExamples = examples |> List.map (fun page -> page, renderChart page.Chart)

match parseSiteDir cliArgs with
| Some siteDir ->
    let indexPath, writtenPages = writeGallerySite siteDir renderedExamples
    printfn "Static gallery site written to %s (%d pages)" indexPath writtenPages.Length
| None ->
    let indexPath, writtenPages = writeGallerySite AppContext.BaseDirectory renderedExamples
    printfn "\nGallery written to:\n  %s" indexPath
    printfn "\nExample pages:"
    writtenPages |> List.iter (printfn "  %s")
    updateReadmeGallery (Directory.GetCurrentDirectory()) renderedExamples

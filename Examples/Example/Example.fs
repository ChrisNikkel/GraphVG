open System
open System.IO
open GraphVG

type ExamplePage =
    {
        FileName : string
        Title : string
        Description : string
        Render : unit -> string
    }

let examples =
    [
        {
            FileName = "centered-axes.html"
            Title = "Centered Axes"
            Description = "HorizontalAt and VerticalAt axes with two styled line series."
            Render = fun () -> GraphVG.toSvg LineCharts.centeredAxesGraph
        }
        {
            FileName = "axis-styles.html"
            Title = "Axis Styling"
            Description = "Custom tick intervals, formatted labels, plot background, and non-default spine styles."
            Render = fun () -> GraphVG.toSvg LineCharts.axisStylesGraph
        }
        {
            FileName = "series-styles.html"
            Title = "Series Styling"
            Description = "Area, line, and scatter rendering with dash styles, opacity, point radius, and custom pens."
            Render = fun () -> GraphVG.toSvg LineCharts.styledSeriesGraph
        }
        {
            FileName = "step-line.html"
            Title = "Step Line"
            Description = "Electricity rate tiers that change at fixed hours — three step modes (After, Before, Mid) overlaid so you can compare the geometry."
            Render = fun () -> GraphVG.toSvg LineCharts.stepLineGraph
        }
        {
            FileName = "confidence-band.html"
            Title = "Confidence Band"
            Description = "Monthly mean temperature with a ±1σ uncertainty band layered under the mean line — a common pattern for showing forecast ranges or confidence intervals."
            Render = fun () -> GraphVG.toSvg LineCharts.bandGraph
        }
        {
            FileName = "date-axis.html"
            Title = "Date Axis"
            Description = "Fictional daily orders over six months — ticks land on calendar months, chosen automatically from the date range."
            Render = fun () -> GraphVG.toSvg LineCharts.dailyOrdersGraph
        }
        {
            FileName = "log-scale.html"
            Title = "Log Scale"
            Description = "Logarithmic x-axis with explicit axis configuration and tick formatting."
            Render = fun () -> GraphVG.toSvg LineCharts.logScaleGraph
        }
        {
            FileName = "stacked-area.html"
            Title = "Stacked Area"
            Description = "US electricity generation 1990–2024 by source (EIA data): coal's mountain arc, the fracking gas surge, petroleum's near-disappearance, and renewables emerging from zero."
            Render = fun () -> GraphVG.toSvg AreaCharts.stackedAreaGraph
        }
        {
            FileName = "stacked-area-percent.html"
            Title = "Normalized Stacked Area"
            Description = "Same EIA electricity data 1990–2024 normalized to 100%, showing coal's share halving, gas doubling, and renewables rising from nothing."
            Render = fun () -> GraphVG.toSvg AreaCharts.normalizedStackedAreaGraph
        }
        {
            FileName = "streamgraph.html"
            Title = "Streamgraph"
            Description = "Annual console hardware sales 1995–2012: PS2 dominance, the Wii explosion, the DS tsunami, and Sega's dramatic exit."
            Render = fun () -> GraphVG.toSvg AreaCharts.streamgraphGraph
        }
        {
            FileName = "bar-chart.html"
            Title = "Grouped Bar Chart"
            Description = "Three product lines compared across four quarters — vertical grouped bars with a shared x-axis category."
            Render = fun () -> GraphVG.toSvg BarCharts.barChartGraph
        }
        {
            FileName = "waterfall.html"
            Title = "Waterfall Chart"
            Description = "Annual cash flow bridge showing starting balance, revenue inflows, and cost outflows — total bars drawn from zero, connector lines link consecutive bars."
            Render = fun () -> GraphVG.toSvg BarCharts.waterfallGraph
        }
        {
            FileName = "pie-chart.html"
            Title = "Pie Chart"
            Description = "Global electricity generation mix in 2023 — six sources sized by share, with inside labels."
            Render = fun () -> GraphVG.toSvg BarCharts.pieChartGraph
        }
        {
            FileName = "parallel-sets.html"
            Title = "Parallel Sets"
            Description = "Fictional retail traffic across three categorical dimensions — acquisition source, device type, and purchase outcome — with curved ribbons sized by visitor count."
            Render = fun () -> GraphVG.toSvg BarCharts.parallelSetsGraph
        }
        {
            FileName = "horizontal-bar.html"
            Title = "Horizontal Bar Chart"
            Description = "Average daily screen time by app category, sorted by usage — horizontal bars for easy label reading."
            Render = fun () -> GraphVG.toSvg BarCharts.horizontalBarGraph
        }
        {
            FileName = "tooltips.html"
            Title = "Tooltips"
            Description = "Scatter chart with per-point SVG title tooltips — hover any point to see temperature and pressure values. No JavaScript required."
            Render = fun () -> GraphVG.toSvg ScatterCharts.tooltipScatterGraph
        }
        {
            FileName = "bubble-chart.html"
            Title = "Bubble Chart"
            Description = "GDP per capita vs life expectancy for 16 countries across four continents — bubble area encodes population size."
            Render = fun () -> GraphVG.toSvg ScatterCharts.bubbleChartGraph
        }
        {
            FileName = "heatmap.html"
            Title = "Heatmap"
            Description = "Weekly step counts by hour of day — white-to-steelblue color scale shows morning and evening activity peaks with a muted weekend pattern."
            Render = fun () -> GraphVG.toSvg ScatterCharts.heatmapGraph
        }
        {
            FileName = "calendar-heatmap.html"
            Title = "Calendar Heatmap"
            Description = "Fictional daily commit activity across 2025 — week columns by Mon–Sun rows with month labels, a right-margin color ramp, and missing vacation days in background color."
            Render = fun () -> GraphVG.toSvg ScatterCharts.calendarHeatmapGraph
        }
        {
            FileName = "histogram.html"
            Title = "Histogram"
            Description = "300 normally distributed samples binned automatically using Sturges' rule."
            Render = fun () -> GraphVG.toSvg DistributionCharts.histogramGraph
        }
        {
            FileName = "violin-plot.html"
            Title = "Violin Plot"
            Description = "Three groups of 120 samples showing KDE shape, median, IQR box, and whiskers — wider regions are where data is more concentrated."
            Render = fun () -> GraphVG.toSvg DistributionCharts.violinPlotGraph
        }
        {
            FileName = "box-plot.html"
            Title = "Box Plot"
            Description = "Three groups of 80 samples showing median, quartiles, and whiskers."
            Render = fun () -> GraphVG.toSvg DistributionCharts.boxPlotGraph
        }
        {
            FileName = "radar-chart.html"
            Title = "Radar Chart"
            Description = "Fictional athletic combine results comparing two teams across six performance categories — filled polygons with 20% opacity overlaid on a 5-ring web."
            Render = fun () -> RadarChart.toSvg PolarCharts.radarChartGraph
        }
        {
            FileName = "pie-chart-standalone.html"
            Title = "Pie Chart"
            Description = "Fictional Q1 regional sales breakdown — five regions sized proportionally with inside percentage labels and a color-keyed legend."
            Render = fun () -> PieChart.toSvg PolarCharts.pieChartGraph
        }
        {
            FileName = "donut-chart.html"
            Title = "Donut Chart"
            Description = "Same fictional Q1 regional sales data as a donut, with the total displayed in the center hole."
            Render = fun () -> PieChart.toSvg PolarCharts.donutChartGraph
        }
        {
            FileName = "plot-trig.html"
            Title = "Trig Functions"
            Description = "sin(x) and cos(x) plotted from expressions — two full periods with auto-sampled points."
            Render = fun () -> GraphVG.toSvg PlotCharts.trigGraph
        }
        {
            FileName = "plot-tan.html"
            Title = "tan(x) — Discontinuities"
            Description = "tan(x) with path breaks at the vertical asymptotes — no lines drawn through discontinuities."
            Render = fun () -> GraphVG.toSvg PlotCharts.tanGraph
        }
        {
            FileName = "plot-gaussian.html"
            Title = "Gaussian + Derivative"
            Description = "exp(-x²) alongside its symbolic derivative — computed automatically via Plot.derivative."
            Render = fun () -> GraphVG.toSvg PlotCharts.gaussianGraph
        }
        {
            FileName = "theme-gameboy-green.html"
            Title = "Theme: Game Boy Green"
            Description = "The original DMG-001 four-shade green palette — darkest background with the two brightest greens cycling through series."
            Render = fun () -> GraphVG.toSvg RetroCharts.gameboyGreenGraph
        }
        {
            FileName = "theme-crispy-commodore.html"
            Title = "Theme: Crispy Commodore"
            Description = "Commodore 64 default screen colors — deep blue-purple background with the C64's yellow, cyan, and light-green palette."
            Render = fun () -> GraphVG.toSvg RetroCharts.crispyCommodoreGraph
        }
        {
            FileName = "theme-ti-hue.html"
            Title = "Theme: TI Hue"
            Description = "TI-84 Plus CE calculator aesthetic — dark navy with the bright function colors the calc assigns to Y1 through Y6."
            Render = fun () -> GraphVG.toSvg RetroCharts.tiHueGraph
        }
        {
            FileName = "theme-nes.html"
            Title = "Theme: NES"
            Description = "NES PPU hardware palette — black background with authentic NES blue, red, green, yellow, sky-blue, and purple."
            Render = fun () -> GraphVG.toSvg RetroCharts.nesGraph
        }
        {
            FileName = "theme-turtle.html"
            Title = "Theme: Turtle"
            Description = "Logo turtle graphics aesthetic — single bright green on black, no grid."
            Render = fun () -> GraphVG.toSvg RetroCharts.turtleGraph
        }
        {
            FileName = "dual-axis.html"
            Title = "Dual Y-Axis"
            Description = "Fictional 162-game baseball season: cumulative wins on the left axis, team batting average on the right — two independent scales on one chart."
            Render = fun () -> GraphVG.toSvg DualAxisCharts.dualAxisGraph
        }
        {
            FileName = "funnel-conversion.html"
            Title = "Funnel Chart"
            Description = "Fictional e-commerce conversion funnel: each trapezoid stage shows how many visitors remain after each step, from site visit to purchase."
            Render = fun () -> GraphVG.toSvg FunnelCharts.conversionFunnelGraph
        }
        {
            FileName = "funnel-pipeline.html"
            Title = "Sales Pipeline Funnel"
            Description = "Fictional SaaS sales pipeline showing six qualification stages from initial leads to closed-won deals."
            Render = fun () -> GraphVG.toSvg FunnelCharts.salesPipelineGraph
        }
        {
            FileName = "lollipop.html"
            Title = "Lollipop Chart"
            Description = "Fictional customer satisfaction scores by department — thin stems with dot caps replace bars, reducing visual weight while keeping the same categorical structure."
            Render = fun () -> GraphVG.toSvg LollipopCharts.satisfactionGraph
        }
        {
            FileName = "lollipop-horizontal.html"
            Title = "Horizontal Lollipop"
            Description = "Fictional average monthly rainfall — horizontal variant with stems extending from zero to each value."
            Render = fun () -> GraphVG.toSvg LollipopCharts.rainfallGraph
        }
        {
            FileName = "lollipop-comparison.html"
            Title = "Overlaid Lollipop"
            Description = "Two overlaid lollipop series comparing fictional scores across two years — unlike grouped bars, lollipop series overlay so the comparison is direct."
            Render = fun () -> GraphVG.toSvg LollipopCharts.comparisonGraph
        }
        {
            FileName = "treemap-portfolio.html"
            Title = "Treemap"
            Description = "Fictional portfolio allocation by asset class — space-filling rectangles sized by value using the squarified algorithm to minimise aspect ratio."
            Render = fun () -> GraphVG.toSvg TreemapCharts.portfolioGraph
        }
        {
            FileName = "treemap-budget.html"
            Title = "Treemap (Dark)"
            Description = "Fictional federal budget breakdown by department — same squarified treemap on a dark theme."
            Render = fun () -> GraphVG.toSvg TreemapCharts.budgetGraph
        }
        {
            FileName = "bullet-kpi.html"
            Title = "Bullet Chart"
            Description = "Fictional Q3 KPI dashboard — three metrics each with qualitative range bands (poor/ok/good), an actual value bar, and a target tick mark."
            Render = fun () -> GraphVG.toSvg BulletCharts.kpiGraph
        }
        {
            FileName = "bullet-manufacturing.html"
            Title = "Bullet Chart (Dark)"
            Description = "Fictional manufacturing quality metrics — four bullet rows on a dark theme showing actual vs target for yield, defects, uptime, and OEE."
            Render = fun () -> GraphVG.toSvg BulletCharts.manufacturingGraph
        }
        {
            FileName = "hexbin-seismic.html"
            Title = "Hexbin Chart"
            Description = "Fictional seismic event density — 600 events binned into flat-top hexagons; color encodes count per bin using the default heatmap scale."
            Render = fun () -> GraphVG.toSvg HexbinCharts.densityGraph
        }
        {
            FileName = "hexbin-collision.html"
            Title = "Hexbin Chart (Dark)"
            Description = "Fictional particle collision density — 800 events from two overlapping Gaussian sources binned on a dark theme."
            Render = fun () -> GraphVG.toSvg HexbinCharts.collisionGraph
        }
        {
            FileName = "ridgeline-response.html"
            Title = "Ridgeline / Joy Plot"
            Description = "Fictional server response-time distributions across five regions — overlapping KDE curves reveal the spread and shift from US-East to AP-East latency profiles."
            Render = fun () -> GraphVG.toSvg RidgelineCharts.responseTimeGraph
        }
        {
            FileName = "ridgeline-exams.html"
            Title = "Ridgeline / Joy Plot (Dark)"
            Description = "Fictional exam score distributions across five annual cohorts — ridgeline stacking shows the gradual improvement in scores from 2020 to 2024."
            Render = fun () -> GraphVG.toSvg RidgelineCharts.examScoreGraph
        }
        {
            FileName = "dumbbell-tutoring.html"
            Title = "Dumbbell Chart"
            Description = "Fictional pass rates by subject before and after a tutoring intervention — a horizontal line connects the two values at each row, dots mark each endpoint."
            Render = fun () -> GraphVG.toSvg DumbbellCharts.tutoringGraph
        }
        {
            FileName = "dumbbell-commute.html"
            Title = "Dumbbell Chart (Dark)"
            Description = "Fictional morning vs evening peak commute times by city district — the connector length encodes the magnitude of the peak-hour difference."
            Render = fun () -> GraphVG.toSvg DumbbellCharts.commuteGraph
        }
        {
            FileName = "bump-sales.html"
            Title = "Bump Chart"
            Description = "Fictional regional sales rankings across five quarters — smooth S-curves trace each region's rise and fall, with dots marking each ranked position."
            Render = fun () -> GraphVG.toSvg BumpCharts.salesRankGraph
        }
        {
            FileName = "bump-languages.html"
            Title = "Bump Chart (Dark)"
            Description = "Fictional programming language popularity rankings from 2019 to 2024 — S-curve interpolation emphasises the crossover moments between languages."
            Render = fun () -> GraphVG.toSvg BumpCharts.langRankGraph
        }
        {
            FileName = "sunburst-headcount.html"
            Title = "Sunburst Diagram"
            Description = "Fictional company headcount — root nodes form the inner ring (Engineering, Product, Marketing) and their teams form the outer ring, with arcs sized by headcount."
            Render = fun () -> GraphVG.toSvg SunburstCharts.headcountGraph
        }
        {
            FileName = "sunburst-energy.html"
            Title = "Sunburst Diagram (Dark)"
            Description = "Fictional energy production mix — Fossil, Renewable, and Nuclear form the inner ring; individual technologies (Coal, Solar, Wind, etc.) form the outer ring."
            Render = fun () -> GraphVG.toSvg SunburstCharts.energyGraph
        }
        {
            FileName = "stacked-bar-revenue.html"
            Title = "Stacked Bar Chart"
            Description = "Fictional quarterly revenue split across Software, Services, and Hardware — each bar shows total revenue with segment fill showing composition."
            Render = fun () -> GraphVG.toSvg StackedBarCharts.revenueGraph
        }
        {
            FileName = "stacked-bar-energy.html"
            Title = "Normalized Stacked Bar"
            Description = "Fictional energy mix by country normalized to 100% — shows the proportional share of Fossil, Nuclear, and Renewable sources across five countries."
            Render = fun () -> GraphVG.toSvg StackedBarCharts.energyMixGraph
        }
        {
            FileName = "stacked-bar-horizontal.html"
            Title = "Horizontal Stacked Bar"
            Description = "Fictional regional support tickets broken down by Email, Chat, and Phone with direct value labels inside each segment."
            Render = fun () -> GraphVG.toSvg StackedBarCharts.horizontalChannelGraph
        }
        {
            FileName = "stacked-bar-diverging.html"
            Title = "Diverging Stacked Bar (Survey)"
            Description = "Fictional team survey sentiment centered at zero — negative responses stack left and positive responses stack right with percentage value labels."
            Render = fun () -> GraphVG.toSvg StackedBarCharts.divergingSurveyGraph
        }
        {
            FileName = "strip-plot-reaction.html"
            Title = "Strip Plot"
            Description = "Fictional reaction-time measurements across three conditions — individual points jittered horizontally to reveal distribution shape without overlap."
            Render = fun () -> GraphVG.toSvg StripPlotCharts.reactionTimeGraph
        }
        {
            FileName = "strip-plot-overlay.html"
            Title = "Strip Plot with Box Overlay"
            Description = "Individual data points layered over a box plot — shows both the full distribution and the five-number summary in one view."
            Render = fun () -> GraphVG.toSvg StripPlotCharts.overlaidGraph
        }
        {
            FileName = "subplots-regional.html"
            Title = "Subplots / Small Multiples"
            Description = "Fictional regional sales across six months — four panels in a 2×2 grid, each with independent axes, showing North, South, East, and West trends."
            Render = fun () -> GraphVG.toSvg SubplotCharts.regionalTrendsGraph
        }
        {
            FileName = "subplots-mixed.html"
            Title = "Subplots — Mixed Types (Dark)"
            Description = "Three chart types rendered side by side in a 1×3 grid — scatter, bar, and line each occupy their own panel with independent scales."
            Render = fun () -> GraphVG.toSvg SubplotCharts.mixedTypesGraph
        }
        {
            FileName = "subplots-log.html"
            Title = "Subplots — Logarithmic Y Scale"
            Description = "Fictional cache and storage latency curves in a 1×2 grid — each panel fits its own positive domain on a base-10 logarithmic Y axis."
            Render = fun () -> GraphVG.toSvg SubplotCharts.logScaleSubplotsGraph
        }
        {
            FileName = "subplots-titled-shared.html"
            Title = "Subplots — Titled & Shared Axes"
            Description = "Fictional quarterly orders across two channels in a 1×2 grid with per-panel titles, shared Y axis, X category labels, and direct bar value labels."
            Render = fun () -> GraphVG.toSvg SubplotCharts.titledSharedCategorySubplotsGraph
        }
        {
            FileName = "slope-satisfaction.html"
            Title = "Slope Chart"
            Description = "Fictional employee satisfaction scores before and after a workplace initiative — slope direction shows who improved and who didn't."
            Render = fun () -> SlopeChart.toSvg SlopeCharts.satisfactionGraph
        }
        {
            FileName = "slope-energy.html"
            Title = "Slope Chart (Dark)"
            Description = "Fictional renewable energy share by country in 2015 vs 2024 — the slope reveals which countries accelerated their transition most."
            Render = fun () -> SlopeChart.toSvg SlopeCharts.energyRankGraph
        }
    ]

let repoUrl = "https://github.com/ChrisNikkel/GraphVG"
let wikiUrl = repoUrl + "/wiki"
let pagesUrl = "https://chrisnikkel.github.io/GraphVG"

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

let escapeHtml (text : string) =
    text
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")

let wikiPageFor (fileName : string) =
    match fileName with
    | "radar-chart.html" -> "Radar Chart docs", "Radar"
    | "pie-chart.html" | "pie-chart-standalone.html" | "donut-chart.html" -> "Pie & Donut docs", "PieChart"
    | name when name.StartsWith("slope-") -> "Slope Chart docs", "SlopeChart"
    | name when name.StartsWith("plot-") -> "Plot docs", "Plot"
    | name when name.StartsWith("theme-") -> "Theme docs", "Theme"
    | "centered-axes.html" | "axis-styles.html" | "date-axis.html" | "dual-axis.html" -> "Axis docs", "Axis"
    | "log-scale.html" -> "Scale docs", "Scale"
    | name when name.StartsWith("subplots-") -> "Graph & Subplots docs", "Graph"
    | _ -> "Series docs", "Series"

let galleryHtml (renderedPages : (ExamplePage * string) list) =
    let cards =
        renderedPages
        |> List.map (fun (page, svg) ->
            let title = escapeHtml page.Title
            let description = escapeHtml page.Description
            "<article class=\"card\">"
            + "<a class=\"frame\" href=\"" + page.FileName + "\">" + svg + "</a>"
            + "<div class=\"copy\">"
            + "<h2>" + title + "</h2>"
            + "<p>" + description + "</p>"
            + "<a href=\"" + page.FileName + "\">Open full page</a>"
            + "</div>"
            + "</article>")
        |> String.concat "\n"
    let css =
        "html,body{margin:0;padding:0;background:#f3efe7;color:#1f2a31;font-family:Georgia,\"Iowan Old Style\",serif;}"
        + "body{padding:40px 24px 56px;}"
        + ".wrap{max-width:1320px;margin:0 auto;}"
        + ".topbar{display:flex;flex-wrap:wrap;gap:18px;margin:0 0 18px;font-size:15px;}"
        + ".topbar a{color:#0d5c63;text-decoration:none;font-weight:700;}"
        + ".topbar a:hover{text-decoration:underline;}"
        + "h1{margin:0 0 12px;font-size:44px;line-height:1.05;}"
        + ".intro{max-width:760px;font-size:18px;line-height:1.5;margin:0 0 28px;color:#43505a;}"
        + ".grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:22px;}"
        + ".card{background:#fffdf8;border:1px solid #d8cfbf;border-radius:22px;overflow:hidden;box-shadow:0 18px 44px rgba(47,36,18,0.08);display:flex;flex-direction:column;}"
        + ".frame{display:flex;align-items:center;justify-content:center;padding:18px;background:linear-gradient(180deg,#f8f4ec 0%,#efe5d4 100%);border-bottom:1px solid #e2d8c8;cursor:pointer;}"
        + ".frame:hover{background:linear-gradient(180deg,#f0ead8 0%,#e5d8c4 100%);}"
        + ".frame svg{display:block;width:100%;height:auto;}"
        + ".copy{padding:18px 18px 20px;}"
        + ".copy h2{margin:0 0 10px;font-size:24px;}"
        + ".copy p{margin:0 0 14px;line-height:1.45;color:#5a6470;}"
        + ".copy a{color:#0d5c63;text-decoration:none;font-weight:600;}"
        + ".copy a:hover{text-decoration:underline;}"
        + "@media (max-width:720px){body{padding:24px 16px 40px;}h1{font-size:34px;}}"
    "<!DOCTYPE html>\n"
    + "<html>\n"
    + "<head>\n"
    + "<meta charset=\"utf-8\" />\n"
    + "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />\n"
    + "<title>GraphVG Example Gallery</title>\n"
    + "<style>" + css + "</style>\n"
    + "</head>\n"
    + "<body>\n"
    + "<main class=\"wrap\">\n"
    + "<nav class=\"topbar\">"
    + "<a href=\"" + repoUrl + "\">GitHub Repo</a>"
    + "<a href=\"" + wikiUrl + "\">Wiki &amp; API Docs</a>"
    + "</nav>\n"
    + "<h1>GraphVG Example Gallery</h1>\n"
    + "<p class=\"intro\">All " + string renderedPages.Length + " GraphVG examples rendered as inline SVG — covering line, step line, area, stacked area, streamgraphs, bar, waterfall, bubble, heatmap, calendar heatmap, histogram, box plot, violin plot, ridgeline, hexbin, treemap, sunburst, subplots, slope, radar, pie, donut, and symbolic plots.</p>\n"
    + "<section class=\"grid\">\n"
    + cards + "\n"
    + "</section>\n"
    + "</main>\n"
    + "</body>\n"
    + "</html>\n"

let examplePageHtml homeFileName (page : ExamplePage) (svg : string) =
    let title = escapeHtml page.Title
    let description = escapeHtml page.Description
    let wikiLabel, wikiSlug = wikiPageFor page.FileName
    let svgFileName = Path.GetFileNameWithoutExtension(page.FileName) + ".svg"
    let css =
        "html,body{margin:0;padding:0;background:#f3efe7;color:#1f2a31;font-family:Georgia,\"Iowan Old Style\",serif;}"
        + "body{padding:28px 18px 36px;}"
        + ".wrap{max-width:1180px;margin:0 auto;}"
        + ".nav{display:flex;flex-wrap:wrap;align-items:center;gap:18px;margin-bottom:20px;}"
        + ".nav a{color:#0d5c63;text-decoration:none;font-weight:700;letter-spacing:0.02em;}"
        + ".nav a:hover{text-decoration:underline;}"
        + "h1{margin:0 0 10px;font-size:40px;line-height:1.05;}"
        + ".intro{max-width:760px;margin:0 0 22px;color:#53616c;font-size:18px;line-height:1.45;}"
        + ".panel{background:#fffdf8;border:1px solid #d8cfbf;border-radius:24px;padding:18px;box-shadow:0 18px 44px rgba(47,36,18,0.08);}"
        + ".panel svg{display:block;width:min(100%,980px);height:auto;margin:0 auto;}"
        + "@media (max-width:720px){body{padding:20px 12px 28px;}h1{font-size:32px;}.intro{font-size:16px;}}"
    "<!DOCTYPE html>\n"
    + "<html>\n"
    + "<head>\n"
    + "<meta charset=\"utf-8\" />\n"
    + "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />\n"
    + "<title>" + title + " — GraphVG</title>\n"
    + "<style>" + css + "</style>\n"
    + "</head>\n"
    + "<body>\n"
    + "<main class=\"wrap\">\n"
    + "<nav class=\"nav\">"
    + "<a href=\"" + homeFileName + "\">← Back to examples</a>"
    + "<a href=\"" + wikiUrl + "/" + wikiSlug + "\">" + escapeHtml wikiLabel + "</a>"
    + "<a href=\"examples/" + svgFileName + "\">Raw SVG</a>"
    + "<a href=\"" + repoUrl + "\">GitHub</a>"
    + "</nav>\n"
    + "<h1>" + title + "</h1>\n"
    + "<p class=\"intro\">" + description + "</p>\n"
    + "<section class=\"panel\">\n"
    + svg + "\n"
    + "</section>\n"
    + "</main>\n"
    + "</body>\n"
    + "</html>\n"

let writeGallerySite outputDirectory (renderedPages : (ExamplePage * string) list) =
    Directory.CreateDirectory(outputDirectory) |> ignore
    let examplesSvgDir = Path.Combine(outputDirectory, "examples")
    Directory.CreateDirectory(examplesSvgDir) |> ignore
    File.WriteAllText(Path.Combine(outputDirectory, ".nojekyll"), "")
    let writtenPages =
        renderedPages
        |> List.map (fun (page, svg) ->
            let htmlPath = Path.Combine(outputDirectory, page.FileName)
            File.WriteAllText(htmlPath, examplePageHtml "index.html" page svg)
            let svgFileName = Path.GetFileNameWithoutExtension(page.FileName) + ".svg"
            File.WriteAllText(Path.Combine(examplesSvgDir, svgFileName), svg)
            htmlPath)
    let indexPath = Path.Combine(outputDirectory, "index.html")
    File.WriteAllText(indexPath, galleryHtml renderedPages)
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
let renderedExamples = examples |> List.map (fun page -> page, page.Render ())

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

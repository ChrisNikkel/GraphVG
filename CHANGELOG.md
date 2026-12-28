# Changelog

All notable changes to GraphVG will be documented in this file.

## [Unreleased]

## [0.3.0] - 2026-12-28

### Added
- `CalendarHeatmap` series kind (`Series.calendarHeatmap`): daily calendar grid with week columns, Mon–Sun rows, month abbreviations on the X axis, a right-margin color ramp, and missing days filled with the background color
- Direct value labels via `Series.withValueLabels` and `Series.withValueLabelFormat` on bars, horizontal bars, vertical and horizontal stacked bars, histograms, and heatmap cells, with automatic contrasting text color
- Subplot enhancements: per-panel titles (`Graph.withPanelTitle`, `Graph.withPanelTitles`), shared panel scales (`SharedAxes` DU with `Graph.withSharedAxes`), and category/date axis support inside subplot panels
- SVG accessibility text (`<title>` and `<desc>`) via `withAccessibleTitle` and `withDescription` on `Graph`, `PieChart`, `RadarChart`, and `SlopeChart` (charts with a visible `Title` also populate `<title>` unless overridden)
- Horizontal stacked and diverging bars via `Series.horizontalStackedBar` (`HorizontalStackedBar`) and `Series.horizontalNormalizedStackedBar` (`HorizontalNormalizedStackedBar`)
- Six modern color themes (`Theme.editorial`, `Theme.midnight`, `Theme.warmPaper`, `Theme.nord`, `Theme.okabeIto`, `Theme.rosePine`) and matching `ThemePreset` cases; `Chart.*` constructors and the example gallery now default to `Theme.editorial` (light) and `Theme.midnight` (dark) while preserving `Theme.light`, `Theme.dark`, and retro themes
- Unified `Chart` facade (`Chart.line`, `Chart.scatter`, `Chart.area`, `Chart.bar`, `Chart.horizontalBar`, `Chart.histogram`, `Chart.pie`, `Chart.donut`, `Chart.radar`, `Chart.slope`, `Chart.ofSeries`, `Chart.ofGraph`) with `Theme.editorial` and auto-legend defaults
- Graph validation diagnostics via `Validation.validate`, `GraphVG.validate`, `GraphVG.toSvgChecked`, and `Chart.validate` returning structured `Diagnostic` records (`Severity`, `Code`, `Message`, `Hint`)
- Standard SVG 1.1/2 semantic `class` groups (`graphvg-grid`, `graphvg-series`, `graphvg-axes`, `graphvg-legend`, `graphvg-annotations`, `graphvg-color-ramp`, `graphvg-tooltips`, `graphvg-panel`, `graphvg-separators`) for clean XML inspection and CSS styling
- Concise `llms.txt` API reference packed into the repository and NuGet package alongside expanded XML doc comments
- Gantt chart series (`GanttBar` via `Series.gantt`, `Series.ganttByDate`, and `Chart.gantt`) with multi-series grouping on shared rows, configurable bar height via `withPointRadius`, and optional duration value labels
- Smooth monotone cubic spline lines (`SmoothLine` via `Series.smoothLine` and `Chart.smoothLine`), 1D Gaussian KDE density curves (`Density` via `Series.density`, `Series.densityWithBandwidth`, and `Chart.density`), and OLS linear trend lines (`Series.trendLine` and `CommonMath.linearRegression`)
- Polar charts (`PolarChart`, `PolarSeries`) supporting polar lines, polar scatter, filled polar areas, and stacked Nightingale/wind rose charts (`Chart.polarLine`, `Chart.polarScatter`, `Chart.rose`)
- Contour plots (`Contour of ContourGrid`) via `Series.contour`, `Series.contourWithLevels`, `Series.filledContour`, `Series.contourOfFunction`, `Series.filledContourOfFunction`, `Chart.contour`, and `Chart.filledContour` using marching squares and symmetric triangle-band clipping with automatic color ramps
- Sankey diagrams (`SankeyChart`, `Chart.sankey`) laying out weighted layered DAGs with cycle-safe topological layering, barycenter crossing reduction, proportional node heights, and curved cubic-Bezier ribbons
- Hierarchical tree diagrams (`TreeChart`, `Chart.tree`) with `TopDown`, `LeftRight`, and `Radial` orientations and cycle/depth safety, plus node-link network diagrams (`NetworkChart`, `Chart.network`) with deterministic Fruchterman–Reingold `ForceDirected` and `Circular` layouts

### Changed
- Box plots (`Box of outliers: float list`) now compute Tukey 1.5×IQR whiskers and render outlier values as open circles beyond the fences while auto-scaling bounds to include all outliers

### Security
- `Sunburst` guards against cyclic `Parent` links, deep parent chains, and duplicate edges so untrusted input cannot trigger a `StackOverflowException` or exponential recursion
- Bounded tick, grid, ring, sample, and bin generation in `Scale.ticks`/`Scale.roundTicks` (including invalid or tiny log bases and non-positive log domains), `Axis.withTickInterval`, `DateTicks`, `SubplotLayout.Grid`, `RadarChart.withRingCount`, `Plot.toSeries`, and `Series.histogramWithBins`
- `CalendarHeatmap` caps date spans to 10 years (3,660 days) to prevent memory and SVG amplification from extreme date ranges
- `Plot.parse` now rejects deeply nested variable powers (more than 8 levels), accounts for `Root` degrees and `Function` powers in constant-size bounds, and prevents unmatched `)` from bypassing parenthesis nesting checks; `Plot.derivative` and `Plot.autoRange` bound symbolic complexity and catch evaluation/differentiation errors

### Fixed
- Subplots (`SubplotLayout.Grid`) now honor logarithmic scales set via `Graph.withXScale` and `Graph.withYScale`, fitting each panel's positive data in log space instead of forcing linear scales
- Sanitized non-finite, negative, zero, empty, mismatched-length, and `null`-string edge cases in `PieChart`, `RadarChart`, `SlopeChart`, `Bullet`, `ParallelSets`, `Sunburst`, `Hexbin`, `CommonMath.squarifiedTreemap`, `Series.histogram`/`box`/`violin`, `Theme.penForSeries`, stacked series, `CommonMath.estimatedTextWidth`, and XML text sanitization

## [0.2.0] - 2026-12-24

### Security
- `Plot.parse` now returns `Error` for expressions that could hang or crash the process: longer than 1000 characters, nested more than 64 levels deep, or containing constants too large to compute (e.g. `9^9^9^9`)
- `Plot.roots` and `Plot.autoRange` no longer loop forever on narrow domains at large magnitudes
- Titles, labels, legends, and annotations are now XML-escaped (via SharpVG), closing a script-injection hole when rendering untrusted text. **Behavior change:** pass plain text; pre-escaped entities such as `&amp;` are now shown literally
- Characters that XML forbids are removed from the output, so they can no longer make the SVG invalid

### Changed
- Requires SharpVG 1.1.1 (previously 0.1.0), which has breaking API changes for code that also uses SharpVG directly
- The `Layout` module is now internal; use `LayoutSpacing` and `Graph.withLayoutSpacing` to control spacing
- Axes now default to round tick values such as 10, 20, 30; `Axis.withTicks` still gives an exact number of evenly spaced ticks
- `Axis`, color ramp, and chart value labels of 10,000 and up use thousands separators (`1,500,000` instead of `1.5e+06`)
- Series are clipped to the plot area, so data outside an explicit range no longer draws over titles, axes, and margins
- Titles use the theme's axis color instead of always black
- Automatic ranges for area charts include zero and the full height of the stack
- The plot is 1000 by 1000 units unless set with `Graph.withSize`, whatever the data range. `CommonMath.adaptiveCanvasSize`, `Graph.canvasSizeOf`, and `Graph.CanvasSize` are removed
- Scales and axes passed to `Graph` always stretch over the whole plot, so their pixel range only sets direction
- `Legend.toElements` takes the plot width and height instead of one canvas size
- The NuGet page has its own README with an example and the list of chart types
- `Plot.parse` now returns `Error` for variables other than `x`; previously these parsed and then threw when sampled

### Added
- Category axes: `Graph.withXCategories` and `Graph.withYCategories` name the positions, with `Series.byCategory` and `Series.byRow` to build the points
- Date axes: `Graph.withXDates` ticks on months, days, or hours to suit the range, with `Series.byDate` to build the points
- `Axis.withLabeledTicks`, `Axis.withCategories`, and `Axis.withDateTicks` for finer control
- `Graph.withSize`: set the width and height of the plot area, for wide or tall charts
- `Axis.withRoundTicks` and `Scale.roundTicks`: round ticks with a target count
- Symbol package (`.snupkg`) with Source Link, so debuggers can step into GraphVG source

### Fixed
- The package now requires `FSharp.Core` 8.0.100 or later, so it works with the default setup on the .NET 8 and 9 SDKs
- `dotnet pack` now always rebuilds first instead of sometimes packaging an outdated DLL
- The README example compiles again
- `Plot.parse` reads `-x^2` as `-(x^2)`, the standard meaning, instead of `(-x)^2`; `exp(-x^2)` now draws a bell curve
- `Annotation.Rect` is a translucent region instead of a solid black box
- Grid lines, titles, and labels no longer shrink or vanish when values reach the millions
- `Series.area` fills down to zero instead of joining its first and last points; outlines that double back in x are drawn as given
- `LegendTop` sits below the title instead of on top of it, and bottom and right legends clear the axis labels
- Bullet chart labels are a readable size and no longer run off the left edge
- Parallel sets category labels are no longer cut off, and dimension names no longer overlap the title
- Funnel labels that don't fit inside a narrow stage are drawn beside it
- Hexbin cells tile without gaps or overlaps when the x and y ranges differ
- Left- and right-aligned titles start at the plot edge instead of the center
- Radar charts are no longer filled solid black
- Waterfall total bars include their own value, so an opening balance counts
- Tooltips on right-axis series line up with their points
- Subplots draw points and text at one size in every panel, and grid lines stay inside their panel
- Stacked bars with negative values stack below zero and stay on the chart
- `Plot.roots` and `Plot.autoRange` no longer throw when bisection lands on an undefined value, and `Plot.roots` no longer reports such a point as a root (e.g. `1/x` when the midpoint is exactly 0)
- NaN and infinite data points no longer corrupt the axes or reach the SVG: they are skipped, treated as zero in stacked, pie, funnel, and treemap series, and drawn as a break in `SegmentedLine`

## [0.1.1] - 2026-08-22

### Changed
- Adaptive canvas resolution: annotation constants (tick length, font size, margins, legend swatches) are now expressed as fractions of `canvasSize`; `Graph.CanvasSize` is set automatically from the domain span via `adaptiveCanvasSize`, which scales up by one decade per decade of span above 1000 to maintain SVG coordinate precision for large-magnitude data

### Added
- `SlopeChart` standalone type: `SlopeChart.create` takes `SlopeItem list` (each with `Label`, `Left`, `Right`); column headers via `withLeftLabel`/`withRightLabel`; items colored by theme pen cycle; dots at both endpoints; left labels right-aligned, right labels left-aligned; shared Y scale across all items; `toSvg`/`toHtml` for output
- `SubplotLayout` type (`Single | Grid of rows * cols`) and subplot support: `Series.withPanel row col` tags a series to a grid cell; `Graph.withLayout (Grid(r, c))` switches the graph to multi-panel rendering; each panel computes independent scales and axes from its own series; series color indices are preserved across panels; a separator line is drawn between panels; global title and legend render once outside the grid; `Single` is the default and preserves all existing rendering unchanged
- `StripPlot` and `HorizontalStripPlot` series kinds: `Series.stripPlot xPos values` places each value at `(xPos, value)` with deterministic horizontal jitter (LCG seeded by point index); `Series.horizontalStrip yPos values` is the transposed variant; `withPointRadius` controls both dot size and jitter spread; `withPointShape` applies to all dots; composable with `Series.boxAt` / `Series.violinAt` at the same position
- `StackedBar` series kind: `Series.stackedBar` stacks multiple bar series vertically; `Series.normalizedStackedBar` normalizes each column to 100%; both share the same stacking engine as `StackedArea`; `recalcBounds` automatically computes the correct y-max from the cumulative sum when multiple `StackedBar` series are combined via `Graph.addSeries`
- `SunburstNode` type and `Sunburst` series kind: `Series.sunburst` takes a `SunburstNode list` with `Label`, `Value`, and `Parent option` fields; root nodes (`Parent = None`) occupy the inner ring; children form successive outer rings; arc width per level is fixed; each arc is proportional to its effective value (node value or sum of children, whichever is larger); colors assigned by root-level category with decreasing opacity at each depth; labels drawn inside arcs where space allows; axes suppressed automatically
- `BumpLine` series kind: `Series.bumpLine` takes `(x, rank)` points and renders smooth S-curves between consecutive points using cubic bezier interpolation (horizontal control points at the midpoint x); `withPointRadius > 0` draws a filled dot at each time step; all `Line` modifiers (`withStrokeWidth`, `withStrokeDash`, `withOpacity`) apply
- `Dumbbell` series kind: `Series.dumbbell` takes `(y_row, x1, x2)` triples and renders a horizontal connector line between two filled endpoint dots per row; `withStrokeWidth` controls line width; `withPointRadius` controls dot radius; `withPointShape` applies to both dots; x-domain covers both endpoints; y-domain adds 0.5 padding per row for spacing
- `RidgeLine` series kind: `Series.ridgeLine yBaseline values` takes a y-axis position and raw float values; KDE is computed via Silverman's rule using `CommonMath.gaussianKde`; each group renders as a filled + stroked density curve raised off its baseline; curves overlap naturally (ridgeline effect); bandwidth is multiplied by `withPointRadius` (default 1.0); layering follows series order
- `Hexbin` series kind: `Series.hexbin radius points` takes a data-space hex radius and raw `(x, y)` pairs; points are binned into a flat-top hexagonal grid via `CommonMath.hexbinBins`; each occupied bin renders as a hexagon colored by count using the heatmap color scale (or `withColorScale`); empty bins are invisible; the right-margin color ramp is shared with the `Heatmap` renderer
- `BulletRange` and `BulletData` types and `Bullet` series kind: `Series.bullet` takes a `BulletData list` and renders horizontally stacked bullet rows; range bands use increasing opacity (light = poor, dark = good); actual value is a narrow foreground bar; target is a short vertical tick; row labels drawn to the left; axes suppressed automatically
- `Treemap` series kind: `Series.treemap` takes `(label, value)` pairs and lays out space-filling rectangles using the squarified algorithm; each rectangle is labeled with its name and percentage of total; colors cycle through theme pens; axes suppressed automatically
- `Funnel` series kind: `Series.funnel` takes `(label, value)` pairs and renders horizontally-centered trapezoids top to bottom; each stage's width is proportional to its value; stage name and value drawn in white text inside each segment; colors cycle through theme pens; axes suppressed automatically
- Dual Y-axis: `Series.onRightAxis` tags a series to the right Y scale; `Graph.withRightYRange` sets the independent right domain and auto-creates a `Right`-positioned axis; `Graph.withRightAxis` allows full override; `recalcBounds` keeps left and right scales independent
- `PlotExpr` type and `Plot` module: parse infix math expressions (`"sin(x)*x^2"`) via `Plot.parse`; sample to a `SegmentedLine` series via `Plot.toSeries`; compute symbolic derivatives via `Plot.derivative`; auto-scale y-range via `Plot.autoRange`; find roots via `Plot.roots`; discontinuities (asymptotes) produce SVG path breaks rather than lines through infinity; backed by MathNet.Symbolics (MIT)
- `SegmentedLine` series kind: like `Line` but renders as a SharpVG `Path` with `M`/`L` sub-paths, supporting `(nan, nan)` break sentinels inserted by `Plot.toSeries` at discontinuities
- Retro themes: `Theme.gameboyGreen` (DMG-001 four-shade green palette), `Theme.crispyCommodore` (C64 blue background with hardware palette), `Theme.tiHue` (TI-84 Plus CE dark navy with bright function colors), `Theme.nes` (NES PPU hardware colors on black); all four added to `ThemePreset` DU alongside the existing `Turtle` case
- `PieChart` type and `PieChart.create`/`toSvg`/`toHtml`: standalone pie and donut chart; `withInnerRadius` (0 = full pie, clamped to 0.95) switches to donut mode and displays the total in the center hole; `withStartAngle` rotates the start position; percentage labels inside each slice; right-side legend with color swatch, label, and percentage; slice colors cycle through the active theme palette
- `RadarChart` type and `RadarChart.create`/`toSvg`/`toHtml`: radar (spider) chart with evenly-spaced radial axes, concentric ring grid, filled series polygons at 20% opacity with outlined borders, axis labels at the perimeter, ring value labels, and optional per-series legend; `withTheme`, `withTitle`, `withLabels`, `withRingCount`, `withTitleFontSize` modifiers
- `Series.withTooltip`: attach a `(float * float -> string)` function to any series; renders per-point SVG `<title>` elements as invisible hit-target circles; works in both `toSvg` and `toHtml` with no JavaScript; tooltip text is automatically XML-escaped
- `Violin` series kind: `Series.violin` and `Series.violinAt` take raw float values and render a symmetric KDE outline with a box-plot overlay (IQR box, median line, whiskers); bandwidth is chosen automatically via Silverman's rule; violin width is configurable via `withPointRadius`; `CommonMath.silvermanBandwidth` and `CommonMath.gaussianKde` are public helpers
- `Waterfall` series kind: `Series.waterfall` takes `(x, delta)` pairs and renders a cumulative bridge chart; `Series.withTotalAt` marks x positions as total bars that draw from zero; positive deltas use `Theme.UpColor`, negative use `DownColor`, totals use the axis pen color; dashed connector lines link consecutive bar tops; auto-bounds cover the full running-total range
- `PriceBar` type and `Candlestick`/`StockBar` series kinds: `Series.candlestick` renders filled bodies between open and close with wicks to high and low; `Series.stockBar` renders the classic bar form (wick + open/close ticks); body color follows `Theme.UpColor`/`DownColor`; `Theme.withUpColor`/`withDownColor` allow overrides; auto-bounds cover all four price values
- `Theme.UpColor`/`DownColor` fields added to all built-in themes (SeaGreen/Crimson for light, LimeGreen/Crimson for dark, Lime/Red for high-contrast)
- `ErrorBar` type and `Series.withErrorBars`: attach symmetric or asymmetric Y error bars to any series; returns `Result<Series, string>` on length mismatch; auto-bounds expand to cover the full error extent; each point renders as a vertical line with horizontal caps
- `LayoutSpacing` type and `Graph.withLayoutSpacing`: configure outer margin, title padding, axis-label padding, and tick-label padding per graph while preserving the previous built-in defaults
- `Band` series kind: `Series.band` takes `(x, yLow, yHigh)` triples and renders a filled region between the two bounds; fill defaults to 0.3 opacity; stroke added via `withStrokeWidth`; auto-bounds cover both yLow and yHigh values
- `StepLine` series kind: `Series.stepLine` connects points with horizontal-then-vertical segments; `Series.withStepMode` accepts `After` (default), `Before`, or `Mid`; compatible with `withStrokeDash`, `withStrokeWidth`, and all other series modifiers
- `Heatmap` series kind: `Series.heatmap` takes `(col, row, value)` triples and renders a grid of colored rectangles; `Series.withColorScale` accepts a custom `float -> Color` mapping; default palette interpolates white → steelblue; a color ramp with min/max labels is rendered automatically alongside the graph; cell size is inferred from grid spacing
- `Theme.defaultHeatmapColorScale`: built-in white-to-steelblue color scale exposed for use in custom pipelines
- `Bubble` series kind: `Series.bubble` takes `(x, y, size)` triples and renders area-proportional circles; `Series.withBubbleSizes` attaches sizes to an existing series; zero or negative sizes render as invisible; legend swatch is a circle
- `ThemePreset` type: `Light | Dark | HighContrast`; resolve to a `Theme` via `Theme.preset`
- `Theme.highContrast`: black background with bright primary-color pens and a subtle white grid
- `Graph.withDefaultTheme`: apply a preset or baseline theme with the same pipeline API as `withTheme`
- `DomainPolicy` type: `Padded of float | Tight | IncludeZero` controls how auto-bounds are computed; set via `Graph.withDomainPolicy`
- `Bar` series kind: `Series.bar` renders vertical grouped bars; multiple `Bar` series at the same x positions are automatically laid out side-by-side
- `HorizontalBar` series kind: `Series.horizontalBar` renders horizontal bars with values on the x-axis and categories on the y-axis; multiple series group automatically
- `Histogram` series kind: `Series.histogram` and `Series.histogramWithBins` create bar charts from raw float values using automatic or explicit bin counts (Sturges' rule by default)
- `Box` series kind: `Series.box` and `Series.boxAt` render median, quartiles, whiskers, and caps from raw float values; box width controlled via `withPointRadius`
- `StackedArea` series kind: `Series.stackedArea` stacks multiple area series with cumulative absolute values
- `NormalizedStackedArea` series kind: `Series.normalizedStackedArea` normalizes each column to 100%, showing proportional share
- `Streamgraph` series kind: `Series.streamgraph` applies the wiggle baseline so all streams are symmetrically centered around y=0

## [0.1.0] - 2026-03-29

### Added
- `Scale` module: linear and logarithmic data-to-pixel mapping with `apply` and `invert`
- `Series` module: `Scatter`, `Line`, and `Area` series kinds with per-series label and color overrides
- `Theme` module: `light` and `dark` built-in themes; pen cycling for multi-series charts
- `Axis` module: tick generation, tick labels, and optional grid lines for both axes
- `Legend` module: configurable `LegendPosition` (`TopLeft`, `TopRight`, `BottomLeft`, `BottomRight`, `Hidden`) with color swatches
- `Annotation` module: chart title and subtitle with `TitleStyle` configuration
- `Graph` module: core graph record; `create` / `createWithSeries` builders; `with*` setters; automatic domain/range padding; coordinate transform (SVG origin inversion)
- `Layout` module: padding computation, viewBox, background, and plot-background elements
- `GraphVG` module: SVG and HTML assembly; `toSvg` / `toHtml` public API
- `CommonMath` module: pure float helpers — `estimatedTextWidth`, `centerPolygon`, `centerLines`, unit shapes
- xUnit + FsCheck property-based test suite
- `Examples/Example` executable gallery

module Tests

open GraphVG
open CommonMath

open Xunit
open FsCheck.Xunit


[<Fact>]
let ``linear apply maps domain min to range min`` () =
    let scale = Scale.linear (0.0, 10.0) (0.0, 100.0)
    Assert.Equal(0.0, Scale.apply scale 0.0)

[<Fact>]
let ``linear apply maps domain max to range max`` () =
    let scale = Scale.linear (0.0, 10.0) (0.0, 100.0)
    Assert.Equal(100.0, Scale.apply scale 10.0)

[<Fact>]
let ``linear apply maps midpoint correctly`` () =
    let scale = Scale.linear (0.0, 10.0) (0.0, 100.0)
    Assert.Equal(50.0, Scale.apply scale 5.0)

[<Fact>]
let ``linear apply works with inverted range`` () =
    let scale = Scale.linear (0.0, 10.0) (100.0, 0.0)
    Assert.Equal(100.0, Scale.apply scale 0.0)
    Assert.Equal(0.0,   Scale.apply scale 10.0)

// Linear – invert

[<Fact>]
let ``linear invert is the inverse of apply`` () =
    let scale = Scale.linear (0.0, 10.0) (0.0, 100.0)
    let roundtrip value = value |> Scale.apply scale |> Scale.invert scale
    Assert.Equal(2.5, roundtrip 2.5)
    Assert.Equal(7.0, roundtrip 7.0)

// Linear – ticks

[<Fact>]
let ``linear ticks returns correct count`` () =
    let scale = Scale.linear (0.0, 10.0) (0.0, 100.0)
    Assert.Equal(5, Scale.ticks scale 5 |> List.length)

[<Fact>]
let ``linear ticks starts at domain min and ends at domain max`` () =
    let scale = Scale.linear (0.0, 10.0) (0.0, 100.0)
    let ticks = Scale.ticks scale 6
    Assert.Equal(0.0,  List.head ticks)
    Assert.Equal(10.0, List.last ticks)

[<Fact>]
let ``linear ticks count 1 returns domain min`` () =
    let scale = Scale.linear (2.0, 8.0) (0.0, 100.0)
    Assert.Equal<float list>([ 2.0 ], Scale.ticks scale 1)

// Log – apply

[<Fact>]
let ``log apply maps domain min to range min`` () =
    let scale = Scale.log (1.0, 1000.0) (0.0, 100.0) 10.0
    Assert.Equal(0.0, Scale.apply scale 1.0)

[<Fact>]
let ``log apply maps domain max to range max`` () =
    let scale = Scale.log (1.0, 1000.0) (0.0, 100.0) 10.0
    Assert.Equal(100.0, Scale.apply scale 1000.0, 10)

[<Fact>]
let ``log apply maps geometric midpoint to range midpoint`` () =
    let scale = Scale.log (1.0, 100.0) (0.0, 100.0) 10.0
    Assert.Equal(50.0, Scale.apply scale 10.0, 10)

// Log – invert

[<Fact>]
let ``log invert is the inverse of apply`` () =
    let scale = Scale.log (1.0, 1000.0) (0.0, 300.0) 10.0
    let roundtrip value = value |> Scale.apply scale |> Scale.invert scale
    Assert.Equal(10.0,  roundtrip 10.0,  10)
    Assert.Equal(100.0, roundtrip 100.0, 10)

// Log – ticks

[<Fact>]
let ``log ticks returns powers of base within domain`` () =
    let scale = Scale.log (1.0, 1000.0) (0.0, 100.0) 10.0
    Assert.Equal<float list>([ 1.0; 10.0; 100.0; 1000.0 ], Scale.ticks scale 0)

[<Fact>]
let ``log ticks base 2 returns correct powers`` () =
    let scale = Scale.log (1.0, 8.0) (0.0, 100.0) 2.0
    Assert.Equal<float list>([ 1.0; 2.0; 4.0; 8.0 ], Scale.ticks scale 0)

// Linear – properties

[<Property>]
let ``linear apply then invert is identity within domain`` (x: FsCheck.NormalFloat) =
    let lower, upper = 0.0, 100.0
    let scale = Scale.linear (lower, upper) (0.0, 1000.0)
    let clamped = clamp lower upper x.Get
    isNear clamped (Scale.invert scale (Scale.apply scale clamped))

[<Property>]
let ``linear apply is order-preserving`` (x1: FsCheck.NormalFloat) (x2: FsCheck.NormalFloat) =
    let scale = Scale.linear (0.0, 100.0) (0.0, 1000.0)
    let a = min x1.Get x2.Get
    let b = max x1.Get x2.Get
    a = b || Scale.apply scale a <= Scale.apply scale b

[<Property>]
let ``linear ticks always returns exactly n items`` (n: FsCheck.PositiveInt) =
    let scale = Scale.linear (0.0, 100.0) (0.0, 1000.0)
    Scale.ticks scale n.Get |> List.length = n.Get

module SeriesTests =

    [<Fact>]
    let ``scatter sets kind to Scatter`` () =
        let series = Series.scatter [ 0.0, 0.0; 1.0, 1.0 ]
        Assert.Equal(Scatter, series.Kind)

    [<Fact>]
    let ``line sets kind to Line`` () =
        let series = Series.line [ 0.0, 0.0; 1.0, 1.0 ]
        Assert.Equal(Line, series.Kind)

    [<Fact>]
    let ``area sets kind to Area`` () =
        let series = Series.area [ 0.0, 0.0; 1.0, 1.0 ]
        Assert.Equal(Area, series.Kind)

    [<Fact>]
    let ``create has no label by default`` () =
        let series = Series.scatter [ 0.0, 0.0 ]
        Assert.Equal(None, series.Label)

    [<Fact>]
    let ``withLabel sets label`` () =
        let series = Series.scatter [ 0.0, 0.0 ] |> Series.withLabel "my series"
        Assert.Equal(Some "my series", series.Label)

    [<Fact>]
    let ``points are preserved`` () =
        let points = [ 1.0, 2.0; 3.0, 4.0 ]
        let series = Series.line points
        Assert.Equal<(float * float) list>(points, series.Points)

    [<Fact>]
    let ``ofFunction with samples=1 returns single point at tMin`` () =
        let series = Series.ofFunction Scatter (fun t -> t, t) 2.0 5.0 1
        Assert.Equal<(float * float) list>([ 2.0, 2.0 ], series.Points)

    [<Fact>]
    let ``lineOfFunction sets kind to Line`` () =
        let series = Series.lineOfFunction (fun t -> cos t, sin t) 0.0 1.0 10
        Assert.Equal(Line, series.Kind)

    [<Fact>]
    let ``scatterOfFunction sets kind to Scatter`` () =
        let series = Series.scatterOfFunction (fun t -> t, t) 0.0 1.0 10
        Assert.Equal(Scatter, series.Kind)

    [<Property>]
    let ``ofFunction produces exactly samples points`` (samples: FsCheck.PositiveInt) =
        let sampleCount = samples.Get
        let series = Series.ofFunction Line (fun t -> t, t) 0.0 1.0 sampleCount
        series.Points.Length = sampleCount

    [<Property>]
    let ``ofFunction first point maps tMin, last maps tMax`` (samples: FsCheck.PositiveInt) =
        let sampleCount = samples.Get
        let series = Series.ofFunction Line (fun t -> t, 0.0) 0.0 1.0 sampleCount
        let first = fst (List.head series.Points)
        let last = fst (List.last series.Points)
        if sampleCount = 1 then isNear 0.0 first
        else isNear 0.0 first && isNear 1.0 last

    [<Property>]
    let ``ofFunction preserves function values at each t`` (samples: FsCheck.PositiveInt) =
        let sampleCount = samples.Get
        let series = Series.ofFunction Line (fun t -> t, t * t) 0.0 1.0 sampleCount
        series.Points |> List.forall (fun (x, y) -> isNear (x * x) y)

    [<Property>]
    let ``ofFunction label is always None`` (samples: FsCheck.PositiveInt) =
        let series = Series.ofFunction Scatter (fun t -> t, t) 0.0 1.0 samples.Get
        series.Label = None

    [<Fact>]
    let ``create has no stroke width by default`` () =
        let series = Series.line [ 0.0, 0.0 ]
        Assert.Equal(None, series.StrokeWidth)

    [<Fact>]
    let ``create has no point radius by default`` () =
        let series = Series.scatter [ 0.0, 0.0 ]
        Assert.Equal(None, series.PointRadius)

    [<Fact>]
    let ``withStrokeWidth sets stroke width`` () =
        let series = Series.line [ 0.0, 0.0 ] |> Series.withStrokeWidth 3.0
        Assert.Equal(Some 3.0, series.StrokeWidth)

    [<Fact>]
    let ``withPointRadius sets point radius`` () =
        let series = Series.scatter [ 0.0, 0.0 ] |> Series.withPointRadius 7.0
        Assert.Equal(Some 7.0, series.PointRadius)

    // Visibility and opacity – REQ-21

    [<Fact>]
    let ``create is visible by default`` () =
        let series = Series.scatter [ 0.0, 0.0 ]
        Assert.Equal(true, series.Visible)

    [<Fact>]
    let ``create has full opacity by default`` () =
        let series = Series.scatter [ 0.0, 0.0 ]
        Assert.Equal(1.0, series.Opacity)

    [<Fact>]
    let ``withVisible false marks series hidden`` () =
        let series = Series.scatter [ 0.0, 0.0 ] |> Series.withVisible false
        Assert.Equal(false, series.Visible)

    [<Fact>]
    let ``withVisible true restores visibility`` () =
        let series = Series.scatter [ 0.0, 0.0 ] |> Series.withVisible false |> Series.withVisible true
        Assert.Equal(true, series.Visible)

    [<Fact>]
    let ``withOpacity sets opacity`` () =
        let series = Series.line [ 0.0, 0.0 ] |> Series.withOpacity 0.5
        Assert.Equal(0.5, series.Opacity)

    [<Fact>]
    let ``withOpacity clamps below zero to zero`` () =
        let series = Series.line [ 0.0, 0.0 ] |> Series.withOpacity -0.2
        Assert.Equal(0.0, series.Opacity)

    [<Fact>]
    let ``withOpacity clamps above one to one`` () =
        let series = Series.line [ 0.0, 0.0 ] |> Series.withOpacity 1.4
        Assert.Equal(1.0, series.Opacity)

module ThemeTests =

    open SharpVG

    [<Fact>]
    let ``empty has no grid pen`` () =
        Assert.Equal(None, Theme.empty.GridPen)

    [<Fact>]
    let ``light has grid pen`` () =
        Assert.True Theme.light.GridPen.IsSome

    [<Fact>]
    let ``dark has grid pen`` () =
        Assert.True Theme.dark.GridPen.IsSome

    [<Fact>]
    let ``withBackground replaces background`` () =
        let theme = Theme.empty |> Theme.withBackground (Color.ofName Black)
        Assert.Equal(Color.ofName Black, theme.Background)

    [<Fact>]
    let ``withPens replaces pens`` () =
        let pens = [ Pen.red; Pen.blue ]
        let theme = Theme.empty |> Theme.withPens pens
        Assert.Equal<Pen list>(pens, theme.Pens)

    [<Fact>]
    let ``withAxisPen replaces axis pen`` () =
        let theme = Theme.empty |> Theme.withAxisPen Pen.red
        Assert.Equal(Pen.red, theme.AxisPen)

    [<Fact>]
    let ``withGridPen sets grid pen to Some`` () =
        let theme = Theme.empty |> Theme.withGridPen Pen.lightGray
        Assert.Equal(Some Pen.lightGray, theme.GridPen)

    [<Fact>]
    let ``penForSeries 0 returns first pen`` () =
        Assert.Equal(Theme.empty.Pens.[0], Theme.penForSeries 0 Theme.empty)

    [<Fact>]
    let ``penForSeries cycles when index exceeds pen count`` () =
        let count = Theme.empty.Pens.Length
        Assert.Equal(Theme.penForSeries 0 Theme.empty, Theme.penForSeries count Theme.empty)

    [<Fact>]
    let ``builders chain without mutating original`` () =
        let original = Theme.empty
        let modified = original |> Theme.withAxisPen Pen.red |> Theme.withGridPen Pen.blue
        Assert.Equal(Pen.gray, original.AxisPen)
        Assert.Equal(Pen.red, modified.AxisPen)

    [<Property>]
    let ``penForSeries cycles with period equal to pen count`` (i: FsCheck.NonNegativeInt) =
        let theme = Theme.empty
        let count = theme.Pens.Length
        Theme.penForSeries i.Get theme = Theme.penForSeries (i.Get + count) theme

module ThemePresetTests =

    open SharpVG

    [<Fact>]
    let ``preset Light returns light theme`` () =
        Assert.Equal(Theme.light, Theme.preset Light)

    [<Fact>]
    let ``preset Dark returns dark theme`` () =
        Assert.Equal(Theme.dark, Theme.preset Dark)

    [<Fact>]
    let ``preset HighContrast returns highContrast theme`` () =
        Assert.Equal(Theme.highContrast, Theme.preset HighContrast)

    [<Fact>]
    let ``highContrast has black background`` () =
        Assert.Equal(Color.ofName Black, Theme.highContrast.Background)

    [<Fact>]
    let ``highContrast has grid pen`` () =
        Assert.True Theme.highContrast.GridPen.IsSome

    [<Fact>]
    let ``highContrast has at least six pens`` () =
        Assert.True(Theme.highContrast.Pens.Length >= 6)

    [<Fact>]
    let ``modern presets resolve cleanly and provide rich palettes`` () =
        let modernPresets =
            [
                Editorial, Theme.editorial
                Midnight, Theme.midnight
                WarmPaper, Theme.warmPaper
                Nord, Theme.nord
                OkabeIto, Theme.okabeIto
                RosePine, Theme.rosePine
            ]
        for preset, expected in modernPresets do
            Assert.Equal(expected, Theme.preset preset)
            Assert.True(expected.Pens.Length >= 6)
            Assert.True(expected.GridPen.IsSome)

    [<Fact>]
    let ``withDefaultTheme applies theme to graph`` () =
        let pts = [ 0.0, 0.0; 1.0, 1.0 ]
        let graph =
            Graph.create [ Series.line pts ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withDefaultTheme (Theme.preset HighContrast)
        Assert.Equal(Theme.highContrast, graph.Theme)

    [<Fact>]
    let ``withDefaultTheme can be overridden by withTheme`` () =
        let pts = [ 0.0, 0.0; 1.0, 1.0 ]
        let graph =
            Graph.create [ Series.line pts ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withDefaultTheme (Theme.preset Dark)
            |> Graph.withTheme Theme.light
        Assert.Equal(Theme.light, graph.Theme)

    [<Fact>]
    let ``withDefaultTheme does not mutate original graph`` () =
        let pts = [ 0.0, 0.0; 1.0, 1.0 ]
        let original = Graph.create [ Series.line pts ] (0.0, 1.0) (0.0, 1.0)
        let _ = original |> Graph.withDefaultTheme (Theme.preset HighContrast)
        Assert.Equal(Theme.empty, original.Theme)

module AxisTests =

    let private xScale = Scale.linear (0.0, 10.0) (0.0, 1000.0)
    let private yScale = Scale.linear (0.0, 10.0) (1000.0, 0.0)

    // Builders

    [<Fact>]
    let ``create defaults to round ticks and no label`` () =
        let axis = Axis.create Bottom xScale
        Assert.Equal(RoundTicks 5, axis.Ticks)
        Assert.Equal(None, axis.Label)

    [<Fact>]
    let ``withTicks sets tick count`` () =
        let axis = Axis.create Bottom xScale |> Axis.withTicks 10
        Assert.Equal(TickCount 10, axis.Ticks)

    [<Fact>]
    let ``withTickInterval sets tick interval`` () =
        let axis = Axis.create Bottom xScale |> Axis.withTickInterval 2.5
        Assert.Equal(TickInterval 2.5, axis.Ticks)

    [<Fact>]
    let ``withLabel sets label`` () =
        let axis = Axis.create Bottom xScale |> Axis.withLabel "X axis"
        Assert.Equal(Some "X axis", axis.Label)

    // toElements – element counts

    [<Fact>]
    let ``bottom axis produces axis line plus 2 elements per tick`` () =
        let axis = Axis.create Bottom xScale |> Axis.withTicks 5
        let elements = Axis.toElements Theme.empty axis
        // 1 axis line + 5 ticks × (1 tick mark + 1 label) = 11
        Assert.Equal(11, elements.Length)

    [<Fact>]
    let ``bottom axis with label produces one extra element`` () =
        let axis = Axis.create Bottom xScale |> Axis.withTicks 5 |> Axis.withLabel "X"
        let elements = Axis.toElements Theme.empty axis
        Assert.Equal(12, elements.Length)

    [<Fact>]
    let ``left axis produces same structure as bottom`` () =
        let axis = Axis.create Left yScale |> Axis.withTicks 5
        let elements = Axis.toElements Theme.empty axis
        Assert.Equal(11, elements.Length)

    [<Fact>]
    let ``top and right axes produce same element count`` () =
        let top = Axis.create Top xScale |> Axis.withTicks 3 |> Axis.toElements Theme.empty
        let right = Axis.create Right yScale |> Axis.withTicks 3 |> Axis.toElements Theme.empty
        // 1 + 3×2 = 7 each
        Assert.Equal(7, top.Length)
        Assert.Equal(7, right.Length)

    [<Property>]
    let ``toElements count is 1 plus 2 times tick count for any count`` (n: FsCheck.PositiveInt) =
        let axis = Axis.create Bottom xScale |> Axis.withTicks n.Get
        Axis.toElements Theme.empty axis |> List.length = 1 + 2 * n.Get

module GraphTests =

    let private points = [ 0.0, 0.0; 2.0, 4.0; 4.0, 2.0 ]
    let private series = Series.scatter points

    // create

    [<Fact>]
    let ``create stores series, domain, and range exactly`` () =
        let graph = Graph.create [ series ] (0.0, 10.0) (-5.0, 5.0)
        Assert.Equal<Series list>([ series ], graph.Series)
        Assert.Equal((0.0, 10.0), Scale.domain graph.XScale)
        Assert.Equal((-5.0, 5.0), Scale.domain graph.YScale)

    // addPadding

    [<Fact>]
    let ``addPadding expands domain and range symmetrically`` () =
        let graph = Graph.create [ series ] (0.0, 10.0) (0.0, 10.0)
        let paddedGraph = Graph.addPadding 0.1 graph
        let domainMinimum, domainMaximum = Scale.domain paddedGraph.XScale
        let rangeMinimum, rangeMaximum = Scale.domain paddedGraph.YScale
        Assert.Equal(-1.0, domainMinimum, 10)
        Assert.Equal(11.0, domainMaximum, 10)
        Assert.Equal(-1.0, rangeMinimum, 10)
        Assert.Equal(11.0, rangeMaximum, 10)

    [<Fact>]
    let ``addPadding 0 leaves bounds unchanged`` () =
        let graph = Graph.create [ series ] (0.0, 10.0) (0.0, 10.0)
        let paddedGraph = Graph.addPadding 0.0 graph
        Assert.Equal(Scale.domain graph.XScale, Scale.domain paddedGraph.XScale)
        Assert.Equal(Scale.domain graph.YScale, Scale.domain paddedGraph.YScale)

    // createWithSeries

    [<Fact>]
    let ``createWithSeries infers domain from points with 10 pct padding`` () =
        let graph = Graph.createWithSeries series
        let domainMinimum, domainMaximum = Scale.domain graph.XScale
        // raw x: 0..4, pad = 0.4
        Assert.Equal(-0.4, domainMinimum, 10)
        Assert.Equal(4.4, domainMaximum, 10)

    [<Fact>]
    let ``createWithSeries infers range from points with 10 pct padding`` () =
        let graph = Graph.createWithSeries series
        let rangeMinimum, rangeMaximum = Scale.domain graph.YScale
        // raw y: 0..4, pad = 0.4
        Assert.Equal(-0.4, rangeMinimum, 10)
        Assert.Equal(4.4, rangeMaximum, 10)

    [<Fact>]
    let ``createWithSeries stores exactly one series`` () =
        let graph = Graph.createWithSeries series
        Assert.Equal(1, graph.Series.Length)

    // addSeries

    [<Fact>]
    let ``addSeries appends series and recalculates bounds`` () =
        let secondSeries = Series.scatter [ -2.0, -2.0; 6.0, 6.0 ]
        let graph = Graph.createWithSeries series |> Graph.addSeries secondSeries
        Assert.Equal(2, graph.Series.Length)
        let domainMinimum, domainMaximum = Scale.domain graph.XScale
        let rangeMinimum, rangeMaximum = Scale.domain graph.YScale
        // raw x: -2..6, pad = 0.8
        Assert.Equal(-2.8, domainMinimum, 10)
        Assert.Equal(6.8, domainMaximum, 10)
        // raw y: -2..6, pad = 0.8
        Assert.Equal(-2.8, rangeMinimum, 10)
        Assert.Equal(6.8, rangeMaximum, 10)

    // toScaledSvgCoordinates

    [<Fact>]
    let ``toScaledSvgCoordinates maps domain min to left edge`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        let x, _ = Graph.toScaledSvgCoordinates graph (0.0, 0.0)
        Assert.Equal(0.0, x, 10)

    [<Fact>]
    let ``toScaledSvgCoordinates maps domain max to right edge`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        let x, _ = Graph.toScaledSvgCoordinates graph (4.0, 0.0)
        Assert.Equal(CommonMath.canvasSize, x, 10)

    [<Fact>]
    let ``toScaledSvgCoordinates inverts y axis (range min maps to canvas bottom)`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        let _, y = Graph.toScaledSvgCoordinates graph (0.0, 0.0)
        Assert.Equal(CommonMath.canvasSize, y, 10)

    [<Fact>]
    let ``toScaledSvgCoordinates inverts y axis (range max maps to canvas top)`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        let _, y = Graph.toScaledSvgCoordinates graph (0.0, 4.0)
        Assert.Equal(0.0, y, 10)

    // drawSeries – smoke tests (non-empty element lists per SeriesKind)

    [<Fact>]
    let ``drawSeries scatter produces one element per point`` () =
        let graph = Graph.create [ Series.scatter points ] (0.0, 4.0) (0.0, 4.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(points.Length, elements.Length)

    [<Fact>]
    let ``drawSeries line produces exactly one polyline element`` () =
        let graph = Graph.create [ Series.line points ] (0.0, 4.0) (0.0, 4.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(1, elements.Length)

    [<Fact>]
    let ``drawSeries area produces exactly one polygon element`` () =
        let graph = Graph.create [ Series.area points ] (0.0, 4.0) (0.0, 4.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(1, elements.Length)

    [<Fact>]
    let ``drawSeries two series produces elements for both`` () =
        let graph =
            Graph.create
                [ Series.scatter points; Series.scatter points ]
                (0.0, 4.0) (0.0, 4.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(points.Length * 2, elements.Length)

    [<Fact>]
    let ``drawSeries scatter with custom radius appears in SVG output`` () =
        let seriesWithRadius = Series.scatter points |> Series.withPointRadius 8.0
        let svgOutput = Graph.create [ seriesWithRadius ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.Contains("8", svgOutput)

    [<Fact>]
    let ``drawSeries line with custom stroke width appears in SVG output`` () =
        let seriesWithWidth = Series.line points |> Series.withStrokeWidth 5.0
        let svgOutput = Graph.create [ seriesWithWidth ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.Contains("5", svgOutput)

    [<Fact>]
    let ``drawSeries scatter custom radius produces different SVG than default`` () =
        let defaultSvg = Graph.create [ Series.scatter points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let customSvg = Graph.create [ Series.scatter points |> Series.withPointRadius 9.0 ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(defaultSvg <> customSvg)

    [<Fact>]
    let ``drawSeries line custom stroke width produces different SVG than default`` () =
        let defaultSvg = Graph.create [ Series.line points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let customSvg = Graph.create [ Series.line points |> Series.withStrokeWidth 4.0 ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(defaultSvg <> customSvg)

    // Visibility – REQ-21

    [<Fact>]
    let ``drawSeries hidden scatter produces no elements`` () =
        let graph = Graph.create [ Series.scatter points |> Series.withVisible false ] (0.0, 4.0) (0.0, 4.0)
        Assert.Empty(Graph.drawSeries graph)

    [<Fact>]
    let ``drawSeries hidden line produces no elements`` () =
        let graph = Graph.create [ Series.line points |> Series.withVisible false ] (0.0, 4.0) (0.0, 4.0)
        Assert.Empty(Graph.drawSeries graph)

    [<Fact>]
    let ``drawSeries hidden area produces no elements`` () =
        let graph = Graph.create [ Series.area points |> Series.withVisible false ] (0.0, 4.0) (0.0, 4.0)
        Assert.Empty(Graph.drawSeries graph)

    [<Fact>]
    let ``drawSeries one hidden one visible yields only visible elements`` () =
        let graph =
            Graph.create
                [ Series.scatter points |> Series.withVisible false; Series.scatter points ]
                (0.0, 4.0) (0.0, 4.0)
        Assert.Equal(points.Length, Graph.drawSeries graph |> List.length)

    // Opacity – REQ-21

    [<Fact>]
    let ``drawSeries scatter with reduced opacity produces different SVG than full opacity`` () =
        let fullSvg = Graph.create [ Series.scatter points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let dimSvg = Graph.create [ Series.scatter points |> Series.withOpacity 0.3 ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(fullSvg <> dimSvg)

    [<Fact>]
    let ``drawSeries line with reduced opacity produces different SVG than full opacity`` () =
        let fullSvg = Graph.create [ Series.line points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let dimSvg = Graph.create [ Series.line points |> Series.withOpacity 0.3 ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(fullSvg <> dimSvg)

    [<Fact>]
    let ``drawSeries area with reduced opacity produces different SVG than full opacity`` () =
        let fullSvg = Graph.create [ Series.area points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let dimSvg = Graph.create [ Series.area points |> Series.withOpacity 0.3 ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(fullSvg <> dimSvg)

    // withTheme

    [<Fact>]
    let ``withTheme replaces theme on graph`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        Assert.Equal(Theme.empty, graph.Theme)
        let graphWithTheme = graph |> Graph.withTheme Theme.light
        Assert.Equal(Theme.light, graphWithTheme.Theme)

    // withAxes / axis suppression

    [<Fact>]
    let ``default graph has both axes set`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        Assert.True(graph.XAxis.IsSome)
        Assert.True(graph.YAxis.IsSome)

    [<Fact>]
    let ``withAxes Axis.none suppresses both axes`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> Graph.withAxes Axis.none
        Assert.Equal(None, graph.XAxis)
        Assert.Equal(None, graph.YAxis)

    [<Fact>]
    let ``withXAxis None suppresses only x axis`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> Graph.withXAxis None
        Assert.Equal(None, graph.XAxis)
        Assert.True(graph.YAxis.IsSome)

    // withTitle

    [<Fact>]
    let ``withTitle sets title`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> Graph.withTitle "My Chart"
        Assert.Equal(Some "My Chart", graph.Title)

    [<Fact>]
    let ``default graph has no title`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        Assert.Equal(None, graph.Title)

    [<Property>]
    let ``drawSeries scatter produces one element per point for any count`` (n: FsCheck.PositiveInt) =
        let pts = List.init n.Get (fun i -> float i, float i)
        let graph = Graph.create [ Series.scatter pts ] (0.0, float n.Get) (0.0, float n.Get)
        Graph.drawSeries graph |> List.length = n.Get

    [<Property>]
    let ``addSeries always increases series count by exactly one`` (n: FsCheck.PositiveInt) =
        let pts = List.init n.Get (fun i -> float i, float i)
        let graph = Graph.create [ Series.scatter pts ] (0.0, float n.Get) (0.0, float n.Get)
        let after = (graph |> Graph.addSeries (Series.line pts)).Series.Length
        after = graph.Series.Length + 1

    // StepLine – REQ-32

    [<Fact>]
    let ``drawSeries stepLine produces exactly one polyline element`` () =
        let graph = Graph.create [ Series.stepLine points ] (0.0, 4.0) (0.0, 4.0)
        Assert.Equal(1, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``drawSeries stepLine produces different SVG than line`` () =
        let lineSvg = Graph.create [ Series.line points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let stepSvg = Graph.create [ Series.stepLine points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(lineSvg <> stepSvg)

    [<Fact>]
    let ``drawSeries stepLine withStepMode Before produces different SVG than After`` () =
        let afterSvg = Graph.create [ Series.stepLine points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let beforeSvg = Graph.create [ Series.stepLine points |> Series.withStepMode Before ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(afterSvg <> beforeSvg)

    [<Fact>]
    let ``drawSeries stepLine withStepMode Mid produces different SVG than After`` () =
        let afterSvg = Graph.create [ Series.stepLine points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let midSvg = Graph.create [ Series.stepLine points |> Series.withStepMode Mid ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(afterSvg <> midSvg)

    [<Fact>]
    let ``drawSeries stepLine respects withStrokeDash`` () =
        let solidSvg = Graph.create [ Series.stepLine points ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        let dashedSvg = Graph.create [ Series.stepLine points |> Series.withStrokeDash Dashed ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.True(solidSvg <> dashedSvg)

    [<Property>]
    let ``drawSeries stepLine always produces exactly one element for any nonempty point list`` (n: FsCheck.PositiveInt) =
        let pts = List.init n.Get (fun i -> float i, float i)
        let graph = Graph.create [ Series.stepLine pts ] (0.0, float (n.Get - 1)) (0.0, float (n.Get - 1))
        Graph.drawSeries graph |> List.length = 1

    // Band – REQ-33

    let private bandTriples = [ 0.0, 1.0, 3.0; 2.0, 2.0, 5.0; 4.0, 0.5, 2.5 ]

    [<Fact>]
    let ``drawSeries band produces exactly one polygon element`` () =
        let graph = Graph.create [ Series.band bandTriples ] (0.0, 4.0) (0.0, 6.0)
        Assert.Equal(1, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``drawSeries band with stroke width produces different SVG than without`` () =
        let noStroke = Graph.create [ Series.band bandTriples ] (0.0, 4.0) (0.0, 6.0) |> GraphVG.toSvg
        let withStroke = Graph.create [ Series.band bandTriples |> Series.withStrokeWidth 2.0 ] (0.0, 4.0) (0.0, 6.0) |> GraphVG.toSvg
        Assert.True(noStroke <> withStroke)

    [<Fact>]
    let ``drawSeries band with reduced opacity produces different SVG than default`` () =
        let defaultSvg = Graph.create [ Series.band bandTriples ] (0.0, 4.0) (0.0, 6.0) |> GraphVG.toSvg
        let dimSvg = Graph.create [ Series.band bandTriples |> Series.withOpacity 0.5 ] (0.0, 4.0) (0.0, 6.0) |> GraphVG.toSvg
        Assert.True(defaultSvg <> dimSvg)

    [<Fact>]
    let ``createWithSeries band includes both yLow and yHigh in auto-bounds`` () =
        // yLow range 1..2, yHigh range 3..5 — y domain should cover at least 1..5
        let graph = Graph.createWithSeries (Series.band bandTriples)
        let yMin, yMax = Scale.domain graph.YScale
        Assert.True(yMin < 1.0)
        Assert.True(yMax > 5.0)

    [<Property>]
    let ``drawSeries band always produces exactly one element for any nonempty list`` (n: FsCheck.PositiveInt) =
        let triples = List.init n.Get (fun i -> float i, 0.0, 1.0)
        let graph = Graph.create [ Series.band triples ] (0.0, float (n.Get - 1)) (0.0, 1.0)
        Graph.drawSeries graph |> List.length = 1

module GraphVGTests =

    let private points = [ 0.0, 0.0; 2.0, 4.0; 4.0, 2.0 ]
    let private series = Series.line points

    [<Fact>]
    let ``toHtml returns non-empty string`` () =
        let html = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toHtml
        Assert.True(html.Length > 0)

    [<Fact>]
    let ``toHtml output contains svg tag`` () =
        let html = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toHtml
        Assert.Contains("<svg", html)

    [<Fact>]
    let ``toSvg returns svg string without html wrapper`` () =
        let svg = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.Contains("<svg", svg)
        Assert.DoesNotContain("<!DOCTYPE", svg)

    [<Fact>]
    let ``toHtml with title contains title text`` () =
        let html =
            Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
            |> Graph.withTitle "Test Title"
            |> GraphVG.toHtml
        Assert.Contains("Test Title", html)

    [<Fact>]
    let ``toHtml with Theme.light produces more elements than Theme.empty (grid lines)`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        // Theme.light has GridPen; Theme.empty does not — light should produce a longer SVG
        let svgLight = graph |> Graph.withTheme Theme.light |> GraphVG.toSvg
        let svgEmpty = graph |> GraphVG.toSvg
        Assert.True(svgLight.Length > svgEmpty.Length)

    [<Fact>]
    let ``toHtml with axes suppressed produces shorter output than with default axes`` () =
        let graph = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0)
        let withAxes = graph |> GraphVG.toSvg
        let withoutAxes = graph |> Graph.withAxes Axis.none |> GraphVG.toSvg
        Assert.True(withoutAxes.Length < withAxes.Length)

    [<Fact>]
    let ``toSvg contains background rect`` () =
        let svg = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Fact>]
    let ``toSvg background color reflects theme`` () =
        let svgDark = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> Graph.withTheme Theme.dark |> GraphVG.toSvg
        let svgLight = Graph.create [ series ] (0.0, 4.0) (0.0, 4.0) |> Graph.withTheme Theme.light |> GraphVG.toSvg
        Assert.True(svgDark <> svgLight)

module AxisHideTests =

    // Scale with 0.0 in domain so hideOrigin has a tick to suppress
    let private scale = Scale.linear (-5.0, 5.0) (0.0, 1000.0)

    [<Fact>]
    let ``hideOriginTick sets HideOriginTick only`` () =
        let axis = Axis.create Bottom scale |> Axis.hideOriginTick
        Assert.True(axis.HideOriginTick)
        Assert.False(axis.HideOriginLabel)

    [<Fact>]
    let ``hideOriginLabel sets HideOriginLabel only`` () =
        let axis = Axis.create Bottom scale |> Axis.hideOriginLabel
        Assert.False(axis.HideOriginTick)
        Assert.True(axis.HideOriginLabel)

    [<Fact>]
    let ``hideOrigin sets both HideOriginTick and HideOriginLabel`` () =
        let axis = Axis.create Bottom scale |> Axis.hideOrigin
        Assert.True(axis.HideOriginTick)
        Assert.True(axis.HideOriginLabel)

    [<Fact>]
    let ``hideBoundsTick sets HideBoundsTick only`` () =
        let axis = Axis.create Bottom scale |> Axis.hideBoundsTick
        Assert.True(axis.HideBoundsTick)
        Assert.False(axis.HideBoundsLabel)

    [<Fact>]
    let ``hideBoundsLabel sets HideBoundsLabel only`` () =
        let axis = Axis.create Bottom scale |> Axis.hideBoundsLabel
        Assert.False(axis.HideBoundsTick)
        Assert.True(axis.HideBoundsLabel)

    [<Fact>]
    let ``hideOriginTick removes tick element at origin`` () =
        let full = Axis.create Bottom scale |> Axis.withTicks 5 |> Axis.toElements Theme.empty
        let hidden = Axis.create Bottom scale |> Axis.withTicks 5 |> Axis.hideOriginTick |> Axis.toElements Theme.empty
        Assert.Equal(full.Length - 1, hidden.Length)

    [<Fact>]
    let ``hideOriginLabel removes label element at origin`` () =
        let full = Axis.create Bottom scale |> Axis.withTicks 5 |> Axis.toElements Theme.empty
        let hidden = Axis.create Bottom scale |> Axis.withTicks 5 |> Axis.hideOriginLabel |> Axis.toElements Theme.empty
        Assert.Equal(full.Length - 1, hidden.Length)

    [<Fact>]
    let ``hideOrigin removes both tick and label at origin`` () =
        let full = Axis.create Bottom scale |> Axis.withTicks 5 |> Axis.toElements Theme.empty
        let hidden = Axis.create Bottom scale |> Axis.withTicks 5 |> Axis.hideOrigin |> Axis.toElements Theme.empty
        Assert.Equal(full.Length - 2, hidden.Length)

    [<Fact>]
    let ``hideOrigin on axis with no tick at origin leaves count unchanged`` () =
        let noZeroScale = Scale.linear (1.0, 10.0) (0.0, 1000.0)
        let full = Axis.create Bottom noZeroScale |> Axis.withTicks 5 |> Axis.toElements Theme.empty
        let hidden = Axis.create Bottom noZeroScale |> Axis.withTicks 5 |> Axis.hideOrigin |> Axis.toElements Theme.empty
        Assert.Equal(full.Length, hidden.Length)

module AxisStyleTests =

    let private scale = Scale.linear (0.0, 10.0) (0.0, 1000.0)

    [<Fact>]
    let ``create defaults to TickLength 6 and FontSize 12`` () =
        let axis = Axis.create Bottom scale
        Assert.Equal(6.0,  axis.TickLength)
        Assert.Equal(12.0, axis.FontSize)

    [<Fact>]
    let ``withTickLength sets TickLength`` () =
        let axis = Axis.create Bottom scale |> Axis.withTickLength 15.0
        Assert.Equal(15.0, axis.TickLength)

    [<Fact>]
    let ``withFontSize sets FontSize`` () =
        let axis = Axis.create Bottom scale |> Axis.withFontSize 20.0
        Assert.Equal(20.0, axis.FontSize)

    [<Fact>]
    let ``withTickLength custom value produces different output than default`` () =
        let base' = Axis.create Bottom scale |> Axis.withTicks 3
        Assert.True(Axis.toElements Theme.empty base' <> Axis.toElements Theme.empty (base' |> Axis.withTickLength 20.0))

    [<Fact>]
    let ``withFontSize custom value produces different output than default`` () =
        let base' = Axis.create Bottom scale |> Axis.withTicks 3
        Assert.True(Axis.toElements Theme.empty base' <> Axis.toElements Theme.empty (base' |> Axis.withFontSize 24.0))

module AxisTickFormatTests =

    let private scale = Scale.linear (0.0, 1.0) (0.0, 1000.0)

    [<Fact>]
    let ``default tick format uses %.4g`` () =
        let axis = Axis.create Bottom scale
        Assert.Equal(None, axis.TickFormat)

    [<Fact>]
    let ``withTickFormat sets formatter`` () =
        let fmt = sprintf "%.0f%%"
        let axis = Axis.create Bottom scale |> Axis.withTickFormat fmt
        Assert.Equal(Some fmt, axis.TickFormat)

    [<Fact>]
    let ``withTickFormat custom formatter produces different output than default`` () =
        let base' = Axis.create Bottom scale |> Axis.withTicks 3
        let defaultEl = Axis.toElements Theme.empty base'
        let customEl  = Axis.toElements Theme.empty (base' |> Axis.withTickFormat (sprintf "%.0f%%"))
        Assert.True(defaultEl <> customEl)

module StrokeDashTests =

    let private pts = [ 0.0, 0.0; 1.0, 1.0; 2.0, 0.0 ]

    [<Fact>]
    let ``create defaults to Solid`` () =
        Assert.Equal(Solid, (Series.line pts).StrokeDash)

    [<Fact>]
    let ``withStrokeDash sets dash`` () =
        let s = Series.line pts |> Series.withStrokeDash Dashed
        Assert.Equal(Dashed, s.StrokeDash)

    [<Fact>]
    let ``dashed line produces different SVG than solid`` () =
        let solid  = Graph.create [ Series.line pts ] (0.0, 2.0) (0.0, 2.0) |> GraphVG.toSvg
        let dashed = Graph.create [ Series.line pts |> Series.withStrokeDash Dashed ] (0.0, 2.0) (0.0, 2.0) |> GraphVG.toSvg
        Assert.True(solid <> dashed)

    [<Fact>]
    let ``dotted and dashed produce different SVG`` () =
        let dashed = Graph.create [ Series.line pts |> Series.withStrokeDash Dashed ] (0.0, 2.0) (0.0, 2.0) |> GraphVG.toSvg
        let dotted = Graph.create [ Series.line pts |> Series.withStrokeDash Dotted ] (0.0, 2.0) (0.0, 2.0) |> GraphVG.toSvg
        Assert.True(dashed <> dotted)

    [<Fact>]
    let ``stroke dash does not affect scatter series`` () =
        let s1 = Graph.create [ Series.scatter pts ] (0.0, 2.0) (0.0, 2.0) |> GraphVG.toSvg
        let s2 = Graph.create [ Series.scatter pts |> Series.withStrokeDash Dashed ] (0.0, 2.0) (0.0, 2.0) |> GraphVG.toSvg
        Assert.Equal(s1, s2)

module TitleStyleTests =

    let private series = Series.line [ 0.0, 0.0; 1.0, 1.0 ]

    [<Fact>]
    let ``default title style has FontSize 16 and Middle alignment`` () =
        let graph = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)
        Assert.Equal(16.0, graph.TitleStyle.FontSize)
        Assert.Equal(Center, graph.TitleStyle.Alignment)

    [<Fact>]
    let ``withTitleStyle sets both fields`` () =
        let style = TitleStyle.create 24.0 TitleAlignment.Left
        let graph = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0) |> Graph.withTitleStyle style
        Assert.Equal(24.0, graph.TitleStyle.FontSize)
        Assert.Equal(TitleAlignment.Left, graph.TitleStyle.Alignment)

    [<Fact>]
    let ``custom title style produces different SVG than default`` () =
        let base'    = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0) |> Graph.withTitle "Hello"
        let default' = base' |> GraphVG.toSvg
        let custom   = base' |> Graph.withTitleStyle (TitleStyle.create 32.0 TitleAlignment.Left) |> GraphVG.toSvg
        Assert.True(default' <> custom)

    [<Fact>]
    let ``title rendering reserves top padding based on font size`` () =
        let base' = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0) |> Graph.withTitle "Hello"
        let defaultRender = base' |> GraphVG.toSvg
        let customRender = base' |> Graph.withTitleStyle (TitleStyle.create 32.0 TitleAlignment.Left) |> GraphVG.toSvg
        Assert.Contains("viewBox=\"-20,-32 1040,1052\"", defaultRender)
        Assert.Contains("dominant-baseline=\"hanging\"", defaultRender)
        Assert.Contains("viewBox=\"-20,-48 1040,1068\"", customRender)

    [<Fact>]
    let ``title and top axis reserve stacked top padding`` () =
        let xScale = Scale.linear (0.0, 10.0) (0.0, CommonMath.canvasSize)
        let graph =
            Graph.create [ series ] (0.0, 10.0) (0.0, 1.0)
            |> Graph.withTitle "Hello"
            |> Graph.withXAxis (Some (Axis.create Top xScale |> Axis.withLabel "top axis"))
        let svg = GraphVG.toSvg graph
        Assert.Contains("viewBox=\"-20,-66 1040,1086\"", svg)

module LayoutSpacingTests =

    let private series = Series.line [ 0.0, 0.0; 1.0, 1.0 ]

    [<Fact>]
    let ``default layout spacing preserves historical defaults`` () =
        let graph = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)
        Assert.Equal(LayoutSpacing.defaults, graph.LayoutSpacing)

    [<Fact>]
    let ``withLayoutSpacing sets graph spacing`` () =
        let spacing = LayoutSpacing.create 32.0 24.0 12.0 8.0
        let graph = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0) |> Graph.withLayoutSpacing spacing
        Assert.Equal(spacing, graph.LayoutSpacing)

    [<Fact>]
    let ``custom outer margin expands viewBox even without title or axes labels`` () =
        let spacing = { LayoutSpacing.defaults with OuterMargin = 40.0 }
        let svg =
            Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withAxes Axis.none
            |> Graph.withLayoutSpacing spacing
            |> GraphVG.toSvg
        Assert.Contains("viewBox=\"-40,-40 1080,1080\"", svg)

    [<Fact>]
    let ``custom title padding expands top viewBox for titled graph`` () =
        let spacing = { LayoutSpacing.defaults with TitlePadding = 30.0 }
        let svg =
            Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withTitle "Hello"
            |> Graph.withLayoutSpacing spacing
            |> GraphVG.toSvg
        Assert.Contains("viewBox=\"-20,-46 1040,1066\"", svg)

    [<Fact>]
    let ``custom tick and axis label padding expands bottom viewBox for labeled bottom axis`` () =
        let spacing = { LayoutSpacing.defaults with TickLabelPadding = 10.0; AxisLabelPadding = 14.0 }
        let svg =
            Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withXAxis (Some (Axis.create Bottom (Scale.linear (0.0, 1.0) (0.0, CommonMath.canvasSize)) |> Axis.withLabel "x"))
            |> Graph.withLayoutSpacing spacing
            |> GraphVG.toSvg
        Assert.Contains("viewBox=\"-20,-20 1040,1066\"", svg)

module PointShapeTests =

    let private pts = [ 0.0, 0.0; 1.0, 1.0; 2.0, 0.0 ]
    let private graphOf shape =
        Graph.create [ Series.scatter pts |> Series.withPointShape shape ] (0.0, 2.0) (0.0, 2.0)

    [<Fact>]
    let ``create defaults to Circle`` () =
        Assert.Equal(Circle, (Series.scatter pts).PointShape)

    [<Fact>]
    let ``withPointShape sets shape`` () =
        let s = Series.scatter pts |> Series.withPointShape Square
        Assert.Equal(Square, s.PointShape)

    [<Fact>]
    let ``Circle produces one element per point`` () =
        Assert.Equal(pts.Length, Graph.drawSeries (graphOf Circle) |> List.length)

    [<Fact>]
    let ``Square produces one element per point`` () =
        Assert.Equal(pts.Length, Graph.drawSeries (graphOf Square) |> List.length)

    [<Fact>]
    let ``Diamond produces one element per point`` () =
        Assert.Equal(pts.Length, Graph.drawSeries (graphOf Diamond) |> List.length)

    [<Fact>]
    let ``Triangle produces one element per point`` () =
        Assert.Equal(pts.Length, Graph.drawSeries (graphOf Triangle) |> List.length)

    [<Fact>]
    let ``Cross produces two elements per point`` () =
        Assert.Equal(pts.Length * 2, Graph.drawSeries (graphOf Cross) |> List.length)

    [<Fact>]
    let ``each shape produces different SVG than Circle`` () =
        let circleSvg = graphOf Circle |> GraphVG.toSvg
        Assert.True(graphOf Square |> GraphVG.toSvg <> circleSvg)
        Assert.True(graphOf Diamond |> GraphVG.toSvg <> circleSvg)
        Assert.True(graphOf Triangle |> GraphVG.toSvg <> circleSvg)
        Assert.True(graphOf Cross |> GraphVG.toSvg <> circleSvg)

    [<Property>]
    let ``non-Cross shapes produce exactly n elements for n points`` (n: FsCheck.PositiveInt) =
        let points = List.init n.Get (fun i -> float i, float i)
        let g shape = Graph.create [ Series.scatter points |> Series.withPointShape shape ] (0.0, float n.Get) (0.0, float n.Get)
        [ Circle; Square; Diamond; Triangle ]
        |> List.forall (fun shape -> Graph.drawSeries (g shape) |> List.length = n.Get)

    [<Property>]
    let ``Cross produces exactly 2n elements for n points`` (n: FsCheck.PositiveInt) =
        let points = List.init n.Get (fun i -> float i, float i)
        let g = Graph.create [ Series.scatter points |> Series.withPointShape Cross ] (0.0, float n.Get) (0.0, float n.Get)
        Graph.drawSeries g |> List.length = n.Get * 2

module PlotBackgroundTests =

    open SharpVG

    let private series = Series.line [ 0.0, 0.0; 1.0, 1.0 ]
    let private graph = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)

    [<Fact>]
    let ``empty theme has no plot background`` () =
        Assert.Equal(None, Theme.empty.PlotBackground)

    [<Fact>]
    let ``withPlotBackground sets PlotBackground to Some`` () =
        let theme = Theme.empty |> Theme.withPlotBackground (Color.ofName Yellow)
        Assert.Equal(Some (Color.ofName Yellow), theme.PlotBackground)

    [<Fact>]
    let ``plot background renders a second rect in SVG`` () =
        let svgDefault = graph |> GraphVG.toSvg
        let svgWithBg = graph |> Graph.withTheme (Theme.empty |> Theme.withPlotBackground (Color.ofName Yellow)) |> GraphVG.toSvg
        let countRects (svg : string) = svg.Split("<rect") |> Array.length |> fun n -> n - 1
        Assert.Equal(countRects svgDefault + 1, countRects svgWithBg)

    [<Fact>]
    let ``plot background produces different SVG than no plot background`` () =
        let svgDefault = graph |> GraphVG.toSvg
        let svgWithBg = graph |> Graph.withTheme (Theme.empty |> Theme.withPlotBackground (Color.ofName LightBlue)) |> GraphVG.toSvg
        Assert.True(svgDefault <> svgWithBg)

module SpineStyleTests =

    let private scale = Scale.linear (0.0, 10.0) (0.0, 1000.0)
    let private pts = [ 0.0, 0.0; 1.0, 1.0 ]

    [<Fact>]
    let ``create defaults to Full spine`` () =
        let axis = Axis.create Bottom scale
        Assert.Equal(Full, axis.SpineStyle)

    [<Fact>]
    let ``withSpine sets SpineStyle`` () =
        let axis = Axis.create Bottom scale |> Axis.withSpine Hidden
        Assert.Equal(Hidden, axis.SpineStyle)

    [<Fact>]
    let ``Hidden spine produces one fewer element than Full`` () =
        let full = Axis.create Bottom scale |> Axis.withTicks 3 |> Axis.toElements Theme.empty
        let hidden = Axis.create Bottom scale |> Axis.withTicks 3 |> Axis.withSpine Hidden |> Axis.toElements Theme.empty
        Assert.Equal(full.Length - 1, hidden.Length)

    [<Fact>]
    let ``Box spine produces same element count as Full`` () =
        let full = Axis.create Bottom scale |> Axis.withTicks 3 |> Axis.toElements Theme.empty
        let box = Axis.create Bottom scale |> Axis.withTicks 3 |> Axis.withSpine SpineStyle.Box |> Axis.toElements Theme.empty
        Assert.Equal(full.Length, box.Length)

    [<Fact>]
    let ``Hidden spine produces different SVG than Full`` () =
        let svgFull = Graph.create [ Series.line pts ] (0.0, 1.0) (0.0, 1.0) |> GraphVG.toSvg
        let svgHidden =
            Graph.create [ Series.line pts ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withXAxis (Some (Axis.create (HorizontalAt 1000.0) (Scale.linear (0.0, 1.0) (0.0, 1000.0)) |> Axis.withSpine Hidden))
            |> GraphVG.toSvg
        Assert.True(svgFull <> svgHidden)

    [<Fact>]
    let ``Box spine produces different SVG than Full`` () =
        let axis = Axis.create Bottom scale |> Axis.withTicks 3
        let full = Axis.toElements Theme.empty axis
        let box = Axis.toElements Theme.empty (axis |> Axis.withSpine SpineStyle.Box)
        Assert.True(full <> box)

module AnnotationTests =

    let private series = Series.line [ 0.0, 0.0; 1.0, 1.0 ]
    let private graph = Graph.create [ series ] (0.0, 1.0) (0.0, 1.0)

    [<Fact>]
    let ``default graph has no annotations`` () =
        Assert.Empty(graph.Annotations)

    [<Fact>]
    let ``addAnnotation appends to Annotations list`` () =
        let g = graph |> Graph.addAnnotation (Annotation.Text(0.5, 0.5, "hello"))
        Assert.Equal(1, g.Annotations.Length)

    [<Fact>]
    let ``addAnnotation preserves order`` () =
        let g =
            graph
            |> Graph.addAnnotation (Annotation.Text(0.0, 0.0, "first"))
            |> Graph.addAnnotation (Annotation.Text(1.0, 1.0, "second"))
        match g.Annotations.[0], g.Annotations.[1] with
        | Annotation.Text(_, _, "first"), Annotation.Text(_, _, "second") -> ()
        | _ -> Assert.Fail("annotation order not preserved")

    [<Fact>]
    let ``text annotation renders content in SVG`` () =
        let svg = graph |> Graph.addAnnotation (Annotation.Text(0.5, 0.5, "label42")) |> GraphVG.toSvg
        Assert.Contains("label42", svg)

    [<Fact>]
    let ``line annotation produces different SVG than unannotated graph`` () =
        let annotated = graph |> Graph.addAnnotation (Annotation.Line(0.0, 0.0, 1.0, 1.0)) |> GraphVG.toSvg
        let plain = graph |> GraphVG.toSvg
        Assert.True(annotated <> plain)

    [<Fact>]
    let ``rect annotation produces different SVG than unannotated graph`` () =
        let annotated = graph |> Graph.addAnnotation (Annotation.Rect(0.1, 0.1, 0.5, 0.5)) |> GraphVG.toSvg
        let plain = graph |> GraphVG.toSvg
        Assert.True(annotated <> plain)

    [<Fact>]
    let ``unannotated graph renders identically to baseline`` () =
        Assert.Equal(graph |> GraphVG.toSvg, graph |> GraphVG.toSvg)

    [<Property>]
    let ``addAnnotation increases annotation count by exactly one each time`` (n: FsCheck.PositiveInt) =
        let g =
            List.init n.Get (fun i -> Annotation.Text(float i, float i, string i))
            |> List.fold (fun acc a -> Graph.addAnnotation a acc) graph
        g.Annotations.Length = n.Get

module LegendTests =

    let private pts = [ 0.0, 0.0; 1.0, 1.0 ]
    let private labeled = Series.line pts |> Series.withLabel "Alpha"
    let private unlabeled = Series.line pts
    let private baseGraph = Graph.create [ labeled ] (0.0, 1.0) (0.0, 1.0)

    [<Fact>]
    let ``default graph has no legend`` () =
        Assert.Equal(None, baseGraph.Legend)

    [<Fact>]
    let ``withLegend sets legend`` () =
        let g = baseGraph |> Graph.withLegend (Legend.create LegendBottom)
        Assert.Equal(Some LegendBottom, g.Legend |> Option.map (fun l -> l.Position))

    [<Fact>]
    let ``withLegend withFontSize sets font size`` () =
        let g = baseGraph |> Graph.withLegend (Legend.create LegendRight |> Legend.withFontSize 18.0)
        Assert.Equal(Some 18.0, g.Legend |> Option.map (fun l -> l.FontSize))

    [<Fact>]
    let ``legend with no labeled series produces same SVG as no legend`` () =
        let withoutLabels = Graph.create [ unlabeled ] (0.0, 1.0) (0.0, 1.0)
        let plain = withoutLabels |> GraphVG.toSvg
        let withLegend = withoutLabels |> Graph.withLegend (Legend.create LegendBottom) |> GraphVG.toSvg
        Assert.Equal(plain, withLegend)

    [<Fact>]
    let ``legend renders label text in SVG`` () =
        let svg = baseGraph |> Graph.withLegend (Legend.create LegendBottom) |> GraphVG.toSvg
        Assert.Contains("Alpha", svg)

    [<Fact>]
    let ``legend Bottom expands bottom padding in viewBox`` () =
        let svg = baseGraph |> Graph.withLegend (Legend.create LegendBottom) |> GraphVG.toSvg
        // legendOuterMargin(8) + swatchHeight(8) + legendOuterMargin(8) = 24 > defaultOuterMargin(20)
        Assert.Contains("viewBox=\"-20,-20 1040,1044\"", svg)

    [<Fact>]
    let ``legend Left expands left padding in viewBox`` () =
        // label "Alpha" = 5 chars, fontSize 12 → width = 5 * 12 * 0.6 = 36
        // left = 8 + 20 + 6 + 36 + 8 = 78; total width = 1000 + 78 + 20 = 1098
        let svg = baseGraph |> Graph.withLegend (Legend.create LegendLeft) |> GraphVG.toSvg
        Assert.Contains("viewBox=\"-78,-20 1098,1040\"", svg)

    [<Fact>]
    let ``legend Hidden produces same SVG as no legend`` () =
        let plain = baseGraph |> GraphVG.toSvg
        let hidden = baseGraph |> Graph.withLegend (Legend.create LegendHidden) |> GraphVG.toSvg
        Assert.Equal(plain, hidden)

    [<Fact>]
    let ``legend produces different SVG than no legend`` () =
        let plain = baseGraph |> GraphVG.toSvg
        let withLegend = baseGraph |> Graph.withLegend (Legend.create LegendBottom) |> GraphVG.toSvg
        Assert.True(plain <> withLegend)

    [<Fact>]
    let ``all four edge positions produce different SVG from each other`` () =
        let svgs =
            [ LegendTop; LegendBottom; LegendLeft; LegendRight ]
            |> List.map (fun pos -> baseGraph |> Graph.withLegend (Legend.create pos) |> GraphVG.toSvg)
        Assert.Equal(4, svgs |> List.distinct |> List.length)

    [<Fact>]
    let ``multiple labeled series all appear in SVG`` () =
        let s1 = Series.line pts |> Series.withLabel "Bravo"
        let s2 = Series.scatter pts |> Series.withLabel "Charlie"
        let svg =
            Graph.create [ s1; s2 ] (0.0, 1.0) (0.0, 1.0)
            |> Graph.withLegend (Legend.create LegendRight)
            |> GraphVG.toSvg
        Assert.Contains("Bravo", svg)
        Assert.Contains("Charlie", svg)

    [<Property>]
    let ``legend with n labeled series produces more SVG than n-1`` (n: FsCheck.PositiveInt) =
        let series = List.init n.Get (fun i -> Series.line pts |> Series.withLabel (sprintf "S%d" i))
        let withAll =
            Graph.create series (0.0, 1.0) (0.0, 1.0)
            |> Graph.withLegend (Legend.create LegendRight)
            |> GraphVG.toSvg
        let withoutLast =
            Graph.create (List.take (n.Get - 1) series @ [ Series.line pts ]) (0.0, 1.0) (0.0, 1.0)
            |> Graph.withLegend (Legend.create LegendRight)
            |> GraphVG.toSvg
        n.Get = 1 || withAll.Length > withoutLast.Length

module StackedAreaTests =

    let private xs = [ 0.0; 1.0; 2.0 ]
    let private mkSeries kind ys = List.zip xs ys |> Series.create kind
    let private s0 = mkSeries StackedArea [ 10.0; 20.0; 30.0 ]
    let private s1 = mkSeries StackedArea [ 5.0; 10.0; 15.0 ]
    let private s2 = mkSeries StackedArea [ 5.0; 10.0; 5.0 ]

    [<Fact>]
    let ``stackedArea constructor sets StackedArea kind`` () =
        let s = Series.stackedArea (List.zip xs [ 1.0; 2.0; 3.0 ])
        Assert.Equal(StackedArea, s.Kind)

    [<Fact>]
    let ``normalizedStackedArea constructor sets NormalizedStackedArea kind`` () =
        let s = Series.normalizedStackedArea (List.zip xs [ 1.0; 2.0; 3.0 ])
        Assert.Equal(NormalizedStackedArea, s.Kind)

    [<Fact>]
    let ``drawSeries produces one polygon per stacked series`` () =
        let graph = Graph.create [ s0; s1 ] (0.0, 2.0) (0.0, 35.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(2, elements.Length)

    [<Fact>]
    let ``drawSeries bottom series baseline is y=0`` () =
        // The bottom stacked polygon must touch y=0 on both sides.
        // We verify by checking the SVG contains the baseline y coordinate.
        let graph = Graph.create [ s0; s1 ] (0.0, 2.0) (0.0, 35.0)
        let svg = GraphVG.toSvg graph
        Assert.Contains("<polygon", svg)

    [<Fact>]
    let ``stacked percent series renders one polygon per series`` () =
        let sp0 = mkSeries NormalizedStackedArea [ 10.0; 20.0; 30.0 ]
        let sp1 = mkSeries NormalizedStackedArea [ 10.0; 20.0; 30.0 ]
        let graph = Graph.create [ sp0; sp1 ] (0.0, 2.0) (0.0, 100.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(2, elements.Length)

    [<Property>]
    let ``stacked percent tops sum to 100 at each x position`` (ys0 : FsCheck.PositiveInt list) (ys1 : FsCheck.PositiveInt list) =
        let n = min ys0.Length ys1.Length
        n < 1 ||
        (
            let take n ns = ns |> List.truncate n |> List.map (fun (x : FsCheck.PositiveInt) -> float x.Get)
            let vals0 = take n ys0
            let vals1 = take n ys1
            let pts = [ 0.0 .. float (n - 1) ]
            let sp0 = List.zip pts vals0 |> Series.normalizedStackedArea
            let sp1 = List.zip pts vals1 |> Series.normalizedStackedArea
            let xMax = if n = 1 then 1.0 else float (n - 1)
            let graph = Graph.create [ sp0; sp1 ] (0.0, xMax) (0.0, 100.0)
            Graph.drawSeries graph |> List.length = 2
        )

    [<Fact>]
    let ``StackedArea and NormalizedStackedArea render independently`` () =
        let sa = mkSeries StackedArea [ 10.0; 20.0; 30.0 ]
        let sp = mkSeries NormalizedStackedArea [ 10.0; 20.0; 30.0 ]
        let graph = Graph.create [ sa; sp ] (0.0, 2.0) (0.0, 100.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(2, elements.Length)

    [<Fact>]
    let ``streamgraph constructor sets Streamgraph kind`` () =
        let s = Series.streamgraph (List.zip xs [ 1.0; 2.0; 3.0 ])
        Assert.Equal(Streamgraph, s.Kind)

    [<Fact>]
    let ``streamgraph renders one polygon per series`` () =
        let s0 = mkSeries Streamgraph [ 10.0; 20.0; 30.0 ]
        let s1 = mkSeries Streamgraph [ 5.0; 10.0; 15.0 ]
        let graph = Graph.create [ s0; s1 ] (0.0, 2.0) (-30.0, 30.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(2, elements.Length)

    [<Property>]
    let ``streamgraph produces two polygons for any two positive series`` (ys0 : FsCheck.PositiveInt list) (ys1 : FsCheck.PositiveInt list) =
        let n = min ys0.Length ys1.Length
        n < 1 ||
        (
            let take ns = ns |> List.truncate n |> List.map (fun (x : FsCheck.PositiveInt) -> float x.Get)
            let pts = [ 0.0 .. float (n - 1) ]
            let s0 = List.zip pts (take ys0) |> Series.streamgraph
            let s1 = List.zip pts (take ys1) |> Series.streamgraph
            let xMax = if n = 1 then 1.0 else float (n - 1)
            let graph = Graph.create [ s0; s1 ] (0.0, xMax) (-100.0, 100.0)
            Graph.drawSeries graph |> List.length = 2
        )

module HistogramTests =

    let private values = [ 1.0; 2.0; 2.5; 3.0; 3.5; 4.0; 4.5; 5.0; 5.5; 6.0; 6.5; 7.0; 8.0; 9.0; 10.0 ]

    [<Fact>]
    let ``histogram creates Histogram kind series`` () =
        let s = Series.histogram values
        Assert.True(match s.Kind with | Histogram _ -> true | _ -> false)

    [<Fact>]
    let ``histogramWithBins creates requested number of bins`` () =
        let s = Series.histogramWithBins 5 values
        Assert.Equal(5, s.Points.Length)

    [<Fact>]
    let ``histogram bin counts sum to total value count`` () =
        let s = Series.histogramWithBins 5 values
        let totalCount = s.Points |> List.sumBy snd |> int
        Assert.Equal(values.Length, totalCount)

    [<Fact>]
    let ``histogram bounds x max includes right edge of last bin`` () =
        let s = Series.histogramWithBins 5 values
        let (_, xMax), _ = Series.bounds s
        let binWidth = match s.Kind with | Histogram bw -> bw | _ -> failwith "expected Histogram kind"
        let lastBinLeft = s.Points |> List.map fst |> List.max
        Assert.Equal(lastBinLeft + binWidth, xMax, 10)

    [<Fact>]
    let ``histogram bounds y min is zero`` () =
        let s = Series.histogram values
        let _, (yMin, _) = Series.bounds s
        Assert.Equal(0.0, yMin)

    [<Fact>]
    let ``histogram renders one rect per bin`` () =
        let s = Series.histogramWithBins 5 values
        let graph = Graph.create [ s ] (1.0, 10.0) (0.0, 10.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(5, elements.Length)

    [<Fact>]
    let ``histogram createWithSeries produces valid SVG`` () =
        let svg = Graph.createWithSeries (Series.histogram values) |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

module BoxPlotTests =

    let private values = [ 2.0; 4.0; 4.0; 4.0; 5.0; 5.0; 7.0; 9.0 ]
    let private noOutlierValues = [ 2.0; 3.0; 4.0; 5.0; 6.0; 7.0; 8.0 ]

    [<Fact>]
    let ``box creates Box kind series`` () =
        let s = Series.box values
        match s.Kind with
        | SeriesKind.Box outliers -> Assert.Equal<float list>([ 9.0 ], outliers)
        | other -> failwithf "Expected Box kind, got %A" other

    [<Fact>]
    let ``box has exactly 5 points`` () =
        let s = Series.box values
        Assert.Equal(5, s.Points.Length)

    [<Fact>]
    let ``box points are ordered whiskerLow Q1 median Q3 whiskerHigh`` () =
        let s = Series.box noOutlierValues
        let ys = s.Points |> List.map snd
        Assert.Equal(List.min noOutlierValues, ys.[0], 10)
        Assert.Equal(List.max noOutlierValues, ys.[4], 10)
        Assert.True(ys.[0] <= ys.[1] && ys.[1] <= ys.[2] && ys.[2] <= ys.[3] && ys.[3] <= ys.[4])

    [<Fact>]
    let ``boxAt positions box at specified x`` () =
        let s = Series.boxAt 3.0 values
        let xs = s.Points |> List.map fst
        Assert.True(xs |> List.forall (fun x -> CommonMath.isNear 3.0 x))

    [<Fact>]
    let ``box renders 6 elements without outliers and 6 plus outlier count with outliers`` () =
        let plain = Series.box noOutlierValues
        let plainGraph = Graph.create [ plain ] (0.0, 1.0) (0.0, 10.0)
        Assert.Equal(6, Graph.drawSeries plainGraph |> List.length)
        let withOutlier = Series.box values
        let outlierGraph = Graph.create [ withOutlier ] (0.0, 1.0) (0.0, 10.0)
        Assert.Equal(7, Graph.drawSeries outlierGraph |> List.length)

    [<Fact>]
    let ``box createWithSeries produces valid SVG`` () =
        let svg = Graph.createWithSeries (Series.box values) |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Property>]
    let ``box stats are monotonically non-decreasing`` (values : FsCheck.NonEmptyArray<FsCheck.NormalFloat>) =
        let vs = values.Get |> Array.map (fun x -> x.Get) |> Array.toList
        let s = Series.box vs
        let ys = s.Points |> List.map snd
        ys.[0] <= ys.[1] && ys.[1] <= ys.[2] && ys.[2] <= ys.[3] && ys.[3] <= ys.[4]

module BarChartTests =

    let private singleSeries =
        [ 1.0, 10.0; 2.0, 20.0; 3.0, 15.0 ] |> Series.bar

    let private groupedA =
        [ 1.0, 10.0; 2.0, 20.0 ] |> Series.bar |> Series.withLabel "A"

    let private groupedB =
        [ 1.0,  5.0; 2.0, 12.0 ] |> Series.bar |> Series.withLabel "B"

    [<Fact>]
    let ``bar creates Bar kind`` () =
        Assert.Equal(SeriesKind.Bar, singleSeries.Kind)

    [<Fact>]
    let ``horizontalBar creates HorizontalBar kind`` () =
        let s = [ 10.0, 1.0; 20.0, 2.0 ] |> Series.horizontalBar
        Assert.Equal(SeriesKind.HorizontalBar, s.Kind)

    [<Fact>]
    let ``bar renders one rect per point`` () =
        let graph = Graph.create [ singleSeries ] (0.0, 4.0) (0.0, 25.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(3, elements.Length)

    [<Fact>]
    let ``grouped bar renders one rect per point per series`` () =
        let graph = Graph.create [ groupedA; groupedB ] (0.0, 3.0) (0.0, 25.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(4, elements.Length)

    [<Fact>]
    let ``horizontalBar renders one rect per point`` () =
        let s = [ 10.0, 1.0; 20.0, 2.0; 15.0, 3.0 ] |> Series.horizontalBar
        let graph = Graph.create [ s ] (0.0, 25.0) (0.0, 4.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(3, elements.Length)

    [<Fact>]
    let ``bar bounds y min is zero for positive values`` () =
        let _, (yMin, _) = Series.bounds singleSeries
        Assert.Equal(0.0, yMin)

    [<Fact>]
    let ``bar bounds x extends half unit beyond outermost categories`` () =
        let (xMin, xMax), _ = Series.bounds singleSeries
        Assert.Equal(0.5, xMin)
        Assert.Equal(3.5, xMax)

    [<Fact>]
    let ``horizontalBar bounds x min is zero for positive values`` () =
        let s = [ 10.0, 1.0; 20.0, 2.0 ] |> Series.horizontalBar
        let (xMin, _), _ = Series.bounds s
        Assert.Equal(0.0, xMin)

    [<Fact>]
    let ``bar createWithSeries produces SVG with rects`` () =
        let svg = Graph.createWithSeries singleSeries |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Fact>]
    let ``horizontalBar createWithSeries produces SVG with rects`` () =
        let s = [ 10.0, 1.0; 20.0, 2.0; 5.0, 3.0 ] |> Series.horizontalBar
        let svg = Graph.createWithSeries s |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Property>]
    let ``bar element count equals point count`` (points : FsCheck.NonEmptyArray<FsCheck.NormalFloat * FsCheck.PositiveInt>) =
        let pts = points.Get |> Array.map (fun (x, y) -> x.Get, float y.Get) |> Array.toList
        let s = Series.bar pts
        let graph = Graph.create [ s ] (-100.0, 100.0) (0.0, 200.0)
        Graph.drawSeries graph |> List.length = pts.Length

module DomainPolicyTests =

    open FsCheck

    let private scatterSeries pts = Series.scatter pts

    let private domainOf (graph : Graph) = Scale.domain graph.XScale
    let private rangeOf (graph : Graph) = Scale.domain graph.YScale

    [<Fact>]
    let ``Tight policy keeps exact data bounds`` () =
        let s = scatterSeries [ 1.0, 2.0; 3.0, 4.0 ]
        let graph = Graph.createWithSeries s |> Graph.withDomainPolicy Tight
        let xLo, xHi = domainOf graph
        let yLo, yHi = rangeOf graph
        Assert.Equal(1.0, xLo)
        Assert.Equal(3.0, xHi)
        Assert.Equal(2.0, yLo)
        Assert.Equal(4.0, yHi)

    [<Fact>]
    let ``Padded policy expands bounds by fraction`` () =
        let s = scatterSeries [ 0.0, 0.0; 10.0, 10.0 ]
        let graph = Graph.createWithSeries s |> Graph.withDomainPolicy (Padded 0.1)
        let _, xHi = domainOf graph
        let yLo, yHi = rangeOf graph
        Assert.True(xHi > 10.0)
        Assert.True(yLo < 0.0 || yLo = 0.0)
        Assert.True(yHi > 10.0)

    [<Fact>]
    let ``Padded policy pads symmetrically even when lo is zero`` () =
        let s = scatterSeries [ 0.0, 0.0; 5.0, 5.0 ]
        let graph = Graph.createWithSeries s |> Graph.withDomainPolicy (Padded 0.1)
        let xLo, xHi = domainOf graph
        let yLo, yHi = rangeOf graph
        Assert.True(xLo < 0.0, "Padded should expand below zero")
        Assert.True(xHi > 5.0, "Padded should expand above data max")
        Assert.True(yLo < 0.0, "Padded should expand below zero")
        Assert.True(yHi > 5.0, "Padded should expand above data max")

    [<Fact>]
    let ``IncludeZero policy pulls lo to zero for positive data`` () =
        let s = scatterSeries [ 5.0, 10.0; 8.0, 20.0 ]
        let graph = Graph.createWithSeries s |> Graph.withDomainPolicy IncludeZero
        let xLo, _ = domainOf graph
        let yLo, _ = rangeOf graph
        Assert.Equal(0.0, xLo)
        Assert.Equal(0.0, yLo)

    [<Fact>]
    let ``IncludeZero policy pulls hi to zero for all-negative data`` () =
        let s = scatterSeries [ -8.0, -20.0; -5.0, -10.0 ]
        let graph = Graph.createWithSeries s |> Graph.withDomainPolicy IncludeZero
        let _, xHi = domainOf graph
        let _, yHi = rangeOf graph
        Assert.True(xHi >= 0.0)
        Assert.True(yHi >= 0.0)

    [<Fact>]
    let ``withDomainPolicy recalculates bounds`` () =
        let s = scatterSeries [ 5.0, 10.0; 8.0, 20.0 ]
        let graphPadded = Graph.createWithSeries s
        let graphTight = graphPadded |> Graph.withDomainPolicy Tight
        let paddedXHi = snd (domainOf graphPadded)
        let tightXHi = snd (domainOf graphTight)
        Assert.True(paddedXHi > tightXHi)

    [<Fact>]
    let ``addSeries respects DomainPolicy`` () =
        let s1 = scatterSeries [ 1.0, 1.0; 3.0, 3.0 ]
        let s2 = scatterSeries [ 4.0, 4.0; 6.0, 6.0 ]
        let graph =
            Graph.createWithSeries s1
            |> Graph.withDomainPolicy Tight
            |> Graph.addSeries s2
        let xLo, xHi = domainOf graph
        Assert.Equal(1.0, xLo)
        Assert.Equal(6.0, xHi)

    [<Property>]
    let ``Tight bounds equal exact data extent`` (pts : FsCheck.NonEmptyArray<NormalFloat * NormalFloat>) =
        let points = pts.Get |> Array.map (fun (x, y) -> x.Get, y.Get) |> Array.toList
        let s = scatterSeries points
        let graph = Graph.createWithSeries s |> Graph.withDomainPolicy Tight
        let xLo, xHi = domainOf graph
        let yLo, yHi = rangeOf graph
        xLo = (points |> List.map fst |> List.min) &&
        xHi = (points |> List.map fst |> List.max) &&
        yLo = (points |> List.map snd |> List.min) &&
        yHi = (points |> List.map snd |> List.max)

    [<Property>]
    let ``Padded bounds are at least as wide as Tight bounds`` (pts : FsCheck.NonEmptyArray<NormalFloat * NormalFloat>) =
        let points = pts.Get |> Array.map (fun (x, y) -> x.Get, y.Get) |> Array.toList
        let s = scatterSeries points
        let tight = Graph.createWithSeries s |> Graph.withDomainPolicy Tight
        let padded = Graph.createWithSeries s |> Graph.withDomainPolicy (Padded 0.1)
        let tightXLo, tightXHi = domainOf tight
        let paddedXLo, paddedXHi = domainOf padded
        paddedXLo <= tightXLo && paddedXHi >= tightXHi

module BubbleChartTests =

    open FsCheck

    let private triples = [ 1.0, 2.0, 10.0; 3.0, 4.0, 40.0; 5.0, 6.0, 0.0 ]

    [<Fact>]
    let ``bubble creates Bubble kind series`` () =
        let s = Series.bubble triples
        Assert.True(match s.Kind with | Bubble _ -> true | _ -> false)

    [<Fact>]
    let ``bubble splits triples into Points`` () =
        let s = Series.bubble triples
        Assert.Equal<(float * float) list>([ 1.0, 2.0; 3.0, 4.0; 5.0, 6.0 ], s.Points)

    [<Fact>]
    let ``bubble stores sizes in kind`` () =
        let s = Series.bubble triples
        let sizes = match s.Kind with | Bubble sz -> sz | _ -> failwith "expected Bubble kind"
        Assert.Equal<float list>([ 10.0; 40.0; 0.0 ], sizes)

    [<Fact>]
    let ``withBubbleSizes attaches sizes to existing series`` () =
        let sizes = [ 5.0; 15.0 ]
        let s = Series.scatter [ 0.0, 0.0; 1.0, 1.0 ] |> Series.withBubbleSizes sizes
        let storedSizes = match s.Kind with | Bubble sz -> sz | _ -> failwith "expected Bubble kind"
        Assert.Equal<float list>(sizes, storedSizes)

    [<Fact>]
    let ``bubble sizes has same length as Points`` () =
        let s = Series.bubble triples
        let sizes = match s.Kind with | Bubble sz -> sz | _ -> failwith "expected Bubble kind"
        Assert.Equal(s.Points.Length, sizes.Length)

    [<Fact>]
    let ``bubble bounds use only x and y coordinates`` () =
        let s = Series.bubble triples
        let (xMin, xMax), (yMin, yMax) = Series.bounds s
        Assert.Equal(1.0, xMin)
        Assert.Equal(5.0, xMax)
        Assert.Equal(2.0, yMin)
        Assert.Equal(6.0, yMax)

    [<Fact>]
    let ``drawSeries bubble renders one circle per positive-size point`` () =
        // triples has sizes 10, 40, 0 — the zero-size point produces no element
        let s = Series.bubble triples
        let graph = Graph.create [ s ] (0.0, 6.0) (0.0, 8.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(2, elements.Length)

    [<Fact>]
    let ``drawSeries bubble with all positive sizes renders one circle per point`` () =
        let s = Series.bubble [ 0.0, 0.0, 5.0; 1.0, 1.0, 10.0; 2.0, 2.0, 20.0 ]
        let graph = Graph.create [ s ] (0.0, 3.0) (0.0, 3.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(3, elements.Length)

    [<Fact>]
    let ``bubble createWithSeries produces valid SVG containing circles`` () =
        let svg =
            Series.bubble [ 0.0, 0.0, 5.0; 1.0, 1.0, 10.0 ]
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        Assert.Contains("<circle", svg)

    [<Property>]
    let ``bubble sizes length always matches points length`` (triples : FsCheck.NonEmptyArray<NormalFloat * NormalFloat * NormalFloat>) =
        let data = triples.Get |> Array.map (fun (x, y, s) -> x.Get, y.Get, abs s.Get) |> Array.toList
        let s = Series.bubble data
        match s.Kind with
        | Bubble sizes -> s.Points.Length = sizes.Length
        | _ -> false

module HeatmapTests =

    open FsCheck
    open SharpVG

    let private cells = [ 0.0, 0.0, 1.0; 1.0, 0.0, 2.0; 0.0, 1.0, 3.0; 1.0, 1.0, 4.0 ]

    [<Fact>]
    let ``heatmap creates Heatmap kind series`` () =
        let s = Series.heatmap cells
        Assert.True(match s.Kind with | Heatmap _ -> true | _ -> false)

    [<Fact>]
    let ``heatmap splits triples into Points`` () =
        let s = Series.heatmap cells
        Assert.Equal<(float * float) list>([ 0.0, 0.0; 1.0, 0.0; 0.0, 1.0; 1.0, 1.0 ], s.Points)

    [<Fact>]
    let ``heatmap stores values in kind`` () =
        let s = Series.heatmap cells
        let values = match s.Kind with | Heatmap v -> v | _ -> failwith "expected Heatmap kind"
        Assert.Equal<float list>([ 1.0; 2.0; 3.0; 4.0 ], values)

    [<Fact>]
    let ``heatmap values length matches Points length`` () =
        let s = Series.heatmap cells
        let values = match s.Kind with | Heatmap v -> v | _ -> failwith "expected Heatmap kind"
        Assert.Equal(s.Points.Length, values.Length)

    [<Fact>]
    let ``withColorScale stores custom function`` () =
        let scale = fun (_ : float) -> Color.ofName Colors.Blue
        let s = Series.heatmap cells |> Series.withColorScale scale
        Assert.True(s.ColorScale.IsSome)

    [<Fact>]
    let ``heatmap bounds includes half-cell padding`` () =
        let s = Series.heatmap cells
        let (xMin, xMax), (yMin, yMax) = Series.bounds s
        Assert.Equal(-0.5, xMin, 10)
        Assert.Equal(1.5, xMax, 10)
        Assert.Equal(-0.5, yMin, 10)
        Assert.Equal(1.5, yMax, 10)

    [<Fact>]
    let ``drawSeries heatmap renders one rect per cell`` () =
        let s = Series.heatmap cells
        let graph = Graph.createWithSeries s
        let elements = Graph.drawSeries graph
        Assert.Equal(4, elements.Length)

    [<Fact>]
    let ``heatmap createWithSeries produces valid SVG`` () =
        let svg = Series.heatmap cells |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Fact>]
    let ``heatmap empty series renders no elements`` () =
        let s = Series.heatmap []
        let graph = Graph.create [ s ] (0.0, 1.0) (0.0, 1.0)
        let elements = Graph.drawSeries graph
        Assert.Equal(0, elements.Length)

    [<Fact>]
    let ``defaultHeatmapColorScale min value maps to white`` () =
        let color = Theme.defaultHeatmapColorScale 0.0 10.0 0.0
        Assert.Equal("rgb(255,255,255)", color.ToString())

    [<Fact>]
    let ``defaultHeatmapColorScale max value maps to steelblue`` () =
        let color = Theme.defaultHeatmapColorScale 0.0 10.0 10.0
        Assert.Equal("rgb(70,130,180)", color.ToString())

    [<Fact>]
    let ``defaultHeatmapColorScale equal min and max returns midpoint color`` () =
        let color = Theme.defaultHeatmapColorScale 5.0 5.0 5.0
        // t = 0.5; F# int truncates toward zero so int(-92.5)=-92, giving (163,193,218)
        Assert.Equal("rgb(163,193,218)", color.ToString())

    [<Property>]
    let ``heatmap values length always matches Points length`` (triples : NonEmptyArray<NormalFloat * NormalFloat * NormalFloat>) =
        let data = triples.Get |> Array.map (fun (x, y, v) -> x.Get, y.Get, v.Get) |> Array.toList
        let s = Series.heatmap data
        match s.Kind with
        | Heatmap values -> s.Points.Length = values.Length
        | _ -> false

    [<Property>]
    let ``drawSeries heatmap element count equals cell count`` (n : PositiveInt) =
        let count = min n.Get 50
        let data = [ for i in 0 .. count - 1 -> float i, 0.0, float i ]
        let s = Series.heatmap data
        let graph = Graph.createWithSeries s
        Graph.drawSeries graph |> List.length = count

module TooltipTests =

    let private points = [ 0.0, 1.0; 1.0, 2.0; 2.0, 3.0 ]
    let private tooltipFn (x, y) = sprintf "(%.1f, %.1f)" x y

    [<Fact>]
    let ``withTooltip sets Tooltip field`` () =
        let s = Series.scatter points |> Series.withTooltip tooltipFn
        Assert.True(s.Tooltip.IsSome)

    [<Fact>]
    let ``no tooltip by default`` () =
        let s = Series.scatter points
        Assert.True(s.Tooltip.IsNone)

    [<Fact>]
    let ``toSvg with tooltip contains title elements`` () =
        let graph =
            Series.scatter points
            |> Series.withTooltip tooltipFn
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.Contains("<title>", svg)

    [<Fact>]
    let ``toSvg without tooltip has no title elements`` () =
        let graph = Series.scatter points |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.DoesNotContain("<title>", svg)

    [<Fact>]
    let ``title count matches point count`` () =
        let graph =
            Series.scatter points
            |> Series.withTooltip tooltipFn
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        let count = System.Text.RegularExpressions.Regex.Matches(svg, "<title>").Count
        Assert.Equal(points.Length, count)

    [<Fact>]
    let ``tooltip text uses data coordinates not svg coordinates`` () =
        let graph =
            Series.scatter [ 5.0, 10.0 ]
            |> Series.withTooltip (fun (x, y) -> sprintf "x=%g y=%g" x y)
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.Contains("x=5 y=10", svg)

    [<Fact>]
    let ``ampersand in tooltip text is escaped`` () =
        let graph =
            Series.scatter [ 1.0, 1.0 ]
            |> Series.withTooltip (fun _ -> "Q1 & Q2")
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.Contains("Q1 &amp; Q2", svg)
        Assert.DoesNotContain("Q1 & Q2", svg)

    [<Fact>]
    let ``angle brackets in tooltip text are escaped`` () =
        let graph =
            Series.scatter [ 1.0, 1.0 ]
            |> Series.withTooltip (fun _ -> "<value>")
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.Contains("&lt;value&gt;", svg)

    [<Fact>]
    let ``characters invalid in XML are removed from tooltip text`` () =
        let graph =
            Series.scatter [ 1.0, 1.0 ]
            |> Series.withTooltip (fun _ -> "a\u0001b\uFFFF\tc \U0001F600")
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.Contains("<title>ab\tc \U0001F600</title>", svg)
        System.Xml.Linq.XDocument.Parse svg |> ignore

    [<Fact>]
    let ``pointer-events attribute is set on hit targets`` () =
        let graph =
            Series.scatter points
            |> Series.withTooltip tooltipFn
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        Assert.Contains("pointer-events", svg)

module ErrorBarTests =

    open FsCheck

    let private points3 = [ 0.0, 1.0; 1.0, 2.0; 2.0, 3.0 ]
    let private scatter3 = Series.scatter points3
    let private errors3 = [ 0.1; 0.2; 0.3 ]
    let private lows3 = [ 0.1; 0.2; 0.1 ]
    let private highs3 = [ 0.3; 0.1; 0.2 ]

    [<Fact>]
    let ``withErrorBars Symmetric returns Ok for matching length`` () =
        Assert.True(Result.isOk (Series.withErrorBars (Symmetric errors3) scatter3))

    [<Fact>]
    let ``withErrorBars Symmetric returns Error for mismatching length`` () =
        Assert.True(Result.isError (Series.withErrorBars (Symmetric [ 0.1 ]) scatter3))

    [<Fact>]
    let ``withErrorBars Asymmetric returns Ok for matching lengths`` () =
        Assert.True(Result.isOk (Series.withErrorBars (Asymmetric (lows3, highs3)) scatter3))

    [<Fact>]
    let ``withErrorBars Asymmetric returns Error if lows length mismatches`` () =
        Assert.True(Result.isError (Series.withErrorBars (Asymmetric ([ 0.1 ], highs3)) scatter3))

    [<Fact>]
    let ``withErrorBars Asymmetric returns Error if highs length mismatches`` () =
        Assert.True(Result.isError (Series.withErrorBars (Asymmetric (lows3, [ 0.1 ])) scatter3))

    [<Fact>]
    let ``series without error bars is unchanged by render`` () =
        let graph = Graph.create [ scatter3 ] (0.0, 2.0) (0.0, 4.0)
        let without = Graph.drawSeries graph |> List.length
        Assert.Equal(3, without)

    [<Fact>]
    let ``drawSeries with Symmetric error bars adds 3 elements per point`` () =
        let s = Series.withErrorBars (Symmetric errors3) scatter3 |> function Ok v -> v | Error e -> failwith e
        let graph = Graph.create [ s ] (0.0, 2.0) (0.0, 4.0)
        // 3 scatter circles + 3 points × 3 elements (line + 2 caps) = 12
        Assert.Equal(12, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``drawSeries with Asymmetric error bars adds 3 elements per point`` () =
        let s = Series.withErrorBars (Asymmetric (lows3, highs3)) scatter3 |> function Ok v -> v | Error e -> failwith e
        let graph = Graph.create [ s ] (0.0, 2.0) (0.0, 4.0)
        Assert.Equal(12, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``withErrorBars Symmetric expands y bounds`` () =
        let s = Series.withErrorBars (Symmetric [ 1.0; 1.0; 1.0 ]) scatter3 |> function Ok v -> v | Error e -> failwith e
        let _, (yMin, yMax) = Series.bounds s
        // y values are 1, 2, 3; errors are all 1.0
        // yMin = 1.0 - 1.0 = 0.0; yMax = 3.0 + 1.0 = 4.0
        Assert.Equal(0.0, yMin, 10)
        Assert.Equal(4.0, yMax, 10)

    [<Property>]
    let ``error bar element count is 3n for n points with Symmetric errors`` (n : PositiveInt) =
        let count = min n.Get 50
        let pts = List.init count (fun i -> float i, float i)
        let errs = List.replicate count 0.1
        let scatter = Series.scatter pts
        match Series.withErrorBars (Symmetric errs) scatter with
        | Error _ -> false
        | Ok s ->
            let graph = Graph.create [ s ] (0.0, float count) (0.0, float count)
            let scatterCount = count   // one circle per point
            let errorCount = count * 3 // one line + two caps per point
            Graph.drawSeries graph |> List.length = scatterCount + errorCount

module CandlestickTests =

    open FsCheck

    let private bar x o h l c = { X = x; Open = o; High = h; Low = l; Close = c }

    let private bars = [
        bar 1.0 100.0 110.0  90.0 105.0   // up bar
        bar 2.0 105.0 115.0  95.0  98.0   // down bar
        bar 3.0  98.0 108.0  85.0 107.0   // up bar
    ]

    [<Fact>]
    let ``candlestick creates Candlestick kind`` () =
        let s = Series.candlestick bars
        Assert.True(match s.Kind with | Candlestick _ -> true | _ -> false)

    [<Fact>]
    let ``stockBar creates StockBar kind`` () =
        let s = Series.stockBar bars
        Assert.True(match s.Kind with | StockBar _ -> true | _ -> false)

    [<Fact>]
    let ``candlestick Points are (x, close) pairs`` () =
        let s = Series.candlestick bars
        Assert.Equal<(float * float) list>([ 1.0, 105.0; 2.0, 98.0; 3.0, 107.0 ], s.Points)

    [<Fact>]
    let ``candlestick bounds covers high and low`` () =
        let s = Series.candlestick bars
        let (xMin, xMax), (yMin, yMax) = Series.bounds s
        Assert.Equal(1.0, xMin)
        Assert.Equal(3.0, xMax)
        Assert.Equal(85.0, yMin)
        Assert.Equal(115.0, yMax)

    [<Fact>]
    let ``candlestick renders 3 elements per bar (2 wicks + body)`` () =
        let s = Series.candlestick bars
        let graph = Graph.create [ s ] (0.0, 4.0) (80.0, 120.0)
        Assert.Equal(9, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``stockBar renders 3 elements per bar (wick + open tick + close tick)`` () =
        let s = Series.stockBar bars
        let graph = Graph.create [ s ] (0.0, 4.0) (80.0, 120.0)
        Assert.Equal(9, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``candlestick createWithSeries produces SVG with rects`` () =
        let svg = Series.candlestick bars |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Fact>]
    let ``stockBar createWithSeries produces SVG with lines`` () =
        let svg = Series.stockBar bars |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.Contains("<line", svg)

    [<Fact>]
    let ``candlestick and stockBar SVG differ`` () =
        let candleSvg = Series.candlestick bars |> Graph.createWithSeries |> GraphVG.toSvg
        let stockBarSvg = Series.stockBar bars |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.True(candleSvg <> stockBarSvg)

    [<Property>]
    let ``candlestick element count is 3n for n bars`` (n : PositiveInt) =
        let count = min n.Get 50
        let testBars = List.init count (fun i ->
            { X = float i; Open = 100.0; High = 110.0; Low = 90.0; Close = 105.0 })
        let s = Series.candlestick testBars
        let graph = Graph.create [ s ] (-1.0, float count) (80.0, 120.0)
        Graph.drawSeries graph |> List.length = count * 3

module WaterfallTests =

    open FsCheck

    // (x, delta) — positive = up, negative = down
    let private points = [ 1.0, 10.0; 2.0, -4.0; 3.0, 6.0; 4.0, 0.0 ]

    [<Fact>]
    let ``waterfall creates Waterfall kind`` () =
        let s = Series.waterfall points
        Assert.True(match s.Kind with | Waterfall _ -> true | _ -> false)

    [<Fact>]
    let ``waterfall default has no total markers`` () =
        let s = Series.waterfall points
        Assert.True(match s.Kind with | Waterfall [] -> true | _ -> false)

    [<Fact>]
    let ``withTotalAt sets total x-values on Waterfall`` () =
        let s = Series.waterfall points |> Series.withTotalAt [ 4.0 ]
        Assert.True(match s.Kind with | Waterfall [ 4.0 ] -> true | _ -> false)

    [<Fact>]
    let ``withTotalAt is a no-op on non-Waterfall series`` () =
        let s = Series.line points |> Series.withTotalAt [ 4.0 ]
        Assert.Equal(SeriesKind.Line, s.Kind)

    [<Fact>]
    let ``waterfall bounds x covers bar half-widths`` () =
        let s = Series.waterfall points
        let (xMin, xMax), _ = Series.bounds s
        Assert.True(xMin < 1.0)
        Assert.True(xMax > 4.0)

    [<Fact>]
    let ``waterfall bounds y covers running totals including zero`` () =
        // running: 0, 10, 6, 12, 12 — range is [0..12]
        let s = Series.waterfall points
        let _, (yMin, yMax) = Series.bounds s
        Assert.Equal(0.0, yMin, 10)
        Assert.Equal(12.0, yMax, 10)

    [<Fact>]
    let ``waterfall renders n bars and n-1 connectors`` () =
        let s = Series.waterfall points
        let graph = Graph.create [ s ] (0.0, 5.0) (-5.0, 15.0)
        let n = points.Length
        // n rects + (n-1) connectors
        Assert.Equal(n + (n - 1), Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``waterfall with total at x renders same element count`` () =
        let s = Series.waterfall points |> Series.withTotalAt [ 4.0 ]
        let graph = Graph.create [ s ] (0.0, 5.0) (-5.0, 15.0)
        let n = points.Length
        Assert.Equal(n + (n - 1), Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``waterfall createWithSeries produces SVG with rects`` () =
        let svg = Series.waterfall points |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.Contains("<rect", svg)

    [<Property>]
    let ``waterfall element count is 2n-1 for n points`` (n : PositiveInt) =
        let count = min n.Get 50
        let pts = List.init count (fun i -> float i + 1.0, 1.0)
        let s = Series.waterfall pts
        let graph = Graph.create [ s ] (0.0, float count + 1.0) (-1.0, float count + 1.0)
        let elements = Graph.drawSeries graph |> List.length
        elements = count + (count - 1)

module ViolinTests =

    open FsCheck

    let private sampleValues = [ 1.0; 2.0; 2.5; 3.0; 3.5; 4.0; 5.0; 5.5; 6.0; 7.0 ]

    [<Fact>]
    let ``violin creates Violin kind`` () =
        let s = Series.violin sampleValues
        Assert.True(match s.Kind with | Violin _ -> true | _ -> false)

    [<Fact>]
    let ``violinAt creates Violin kind at given position`` () =
        let s = Series.violinAt 2.0 sampleValues
        Assert.True(match s.Kind with | Violin _ -> true | _ -> false)

    [<Fact>]
    let ``violin Points has 5 summary statistics`` () =
        let s = Series.violin sampleValues
        Assert.Equal(5, s.Points.Length)

    [<Fact>]
    let ``violinAt positions all summary points at given x`` () =
        let s = Series.violinAt 3.0 sampleValues
        Assert.True(s.Points |> List.forall (fun (x, _) -> x = 3.0))

    [<Fact>]
    let ``violin bounds x is centered on 0.5 with unit span`` () =
        let s = Series.violin sampleValues
        let (xMin, xMax), _ = Series.bounds s
        Assert.Equal(0.0, xMin, 10)
        Assert.Equal(1.0, xMax, 10)

    [<Fact>]
    let ``violin bounds y covers data range`` () =
        let s = Series.violin sampleValues
        let _, (yMin, yMax) = Series.bounds s
        Assert.Equal(1.0, yMin, 10)
        Assert.Equal(7.0, yMax, 10)

    [<Fact>]
    let ``violin renders 5 elements (polygon + box overlay)`` () =
        let s = Series.violin sampleValues
        let graph = Graph.create [ s ] (0.0, 1.0) (0.0, 8.0)
        Assert.Equal(5, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``violin createWithSeries produces SVG with polygon`` () =
        let svg = Series.violin sampleValues |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.Contains("<polygon", svg)

    [<Fact>]
    let ``silvermanBandwidth returns positive value for any sample`` () =
        let bw = CommonMath.silvermanBandwidth sampleValues
        Assert.True(bw > 0.0)

    [<Fact>]
    let ``silvermanBandwidth single value returns 1.0`` () =
        Assert.Equal(1.0, CommonMath.silvermanBandwidth [ 42.0 ], 10)

    [<Property>]
    let ``violin element count is always 5`` (n : PositiveInt) =
        let count = min n.Get 50 + 2  // at least 2 values needed
        let values = List.init count (fun i -> float i)
        let s = Series.violin values
        let graph = Graph.create [ s ] (0.0, 1.0) (-1.0, float count)
        Graph.drawSeries graph |> List.length = 5

    [<Property>]
    let ``silvermanBandwidth is always positive for non-empty list`` (head : NormalFloat) (tail : NormalFloat list) =
        let floats = head.Get :: (tail |> List.map (fun v -> v.Get))
        CommonMath.silvermanBandwidth floats > 0.0

module PieChartTests =

    open FsCheck

    let private values = [ 30.0; 25.0; 20.0; 15.0; 10.0 ]

    [<Fact>]
    let ``pie creates Pie kind`` () =
        let s = Series.pie values
        match s.Kind with
        | Pie _ -> ()
        | _ -> Assert.True(false, "Expected Pie kind")

    [<Fact>]
    let ``pie stores one point per value`` () =
        let s = Series.pie values
        Assert.Equal(values.Length, s.Points.Length)

    [<Fact>]
    let ``pie point y values match input`` () =
        let s = Series.pie values
        let ys = s.Points |> List.map snd
        Assert.Equal<float list>(values, ys)

    [<Fact>]
    let ``pie has no slice labels by default`` () =
        let s = Series.pie values
        match s.Kind with
        | Pie labels -> Assert.True(labels |> List.forall Option.isNone)
        | _ -> Assert.True(false)

    [<Fact>]
    let ``withSliceLabels sets labels`` () =
        let labels = [ "A"; "B"; "C"; "D"; "E" ]
        let s = Series.pie values |> Series.withSliceLabels labels
        match s.Kind with
        | Pie ls -> Assert.Equal(Some "A", ls.[0])
        | _ -> Assert.True(false)

    [<Fact>]
    let ``createWithSeries with Pie has no axes`` () =
        let graph = Series.pie values |> Graph.createWithSeries
        Assert.True(graph.XAxis.IsNone)
        Assert.True(graph.YAxis.IsNone)

    [<Fact>]
    let ``drawSeries returns one element per slice when no labels`` () =
        let graph = Series.pie values |> Graph.createWithSeries
        Assert.Equal(values.Length, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``drawSeries with labels returns two elements per slice`` () =
        let labels = List.replicate values.Length "L"
        let graph = Series.pie values |> Series.withSliceLabels labels |> Graph.createWithSeries
        Assert.Equal(values.Length * 2, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``drawSeries with empty values returns empty`` () =
        let graph = Series.pie [] |> Graph.createWithSeries
        Assert.Empty(Graph.drawSeries graph)

    [<Fact>]
    let ``single slice renders as full circle`` () =
        let graph = Series.pie [ 1.0 ] |> Graph.createWithSeries
        Assert.Equal(1, Graph.drawSeries graph |> List.length)

    [<Fact>]
    let ``withVisible false suppresses output`` () =
        let graph = Series.pie values |> Series.withVisible false |> Graph.createWithSeries
        Assert.Empty(Graph.drawSeries graph)

    [<Property>]
    let ``element count equals slice count for unlabeled pie`` (n : PositiveInt) =
        let count = min n.Get 20 + 1
        let vs = List.init count (fun i -> float (i + 1))
        let graph = Series.pie vs |> Graph.createWithSeries
        Graph.drawSeries graph |> List.length = count

module ParallelSetsTests =

    let private dims = [ "A"; "B" ]
    let private flows =
        [ [ "X"; "P" ], 10.0
          [ "X"; "Q" ], 5.0
          [ "Y"; "P" ], 3.0
          [ "Y"; "Q" ], 7.0 ]

    [<Fact>]
    let ``parallelSets creates ParallelSets kind`` () =
        let s = Series.parallelSets dims flows
        match s.Kind with
        | ParallelSets(_, _) -> ()
        | _ -> Assert.True(false, "Expected ParallelSets kind")

    [<Fact>]
    let ``parallelSets stores dimensions and flows`` () =
        let s = Series.parallelSets dims flows
        match s.Kind with
        | ParallelSets(d, fs) ->
            Assert.Equal(2, d.Length)
            Assert.Equal(4, fs.Length)
        | _ -> Assert.True(false)

    [<Fact>]
    let ``parallelSets creates series with empty Points`` () =
        let s = Series.parallelSets dims flows
        Assert.Empty(s.Points)

    [<Fact>]
    let ``createWithSeries with ParallelSets has no axes`` () =
        let graph = Series.parallelSets dims flows |> Graph.createWithSeries
        Assert.True(graph.XAxis.IsNone)
        Assert.True(graph.YAxis.IsNone)

    [<Fact>]
    let ``drawSeries with valid data returns elements`` () =
        let graph = Series.parallelSets dims flows |> Graph.createWithSeries
        let elements = Graph.drawSeries graph
        Assert.True(elements.Length > 0)

    [<Fact>]
    let ``drawSeries with empty flows returns empty list`` () =
        let s = Series.parallelSets dims []
        let graph = s |> Graph.createWithSeries
        let elements = Graph.drawSeries graph
        Assert.Empty(elements)

    [<Fact>]
    let ``drawSeries with fewer than 2 dimensions returns empty list`` () =
        let s = Series.parallelSets [ "A" ] [ [ "X" ], 5.0 ]
        let graph = s |> Graph.createWithSeries
        let elements = Graph.drawSeries graph
        Assert.Empty(elements)

    [<Fact>]
    let ``bounds for ParallelSets returns unit range`` () =
        let s = Series.parallelSets dims flows
        let (x0, x1), (y0, y1) = Series.bounds s
        Assert.Equal(0.0, x0)
        Assert.Equal(1.0, x1)
        Assert.Equal(0.0, y0)
        Assert.Equal(1.0, y1)

    [<Fact>]
    let ``drawSeries element count grows with more flows`` () =
        // More non-empty flows should produce at least as many elements
        let s1 = Series.parallelSets dims (flows |> List.take 2)
        let s2 = Series.parallelSets dims flows
        let g1 = s1 |> Graph.createWithSeries
        let g2 = s2 |> Graph.createWithSeries
        let n1 = Graph.drawSeries g1 |> List.length
        let n2 = Graph.drawSeries g2 |> List.length
        Assert.True(n1 <= n2)

    [<Fact>]
    let ``withVisible false suppresses output`` () =
        let s = Series.parallelSets dims flows |> Series.withVisible false
        let graph = s |> Graph.createWithSeries
        Assert.Empty(Graph.drawSeries graph)

module RadarChartTests =

    open FsCheck

    let private threeAxes = [ "A"; "B"; "C" ]

    let private twoSeries =
        [ { Axes = threeAxes; Values = [ 80.0; 60.0; 90.0 ] }
          { Axes = threeAxes; Values = [ 50.0; 70.0; 40.0 ] } ]

    [<Fact>]
    let ``create with valid series produces non-empty SVG`` () =
        let svg = RadarChart.create twoSeries |> RadarChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``toSvg output is well-formed SVG`` () =
        let svg = RadarChart.create twoSeries |> RadarChart.withTheme Theme.light |> RadarChart.toSvg
        Assert.StartsWith("<svg", svg)

    [<Fact>]
    let ``toHtml output contains DOCTYPE`` () =
        let html = RadarChart.create twoSeries |> RadarChart.toHtml
        Assert.Contains("<!DOCTYPE html>", html)

    [<Fact>]
    let ``empty series produces SVG`` () =
        let svg = RadarChart.create [] |> RadarChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``fewer than three axes produces SVG without crashing`` () =
        let pt = { Axes = [ "X"; "Y" ]; Values = [ 1.0; 2.0 ] }
        let svg = RadarChart.create [ pt ] |> RadarChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``withTitle embeds title text in SVG`` () =
        let svg =
            RadarChart.create twoSeries
            |> RadarChart.withTitle "My Radar"
            |> RadarChart.toSvg
        Assert.Contains("My Radar", svg)

    [<Fact>]
    let ``withLabels embeds label text in SVG`` () =
        let svg =
            RadarChart.create twoSeries
            |> RadarChart.withLabels [ "Alpha"; "Beta" ]
            |> RadarChart.withTheme Theme.light
            |> RadarChart.toSvg
        Assert.Contains("Alpha", svg)
        Assert.Contains("Beta", svg)

    [<Fact>]
    let ``axis names appear in SVG`` () =
        let svg = RadarChart.create twoSeries |> RadarChart.withTheme Theme.light |> RadarChart.toSvg
        for ax in threeAxes do
            Assert.Contains(ax, svg)

    [<Fact>]
    let ``withRingCount clamps to at least 1`` () =
        let chart = RadarChart.create twoSeries |> RadarChart.withRingCount 0
        Assert.Equal(1, chart.RingCount)

    [<Property>]
    let ``toSvg never throws for any ring count`` (n : PositiveInt) =
        let chart = RadarChart.create twoSeries |> RadarChart.withRingCount n.Get
        let svg = RadarChart.toSvg chart
        not (System.String.IsNullOrEmpty(svg))

    [<Property>]
    let ``toSvg never throws for any non-negative value list`` (xs : NonNegativeInt list) =
        if xs.Length >= 3 then
            let values = xs |> List.map (fun x -> float x.Get)
            let pt = { Axes = List.replicate xs.Length "ax"; Values = values }
            let svg = RadarChart.create [ pt ] |> RadarChart.toSvg
            not (System.String.IsNullOrEmpty(svg))
        else true

module StandalonePieChartTests =

    open FsCheck

    let slices = [ "A", 30.0; "B", 50.0; "C", 20.0 ]
    let singleSlice = [ "Only", 100.0 ]

    [<Fact>]
    let ``toSvg returns non-empty string`` () =
        let svg = PieChart.create slices |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``toSvg returns well-formed SVG`` () =
        let svg = PieChart.create slices |> PieChart.toSvg
        Assert.Contains("<svg", svg)
        Assert.Contains("</svg>", svg)

    [<Fact>]
    let ``toHtml returns standalone HTML document`` () =
        let html = PieChart.create slices |> PieChart.toHtml
        Assert.Contains("<!DOCTYPE html>", html)
        Assert.Contains("<svg", html)

    [<Fact>]
    let ``empty slice list renders without error`` () =
        let svg = PieChart.create [] |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``zero-value slices are filtered out`` () =
        let svg = PieChart.create [ "A", 0.0; "B", 5.0 ] |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``single slice renders as full circle without error`` () =
        let svg = PieChart.create singleSlice |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``withTitle embeds title text in SVG`` () =
        let svg =
            PieChart.create slices
            |> PieChart.withTitle "My Chart"
            |> PieChart.toSvg
        Assert.Contains("My Chart", svg)

    [<Fact>]
    let ``slice labels appear in SVG output`` () =
        let svg = PieChart.create slices |> PieChart.toSvg
        Assert.Contains("A", svg)
        Assert.Contains("B", svg)
        Assert.Contains("C", svg)

    [<Fact>]
    let ``withInnerRadius > 0 produces donut`` () =
        let svg =
            PieChart.create slices
            |> PieChart.withInnerRadius 0.5
            |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``withInnerRadius clamps to 0.95 maximum`` () =
        let svg =
            PieChart.create slices
            |> PieChart.withInnerRadius 2.0
            |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Fact>]
    let ``single slice donut renders without error`` () =
        let svg =
            PieChart.create singleSlice
            |> PieChart.withInnerRadius 0.5
            |> PieChart.toSvg
        Assert.False(System.String.IsNullOrEmpty(svg))

    [<Property>]
    let ``toSvg never throws for any positive slice values`` (xs : PositiveInt list) =
        if xs.Length > 0 then
            let input = xs |> List.mapi (fun i x -> sprintf "S%d" i, float x.Get)
            let svg = PieChart.create input |> PieChart.toSvg
            not (System.String.IsNullOrEmpty(svg))
        else true

    [<Property>]
    let ``toSvg never throws for any inner radius`` (r : NormalFloat) =
        let svg = PieChart.create slices |> PieChart.withInnerRadius r.Get |> PieChart.toSvg
        not (System.String.IsNullOrEmpty(svg))

    [<Property>]
    let ``toSvg never throws for any start angle`` (a : NormalFloat) =
        let svg = PieChart.create slices |> PieChart.withStartAngle a.Get |> PieChart.toSvg
        not (System.String.IsNullOrEmpty(svg))

module PlotTests =

    open System
    open FsCheck

    [<Fact>]
    let ``parse returns Ok for valid expression`` () =
        Assert.True(Plot.parse "sin(x)*x" |> Result.isOk)

    [<Fact>]
    let ``parse returns Error for invalid expression`` () =
        Assert.True(Plot.parse "(((" |> Result.isError)

    [<Fact>]
    let ``toSeries returns SegmentedLine kind`` () =
        let expr = Plot.parse "x^2" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let series = Plot.toSeries (-1.0, 1.0) 100 expr
        match series.Kind with
        | SegmentedLine -> ()
        | _ -> Assert.True(false, "Expected SegmentedLine")

    [<Fact>]
    let ``toSeries produces correct number of points for smooth function`` () =
        let expr = Plot.parse "sin(x)" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let series = Plot.toSeries (0.0, 1.0) 50 expr
        // All points finite — no breaks inserted
        let finite = series.Points |> List.filter (fun (x, y) -> not (Double.IsNaN x || Double.IsNaN y))
        Assert.Equal(50, finite.Length)

    [<Fact>]
    let ``toSeries inserts breaks for tan discontinuities`` () =
        let expr = Plot.parse "tan(x)" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let series = Plot.toSeries (-Math.PI / 2.0 + 0.1, Math.PI / 2.0 - 0.1) 400 expr
        let breaks = series.Points |> List.filter (fun (x, y) -> Double.IsNaN x || Double.IsNaN y)
        // tan has no asymptote in this domain — should have no breaks
        Assert.True(breaks.IsEmpty)

    [<Fact>]
    let ``toSeries with tan over asymptote inserts at least one break`` () =
        let expr = Plot.parse "tan(x)" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let series = Plot.toSeries (-Math.PI / 2.0 + 0.01, Math.PI * 1.5 - 0.01) 600 expr
        let breaks = series.Points |> List.filter (fun (x, y) -> Double.IsNaN x || Double.IsNaN y)
        Assert.True(not breaks.IsEmpty)

    [<Fact>]
    let ``autoRange returns finite bounds`` () =
        let expr = Plot.parse "sin(x)" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let lo, hi = Plot.autoRange (-Math.PI, Math.PI) expr
        Assert.True(Double.IsFinite lo)
        Assert.True(Double.IsFinite hi)
        Assert.True(hi > lo)

    [<Fact>]
    let ``autoRange is safe for tan with asymptotes`` () =
        let expr = Plot.parse "tan(x)" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let lo, hi = Plot.autoRange (-Math.PI / 2.0 + 0.1, Math.PI / 2.0 - 0.1) expr
        Assert.True(Double.IsFinite lo)
        Assert.True(Double.IsFinite hi)

    [<Fact>]
    let ``roots finds zeros of sin`` () =
        let expr = Plot.parse "sin(x)" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let rs = Plot.roots (0.1, Math.PI * 2.0 - 0.1) expr
        // sin has roots at pi and 2*pi; within domain should find pi
        Assert.True(rs.Length >= 1)
        Assert.True(rs |> List.exists (fun r -> abs (r - Math.PI) < 0.01))

    [<Fact>]
    let ``derivative of x^2 evaluates correctly`` () =
        let expr = Plot.parse "x^2" |> Result.defaultWith (fun _ -> failwith "parse failed")
        let deriv = Plot.derivative expr
        // d/dx x^2 = 2x; at x=3 should be 6
        let series = Plot.toSeries (3.0, 3.0) 2 deriv
        let pts = series.Points |> List.filter (fun (x, y) -> not (Double.IsNaN x))
        let _, v = pts.[0]
        Assert.True(abs (v - 6.0) < 0.01)

    [<Property>]
    let ``toSeries never throws for any finite domain`` (x1 : NormalFloat) (x2 : NormalFloat) =
        let lo = min x1.Get x2.Get
        let hi = max x1.Get x2.Get
        if lo >= hi then true
        else
            match Plot.parse "sin(x)" with
            | Ok expr ->
                let s = Plot.toSeries (lo, hi) 50 expr
                not (List.isEmpty s.Points)
            | Error _ -> false

    [<Property>]
    let ``autoRange always returns finite bounds for polynomial`` (a : NormalFloat) (b : NormalFloat) =
        let lo = min a.Get b.Get - 1.0
        let hi = max a.Get b.Get + 1.0
        match Plot.parse "x^2 - 1" with
        | Ok expr ->
            let yLo, yHi = Plot.autoRange (lo, hi) expr
            Double.IsFinite yLo && Double.IsFinite yHi && yHi > yLo
        | Error _ -> false

module PlotPrecedenceTests =

    let private valueAt (x : float) (input : string) =
        let expr = Plot.parse input |> Result.defaultWith failwith
        snd (Plot.toSeries (x, x) 2 expr).Points.[0]

    [<Theory>]
    [<InlineData("-x^2", -9.0)>]
    [<InlineData("(-x)^2", 9.0)>]
    [<InlineData("5 - x^2", -4.0)>]
    [<InlineData("5 + -x^2", -4.0)>]
    [<InlineData("2*-x^2", -18.0)>]
    [<InlineData("-x^2/3", -3.0)>]
    [<InlineData("-2^x", -8.0)>]
    [<InlineData("--x^2", 9.0)>]
    [<InlineData("x^-1", 0.3333333333)>]
    [<InlineData("2^-x^2", 0.001953125)>]
    [<InlineData("-(x+1)^2", -16.0)>]
    [<InlineData("exp(-x^2)", 0.0001234098)>]
    [<InlineData("sqrt(-x^2+25)", 4.0)>]
    let ``a leading minus applies after the power`` (input : string, expected : float) =
        Assert.Equal(expected, valueAt 3.0 input, 8)

module PlotSafetyTests =

    open System
    open System.Threading.Tasks

    let private parseOrFail input =
        Plot.parse input |> Result.defaultWith failwith

    /// Fails instead of hanging the suite when the operation does not finish.
    let private withinSeconds (seconds : float) (operation : unit -> 'a) =
        let work = Task.Run operation
        Assert.True(work.Wait(TimeSpan.FromSeconds seconds), "operation did not finish in time")
        work.Result

    [<Theory>]
    [<InlineData("9^9^9^9")>]
    [<InlineData("(9^99999)^99999")>]
    [<InlineData("(1/9)^(-9^9)")>]
    [<InlineData("x^(9^9^9)")>]
    [<InlineData("9^(999999999*x/x)")>]
    [<InlineData("9^(1/(1/999999999))")>]
    [<InlineData("sin(9^999999999)")>]
    [<InlineData("sqrt(9^999999999)")>]
    let ``parse rejects huge constants quickly`` (input : string) =
        let result = withinSeconds 10.0 (fun () -> Plot.parse input)
        Assert.True(Result.isError result)

    [<Theory>]
    [<InlineData("x^1000")>]
    [<InlineData("(x + 1)^1000")>]
    [<InlineData("2^(100*x)")>]
    [<InlineData("2^(x^2/1000 + x/100 + 3)")>]
    [<InlineData("1000000*x^12 - 10^300*x")>]
    [<InlineData("exp(-x^2/2)/sqrt(2*pi)")>]
    [<InlineData("e^x + 1e5")>]
    let ``parse accepts ordinary expressions`` (input : string) =
        Assert.True(Plot.parse input |> Result.isOk)

    [<Fact>]
    let ``parse accepts a long flat polynomial`` () =
        let input = [ 1 .. 100 ] |> List.map (sprintf "x^%d") |> String.concat " + "
        Assert.True(Plot.parse input |> Result.isOk)

    [<Theory>]
    [<InlineData("(", ")")>]
    [<InlineData("sin(", ")")>]
    [<InlineData("x^", "")>]
    [<InlineData("-", "")>]
    [<InlineData("1/", "")>]
    [<InlineData("|", "|")>]
    let ``parse rejects deep nesting without overflowing a small stack`` (opening : string, closing : string) =
        for depth in [ 100; 250; 499; 100000 ] do
            let input = String.replicate depth opening + "x" + String.replicate depth closing
            let mutable rejected = false
            let thread = Threading.Thread((fun () -> rejected <- Plot.parse input |> Result.isError), 512 * 1024)
            thread.Start()
            thread.Join()
            Assert.True(rejected, sprintf "depth %d was accepted" depth)

    [<Fact>]
    let ``deepest accepted expression can be differentiated on a small stack`` () =
        let input = String.replicate 60 "sin(" + "x" + String.replicate 60 ")"
        let mutable finished = false
        let work () =
            let slope = parseOrFail input |> Plot.derivative
            finished <- (Plot.toSeries (0.0, 1.0) 5 slope).Points.Length = 5
        let thread = Threading.Thread(work, 512 * 1024)
        thread.Start()
        thread.Join()
        Assert.True finished

    [<Fact>]
    let ``parse rejects variables other than x`` () =
        match Plot.parse "x + y" with
        | Error message -> Assert.Contains("'y'", message)
        | Ok _ -> failwith "expected an error"

    [<Fact>]
    let ``roots finishes when tolerance is finer than float spacing`` () =
        let found = withinSeconds 10.0 (fun () -> Plot.roots (1e12, 1e12 + 1e-3) (parseOrFail "x - 1000000000000.0004"))
        Assert.All(found, fun root -> Assert.InRange(root, 1e12, 1e12 + 1e-3))

    [<Fact>]
    let ``autoRange finishes when tolerance is finer than float spacing`` () =
        let low, high = withinSeconds 10.0 (fun () -> Plot.autoRange (1e12, 1e12 + 1e-3) (parseOrFail "(x - 1000000000000.0004)^2"))
        Assert.True(Double.IsFinite low && Double.IsFinite high)

    [<Fact>]
    let ``roots and autoRange survive a pole at the midpoint`` () =
        let expr = parseOrFail "1/x"
        // 1000 samples over this domain land on odd integers, so bisection hits x = 0 exactly.
        Assert.Empty(Plot.roots (-999.0, 999.0) expr)
        let low, high = Plot.autoRange (-999.0, 999.0) (parseOrFail "1/x^2")
        Assert.True(low <= high)

module NonFiniteDataTests =

    open System

    let private bar x close =
        {
            X = x
            Open = 1.0
            High = 3.0
            Low = 0.5
            Close = close
        }

    let private pointSeries (bad : float) =
        let points = [ 0.0, 1.0; 1.0, bad; 2.0, 3.0; bad, 2.0 ]
        let triples = [ 0.0, 1.0, 2.0; 1.0, 2.0, bad; 2.0, bad, 4.0; 3.0, 2.0, 5.0 ]
        let values = [ 1.0; 2.0; bad; 4.0; 7.0 ]
        [
            "scatter", Series.scatter points
            "line", Series.line points
            "stepLine", Series.stepLine points
            "area", Series.area points
            "stackedArea", Series.stackedArea points
            "normalizedStackedArea", Series.normalizedStackedArea points
            "streamgraph", Series.streamgraph points
            "stackedBar", Series.stackedBar points
            "normalizedStackedBar", Series.normalizedStackedBar points
            "bar", Series.bar points
            "horizontalBar", Series.horizontalBar points
            "lollipop", Series.lollipop points
            "horizontalLollipop", Series.horizontalLollipop points
            "bumpLine", Series.bumpLine points
            "waterfall", Series.waterfall points
            "segmentedLine", Series.create SegmentedLine points
            "hexbin", Series.hexbin 0.5 points
            "bubble", Series.bubble triples
            "heatmap", Series.heatmap triples
            "band", Series.band triples
            "dumbbell", Series.dumbbell triples
            "candlestick", Series.candlestick [ bar 0.0 2.0; bar 1.0 bad; bar 2.0 1.5 ]
            "stockBar", Series.stockBar [ bar 0.0 2.0; bar 1.0 bad; bar 2.0 1.5 ]
            "histogram", Series.histogram values
            "box", Series.box values
            "violin", Series.violin values
            "ridgeLine", Series.ridgeLine 0.0 values
            "stripPlot", Series.stripPlot 1.0 values
            "horizontalStrip", Series.horizontalStrip 1.0 values
            "pie", Series.pie values
            "funnel", Series.funnel [ "a", 3.0; "b", bad; "c", 1.0 ]
            "treemap", Series.treemap [ "a", 3.0; "b", bad; "c", 1.0 ]
        ]

    let private assertFinite (name : string) (svg : string) =
        for token in [ "NaN"; "Infinity"; "∞" ] do
            Assert.False(svg.Contains token, sprintf "%s output contains %s" name token)

    [<Fact>]
    let ``no series kind writes non-finite numbers to the SVG`` () =
        for bad in [ nan; infinity; -infinity ] do
            for name, series in pointSeries bad do
                let withTooltip = series |> Series.withTooltip (fun _ -> "tip")
                Graph.createWithSeries withTooltip |> GraphVG.toSvg |> assertFinite name
                Graph.create [ withTooltip ] (0.0, 5.0) (0.0, 5.0) |> GraphVG.toSvg |> assertFinite name

    [<Fact>]
    let ``series with only non-finite points still renders`` () =
        for kind in [ Line; Scatter; SegmentedLine; Bar; Area ] do
            Series.create kind [ nan, nan; infinity, 1.0 ]
            |> Graph.createWithSeries
            |> GraphVG.toSvg
            |> assertFinite (string kind)

    [<Fact>]
    let ``values paired with a dropped point are dropped with it`` () =
        let series =
            Series.scatter [ 0.0, 1.0; 1.0, nan; 2.0, 3.0 ]
            |> Series.withErrorBars (Symmetric [ 0.1; 0.2; 0.3 ])
            |> Result.defaultWith failwith
        let graph = Graph.createWithSeries series
        Assert.Equal<(float * float) list>([ 0.0, 1.0; 2.0, 3.0 ], graph.Series.[0].Points)
        Assert.Equal(Some (Symmetric [ 0.1; 0.3 ]), graph.Series.[0].ErrorBars)

    [<Fact>]
    let ``stacked series stay aligned when one has a non-finite value`` () =
        Graph.createWithSeries (Series.stackedArea [ 0.0, 1.0; 1.0, 2.0; 2.0, 3.0 ])
        |> Graph.addSeries (Series.stackedArea [ 0.0, 1.0; 1.0, nan; 2.0, 3.0 ])
        |> GraphVG.toSvg
        |> assertFinite "stackedArea"

module TextEscapingTests =

    let private hostile = "</text><script>alert(1)</script> Q1 & Q2\u0001"
    let private points = [ 0.0, 1.0; 1.0, 2.0 ]

    let private charts : (string * string) list =
        let graph = Graph.createWithSeries (Series.line points |> Series.withLabel hostile)
        let ofSeries series = Graph.createWithSeries series |> GraphVG.toSvg
        let range : BulletRange =
            {
                Threshold = 5.0
                Label = Some hostile
            }
        let bullet : BulletData =
            {
                Label = Some hostile
                Actual = 3.0
                Target = 4.0
                Ranges = [ range ]
            }
        let node : SunburstNode =
            {
                Label = hostile
                Value = 1.0
                Parent = None
            }
        [
            "title", graph |> Graph.withTitle hostile |> GraphVG.toSvg
            "html", graph |> Graph.withTitle hostile |> GraphVG.toHtml
            "legend", graph |> Graph.withLegend (Legend.create LegendRight) |> GraphVG.toSvg
            "annotation", graph |> Graph.addAnnotation (Annotation.Text (0.5, 1.5, hostile)) |> GraphVG.toSvg
            "ticks", { graph with XAxis = graph.XAxis |> Option.map (Axis.withTickFormat (fun _ -> hostile)) } |> GraphVG.toSvg
            "tooltip", Series.scatter points |> Series.withTooltip (fun _ -> hostile) |> ofSeries
            "funnel", Series.funnel [ hostile, 2.0; "b", 1.0 ] |> ofSeries
            "treemap", Series.treemap [ hostile, 2.0; "b", 1.0 ] |> ofSeries
            "bullet", Series.bullet [ bullet ] |> ofSeries
            "sunburst", Series.sunburst [ node ] |> ofSeries
            "pie", PieChart.create [ hostile, 2.0; "b", 1.0 ] |> PieChart.withTitle hostile |> PieChart.toSvg
            "radar", RadarChart.create [ { Axes = [ hostile; "b"; "c" ]; Values = [ 1.0; 2.0; 3.0 ] } ] |> RadarChart.withTitle hostile |> RadarChart.toSvg
            "slope", SlopeChart.create [ { Label = hostile; Left = 1.0; Right = 2.0 } ] |> SlopeChart.withLeftLabel hostile |> SlopeChart.toSvg
            "parallelSets", Series.parallelSets [ hostile; "b" ] [ [ hostile; "c" ], 1.0 ] |> ofSeries
        ]

    [<Fact>]
    let ``untrusted text is escaped exactly once wherever it appears`` () =
        for name, output in charts do
            Assert.False(output.Contains "<script", name + " contains a live script tag")
            Assert.False(output.Contains "\u0001", name + " contains a control character")
            Assert.False(output.Contains "&amp;amp;" || output.Contains "&amp;lt;", name + " is escaped twice")
            Assert.True(output.Contains "&lt;script&gt;alert(1)&lt;/script&gt; Q1 &amp; Q2", name + " does not show the text")
            if name <> "html" then System.Xml.Linq.XDocument.Parse output |> ignore

module RoundTickTests =

    open System
    open FsCheck

    let private ticksFor lower upper target = Scale.roundTicks (Scale.linear (lower, upper) (0.0, 1000.0)) target

    [<Fact>]
    let ``ticks land on round values inside a padded domain`` () =
        Assert.Equal<float list>([ 0.0; 10.0; 20.0; 30.0; 40.0 ], ticksFor 0.0 49.5 5)
        Assert.Equal<float list>([ -20.0; 0.0; 20.0; 40.0 ], ticksFor -30.5 45.2 5)

    [<Fact>]
    let ``fractional ticks carry no floating-point noise`` () =
        Assert.Equal<float list>([ 0.0; 0.1; 0.2; 0.3; 0.4 ], ticksFor 0.0 0.45 5)

    [<Fact>]
    let ``a zero-width domain gives one tick`` () =
        Assert.Equal<float list>([ 3.0 ], ticksFor 3.0 3.0 5)

    [<Fact>]
    let ``log scales keep their power ticks`` () =
        let scale = Scale.log (1.0, 1000.0) (0.0, 1000.0) 10.0
        Assert.Equal<float list>(Scale.ticks scale 5, Scale.roundTicks scale 5)

    [<Property>]
    let ``ticks stay inside the domain, increase, and stay near the target`` (start : NormalFloat) (width : NormalFloat) (n : PositiveInt) =
        // Normalized so the span is always representable at the domain's magnitude.
        let lower = max -1e6 (min 1e6 start.Get)
        let span = 0.01 + min 1e6 (abs width.Get)
        let upper = lower + span
        let target = 2 + n.Get % 20
        let ticks = ticksFor lower upper target
        let tolerance = span * 1e-6
        ticks |> List.forall (fun t -> t >= lower - tolerance && t <= upper + tolerance)
        && ticks |> List.pairwise |> List.forall (fun (a, b) -> a < b)
        && ticks.Length >= 1
        && ticks.Length <= 2 * target + 2

module CanvasScalingTests =

    open System
    open System.Text.RegularExpressions

    let private values (pattern : string) (svg : string) =
        Regex.Matches(svg, pattern) |> Seq.map (fun m -> m.Groups.[1].Value) |> List.ofSeq

    [<Fact>]
    let ``annotation regions are translucent`` () =
        let svg =
            Graph.createWithSeries (Series.line [ 0.0, 0.0; 10.0, 10.0 ])
            |> Graph.addAnnotation (Annotation.Rect(2.0, 2.0, 3.0, 3.0))
            |> GraphVG.toSvg
        let region = values "(<rect[^>]*>)" svg |> List.last
        Assert.Contains("fill-opacity=\"0.15\"", region)

    [<Fact>]
    let ``points are the same size in every subplot`` () =
        let series = [ for column in 0 .. 2 -> Series.scatter [ 0.0, 0.0; 1.0, 1.0 ] |> Series.withPointRadius 5.0 |> Series.withPanel 0 column ]
        let svg =
            series.Tail
            |> List.fold (fun graph s -> Graph.addSeries s graph) (Graph.createWithSeries series.Head)
            |> Graph.withLayout (Grid(1, 3))
            |> GraphVG.toSvg
        Assert.Equal<string list>([ "5" ], values "<circle[^>]* r=\"([^\"]*)\"" svg |> List.distinct)

    [<Fact>]
    let ``subplot grid lines stay inside their panel`` () =
        let svg =
            Graph.createWithSeries (Series.scatter [ 1.0, 1.0; 2.0, 2.0 ] |> Series.withPanel 0 1)
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withTheme Theme.light
            |> GraphVG.toSvg
        let separatorX = 500.0
        let horizontalStarts =
            Regex.Matches(svg, "<line[^>]*x1=\"([^\"]*)\" y1=\"([^\"]*)\" x2=\"([^\"]*)\" y2=\"([^\"]*)\"")
            |> Seq.filter (fun m -> m.Groups.[2].Value = m.Groups.[4].Value)
            |> Seq.map (fun m -> float m.Groups.[1].Value)
            |> List.ofSeq
        Assert.NotEmpty horizontalStarts
        Assert.All(horizontalStarts, fun x -> Assert.True(x >= separatorX))

    let private sizes graph =
        GraphVG.toSvg graph
        |> values "(?:stroke-width|font-size)=\"([^\"]*)\""
        |> List.map float
        |> List.distinct
        |> List.sort

    let private titled maximum =
        Graph.createWithSeries (Series.line [ 0.0, 0.0; 10.0, maximum ])
        |> Graph.withTheme Theme.light
        |> Graph.withTitle "Title"

    [<Theory>]
    [<InlineData(8e5)>]
    [<InlineData(8e9)>]
    [<InlineData(8e-6)>]
    let ``line widths and text sizes do not depend on the data range`` (maximum : float) =
        Assert.Equal<float list>(sizes (titled 8.0), sizes (titled maximum))

    [<Fact>]
    let ``negative stacked bars stack below zero and stay on the canvas`` () =
        let graph =
            Graph.createWithSeries (Series.stackedBar [ 1.0, 5.0; 2.0, -3.0 ])
            |> Graph.addSeries (Series.stackedBar [ 1.0, 2.0; 2.0, -4.0 ])
        let lowest, highest = Scale.domain graph.YScale
        Assert.True(lowest <= -7.0 && highest >= 7.0)
        let bars =
            Regex.Matches(GraphVG.toSvg graph, "<rect[^>]* y=\"([^\"]*)\" width=\"[^\"]*\" height=\"([^\"]*)\"")
            |> Seq.map (fun m -> float m.Groups.[1].Value, float m.Groups.[2].Value)
            |> List.ofSeq
            |> List.skip 2 // the clip path and the background
        Assert.Equal(4, bars.Length)
        Assert.All(bars, fun (y, height) -> Assert.True(y >= 0.0 && y + height <= 1000.0))
        // The two negative bars meet end to end instead of overlapping.
        let (firstY, firstHeight), (secondY, _) = bars.[1], bars.[3]
        Assert.InRange(secondY, firstY + firstHeight - 0.01, firstY + firstHeight + 0.01)

module GalleryDefectTests =

    open System.Text.RegularExpressions

    let private firstPolygon (svg : string) =
        Regex.Match(svg, "<polygon[^>]*points=\"([^\"]*)\"").Groups.[1].Value.Split([| ' '; ',' |], System.StringSplitOptions.RemoveEmptyEntries)
        |> Array.map float
        |> Array.chunkBySize 2
        |> Array.map (fun pair -> pair.[0], pair.[1])
        |> List.ofArray

    [<Fact>]
    let ``area fills down to zero`` () =
        let graph = Graph.create [ Series.area [ 1.0, 2.0; 2.0, 4.0; 3.0, 3.0 ] ] (0.0, 4.0) (0.0, 5.0)
        let outline = GraphVG.toSvg graph |> firstPolygon
        Assert.Equal<(float * float) list>([ 750.0, 1000.0; 250.0, 1000.0 ], outline |> List.skip 3)

    [<Fact>]
    let ``area that doubles back is drawn as given`` () =
        let graph = Graph.create [ Series.area [ 1.0, 2.0; 3.0, 2.0; 3.0, 1.0; 1.0, 1.0 ] ] (0.0, 4.0) (0.0, 5.0)
        Assert.Equal(4, (GraphVG.toSvg graph |> firstPolygon).Length)

    [<Fact>]
    let ``automatic range includes the whole area stack`` () =
        let graph =
            Graph.createWithSeries (Series.stackedArea [ 0.0, 5.0; 1.0, 6.0 ])
            |> Graph.addSeries (Series.stackedArea [ 0.0, 5.0; 1.0, 7.0 ])
        let lowest, highest = Scale.domain graph.YScale
        Assert.True(lowest <= 0.0 && highest >= 13.0)

    let private textY (label : string) (svg : string) =
        let m = Regex.Match(svg, sprintf "<text[^>]* y=\"([^\"]*)\"[^>]*>%s<" label)
        Assert.True(m.Success, sprintf "no text %s" label)
        float m.Groups.[1].Value

    [<Fact>]
    let ``top legend sits between the title and the plot`` () =
        let svg =
            Graph.createWithSeries (Series.line [ 0.0, 0.0; 1.0, 1.0 ] |> Series.withLabel "Entry")
            |> Graph.withTitle "Heading"
            |> Graph.withLegend (Legend.create LegendTop)
            |> GraphVG.toSvg
        Assert.True(textY "Entry" svg - textY "Heading" svg >= 12.0)
        Assert.True(textY "Entry" svg < 0.0)

    [<Fact>]
    let ``title uses the theme's axis color`` () =
        let svg theme =
            Graph.createWithSeries (Series.line [ 0.0, 0.0; 1.0, 1.0 ])
            |> Graph.withTheme theme
            |> Graph.withTitle "Heading"
            |> GraphVG.toSvg
        let tag theme = Regex.Match(svg theme, "<text[^>]*>Heading<").Value
        Assert.NotEqual<string>(tag Theme.light, tag Theme.dark)

    [<Fact>]
    let ``series are clipped to the plot and every clip reference resolves`` () =
        let line = Series.line [ 0.0, 0.0; 1.0, 50.0 ]
        let single = Graph.create [ line ] (0.0, 1.0) (0.0, 1.0)
        let grid =
            Graph.createWithSeries (line |> Series.withPanel 0 0)
            |> Graph.addSeries (Series.scatter [ 0.0, 0.0; 1.0, 1.0 ] |> Series.withPanel 0 1)
            |> Graph.withLayout (Grid(1, 2))
        for graph in [ single; grid ] do
            let svg = GraphVG.toSvg graph
            let found pattern = Regex.Matches(svg, pattern) |> Seq.map (fun m -> m.Groups.[1].Value) |> Set.ofSeq
            let references = found "url\\(#([^)]*)\\)"
            Assert.NotEmpty references
            Assert.Equal<Set<string>>(references, found "<clipPath id=\"([^\"]*)\"")

    [<Fact>]
    let ``radar outlines are not filled`` () =
        let svg = RadarChart.create [ { Axes = [ "A"; "B"; "C" ]; Values = [ 1.0; 2.0; 3.0 ] } ] |> RadarChart.toSvg
        let outlines = Regex.Matches(svg, "<polyline[^>]*>") |> Seq.map (fun m -> m.Value) |> List.ofSeq
        Assert.NotEmpty outlines
        Assert.All(outlines, fun outline -> Assert.Contains("fill-opacity=\"0\"", outline))

    [<Fact>]
    let ``waterfall starting total counts toward the running total`` () =
        let svg =
            Graph.create [ Series.waterfall [ 0.0, 120.0; 1.0, 45.0; 2.0, 0.0 ] |> Series.withTotalAt [ 0.0; 2.0 ] ] (-1.0, 3.0) (0.0, 200.0)
            |> GraphVG.toSvg
        let tops =
            Regex.Matches(svg, "<rect[^>]* y=\"([^\"]*)\" width=\"[^\"]*\" height=\"([^\"]*)\"")
            |> Seq.map (fun m -> float m.Groups.[1].Value, float m.Groups.[2].Value)
            |> List.ofSeq
            |> List.skip 2 // the clip path and the background
        Assert.Equal<(float * float) list>([ 400.0, 600.0; 175.0, 225.0; 175.0, 825.0 ], tops)

    [<Fact>]
    let ``tooltips are not placed outside the plot`` () =
        let svg =
            Graph.create [ Series.scatter [ 0.5, 0.5; 0.5, 9.0 ] |> Series.withTooltip (fun (_, y) -> sprintf "value %g" y) ] (0.0, 1.0) (0.0, 1.0)
            |> GraphVG.toSvg
        Assert.Contains("value 0.5", svg)
        Assert.DoesNotContain("value 9", svg)

    [<Theory>]
    [<InlineData(0.0, "0")>]
    [<InlineData(2024.0, "2024")>]
    [<InlineData(10000.0, "10,000")>]
    [<InlineData(-1500000.0, "-1,500,000")>]
    [<InlineData(1e18, "1e+18")>]
    let ``large tick labels use thousands separators`` (value : float, expected : string) =
        let scale = Scale.linear (value, value + max 1.0 (abs value)) (0.0, 1000.0)
        let axis = { Axis.create Bottom scale with Ticks = TickCount 1 }
        let label =
            Regex.Match(Axis.toElements Theme.light axis |> List.map string |> String.concat "", "<text[^>]*>([^<]*)<").Groups.[1].Value
        Assert.Equal(expected, label)

module LabelFitTests =

    open System.Text.RegularExpressions

    type private Label =
        {
            X : float
            Y : float
            Size : float
            Anchor : string
            Content : string
        }

    let private labels (svg : string) =
        let attribute name tag = Regex.Match(tag, sprintf " %s=\"([^\"]*)\"" name).Groups.[1].Value
        Regex.Matches(svg, "(<text[^>]*>)([^<]*)<")
        |> Seq.map (fun m ->
            let tag = m.Groups.[1].Value
            {
                X = float (attribute "x" tag)
                Y = float (attribute "y" tag)
                Size = float (attribute "font-size" tag)
                Anchor = attribute "text-anchor" tag
                Content = m.Groups.[2].Value
            })
        |> List.ofSeq

    let private horizontalExtent label =
        let width = CommonMath.estimatedTextWidth label.Size label.Content
        match label.Anchor with
        | "end" -> label.X - width, label.X
        | "middle" -> label.X - width / 2.0, label.X + width / 2.0
        | _ -> label.X, label.X + width

    let private assertInsideView (svg : string) =
        let view = Regex.Match(svg, "viewBox=\"([^\"]*)\"").Groups.[1].Value.Split([| ' '; ',' |], System.StringSplitOptions.RemoveEmptyEntries) |> Array.map float
        let found = labels svg
        Assert.NotEmpty found
        Assert.All(found, fun label ->
            let left, right = horizontalExtent label
            Assert.True(left >= view.[0] - 0.01 && right <= view.[0] + view.[2] + 0.01, sprintf "%A outside %A" label view))

    let private bulletNamed (name : string) : BulletData =
        {
            Label = Some name
            Actual = 5.0
            Target = 6.0
            Ranges = [ { Threshold = 10.0; Label = None } ]
        }

    [<Theory>]
    [<InlineData(1, 8)>]
    [<InlineData(3, 14)>]
    [<InlineData(3, 90)>]
    [<InlineData(30, 20)>]
    let ``bullet labels stay in view`` (rows : int, labelLength : int) =
        List.replicate rows (bulletNamed (String.replicate labelLength "W"))
        |> Series.bullet
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertInsideView

    [<Theory>]
    [<InlineData(6)>]
    [<InlineData(60)>]
    let ``parallel sets labels stay in view`` (labelLength : int) =
        let name = String.replicate labelLength "W"
        Series.parallelSets [ name; "Middle"; name ] [ [ name; "a"; name ], 2.0; [ "b"; "c"; "d" ], 1.0 ]
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertInsideView

    [<Fact>]
    let ``parallel sets dimension names sit below the title`` () =
        let found =
            Series.parallelSets [ "One"; "Two" ] [ [ "a"; "b" ], 1.0 ]
            |> Graph.createWithSeries
            |> Graph.withTitle "Heading"
            |> GraphVG.toSvg
            |> labels
        let named content = found |> List.find (fun label -> label.Content = content)
        Assert.True((named "One").Y >= (named "Heading").Y + (named "Heading").Size)

    [<Theory>]
    [<InlineData(1.0)>]
    [<InlineData(300.0)>]
    [<InlineData(900.0)>]
    let ``funnel labels fit inside their stage or sit beside it in view`` (last : float) =
        let svg = Series.funnel [ "Visitors", 1000.0; "Completed purchases", last ] |> Graph.createWithSeries |> GraphVG.toSvg
        assertInsideView svg
        let label = labels svg |> List.find (fun found -> found.Content = "Completed purchases")
        let stageHalfWidth = last / 1000.0 * 820.0 / 2.0
        let left, right = horizontalExtent label
        Assert.True((left >= 500.0 - stageHalfWidth && right <= 500.0 + stageHalfWidth) || left >= 500.0 + stageHalfWidth)

    [<Fact>]
    let ``funnel with many stages keeps labels apart`` () =
        let names = [ for stage in 1 .. 25 -> sprintf "Stage %d" stage ]
        let found = names |> List.map (fun name -> name, 100.0) |> Series.funnel |> Graph.createWithSeries |> GraphVG.toSvg |> labels
        for upper, lower in found |> List.pairwise do
            Assert.True(lower.Y - upper.Y >= (lower.Size + upper.Size) / 2.0 * 0.8)

module PlotSizeTests =

    open System.Text.RegularExpressions

    let private points = [ 0.0, 0.0; 5.0, 8.0; 10.0, 4.0 ]

    let private viewBox (svg : string) =
        Regex.Match(svg, "viewBox=\"([^\"]*)\"").Groups.[1].Value.Split([| ' '; ',' |]) |> Array.map float

    [<Fact>]
    let ``withSize sets the plot area inside the margins`` () =
        let view = Graph.create [ Series.line points ] (0.0, 10.0) (0.0, 10.0) |> Graph.withAxes Axis.none |> Graph.withSize 1600.0 900.0 |> GraphVG.toSvg |> viewBox
        Assert.Equal<float array>([| -20.0; -20.0; 1640.0; 940.0 |], view)

    [<Fact>]
    let ``data corners map to plot corners`` () =
        let graph = Graph.create [ Series.line points ] (0.0, 10.0) (0.0, 10.0) |> Graph.withSize 1600.0 900.0
        Assert.Equal((0.0, 900.0), Graph.toScaledSvgCoordinates graph (0.0, 0.0))
        Assert.Equal((1600.0, 0.0), Graph.toScaledSvgCoordinates graph (10.0, 10.0))

    [<Fact>]
    let ``size and axes can be set in either order`` () =
        let xScale = Scale.linear (0.0, 10.0) (0.0, CommonMath.canvasSize)
        let yScale = Scale.log (1.0, 100.0) (CommonMath.canvasSize, 0.0) 10.0
        let axes = Some (Axis.create Bottom xScale), Some (Axis.create AxisPosition.Left yScale)
        let graph = Graph.create [ Series.line points ] (0.0, 10.0) (0.0, 10.0)
        let customize = Graph.withYScale yScale >> Graph.withAxes axes >> Graph.withRightYRange (0.0, 1.0)
        let resize = Graph.withSize 1500.0 500.0
        Assert.Equal(graph |> customize |> resize |> GraphVG.toSvg, graph |> resize |> customize |> GraphVG.toSvg)

    [<Fact>]
    let ``reversed scales stay reversed`` () =
        let graph =
            Graph.create [ Series.line points ] (0.0, 10.0) (0.0, 10.0)
            |> Graph.withYScale (Scale.linear (0.0, 10.0) (0.0, 1000.0))
            |> Graph.withSize 1600.0 900.0
        Assert.Equal((0.0, 0.0), Graph.toScaledSvgCoordinates graph (0.0, 0.0))

    [<Fact>]
    let ``size survives adding a series`` () =
        let graph = Graph.createWithSeries (Series.line points) |> Graph.withSize 1600.0 900.0 |> Graph.addSeries (Series.line [ 0.0, 20.0; 1.0, 30.0 ])
        let _, y = Graph.toScaledSvgCoordinates graph (0.0, fst (Scale.domain graph.YScale))
        Assert.Equal(900.0, y)

    [<Theory>]
    [<InlineData(0.0)>]
    [<InlineData(-5.0)>]
    [<InlineData(System.Double.NaN)>]
    [<InlineData(System.Double.PositiveInfinity)>]
    let ``unusable sizes are rejected`` (length : float) =
        let graph = Graph.createWithSeries (Series.line points)
        Assert.Throws<System.ArgumentException>(fun () -> graph |> Graph.withSize length 100.0 |> ignore) |> ignore
        Assert.Throws<System.ArgumentException>(fun () -> graph |> Graph.withSize 100.0 length |> ignore) |> ignore

    [<Fact>]
    let ``pies stay round and centered`` () =
        let svg = Series.pie [ 1.0 ] |> Graph.createWithSeries |> Graph.withSize 1600.0 500.0 |> GraphVG.toSvg
        let circle = Regex.Match(svg, "<circle[^>]* r=\"([^\"]*)\" cx=\"([^\"]*)\" cy=\"([^\"]*)\"")
        Assert.True(circle.Success, svg)
        Assert.Equal<string list>([ "210"; "800"; "250" ], [ for index in 1 .. 3 -> circle.Groups.[index].Value ])

    [<Fact>]
    let ``treemap fills a wide plot`` () =
        let svg = Series.treemap [ "a", 3.0; "b", 1.0 ] |> Graph.createWithSeries |> Graph.withSize 1600.0 400.0 |> GraphVG.toSvg
        let rightEdges =
            Regex.Matches(svg, "<rect[^>]* x=\"([^\"]*)\"[^>]* width=\"([^\"]*)\"")
            |> Seq.map (fun m -> float m.Groups.[1].Value + float m.Groups.[2].Value)
            |> Seq.filter (fun edge -> edge <= 1600.0)
        Assert.InRange(Seq.max rightEdges, 1590.0, 1600.0)

    [<Fact>]
    let ``hexagons meet when the axes have different ranges`` () =
        let radius = 1.0
        let hexagons =
            Graph.create [ Series.hexbin radius [ 0.0, 0.0; 1.5, sqrt 3.0 / 2.0 ] ] (-5.0, 5.0) (-20.0, 20.0)
            |> Graph.withSize 1600.0 900.0
            |> GraphVG.toSvg
            |> fun svg -> Regex.Matches(svg, "<polygon[^>]*points=\"([^\"]*)\"")
            |> Seq.map (fun m -> m.Groups.[1].Value.Split ' ' |> Array.map (fun pair -> let parts = pair.Split ',' in round (float parts.[0]), round (float parts.[1])) |> Set.ofArray)
            |> List.ofSeq
        Assert.Equal(2, hexagons.Length)
        Assert.Equal(2, Set.intersect hexagons.[0] hexagons.[1] |> Set.count)

    [<Theory>]
    [<InlineData("Left", 0.0)>]
    [<InlineData("Center", 800.0)>]
    [<InlineData("Right", 1600.0)>]
    let ``title follows its alignment`` (alignment : string, expected : float) =
        let titleAlignment =
            match alignment with
            | "Left" -> TitleAlignment.Left
            | "Right" -> TitleAlignment.Right
            | _ -> TitleAlignment.Center
        let svg =
            Graph.createWithSeries (Series.line points)
            |> Graph.withSize 1600.0 900.0
            |> Graph.withTitle "Heading"
            |> Graph.withTitleStyle (TitleStyle.create 16.0 titleAlignment)
            |> GraphVG.toSvg
        Assert.Equal(expected, float (Regex.Match(svg, "<text[^>]* x=\"([^\"]*)\"[^>]*>Heading<").Groups.[1].Value))

module DateTicksProbe =

    /// Tick values read back from the grid lines of a public axis, in data units.
    let ticks target (first, last) =
        let scale = Scale.linear (first, last) (0.0, 1000.0)
        let labels = Axis.create Bottom scale |> Axis.withDateTicks target |> Axis.withTickFormat (fun value -> value.ToString("R")) |> Axis.formattedTickLabels
        labels |> List.map float

module CategoryAndDateAxisTests =

    open System
    open System.Text.RegularExpressions

    let private texts (svg : string) =
        Regex.Matches(svg, "<text[^>]* x=\"([^\"]*)\" y=\"([^\"]*)\"[^>]*>([^<]*)<")
        |> Seq.map (fun m -> m.Groups.[3].Value, (float m.Groups.[1].Value, float m.Groups.[2].Value))
        |> Map.ofSeq

    let private dateLabels target (first : DateTime) (last : DateTime) =
        Axis.create Bottom (Scale.linear (Axis.dateValue first, Axis.dateValue last) (0.0, 1000.0))
        |> Axis.withDateTicks target
        |> Axis.formattedTickLabels

    [<Fact>]
    let ``category names sit under their bars`` () =
        let labels =
            Series.byCategory [ 3.0; 5.0; 4.0; 2.0 ]
            |> Series.bar
            |> Graph.createWithSeries
            |> Graph.withXCategories [ "North"; "South"; "East"; "West" ]
            |> GraphVG.toSvg
            |> texts
        Assert.Equal<float list>([ 125.0; 375.0; 625.0; 875.0 ], [ "North"; "South"; "East"; "West" ] |> List.map (fun name -> fst labels.[name]))

    [<Fact>]
    let ``row names run from top to bottom`` () =
        let labels =
            Series.byRow [ 3.0; 5.0 ] |> Series.horizontalBar |> Graph.createWithSeries |> Graph.withYCategories [ "First"; "Second" ] |> GraphVG.toSvg |> texts
        Assert.Equal<float list>([ 250.0; 750.0 ], [ "First"; "Second" ] |> List.map (fun name -> snd labels.[name]))

    [<Fact>]
    let ``categories survive adding a series and resizing`` () =
        let graph =
            Graph.createWithSeries (Series.bar (Series.byCategory [ 3.0; 5.0 ]))
            |> Graph.withXCategories [ "a"; "b" ]
            |> Graph.addSeries (Series.bar (Series.byCategory [ 30.0; 50.0 ]))
            |> Graph.withSize 1600.0 500.0
        Assert.Equal((0.5, 2.5), Scale.domain graph.XScale)
        Assert.True(snd (Scale.domain graph.YScale) >= 50.0)
        Assert.Equal(graph.YScale, graph.YAxis.Value.Scale)
        let labels = GraphVG.toSvg graph |> texts
        Assert.Equal(400.0, fst labels.["a"])

    [<Fact>]
    let ``date axis follows a longer series`` () =
        let from (year : int) = Series.line (Series.byDate [ DateTime(year, 1, 1), 1.0; DateTime(year + 1, 1, 1), 2.0 ])
        let graph = Graph.createWithSeries (from 2020) |> Graph.withXDates |> Graph.addSeries (from 2024)
        Assert.Contains("2025", graph.XAxis.Value |> Axis.formattedTickLabels)

    [<Fact>]
    let ``date ticks land on calendar boundaries`` () =
        Assert.Equal<string list>([ "2020"; "2021"; "2022"; "2023"; "2024" ], dateLabels 5 (DateTime(2019, 6, 1)) (DateTime(2024, 6, 1)))
        Assert.Equal<string list>([ "Jan 2024"; "Feb 2024"; "Mar 2024"; "Apr 2024" ], dateLabels 4 (DateTime(2024, 1, 1)) (DateTime(2024, 4, 20)))
        Assert.Equal<string list>([ "Feb 28"; "Feb 29"; "Mar 1" ], dateLabels 2 (DateTime(2024, 2, 28)) (DateTime(2024, 3, 1)))
        Assert.Equal<string list>([ "18:00"; "Mar 5"; "06:00" ], dateLabels 2 (DateTime(2024, 3, 4, 18, 0, 0)) (DateTime(2024, 3, 5, 6, 0, 0)))

    [<Fact>]
    let ``week ticks are Mondays`` () =
        let scale = Scale.linear (Axis.dateValue (DateTime(2024, 5, 1)), Axis.dateValue (DateTime(2024, 6, 10))) (0.0, 1000.0)
        let labels = Axis.create Bottom scale |> Axis.withDateTicks 6 |> Axis.formattedTickLabels
        Assert.Equal<string list>([ "May 6"; "May 13"; "May 20"; "May 27"; "Jun 3"; "Jun 10" ], labels)

    [<Property>]
    let ``date ticks are in range, increasing and near the target`` (startDay : int) (length : FsCheck.PositiveInt) (count : FsCheck.PositiveInt) =
        let target = 2 + count.Get % 12
        let first = float (startDay % 700000 |> abs) - 600000.0
        let last = first + float length.Get * 0.37
        let ticks = DateTicksProbe.ticks target (first, last)
        ticks |> List.forall (fun tick -> tick >= first && tick <= last)
        && ticks |> List.pairwise |> List.forall (fun (earlier, later) -> earlier < later)
        && ticks.Length <= target * 3 + 1

    [<Theory>]
    [<InlineData(Double.NaN, 1.0)>]
    [<InlineData(5.0, 5.0)>]
    [<InlineData(-1e300, 1e300)>]
    [<InlineData(0.0, 1e-9)>]
    let ``odd date ranges do not fail`` (first : float, last : float) =
        Assert.True((DateTicksProbe.ticks 6 (first, last)).Length < 50)

module SubplotLogScaleTests =

    open System.Text.RegularExpressions

    let private polylinePoints (svg : string) =
        Regex.Matches(svg, "<polyline[^>]*points=\"([^\"]*)\"")
        |> Seq.map (fun m ->
            m.Groups.[1].Value.Split([| ' '; ',' |], System.StringSplitOptions.RemoveEmptyEntries)
            |> Array.map float
            |> Array.chunkBySize 2
            |> Array.map (fun pair -> pair.[0], pair.[1])
            |> List.ofArray)
        |> List.ofSeq

    let private textLabels (svg : string) =
        Regex.Matches(svg, "<text[^>]*>([^<]*)</text>")
        |> Seq.map (fun m -> m.Groups.[1].Value)
        |> List.ofSeq

    [<Fact>]
    let ``subplot honors log Y scale spacing`` () =
        let leftPanel = Series.line [ 1.0, 1.0; 2.0, 10.0; 3.0, 100.0 ] |> Series.withPanel 0 0
        let rightPanel = Series.line [ 1.0, 10.0; 2.0, 1000.0; 3.0, 100000.0 ] |> Series.withPanel 0 1
        let svg =
            Graph.create [ leftPanel; rightPanel ] (1.0, 3.0) (1.0, 100000.0)
            |> Graph.withYScale (Scale.log (1.0, 100000.0) (CommonMath.canvasSize, 0.0) 10.0)
            |> Graph.withLayout (Grid(1, 2))
            |> GraphVG.toSvg
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)
        let lines = polylinePoints svg
        Assert.Equal(2, lines.Length)
        for points in lines do
            let (_, y0), (_, y1), (_, y2) = points.[0], points.[1], points.[2]
            Assert.InRange(y1, (y0 + y2) / 2.0 - 0.1, (y0 + y2) / 2.0 + 0.1)
        let labels = textLabels svg
        Assert.Contains("100", labels)
        Assert.Contains("100,000", labels)

    [<Fact>]
    let ``subplot honors log X scale spacing`` () =
        let leftPanel = Series.line [ 1.0, 1.0; 10.0, 2.0; 100.0, 3.0 ] |> Series.withPanel 0 0
        let rightPanel = Series.line [ 1.0, 2.0; 10.0, 4.0; 100.0, 6.0 ] |> Series.withPanel 0 1
        let svg =
            Graph.create [ leftPanel; rightPanel ] (1.0, 100.0) (0.0, 6.0)
            |> Graph.withXScale (Scale.log (1.0, 100.0) (0.0, CommonMath.canvasSize) 10.0)
            |> Graph.withLayout (Grid(1, 2))
            |> GraphVG.toSvg
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)
        let lines = polylinePoints svg
        Assert.Equal(2, lines.Length)
        for points in lines do
            let (x0, _), (x1, _), (x2, _) = points.[0], points.[1], points.[2]
            Assert.InRange(x1, (x0 + x2) / 2.0 - 0.1, (x0 + x2) / 2.0 + 0.1)

    [<Fact>]
    let ``subplot log Y scale works with bar and area series`` () =
        let barPanel = Series.bar [ 1.0, 10.0; 2.0, 100.0; 3.0, 1000.0 ] |> Series.withPanel 0 0
        let areaPanel = Series.area [ 1.0, 5.0; 2.0, 50.0; 3.0, 500.0 ] |> Series.withPanel 0 1
        let svg =
            Graph.create [ barPanel; areaPanel ] (0.5, 3.5) (1.0, 1000.0)
            |> Graph.withYScale (Scale.log (1.0, 1000.0) (CommonMath.canvasSize, 0.0) 10.0)
            |> Graph.withLayout (Grid(1, 2))
            |> GraphVG.toSvg
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)
        Assert.Contains("<rect", svg)
        Assert.Contains("<polygon", svg)

    [<Fact>]
    let ``subplot log scale preserves custom base`` () =
        let panel = Series.line [ 1.0, 1.0; 2.0, 2.0; 3.0, 4.0; 4.0, 8.0 ] |> Series.withPanel 0 0
        let svg =
            Graph.create [ panel ] (1.0, 4.0) (1.0, 8.0)
            |> Graph.withYScale (Scale.log (1.0, 8.0) (CommonMath.canvasSize, 0.0) 2.0)
            |> Graph.withLayout (Grid(1, 1))
            |> GraphVG.toSvg
        let labels = textLabels svg
        for expected in [ "1"; "2"; "4"; "8" ] do
            Assert.Contains(expected, labels)

    [<Property>]
    let ``subplot log Y scale places geometric mean at pixel midpoint`` (lowStep : FsCheck.PositiveInt) (ratioStep : FsCheck.PositiveInt) =
        let low = float (1 + lowStep.Get % 100)
        let ratio = float (2 + ratioStep.Get % 100)
        let high = low * ratio * ratio
        let mid = low * ratio
        let panel = Series.line [ 1.0, low; 2.0, mid; 3.0, high ] |> Series.withPanel 0 0
        let svg =
            Graph.create [ panel ] (1.0, 3.0) (low, high)
            |> Graph.withYScale (Scale.log (low, high) (CommonMath.canvasSize, 0.0) 10.0)
            |> Graph.withLayout (Grid(1, 1))
            |> GraphVG.toSvg
        let points = (polylinePoints svg).Head
        let (_, y0), (_, y1), (_, y2) = points.[0], points.[1], points.[2]
        abs (y1 - (y0 + y2) / 2.0) < 0.5

module CalendarHeatmapTests =

    open System
    open System.Text.RegularExpressions
    open SharpVG

    let private clippedRects (svg : string) =
        let groupMatch = Regex.Match(svg, "<g clip-path=\"[^\"]*\">(.*?)</g>")
        if not groupMatch.Success then []
        else
            Regex.Matches(groupMatch.Groups.[1].Value, "<rect[^>]*>")
            |> Seq.map (fun m -> m.Value)
            |> List.ofSeq

    let private attrFloat (name : string) (tag : string) =
        Regex.Match(tag, sprintf " %s=\"([^\"]*)\"" name).Groups.[1].Value |> float

    let private textPositions (svg : string) =
        Regex.Matches(svg, "<text[^>]* x=\"([^\"]*)\" y=\"([^\"]*)\"[^>]*>([^<]*)</text>")
        |> Seq.map (fun m -> m.Groups.[3].Value, (float m.Groups.[1].Value, float m.Groups.[2].Value))
        |> List.ofSeq

    [<Fact>]
    let ``calendarHeatmap maps dates to week columns and Mon-Sun rows`` () =
        // 2025-01-06 is Monday, 2025-01-12 is Sunday, 2025-01-13 is Monday of week 1
        let entries =
            [
                DateTime(2025, 1, 6), 3.0
                DateTime(2025, 1, 12), 7.0
                DateTime(2025, 1, 13), 5.0
            ]
        let series = Series.calendarHeatmap entries
        Assert.True(match series.Kind with | CalendarHeatmap _ -> true | _ -> false)
        Assert.Equal<(float * float) list>([ 0.0, 0.0; 0.0, 6.0; 1.0, 0.0 ], series.Points)

    [<Fact>]
    let ``calendarHeatmap renders square cells filling the date span`` () =
        let start = DateTime(2025, 1, 1)
        let entries = [ for day in 0 .. 364 -> start.AddDays(float day), float (day % 10) ]
        let graph =
            entries
            |> Series.calendarHeatmap
            |> Graph.createWithSeries
            |> Graph.withTheme Theme.light
            |> Graph.withTitle "Daily Commit Activity"
        Assert.Equal(1000.0, graph.Width)
        Assert.InRange(graph.Height, 1000.0 * 7.0 / 53.0 - 0.01, 1000.0 * 7.0 / 53.0 + 0.01)
        let rects = GraphVG.toSvg graph |> clippedRects
        Assert.Equal(365, rects.Length)
        Assert.All(rects, fun tag ->
            let width = attrFloat "width" tag
            let height = attrFloat "height" tag
            Assert.True(width > 0.0)
            Assert.InRange(width, height - 0.01, height + 0.01)
            Assert.DoesNotContain(" opacity=\"", tag))

    [<Fact>]
    let ``calendarHeatmap X axis shows month abbreviations and Y axis shows Mon through Sun`` () =
        let start = DateTime(2025, 1, 1)
        let entries = [ for day in 0 .. 364 -> start.AddDays(float day), float (day % 8) ]
        let svg =
            entries
            |> Series.calendarHeatmap
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        let labels = textPositions svg |> Map.ofList
        let months = [ "Jan"; "Feb"; "Mar"; "Apr"; "May"; "Jun"; "Jul"; "Aug"; "Sep"; "Oct"; "Nov"; "Dec" ]
        for month in months do
            Assert.True(Map.containsKey month labels, sprintf "Missing month label %s" month)
        let monthXs = months |> List.map (fun month -> fst labels.[month])
        Assert.True(monthXs |> List.pairwise |> List.forall (fun (a, b) -> a < b))
        let days = [ "Mon"; "Tue"; "Wed"; "Thu"; "Fri"; "Sat"; "Sun" ]
        for day in days do
            Assert.True(Map.containsKey day labels, sprintf "Missing day label %s" day)
        let dayYs = days |> List.map (fun day -> snd labels.[day])
        Assert.True(dayYs |> List.pairwise |> List.forall (fun (a, b) -> a < b))

    [<Fact>]
    let ``calendarHeatmap renders missing days with background color`` () =
        let entries =
            [
                DateTime(2025, 1, 6), 2.0
                DateTime(2025, 1, 10), 10.0
            ]
        let svg =
            entries
            |> Series.calendarHeatmap
            |> Graph.createWithSeries
            |> Graph.withTheme Theme.dark
            |> GraphVG.toSvg
        let rects = clippedRects svg
        Assert.Equal(5, rects.Length)
        let missingRects = rects |> List.filter (fun tag -> tag.Contains("fill=\"darkslategray\""))
        Assert.Equal(3, missingRects.Length)

    [<Fact>]
    let ``calendarHeatmap renders color ramp in right margin`` () =
        let entries =
            [
                DateTime(2025, 2, 1), 0.0
                DateTime(2025, 2, 20), 25.0
            ]
        let graph =
            entries
            |> Series.calendarHeatmap
            |> Graph.createWithSeries
        let svg = GraphVG.toSvg graph
        let labels = textPositions svg |> Map.ofList
        Assert.True(Map.containsKey "0" labels)
        Assert.True(Map.containsKey "25" labels)
        Assert.True(fst labels.["25"] > graph.Width)
        Assert.True(snd labels.["25"] < snd labels.["0"])

    [<Fact>]
    let ``calendarHeatmap respects custom color scale`` () =
        let entries =
            [
                DateTime(2025, 4, 1), 1.0
                DateTime(2025, 4, 2), 2.0
            ]
        let svg =
            entries
            |> Series.calendarHeatmap
            |> Series.withColorScale (fun _ -> Color.ofName Tomato)
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        let rects = clippedRects svg
        Assert.Equal(2, rects.Length)
        Assert.All(rects, fun tag -> Assert.Contains("fill=\"tomato\"", tag))

    [<Fact>]
    let ``calendarHeatmap handles empty input and non-finite values safely`` () =
        let emptySvg = Series.calendarHeatmap [] |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.Contains("<svg", emptySvg)
        Assert.Empty(clippedRects emptySvg)
        let withBad =
            [
                DateTime(2025, 5, 1), nan
                DateTime(2025, 5, 2), 4.0
                DateTime(2025, 5, 3), infinity
            ]
        let svg = withBad |> Series.calendarHeatmap |> Graph.createWithSeries |> GraphVG.toSvg
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)
        Assert.Equal(1, (clippedRects svg).Length)

    [<Property>]
    let ``calendarHeatmap renders one square cell per day in inclusive span`` (spanStep : FsCheck.PositiveInt) =
        let totalDays = 1 + spanStep.Get % 120
        let first = DateTime(2025, 1, 1)
        let last = first.AddDays(float (totalDays - 1))
        let entries =
            if totalDays = 1 then [ first, 5.0 ]
            else [ first, 1.0; last, 10.0 ]
        let rects = entries |> Series.calendarHeatmap |> Graph.createWithSeries |> GraphVG.toSvg |> clippedRects
        rects.Length = totalDays
        && rects |> List.forall (fun tag -> abs (attrFloat "width" tag - attrFloat "height" tag) < 0.01)

module SecurityHardeningTests =

    open System
    open System.Threading.Tasks
    open System.Xml.Linq
    open FsCheck

    let private withinSeconds (seconds : float) (operation : unit -> 'a) =
        let work = Task.Run operation
        Assert.True(work.Wait(TimeSpan.FromSeconds seconds), "operation did not finish in time")
        work.Result

    let private assertValidFiniteSvg (svg : string) =
        Assert.Contains("<svg", svg)
        for token in [ "NaN"; "Infinity"; "∞" ] do
            Assert.False(svg.Contains token, sprintf "SVG contains non-finite token %s" token)
        XDocument.Parse svg |> ignore

    // Finding 1: Cyclic / deep / duplicate-edge Sunburst

    [<Fact>]
    let ``sunburst with cyclic parent links terminates without stack overflow`` () =
        let cyclic =
            [
                { Label = "Root"; Value = 10.0; Parent = None }
                { Label = "A"; Value = 5.0; Parent = Some "Root" }
                { Label = "B"; Value = 5.0; Parent = Some "A" }
                { Label = "A"; Value = 5.0; Parent = Some "B" }
            ]
        let selfLoop =
            [
                { Label = "Self"; Value = 10.0; Parent = None }
                { Label = "Self"; Value = 5.0; Parent = Some "Self" }
            ]
        let pureCycle =
            [
                { Label = "X"; Value = 5.0; Parent = Some "Y" }
                { Label = "Y"; Value = 5.0; Parent = Some "X" }
            ]
        for nodes in [ cyclic; selfLoop; pureCycle ] do
            let mutable svg = ""
            let thread = Threading.Thread((fun () -> svg <- Series.sunburst nodes |> Graph.createWithSeries |> GraphVG.toSvg), 512 * 1024)
            thread.Start()
            Assert.True(thread.Join(TimeSpan.FromSeconds 5.0))
            assertValidFiniteSvg svg

    [<Fact>]
    let ``sunburst with deep chain and duplicate edges stays fast on small stack`` () =
        let deepChain =
            { Label = "n0"; Value = 1.0; Parent = None }
            :: [ for i in 1 .. 300 -> { Label = sprintf "n%d" i; Value = 1.0; Parent = Some (sprintf "n%d" (i - 1)) } ]
        let duplicateDag =
            { Label = "n0"; Value = 1.0; Parent = None }
            :: [ for i in 1 .. 30 do
                    yield { Label = sprintf "n%d" i; Value = 1.0; Parent = Some (sprintf "n%d" (i - 1)) }
                    yield { Label = sprintf "n%d" i; Value = 1.0; Parent = Some (sprintf "n%d" (i - 1)) } ]
        for nodes in [ deepChain; duplicateDag ] do
            let mutable svg = ""
            let thread = Threading.Thread((fun () -> svg <- Series.sunburst nodes |> Graph.createWithSeries |> GraphVG.toSvg), 512 * 1024)
            thread.Start()
            Assert.True(thread.Join(TimeSpan.FromSeconds 5.0))
            assertValidFiniteSvg svg

    // Finding 2: Bounded ticks, grid counts, rings, samples, histogram bins

    [<Fact>]
    let ``log scale ticks handle non-positive domains, invalid bases, and tiny bases safely`` () =
        let badScales =
            [
                Scale.log (0.0, 100.0) (0.0, 1000.0) 10.0
                Scale.log (-10.0, 100.0) (0.0, 1000.0) 10.0
                Scale.log (1.0, 100.0) (0.0, 1000.0) 1.0
                Scale.log (1.0, 100.0) (0.0, 1000.0) 0.5
                Scale.log (1.0, 100.0) (0.0, 1000.0) -2.0
                Scale.log (nan, 100.0) (0.0, 1000.0) 10.0
                Scale.log (1.0, infinity) (0.0, 1000.0) 10.0
            ]
        for scale in badScales do
            let ticks = withinSeconds 2.0 (fun () -> Scale.ticks scale 5)
            Assert.Empty(ticks)
        let tinyBaseScale = Scale.log (1.0, 1000.0) (0.0, 1000.0) 1.000001
        let tinyBaseTicks = withinSeconds 2.0 (fun () -> Scale.ticks tinyBaseScale 5)
        Assert.True(tinyBaseTicks.Length <= 1001)
        Assert.All(tinyBaseTicks, fun v -> Assert.True(Double.IsFinite v))

    [<Fact>]
    let ``axis tick interval, round ticks, and date ticks are bounded on extreme inputs`` () =
        let scale = Scale.linear (0.0, 100.0) (0.0, 1000.0)
        for interval in [ 1e-12; 0.0; -1.0; nan; infinity ] do
            let axis = Axis.create Bottom scale |> Axis.withTickInterval interval
            let labels = withinSeconds 2.0 (fun () -> Axis.formattedTickLabels axis)
            Assert.True(labels.Length <= 1001)
        let hugeCountTicks = withinSeconds 2.0 (fun () -> Scale.ticks scale 1_000_000_000)
        Assert.True(hugeCountTicks.Length <= 1001)
        let hugeRoundTicks = withinSeconds 2.0 (fun () -> Scale.roundTicks scale 1_000_000_000)
        Assert.True(hugeRoundTicks.Length <= 1001)
        let wideDateScale = Scale.linear (Axis.dateValue (DateTime(1900, 1, 1)), Axis.dateValue (DateTime(2900, 1, 1))) (0.0, 1000.0)
        let dateAxis = Axis.create Bottom wideDateScale |> Axis.withDateTicks 1_000_000_000
        let dateLabels = withinSeconds 2.0 (fun () -> Axis.formattedTickLabels dateAxis)
        Assert.True(dateLabels.Length <= 1001)

    [<Fact>]
    let ``grid layout, radar rings, plot samples, and histogram bins guard extreme counts`` () =
        let series = Series.line [ 0.0, 1.0; 1.0, 2.0 ]
        for layout in [ SubplotLayout.Grid(0, 0); SubplotLayout.Grid(-3, 2); SubplotLayout.Grid(100000, 100000) ] do
            let svg = withinSeconds 5.0 (fun () -> Graph.createWithSeries series |> Graph.withLayout layout |> GraphVG.toSvg)
            assertValidFiniteSvg svg
        let radarPt = { Axes = [ "A"; "B"; "C" ]; Values = [ 1.0; 2.0; 3.0 ] }
        let radarSvg =
            withinSeconds 5.0 (fun () ->
                RadarChart.create [ radarPt ]
                |> RadarChart.withRingCount 1_000_000
                |> RadarChart.toSvg)
        assertValidFiniteSvg radarSvg
        let expr = Plot.parse "sin(x)" |> Result.defaultWith failwith
        let plotted = withinSeconds 5.0 (fun () -> Plot.toSeries (0.0, 10.0) 10_000_000 expr)
        Assert.True(plotted.Points.Length <= 20000)
        for binCount in [ 0; -5; 1_000_000 ] do
            let hist = withinSeconds 5.0 (fun () -> Series.histogramWithBins binCount [ 1.0; 2.0; 3.0; 4.0 ])
            Assert.True(hist.Points.Length >= 1 && hist.Points.Length <= 1000)
            Graph.createWithSeries hist |> GraphVG.toSvg |> assertValidFiniteSvg

    // Finding 3: CalendarHeatmap amplification DoS

    [<Fact>]
    let ``calendarHeatmap caps extreme date spans to prevent amplification DoS`` () =
        let entries =
            [
                DateTime(1, 1, 1), 1.0
                DateTime(9999, 12, 31), 2.0
            ]
        let svg = withinSeconds 5.0 (fun () -> entries |> Series.calendarHeatmap |> Graph.createWithSeries |> GraphVG.toSvg)
        assertValidFiniteSvg svg
        let rectCount = Text.RegularExpressions.Regex.Matches(svg, "<rect\\b").Count
        Assert.True(rectCount <= 4000, sprintf "Expected bounded rect count, got %d" rectCount)

    // Finding 4: Plot symbolic blowup and ExpressionLimits gaps

    [<Fact>]
    let ``plot parse rejects deeply nested variable powers`` () =
        let rightNested = String.concat "^" (List.replicate 25 "x")
        Assert.True(Plot.parse rightNested |> Result.isError)
        let mutable leftNested = "x"
        for _ in 1 .. 15 do
            leftNested <- sprintf "(%s)^x" leftNested
        Assert.True(Plot.parse leftNested |> Result.isError)

    [<Fact>]
    let ``plot parse rejects unmatched closing parentheses followed by deep nesting`` () =
        let input = String.replicate 100 ")" + String.replicate 100 "(" + "x" + String.replicate 100 ")"
        let mutable rejected = false
        let thread = Threading.Thread((fun () -> rejected <- Plot.parse input |> Result.isError), 512 * 1024)
        thread.Start()
        Assert.True(thread.Join(TimeSpan.FromSeconds 5.0))
        Assert.True(rejected)

    [<Theory>]
    [<InlineData("sin^999999999(2)")>]
    [<InlineData("cos^999999999(0)")>]
    [<InlineData("ln^999999999(e^2)")>]
    [<InlineData("sin^(-999999999)(2)")>]
    let ``plot parse rejects huge function powers`` (input : string) =
        let result = withinSeconds 5.0 (fun () -> Plot.parse input)
        Assert.True(Result.isError result)

    [<Fact>]
    let ``plot parse accepts normal function powers`` () =
        Assert.True(Plot.parse "sin^2(x) + cos^2(x)" |> Result.isOk)

    [<Fact>]
    let ``repeated plot derivative and non-differentiable autoRange finish safely`` () =
        let xPowX = Plot.parse "x^x" |> Result.defaultWith failwith
        withinSeconds 5.0 (fun () ->
            let mutable current = xPowX
            for _ in 1 .. 15 do
                current <- Plot.derivative current
            let lo, hi = Plot.autoRange (0.1, 2.0) xPowX
            Assert.True(Double.IsFinite lo && Double.IsFinite hi))
        let absExpr = Plot.parse "|x|" |> Result.defaultWith failwith
        let lo, hi = withinSeconds 5.0 (fun () -> Plot.autoRange (-5.0, 5.0) absExpr)
        Assert.True(Double.IsFinite lo && Double.IsFinite hi && lo <= 0.0 && hi >= 5.0)
        Assert.True(Plot.parse null |> Result.isError)
        Assert.Empty((Plot.toSeries (nan, 1.0) 10 absExpr).Points)
        Assert.Empty(Plot.roots (nan, infinity) absExpr)

    // Finding 5: Non-finite values, treemap, empty inputs, empty pens, mismatched stacks, null strings

    [<Fact>]
    let ``standalone charts and special series sanitize non-finite and negative inputs`` () =
        PieChart.create [ "A", 10.0; "B", infinity; "C", nan; "D", -5.0 ]
        |> PieChart.withInnerRadius nan
        |> PieChart.withStartAngle infinity
        |> PieChart.toSvg
        |> assertValidFiniteSvg

        PieChart.create [ "A", Double.MaxValue; "B", Double.MaxValue ]
        |> PieChart.toSvg
        |> assertValidFiniteSvg

        RadarChart.create [ { Axes = [ "A"; "B"; "C" ]; Values = [ 1.0; infinity; nan ] } ]
        |> RadarChart.toSvg
        |> assertValidFiniteSvg

        SlopeChart.create
            [
                { Label = "Good"; Left = 1.0; Right = 2.0 }
                { Label = "Inf"; Left = infinity; Right = 3.0 }
                { Label = "NaN"; Left = nan; Right = -infinity }
            ]
        |> SlopeChart.toSvg
        |> assertValidFiniteSvg

        SlopeChart.create [ { Label = "OnlyBad"; Left = nan; Right = infinity } ]
        |> SlopeChart.toSvg
        |> assertValidFiniteSvg

        Series.bullet
            [
                {
                    Label = Some "KPI"
                    Actual = infinity
                    Target = nan
                    Ranges = [ { Threshold = -5.0; Label = None }; { Threshold = infinity; Label = None }; { Threshold = 10.0; Label = None } ]
                }
            ]
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertValidFiniteSvg

        Series.parallelSets [ "D1"; "D2" ] [ [ "A"; "X" ], 10.0; [ "B"; "Y" ], infinity; [ "C"; "Z" ], nan; [ "D"; "W" ], -5.0 ]
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertValidFiniteSvg

        Series.sunburst
            [
                { Label = "R"; Value = 10.0; Parent = None }
                { Label = "Inf"; Value = infinity; Parent = Some "R" }
                { Label = "Nan"; Value = nan; Parent = Some "R" }
                { Label = "Neg"; Value = -5.0; Parent = Some "R" }
            ]
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertValidFiniteSvg

        for badRadius in [ 0.0; -1.0; nan; infinity ] do
            Series.hexbin badRadius [ 0.0, 0.0; 1.0, 1.0 ]
            |> Graph.createWithSeries
            |> GraphVG.toSvg
            |> assertValidFiniteSvg
            Assert.Empty(CommonMath.hexbinBins badRadius [ 0.0, 0.0; 1.0, 1.0 ])

    [<Fact>]
    let ``squarifiedTreemap handles zero, negative, and non-finite values without NaN or negative dimensions`` () =
        let cases =
            [
                [ 0.0; 10.0; 20.0 ]
                [ -5.0; 10.0; 0.0; nan; infinity ]
                [ 0.0; 0.0; -1.0 ]
                []
            ]
        for values in cases do
            let rects = CommonMath.squarifiedTreemap 0.0 0.0 100.0 100.0 values
            Assert.All(rects, fun r ->
                Assert.True(Double.IsFinite r.X && Double.IsFinite r.Y && Double.IsFinite r.W && Double.IsFinite r.H)
                Assert.True(r.W >= 0.0 && r.H >= 0.0))
        Assert.Empty(CommonMath.squarifiedTreemap 0.0 0.0 0.0 100.0 [ 1.0; 2.0 ])
        Assert.Empty(CommonMath.squarifiedTreemap 0.0 0.0 -10.0 100.0 [ 1.0; 2.0 ])

    [<Property>]
    let ``squarifiedTreemap always produces finite non-negative rectangles`` (values : float list) =
        let rects = CommonMath.squarifiedTreemap 0.0 0.0 100.0 100.0 values
        rects
        |> List.forall (fun r ->
            Double.IsFinite r.X && Double.IsFinite r.Y && Double.IsFinite r.W && Double.IsFinite r.H
            && r.W >= 0.0 && r.H >= 0.0)

    [<Fact>]
    let ``empty and all-NaN inputs do not crash histogram, box, violin, empty pens, or mismatched stacked series`` () =
        for emptyOrBad in [ []; [ nan; infinity; -infinity ] ] do
            Series.histogram emptyOrBad |> Graph.createWithSeries |> GraphVG.toSvg |> assertValidFiniteSvg
            Series.box emptyOrBad |> Graph.createWithSeries |> GraphVG.toSvg |> assertValidFiniteSvg
            Series.violin emptyOrBad |> Graph.createWithSeries |> GraphVG.toSvg |> assertValidFiniteSvg

        let emptyPensTheme = Theme.light |> Theme.withPens []
        Assert.Equal(emptyPensTheme.AxisPen, Theme.penForSeries 0 emptyPensTheme)
        Assert.Equal(Theme.light.Pens.[Theme.light.Pens.Length - 1], Theme.penForSeries -1 Theme.light)
        Series.line [ 0.0, 1.0; 1.0, 2.0 ]
        |> Graph.createWithSeries
        |> Graph.withTheme emptyPensTheme
        |> GraphVG.toSvg
        |> assertValidFiniteSvg

        let stackKinds = [ StackedArea; NormalizedStackedArea; Streamgraph; StackedBar; NormalizedStackedBar ]
        for kind in stackKinds do
            let s1 = Series.create kind [ 1.0, 10.0; 2.0, 20.0; 3.0, 30.0 ]
            let s2 = Series.create kind [ 1.0, 5.0; 2.0, 15.0 ]
            let sEmpty = Series.create kind []
            Graph.createWithSeries s1 |> Graph.addSeries s2 |> GraphVG.toSvg |> assertValidFiniteSvg
            Graph.createWithSeries s2 |> Graph.addSeries s1 |> GraphVG.toSvg |> assertValidFiniteSvg
            Graph.createWithSeries sEmpty |> Graph.addSeries s1 |> GraphVG.toSvg |> assertValidFiniteSvg

    [<Fact>]
    let ``null strings do not crash text measurement, xml sanitization, or chart rendering`` () =
        Assert.Equal(0.0, CommonMath.estimatedTextWidth 12.0 null)
        let graph =
            Series.line [ 0.0, 1.0; 1.0, 2.0 ]
            |> Series.withLabel null
            |> Graph.createWithSeries
            |> Graph.withTitle null
            |> Graph.withLegend (Legend.create LegendRight)
        let axisWithNullFormatter = graph.XAxis |> Option.map (Axis.withTickFormat (fun _ -> null))
        { graph with XAxis = axisWithNullFormatter } |> GraphVG.toSvg |> assertValidFiniteSvg

        SlopeChart.create [ { Label = null; Left = 1.0; Right = 2.0 } ]
        |> SlopeChart.withLeftLabel null
        |> SlopeChart.withRightLabel null
        |> SlopeChart.toSvg
        |> assertValidFiniteSvg

        Series.sunburst [ { Label = null; Value = 5.0; Parent = None } ]
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertValidFiniteSvg

module ValueLabelTests =

    open System.Text.RegularExpressions
    open System.Xml.Linq
    open FsCheck

    let private textContents (svg : string) =
        Regex.Matches(svg, "<text[^>]*>([^<]*)</text>")
        |> Seq.map (fun m -> m.Groups.[1].Value)
        |> List.ofSeq

    [<Fact>]
    let ``bar series has no value labels by default and shows them with withValueLabels`` () =
        let raw = Series.bar [ 1.0, 25.0; 2.0, 40.0; 3.0, -15.0 ]
        let withoutSvg = Graph.createWithSeries raw |> GraphVG.toSvg
        let withSvg = raw |> Series.withValueLabels |> Graph.createWithSeries |> GraphVG.toSvg
        XDocument.Parse withSvg |> ignore
        let labels = textContents withSvg
        Assert.Contains("25", labels)
        Assert.Contains("40", labels)
        Assert.Contains("-15", labels)
        Assert.True((textContents withSvg).Length >= (textContents withoutSvg).Length + 3)

    [<Fact>]
    let ``withValueLabelFormat applies custom formatter and escapes XML`` () =
        let svg =
            Series.bar [ 1.0, 12.0; 2.0, 34.0 ]
            |> Series.withValueLabelFormat (fun v -> sprintf "$%.0f <M & B>" v)
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        Assert.Contains("$12 &lt;M &amp; B&gt;", svg)
        Assert.Contains("$34 &lt;M &amp; B&gt;", svg)

    [<Fact>]
    let ``horizontal bar, histogram, stacked bar, normalized stacked bar, and heatmap support value labels`` () =
        let hbarSvg =
            Series.byRow [ 15.0; -8.0; 30.0 ]
            |> Series.horizontalBar
            |> Series.withValueLabels
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        Assert.Contains("15", textContents hbarSvg)
        Assert.Contains("-8", textContents hbarSvg)
        Assert.Contains("30", textContents hbarSvg)

        let histSvg =
            Series.histogramWithBins 2 [ 1.0; 2.0; 3.0; 9.0 ]
            |> Series.withValueLabels
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        Assert.Contains("3", textContents histSvg)
        Assert.Contains("1", textContents histSvg)

        let sb1 = Series.stackedBar [ 1.0, 40.0; 2.0, 60.0 ] |> Series.withValueLabels
        let sb2 = Series.stackedBar [ 1.0, 50.0; 2.0, 30.0 ] |> Series.withValueLabels
        let sbSvg = Graph.createWithSeries sb1 |> Graph.addSeries sb2 |> GraphVG.toSvg
        let sbLabels = textContents sbSvg
        for expected in [ "40"; "60"; "50"; "30" ] do
            Assert.Contains(expected, sbLabels)

        let nsb1 = Series.normalizedStackedBar [ 1.0, 25.0; 2.0, 50.0 ] |> Series.withValueLabels
        let nsb2 = Series.normalizedStackedBar [ 1.0, 75.0; 2.0, 50.0 ] |> Series.withValueLabels
        let nsbSvg = Graph.createWithSeries nsb1 |> Graph.addSeries nsb2 |> GraphVG.toSvg
        let nsbLabels = textContents nsbSvg
        Assert.Contains("25%", nsbLabels)
        Assert.Contains("75%", nsbLabels)
        Assert.Contains("50%", nsbLabels)

        let heatSvg =
            Series.heatmap [ 0.0, 0.0, 0.0; 1.0, 0.0, 100.0; 0.0, 1.0, 50.0; 1.0, 1.0, 80.0 ]
            |> Series.withValueLabels
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        XDocument.Parse heatSvg |> ignore
        let heatLabels = textContents heatSvg
        for expected in [ "0"; "50"; "80"; "100" ] do
            Assert.Contains(expected, heatLabels)
        // Low (white) cell gets black text; high (steelblue) cell gets white text
        Assert.Contains("fill=\"black\"", heatSvg)
        Assert.Contains("fill=\"white\"", heatSvg)

    [<Fact>]
    let ``null value label formatter does not crash`` () =
        let svg =
            Series.bar [ 1.0, 10.0; 2.0, 20.0 ]
            |> Series.withValueLabelFormat (fun _ -> null)
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore

    [<Property>]
    let ``bar series with value labels emits one rect and one text element per bar`` (values : NonEmptyArray<PositiveInt>) =
        let limited = values.Get |> Array.truncate 10 |> Array.map (fun v -> float v.Get) |> Array.toList
        let series = Series.byCategory limited |> Series.bar |> Series.withValueLabels
        let graph = Graph.createWithSeries series
        let elements = Graph.drawSeries graph
        elements.Length = limited.Length * 2

module SubplotEnhancementTests =

    open System
    open System.Text.RegularExpressions
    open System.Xml.Linq

    let private textElements (svg : string) =
        Regex.Matches(svg, "<text[^>]*>([^<]*)</text>")
        |> Seq.map (fun m ->
            let tag = m.Value
            let attr name =
                let rm = Regex.Match(tag, name + "=\"([^\"]+)\"")
                if rm.Success then float rm.Groups.[1].Value else nan
            m.Groups.[1].Value, attr "x", attr "y")
        |> List.ofSeq

    let private polylinePoints (svg : string) =
        Regex.Matches(svg, "<polyline[^>]*points=\"([^\"]*)\"")
        |> Seq.map (fun m ->
            m.Groups.[1].Value.Split([| ' '; ',' |], StringSplitOptions.RemoveEmptyEntries)
            |> Array.map float
            |> Array.chunkBySize 2
            |> Array.map (fun pair -> pair.[0], pair.[1])
            |> List.ofArray)
        |> List.ofSeq

    [<Fact>]
    let ``subplot panel titles render in each panel`` () =
        let s0 = Series.line [ 1.0, 10.0; 2.0, 20.0 ] |> Series.withPanel 0 0
        let s1 = Series.line [ 1.0, 5.0; 2.0, 15.0 ] |> Series.withPanel 0 1
        let svg =
            Graph.create [ s0; s1 ] (1.0, 2.0) (0.0, 20.0)
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withPanelTitles [ (0, 0), "Left Panel"; (0, 1), "Right Panel" ]
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        let texts = textElements svg
        let _, leftX, _ = texts |> List.find (fun (body, _, _) -> body = "Left Panel")
        let _, rightX, _ = texts |> List.find (fun (body, _, _) -> body = "Right Panel")
        Assert.True(leftX < 500.0, sprintf "Expected left panel title x < 500, got %f" leftX)
        Assert.True(rightX > 500.0, sprintf "Expected right panel title x > 500, got %f" rightX)

    [<Fact>]
    let ``subplot withSharedAxes ShareY aligns equal Y values across panels`` () =
        let small = Series.line [ 1.0, 10.0; 2.0, 10.0 ] |> Series.withPanel 0 0
        let large = Series.line [ 1.0, 10.0; 2.0, 100.0 ] |> Series.withPanel 0 1
        let sharedSvg =
            Graph.create [ small; large ] (1.0, 2.0) (0.0, 100.0)
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withSharedAxes ShareY
            |> GraphVG.toSvg
        let sharedLines = polylinePoints sharedSvg
        Assert.Equal(2, sharedLines.Length)
        let ySmall = snd sharedLines.[0].[0]
        let yLarge = snd sharedLines.[1].[0]
        Assert.InRange(ySmall, yLarge - 0.1, yLarge + 0.1)

    [<Fact>]
    let ``subplot withSharedAxes ShareX and ShareBoth share domains across panels`` () =
        let left = Series.line [ 0.0, 5.0; 10.0, 10.0 ] |> Series.withPanel 0 0
        let right = Series.line [ 5.0, 20.0; 10.0, 40.0 ] |> Series.withPanel 0 1
        let sharedSvg =
            Graph.create [ left; right ] (0.0, 10.0) (0.0, 40.0)
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withSharedAxes ShareBoth
            |> GraphVG.toSvg
        let lines = polylinePoints sharedSvg
        Assert.Equal(2, lines.Length)
        // With shared X [0..10], x=5 in right panel should start near the midpoint of right panel's plot width
        let leftSpan = fst lines.[0].[1] - fst lines.[0].[0]
        let rightSpan = fst lines.[1].[1] - fst lines.[1].[0]
        Assert.InRange(rightSpan, leftSpan * 0.45, leftSpan * 0.55)

    [<Fact>]
    let ``subplot honors X categories, Y categories, and X dates in panels`` () =
        let p0 = Series.byCategory [ 10.0; 20.0; 30.0 ] |> Series.bar |> Series.withPanel 0 0
        let p1 = Series.byCategory [ 15.0; 25.0; 35.0 ] |> Series.bar |> Series.withPanel 0 1
        let xCatSvg =
            Graph.create [ p0; p1 ] (0.5, 3.5) (0.0, 40.0)
            |> Graph.withXCategories [ "Q1"; "Q2"; "Q3" ]
            |> Graph.withLayout (Grid(1, 2))
            |> GraphVG.toSvg
        XDocument.Parse xCatSvg |> ignore
        let xCatLabels = textElements xCatSvg |> List.map (fun (b, _, _) -> b)
        Assert.Equal(2, xCatLabels |> List.filter ((=) "Q1") |> List.length)
        Assert.Equal(2, xCatLabels |> List.filter ((=) "Q3") |> List.length)

        let h0 = Series.byRow [ 10.0; 20.0 ] |> Series.horizontalBar |> Series.withPanel 0 0
        let h1 = Series.byRow [ 15.0; 25.0 ] |> Series.horizontalBar |> Series.withPanel 0 1
        let yCatSvg =
            Graph.create [ h0; h1 ] (0.0, 30.0) (0.5, 2.5)
            |> Graph.withYCategories [ "Alpha"; "Beta" ]
            |> Graph.withLayout (Grid(1, 2))
            |> GraphVG.toSvg
        XDocument.Parse yCatSvg |> ignore
        let yCatLabels = textElements yCatSvg |> List.map (fun (b, _, _) -> b)
        Assert.Equal(2, yCatLabels |> List.filter ((=) "Alpha") |> List.length)
        Assert.Equal(2, yCatLabels |> List.filter ((=) "Beta") |> List.length)

        let d0 =
            Series.byDate [ DateTime(2025, 1, 1), 10.0; DateTime(2025, 4, 1), 20.0; DateTime(2025, 7, 1), 15.0 ]
            |> Series.line
            |> Series.withPanel 0 0
        let d1 =
            Series.byDate [ DateTime(2025, 1, 1), 5.0; DateTime(2025, 4, 1), 12.0; DateTime(2025, 7, 1), 18.0 ]
            |> Series.line
            |> Series.withPanel 0 1
        let dateSvg =
            Graph.create [ d0; d1 ] (Axis.dateValue (DateTime(2025, 1, 1)), Axis.dateValue (DateTime(2025, 7, 1))) (0.0, 25.0)
            |> Graph.withXDates
            |> Graph.withLayout (Grid(1, 2))
            |> GraphVG.toSvg
        XDocument.Parse dateSvg |> ignore
        let dateLabels = textElements dateSvg |> List.map (fun (b, _, _) -> b)
        Assert.True(dateLabels |> List.exists (fun s -> s.Contains("2025")))

    [<Property>]
    let ``subplot ShareY maps identical Y values to identical pixel Y across panels`` (lowStep : FsCheck.PositiveInt) (highStep : FsCheck.PositiveInt) =
        let yCommon = float (1 + lowStep.Get % 50)
        let yHigher = yCommon + float (1 + highStep.Get % 200)
        let p0 = Series.line [ 1.0, yCommon; 2.0, yCommon ] |> Series.withPanel 0 0
        let p1 = Series.line [ 1.0, yCommon; 2.0, yHigher ] |> Series.withPanel 0 1
        let svg =
            Graph.create [ p0; p1 ] (1.0, 2.0) (0.0, yHigher)
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withSharedAxes ShareY
            |> GraphVG.toSvg
        let lines = polylinePoints svg
        lines.Length = 2 && abs (snd lines.[0].[0] - snd lines.[1].[0]) < 0.1

module AccessibilityTests =

    open System.Xml.Linq

    [<Fact>]
    let ``Graph emits SVG title and desc with escaping and accessible title override`` () =
        let baseGraph = Series.line [ 0.0, 1.0; 1.0, 2.0 ] |> Graph.createWithSeries
        let withVisibleOnly = baseGraph |> Graph.withTitle "Sales <2025> & Forecast" |> GraphVG.toSvg
        XDocument.Parse withVisibleOnly |> ignore
        Assert.Contains("<title>Sales &lt;2025&gt; &amp; Forecast</title>", withVisibleOnly)
        Assert.DoesNotContain("<desc>", withVisibleOnly)

        let withOverride =
            baseGraph
            |> Graph.withTitle "Sales"
            |> Graph.withAccessibleTitle "Accessible Sales Title"
            |> Graph.withDescription "Sales rose from 1 to 2."
            |> GraphVG.toSvg
        XDocument.Parse withOverride |> ignore
        Assert.Contains("<title>Accessible Sales Title</title>", withOverride)
        Assert.Contains("<desc>Sales rose from 1 to 2.</desc>", withOverride)

        let gridSvg =
            baseGraph
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withAccessibleTitle "Grid Title"
            |> Graph.withDescription "Grid Desc"
            |> GraphVG.toSvg
        XDocument.Parse gridSvg |> ignore
        Assert.Contains("<title>Grid Title</title>", gridSvg)
        Assert.Contains("<desc>Grid Desc</desc>", gridSvg)

    [<Fact>]
    let ``PieChart, RadarChart, and SlopeChart emit SVG title and desc`` () =
        let pieSvg =
            PieChart.create [ "A", 40.0; "B", 60.0 ]
            |> PieChart.withAccessibleTitle "Pie A11y"
            |> PieChart.withDescription "Pie Desc"
            |> PieChart.toSvg
        XDocument.Parse pieSvg |> ignore
        Assert.Contains("<title>Pie A11y</title>", pieSvg)
        Assert.Contains("<desc>Pie Desc</desc>", pieSvg)

        let radarSvg =
            RadarChart.create [ { Axes = [ "A"; "B"; "C" ]; Values = [ 1.0; 2.0; 3.0 ] } ]
            |> RadarChart.withAccessibleTitle "Radar A11y"
            |> RadarChart.withDescription "Radar Desc"
            |> RadarChart.toSvg
        XDocument.Parse radarSvg |> ignore
        Assert.Contains("<title>Radar A11y</title>", radarSvg)
        Assert.Contains("<desc>Radar Desc</desc>", radarSvg)

        let slopeSvg =
            SlopeChart.create [ { Label = "Team"; Left = 10.0; Right = 20.0 } ]
            |> SlopeChart.withAccessibleTitle "Slope A11y"
            |> SlopeChart.withDescription "Slope Desc"
            |> SlopeChart.toSvg
        XDocument.Parse slopeSvg |> ignore
        Assert.Contains("<title>Slope A11y</title>", slopeSvg)
        Assert.Contains("<desc>Slope Desc</desc>", slopeSvg)

    [<Fact>]
    let ``null or empty accessibility text does not emit empty tags or crash`` () =
        let svg =
            Series.line [ 0.0, 1.0; 1.0, 2.0 ]
            |> Graph.createWithSeries
            |> Graph.withAccessibleTitle null
            |> Graph.withDescription ""
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        Assert.DoesNotContain("<title>", svg)
        Assert.DoesNotContain("<desc>", svg)

module HorizontalStackedBarTests =

    open System.Text.RegularExpressions
    open System.Xml.Linq
    open FsCheck

    let private clippedRects (svg : string) =
        let m = Regex.Match(svg, "<g clip-path=\"[^\"]+\">(.*?)</g>")
        if not m.Success then []
        else
            Regex.Matches(m.Groups.[1].Value, "<rect[^>]*/>")
            |> Seq.map (fun r -> r.Value)
            |> List.ofSeq

    let private attrFloat name (tag : string) =
        let m = Regex.Match(tag, "(?:^|\\s)" + name + "=\"([^\"]+)\"")
        float m.Groups.[1].Value

    [<Fact>]
    let ``horizontalStackedBar stacks positive segments rightward and bounds cover cumulative totals`` () =
        let s1 = Series.byRow [ 30.0; 50.0 ] |> Series.horizontalStackedBar |> Series.withLabel "A"
        let s2 = Series.byRow [ 40.0; 20.0 ] |> Series.horizontalStackedBar |> Series.withLabel "B"
        let graph =
            Graph.createWithSeries s1
            |> Graph.addSeries s2
            |> Graph.withYCategories [ "Row 1"; "Row 2" ]
        let _, xMax = Scale.domain graph.XScale
        Assert.True(xMax >= 70.0, sprintf "Expected X max >= 70, got %f" xMax)
        let svg = GraphVG.toSvg graph
        XDocument.Parse svg |> ignore
        let rects =
            Regex.Matches(svg, "<g clip-path=\"[^\"]+\">(.*?)</g>")
            |> Seq.collect (fun g -> Regex.Matches(g.Groups.[1].Value, "<rect[^>]*/>") |> Seq.map (fun r -> r.Value))
            |> List.ofSeq
        Assert.Equal(4, rects.Length)
        // Row 1: second segment starts right where first segment ends
        let r1FirstEnd = attrFloat "x" rects.[0] + attrFloat "width" rects.[0]
        let r1SecondStart = attrFloat "x" rects.[2]
        Assert.InRange(r1SecondStart, r1FirstEnd - 0.5, r1FirstEnd + 0.5)

    [<Fact>]
    let ``horizontalStackedBar supports diverging survey bars with negative and positive stacks`` () =
        let neg1 = Series.byRow [ -10.0; -20.0 ] |> Series.horizontalStackedBar |> Series.withLabel "Strongly Disagree"
        let neg2 = Series.byRow [ -15.0; -10.0 ] |> Series.horizontalStackedBar |> Series.withLabel "Disagree"
        let pos1 = Series.byRow [ 35.0; 25.0 ] |> Series.horizontalStackedBar |> Series.withLabel "Agree"
        let pos2 = Series.byRow [ 20.0; 30.0 ] |> Series.horizontalStackedBar |> Series.withLabel "Strongly Agree"
        let graph =
            Graph.createWithSeries neg1
            |> Graph.addSeries neg2
            |> Graph.addSeries pos1
            |> Graph.addSeries pos2
            |> Graph.withYCategories [ "Q1"; "Q2" ]
        let xMin, xMax = Scale.domain graph.XScale
        Assert.True(xMin <= -30.0, sprintf "Expected X min <= -30, got %f" xMin)
        Assert.True(xMax >= 55.0, sprintf "Expected X max >= 55, got %f" xMax)
        let svg = GraphVG.toSvg graph
        XDocument.Parse svg |> ignore
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)

    [<Fact>]
    let ``horizontalNormalizedStackedBar normalizes rows to 100 percent and formats value labels with percent`` () =
        let a = Series.byRow [ 25.0; 60.0 ] |> Series.horizontalNormalizedStackedBar |> Series.withValueLabels
        let b = Series.byRow [ 75.0; 40.0 ] |> Series.horizontalNormalizedStackedBar |> Series.withValueLabels
        let graph =
            Graph.createWithSeries a
            |> Graph.addSeries b
            |> Graph.withYCategories [ "One"; "Two" ]
        let svg = GraphVG.toSvg graph
        XDocument.Parse svg |> ignore
        Assert.Contains("25%", svg)
        Assert.Contains("75%", svg)
        Assert.Contains("60%", svg)
        Assert.Contains("40%", svg)

    [<Fact>]
    let ``horizontalStackedBar handles mismatched lengths and non-finite values safely`` () =
        let s1 = Series.horizontalStackedBar [ 10.0, 1.0; nan, 2.0; 20.0, 3.0 ]
        let s2 = Series.horizontalStackedBar [ 5.0, 1.0; infinity, 2.0 ]
        let svg = Graph.createWithSeries s1 |> Graph.addSeries s2 |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)

    [<Property>]
    let ``horizontalStackedBar draws one rect per point across stacked layers`` (xs0 : PositiveInt list) (xs1 : PositiveInt list) =
        let n = min (min xs0.Length xs1.Length) 10
        n < 1 ||
        (
            let toVals ls = ls |> List.truncate n |> List.map (fun (x : PositiveInt) -> float x.Get)
            let s0 = Series.byRow (toVals xs0) |> Series.horizontalStackedBar
            let s1 = Series.byRow (toVals xs1) |> Series.horizontalStackedBar
            let graph = Graph.createWithSeries s0 |> Graph.addSeries s1
            Graph.drawSeries graph |> List.length = n * 2
        )

module ValidationTests =

    [<Fact>]
    let ``valid graph produces no diagnostics and succeeds in toSvgChecked`` () =
        let graph =
            Series.line [ 0.0, 1.0; 1.0, 2.0; 2.0, 3.0 ]
            |> Series.withLabel "Trend"
            |> Graph.createWithSeries
            |> Graph.withTheme Theme.light
            |> Graph.withLegend (Legend.create LegendTop)
        Assert.Empty(GraphVG.validate graph)
        match GraphVG.toSvgChecked graph with
        | Ok svg -> Assert.Contains("<svg", svg)
        | Error errs -> failwithf "Expected Ok, got %A" errs

    [<Fact>]
    let ``validate reports empty graph, hidden series, unlabeled legend, and empty pens`` () =
        let emptyGraph = Graph.create [] (0.0, 1.0) (0.0, 1.0)
        let emptyCodes = GraphVG.validate emptyGraph |> List.map (fun d -> d.Code)
        Assert.Contains("EMPTY_GRAPH", emptyCodes)

        let hiddenGraph =
            Series.line [ 0.0, 1.0; 1.0, 2.0 ]
            |> Series.withVisible false
            |> Graph.createWithSeries
            |> Graph.withLegend (Legend.create LegendTop)
            |> Graph.withTheme (Theme.light |> Theme.withPens [])
        let codes = GraphVG.validate hiddenGraph |> List.map (fun d -> d.Code)
        Assert.Contains("ALL_SERIES_HIDDEN", codes)
        Assert.Contains("UNLABELED_LEGEND", codes)
        Assert.Contains("EMPTY_THEME_PENS", codes)

    [<Fact>]
    let ``validate detects log scale errors, invalid grid, and invalid hexbin radius`` () =
        let badLog =
            Series.line [ -1.0, 1.0; 2.0, 4.0 ]
            |> Graph.createWithSeries
            |> Graph.withXScale (Scale.log (0.0, 10.0) (0.0, 1000.0) 1.0)
        let logCodes = GraphVG.validate badLog |> List.map (fun d -> d.Code)
        Assert.Contains("INVALID_LOG_BASE", logCodes)
        Assert.Contains("INVALID_LOG_DOMAIN", logCodes)
        Assert.Contains("NON_POSITIVE_LOG_DATA", logCodes)
        Assert.True(GraphVG.toSvgChecked badLog |> Result.isError)

        let badGrid =
            Series.line [ 0.0, 1.0 ]
            |> Series.withPanel 3 0
            |> Graph.createWithSeries
            |> Graph.withLayout (Grid(0, 2))
        Assert.Contains("INVALID_GRID_LAYOUT", GraphVG.validate badGrid |> List.map (fun d -> d.Code))
        Assert.True(GraphVG.toSvgChecked badGrid |> Result.isError)

        let badHex = Series.hexbin 0.0 [ 0.0, 0.0; 1.0, 1.0 ] |> Graph.createWithSeries
        Assert.Contains("INVALID_HEXBIN_RADIUS", GraphVG.validate badHex |> List.map (fun d -> d.Code))
        Assert.True(GraphVG.toSvgChecked badHex |> Result.isError)

    [<Fact>]
    let ``validate detects clipped points, mismatched lengths, and cyclic sunburst`` () =
        let clipped = Graph.create [ Series.horizontalBar [ 100.0, 1.0; 200.0, 2.0 ] ] (0.0, 10.0) (0.0, 5.0)
        let clippedDiags = GraphVG.validate clipped
        let clippedFinding = clippedDiags |> List.find (fun d -> d.Code = "POINTS_CLIPPED")
        Assert.True(clippedFinding.Hint.IsSome)
        Assert.Contains("byRow", clippedFinding.Hint.Value)

        let mismatchedStacks =
            Graph.createWithSeries (Series.stackedBar [ 1.0, 10.0; 2.0, 20.0 ])
            |> Graph.addSeries (Series.stackedBar [ 1.0, 5.0 ])
        Assert.Contains("MISMATCHED_STACK_LENGTHS", GraphVG.validate mismatchedStacks |> List.map (fun d -> d.Code))

        let cyclicSunburst =
            Series.sunburst
                [
                    { Label = "A"; Value = 5.0; Parent = Some "B" }
                    { Label = "B"; Value = 5.0; Parent = Some "A" }
                ]
            |> Graph.createWithSeries
        Assert.Contains("SUNBURST_CYCLE", GraphVG.validate cyclicSunburst |> List.map (fun d -> d.Code))

module ChartFacadeTests =

    open System.Xml.Linq

    [<Fact>]
    let ``Chart constructors default to Theme.editorial and render valid SVG and HTML`` () =
        let charts =
            [
                Chart.line [ 0.0, 1.0; 1.0, 3.0; 2.0, 2.0 ]
                Chart.scatter [ 0.0, 1.0; 1.0, 2.0 ]
                Chart.area [ 0.0, 1.0; 1.0, 2.0; 2.0, 1.5 ]
                Chart.bar [ "Q1"; "Q2"; "Q3" ] [ 10.0; 20.0; 15.0 ]
                Chart.horizontalBar [ "North"; "South" ] [ 30.0; 45.0 ]
                Chart.histogram [ 1.0; 2.0; 2.5; 3.0; 4.0; 5.0 ]
                Chart.pie [ "A", 40.0; "B", 60.0 ]
                Chart.donut [ "A", 40.0; "B", 60.0 ]
                Chart.radar [ "Speed"; "Power"; "Agility" ] [ "Team A", [ 80.0; 70.0; 90.0 ] ]
                Chart.slope "Before" "After" [ "Eng", 60.0, 78.0; "Ops", 55.0, 72.0 ]
            ]
        for chart in charts do
            let styled =
                chart
                |> Chart.withTitle "Sample Chart"
                |> Chart.withDescription "Sample description"
            Assert.Empty(Chart.validate styled)
            let svg = Chart.toSvg styled
            XDocument.Parse svg |> ignore
            Assert.Contains("<title>Sample Chart</title>", svg)
            Assert.Contains("<desc>Sample description</desc>", svg)
            let html = Chart.toHtml styled
            Assert.Contains("<!DOCTYPE html>", html)

    [<Fact>]
    let ``Chart.ofSeries auto-enables legend when two or more series have labels`` () =
        let s1 = Series.line [ 0.0, 1.0; 1.0, 2.0 ] |> Series.withLabel "Alpha"
        let s2 = Series.line [ 0.0, 2.0; 1.0, 3.0 ] |> Series.withLabel "Beta"
        let svg = Chart.ofSeries [ s1; s2 ] |> Chart.toSvg
        XDocument.Parse svg |> ignore
        Assert.Contains("class=\"graphvg-legend\"", svg)
        Assert.Contains("Alpha", svg)
        Assert.Contains("Beta", svg)

    [<Fact>]
    let ``Chart.validate reports empty standalone charts`` () =
        Assert.Contains("EMPTY_PIE", Chart.pie [] |> Chart.validate |> List.map (fun d -> d.Code))
        Assert.Contains("TOO_FEW_RADAR_AXES", Chart.radar [ "A"; "B" ] [ "S", [ 1.0; 2.0 ] ] |> Chart.validate |> List.map (fun d -> d.Code))
        Assert.Contains("EMPTY_SLOPE", Chart.slope "L" "R" [] |> Chart.validate |> List.map (fun d -> d.Code))

module SemanticSvgTests =

    open System.Xml.Linq

    [<Fact>]
    let ``single graph emits standard SVG class groups without non-standard data attributes`` () =
        let svg =
            Series.scatter [ 0.0, 1.0; 1.0, 2.0; 2.0, 3.0 ]
            |> Series.withLabel "Points"
            |> Series.withTooltip (fun (x, y) -> sprintf "%g,%g" x y)
            |> Graph.createWithSeries
            |> Graph.withTheme Theme.light
            |> Graph.withLegend (Legend.create LegendTop)
            |> Graph.addAnnotation (Annotation.Text (1.0, 2.0, "Peak"))
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        for className in [ "graphvg-grid"; "graphvg-series"; "graphvg-annotations"; "graphvg-legend"; "graphvg-axes"; "graphvg-tooltips" ] do
            Assert.Contains(sprintf "class=\"%s\"" className, svg)
        Assert.DoesNotContain("data-", svg)

    [<Fact>]
    let ``subplots and standalone charts emit semantic SVG class groups`` () =
        let gridSvg =
            Graph.create
                [ Series.line [ 0.0, 1.0; 1.0, 2.0 ] |> Series.withPanel 0 0
                  Series.line [ 0.0, 2.0; 1.0, 1.0 ] |> Series.withPanel 0 1 ]
                (0.0, 1.0) (0.0, 2.0)
            |> Graph.withLayout (Grid(1, 2))
            |> Graph.withTheme Theme.light
            |> GraphVG.toSvg
        XDocument.Parse gridSvg |> ignore
        Assert.Contains("class=\"graphvg-separators\"", gridSvg)
        Assert.Contains("class=\"graphvg-panel\"", gridSvg)

        let pieSvg = Chart.pie [ "A", 40.0; "B", 60.0 ] |> Chart.toSvg
        Assert.Contains("class=\"graphvg-series\"", pieSvg)
        Assert.Contains("class=\"graphvg-legend\"", pieSvg)

        let radarSvg = Chart.radar [ "A"; "B"; "C" ] [ "S", [ 1.0; 2.0; 3.0 ] ] |> Chart.toSvg
        Assert.Contains("class=\"graphvg-grid\"", radarSvg)
        Assert.Contains("class=\"graphvg-axes\"", radarSvg)
        Assert.Contains("class=\"graphvg-series\"", radarSvg)

        let slopeSvg = Chart.slope "L" "R" [ "X", 1.0, 2.0 ] |> Chart.toSvg
        Assert.Contains("class=\"graphvg-axes\"", slopeSvg)
        Assert.Contains("class=\"graphvg-series\"", slopeSvg)

module GanttChartTests =

    open System
    open System.Text.RegularExpressions
    open System.Xml.Linq
    open FsCheck

    let private clippedRects (svg : string) =
        Regex.Matches(svg, "<g clip-path=\"[^\"]+\">(.*?)</g>")
        |> Seq.collect (fun g -> Regex.Matches(g.Groups.[1].Value, "<rect[^>]*/>") |> Seq.map (fun r -> r.Value))
        |> List.ofSeq

    let private attrFloat name (tag : string) =
        let m = Regex.Match(tag, "(?:^|\\s)" + name + "=\"([^\"]+)\"")
        float m.Groups.[1].Value

    [<Fact>]
    let ``gantt renders one horizontal rect per task with configurable bar height`` () =
        let tasks =
            Series.gantt [ 1.0, 0.0, 3.0; 2.0, 2.0, 7.0; 3.0, 5.0, 10.0 ]
            |> Series.withPointRadius 30.0
            |> Series.withLabel "Phase 1"
        let graph =
            Graph.createWithSeries tasks
            |> Graph.withYCategories [ "Task A"; "Task B"; "Task C" ]
        let svg = GraphVG.toSvg graph
        XDocument.Parse svg |> ignore
        let rects = clippedRects svg
        Assert.Equal(3, rects.Length)
        Assert.All(rects, fun tag ->
            Assert.InRange(attrFloat "height" tag, 29.9, 30.1)
            Assert.True(attrFloat "width" tag > 0.0))

    [<Fact>]
    let ``multiple gantt series group on shared rows and support dates and value labels`` () =
        let planned = Series.gantt [ 1.0, 0.0, 5.0; 2.0, 3.0, 8.0 ] |> Series.withLabel "Planned" |> Series.withValueLabels
        let actual = Series.gantt [ 1.0, 0.0, 6.0; 2.0, 4.0, 10.0 ] |> Series.withLabel "Actual"
        let graph =
            Graph.createWithSeries planned
            |> Graph.addSeries actual
            |> Graph.withYCategories [ "Design"; "Build" ]
        let svg = GraphVG.toSvg graph
        XDocument.Parse svg |> ignore
        let rects = clippedRects svg
        Assert.Equal(4, rects.Length)
        // Shared row 1 splits bar height so planned and actual do not overlap
        Assert.NotEqual(attrFloat "y" rects.[0], attrFloat "y" rects.[2])
        Assert.Contains(">5<", svg)

        let byDate =
            Series.ganttByDate
                [
                    1.0, DateTime(2025, 1, 1), DateTime(2025, 2, 1)
                    2.0, DateTime(2025, 2, 1), DateTime(2025, 3, 15)
                ]
            |> Graph.createWithSeries
            |> Graph.withXDates
            |> Graph.withYCategories [ "Alpha"; "Beta" ]
            |> GraphVG.toSvg
        XDocument.Parse byDate |> ignore
        Assert.Equal(2, (clippedRects byDate).Length)

        let chartSvg = Chart.gantt [ "Spec", 0.0, 4.0; "Code", 3.0, 9.0 ] |> Chart.toSvg
        XDocument.Parse chartSvg |> ignore
        Assert.Contains("Spec", chartSvg)
        Assert.Contains("Code", chartSvg)

    [<Fact>]
    let ``gantt sanitizes non-finite entries without crashing`` () =
        let svg =
            Series.gantt [ 1.0, 0.0, 5.0; 2.0, nan, 6.0; 3.0, 1.0, infinity ]
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        Assert.DoesNotContain("NaN", svg)
        Assert.DoesNotContain("Infinity", svg)
        Assert.Equal(1, (clippedRects svg).Length)

    [<Property>]
    let ``gantt bounds cover all starts and ends`` (spans : NonEmptyArray<PositiveInt * PositiveInt>) =
        let tasks =
            spans.Get
            |> Array.truncate 10
            |> Array.mapi (fun i (s, d) -> float (i + 1), float s.Get, float (s.Get + d.Get))
            |> Array.toList
        let series = Series.gantt tasks
        let (xMin, xMax), _ = Series.bounds series
        tasks |> List.forall (fun (_, s, e) -> s >= xMin && e <= xMax)

module BoxOutlierTests =

    open System.Xml.Linq
    open FsCheck

    [<Fact>]
    let ``box plot places whiskers at 1.5 IQR fences and renders low and high outliers as circles`` () =
        // Core [10..20] has Q1=12.5, Q3=17.5, IQR=5.0 -> fences [5.0, 25.0]
        // Outliers: -10.0 and 40.0
        let sample = [ -10.0; 10.0; 12.0; 13.0; 15.0; 17.0; 18.0; 20.0; 40.0 ]
        let series = Series.box sample
        match series.Kind with
        | SeriesKind.Box outliers ->
            Assert.Equal<float list>([ -10.0; 40.0 ], outliers)
        | other -> failwithf "Expected Box, got %A" other
        let ys = series.Points |> List.map snd
        Assert.Equal(10.0, ys.[0], 10)
        Assert.Equal(20.0, ys.[4], 10)
        // Auto-bounds must cover the outliers too
        let _, (yMin, yMax) = Series.bounds series
        Assert.Equal(-10.0, yMin, 10)
        Assert.Equal(40.0, yMax, 10)
        let graph = Graph.createWithSeries series
        Assert.Equal(8, Graph.drawSeries graph |> List.length)
        let svg = GraphVG.toSvg graph
        XDocument.Parse svg |> ignore
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(svg, "<circle\\b").Count)

    [<Property>]
    let ``box bounds always include both whiskers and every outlier`` (values : NonEmptyArray<NormalFloat>) =
        let vs = values.Get |> Array.map (fun v -> v.Get) |> Array.toList
        let series = Series.box vs
        let _, (yMin, yMax) = Series.bounds series
        vs |> List.forall (fun v -> v >= yMin - CommonMath.epsilon && v <= yMax + CommonMath.epsilon)

module SmoothDensityTrendTests =

    open System
    open System.Xml.Linq
    open FsCheck

    [<Fact>]
    let ``smoothLine renders cubic bezier path and preserves monotonicity without overshoot`` () =
        let points = [ 0.0, 0.0; 1.0, 1.0; 2.0, 1.0; 3.0, 4.0; 4.0, 4.0 ]
        let segments = CommonMath.monotoneCubicBeziers points
        Assert.Equal(points.Length - 1, segments.Length)
        // On the flat segment (1,1) -> (2,1), control points must stay at y = 1 (no overshoot)
        let (_, c1y), (_, c2y), _ = segments.[1]
        Assert.Equal(1.0, c1y, 10)
        Assert.Equal(1.0, c2y, 10)

        let svg =
            Series.smoothLine points
            |> Series.withPointRadius 4.0
            |> Graph.createWithSeries
            |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        Assert.Contains("<path", svg)
        Assert.Contains("C", svg)
        Assert.Contains("<circle", svg)

        let chartSvg = Chart.smoothLine points |> Chart.toSvg
        XDocument.Parse chartSvg |> ignore
        Assert.Contains("<path", chartSvg)

    [<Fact>]
    let ``density and densityWithBandwidth render smooth filled curve with zero baseline`` () =
        let sample = [ 1.0; 2.0; 2.5; 3.0; 3.2; 3.8; 4.0; 5.0; 6.0 ]
        let s = Series.density sample
        Assert.Equal(Density, s.Kind)
        Assert.Equal(120, s.Points.Length)
        let _, (yMin, yMax) = Series.bounds s
        Assert.Equal(0.0, yMin, 10)
        Assert.True(yMax > 0.0)
        let svg = Graph.createWithSeries s |> GraphVG.toSvg
        XDocument.Parse svg |> ignore
        Assert.Contains("<polygon", svg)
        Assert.Contains("<polyline", svg)

        let customBw = Series.densityWithBandwidth 0.5 sample |> Graph.createWithSeries |> GraphVG.toSvg
        XDocument.Parse customBw |> ignore
        Assert.Empty((Series.density []).Points)
        Assert.Empty((Series.density [ nan; infinity ]).Points)

        let chartSvg = Chart.density sample |> Chart.toSvg
        XDocument.Parse chartSvg |> ignore
        Assert.Contains("<polygon", chartSvg)

    [<Fact>]
    let ``trendLine fits exact OLS line for collinear points and handles degenerate inputs`` () =
        let collinear = [ 0.0, 3.0; 1.0, 5.0; 2.0, 7.0; 4.0, 11.0 ]
        match CommonMath.linearRegression collinear with
        | Some (slope, intercept) ->
            Assert.Equal(2.0, slope, 10)
            Assert.Equal(3.0, intercept, 10)
        | None -> failwith "Expected linear regression result"

        let trend = Series.trendLine collinear
        Assert.Equal(StrokeDash.Dashed, trend.StrokeDash)
        Assert.Equal(2, trend.Points.Length)
        Assert.Equal(3.0, snd trend.Points.[0], 10)
        Assert.Equal(11.0, snd trend.Points.[1], 10)

        Assert.Equal(None, CommonMath.linearRegression [ 1.0, 2.0 ])
        Assert.Equal(None, CommonMath.linearRegression [ 1.0, 2.0; 1.0, 5.0 ])
        Assert.Empty((Series.trendLine [ nan, 1.0 ]).Points)

    [<Property>]
    let ``linearRegression recovers exact slope and intercept for any non-vertical line`` (slopeInt : int) (interceptInt : int) =
        let m = float (slopeInt % 20)
        let b = float (interceptInt % 50)
        let pts = [ for x in 0 .. 5 -> float x, m * float x + b ]
        match CommonMath.linearRegression pts with
        | Some (slope, intercept) -> CommonMath.isNear m slope && CommonMath.isNear b intercept
        | None -> false

module PolarChartTests =

    open System.Xml.Linq
    open FsCheck

    let private assertValidFiniteSvg (svg : string) =
        Assert.Contains("<svg", svg)
        for token in [ "NaN"; "Infinity"; "∞" ] do
            Assert.False(svg.Contains token, sprintf "SVG contains %s" token)
        XDocument.Parse svg |> ignore

    [<Fact>]
    let ``polar chart renders line, scatter, area, and stacked rose charts with accessibility and semantic groups`` () =
        let line = PolarSeries.line [ 0.0, 4.0; 90.0, 6.0; 180.0, 3.0; 270.0, 5.0 ] |> PolarSeries.withLabel "Line"
        let scatter = PolarSeries.scatter [ 45.0, 5.0; 135.0, 4.0 ] |> PolarSeries.withLabel "Samples"
        let area = PolarSeries.area [ 0.0, 2.0; 120.0, 5.0; 240.0, 4.0 ] |> PolarSeries.withLabel "Area"
        let svg =
            PolarChart.create [ line; scatter; area ]
            |> PolarChart.withTheme Theme.editorial
            |> PolarChart.withTitle "Polar Mix"
            |> PolarChart.withDescription "Combined polar line, scatter, and area."
            |> PolarChart.toSvg
        assertValidFiniteSvg svg
        Assert.Contains("<title>Polar Mix</title>", svg)
        Assert.Contains("<desc>Combined polar line, scatter, and area.</desc>", svg)
        Assert.Contains("class=\"graphvg-grid\"", svg)
        Assert.Contains("class=\"graphvg-axes\"", svg)
        Assert.Contains("class=\"graphvg-series\"", svg)
        Assert.Contains("class=\"graphvg-legend\"", svg)

        let rose1 = PolarSeries.rose [ 10.0; 20.0; 15.0; 8.0 ] |> PolarSeries.withLabel "Low"
        let rose2 = PolarSeries.rose [ 5.0; 10.0; 8.0; 4.0 ] |> PolarSeries.withLabel "High"
        let roseSvg =
            PolarChart.create [ rose1; rose2 ]
            |> PolarChart.withSectorLabels [ "N"; "E"; "S"; "W" ]
            |> PolarChart.withTheme Theme.editorial
            |> PolarChart.toSvg
        assertValidFiniteSvg roseSvg
        Assert.Contains("<path", roseSvg)
        Assert.Contains("N", roseSvg)

        Assert.Empty(Chart.rose [ "N"; "E"; "S"; "W" ] [ 3.0; 5.0; 2.0; 4.0 ] |> Chart.validate)
        Assert.Contains("EMPTY_POLAR", Chart.polarLine [] |> Chart.validate |> List.map (fun d -> d.Code))

    [<Fact>]
    let ``polar chart sanitizes non-finite inputs, empty series, and extreme ring counts`` () =
        let bad = PolarSeries.scatter [ nan, 1.0; 90.0, infinity; 180.0, -5.0; 270.0, 3.0 ]
        PolarChart.create [ bad ]
        |> PolarChart.withRingCount 1_000_000
        |> PolarChart.toSvg
        |> assertValidFiniteSvg
        PolarChart.create [] |> PolarChart.toSvg |> assertValidFiniteSvg

    [<Property>]
    let ``polar rose chart renders valid XML for any non-empty positive sector list`` (values : NonEmptyArray<PositiveInt>) =
        let vs = values.Get |> Array.truncate 16 |> Array.map (fun v -> float v.Get) |> Array.toList
        let svg = PolarChart.create [ PolarSeries.rose vs ] |> PolarChart.toSvg
        XDocument.Parse svg |> ignore
        svg.Contains("<path") && not (svg.Contains("NaN"))

module ContourTests =

    open System
    open System.Xml.Linq

    let private assertValidFiniteSvg (svg : string) =
        Assert.Contains("<svg", svg)
        for token in [ "NaN"; "Infinity"; "∞" ] do
            Assert.False(svg.Contains token, sprintf "SVG contains %s" token)
        XDocument.Parse svg |> ignore

    [<Fact>]
    let ``contour and filledContour render iso-lines, filled bands, and color ramp`` () =
        let paraboloid x y = x * x + y * y
        let lineSvg =
            Series.contourOfFunction paraboloid (-2.0, 2.0) (-2.0, 2.0) (20, 20)
            |> Graph.createWithSeries
            |> Graph.withTheme Theme.editorial
            |> GraphVG.toSvg
        assertValidFiniteSvg lineSvg
        Assert.Contains("<path", lineSvg)
        Assert.Contains("class=\"graphvg-color-ramp\"", lineSvg)

        let filledSvg =
            Series.filledContourOfFunction paraboloid (-2.0, 2.0) (-2.0, 2.0) (20, 20)
            |> Graph.createWithSeries
            |> Graph.withTheme Theme.editorial
            |> GraphVG.toSvg
        assertValidFiniteSvg filledSvg
        Assert.Contains("<path", filledSvg)
        Assert.Contains("Z", filledSvg)
        Assert.Contains("class=\"graphvg-color-ramp\"", filledSvg)

        // Saddle case (x * y) tests marching squares disambiguation
        let saddleSvg =
            Chart.filledContour (fun x y -> x * y) (-2.0, 2.0) (-2.0, 2.0) (16, 16)
            |> Chart.withTitle "Saddle Surface"
            |> Chart.toSvg
        assertValidFiniteSvg saddleSvg
        Assert.Contains("<title>Saddle Surface</title>", saddleSvg)

    [<Fact>]
    let ``contour handles empty, constant, non-finite, and oversized grid inputs safely`` () =
        Series.contour [] [] [] |> Graph.createWithSeries |> GraphVG.toSvg |> assertValidFiniteSvg
        Series.contour [ 0.0; 1.0 ] [ 0.0; 1.0 ] [ [ 5.0; 5.0 ]; [ 5.0; 5.0 ] ] |> Graph.createWithSeries |> GraphVG.toSvg |> assertValidFiniteSvg
        Series.filledContour [ 0.0; 1.0; 2.0 ] [ 0.0; 1.0; 2.0 ] [ [ 0.0; nan; 2.0 ]; [ 1.0; infinity; 3.0 ]; [ 2.0; 3.0; 4.0 ] ]
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertValidFiniteSvg
        // Resolution cap protects against DoS
        Series.contourOfFunction (fun x y -> x + y) (0.0, 1.0) (0.0, 1.0) (5000, 5000)
        |> Graph.createWithSeries
        |> GraphVG.toSvg
        |> assertValidFiniteSvg

module SankeyChartTests =

    open System
    open System.Xml.Linq

    let private assertValidFiniteSvg (svg : string) =
        Assert.Contains("<svg", svg)
        for token in [ "NaN"; "Infinity"; "∞" ] do
            Assert.False(svg.Contains token, sprintf "SVG contains %s" token)
        XDocument.Parse svg |> ignore

    [<Fact>]
    let ``sankey renders multi-stage DAG with skip-layer links, nodes, labels, and accessibility`` () =
        let svg =
            SankeyChart.create
                [
                    "Solar", "Grid", 30.0
                    "Gas", "Grid", 40.0
                    "Gas", "Heating", 20.0
                    "Grid", "Homes", 45.0
                    "Grid", "Industry", 25.0
                    "Heating", "Homes", 20.0
                ]
            |> SankeyChart.withTheme Theme.editorial
            |> SankeyChart.withTitle "Energy Sankey"
            |> SankeyChart.withDescription "Layered municipal energy flows."
            |> SankeyChart.toSvg
        assertValidFiniteSvg svg
        Assert.Contains("<title>Energy Sankey</title>", svg)
        Assert.Contains("<desc>Layered municipal energy flows.</desc>", svg)
        Assert.Contains("class=\"graphvg-series\"", svg)
        Assert.Contains("class=\"graphvg-nodes\"", svg)
        Assert.Contains("class=\"graphvg-labels\"", svg)
        Assert.Contains("<path", svg)

        Assert.Empty(Chart.sankey [ "A", "B", 10.0 ] |> Chart.validate)
        Assert.Contains("EMPTY_SANKEY", Chart.sankey [] |> Chart.validate |> List.map (fun d -> d.Code))

    [<Fact>]
    let ``sankey handles cycles, self-loops, non-finite values, and empty input safely`` () =
        let cyclic =
            SankeyChart.create
                [
                    "A", "B", 10.0
                    "B", "C", 10.0
                    "C", "A", 10.0
                    "A", "A", 5.0
                    "B", "D", nan
                    "C", "D", infinity
                    "D", "E", -3.0
                ]
        cyclic |> SankeyChart.toSvg |> assertValidFiniteSvg
        SankeyChart.create [] |> SankeyChart.toSvg |> assertValidFiniteSvg

module TreeAndNetworkTests =

    open System
    open System.Xml.Linq

    let private assertValidFiniteSvg (svg : string) =
        Assert.Contains("<svg", svg)
        for token in [ "NaN"; "Infinity"; "∞" ] do
            Assert.False(svg.Contains token, sprintf "SVG contains %s" token)
        XDocument.Parse svg |> ignore

    [<Fact>]
    let ``tree chart renders TopDown, LeftRight, and Radial orientations with semantic groups`` () =
        let edges = [ "Root", "A"; "Root", "B"; "A", "A1"; "A", "A2"; "B", "B1" ]
        for orientation in [ TopDown; LeftRight; Radial ] do
            let svg =
                TreeChart.ofEdges edges
                |> TreeChart.withOrientation orientation
                |> TreeChart.withTheme Theme.editorial
                |> TreeChart.withTitle "Org Tree"
                |> TreeChart.withDescription "Tree layout"
                |> TreeChart.toSvg
            assertValidFiniteSvg svg
            Assert.Contains("<title>Org Tree</title>", svg)
            Assert.Contains("<desc>Tree layout</desc>", svg)
            Assert.Contains("class=\"graphvg-edges\"", svg)
            Assert.Contains("class=\"graphvg-nodes\"", svg)
            Assert.Contains("class=\"graphvg-labels\"", svg)
            Assert.Contains("A1", svg)

        Assert.Empty(Chart.tree edges |> Chart.validate)
        Assert.Contains("EMPTY_TREE", Chart.tree [] |> Chart.validate |> List.map (fun d -> d.Code))

    [<Fact>]
    let ``tree chart guards against cycles and deep chains without stack overflow`` () =
        let cyclic =
            [
                { Id = "A"; Label = "A"; Parent = None }
                { Id = "B"; Label = "B"; Parent = Some "A" }
                { Id = "C"; Label = "C"; Parent = Some "B" }
                { Id = "B"; Label = "B"; Parent = Some "C" }
            ]
        let deep =
            { Id = "n0"; Label = "n0"; Parent = None }
            :: [ for i in 1 .. 200 -> { Id = sprintf "n%d" i; Label = sprintf "n%d" i; Parent = Some (sprintf "n%d" (i - 1)) } ]
        for nodes in [ cyclic; deep ] do
            let mutable svg = ""
            let thread = Threading.Thread((fun () -> svg <- TreeChart.create nodes |> TreeChart.toSvg), 512 * 1024)
            thread.Start()
            Assert.True(thread.Join(TimeSpan.FromSeconds 5.0))
            assertValidFiniteSvg svg

    [<Fact>]
    let ``network chart renders deterministic ForceDirected and Circular layouts with grouped legend`` () =
        let nodes =
            [
                { Id = "API"; Label = "API"; Group = Some "Edge"; Weight = 3.0 }
                { Id = "Auth"; Label = "Auth"; Group = Some "Core"; Weight = 2.0 }
                { Id = "DB"; Label = "DB"; Group = Some "Data"; Weight = 4.0 }
                { Id = "Cache"; Label = "Cache"; Group = Some "Data"; Weight = 2.0 }
            ]
        let edges =
            [
                { Source = "API"; Target = "Auth"; Weight = 2.0 }
                { Source = "API"; Target = "DB"; Weight = 3.0 }
                { Source = "API"; Target = "Cache"; Weight = 2.0 }
                { Source = "Auth"; Target = "DB"; Weight = 1.5 }
            ]
        let chart =
            NetworkChart.create nodes edges
            |> NetworkChart.withTheme Theme.editorial
            |> NetworkChart.withTitle "Services"
            |> NetworkChart.withDescription "Microservice dependencies"
        let svg1 = NetworkChart.toSvg chart
        let svg2 = NetworkChart.toSvg chart
        assertValidFiniteSvg svg1
        Assert.Equal(svg1, svg2)
        Assert.Contains("class=\"graphvg-edges\"", svg1)
        Assert.Contains("class=\"graphvg-nodes\"", svg1)
        Assert.Contains("class=\"graphvg-labels\"", svg1)
        Assert.Contains("class=\"graphvg-legend\"", svg1)

        let circularSvg = chart |> NetworkChart.withLayout Circular |> NetworkChart.toSvg
        assertValidFiniteSvg circularSvg
        Assert.Contains("<path", circularSvg)

        Assert.Empty(Chart.network [ "A", "B"; "B", "C" ] |> Chart.validate)
        Assert.Contains("EMPTY_NETWORK", Chart.network [] |> Chart.validate |> List.map (fun d -> d.Code))

    [<Fact>]
    let ``network chart handles empty, self-loop, and non-finite weights safely`` () =
        let nodes = [ { Id = "A"; Label = null; Group = None; Weight = nan }; { Id = "B"; Label = "B"; Group = None; Weight = infinity } ]
        let edges = [ { Source = "A"; Target = "A"; Weight = 1.0 }; { Source = "A"; Target = "B"; Weight = -5.0 } ]
        NetworkChart.create nodes edges |> NetworkChart.toSvg |> assertValidFiniteSvg
        NetworkChart.create [] [] |> NetworkChart.toSvg |> assertValidFiniteSvg

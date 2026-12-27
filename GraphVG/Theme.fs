namespace GraphVG

open SharpVG

type ThemePreset =
    | Editorial
    | Midnight
    | WarmPaper
    | Nord
    | OkabeIto
    | RosePine
    | Light
    | Dark
    | HighContrast
    | Turtle
    | GameboyGreen
    | CrispyCommodore
    | TiHue
    | Nes

type Theme =
    {
        Background : Color
        PlotBackground : Color option
        Pens : Pen list
        AxisPen : Pen
        GridPen : Pen option
        UpColor : Color
        DownColor : Color
    }

module Theme =

    let withBackground background theme =
        { theme with Background = background }

    let withPlotBackground color theme =
        { theme with PlotBackground = Some color }

    let withPens pens theme =
        { theme with Pens = pens }

    let withSeriesColors colors theme =
        { theme with Pens = colors |> List.map Pen.create }

    let withAxisPen axisPen theme =
        { theme with AxisPen = axisPen }

    let withAxisColor color theme =
        { theme with AxisPen = { theme.AxisPen with Color = color } }

    let withGridPen gridPen theme =
        { theme with GridPen = Some gridPen }

    let withGridColor color theme =
        let pen = theme.GridPen |> Option.defaultWith (fun () -> Pen.create color)
        { theme with GridPen = Some { pen with Color = color } }

    let withGridOpacity opacity theme =
        let pen = theme.GridPen |> Option.defaultWith (fun () -> Pen.create (Color.ofName LightGray))
        { theme with GridPen = Some { pen with Opacity = opacity } }

    let withUpColor color theme =
        { theme with UpColor = color }

    let withDownColor color theme =
        { theme with DownColor = color }

    let penForSeries index theme =
        match theme.Pens with
        | [] -> theme.AxisPen
        | pens ->
            let safeIndex = ((index % pens.Length) + pens.Length) % pens.Length
            pens.[safeIndex]

    let empty = {
        Background = Color.ofName White
        PlotBackground = None
        Pens = [ Pen.steelBlue; Pen.orange; Pen.green; Pen.red; Pen.purple ]
        AxisPen = Pen.gray
        GridPen = None
        UpColor = Color.ofName SeaGreen
        DownColor = Color.ofName Crimson
    }

    let light = {
        Background = Color.ofName White
        PlotBackground = None
        Pens = [ Pen.steelBlue; Pen.coral; Pen.seaGreen; Pen.tomato; Pen.mediumPurple; Pen.goldenRod ]
        AxisPen = Pen.dimGray
        GridPen = Some Pen.lightGray
        UpColor = Color.ofName SeaGreen
        DownColor = Color.ofName Crimson
    }

    let dark = {
        Background = Color.ofName DarkSlateGray
        PlotBackground = None
        Pens = [ Pen.cornflowerBlue; Pen.coral; Pen.limeGreen; Pen.tomato; Pen.violet; Pen.gold ]
        AxisPen = Pen.lightGray
        GridPen = Some (Pen.dimGray |> Pen.withOpacity 0.5)
        UpColor = Color.ofName LimeGreen
        DownColor = Color.ofName Crimson
    }

    let highContrast = {
        Background = Color.ofName Black
        PlotBackground = None
        Pens = [ Pen.yellow; Pen.cyan; Pen.magenta; Pen.lime; Pen.orangeRed; Pen.white ]
        AxisPen = Pen.white
        GridPen = Some (Pen.white |> Pen.withOpacity 0.25)
        UpColor = Color.ofName Lime
        DownColor = Color.ofName Red
    }

    let turtle = {
        Background = Color.ofName Black
        PlotBackground = None
        Pens = [ Pen.green ]
        AxisPen = Pen.green
        GridPen = None
        UpColor = Color.ofName Green
        DownColor = Color.ofName Red
    }

    // Original Game Boy 4-shade green palette (DMG-001)
    let gameboyGreen =
        let gb0 = Color.ofValues (15uy, 56uy, 15uy)      // #0f380f — darkest
        let gb1 = Color.ofValues (48uy, 98uy, 48uy)      // #306230 — dark
        let gb2 = Color.ofValues (139uy, 172uy, 15uy)    // #8bac0f — medium
        let gb3 = Color.ofValues (155uy, 188uy, 15uy)    // #9bbc0f — lightest
        {
            Background = gb0
            PlotBackground = None
            Pens = [ Pen.create gb3; Pen.create gb2 ]
            AxisPen = Pen.create gb1
            GridPen = Some (Pen.create gb1 |> Pen.withOpacity 0.6)
            UpColor = gb3
            DownColor = gb1
        }

    // Commodore 64 default screen palette — blue background with C64 highlight colors
    let crispyCommodore =
        let bg = Color.ofValues (69uy, 50uy, 132uy)           // C64 blue background
        let c64Yellow = Color.ofValues (238uy, 238uy, 119uy)  // #EEEE77
        let c64Cyan = Color.ofValues (170uy, 255uy, 238uy)    // #AAFFEE
        let c64LightGreen = Color.ofValues (170uy, 255uy, 102uy) // #AAFF66
        let c64Orange = Color.ofValues (221uy, 136uy, 85uy)   // #DD8855
        let c64LightBlue = Color.ofValues (102uy, 136uy, 255uy) // #6688FF
        let c64White = Color.ofValues (255uy, 255uy, 255uy)
        let axisColor = Color.ofValues (170uy, 170uy, 255uy)  // light blue-purple
        let gridColor = Color.ofValues (100uy, 80uy, 180uy)   // darker purple-blue
        {
            Background = bg
            PlotBackground = None
            Pens = [ Pen.create c64Yellow; Pen.create c64Cyan; Pen.create c64LightGreen; Pen.create c64Orange; Pen.create c64LightBlue; Pen.create c64White ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.7)
            UpColor = c64LightGreen
            DownColor = c64Orange
        }

    // TI-84 Plus CE calculator — dark navy with characteristic bright function colors
    let tiHue =
        let bg = Color.ofValues (26uy, 26uy, 42uy)            // dark navy
        let tiBlue = Color.ofValues (74uy, 158uy, 255uy)      // #4A9EFF
        let tiRed = Color.ofValues (255uy, 74uy, 74uy)        // #FF4A4A
        let tiGreen = Color.ofValues (74uy, 255uy, 74uy)      // #4AFF4A
        let tiOrange = Color.ofValues (255uy, 159uy, 74uy)    // #FF9F4A
        let tiPurple = Color.ofValues (208uy, 74uy, 255uy)    // #D04AFF
        let tiCyan = Color.ofValues (74uy, 255uy, 255uy)      // #4AFFFF
        let axisColor = Color.ofValues (136uy, 136uy, 170uy)  // muted blue-gray
        let gridColor = Color.ofValues (51uy, 51uy, 85uy)     // very dark blue
        {
            Background = bg
            PlotBackground = None
            Pens = [ Pen.create tiBlue; Pen.create tiRed; Pen.create tiGreen; Pen.create tiOrange; Pen.create tiPurple; Pen.create tiCyan ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.8)
            UpColor = tiGreen
            DownColor = tiRed
        }

    // NES PPU color palette — black background with authentic NES hardware colors
    let nes =
        let nesBlue = Color.ofValues (0uy, 120uy, 248uy)      // #0078F8
        let nesRed = Color.ofValues (216uy, 0uy, 58uy)        // #D8003A
        let nesGreen = Color.ofValues (0uy, 184uy, 0uy)       // #00B800
        let nesYellow = Color.ofValues (248uy, 184uy, 0uy)    // #F8B800
        let nesCyan = Color.ofValues (0uy, 168uy, 248uy)      // #00A8F8
        let nesPurple = Color.ofValues (152uy, 56uy, 152uy)   // #983898
        let axisColor = Color.ofValues (144uy, 144uy, 144uy)  // medium gray
        let gridColor = Color.ofValues (48uy, 48uy, 48uy)     // very dark gray
        {
            Background = Color.ofName Black
            PlotBackground = None
            Pens = [ Pen.create nesBlue; Pen.create nesRed; Pen.create nesGreen; Pen.create nesYellow; Pen.create nesCyan; Pen.create nesPurple ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.9)
            UpColor = nesGreen
            DownColor = nesRed
        }

    // Clean editorial light theme — crisp white canvas, subtle cool plot tint, balanced 8-color palette
    let editorial =
        let cobalt = Color.ofValues (37uy, 99uy, 235uy)       // #2563EB
        let crimson = Color.ofValues (225uy, 29uy, 72uy)      // #E11D48
        let teal = Color.ofValues (13uy, 148uy, 136uy)        // #0D9488
        let amber = Color.ofValues (217uy, 119uy, 6uy)        // #D97706
        let violet = Color.ofValues (124uy, 58uy, 237uy)      // #7C3AED
        let emerald = Color.ofValues (5uy, 150uy, 105uy)      // #059669
        let orange = Color.ofValues (234uy, 88uy, 12uy)       // #EA580C
        let slate = Color.ofValues (71uy, 85uy, 105uy)        // #475569
        let axisColor = Color.ofValues (51uy, 65uy, 85uy)     // #334155
        let gridColor = Color.ofValues (203uy, 213uy, 225uy)  // #CBD5E1
        {
            Background = Color.ofValues (255uy, 255uy, 255uy)
            PlotBackground = Some (Color.ofValues (250uy, 251uy, 253uy))
            Pens =
                [
                    Pen.create cobalt
                    Pen.create crimson
                    Pen.create teal
                    Pen.create amber
                    Pen.create violet
                    Pen.create emerald
                    Pen.create orange
                    Pen.create slate
                ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.55)
            UpColor = emerald
            DownColor = crimson
        }

    // Modern deep-slate dark theme — rich obsidian background with luminous, balanced accents
    let midnight =
        let sky = Color.ofValues (56uy, 189uy, 248uy)         // #38BDF8
        let rose = Color.ofValues (251uy, 113uy, 133uy)       // #FB7185
        let mint = Color.ofValues (52uy, 211uy, 153uy)        // #34D399
        let gold = Color.ofValues (251uy, 191uy, 36uy)        // #FBBF24
        let lavender = Color.ofValues (167uy, 139uy, 250uy)   // #A78BFA
        let aqua = Color.ofValues (45uy, 212uy, 191uy)        // #2DD4BF
        let tangerine = Color.ofValues (251uy, 146uy, 60uy)   // #FB923C
        let pink = Color.ofValues (244uy, 114uy, 182uy)       // #F472B6
        let axisColor = Color.ofValues (203uy, 213uy, 225uy)  // #CBD5E1
        let gridColor = Color.ofValues (51uy, 65uy, 85uy)     // #334155
        {
            Background = Color.ofValues (15uy, 23uy, 42uy)
            PlotBackground = Some (Color.ofValues (22uy, 32uy, 51uy))
            Pens =
                [
                    Pen.create sky
                    Pen.create rose
                    Pen.create mint
                    Pen.create gold
                    Pen.create lavender
                    Pen.create aqua
                    Pen.create tangerine
                    Pen.create pink
                ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.65)
            UpColor = mint
            DownColor = rose
        }

    // Warm archival paper theme — ivory canvas, espresso ink, earthy editorial print palette
    let warmPaper =
        let pine = Color.ofValues (13uy, 92uy, 99uy)          // #0D5C63
        let terracotta = Color.ofValues (200uy, 85uy, 61uy)   // #C8553D
        let ochre = Color.ofValues (212uy, 154uy, 42uy)       // #D49A2A
        let indigo = Color.ofValues (58uy, 110uy, 165uy)      // #3A6EA5
        let sage = Color.ofValues (107uy, 143uy, 78uy)        // #6B8F4E
        let plum = Color.ofValues (140uy, 74uy, 107uy)        // #8C4A6B
        let sienna = Color.ofValues (184uy, 111uy, 59uy)      // #B86F3B
        let stone = Color.ofValues (110uy, 106uy, 99uy)       // #6E6A63
        let axisColor = Color.ofValues (61uy, 53uy, 46uy)     // #3D352E
        let gridColor = Color.ofValues (214uy, 206uy, 194uy)  // #D6CEC2
        {
            Background = Color.ofValues (250uy, 247uy, 242uy)
            PlotBackground = Some (Color.ofValues (255uy, 253uy, 249uy))
            Pens =
                [
                    Pen.create pine
                    Pen.create terracotta
                    Pen.create ochre
                    Pen.create indigo
                    Pen.create sage
                    Pen.create plum
                    Pen.create sienna
                    Pen.create stone
                ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.6)
            UpColor = Color.ofValues (46uy, 125uy, 91uy)
            DownColor = terracotta
        }

    // Nord dark theme — Arctic Polar Night canvas with Frost and Aurora accents
    let nord =
        let frostIce = Color.ofValues (136uy, 192uy, 208uy)   // #88C0D0
        let auroraRed = Color.ofValues (191uy, 97uy, 106uy)   // #BF616A
        let auroraGreen = Color.ofValues (163uy, 190uy, 140uy) // #A3BE8C
        let auroraYellow = Color.ofValues (235uy, 203uy, 139uy) // #EBCB8B
        let auroraPurple = Color.ofValues (180uy, 142uy, 173uy) // #B48EAD
        let auroraOrange = Color.ofValues (208uy, 135uy, 112uy) // #D08770
        let frostBlue = Color.ofValues (129uy, 161uy, 193uy)  // #81A1C1
        let axisColor = Color.ofValues (216uy, 222uy, 233uy)  // #D8DEE9
        let gridColor = Color.ofValues (76uy, 86uy, 106uy)    // #4C566A
        {
            Background = Color.ofValues (46uy, 52uy, 64uy)
            PlotBackground = Some (Color.ofValues (59uy, 66uy, 82uy))
            Pens =
                [
                    Pen.create frostIce
                    Pen.create auroraRed
                    Pen.create auroraGreen
                    Pen.create auroraYellow
                    Pen.create auroraPurple
                    Pen.create auroraOrange
                    Pen.create frostBlue
                ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.65)
            UpColor = auroraGreen
            DownColor = auroraRed
        }

    // Okabe-Ito colorblind-safe light theme — perceptually distinct under common color-vision deficiencies
    let okabeIto =
        let blue = Color.ofValues (0uy, 114uy, 178uy)         // #0072B2
        let orange = Color.ofValues (230uy, 159uy, 0uy)       // #E69F00
        let bluishGreen = Color.ofValues (0uy, 158uy, 115uy)  // #009E73
        let vermillion = Color.ofValues (213uy, 94uy, 0uy)    // #D55E00
        let reddishPurple = Color.ofValues (204uy, 121uy, 167uy) // #CC79A7
        let skyBlue = Color.ofValues (86uy, 180uy, 233uy)     // #56B4E9
        let yellow = Color.ofValues (240uy, 228uy, 66uy)      // #F0E442
        let axisColor = Color.ofValues (45uy, 55uy, 72uy)     // #2D3748
        let gridColor = Color.ofValues (203uy, 213uy, 224uy)  // #CBD5E0
        {
            Background = Color.ofValues (255uy, 255uy, 255uy)
            PlotBackground = None
            Pens =
                [
                    Pen.create blue
                    Pen.create orange
                    Pen.create bluishGreen
                    Pen.create vermillion
                    Pen.create reddishPurple
                    Pen.create skyBlue
                    Pen.create yellow
                ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.55)
            UpColor = bluishGreen
            DownColor = vermillion
        }

    // Rosé Pine twilight dark theme — warm plum-charcoal canvas with soft botanical accents
    let rosePine =
        let foam = Color.ofValues (156uy, 207uy, 216uy)       // #9CCFD8
        let love = Color.ofValues (235uy, 111uy, 146uy)       // #EB6F92
        let gold = Color.ofValues (246uy, 193uy, 119uy)       // #F6C177
        let iris = Color.ofValues (196uy, 167uy, 231uy)       // #C4A7E7
        let pine = Color.ofValues (49uy, 116uy, 143uy)        // #31748F
        let rose = Color.ofValues (235uy, 188uy, 186uy)       // #EBBCBA
        let axisColor = Color.ofValues (224uy, 222uy, 244uy)  // #E0DEF4
        let gridColor = Color.ofValues (64uy, 61uy, 82uy)     // #403D52
        {
            Background = Color.ofValues (25uy, 23uy, 36uy)
            PlotBackground = Some (Color.ofValues (31uy, 29uy, 46uy))
            Pens =
                [
                    Pen.create foam
                    Pen.create love
                    Pen.create gold
                    Pen.create iris
                    Pen.create pine
                    Pen.create rose
                ]
            AxisPen = Pen.create axisColor
            GridPen = Some (Pen.create gridColor |> Pen.withOpacity 0.65)
            UpColor = foam
            DownColor = love
        }

    let preset (themePreset : ThemePreset) =
        match themePreset with
        | Editorial -> editorial
        | Midnight -> midnight
        | WarmPaper -> warmPaper
        | Nord -> nord
        | OkabeIto -> okabeIto
        | RosePine -> rosePine
        | Light -> light
        | Dark -> dark
        | HighContrast -> highContrast
        | Turtle -> turtle
        | GameboyGreen -> gameboyGreen
        | CrispyCommodore -> crispyCommodore
        | TiHue -> tiHue
        | Nes -> nes

    /// Default sequential color scale: white (low) → steelblue (high).
    /// Takes the series min and max values and returns a function mapping a raw data value to a Color.
    let defaultHeatmapColorScale (minVal : float) (maxVal : float) (value : float) : Color =
        let t = if maxVal = minVal then 0.5 else (value - minVal) / (maxVal - minVal) |> max 0.0 |> min 1.0
        // White (255, 255, 255) → SteelBlue (70, 130, 180)
        let lerp lo hi = byte (int lo + int (t * float (int hi - int lo)))
        Color.ofValues (lerp 255uy 70uy, lerp 255uy 130uy, lerp 255uy 180uy)

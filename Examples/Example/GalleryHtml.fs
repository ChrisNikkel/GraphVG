module GalleryHtml

open System.IO
open System.Text.RegularExpressions
open GalleryModel

let repoUrl = "https://github.com/ChrisNikkel/GraphVG"
let wikiUrl = repoUrl + "/wiki"
let pagesUrl = "https://chrisnikkel.github.io/GraphVG"

let escapeHtml (text : string) =
    text
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")

let private idAttrRegex = Regex(@"\bid=""([^""]+)""", RegexOptions.Compiled)
let private urlRefRegex = Regex(@"url\(#([^)]+)\)", RegexOptions.Compiled)
let private hrefRefRegex = Regex(@"(href|xlink:href)=""#([^""]+)""", RegexOptions.Compiled)

/// Prefixes SVG id attributes and url(#...) references so multiple inline SVGs on one HTML page never collide.
let namespaceSvgIds (prefix : string) (svg : string) =
    let withIds = idAttrRegex.Replace(svg, sprintf @"id=""%s-$1""" prefix)
    let withUrls = urlRefRegex.Replace(withIds, sprintf "url(#%s-$1)" prefix)
    hrefRefRegex.Replace(withUrls, sprintf @"$1=""#%s-$2""" prefix)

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

let galleryIndexHtml (renderedPages : (ExamplePage * string) list) =
    let grouped =
        allCategories
        |> List.choose (fun info ->
            let items = renderedPages |> List.filter (fun (page, _) -> page.Category = info.Category)
            if items.IsEmpty then None else Some (info, items))

    let radioInputs =
        let allRadio = "<input class=\"cat-radio\" type=\"radio\" name=\"category\" id=\"cat-all\" checked />"
        let catRadios =
            grouped
            |> List.map (fun (info, _) ->
                "<input class=\"cat-radio\" type=\"radio\" name=\"category\" id=\"cat-" + info.Slug + "\" />")
        allRadio :: catRadios |> String.concat "\n"

    let filterPills =
        let allPill =
            "<label class=\"pill\" for=\"cat-all\">All <span class=\"count\">" + string renderedPages.Length + "</span></label>"
        let catPills =
            grouped
            |> List.map (fun (info, items) ->
                "<label class=\"pill\" for=\"cat-" + info.Slug + "\">"
                + escapeHtml info.Name
                + " <span class=\"count\">" + string items.Length + "</span></label>")
        allPill :: catPills |> String.concat "\n"

    let dynamicFilterCss =
        let activeAll =
            "#cat-all:checked ~ .filter-bar label[for=\"cat-all\"]{background:#0d5c63;color:#fffdf8;border-color:#0d5c63;}"
            + "#cat-all:checked ~ .filter-bar label[for=\"cat-all\"] .count{background:rgba(255,253,248,0.22);color:#fffdf8;}"
        let perCat =
            grouped
            |> List.map (fun (info, _) ->
                let id = "cat-" + info.Slug
                "#" + id + ":checked ~ .filter-bar label[for=\"" + id + "\"]{background:#0d5c63;color:#fffdf8;border-color:#0d5c63;}"
                + "#" + id + ":checked ~ .filter-bar label[for=\"" + id + "\"] .count{background:rgba(255,253,248,0.22);color:#fffdf8;}"
                + "#" + id + ":checked ~ .gallery .cat-section:not([data-cat=\"" + info.Slug + "\"]){display:none;}")
        activeAll :: perCat |> String.concat "\n"

    let sectionsHtml =
        grouped
        |> List.mapi (fun sectionIndex (info, items) ->
            let cards =
                items
                |> List.mapi (fun itemIndex (page, svg) ->
                    let safeSvg = namespaceSvgIds (sprintf "c%d-%d" sectionIndex itemIndex) svg
                    let title = escapeHtml page.Title
                    let description = escapeHtml page.Description
                    "<article class=\"card\">"
                    + "<a class=\"frame\" href=\"" + page.FileName + "\">" + safeSvg + "</a>"
                    + "<div class=\"copy\">"
                    + "<h3>" + title + "</h3>"
                    + "<p>" + description + "</p>"
                    + "<a class=\"play-link\" href=\"" + page.FileName + "\">Play &amp; inspect code →</a>"
                    + "</div>"
                    + "</article>")
                |> String.concat "\n"
            "<section class=\"cat-section\" data-cat=\"" + info.Slug + "\" id=\"section-" + info.Slug + "\">"
            + "<header class=\"cat-head\">"
            + "<h2>" + escapeHtml info.Name + " <span class=\"cat-count\">" + string items.Length + "</span></h2>"
            + "<p>" + escapeHtml info.Description + "</p>"
            + "</header>"
            + "<div class=\"grid\">\n" + cards + "\n</div>"
            + "</section>")
        |> String.concat "\n"

    let css =
        "html,body{margin:0;padding:0;background:#f3efe7;color:#1f2a31;font-family:Georgia,\"Iowan Old Style\",serif;}"
        + "body{padding:36px 24px 64px;}"
        + ".wrap{max-width:1320px;margin:0 auto;}"
        + ".topbar{display:flex;flex-wrap:wrap;gap:18px;margin:0 0 18px;font-size:15px;}"
        + ".topbar a{color:#0d5c63;text-decoration:none;font-weight:700;}"
        + ".topbar a:hover{text-decoration:underline;}"
        + "h1{margin:0 0 10px;font-size:44px;line-height:1.05;}"
        + ".intro{max-width:780px;font-size:18px;line-height:1.5;margin:0 0 24px;color:#43505a;}"
        + ".cat-radio{position:absolute;opacity:0;pointer-events:none;}"
        + ".filter-bar{display:flex;flex-wrap:wrap;gap:8px;margin:0 0 32px;padding:12px 14px;background:#fffdf8;border:1px solid #d8cfbf;border-radius:16px;box-shadow:0 8px 24px rgba(47,36,18,0.05);}"
        + ".pill{display:inline-flex;align-items:center;gap:6px;padding:7px 13px;border-radius:999px;border:1px solid #cfc4b0;background:#f7f2e8;color:#2b3942;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:13px;font-weight:600;cursor:pointer;user-select:none;transition:background .15s,color .15s,border-color .15s;}"
        + ".pill:hover{border-color:#0d5c63;color:#0d5c63;}"
        + ".count{display:inline-block;padding:1px 7px;border-radius:999px;background:#e5dccb;color:#4a5861;font-size:11px;font-weight:700;}"
        + ".cat-section{margin:0 0 44px;}"
        + ".cat-head{margin:0 0 18px;padding-bottom:10px;border-bottom:1px solid #d8cfbf;}"
        + ".cat-head h2{margin:0 0 4px;font-size:28px;display:flex;align-items:center;gap:10px;}"
        + ".cat-count{font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:13px;font-weight:700;padding:2px 9px;border-radius:999px;background:#e6ded0;color:#43505a;}"
        + ".cat-head p{margin:0;color:#5a6470;font-size:16px;}"
        + ".grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(290px,1fr));gap:22px;}"
        + ".card{background:#fffdf8;border:1px solid #d8cfbf;border-radius:20px;overflow:hidden;box-shadow:0 14px 36px rgba(47,36,18,0.07);display:flex;flex-direction:column;}"
        + ".frame{display:flex;align-items:center;justify-content:center;padding:16px;background:linear-gradient(180deg,#f8f4ec 0%,#efe5d4 100%);border-bottom:1px solid #e2d8c8;cursor:pointer;min-height:220px;}"
        + ".frame:hover{background:linear-gradient(180deg,#f0ead8 0%,#e5d8c4 100%);}"
        + ".frame svg{display:block;width:100%;height:auto;max-height:270px;}"
        + ".copy{padding:16px 18px 18px;display:flex;flex-direction:column;flex:1;}"
        + ".copy h3{margin:0 0 8px;font-size:21px;line-height:1.2;}"
        + ".copy p{margin:0 0 14px;line-height:1.45;color:#5a6470;font-size:15px;flex:1;}"
        + ".play-link{color:#0d5c63;text-decoration:none;font-weight:700;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:13px;}"
        + ".play-link:hover{text-decoration:underline;}"
        + "@media (max-width:720px){body{padding:24px 16px 40px;}h1{font-size:34px;}}"
        + "\n" + dynamicFilterCss

    "<!DOCTYPE html>\n"
    + "<html lang=\"en\">\n"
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
    + "<p class=\"intro\">Browse " + string renderedPages.Length + " pure-SVG examples organized by chart family. Click any chart to switch themes, try variations, inspect the F# source, and download the SVG — all with zero JavaScript.</p>\n"
    + "<div class=\"gallery-shell\">\n"
    + radioInputs + "\n"
    + "<nav class=\"filter-bar\" aria-label=\"Filter by category\">\n"
    + filterPills + "\n"
    + "</nav>\n"
    + "<div class=\"gallery\">\n"
    + sectionsHtml + "\n"
    + "</div>\n"
    + "</div>\n"
    + "</main>\n"
    + "</body>\n"
    + "</html>\n"

let exampleDetailHtml
    (homeFileName : string)
    (page : ExamplePage)
    (variants : ExampleVariant list)
    (sourceSnippet : SourceSnippet option)
    (prevPage : ExamplePage option)
    (nextPage : ExamplePage option) =

    let title = escapeHtml page.Title
    let description = escapeHtml page.Description
    let catInfo = categoryInfo page.Category
    let wikiLabel, wikiSlug = wikiPageFor page.FileName
    let svgFileName = Path.GetFileNameWithoutExtension(page.FileName) + ".svg"

    let indexedVariants = variants |> List.mapi (fun index variant -> index, variant)
    let themeVariants = indexedVariants |> List.filter (fun (_, v) -> v.Group = ThemeGroup)
    let variationVariants = indexedVariants |> List.filter (fun (_, v) -> v.Group = VariationGroup)

    let radioInputs =
        indexedVariants
        |> List.map (fun (index, _) ->
            let checkedAttr = if index = 0 then " checked" else ""
            "<input class=\"var-radio\" type=\"radio\" name=\"variant\" id=\"var-" + string index + "\"" + checkedAttr + " />")
        |> String.concat "\n"

    let renderPills items =
        items
        |> List.map (fun (index, variant) ->
            "<label class=\"pill\" for=\"var-" + string index + "\">" + escapeHtml variant.Label + "</label>")
        |> String.concat "\n"

    let themeRowHtml =
        "<div class=\"control-row\">"
        + "<span class=\"control-label\">Theme</span>"
        + "<div class=\"pill-group\">\n" + renderPills themeVariants + "\n</div>"
        + "</div>"

    let variationRowHtml =
        if variationVariants.IsEmpty then
            ""
        else
            "<div class=\"control-row\">"
            + "<span class=\"control-label\">Variations</span>"
            + "<div class=\"pill-group\">\n" + renderPills variationVariants + "\n</div>"
            + "</div>"

    let panesHtml =
        indexedVariants
        |> List.map (fun (index, variant) ->
            let safeSvg = namespaceSvgIds (sprintf "v%d" index) variant.Svg
            "<div class=\"variant-pane\" data-var=\"" + string index + "\">"
            + "<div class=\"tweak-bar\">"
            + "<span class=\"tweak-tag\">" + escapeHtml variant.Label + "</span>"
            + "<code>" + escapeHtml variant.CodeSnippet + "</code>"
            + "</div>"
            + "<div class=\"panel\">\n" + safeSvg + "\n</div>"
            + "</div>")
        |> String.concat "\n"

    let dynamicVariantCss =
        indexedVariants
        |> List.map (fun (index, _) ->
            let id = "var-" + string index
            "#" + id + ":checked ~ .controls label[for=\"" + id + "\"]{background:#0d5c63;color:#fffdf8;border-color:#0d5c63;}"
            + "#" + id + ":checked ~ .stage .variant-pane[data-var=\"" + string index + "\"]{display:block;}")
        |> String.concat "\n"

    let sourceHtml =
        match sourceSnippet with
        | None -> ""
        | Some snippet ->
            let githubSourceUrl =
                sprintf "%s/blob/main/Examples/Example/%s#L%d" repoUrl snippet.FileName snippet.StartLine
            "<details class=\"source-box\" open>"
            + "<summary><span>F# Source — " + escapeHtml snippet.FileName + "</span>"
            + "<a class=\"source-link\" href=\"" + githubSourceUrl + "\">View on GitHub →</a>"
            + "</summary>"
            + "<pre><code>" + escapeHtml snippet.Code + "</code></pre>"
            + "</details>"

    let pagerHtml =
        let prevHtml =
            match prevPage with
            | Some prev -> "<a class=\"pager-link\" href=\"" + prev.FileName + "\">← " + escapeHtml prev.Title + "</a>"
            | None -> "<span></span>"
        let nextHtml =
            match nextPage with
            | Some next -> "<a class=\"pager-link\" href=\"" + next.FileName + "\">" + escapeHtml next.Title + " →</a>"
            | None -> "<span></span>"
        "<nav class=\"pager\" aria-label=\"Adjacent examples\">" + prevHtml + nextHtml + "</nav>"

    let css =
        "html,body{margin:0;padding:0;background:#f3efe7;color:#1f2a31;font-family:Georgia,\"Iowan Old Style\",serif;}"
        + "body{padding:28px 18px 48px;}"
        + ".wrap{max-width:1180px;margin:0 auto;}"
        + ".nav{display:flex;flex-wrap:wrap;align-items:center;gap:16px;margin-bottom:18px;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:14px;}"
        + ".nav a{color:#0d5c63;text-decoration:none;font-weight:700;}"
        + ".nav a:hover{text-decoration:underline;}"
        + ".cat-badge{display:inline-block;padding:3px 10px;border-radius:999px;background:#e6ded0;color:#3d4c55;font-size:12px;font-weight:700;text-decoration:none;}"
        + ".cat-badge:hover{background:#d7cbb7;text-decoration:none;}"
        + ".nav-spacer{flex:1;}"
        + ".download-btn{padding:6px 12px;border-radius:999px;background:#0d5c63;color:#fffdf8 !important;font-size:13px;}"
        + ".download-btn:hover{background:#09464b;text-decoration:none !important;}"
        + "h1{margin:0 0 8px;font-size:40px;line-height:1.05;}"
        + ".intro{max-width:780px;margin:0 0 22px;color:#53616c;font-size:18px;line-height:1.45;}"
        + ".var-radio{position:absolute;opacity:0;pointer-events:none;}"
        + ".controls{background:#fffdf8;border:1px solid #d8cfbf;border-radius:18px;padding:14px 16px;margin-bottom:16px;display:flex;flex-direction:column;gap:10px;box-shadow:0 8px 24px rgba(47,36,18,0.05);}"
        + ".control-row{display:flex;flex-wrap:wrap;align-items:center;gap:10px;}"
        + ".control-label{min-width:86px;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:12px;font-weight:700;text-transform:uppercase;letter-spacing:0.06em;color:#62707a;}"
        + ".pill-group{display:flex;flex-wrap:wrap;gap:7px;flex:1;}"
        + ".pill{display:inline-flex;align-items:center;padding:6px 12px;border-radius:999px;border:1px solid #cfc4b0;background:#f7f2e8;color:#2b3942;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:13px;font-weight:600;cursor:pointer;user-select:none;transition:background .15s,color .15s,border-color .15s;}"
        + ".pill:hover{border-color:#0d5c63;color:#0d5c63;}"
        + ".variant-pane{display:none;}"
        + ".tweak-bar{display:flex;flex-wrap:wrap;align-items:center;gap:10px;margin:0 0 12px;padding:9px 14px;background:#232c33;color:#f3efe7;border-radius:12px;font-family:ui-monospace,SFMono-Regular,Menlo,monospace;font-size:13px;}"
        + ".tweak-tag{font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.05em;padding:2px 8px;border-radius:999px;background:#0d5c63;color:#fffdf8;}"
        + ".panel{background:#fffdf8;border:1px solid #d8cfbf;border-radius:22px;padding:18px;box-shadow:0 16px 40px rgba(47,36,18,0.08);}"
        + ".panel svg{display:block;width:min(100%,960px);height:auto;margin:0 auto;}"
        + ".source-box{margin-top:24px;background:#fffdf8;border:1px solid #d8cfbf;border-radius:18px;overflow:hidden;box-shadow:0 8px 24px rgba(47,36,18,0.05);}"
        + ".source-box summary{display:flex;justify-content:space-between;align-items:center;padding:14px 18px;cursor:pointer;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:14px;font-weight:700;color:#1f2a31;background:#f7f2e8;border-bottom:1px solid #e2d8c8;}"
        + ".source-link{color:#0d5c63;text-decoration:none;font-size:13px;}"
        + ".source-link:hover{text-decoration:underline;}"
        + ".source-box pre{margin:0;padding:18px;overflow-x:auto;background:#1e262c;color:#e9eef2;font-family:ui-monospace,SFMono-Regular,Menlo,monospace;font-size:13px;line-height:1.5;}"
        + ".pager{display:flex;justify-content:space-between;gap:16px;margin-top:26px;padding-top:18px;border-top:1px solid #d8cfbf;font-family:-apple-system,BlinkMacSystemFont,\"Segoe UI\",sans-serif;font-size:14px;}"
        + ".pager-link{color:#0d5c63;text-decoration:none;font-weight:700;}"
        + ".pager-link:hover{text-decoration:underline;}"
        + "@media (max-width:720px){body{padding:20px 12px 32px;}h1{font-size:32px;}.intro{font-size:16px;}.control-label{min-width:100%;}}"
        + "\n" + dynamicVariantCss

    "<!DOCTYPE html>\n"
    + "<html lang=\"en\">\n"
    + "<head>\n"
    + "<meta charset=\"utf-8\" />\n"
    + "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />\n"
    + "<title>" + title + " — GraphVG</title>\n"
    + "<style>" + css + "</style>\n"
    + "</head>\n"
    + "<body>\n"
    + "<main class=\"wrap\">\n"
    + "<nav class=\"nav\">"
    + "<a href=\"" + homeFileName + "\">← Gallery</a>"
    + "<a class=\"cat-badge\" href=\"" + homeFileName + "#section-" + catInfo.Slug + "\">" + escapeHtml catInfo.Name + "</a>"
    + "<a href=\"" + wikiUrl + "/" + wikiSlug + "\">" + escapeHtml wikiLabel + "</a>"
    + "<a href=\"" + repoUrl + "\">GitHub</a>"
    + "<span class=\"nav-spacer\"></span>"
    + "<a href=\"examples/" + svgFileName + "\">Raw SVG</a>"
    + "<a class=\"download-btn\" href=\"examples/" + svgFileName + "\" download=\"" + svgFileName + "\">Download SVG</a>"
    + "</nav>\n"
    + "<h1>" + title + "</h1>\n"
    + "<p class=\"intro\">" + description + "</p>\n"
    + "<div class=\"playground\">\n"
    + radioInputs + "\n"
    + "<section class=\"controls\" aria-label=\"Play with this chart\">\n"
    + themeRowHtml + "\n"
    + variationRowHtml + "\n"
    + "</section>\n"
    + "<section class=\"stage\">\n"
    + panesHtml + "\n"
    + "</section>\n"
    + "</div>\n"
    + sourceHtml + "\n"
    + pagerHtml + "\n"
    + "</main>\n"
    + "</body>\n"
    + "</html>\n"

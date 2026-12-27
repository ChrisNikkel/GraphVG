namespace GraphVG

open System

module internal XmlText =

    let private isAllowed (rune : Text.Rune) =
        match rune.Value with
        | 0x9 | 0xA | 0xD -> true
        | value -> value >= 0x20 && value <> 0xFFFE && value <> 0xFFFF

    /// Drops characters XML 1.0 forbids even when escaped; one would make the whole document invalid.
    /// SharpVG escapes markup but leaves these in place.
    let removeInvalidCharacters (text : string) =
        if isNull text then ""
        else
            let builder = Text.StringBuilder text.Length
            for rune in text.EnumerateRunes() do
                if isAllowed rune then builder.Append(rune.ToString()) |> ignore
            builder.ToString()

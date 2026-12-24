#!/usr/bin/env bash
# Pack GraphVG, install it into a fresh console app pinned to the lowest supported
# FSharp.Core, and run the example from the package README. Catches stale or
# incompatible packages that the project-reference tests cannot see.
set -euo pipefail

repo_root="$(cd "$(dirname "$0")/../.." && pwd)"
work_dir="$(mktemp -d)"
min_fsharp_core="8.0.100"
# Private package cache so a previously cached GraphVG of the same version is never reused.
export NUGET_PACKAGES="$work_dir/packages"

dotnet pack "$repo_root/GraphVG/GraphVG.fsproj" --configuration Release --output "$work_dir/pkg"
version="$(ls "$work_dir/pkg" | sed -n 's/^GraphVG\.\([0-9].*\)\.nupkg$/\1/p')"

dotnet new console --language "F#" --framework net8.0 --output "$work_dir/app"
cd "$work_dir/app"
awk '/^```fsharp/ { inside = 1; next } /^```/ { inside = 0 } inside' "$repo_root/GraphVG/PACKAGE.md" > Program.fs
cat >> Program.fs <<'FS'

let escaped = Graph.createWithSeries (Series.line points) |> Graph.withTitle "<b> & co" |> GraphVG.toSvg
let parsed = Plot.parse "x^2 - 2" |> Result.isOk
if not (escaped.Contains "&lt;b&gt; &amp; co" && parsed) then failwith "unexpected output"
FS
# Pin FSharp.Core (the SDK adds it implicitly, so update that reference in place).
sed -i.bak "s|</Project>|  <ItemGroup><PackageReference Update=\"FSharp.Core\" Version=\"$min_fsharp_core\" /></ItemGroup>\n</Project>|" app.fsproj
dotnet add package GraphVG --version "$version" --no-restore
dotnet restore --source "$work_dir/pkg" --source https://api.nuget.org/v3/index.json -p:WarningsAsErrors=NU1605
dotnet run --no-restore
grep -q "Quarterly Revenue" revenue.html
echo "Package smoke test passed for GraphVG $version"

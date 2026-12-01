#!/usr/bin/env bash
#
# Builds the launcher for Linux, as tools/build_launcher.ps1 does for Windows (docs/launcher.md; docs/linux.md, section
# 5): export/Launcher/, which holds OpenHOI3.Launcher - self-contained, one file, .NET and Avalonia inside it - and
# licences/ with the licences of what it ships. It has no engine of its own: tools/build_both.sh builds the engine as
# well and puts it in export/Launcher/engine/. Without it, start the launcher with --engine=<folder of an exported engine>.
#
# Usage: tools/build_launcher.sh [--runtime linux-x64]
set -euo pipefail

runtime="linux-x64"
while [[ $# -gt 0 ]]; do
    case "$1" in
        --runtime) runtime="$2"; shift 2 ;;
        *) echo "build_launcher.sh: unknown argument '$1'" >&2; exit 2 ;;
    esac
done

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export_root="$root/export"
out="$export_root/Launcher"
rm -rf "$out"
mkdir -p "$out"
touch "$export_root/.gdignore"

dotnet publish "$root/launcher/OpenHOI3.Launcher/OpenHOI3.Launcher.csproj" -c Release -r "$runtime" --self-contained true -o "$out" \
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=true -p:DebugType=none
# SkiaSharp's and HarfBuzzSharp's packages bring their native symbols along, which nobody plays with.
find "$out" -maxdepth 1 -name '*.pdb' -delete

licences="$out/licences"
mkdir -p "$licences"
cp "$root/LICENSE" "$licences/OpenHOI3-GPL-3.0.txt"
cp "$root/fonts/OFL-Liberation.txt" "$licences/"
cat > "$licences/third-party.txt" <<'TEXT'
The launcher is built on these, each under its own licence:

- .NET, MIT licence - https://github.com/dotnet/runtime
- Avalonia, MIT licence - https://github.com/AvaloniaUI/Avalonia
- SkiaSharp and HarfBuzzSharp, MIT licence - https://github.com/mono/SkiaSharp
- Liberation Sans, SIL Open Font License 1.1 - OFL-Liberation.txt beside this file

OpenHOI3 itself is under the GNU General Public License, version 3 - OpenHOI3-GPL-3.0.txt beside this file. Its source
is at https://github.com/Dsafe1/OpenHOI3.
TEXT

echo "Built the launcher in $out"

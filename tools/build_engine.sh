#!/usr/bin/env bash
#
# Builds the standalone game for Linux, as tools/build_engine.ps1 does for Windows (docs/linux.md, section 5):
# export/OpenHOI3/, which holds OpenHOI3.x86_64 (the game's resources packed into it), its .NET folder
# data_OpenHOI3_linuxbsd_x86_64 with openhoi3_lua.so and openhoi3_lua514.so, OpenHOI3_licences with the licences of what
# it ships, and engine.txt.
#
# The build plays the install it is placed in - the folder holding the program - so it is used by copying the whole of
# export/OpenHOI3/ beside hoi3_tfh.exe in Steam's "Hearts of Iron 3" folder. That copy is the player's step; this
# script never writes to an install. Started by the launcher, it plays the install the launcher names wherever it
# stands: tools/build_both.sh puts it in the launcher's engine folder.
#
# It needs the Godot 4.7.1 .NET export templates (the editor's Editor > Manage Export Templates, or Godot's
# Godot_v4.7.1-stable_mono_export_templates.tpz unpacked into ~/.local/share/godot/export_templates/4.7.1.stable.mono).
# The Godot executable is taken from --godot, else from the "godotTools.editorPath.godot4" setting in
# .vscode/settings.json.
#
# Usage: tools/build_engine.sh [--godot <path to the Godot .NET editor>] [--debug] [--release]
#   --release  refuses a tree that is no release - changes not committed, or no tag v<x> on its commit - so that the
#              engine.txt says openhoi3-<x>.
set -euo pipefail

godot=""
mode="--export-release"
require_release=false
while [[ $# -gt 0 ]]; do
    case "$1" in
        --godot) godot="$2"; shift 2 ;;
        --debug) mode="--export-debug"; shift ;;
        --release) require_release=true; shift ;;
        *) echo "build_engine.sh: unknown argument '$1'" >&2; exit 2 ;;
    esac
done

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# The version first, as tools/engine_version.ps1 says it: the build must not go on for minutes to find at its end that
# the tree is no release.
commit="$(git -C "$root" rev-parse --short HEAD 2>/dev/null || echo unknown)"
dirty=""
[[ -n "$(git -C "$root" status --porcelain 2>/dev/null)" ]] && dirty="+"
tag="$(git -C "$root" tag --points-at HEAD --list 'v*' --sort=-v:refname 2>/dev/null | head -n 1)"
if [[ -n "$tag" && -z "$dirty" ]]; then
    version="openhoi3-${tag#v}"
elif $require_release; then
    if [[ -n "$dirty" ]]; then
        echo "This tree has changes not committed, so it is no release: commit or put them away first." >&2
    else
        echo "Commit $commit carries no tag v<x>, so it is no release: tag it first (git tag v0.1.0)." >&2
    fi
    exit 1
else
    version="openhoi3-$(date +%Y.%m.%d)-$commit$dirty"
fi

if [[ -z "$godot" && -f "$root/.vscode/settings.json" ]]; then
    godot="$(sed -n 's/.*"godotTools\.editorPath\.godot4"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$root/.vscode/settings.json" | head -n 1)"
fi
if [[ -z "$godot" || ! -x "$godot" ]]; then
    echo 'No Godot editor: pass --godot, or set "godotTools.editorPath.godot4" in .vscode/settings.json.' >&2
    exit 1
fi

export_root="$root/export"
out="$export_root/OpenHOI3"
rm -rf "$out"
mkdir -p "$out"
# Keep the editor from importing what an export leaves here.
touch "$export_root/.gdignore"

# A tree fresh from the repository has nothing imported, and an export of it finds no texture and no typeface.
if [[ ! -d "$root/.godot/imported" ]]; then
    echo "Importing the project, which this tree has not been yet."
    "$godot" --headless --path "$root" --import || true
    if [[ ! -d "$root/.godot/imported" ]]; then
        echo "The import made no .godot/imported." >&2
        exit 1
    fi
fi

program="$out/OpenHOI3.x86_64"
"$godot" --headless --path "$root" "$mode" "Linux" "$program"
if [[ ! -f "$program" ]]; then
    echo "The export made no $program. Are the Godot 4.7.1 .NET export templates installed?" >&2
    exit 1
fi

data="$out/data_OpenHOI3_linuxbsd_x86_64"
# LuaJIT, which the install's Lua runs on, and the original's Lua 5.1.4 the --lua=5.1.4 switch chooses (docs/mechanics/lua.md).
for name in openhoi3_lua.so openhoi3_lua514.so; do
    if [[ -z "$(find "$data" -name "$name" -print -quit 2>/dev/null)" ]]; then
        echo "$name is not in $data; the install's Lua would not run." >&2
        exit 1
    fi
done

# What is shipped is shipped with its licence, as tools/build_engine.ps1 ships it.
licences="$out/OpenHOI3_licences"
mkdir -p "$licences"
cp "$root"/fonts/*.txt "$licences/"
cp "$root/fonts/readme.md" "$licences/fonts.md"
cp "$root/native/luajit/COPYRIGHT" "$licences/LuaJIT-COPYRIGHT.txt"
cp "$root/native/lua/COPYRIGHT" "$licences/Lua-COPYRIGHT.txt"
cp "$root/addons/imgui-godot/LICENSE.txt" "$licences/imgui-godot-LICENSE.txt"
cp "$root/addons/imgui-godot/third-party.txt" "$licences/imgui-third-party.txt"

if [[ ! -f "$root/fonts/BreitkopfFraktur.ttf" ]]; then
    rm -f "$licences/FFC-BreitkopfFraktur.txt"
    echo "warning: fonts/BreitkopfFraktur.ttf is not downloaded, so this export draws the Axis names in Liberation Sans; fonts/readme.md says where to get it." >&2
fi

# What the launcher reads to know this engine without starting it (docs/launcher.md, section 2).
contract="$(sed -n 's/.*const int Version = \([0-9]\+\);.*/\1/p' "$root/lib/OpenHOI3.Content/Launch/CLaunchContract.cs" | head -n 1)"
if [[ -z "$contract" ]]; then
    echo "CLaunchContract.Version was not found, so engine.txt cannot say which command line this engine understands." >&2
    exit 1
fi
printf '# The engine in this folder, as the launcher reads it (docs/launcher.md).\nversion = "%s"\nexecutable = "OpenHOI3.x86_64"\ncontract = %s\nmapinspector = yes\n' \
    "$version" "$contract" > "$out/engine.txt"

echo "Exported $out, engine $version"
echo "Copy the whole folder's contents beside hoi3_tfh.exe to play."

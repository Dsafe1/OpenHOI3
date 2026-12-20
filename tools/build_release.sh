#!/usr/bin/env bash
#
# Builds a release of the engine for Linux, as tools/build_release.ps1 does for Windows (docs/launcher.md, section 7;
# docs/linux.md, section 5): export/release/, which holds
#
#   OpenHOI3-engine-linux-<x>.tar.gz     the engine alone, engine.txt at its root
#   OpenHOI3-launcher-linux-<x>.tar.gz   the launcher alone, with no engine of its own
#   OpenHOI3-linux-<x>.tar.gz            a folder OpenHOI3 holding the launcher with the engine as its own: what a
#                                        player of the base game is given
#   SHA256SUMS.txt                       each archive's SHA-256
#
# They are .tar.gz and not .zip, which keeps the programs executable. <x> is the tag without its v: the tree must be
# clean and its commit carry a tag v<x>, so that the engine.txt in the archives says openhoi3-<x>.
#
# Nothing is published, and no notes are written: the pipeline publishes these beside the Windows archives, under the
# notes tools/build_release.ps1 -Linux writes, and joins the two lists of checksums (.github/workflows/build.yml).
#
# Usage: tools/build_release.sh [--godot <path to the Godot .NET editor>] [--allow-untagged] [--latest]
#   --allow-untagged  builds the archives from a tree that is no release, under its date-and-commit version: a trial of
#                     the packaging, never to be published.
#   --latest          the rolling build of the main branch (docs/launcher.md, section 7.1): a tree that is no release,
#                     its archives named OpenHOI3-linux-latest.tar.gz and so on whatever its version. The engine.txt
#                     inside says the date-and-commit version it is.
set -euo pipefail

tools="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
export_root="$(dirname "$tools")/export"

build_arguments=()
allow_untagged=false
latest=false
while [[ $# -gt 0 ]]; do
    case "$1" in
        --godot) build_arguments+=(--godot "$2"); shift 2 ;;
        --allow-untagged) allow_untagged=true; shift ;;
        # The rolling build is of a tree that is no release.
        --latest) latest=true; allow_untagged=true; shift ;;
        *) echo "build_release.sh: unknown argument '$1'" >&2; exit 2 ;;
    esac
done
$allow_untagged || build_arguments+=(--release)

bash "$tools/build_both.sh" "${build_arguments[@]}"

engine_folder="$export_root/OpenHOI3"
launcher_folder="$export_root/Launcher"
version="$(sed -n 's/^version = "\([^"]*\)".*/\1/p' "$engine_folder/engine.txt" | head -n 1)"
if [[ "$version" != openhoi3-* ]]; then
    echo "The engine built says no version in its engine.txt." >&2
    exit 1
fi
name="${version#openhoi3-}"
$latest && name="latest"

out="$export_root/release"
rm -rf "$out"
mkdir -p "$out"

engine_archive="OpenHOI3-engine-linux-$name.tar.gz"
launcher_archive="OpenHOI3-launcher-linux-$name.tar.gz"
both_archive="OpenHOI3-linux-$name.tar.gz"

echo "Packing $out/$engine_archive"
tar -czf "$out/$engine_archive" -C "$engine_folder" .

# The launcher alone is export/Launcher without the engine folder build_both.sh put in it.
echo "Packing $out/$launcher_archive"
tar -czf "$out/$launcher_archive" -C "$launcher_folder" --exclude=./engine .

# The launcher with its engine, folder and all: unpacked, it is one folder OpenHOI3 and not its files strewn about.
echo "Packing $out/$both_archive"
tar -czf "$out/$both_archive" -C "$export_root" --transform 's,^Launcher,OpenHOI3,' Launcher

# The form sha256sum checks: the hash, two spaces, the file's name.
(cd "$out" && sha256sum "$engine_archive" "$launcher_archive" "$both_archive" > SHA256SUMS.txt)

echo
echo "Release $version in $out"
(cd "$out" && du -h -- *.tar.gz)
if $latest; then
    echo "The rolling build: the pipeline publishes it in the release of the tag latest."
elif $allow_untagged; then
    echo "A trial of the packaging from a tree that is no release: not to be published."
else
    echo "Nothing was published: the pipeline publishes these beside the Windows archives when the tag is pushed."
fi

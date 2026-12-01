#!/usr/bin/env bash
#
# Builds what a Linux player is given, as tools/build_both.ps1 does for Windows (docs/linux.md, section 5): the engine
# (tools/build_engine.sh) and the launcher (tools/build_launcher.sh), the engine put in the launcher's engine folder as
# its own. The result is export/Launcher/, to be put anywhere; export/OpenHOI3/, the engine on its own, is left beside it.
#
# Usage: tools/build_both.sh [--godot <path>] [--debug] [--release] [--runtime linux-x64]
set -euo pipefail

tools="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
export_root="$(dirname "$tools")/export"

engine_arguments=()
launcher_arguments=()
while [[ $# -gt 0 ]]; do
    case "$1" in
        --godot) engine_arguments+=(--godot "$2"); shift 2 ;;
        --debug|--release) engine_arguments+=("$1"); shift ;;
        --runtime) launcher_arguments+=(--runtime "$2"); shift 2 ;;
        *) echo "build_both.sh: unknown argument '$1'" >&2; exit 2 ;;
    esac
done

bash "$tools/build_engine.sh" "${engine_arguments[@]}"
bash "$tools/build_launcher.sh" "${launcher_arguments[@]}"

cp -R "$export_root/OpenHOI3" "$export_root/Launcher/engine"
echo "Built the launcher with its engine in $export_root/Launcher"

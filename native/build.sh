#!/usr/bin/env bash
#
# Builds the two interpreters for Linux (and other Unix-likes with a GCC- or Clang-compatible `cc`): what
# native/luajit/build.ps1 and native/lua/build.ps1 build with the Visual Studio C++ tools on Windows.
#
#   openhoi3_lua.so      LuaJIT and the trampoline (native/lua/ohoi/ohoi.c), the steps of LuaJIT's own
#                        msvcbuild.bat for an amalgamated build, as native/luajit/build.ps1 runs them, with
#                        `buildvm -m elfasm` in place of `-m peobj`
#   openhoi3_lua514.so   Lua 5.1.4 and the trampoline
#
# Usage: build.sh luajit|lua514 <out folder>     (lib/OpenHOI3.Lua runs it when a library is missing or older
#                                                 than its sources)
#
# Every LuaJIT security randomisation is off, as on Windows, so that a table's order is the same on every run
# (docs/replay.md). -ffp-contract=off keeps the compiler from fusing a multiply and an add into one rounding,
# which the 24-bit rounding of native/lua's luaconf.h (ohoi_r24) and a replay between machines both rely on.
set -euo pipefail

if [[ $# -ne 2 ]]; then
    echo "usage: $0 luajit|lua514 <out folder>" >&2
    exit 2
fi
which="$1"
mkdir -p "$2"
out="$(cd "$2" && pwd)"
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CC="${CC:-cc}"

case "$(uname -s)" in
    Darwin) shared=(-dynamiclib -undefined error); ext=dylib ;;
    *)      shared=(-shared -Wl,--no-undefined); ext=so ;;
esac
common=(-O2 -fPIC -ffp-contract=off -fno-fast-math)

build_luajit() {
    local work="$out/luajit"
    rm -rf "$work"
    mkdir -p "$work"
    cp -R "$here/luajit/src" "$work/src"
    cp -R "$here/luajit/dynasm" "$work/dynasm"
    cp "$here/lua/ohoi/ohoi.c" "$work/src/ohoi.c"
    # The version LuaJIT's genversion.lua writes into luajit.h, from the commit's time (.relver).
    cp "$here/luajit/.relver" "$work/src/luajit_relver.txt"

    local arch
    case "$(uname -m)" in
        x86_64|amd64) arch=x64 ;;
        aarch64|arm64) arch=arm64 ;;
        *) echo "build.sh: LuaJIT is built here for x86-64 and arm64 only, not $(uname -m)" >&2; exit 1 ;;
    esac
    local secure=(-DLUAJIT_SECURITY_PRNG=0 -DLUAJIT_SECURITY_STRHASH=0 -DLUAJIT_SECURITY_STRID=0 -DLUAJIT_SECURITY_MCODE=0)
    local libs=(lib_base.c lib_math.c lib_bit.c lib_string.c lib_table.c lib_io.c lib_os.c lib_package.c lib_debug.c lib_jit.c lib_ffi.c lib_buffer.c)

    (
        cd "$work/src"
        "$CC" -O2 -o minilua host/minilua.c -lm
        ./minilua ../dynasm/dynasm.lua -LN -D JIT -D FFI -D ENDIAN_LE -D FPU -D P64 -o host/buildvm_arch.h "vm_$arch.dasc"
        ./minilua host/genversion.lua
        "$CC" -O2 -I . -I ../dynasm -o buildvm host/buildvm*.c
        ./buildvm -m elfasm -o lj_vm.S
        ./buildvm -m bcdef -o lj_bcdef.h "${libs[@]}"
        ./buildvm -m ffdef -o lj_ffdef.h "${libs[@]}"
        ./buildvm -m libdef -o lj_libdef.h "${libs[@]}"
        ./buildvm -m recdef -o lj_recdef.h "${libs[@]}"
        ./buildvm -m vmdef -o jit/vmdef.lua "${libs[@]}"
        ./buildvm -m folddef -o lj_folddef.h lj_opt_fold.c
        "$CC" "${common[@]}" -c -o lj_vm.o lj_vm.S
        # External unwinding, as LuaJIT's Makefile chooses wherever the compiler writes unwind tables (GCC and Clang do).
        "$CC" "${common[@]}" -fomit-frame-pointer -U_FORTIFY_SOURCE -D_FILE_OFFSET_BITS=64 -D_LARGEFILE_SOURCE -DLUAJIT_UNWIND_EXTERNAL \
            "${secure[@]}" -c -o ljamalg.o ljamalg.c
        "$CC" "${common[@]}" -I . -c -o ohoi.o ohoi.c
        "$CC" "${shared[@]}" -o "$out/openhoi3_lua.$ext" ljamalg.o lj_vm.o ohoi.o -lm -ldl
    )
    echo "Built $out/openhoi3_lua.$ext"
}

build_lua514() {
    local obj="$out/obj514"
    rm -rf "$obj"
    mkdir -p "$obj"
    local objects=()
    for source in "$here"/lua/src/*.c "$here"/lua/ohoi/*.c; do
        local object="$obj/$(basename "${source%.c}").o"
        "$CC" "${common[@]}" -DLUA_USE_POSIX -I "$here/lua/src" -c -o "$object" "$source"
        objects+=("$object")
    done
    "$CC" "${shared[@]}" -o "$out/openhoi3_lua514.$ext" "${objects[@]}" -lm
    echo "Built $out/openhoi3_lua514.$ext"
}

case "$which" in
    luajit) build_luajit ;;
    lua514) build_lua514 ;;
    *) echo "build.sh: '$which' is neither luajit nor lua514" >&2; exit 2 ;;
esac

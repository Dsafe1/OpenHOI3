# Linux

OpenHOI3 builds, tests and plays on Linux: from its sources, as a standalone build, and through its launcher. This file
is the whole of it - what works and how it was checked, how to set a machine up, every change made for it and why, what
it means for a mod that ships an engine (BlackICE above all), and what is not done.

**Windows is untouched.** Every change below either runs only off Windows (`OperatingSystem.IsWindows()`, a
`Condition` in a project file, `#if` in C), or does on Linux what Windows already does by itself - a name found without
case, '\' taken as a separator, a folder listed in name order. A Windows build, its tests and its releases are as they
were; section 4 says of each change why.

## 1. What works, and how it was checked

On Arch Linux, x86-64, an NVIDIA card on Vulkan, with Their Finest Hour from Steam (`steamapps/common/Hearts of Iron 3`):

- `dotnet build OpenHOI3.sln` - the two Lua interpreters built by `native/build.sh` with gcc - and `dotnet test
  tests/OpenHOI3.Tests`: every test passes.
- The client from the editor's binary: Germany played from the first hour, three days run, saved, the screen looked
  right - the map, the counters, the top bar, the outliner, the music; no error in the log.
- `OpenHOI3.SaveCheck headless <install> 1936.3.1`: two months with nobody playing, no Lua error, nothing below nought.
- The standalone build (`tools/build_engine.sh`) started by the launcher's command line, `--install=`: the same game, its
  load in 2.7 s against 5 in the editor.
- The launcher (`tools/build_launcher.sh`): it found the install in Steam's library by itself, listed the mods, and named
  its own engine; Play starts that engine with the command line just tried.
- BlackICE 15.1, the release as published: every file the engine reads of it read as on Windows; its AI scripts stop
  where they stop under this engine on Windows (section 6). With two of its lines changed for the trial - `file-io.lua`
  requiring `lfs` only where `OpenHOI3` is nil, as its working copy does, and its old utility, which needs `wx`, off -
  a month headless with no Lua error, and three days in the client.

## 2. Setting up a machine

- **The game is the Windows one**, as Steam installs it - Steam runs it through Proton, and this engine reads the same
  files. Nothing has to be moved: the install is found in Steam's libraries (section 4.3).
- **Godot 4.7.1 .NET for Linux** (`Godot_v4.7.1-stable_mono_linux_x86_64.zip`), and to make a standalone build its
  export templates (`Godot_v4.7.1-stable_mono_export_templates.tpz`, unpacked into
  `~/.local/share/godot/export_templates/4.7.1.stable.mono`). Its path in `godotTools.editorPath.godot4`, in
  `.vscode/settings.json`, as on Windows.
- **The .NET SDK 9** - `dotnet-sdk-9.0` on Arch, Ubuntu and Fedora. **And the .NET 8 runtime** where the distribution
  still has it (`dotnet-runtime-8.0`): the projects target 8. Without it the tests and tools run on 9
  (`Directory.Build.targets`, off Windows only) - which works, but is not the runtime a Windows machine runs, and is not
  what anyone should compare figures from (section 8).
- **A C compiler** - `gcc` or `clang` - and `bash`: the interpreters are built from `native/` by `native/build.sh`.

## 3. Building and running from source

```sh
dotnet build OpenHOI3.sln                    # builds native/build.sh's two interpreters too
dotnet test tests/OpenHOI3.Tests
<godot> --headless --path . --import         # once, in a fresh checkout
<godot> --path .                             # the main menu
<godot> --path . -- --country=GER            # Germany at once; every developer switch as on Windows
```

VS Code's launch configurations work unchanged: they call `dotnet` and the Godot path of the setting.

**The player's folder** - settings, saves, logs, the map cache - is the one the original keeps under Proton,
`steamapps/compatdata/25890/pfx/drive_c/users/steamuser/Documents/Paradox Interactive/Hearts of Iron III`, so the two
engines share their settings and saves as they do on Windows; where the game was never run through Proton it is
`~/Documents/Paradox Interactive/Hearts of Iron III` (section 4.4).

**Godot's own `--headless` does not get past the loading screen** - on Windows neither: the loading and the game's hours
wait for a drawn frame (`CLoadingScreen.Drawn`, `CSession.StartHours`), which Godot's headless renderer never draws.
The headless run is `OpenHOI3.SaveCheck headless`, which works on Linux as on Windows.

## 4. What is different off Windows, and why

### 4.1 The Lua interpreters

`native/build.ps1` and `native/luajit/build.ps1` build with the Visual Studio C++ tools; **`native/build.sh`** builds the
same two off Windows - `openhoi3_lua.so` (LuaJIT, the steps of its `msvcbuild.bat` with `buildvm -m elfasm`) and
`openhoi3_lua514.so` - with every LuaJIT security randomisation off as on Windows, and `-ffp-contract=off` so that no
multiply and add are fused into one rounding. `lib/OpenHOI3.Lua/OpenHOI3.Lua.csproj` runs it off Windows as it runs
the PowerShell scripts on Windows; `CLuaLibrary` loads `.so` (`.dylib` on macOS) where it loads `.dll`.

`native/lua/src/luaconf.h`, two changes, both marked `OpenHOI3:`: `ohoi_r24`'s 64-bit integer is written
`unsigned long long` for `unsigned __int64`, the same type under MSVC; and the rounding conversion to an integer,
taken for 64-bit MSVC, is taken for 64-bit GCC and Clang too, which would otherwise truncate.

### 4.2 Names in another case, and '\' between folders

The original's files name each other with whatever case came to hand - Their Finest Hour's own
`interface/arrows.gfx` asks for `gfx/fx/arrow.fx`, which is `gfx/FX/arrow.fx` on disk, and 290 references of the base
game are like it - and write '\' between folders. Windows answers both; Linux does neither.

- **`CPathCase`** finds a file or folder as Windows does: as written where it exists, else name by name without case,
  the first by ordinal order where a folder holds two that differ only in case. Its listings are kept per folder and
  listed again when the folder's time of change moves, so a folder the game writes to is never answered stale. Off
  Windows and macOS only; elsewhere it answers the file system's own answer.
- `CDirectorySettings` - every lookup of a game file through the layers - goes through it, as do the shader includes
  (`CFxEffectReader`), the cursors, a mod's folder (`CModReader`), the play checksum's listing
  (`CChecksumSearchPath`), a mod window's pictures and the multiplayer client's list of saves.
- **A mod's Lua opens files by paths written for Windows** - BlackICE's `autoexec.lua` puts
  `.\tfh\mod\BlackICE 15.1\script\utility\stats\?.lua` on `package.path`. **`CLuaWindowsPaths`**, off Windows only,
  gives `io.open`, `io.lines`, `io.input`, `io.output`, `dofile` and `loadfile` the path with '\' made '/' and found
  without case, and adds a searcher that walks `package.path` the same way (`mechanics/mods.md`, section 6).
- **A folder's files are listed in NTFS's order** - by name, without case - where a script lists one
  (`OpenHOI3.Files`, `CLuaFiles`): on Windows that is the file system's own order, which scripts were written against;
  ext4's is by a hash. And `CDirectorySettings`'s own listing takes two names that differ only in case in ordinal order.
- A mod's `user_dir` written with '\' is a path of folders, as on Windows.

### 4.3 Finding the install and Steam

`CInstallSearch.SteamFolderOffWindows` finds Steam where it puts itself - `~/.local/share/Steam`, `~/.steam/steam`,
`~/.steam/root`, the Flatpak's, macOS's `~/Library/Application Support/Steam` - where Windows reads the registry. The
launcher's search uses it (`CSteamFolder`), and so does the client run from the editor after the walk up from the
project folder finds no `Hearts of Iron 3` folder.

### 4.4 The player's folder

`CDirectorySettings.DefaultDocumentsFolder`: off Windows, for an install in a Steam library, the Documents folder of its
Proton prefix where the prefix exists (`ProtonDocumentsFolder`); else the user's Documents folder. .NET answers an empty
path for Documents where the user has none, which would make the player's folder relative to the working folder - the
install - so the home folder's `Documents` is taken then.

### 4.5 What Windows refuses and Linux would not

- **A save named with a character Windows refuses** - `< > : " / \ | ? *` and control characters - is refused off
  Windows too, with the error writing it would raise on Windows, which the save dialog logs
  (`CSaveFiles.RefusedOnWindows`). A save made on Linux so opens on Windows and travels in a replay's archive, whose
  import tests a save's name by the same list.
- **A recording being written is not deleted.** Windows refuses to delete a file open for writing, and clearing old
  recordings leans on that (`CReplayClearing.Clear`); Linux deletes it. Off Windows a lock of .NET's own (`flock`) is
  taken on each file first, which fails where the game holds it.

### 4.6 The .NET runtime

`Directory.Build.targets`: off Windows, `RollForward` is `Major`, so the tests and tools run on .NET 9 where no 8 is
installed. On Windows nothing is set.

**.NET's own listing of a folder can end the game on Linux**, before .NET 10: on a processor with AVX-512 it looks for a
name's end 64 bytes at a time from the name's start, and the last name of a full buffer of the C library's (32 KB, some 700
names) may stand less than that before memory nobody has - by chance, where the buffer is the last thing in a thread's heap.
An `AccessViolationException` in `DirectoryEntry.GetName`, once in some 65 starts of BlackICE, in the play checksum's walk
beside the loading. Shown in a small program whose `opendir` is given its buffer at such a place: the same fault on .NET 8 and
9, none with `DOTNET_EnableAVX512F=0`. **`CFolderListing`** reads the folder itself there and gives .NET's paths in .NET's
order; the listings of game files (`CDirectorySettings`, `CPathCase`, `CChecksumSearchPath`, the map cache's) go through it.
A new listing of a folder that may hold hundreds of files has to as well.

## 5. The standalone build and the launcher

`export_presets.cfg` has a **`Linux`** preset beside `Windows`: `export/OpenHOI3/OpenHOI3.x86_64`, the pack embedded,
the same filters. Three scripts do on Linux what the PowerShell ones do on Windows, step for step:

| Linux | Windows | builds |
| --- | --- | --- |
| `tools/build_engine.sh` | `tools/build_engine.ps1` | `export/OpenHOI3/` - the engine, its `data_OpenHOI3_linuxbsd_x86_64` with the two `.so`, its licences and `engine.txt` naming `OpenHOI3.x86_64` |
| `tools/build_launcher.sh` | `tools/build_launcher.ps1` | `export/Launcher/` - `OpenHOI3.Launcher`, self-contained, for `linux-x64` |
| `tools/build_both.sh` | `tools/build_both.ps1` | both, the engine as the launcher's own |
| `tools/build_release.sh` | `tools/build_release.ps1` | `export/release/` - a release's three archives and their checksums (section 7) |

The version an engine says is made as `tools/engine_version.ps1` makes it, and `--release` refuses a tree that is no
release as `-Release` does. `tools/build_release.sh` packs as `tools/build_release.ps1` does, with `--latest` and
`--allow-untagged` for its `-Latest` and `-AllowUntagged`, and writes no notes: a release's notes are written once,
for both systems, by the Windows script. A standalone build is used as on Windows: its folder's contents beside
`hoi3_tfh.exe`, or started by the launcher.

## 6. Engines a mod ships, and BlackICE

**An engine is built for one system.** The Windows build is a Windows program, the Linux build a Linux one, and
`engine.txt` does not say which - it names a version, a program and a contract (`launcher.md`, section 2). A mod for the
enhanced engine ships its engine in `tfh/mod/<mod>/engine/` and the launcher runs it (`launcher.md`, sections 2 and 4).

**What is built**: `CEngineFile` tells a program's system by its first bytes - `MZ` Windows, `\x7FELF` Linux, a Mach-O
header macOS - and a launcher passes over an engine this system cannot run, saying why, rather than start it; then, as
for a missing engine, the launcher's own is taken where its version is the one the mod names, and the choice is refused
otherwise. A program it cannot tell is taken as before, so nothing that worked stops working; `engine.txt`'s format and
the launcher's contract are unchanged.

**Releases carry a Linux engine and launcher beside the Windows ones** (the user's word), under names of their own
(section 7): the Windows archives keep theirs, so a mod's packaging that fetches them by name is as it was.

**What is not decided**: how a mod ships an engine for both systems. Ways it could go: a mod's `engine` folder holding
one engine for each system, or `engine.txt` naming a program for each; or a mod shipping none for Linux and a Linux
player playing it on the launcher's own engine of the same version - which a release's Linux archive now gives him.
The first two touch the launcher's contract and the mods that ship an engine, so they are the project's and those mods'
to choose together.

**BlackICE**, the mod this matters to:

- *BlackICE 15.1, as published, today.* It names no engine and ships none, so the launcher plays it on its own engine
  on either system. Everything the engine reads of the mod - its files and the paths and names its scripts write - is
  read on Linux as on Windows (section 4.2). Its AI scripts require two DLLs it ships, which no build of this engine
  can load on any system - `lfs` on `file-io.lua`'s first line, and `wx` - so under this engine the release loads none
  of its AI, on Windows as on Linux; BlackICE's working copy tests for the global `OpenHOI3` instead (`mechanics/mods.md`,
  section 6). With `file-io.lua` made so and the old utility off (`G_UtilityEnabled`, as it needs `wx`), BlackICE 15.1
  played a month on Linux with no Lua error.
  What does not work on Linux is what does not work on Windows under this engine - BiceLib's features, the old utility's
  windows - and one more thing: its statistics (`script/utility/stats/stats.lua`, off unless turned on from the utility's
  window, which cannot open here) make folders through `os.execute` with Windows's `mkdir`, which on Linux makes none.
- *BlackICE 16, as planned* (`blackice.md`; `launcher.md`, section 9): its installer fetches a release of this engine and
  of the launcher and puts them in the mod's `engine` and `launcher` folders, and the archives it fetches are the Windows
  ones. **A Linux player would get a Windows launcher, which does not start, and the mod's Windows engine** - which a
  Linux launcher of their own now passes over, saying so, playing the mod on its own engine where the versions agree
  and refusing it otherwise. **So a Linux player of BlackICE 16 takes the Linux archive of the engine release the mod
  names** (`OpenHOI3-linux-<x>.tar.gz`, section 7), whose launcher's own engine is that version; not tried. For the mod
  to bring a Linux engine itself wants one of the ways above, and BlackICE's installer (`installer/fetchEngine.py`)
  fetching what it chooses; the installer itself is a Windows program, though an archive any unzip opens. Nothing of this changes BlackICE on Windows, and nothing has to change in BlackICE for Linux before 16.
- *A game between a Windows and a Linux machine* has not been tried, with BlackICE or without (section 8).

## 7. Continuous integration

**The Linux build is a job of the one pipeline**, `.github/workflows/build.yml` (`launcher.md`, section 7.1), beside the
Windows job and started with it: by a push to `main`, by a tag `v<x>`, or by hand. On an Ubuntu runner it builds the
interpreters with the runner's gcc, runs every test, fetches Breitkopf Fraktur on the terms the Windows job does, and
packs with `tools/build_release.sh`:

| archive | holds |
| --- | --- |
| `OpenHOI3-linux-<x>.tar.gz` | a folder `OpenHOI3` with the launcher and the engine as its own: what a player unpacks, starting `OpenHOI3/OpenHOI3.Launcher` |
| `OpenHOI3-engine-linux-<x>.tar.gz` | the engine alone, `engine.txt` at its root |
| `OpenHOI3-launcher-linux-<x>.tar.gz` | the launcher alone |

`<x>` is the release's number, or `latest` for the rolling build, as the Windows archives are named. They are `.tar.gz`,
which keeps the programs executable as a zip does not. **Each is published with the Windows archives, in the one
release** - a tag's, or `latest` - and listed in its `SHA256SUMS.txt` after them; a run started by hand publishes
nothing and keeps them with the run for 14 days, which is how a fork makes a Linux build of its own. A release is
published only where both systems were built, so a change that breaks the Linux build holds back the Windows one
too. The pipeline runs on a push to `main` and on a tag, not on a pull request, so a change is built on either system
only once it is taken.

It was a workflow of its own until releases took the Linux build in, `linux.yml`, run only by hand and publishing
nothing: what it made was to be had from the run's page alone, for 14 days.

## 8. Not done, and not checked

- **A game between a Windows and a Linux machine, and a replay recorded on one and played on the other**, not tried.
  What could part them, read from the code: Linux running .NET 9 where Windows runs 8 (section 2); the C library's
  `exp`, `log` and `atan2`, reached by the event chance (`CEventChance`), the weather's fronts (`CMapGraph`) and an air
  mission's cone (`CAirArea`), and by LuaJIT's `math.sin` and the like, which glibc and Microsoft's C runtime may answer
  differently in a last bit - each result rounded to a float before it is compared, so a difference would be rare; and
  a Lua script's `os.time` or `os.clock`. A machine that replays or follows another's game plays back the AI's choices
  and does not make them again, so the AI's own figures part nothing. `OpenHOI3.SaveCheck headless <install> <date> hash
  seed=7` on both, line for line, is the test.
- **macOS**: `native/build.sh`, `CLuaLibrary`, `CPathCase` and the Steam search know of it; nothing was built or run.
- **arm64 Linux**: `native/build.sh` builds LuaJIT for it; nothing else was tried.
- **`os.execute`** runs a script's line through `/bin/sh`, where the original's ran it through `cmd`: a mod's Windows
  command does not do on Linux what it does on Windows (BlackICE's statistics, section 6).
- **How a mod ships an engine for Linux** - section 6.
- **A published Linux build played**: the pipeline builds, packs and publishes it (section 7), and its archives were
  looked into - the programs executable, `engine.txt` at the engine's root - but none was unpacked on a Linux machine
  and started. The build that was played (section 1) was made on that machine.
- **A numbered release whose Linux build the pipeline made**: `latest` has the three archives. The release `v1.0.0`
  was published before the Linux job, and holds `OpenHOI3-linux-1.0.0.tar.gz` alone, added by hand from a run of its
  tag: the launcher with its engine, which says `openhoi3-1.0.0` as the Windows build does, built without Breitkopf
  Fraktur.

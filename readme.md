# OpenHOI3

![OpenHOI3 - a new engine for Hearts of Iron 3. HMS Repulse leading a line of Royal Navy capital ships, late 1920s, coloured as at sunset](tools/icon/banner.png)

**An open-source engine for Hearts of Iron 3: Their Finest Hour.** Point it at an install of the
game and it plays that game - its content and its mods as they are written, by the original's own
rules - on new technology: Godot 4 and C#.

OpenHOI3 is a reimplementation of what the original engine *does*, not of how its executable is
built. The rules of the simulation follow the original as closely as they can be read and checked;
the engine, the rendering and every line of code are new. You need your own copy of the game: no
game assets or data files are included here.

## Why

Hearts of Iron 3 has years of modding behind it, all written in its own language: Clausewitz
script, data files, `.gui` interface files and Lua. The largest mods rewrite nearly all of it -
BlackICE changes every one of the 33 interface files it shares with Their Finest Hour and adds 20 of
its own. A new game that asked for all of that to be redone in a new format would start with no
content and no modders. So OpenHOI3 reads an install **as it is**:

- **Script is loaded natively.** Events, decisions, triggers, effects, technologies, units, laws,
  ministers and history are read in the original's syntax with the original's keywords, so a mod's
  file is a valid file here. Where it can be stricter than the original it is: a key nothing
  recognises is reported, where the original drops it without a word.
- **The interface is built from the original's `.gui` and `.gfx` files**, laid out by our own runtime
  on a canvas that scales to any screen.
- **The AI is the install's own Lua**, run on LuaJIT's interpreter set to answer as the original's
  Lua 5.1.4 does - the original's own interpreter is built too, behind a switch - with the classes the
  original hands its scripts.
- **The map is drawn through the install's own effect files**, translated to Godot shaders as they
  load, so a mod that changes a shader changes the picture.
- **Saves are the original's `.hoi3` format**, read and written.

## Status

**In development, with early builds published.** The
[releases page](https://github.com/Dsafe1/OpenHOI3/releases) has a numbered build for each version and
one called `latest`, made again from the main branch at every change. A large part of the game is
built and can be played from the main menu: the map and its map modes, the economy, production and
research, units and their movement, land, naval and air combat, supply and convoys, leaders, events
and decisions, diplomacy, trade, war and peace, factions, politics, espionage, occupation and revolts,
weather, the AI of every country nobody plays, saving and loading, replays of a whole game,
multiplayer over the network, and most of the original's screens. Expect rough edges and missing
pieces. What changes from one release to the next is in [`changelog.md`](changelog.md).

Wherever the original can be checked, it is checked: a tool loads an install and sets what OpenHOI3
computes beside savegames the original wrote, field by field - start-date ownership, technology,
orders of battle, supply, convoys, the AI's strategies and theatres, and more. Nearly 3,900 unit
tests cover the parsing, the rules and the interface's text.

What is deliberately different from the original is listed in
[`docs/compatibility.md`](docs/compatibility.md). Faults of the original are kept so that it plays
the same. **An enhanced mode mends some of them**: a mod turns it on with a file of its own,
`common/openhoi_enhanced.txt`, and a game made without one is the faithful game.
It also holds what goes beyond the original: an in-game Wiki of the playthrough, replays of a whole
game, more map modes, a search for leaders, tooltips that show how a cost was worked out, windows a
mod draws itself. [`docs/enhanced-features.md`](docs/enhanced-features.md) lists everything an
enhanced game has, how a player reaches it and what a mod supplies for it;
[`docs/enhanced.md`](docs/enhanced.md) lists the faults and what is planned.

**The base game came first; mods are being played now.** A mod is laid over the install as the
original lays it, and several may be played together. BlackICE, the largest, is played on it in
test games, and its next version is made for both engines - the original, and this one in the
enhanced mode ([`docs/blackice.md`](docs/blackice.md)). Expect a mod to show more missing pieces than
the base game does.

## What you need

- **Hearts of Iron 3: Their Finest Hour**, a legitimate copy, installed.
- **Windows 10 or later, 64-bit**, or **Linux, x86-64**. It is developed and tested on Windows; on Linux it
  builds and plays from source, with no standalone build yet (below). The Lua interpreter is built with the
  Visual Studio C++ tools on Windows and with the system's C compiler on Linux. Windows 7 and 8 cannot start it - the Godot 4.7 it runs on needs Windows 8.1's
  system libraries - and .NET 8 does not support 8.1 either. Any graphics card with Direct3D 12, Vulkan or OpenGL 3.3
  will do - Godot tries them in that order, and over Direct3D 11 as a last resort.
- To build it: **Godot 4.7.1 .NET** (the plain build cannot run C#), the **.NET SDK 9.x** and the
  **Visual Studio C++ build tools** - on Linux a C compiler (`gcc` or `clang`) and `bash` in their place. The projects
  target `net8.0`, which an SDK 9 builds fine, and they run on .NET 9 where no .NET 8 is installed.

## Building and running

```sh
dotnet build OpenHOI3.sln          # the game, the libraries and the tools
dotnet test tests/OpenHOI3.Tests   # the tests
```

**The install is found, not configured.** Put a `Hearts of Iron 3` folder holding the game beside
this repository, or a few levels above it; a folder is accepted only if the game's content is beside
the executable. On Linux the Steam libraries are searched after that, so a copy Steam installed is found where it is.

### On Linux

The Windows game, installed by Steam (which runs it there through Proton), is the install; it is found in Steam's
library where it is. **A published build is played without building anything**: `OpenHOI3-linux-<x>.tar.gz` on the
releases page, unpacked anywhere, and `OpenHOI3/OpenHOI3.Launcher` started. To build it yourself, get the [Godot 4.7.1 .NET build for Linux](https://godotengine.org/download/archive/4.7.1-stable/),
the .NET SDK 9 (`dotnet-sdk-9.0` on Arch, Ubuntu and Fedora), the .NET 8 runtime where the distribution has it, and a
C compiler, then:

```sh
dotnet build OpenHOI3.sln                    # builds the two Lua interpreters with native/build.sh too
<godot> --headless --path . --import         # once, in a fresh checkout
<godot> --path .                             # the main menu; --path . -- --country=GER plays Germany at once
```

The player's folder is the one the original keeps under Proton, so the two share their settings and saves. A standalone
build and the launcher are made by `tools/build_engine.sh`, `tools/build_launcher.sh` and `tools/build_both.sh`.
[`docs/linux.md`](docs/linux.md) has the whole of it: what was checked, every change made for Linux and why, and what
it means for a mod that ships an engine.

From VS Code, `F5` offers *Play OpenHOI3*, which comes up on the main menu, *Play OpenHOI3 (fast)*,
which is built optimised and the one to judge speed by, *Play OpenHOI3 (choose country)*, *Play
OpenHOI3 (mod)*, *Play OpenHOI3 (ask for arguments)*, *Play OpenHOI3 (headless)* and *Open Godot
Editor*. Set the path of the Godot executable in the `godotTools.editorPath.godot4` setting, in
`.vscode/settings.json` (git-ignored) or your user settings. The developer switches are listed above
`RunDeveloperArguments` in [`src/CSession.cs`](src/CSession.cs).

**Builds are published on GitHub**, for Windows and for Linux: a numbered release for each tag `v<x>`, and one called
`latest` that is made again from the main branch at every change
([`.github/workflows/build.yml`](.github/workflows/build.yml)).

**A standalone build** is made by [`tools/build_engine.ps1`](tools/build_engine.ps1) into `export/OpenHOI3/`
(on Linux [`tools/build_engine.sh`](tools/build_engine.sh)). It
needs the Godot 4.7.1 .NET export templates, which [`tools/fetch_godot.ps1`](tools/fetch_godot.ps1)
fetches with the editor. An exported build plays the install it is placed in: copy the folder's
contents beside `hoi3_tfh.exe`.

**The launcher** is built by [`tools/build_launcher.ps1`](tools/build_launcher.ps1) into
`export/Launcher/`, and [`tools/build_both.ps1`](tools/build_both.ps1) builds both and puts the
standalone build in the launcher's `engine` folder. Put that folder anywhere: it
finds the install, or asks for it, lists the mods to tick and starts the engine each choice is played
on, a mod's own where it ships one. [`docs/launcher.md`](docs/launcher.md) has the details.

**One typeface is downloaded rather than kept here**, because its licence does not allow it to be
published: Breitkopf Fraktur. [`fonts/readme.md`](fonts/readme.md) says where to get it; without it,
the names it is used for are drawn in Liberation Sans.

**Logs** go where the original's do: the `logs` folder of the player's folder,
`Documents\Paradox Interactive\Hearts of Iron III`, or with a mod the mod's own folder below it.
`openhoi3.log` is the run's, with the four runs before it kept; `openhoi3_validation.log` lists every
fault found in the install's or a mod's own files; and an unhandled exception is written to a
`crash-<time>.log` beside them ([`docs/mechanics/logs.md`](docs/mechanics/logs.md)).

### Mods

A mod is laid over the install as the original lays it. The launcher lists the mods of `tfh/mod` to
tick; several may be played together, each in front of what it depends on, so a submod is a `.mod`
file of its own that names its mod under `dependencies`. From a command line a mod is found by the
name of its `.mod` file: `--mod=<name>`, or the original launcher's `-mod=mod/<file>.mod`. A mod
shipped only as an `archive` is not read yet. The savegame tool takes `mod=<name>` too, and its
`modsurvey` command lists everything a mod asks for that OpenHOI3 does not answer yet.
[`docs/mechanics/mods.md`](docs/mechanics/mods.md) has the details.

In an enhanced game a mod may also add windows of its own, each page a Lua file drawn with Dear ImGui
([`docs/mechanics/modwindows.md`](docs/mechanics/modwindows.md)).

### Checking against the original

[`tools/OpenHOI3.SaveCheck`](tools/OpenHOI3.SaveCheck) loads an install and compares what the
libraries compute with savegames the original wrote:

```sh
dotnet run --project tools/OpenHOI3.SaveCheck -- "<install folder>" "<start-date savegame>.hoi3"
```

It has many more commands - the load and write of a save, the supply network, the AI's strategy, a
whole game run headless, replays and their checks. [`docs/savecheck.md`](docs/savecheck.md) lists each of them and
what it should report.

## How it is made

**From the original's behaviour, never from its code.** What the original computes - its formulas,
orderings, rounding, caps and tie-breaks - comes from
[hoi3-reversing](https://github.com/Dsafe1/hoi3-reversing), a separate repository of research into
the game. Each system here gets a written specification first, in
[`docs/mechanics/`](docs/mechanics/): what the original computes and how sure that is, citing the
research it came from. No address, offset or byte of the original's executable is used in this
repository.

A few rules hold throughout:

- **Fixed-point numbers.** Values are held in thousandths, as the original stores them, so that the
  simulation is deterministic and rounds the way the original does. There is no `float` or `double`
  in the game state.
- **Every change to the game state is a command.** Nothing changes the simulation directly, which is
  what lets a game be recorded and replayed, and shared between players in multiplayer.
- **The simulation has no engine in it.** The libraries under `lib/` do not reference Godot, and the
  simulation references nothing at all, so it runs headless and under test.
- **Check against a savegame.** A rule that reproduces the original's save to the thousandth is worth
  more than one that reads well.

### The interface

The original's `.gui` files give every element a pixel size, a pixel position and an *orientation* -
which corner or centre of its parent the position is measured from. So they already adapt to a
screen's shape; what they cannot adapt to is its density. OpenHOI3 adds exactly that: a pixel in a
`.gui` file is a unit on a 1920 x 1080 canvas that is scaled to the screen, and an orientation
becomes an anchor. Nothing is rewritten on disk, so a mod's interface files work unchanged.

**Element names are the contract.** A `.gui` file is layout only; what a window *does* was in the
original's executable, bound to elements by name. Each screen here finds its elements by the names
the original used, so a mod that restyles a window keeps working, and one that renames an element
breaks as it would in the original.

**Text is drawn afresh.** The original's small fonts are textures of glyphs a dozen pixels high,
which cannot be scaled into anything readable. Each font descriptor names the typeface its glyphs
were made from, and a free typeface that stands for it is drawn as outlines, at the size that makes
text as wide as the original's. Those typefaces ship in [`fonts/`](fonts/) with their licences, and
nothing is taken from the machine the game runs on. A mod can supply its own by placing a `.ttf` of
the font's name beside its descriptor. Large fonts - the names on the map, a mod's display faces -
are drawn from their own glyphs, made into distance fields as they load.

Scaling cannot add detail to a bitmap, so icons soften when enlarged. The runtime works in ratios of
a texture rather than its pixel counts so that a mod can supply a sharper file, but how a texture
says the size it was designed at is not decided yet.

## Contributing

The documents a contributor needs:

| | |
| --- | --- |
| [`docs/mechanics/`](docs/mechanics/) | one specification per system |
| [`docs/compatibility.md`](docs/compatibility.md) | where a valid file of the original's is treated differently on purpose |
| [`docs/enhanced-features.md`](docs/enhanced-features.md) | everything an enhanced game has that is built: what the player sees, the fixes, the choices, and what a mod supplies for each |
| [`docs/enhanced.md`](docs/enhanced.md) | faults of the original kept as they are, the enhanced mode that mends some of them, and what is planned for it |
| [`docs/blackice.md`](docs/blackice.md) | how the enhanced mode reaches BlackICE: the plan, step by step, and what of it is built |
| [`docs/mapinspector.md`](docs/mapinspector.md) | the map inspector, for mapmakers: what a mod's map files say of a province, and what looks wrong in them |
| [`docs/mapeditor.md`](docs/mapeditor.md) | the map editor in it: painting terrain and climate, moving points, mending wrong weather |
| [`docs/mapshapes.md`](docs/mapshapes.md) | province shapes in it: borders, the coast, provinces split and merged |
| [`docs/maprivers.md`](docs/maprivers.md) | rivers in it, and what is a river crossing, a strait or a canal |
| [`docs/launcher.md`](docs/launcher.md) | the launcher, how a mod names its engine, releases and the pipeline that builds them |
| [`docs/multiplayer.md`](docs/multiplayer.md) | playing one game on several machines |
| [`docs/replay.md`](docs/replay.md) | recording a game and playing it back, and the state's hash |
| [`docs/performance.md`](docs/performance.md) | where the time goes, and what would make it faster |
| [`docs/layout.md`](docs/layout.md) | every folder and what it is for |
| [`docs/linux.md`](docs/linux.md) | building and playing on Linux, every change made for it, and what is not done |
| [`docs/worklist.md`](docs/worklist.md) | the working notes: the staged plan, what is next, and what was left |
| [`docs/built.md`](docs/built.md) | what is built, in the order it was built, and how each piece was checked |
| [`docs/savecheck.md`](docs/savecheck.md) | every command of the savegame tool and what it gave |
| [`CLAUDE.md`](CLAUDE.md) | the project's conventions in full, written for the AI agents that do much of the work and as true for anyone else |

The conventions in brief: every type in its own file, named after it; every file in the folder of its
subject, which is its namespace; nothing under `lib/` references Godot; a specification before each
system; and no game asset or data file is ever committed - not a texture, not a savegame, not a test
fixture taken from an install.

## Credits

OpenHOI3 was started in 2021 by [Dozed12](https://github.com/Dozed12) as a Unity project, and was
rebuilt on Godot from 2026.

- [Godot Engine](https://godotengine.org/) 4, under the MIT licence.
- [Avalonia](https://avaloniaui.net/), which the launcher is made with, under the MIT licence.
- [Dear ImGui](https://github.com/ocornut/imgui), through
  [imgui-godot](https://github.com/pkdawson/imgui-godot) in [`addons/imgui-godot`](addons/imgui-godot)
  and ImGui.NET, all under the MIT licence
  ([`addons/imgui-godot/LICENSE.txt`](addons/imgui-godot/LICENSE.txt)).
- [LuaJIT](https://luajit.org/) 2.1, in [`native/luajit`](native/luajit), under the MIT licence
  ([`native/luajit/COPYRIGHT`](native/luajit/COPYRIGHT)).
- [Lua](https://www.lua.org/) 5.1.4, in [`native/lua`](native/lua), under the MIT licence
  ([`native/lua/COPYRIGHT`](native/lua/COPYRIGHT)).
- The typefaces in [`fonts/`](fonts/), each under its own licence, listed in
  [`fonts/readme.md`](fonts/readme.md).
- The icon and the picture above are made from a public-domain photograph of HMS *Repulse*
  ([`tools/icon/readme.md`](tools/icon/readme.md)).

## Licence

OpenHOI3 is free software under the **GNU General Public License, version 3** - see
[`LICENSE`](LICENSE). The third-party parts listed above keep their own licences.

OpenHOI3 is not affiliated with or endorsed by Paradox Interactive. Hearts of Iron and Their Finest
Hour are trademarks of Paradox Interactive AB. No content of the original game is distributed here;
playing OpenHOI3 needs a legitimate copy of the game.

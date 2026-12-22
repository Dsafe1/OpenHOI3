# OpenHOI3: the rewrite

*These rules are for `OpenHOI3/`. Opened from the `workspaces/hoi3` root, all four of these
files arrive at once - apply each to its own folder.*

**OpenHOI3**: a drop-in engine replacement for Hearts of Iron 3: Their Finest Hour - pointed
at an install, it plays that game, its content and its mods as they are written, by the
original's own rules, on new technology. Godot **4.7.1 .NET/mono** and C#.

**It reimplements what `hoi3_tfh.exe` does, not how it is built.** The rules
of the simulation follow the original as closely as they can be read and checked; the
engine, the rendering and every line of code are our own, and no address, offset or byte of
the original's binary comes here (*What this repository may not do*). What is read from an
install is the **language its content is written in** - script, data files, interface files -
because that is where the modding knowledge is. `readme.md` sets that goal out for players and
contributors.

**This has turned twice.** At first the rule was our own formats throughout, fed by a
one-way converter; and for a while after that this file and the readme said "in the spirit of the
original" and "not a reimplementation". The repository's history has both stances everywhere;
neither is the one to apply.

## Where things stand, and where that is written

The base game plays from the main menu to the end date, alone or between machines, every
country nobody plays run by the install's Lua and the engine's AI; BlackICE loads over it, and
an enhanced mode holds what goes beyond the original.

| | |
| --- | --- |
| `docs/worklist.md` | the staged plan, *Next up* and *Loose ends*. **A working session starts here** |
| `docs/built.md` | what is built, in the order it was built, with the spec of each - and the diary of how each was read, checked and reviewed |
| `docs/mechanics/*.md` | a spec for each system: formulas, orderings, what was checked and what is not established |
| `docs/savecheck.md` | every command of the savegame tool, what it covers and what it gave |
| `docs/compatibility.md` | every deliberate departure from the original |
| `docs/enhanced-features.md` | everything an enhanced game has that is built, for a player and a modder to look up: what is on screen, the fixes, the choices, what a mod supplies |
| `changelog.md` | what changes from one release to the next, for players and modders, in the Keep a Changelog form |
| `docs/enhanced.md`, `docs/blackice.md` | the enhanced mode, the faults of the original kept for it, and BlackICE's release on it |
| `docs/layout.md` | the folders and what each is for |
| `docs/replay.md`, `docs/multiplayer.md`, `docs/launcher.md`, `docs/performance.md`, `docs/mapinspector.md`, `docs/mapeditor.md`, `docs/mapshapes.md`, `docs/maprivers.md` | those eight |

**This file holds the rules and none of the state.** It was once 195 KB, most of
it lists of what was built and what each check had given, parts of them long overtaken. When
a piece lands, its account goes in its spec, `docs/built.md` and the worklist - not here. A
count of tests, a dated result and "this is not built yet" do not belong in this file.

## Six projects, and which way they may reference

| project | what it is | may reference |
| --- | --- | --- |
| `lib/OpenHOI3.Sim` | the model and the simulation | **nothing** - not Godot, not `Content` |
| `lib/OpenHOI3.Content` | reading an install: the Clausewitz format, layering, localisation, the loaders, the `.gui` declarations | `Sim` |
| `lib/OpenHOI3.Interface` | what the screens show, with no engine: the text of each figure as the original writes it, colour escapes, where an element goes | `Sim`, `Content` |
| `lib/OpenHOI3.Lua` | the install's Lua scripts on LuaJIT's interpreter built from `native/luajit` - or, behind a switch, the original's Lua 5.1.4 from `native/lua` - and the classes they are handed | `Sim`, `Content` |
| `OpenHOI3.csproj`, with `src/` | the Godot client: scenes, drawing, input, texture decoding, typefaces, the live interface | all four |
| `launcher/OpenHOI3.Launcher` | the launcher, in Avalonia: lists the mods and starts the engine a choice is played on - what it decides is `Content/Launch`, under test | `Sim`, `Content` - **not Godot, and never an engine at run time**: it speaks to one by `CLaunchContract`'s command line alone |

**Nothing under `lib/` may reference Godot** - not for a `Color`, not for a log call. That is
the whole point of the split, and one `using Godot;` there undoes it: the tests stop being a
plain .NET run. `CColor` and `System.Numerics.Vector2` stand in for the engine's value types,
`src/Gfx/CEngineTypes.cs` converts at the edge, and `CDiagnostics` holds a sink the client
points at Godot's log on startup.

**The simulation asks the Lua through an interface of its own**, `Sim/Ai/IAiScripts`, which
`OpenHOI3.Lua` answers and the caller hands to `CGameStateLoader.LoadStart` - so `Sim` still
references nothing. **Lua code runs only inside a protected call, and a C# function never
raises a Lua error itself** (the trampoline in `native/lua/ohoi` does): a Lua error is a
`longjmp`, and one through a .NET frame is undefined. `native/luajit/build.ps1` and
`native/lua/build.ps1` build the two interpreters with the Visual Studio C++ tools on
`dotnet build`; they are built output and never committed (`docs/mechanics/lua.md`).
**LuaJIT is the default, and `pairs` walks a table in its order, not the original's**:
`OPENHOI3_LUA=5.1.4`, the client's `--lua=5.1.4` or the tool's `lua=5.1.4` runs 5.1.4 instead -
use it for anything set beside a run of the original's (`docs/compatibility.md`, entry 30).

**A screen is two halves.** What it says is a class in `OpenHOI3.Interface` - `CTopBarText` -
tested against the original's own strings; the class in `src/Screens/` finds the elements by
the original's names and sets them. A format or a colour that lives only in the client can
only be checked by looking.

`lib/`, `tests/`, `tools/` and `launcher/` each carry a `.gdignore`, so the editor does not
import their sources or write `.uid` files beside them. The client's project file removes them
from its own compile glob for the matching reason - `Godot.NET.Sdk` would otherwise compile
them twice.

## Settled decisions

Nothing should be designed around these coming back. A decision reversed is in
`docs/compatibility.md`, struck through, and not here.

- **The campaign is the one way into a game: no custom game starts, no isolated scenarios.**
  Nothing reads `scenarios/` (`docs/compatibility.md`, entries 1 and 17). The historical
  bookmarks and the Quick Start panel are built (`docs/mechanics/bookmarks.md`). **The
  defines' `start_date` stays `CGameState.StartDate` at any bookmark** - the clock is the
  bookmark's - so a rule that means "the game's first day" asks the clock, and only the
  technology head start and the date widgets ask the defines' date.
- **An install is read as it is. There is no converter and no format of ours to author in.**
  - *Script is loaded natively* - events, decisions, triggers, effects, technologies, units,
    laws, ministers, history - in the original's syntax with the original's keywords, so a
    mod's file is a valid file here. **Be stricter than the original where possible:** a key
    nothing recognises is reported, where the original drops it silently.
  - **A condition about something the simulation does not hold answers false, an effect on it
    does nothing, and both are reported as unbuilt** - never answered from the history files
    or any other stand-in (decided: that "would just be adding a system that is
    wrong and would be removed later on anyways"). An event that holds only because of one
    fires. Take a keyword off `CUnansweredConditions` or `CUndoneEffects` when its system
    arrives.
  - *Heavy assets get a cached build* into our own formats, rebuilt only when a source file
    changes. **Measure before caching** - the province bitmap was assumed to need it and
    builds in about 120 ms. The cache is derived data: never authored, never committed.
  - *The interface is loaded from the original's `.gui` files* and laid out by our own
    runtime - the next section.
  - *The effect files are translated, never ported by hand.* A mod's `gfx/FX/*.fx` has to
    take effect, so each is read as it is and translated into a Godot shader at load
    (`docs/mechanics/shaders.md`); a look the original gets from an effect file is drawn
    through the translated technique with the inputs the original sets, not a shader of ours.
    A compatibility entry is no substitute (so decided).
- **Their Finest Hour is the reference; a mod is a layer over it** (`docs/mechanics/mods.md`).
  Every check is against the base game's saves first. BlackICE plays here without its DLL, as
  the test of the original's own modding API: **BiceLib's functions are not provided**
  (`docs/compatibility.md`, entry 25). What goes beyond the original - a fix, a define, a
  control of our own - belongs to the **enhanced mode**, a mode of this engine a mod switches
  on with `common/openhoi_enhanced.txt` (`docs/enhanced.md`, `docs/blackice.md`); a faithful
  game is left as the original's. A mod that serves both engines must stay valid in the
  original, so **every file of a mod's meant for this engine is prefixed `openhoi_` or in a
  subfolder `openhoi/`**, which the original never opens, and **a new key in a file the
  original reads is one scalar line, never a block** - an unknown block is read as the
  enclosing object's keys and closes it early (`docs/enhanced.md`, *The shape*;
  `docs/blackice.md`).
- **What the original does not do is added where it is shown, never in what the game holds.**
  The game's own data stays as the original holds it - its tables, names, saves, Lua, what
  goes over the network, the hash - and the new behaviour sits at the edge where it is drawn.
  Ask "what does the original hold here?" before designing, and offer that design first: its
  failures are visible and cosmetic, where a change to the held data fails silently in the
  save and the hash. Chinese text is the worked example - the bytes kept exactly as they are
  everywhere and read as characters only where drawn, after two reworks that converted them
  at load (`docs/mechanics/localisation.md`; `docs/compatibility.md`, entry 47).
- **A new game starts as the original's does, for every country, the player's too**: its laws
  brought forward, its head start in technology bought, the two days run before the first hour
  (`docs/mechanics/tick.md`, section 6; `politics.md`, section 13).
- **The map always shows counters: `alwaysCounters=no` is not supported.** No unit figures, and
  the weather map mode draws only the `_simple` icons (`docs/compatibility.md`, entry 12).
- **The player's settings are the original's `settings.txt` in the Documents folder** - "not
  the one next to the exe" - read, and written in the original's format
  (`docs/mechanics/settings.md`; entry 13). What is this engine's own is kept in
  `openhoi_settings.txt` beside it, never in that file.
- **Fixed-point numbers in the simulation.** Thousandths, as the original stores them, for
  determinism and for rounding the way the original does. No `float` or `double` in game
  state. The original's second kind, with 15 binary places, for shares of IC and leadership,
  is `CFixed15`; a rule worked out in one kind is never computed in the other
  (`docs/mechanics/numbers.md`).
- **Every change to the game state is a command.** Nothing mutates the simulation directly;
  that is what makes a run replayable and shareable between machines.
- **The AI changes the game only by commands, and its steps are marked.** Every step of the
  AI's in the hour and the day runs through `CTick.AiStep`; a decision of the AI's that one of
  the game's own passes calls - or a command's `Execute` - goes through
  `CReplay.RunCalledStep`. A replay and a machine following another's game run none of them
  and play back what each posted, drew and numbered, so **a step that changes the game any
  other way parts the two** (`docs/replay.md`, section 3; `CGameState.DoInStep` for what must
  be done at once). **Scripts run side by side may only read the state and post**: what one
  reads that is made on first use has to be made before they run, and nothing it calls may
  change the state. The AI's choices are drawn on the game's own generators, never a fresh one
  seeded by the clock (entry 11).
- **A game is an object, not the process.** No static game state anywhere under `lib/`; the
  client creates a session, owns it, and can destroy it and create another - what "new game",
  "load" and "exit to menu" each need.
- **The client's hours run beside the frame, and nothing reads the game while they do**
  (`docs/mechanics/tick.md`, section 2). After a frame is drawn the hours due start on a
  worker (`CSimulation.BeginAdvance`), and until the first frame after they are done
  (`Collect`) the HUD and the tooltips are not processed, the map's layers keep what they drew
  (`CHeldRedraw`), the map moves only its camera (`CMapView.GameBusy`), every event but the
  camera's is held (`CSession._Input`), and the state's events reach the screens through
  `CSimulation.OnMain`. So **a new node that reads the game goes under the HUD, or asks
  `CSession.GameBusy`; a handler of a state event shows what it made through `OnMain`; and a
  map layer that reads the game as it draws asks for redraws through its `CHeldRedraw`** -
  anything else reads the game as the worker changes it, a crash that comes and goes. At the
  top speed the worker runs hours back to back, stopping after an hour that turns a day, ends
  the game or tells through `OnMain` with `mayStopTheClock` - so **a handler that may pause
  the game passes it**, or the clock stops some hours late.
- **A mechanics spec before each system.** The findings mix formulas with addresses, so
  coding straight from one leaks offsets into this repository. Write the spec first -
  formulas, ordering, rounding, caps, no addresses - citing the findings file it came from.
  **Mark where each figure and rule lives**: `[exe]` where it is compiled into the original,
  or what a mod changes it by - `[defines]` with the define's name, `[mod]` with the file,
  `[gui]`, `[settings]`, the Lua. The same in a report to the user: what a modder can change
  from script and what needs the engine is the first thing asked of any mechanic. Where the
  reading does not say which, say so rather than guess.
- **No game assets or data files are redistributed here.** A hard rule: do not commit
  anything extracted from an install, including the cached build's output, test fixtures
  lifted from it, a savegame or anything from one, or a texture "just for a screenshot".

## What looks wrong and is the original's is kept

**One rule for every system.** Much of the simulation is written to do what the original
does step for step, its oddities with it: the order a sort leaves equal entries in, the order
rolls are made in, a figure tested by today where its neighbour is tested by yesterday, a
rule that does nothing, a slip in a comparison, a name matched with case where a keyword is
not. What a player sees and what a save check reproduces hang on exactly those, so **do not
tidy them**.

- Each spec lists its own, under a heading such as *What looks wrong and is built so*.
  **Read that list before changing anything in a system that looks like a mistake.**
- A fault of the original is **built as it is and given a line in `docs/enhanced.md`**; it
  is fixed only on the user's word, and then as a fix of the enhanced mode or as a departure
  with an entry in `docs/compatibility.md`.
- Where the original sorts with `std::sort` and the order of equals shows, use `CStdSort`,
  the original runtime's own sort copied step for step.
- When something on screen is a unit or two from the original, **measure a screenshot
  against the art and read the routine**; guesses fitted to the art have been wrong more than
  once and "confirmed" by coincidence.

## The interface: the original's files, on a scalable canvas

The `.gui` files are neither discarded nor translated once on disk, because mods ship their
own. `docs/mechanics/interface.md` is the spec; `lib/OpenHOI3.Content/Gui` reads the files,
`src/Gui` builds the elements, `src/Screens` holds the screens, each with a spec of its own.

- **The files do not assume a screen size.** Every element has a pixel size, a pixel position
  and an `orientation` naming the corner or centre of its parent the position is measured
  from. Nothing in the files is tied to 1920 x 1080.
- **The runtime adds scaling and nothing else.** A `.gui` pixel is one unit on a canvas 1080
  high, an orientation becomes an anchor, and the canvas is scaled to the screen
  (`project.godot`: `canvas_items` stretch, `expand` aspect); the player's interface scale
  multiplies that (`gameoptions.md`, section 3), and an element a mod lists under
  `openhoi_unscaled` keeps its size (`interface.md`, section 9). Do not rewrite positions per
  resolution and do not bake a scaled copy. The map is not interface and is not scaled.
- **Element names are the contract.** A `.gui` file is layout only; what a window does was in
  the executable, bound to elements by name. Each screen finds its elements by the original's
  names, so a mod that restyles a window keeps working and one that renames an element breaks
  as it would in the original. No `.gui` file sets a tooltip of its own: every tooltip is a
  screen's code, chosen by the element's name (`tooltips.md`).
- **A control of this engine's own is declared by a mod's interface files, never made by the
  engine** (the user's word): a window named `openhoi_...` that
  the engine makes as a part of the original's, its elements found by name, its words the
  mod's localisation - the engine words nothing. Such files live in `interface/openhoi/` and
  `localisation/openhoi/`, which the original never opens. With nothing declared, the
  original's own element stays; where it stands for something not supported it is greyed with
  a tooltip of ours saying so.
- **The unit counters are not interface elements**: they are declared in an `objectTypes`
  block of a `.gfx` file and drawn on the map (`mapunits.md`).
- **The original's small bitmap fonts are not drawn.** Glyphs a dozen pixels high cannot be
  enlarged into anything readable. A font is still *named* exactly as the files name it, and
  its `.fnt` is still read - for the typeface its `info` line names, how wide its characters
  came out and the height of a line - and the typeface is drawn as outlines at the size that
  reproduces those widths. A `.ttf` or `.otf` of the font's name beside the descriptor is
  used first, which is how a mod supplies one and stays valid in the original. **A font whose
  capital H stands 38 pixels or more** is drawn from its own glyphs as distance fields
  (so decided). Do not bring a small font's glyph textures back, and do not size text
  from a descriptor's `size` figure. `interface.md`, section 6.
- **Typefaces are shipped, and nothing is taken from the machine.** No `SystemFont`, no
  lookup of an installed font by name, `allow_system_fallback` off on every typeface.
  **A font goes in `fonts/` only with its licence text beside it and a row in
  `fonts/readme.md`**, and never one extracted from an install or copied from a system folder.
- **Bitmaps do not gain detail, so a texture may be supplied at any resolution.** The
  runtime should work in ratios of the texture, not its pixel counts; a sprite sheet's frame
  is its width over `noOfFrames`. **Not decided**: what says the size a replacement texture
  was designed at - today an icon or a button is the pixel size of whatever texture loaded
  (the worklist's *Loose ends*).
- **Check a screen with `--click`, which sends the mouse's own events, before calling it
  working.** Scripted checks that opened and filled windows by name once passed seven buttons
  that could not be pressed. Its steps are documented above `RunDeveloperArguments` in
  `src/CSession.cs`; run a control beside every check.

## What this repository may not do

    the fact base    depends on nothing
    OpenHOI3         depends on the fact base - PROSE ONLY
    OpenHOI3         never depends on BiceLib

- **No build-specific offsets, addresses or vftable indices** - in code, comments or specs.
  What this project needs from the reverse engineering is **mechanics** - formulas,
  orderings, rounding, caps, tie-breaks - which are build-independent and live in the prose.
  Name the function, not where it is; a vftable slot by the name the record gives it, a field
  in words. They creep in when a reading is transcribed - a struct offset, an address range,
  a slot's number - so **at the end of every piece of work** grep `lib src tools tests docs
  readme.md` for `\+0x`, `0x[0-9A-F]{4,}` and `slot [0-9]` (a mask such as `0x7FFF` or a
  generator's constant is arithmetic and stays).
- **Never read anything out of BiceLib.** Its headers are full of exactly those offsets, and
  "the DLL already worked this out" is the tempting shortcut that imports them.
- **There is no Ghidra tooling here.** There is one toolchain and it lives in the fact base.

## Where knowledge about the original comes from

`GitHub/hoi3-reversing`, normally checked out beside this repository: the
`findings/FINDINGS-*.md` write-ups, `CLASSES.md` and `TRAPS.md`. Cite a findings file with the
`reversing/` prefix on the front - the fact base's logical name; its `checkrefs.py` verifies
those references from the other side, including the ones written here.

**When a spec needs something nobody has read, the reading belongs to the fact base, and all
of it.** Read it there, by that repository's rules; write the findings file; **and enter what
was read in its `project.json`**. This project then cites the findings file and takes nothing
but the prose. The record is not optional because the rewrite was the one asking.

**Much of this project does not need the executable at all.** The loaders, the map and the
data model are driven by the original's `.txt` files. The executable is needed where its
behaviour is not inferable from its data: the simulation's formulas, the AI's scoring, the
orderings and caps nothing documents, which script keys exist and what each does, and which
interface elements a screen looks up by name. **The user knows the original**: ask for a
mechanic the fact base lacks, a screenshot or a savegame before guessing.

**The class structure is recoverable in full**: the executable ships complete RTTI, so class
names, inheritance and vftable layout are read exactly, not guessed.
`reversing/ghidra/hoi3_tfh-class-hierarchy.txt` holds the names, generated and never edited.

**The data formats carry a lot of accidental history** - textures named with the wrong
extension, font descriptors that omit a line, a scrollbar read from the bottom. The original
swallows its parse errors, so "it loaded" means nothing; expect the loaders to absorb this and
to report it.

## Building and running

| Tool | Version | Notes |
| --- | --- | --- |
| Godot | **4.7.1 .NET/mono** | the plain build cannot run C# |
| .NET SDK | **9.x** | Godot 4.7.1 refuses to start its build tooling without an SDK matching its host runtime; the project targets `net8.0` |

    dotnet build OpenHOI3.sln
    dotnet test tests/OpenHOI3.Tests

On Linux the same; `docs/linux.md` has the rest.

From VS Code, `F5` offers *Play OpenHOI3*, which comes up on the main menu; a switch that says
what to play - `--country=`, `--load=` or `--replay=` - starts that game at once. *Play
OpenHOI3 (mod)* lays a mod over the install by the name of its `.mod` file (`--mod=`), *(ask
for arguments)* takes the developer switches in one box, and there are *(choose country)*,
*(headless)* and *Open Godot Editor*. The switches are listed above `RunDeveloperArguments`
in `src/CSession.cs`. **Speed is judged in *Play OpenHOI3 (fast)***, optimised code without
the debugger (`-p:OpenHOI3Fast=true`); a figure of speed from the others says little. A
figure set beside the original's is taken **on an export**, which is what a player runs, and
names the build it came from: until 2026-12-06 every export ran its four libraries
unoptimised, which read as the engine being slower than it is (`docs/performance.md`; an
assembly's own `DebuggableAttribute` says whether it was optimised). The
Godot executable's path comes from `godotTools.editorPath.godot4` in `.vscode/settings.json`
(git-ignored).

**The install is found, not configured.** `CDirectorySettings.Discover` walks up from the
project directory looking for a `Hearts of Iron 3` folder, and accepts one only if the
content is beside the executable. The install is reference data: read it, never write to it.

**An export** is `tools/build_both.ps1` - the engine and the launcher under `export/`. One
built from a branch that is not merged stays in that worktree's own `export/`; the main
checkout's holds main's build.

**A scripted run of the client** - `--click=`, `--screenshot=` - has cost runs in each of
these ways, each looking like a result until a control showed the test was dead:

- The engine's switches go **after a bare `--`** on Godot's command line; before it, none is
  taken and the client sits on the main menu. `--click=` steps are separated by `;`. From
  PowerShell's `Start-Process`, quote each argument, or a save path is cut at its first space.
- **`-userdir=` is cut at every `-`** on the line, as the original cuts its own: give it a
  folder whose path holds no dash, and put it first, before a `--path` to a worktree named
  `OpenHOI3-<topic>` gets glued onto it (`docs/mechanics/mods.md`).
- **A player's folder of the run's own has no `settings.txt`**, so the game plays at its
  default volumes. Copy the player's own in first - into the folder of every mod the run plays
  that has a `user_dir`, and for several mods into the joined folder too
  (`<user_dir>_<user_dir>`, the dependency first), which is where the run then writes.
- **Dear ImGui keeps its `imgui.ini` in Godot's `user://`**, whatever `-userdir=` says: a run
  that shows or moves the Wiki, a mod's window or the AI debugger reads and rewrites the
  player's own. Point `APPDATA` at a scratch folder for such a run (`docs/aidebug.md`).
- **A new worktree has no `.godot`, and none of the git-ignored files**: import it with
  `Start-Process -Wait` and check the fonts' `.fontdata` came out (a plain call has returned
  early and imported nothing - a top bar with no text), and copy `fonts/BreitkopfFraktur.ttf`
  (`fonts/readme.md`) and any local `override.cfg` across from the main checkout. Never commit
  either.
- **A mod's working copy is not what `--mod=` plays** where the install holds a copy of it:
  give the run a player's folder (`-userdir=`) whose `mod/` holds a descriptor naming the
  checkout by its full `path`, which the descriptor's reader takes as it is
  (`docs/savecheck.md`, `userdir=`). Never write into the install for a run.

## Always

- **Never commit unless asked.** A commit message is a **subject of at most 72 characters**
  that begins with the area and says what changed for the player or the modder. Where one
  commit holds several changes, a blank line and **one short bullet for each** - what changed
  and why, in plain English, a line or two, never a paragraph and never what the spec already
  says at length. **No attribution trailer** - no `Co-Authored-By`, no "Generated with" -
  whatever a tool adds by default.
- **Always build an export after finishing a feature** (the user's word): `tools/build_both.ps1`, in the
  worktree the feature was built in, started once to see that it runs - without being asked for it.
- **Always start a test game in the background, and without a console** (the user's word): the user is at the
  same machine. Godot's windowed program, never the `_console` one, which opens a console window of its own - its output
  redirected to files by `Start-Process` all the same; `window/size/no_focus=true` in the worktree's own `override.cfg`,
  and for an export in one beside a scratch copy of it, so that the window takes no focus; and the window sent behind the
  others as it appears.
- **Undo a probe by reversing the edit, never by `git checkout`, `restore` or `reset`.** Files
  here routinely carry days of uncommitted work; a checkout to drop a one-line probe once put a
  file back to its commit of two days before, and it had to be rebuilt from a transcript. Plan
  the reverse edit before making the probe, and look at `git diff --stat` before any git
  command that touches the working tree.
- **Work in a worktree of your own, and ask before it goes back to `main`.** Several sessions
  work on this repository at once: `git worktree add -b <topic> ../OpenHOI3-<topic> main`,
  and work there. Merge only on the user's word: rebased onto `main` and fast-forwarded,
  linear commits, never a merge commit. Remove the worktree and its branch once it has landed.
  A new worktree has no `.godot`: import it once before running the client from it.
- **Every class in its own file, named after it** - every top-level type, a small enum or a
  one-line record too, in `lib/`, `src/`, `tools/` and `tests/` alike. A type nested inside
  another stays where it is. A new file under `src/` needs the `.uid` file Godot writes beside
  it: run the editor's import once and add it.
- **And every file in the folder for its subject, which is its namespace**:
  `lib/OpenHOI3.Sim/Units/CUnit.cs` is `OpenHOI3.Sim.Units.CUnit`. A project's root holds only
  what everything else is built on. When a subject has no folder, make one and add it to
  `docs/layout.md`. The tests are in `Sim/`, `Content/` and `Interface/` by the library they
  test.
- **After creating `.cs` files from outside the editor, `touch` the project file that owns
  them**, or VS Code's language server may not notice them while `dotnet build` is clean.
- **A deliberate departure from the original goes in `docs/compatibility.md`, in the session
  it is decided**: who chose, when, what the original does, what a mod loses and what would
  undo it. Not for what is unbuilt (*Loose ends*) or what nobody has read (a spec's *Ours*).
  A reversed decision is struck through, not deleted.
- **Check every addition against a whole game's replay that survives a save and a load.**
  Would a game saved and loaded play on exactly as it would have without the load? State that
  later play hangs on - a figure kept, a countdown, a list, a generator's place - has to be
  in the save or made again from it the same. Where it cannot be, because the save keeps the
  original's keys, say so in the spec and add it to that entry in `docs/enhanced.md`.
- **Check what a change costs in speed before reporting it done** (the user's word), whenever it touches what runs in an
  hour, a day or a frame, or a load. For the simulation: `OpenHOI3.SaveCheck profile <install> 3 warm=1 save=FILE hash`,
  built in Release, the build before the change beside the build with it, **one run at a time and the two in turn, three
  runs of each at the least** - a run beside another measures the other. Take a save where the changed code works hardest
  and one of a late, large war; set side by side the day, the ordinary hour, the hour that turns a day, the garbage made and
  the changed step's own line. Where the change alters how the game plays, also time it switched off, with the hash the
  same as before, or the difference is the other game's and not the code's. For a frame, measure on an export. **A slowdown
  beyond the spread of the runs is mended, or told to the user with its figure and left to them**; the figures go in
  `docs/performance.md`.
- **Check against the savegame.** `tools/OpenHOI3.SaveCheck` sets what the libraries compute
  beside saves the original wrote; a rule that reproduces a save to the thousandth is worth
  more than one that reads well. **After touching a loader, a formula or a pass, run the
  check that covers it** - `docs/savecheck.md` has every command, what it covers and what it
  gave, and is where a new result is written down. The games the checks were run on, and how
  each is made, are in its *The games the checks were run on*; a player's own saves are in
  `Documents\Paradox Interactive\Hearts of Iron III\save games`. Anything that moves from day
  to day is checked against two saves of one game. A formula measured from a save goes in the
  spec marked *measured*, with the figure it reproduced. **A spec does not hang on a save only
  one machine has** (the user's word): it says what the original's own game holds and how that
  game is made - the mod, the start, the country, the lobby's options, what was ordered, the hour
  saved - so that anybody with the original finds the figure again; never a file's name and no
  more. Where it can be, the figures go in a check that needs no save, as `startfigures` does.
  **A mod's save needs `mod=<name>`**
  on every command: without it the save loads against the base game with no error, the mod's
  types left out and plausible figures read - check the tool's `mod:` line.
- **Explain every error a check prints before reporting the work** - also one that main's
  build prints too, and so is not from the change. Fix it apart from the task if it is small
  and in reach; otherwise name its cause. A report that closes on an unexplained error leaves
  the user to chase it.
- **Tests are where a silent misreading gets caught**: a wrong parse produces
  plausible-looking data, not an error. Test what a reader, a rule or a text gives against
  the original's own strings and figures; write fixtures in the files' syntax, never lifted
  from an install.
- **Keep the documents current, in the session the work is done**: the system's spec; the
  worklist's *Next up* and *Loose ends* - what a session with no memory of the last one starts
  from; `docs/built.md` for a piece that lands; `docs/savecheck.md` for a check or its result.
  `readme.md` is the public overview: update it only when what a player or a contributor needs
  to know changes.
- **Whatever an enhanced game gains gets its row in `docs/enhanced-features.md`, in the
  session it is built** (the user's word): a fix, a choice, a window a mod
  declares, a text that switches a line on, a define, a key in a unit's file or a save. That
  page is where a player and a modder find out what the mode gives - what it is, how a player
  reaches it, what the mod supplies; `docs/enhanced.md` keeps the candidates and the decisions.
  `EnhancedFeaturesTests` fails for a fix, a choice, an `openhoi_` name or an `OPENHOI_` key
  the page lacks, and for a row left behind when one is renamed or taken out. **It cannot
  tell whether a row says the right thing, and it does not see a feature that brings no new
  name** - a gesture, a figure added to an existing tooltip - so those are written by hand.
  When a rule changes what it does, change its row too.
- **What a player or a modder would notice gets its line in `changelog.md`, in the session it
  is built** (the user's word), without being asked for it. The file is in the Keep a
  Changelog form: the line goes under *Unreleased*, beneath *Added*, *Changed*, *Deprecated*,
  *Removed*, *Fixed* or *Security*, and **is a bullet of one short sentence, about twelve words
  at most, with no link to the documents** (the user's word) saying what is different for them -
  no bold heading, no second sentence, no sub-bullets.
  Not for a refactoring, a test or a document; and a mend of something *Unreleased* itself
  added gets no line - correct the line that added it. **Until the first release, *Unreleased*
  is that release's own account and is kept short**: a larger feature of the enhanced mode
  joins the list there, and a single fix or choice is covered by the enhanced mode's line. A release is the
  user's to tag; when one is made, *Unreleased* becomes `## [<x>] - <yyyy-mm-dd>` and an empty
  *Unreleased* is opened above it. The tag's build is refused without that heading, and the release's page on GitHub
  carries the section (`docs/launcher.md`, section 7).
- **No date in what you write, unless the point does not make sense without one** (the user's
  word): not in a spec, a document, a comment, a commit message or this file. A rule or a
  decision stands without the day it was made, and "the user's word" needs no day after it. A
  date stays where the form asks for one - a release's heading in `changelog.md`, an entry of
  `docs/compatibility.md` - and where the reader has to know when: a figure that may have
  changed since it was measured, which of two stances is the later.
- **Scripts go in the scratchpad, written with the `Write` tool, not a bash heredoc**:
  heredocs here mangle apostrophes, turn `\Users` into a `\U` escape and have turned every
  `\n` inside C# strings into a real line break. Edit a source file with the `Edit` tool, not
  through an interpreter. **Never name a scratch script after a standard module** - `copy.py`,
  `json.py`, `glob.py`: a later script's `import` loads it instead, and one such edit script
  once ran again that way and re-applied an old edit to the simulation in the main checkout.
  Name them by subject (`patch_<topic>.py`).

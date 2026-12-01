# OpenHOI3: the rewrite

*These rules are for `OpenHOI3/`. Opened from the `workspaces/hoi3` root, all four of these
files arrive at once - apply each to its own folder.*

**OpenHOI3**: a drop-in engine replacement for Hearts of Iron 3: Their Finest Hour - pointed
at an install, it plays that game, its content and its mods as they are written, by the
original's own rules, on new technology. Godot **4.7.1 .NET/mono** and C#.

**It reimplements what `hoi3_tfh.exe` does, not how it is built.** Decided 2026-10-09. The rules
of the simulation follow the original as closely as they can be read and checked; the
engine, the rendering and every line of code are our own, and no address, offset or byte of
the original's binary comes here (*What this repository may not do*). What is read from an
install is the **language its content is written in** - script, data files, interface files -
because that is where the modding knowledge is. `readme.md` sets that goal out for players and
contributors.

**This has turned twice.** Until 2026-10-07 the rule was our own formats throughout, fed by a
one-way converter; and until 2026-10-09 this file and the readme said "in the spirit of the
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
| `docs/enhanced.md`, `docs/blackice.md` | the enhanced mode, the faults of the original kept for it, and BlackICE's release on it |
| `docs/layout.md` | the folders and what each is for |
| `docs/replay.md`, `docs/multiplayer.md`, `docs/launcher.md`, `docs/performance.md` | those four |

**This file holds the rules and none of the state.** It was 195 KB until 2026-11-29, most of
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
    or any other stand-in (decided 2026-10-12: that "would just be adding a system that is
    wrong and would be removed later on anyways"). An event that holds only because of one
    fires. Take a keyword off `CUnansweredConditions` or `CUndoneEffects` when its system
    arrives.
  - *Heavy assets get a cached build* into our own formats, rebuilt only when a source file
    changes. **Measure before caching** - the province bitmap was assumed to need it and
    builds in about 120 ms. The cache is derived data: never authored, never committed.
  - *The interface is loaded from the original's `.gui` files* and laid out by our own
    runtime - the next section.
- **Their Finest Hour is the reference; a mod is a layer over it** (`docs/mechanics/mods.md`).
  Every check is against the base game's saves first. BlackICE plays here without its DLL, as
  the test of the original's own modding API: **BiceLib's functions are not provided**
  (`docs/compatibility.md`, entry 25). What goes beyond the original - a fix, a define, a
  control of our own - belongs to the **enhanced mode**, a mode of this engine a mod switches
  on with `common/openhoi_enhanced.txt` (`docs/enhanced.md`, `docs/blackice.md`); a faithful
  game is left as the original's.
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
  engine** (the user's word, 2026-11-21 and 2026-11-28): a window named `openhoi_...` that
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
  (decided 2026-11-18). Do not bring a small font's glyph textures back, and do not size text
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
  Name the function, not where it is.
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
the debugger (`-p:OpenHOI3Fast=true`); a figure of speed from the others says little. The
Godot executable's path comes from `godotTools.editorPath.godot4` in `.vscode/settings.json`
(git-ignored).

**The install is found, not configured.** `CDirectorySettings.Discover` walks up from the
project directory looking for a `Hearts of Iron 3` folder, and accepts one only if the
content is beside the executable. The install is reference data: read it, never write to it.

**An export** is `tools/build_both.ps1` - the engine and the launcher under `export/`. One
built from a branch that is not merged stays in that worktree's own `export/`; the main
checkout's holds main's build.

## Always

- **Never commit unless asked.**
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
- **Check against the savegame.** `tools/OpenHOI3.SaveCheck` sets what the libraries compute
  beside saves the original wrote; a rule that reproduces a save to the thousandth is worth
  more than one that reads well. **After touching a loader, a formula or a pass, run the
  check that covers it** - `docs/savecheck.md` has every command, what it covers and what it
  gave, and is where a new result is written down. The reference saves are in
  `Documents\Paradox Interactive\Hearts of Iron III\save games`; anything that moves from day
  to day is checked against two saves of one game. A formula measured from a save goes in the
  spec marked *measured*, with the figure it reproduced.
- **Tests are where a silent misreading gets caught**: a wrong parse produces
  plausible-looking data, not an error. Test what a reader, a rule or a text gives against
  the original's own strings and figures; write fixtures in the files' syntax, never lifted
  from an install.
- **Keep the documents current, in the session the work is done**: the system's spec; the
  worklist's *Next up* and *Loose ends* - what a session with no memory of the last one starts
  from; `docs/built.md` for a piece that lands; `docs/savecheck.md` for a check or its result.
  `readme.md` is the public overview: update it only when what a player or a contributor needs
  to know changes.
- **Scripts go in the scratchpad, written with the `Write` tool, not a bash heredoc**:
  heredocs here mangle apostrophes, turn `\Users` into a `\U` escape and have turned every
  `\n` inside C# strings into a real line break. Edit a source file with the `Edit` tool, not
  through an interpreter.

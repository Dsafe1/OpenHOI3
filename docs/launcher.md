# The launcher

How a player starts this game and chooses what to play: a launcher of its own, outside the engine, that lists the mods,
picks the engine each choice is to run on and starts it. **Decided, and built the same day**:
`launcher/OpenHOI3.Launcher` (the window, in Avalonia), `lib/OpenHOI3.Content/Launch` (everything it decides, under
test), `tools/build_launcher.ps1` and `tools/build_both.ps1` (the build, section 7). What the engine does with a mod once it is started is `mechanics/mods.md`;
this is what happens before.

## 1. Why a launcher of its own

The original's own launcher, `launcher.exe`, draws a window from `launcher/launcher.cfg` - a combo box under "Select mod
to play", a settings tab, a start button - and starts the game with `-mod=mod/<file>.mod` (`mechanics/mods.md`, section
3). The engine here already reads that command line, so the normal engine needs a launcher only to give the player the
choice without typing it.

The reason for a program of its own is **the enhanced engine** (`enhanced.md`). It will change the game sweepingly, and
a mod written for it is written for the version of it that does what the mod asks - as BlackICE is written for one
build of `hoi3_tfh.exe` today. So a mod for the enhanced engine **ships the engine it was made for**, and the launcher
runs that engine, not one of its own choosing. The user's decision. A picker inside the engine, which the
engine's design would have allowed (a session is made with its mods, nothing static), could not choose *which engine*
to run, so it was not taken.

**What it is, as decided**: an Avalonia program in C#, about 38 MB as one self-contained file - an engine's
export is about 210 MB, most of it Godot and .NET, which a launcher made with Godot would carry again. It compiles in
`OpenHOI3.Content` to read descriptors as the engine reads them, at its own version; nothing is shared with an engine at
run time (section 5). It draws in the repository's own Liberation Sans, as nothing drawn here comes from the machine.

## 2. Where an engine lives

**The enhanced engine lays a mod over `tfh/` and the install as the normal engine does** (so decided). So a mod
and its engine stay where the original keeps a mod, and the launcher keeps its own the same way:

    <anywhere>/                     the launcher's folder, which need not be in the install (so decided)
        OpenHOI3.Launcher.exe
        engine/                     the launcher's own engine: the normal engine
        licences/
    <install>/
        tfh/mod/<name>.mod          the descriptor, naming the engine
        tfh/mod/<name>/             the mod's folder, laid over tfh/ and the install
        tfh/mod/<name>/engine/      the engine it ships

The launcher's own engine plays the base game and every mod that names none - which is every mod written for the
original. A mod's engine folder is inside a layer of game files, which is harmless: nothing the original or this engine
opens or lists is under it, and the file checksum sums only its own folders (`mechanics/checksum.md`, section 1).

**An engine says what it is in an `engine.txt`** beside its program (`CEngineFile`), so the launcher knows it without
starting it - ours, so UTF-8:

    version = "openhoi3-0.1.0"
    executable = "OpenHOI3.exe"
    contract = 1
    mapinspector = yes

`version` is what a mod's descriptor names, compared case and all; `executable` is relative to the folder; `contract` is
the version of the command line the engine understands (section 5); `mapinspector = yes` that it has the map
inspector, and an engine without the line has none. An engine folder with no `engine.txt`, or one
whose program is not there, is no engine. **Nor is one whose program is built for another system**
(`CEngineFile.SystemOf`): `engine.txt` does not say the system, so the program's first bytes are read - `MZ` Windows,
`\x7FELF` Linux, a Mach-O header macOS - and a Linux launcher passes over a mod's Windows engine, saying so, rather than
start what cannot run; a program it cannot tell is taken as before. Which engines a release and a mod ship for which
system is not decided (`linux.md`, section 6).

**The version** (`tools/engine_version.ps1`, which `tools/build_engine.ps1` asks): one program plays
the faithful game and the enhanced one (`enhanced.md`), so the version says nothing of the mode - it was `normal-`, the
date and the commit at first. **A release's is `openhoi3-<x>`**, where the tree is clean and its commit carries the
tag `v<x>`: tag `v0.1.0` gives `openhoi3-0.1.0`, which is what a mod is made for and names. Any other build's is
`openhoi3-<yyyy.MM.dd>-<commit>`, with a `+` where the tree had changes not committed - a build between two releases,
for its builder.

**A mod may ship a launcher too**, in `tfh/mod/<name>/launcher/` (decided for BlackICE: the launcher and
the engine go with each version of the mod, so that a new version of the mod brings a new launcher and none has to
stay compatible with an old one). A launcher's own engine is the `engine` folder in its own folder or, where that
holds none, the `engine` folder beside its own (`CEngineFile.OwnFolder`) - so a launcher a mod ships plays the base
game and every mod naming no engine on the engine that mod ships, the one copy.

## 3. The descriptor names its engine

A mod says which engine it wants in its `.mod` file, by a key of ours:

    engine = "enhanced-1.0"

rather than leaving the launcher to look for a program in its folder. Then the launcher can say *this mod wants engine X
and it is not here* instead of failing as it starts, and a shipped binary is only one way of having X. The original
passes over a key it does not know, so a descriptor with one stays valid there. `CModReader` reports every key it does
not know (`mechanics/mods.md`, section 1) but this one, `CModReader.EngineKey`, which it reads into `CMod.Engine`; the
engine does nothing with it. The other keys of ours, `openhoi_save_compat` and `openhoi_settings_from`, are the engine's
and not the launcher's: the earlier versions whose saves the lobby lists, and whose settings a first start takes over
(the same section).

## 4. The mods, and which engine runs

**Several mods may be ticked at once** (so decided), as the original's command line takes them and its launcher
does not. **Only `tfh/mod` is offered** (`CModList`): the original also lists the install's own `mod` folder and the
player's folder's, but the install's `mod` holds the base game's expansions from before Their Finest Hour - Dies Irae
Götterdämmerung, Dies Irae USA, Secret Weapons of WWII - which are not mods, and only `tfh/mod` holds Their Finest Hour's
(the user's account). Each is shown in the original's order, with its file and what it needs. A refused one -
no name, or neither a path nor an archive, or a second of one name - is shown greyed with the reason in a line; what the
reader reports only for a mod's maker, a key no `.mod` file has, goes to the engine's log and not to the player.

Ticking a mod ticks what it depends on, through every step, and unticking one unticks what depends on it (`CModPicks`):
so a choice never lacks a dependency that is there to be had. A dependency no descriptor has is said on the mod's row,
and the mod may still be ticked - the original plays it so. The engine orders what is ticked as the original mounts
mods.

Then the engine (`CEngineChoice`):

- No mod, or mods none of which names an engine: the launcher's own.
- Mods that name an engine: that engine, found in the `engine` folder of a mod that names it with that `version`, or the
  launcher's own where its version is that one. A mod that depends on another and names none takes the one its
  dependency names, since the dependency is ticked with it - which is how a submod of BlackICE runs on BlackICE's.
- Mods that name two different engines cannot be played together, and the launcher says so and greys Play.
- An engine whose `contract` is not the launcher's is not started, and the launcher says so.
- **The player may play on the launcher's own engine whatever the mods name** (added at the user's request):
  a box under the mods, *Play on the launcher's own engine, even where a mod names another*, remembered (section 6).
  Ticked, every mod's `engine` is passed over - two different ones among them too - and the launcher's own is started,
  which is how a newer engine is tried on a mod that ships an older one: a submod of BlackICE 16.0rc5 otherwise runs on
  the engine rc5 ships however new the launcher's. The box is greyed where the launcher has no engine of its own.

The line beside Play says what will be played on which engine - "BlackICE GitHub, on the launcher's own engine,
normal-2026.11.18-9d2ff5f" - or why nothing can be; with the box ticked, which engine it is played in place of -
"BlackICE 16.0rc5, Wiki Chinese Probe, on the launcher's own engine in place of BlackICE 16.0rc5's
openhoi3-2026.12.04-97db234d+, openhoi3-2026.12.07-...".

## 5. What passes between the launcher and an engine

**The command line, and nothing else.** A launcher of one year will start an engine of a later one, so it shares no code
with an engine at run time (`CLaunchContract`). It starts the engine's program in the engine's folder with

    OpenHOI3.exe -- --install=<the install> --mod=mod/<file>.mod --mod=...

and closes, as the original's launcher does. Everything is after `--`, where the engine's own switches are, so no value
is cut at a '-' as the original's reading of its line cuts it: a mod whose file name holds one can be chosen here. Only
Godot's own switches for what the engine draws through go before it (below).

- **`--install=`** names the install, which the engine checks as a player's choice is and plays wherever it stands - read
  before anything else, ahead of the install the engine stands in (`Main.FindInstall`, `CDirectorySettings.Named`).
  **With no install to play** - the one named is none, or with none named the engine stands in none - it says why on the
  screen and on standard error, and closes after 15 seconds with the exit code 2. A game or a save that could not be loaded is said on the screen and left
  there to be read; only a run a script drives (`--click=`, `--screenshot=`) closes then, after 15 seconds too, with the exit code 4.
- **`--mod=`** names a mod by its virtual path, which the developer's switch takes as it is (`mechanics/mods.md`,
  section 3).
- **`--mapinspector`** brings up the map inspector in place of the game (`mapinspector.md`): the button
  *Map editor* beside *Play* (*Inspect map* until the editor was built). It is sent only to an engine whose `engine.txt` says `mapinspector = yes`; for any other the
  button is greyed and its tooltip says why. **Checked** with the window drawn off the screen and
  a stand-in for the engine, which was started with the line above and `--mapinspector`; with one that does not say it, greyed.

- **Godot's own switches for the graphics driver**, before the `--`, as the list *Graphics driver* says (`CGraphicsDrivers`):

  | in the list | what is sent | offered on |
  | --- | --- | --- |
  | Automatic | nothing: Direct3D 12 on Windows (`project.godot`), Vulkan elsewhere, and the next where a machine has it not (`mechanics/shaders.md`) | all |
  | Direct3D 12 | `--rendering-driver d3d12` | Windows |
  | Vulkan | `--rendering-driver vulkan` | all |
  | Direct3D 11 (compatibility) | `--rendering-method gl_compatibility --rendering-driver opengl3_angle`: OpenGL put into Direct3D 11 by ANGLE | Windows |
  | OpenGL (compatibility) | `--rendering-method gl_compatibility --rendering-driver opengl3` | all |

  Built after a player with Intel Iris Xe graphics lost the graphics device on Direct3D 12 as a new game loaded -
  `CreateResource failed with error 0x887a0005` in the log, and then a frozen loading screen - and played on Vulkan; why
  the device was lost was not found. Godot falls back by itself only where a driver cannot be started, not where one
  fails later. The switches are Godot's, so every engine given out takes them, and they are no part of the contract's
  version. The log's `Graphics:` line says what was used (`mechanics/logs.md`, section 6). **Checked** with BlackICE 16.0.2, a
  new game as Germany loaded and run at the top speed on each of the four, on one NVIDIA card: no error on any; 345 frames a
  second on Direct3D 12, 365 on Vulkan, 186 on OpenGL and 94 on Direct3D 11, two games running at once. The two compatibility ones draw the map's province borders
  darker, the rest the same to the eye.

**`CLaunchContract.Version` is 1**, and is raised whenever a switch changes its meaning or the engine gains one it must
not ignore; `engine.txt` states it and the launcher matches it exactly. **Raising it makes every launcher given out refuse
every engine built since, for playing too**, so what an engine has beyond playing is a key of `engine.txt` of its own, as the
map inspector is: an older launcher passes over a key it does not know. The player's folder is not moved by the launcher,
so `-userdir=` is not passed.

## 6. Finding the install, and what is remembered

The launcher looks for an install (`CInstallSearch`) where it remembers one, in its own folder and walking up from it as
the engine walks, and then in each Steam library - Steam's own folder from the registry, and every `"path"` of its
`steamapps/libraryfolders.vdf`, each with `steamapps/common/Hearts of Iron 3`. Off Windows, where no registry names
Steam's folder, it is looked for where Steam puts itself (`CInstallSearch.SteamFolderOffWindows`; `linux.md`, section
4.3). The first that is an install - one with
`interface`, `gfx` and `localisation` - is taken; **Choose...** picks another, which must be one too.

**It remembers the install and the mods ticked** in `%APPDATA%\OpenHOI3\launcher.txt` - `~/.config/OpenHOI3/launcher.txt` on
Linux - (`CLauncherSettingsFile`) - in the
player's application data, as the launcher's own folder may not be writable - when an install is chosen and when Play is
pressed. A remembered mod whose descriptor is gone is dropped, and the dependencies of the rest ticked again. **And
whether the choice is played on the launcher's own engine** (section 4), `own_engine = yes`, written as the box is
clicked and left out while it is not ticked; a shortcut does not name it. **The graphics driver** (section 5)
is kept the same way, `graphics_driver = vulkan`, by Godot's word for it, written as it is chosen and left out for Automatic; a
word not known, or one of a driver the system has not, is Automatic.

**A shortcut may name what it comes up on** (`CLauncherArguments`, for the shortcut BlackICE's
installer makes; `blackice.md`): `--install=<folder>` the install, in place of the one remembered, and
`--mod=mod/<file>.mod` a mod to come up ticked, once for each and in place of every remembered tick - the engine's own
two switches (section 5), so a value may stand in quotes. Nothing is started by them: the player still presses Play.
What they name is remembered like any other choice once Play is pressed.

## 7. Building it

Three scripts in `tools/` (the user's: "Just make it 3"):

- **`build_engine.ps1`** exports the engine into `export/OpenHOI3/`, with its `engine.txt`;
- **`build_launcher.ps1`** publishes `export/Launcher/`: the launcher as one self-contained, trimmed file for Windows,
  and `licences/` with this project's GPL, Liberation's OFL and a note of the MIT terms of .NET, Avalonia, SkiaSharp and
  HarfBuzzSharp - with no engine of its own;
- **`build_both.ps1`** runs the two and copies the engine into `export/Launcher/engine/`, about 245 MB in all: what a
  player is given.

On Linux, **`build_engine.sh`**, **`build_launcher.sh`** and **`build_both.sh`** do the same, step for
step, with the `Linux` preset of `export_presets.cfg` and the `linux-x64` runtime (`linux.md`, section 5), and
**`build_release.sh`** packs a release as the fourth below does, as `.tar.gz` and without the notes (`linux.md`,
section 7).

And a fourth and a helper:

- **`engine_version.ps1`** says the version a build of the tree is (section 2); `build_engine.ps1` and
  `build_both.ps1` take `-Release`, which refuses a tree that is no release before anything is built;
- **`build_release.ps1`** builds both from a release's tree and packs `export/release/`: `OpenHOI3-engine-<x>.zip`, the
  engine alone with `engine.txt` at its root, which a mod's release puts in its `engine` folder;
  `OpenHOI3-launcher-<x>.zip`, the launcher alone; `OpenHOI3-<x>.zip`, the launcher with the engine as its own, for a
  player of the base game; `SHA256SUMS.txt`, which a mod's packaging checks what it fetched against; and `release.md`,
  the notes: **what changed**, the version a mod names and the tag that is the source. **It publishes nothing**: it
  ends by printing the `git push` of the tag and the `gh release create` that would, which are its user's to run. `-AllowUntagged`
  packs a tree that is no release under its date-and-commit version, as a trial of the packaging. `-Linux` makes the
  notes name the three Linux archives as well, which the pipeline builds beside these; nothing of them is built by it.

- **`release_changes.ps1`** gives a release's changes for its notes (asked for: "so that it also has the changelog,
  like the BlackICE one already does"): the version's own section of `changelog.md`, between its heading
  `## [<x>] - <yyyy-mm-dd>` and the next, under "What changed", each link the changelog writes against the repository
  made a whole address at the tag - a release's page is not in the tree - and a line after it linking the whole
  changelog. For a build that is no release it gives what stands under *Unreleased*, as "Not released yet"; where the
  changelog has nothing, the notes say nothing of changes. **`-Check` refuses a release whose section is missing or
  has no day in its heading**: `build_release.ps1` asks it before anything is built, and the pipeline's two jobs ask it
  first of all, so a tag pushed before the changelog was written fails in seconds and not after the build. A version
  with anything after its number - `1.2.0-rc1` - is a test build and is asked nothing.

A release is made so: the changelog's *Unreleased* given the heading `## [<x>] - <yyyy-mm-dd>` with an empty
*Unreleased* opened above it, committed; then `git tag v<x>`, `tools/build_release.ps1` and the two commands it
prints - or, since the pipeline below, `git tag v<x>` and `git push origin v<x>`, and GitHub builds and publishes it.

### 7.1 The pipeline

Asked for: "tagged releases which persist, and a 'latest' version which is always used when BlackICE
builds a non-tagged version". `.github/workflows/build.yml`, by the same scripts a developer packs a release with:

| started by | builds | publishes |
| --- | --- | --- |
| a tag `v<x>` pushed | the tag's tree as a release, `openhoi3-<x>` - refused at once where `changelog.md` has no section for `<x>` with its day | the release `v<x>`, with the seven files and, in its notes, the version's changes from the changelog; it **stays as it is** - a release already there has its files replaced by a later run of the same tag, its notes left as they are |
| `main` pushed | the tree as no release, `openhoi3-<date>-<commit>` | the release of the tag **`latest`**, a pre-release: the files replaced, the checksums last, the title and notes naming the commit built, the notes with what is not released yet - **the tag itself is not moved** |
| by hand | the branch it is started on as `latest` is built, a tag as a release | nothing; the archives are kept with the run for 14 days |

**Three jobs** (the user's word, that a release carry the Linux build): `windows` and `linux`, each on a runner of its
system - the tests, then `build_release.ps1 -Linux` or `build_release.sh`, the archives kept with the run - and
`publish`, which runs for a push alone and only where both were built. It puts the archives of both under one
`SHA256SUMS.txt`, the Windows ones first, checks each against it, and publishes them as the one release: the three
`.zip`, the three `.tar.gz` (`linux.md`, section 7) and the checksums. So no release holds one system's build without
the other's, and a change that breaks either build publishes neither. **The two engines must say one version**, since a
machine is let into another's game by it (section 8): `publish` reads both `engine.txt` and stops where they differ -
which a build that is no release could, its version beginning with the day, on two runners either side of midnight; it
is run again then.

**The rolling build's archives are named by the tag and not by the version** - `OpenHOI3-engine-latest.zip`,
`OpenHOI3-launcher-latest.zip`, `OpenHOI3-latest.zip` (`build_release.ps1 -Latest`), and `OpenHOI3-linux-latest.tar.gz`
with its two (`build_release.sh --latest`) - so that they are found at
one address, `releases/download/latest/...`; the `engine.txt` inside says the version the build is, which is what a
mod played on it names (section 2). A newer push to `main` overtakes the build of an older one; a tag's build is
never cut short. `latest` is kept a pre-release so that the page's "latest release" stays the newest numbered one.

**The tag `latest` stays where the first run made it**. It was moved to each commit built at
first, and a moved tag is a push: the repository's feed of commits in the project's chat reported every commit a
second time, four minutes after the first, as pushed by the workflow. Nothing reads the tag for what was built - the
release's title and notes name the commit, the `engine.txt` in the archives the version, and a mod fetches by the
release's address - so the tag is only that address, and the source archive GitHub offers beside the release is the
old commit's, which the notes say.

**What a runner is given**: .NET 8 and 9; Godot's .NET editor and its export templates, fetched from
Godot's own releases - on Windows by `tools/fetch_godot.ps1` - and kept in the runner's cache by the version,
`GODOT_VERSION` in the workflow; the Visual Studio C++ tools the Windows runner has, and the Linux one's gcc, for the
two Lua interpreters. The tests are run before anything is built. **Breitkopf Fraktur is fetched only where the repository's variable `FETCH_FRAKTUR` is `true`** - its licence
forbids publishing the file, and whether a published build may carry it is its owner's to decide, so by default the
pipeline's builds draw the Axis names in Liberation Sans and leave that licence out, as any build without the
file does (`fonts/readme.md`).

`build_engine.ps1` imports the project first where the tree has never been imported, which a fresh clone has not.

**Tried on 2026-11-26, as far as a developer's machine goes**: `fetch_godot.ps1` into an empty folder with an empty
templates folder (25 s), then a fresh clone of the branch built with `build_release.ps1 -Latest` on that Godot alone:
imported, exported and packed in 90 s, the three archives and the tree left with nothing changed. **Run on GitHub
since**: as one Windows job that built and published, for `main` at every change and for the tag `v1.0.0`; and as
the three jobs, started by hand on a branch - both systems built in five minutes, nothing published - and then by a
push to `main`, which gave `latest` its seven files, each archive checked against the one list and both engines
saying one version. **A tag has not been pushed since**: the release `v1.0.0` was published by the one Windows job,
its one Linux archive added by hand afterwards (`linux.md`, section 8), and the first release of the three jobs is
the next.

The launcher run by hand takes **`--engine=<folder>`** in place of its own `engine` folder.

**Checked**: the logic's 30 tests (`EngineChoiceTests`, `ModPicksTests`, `LaunchContractTests`,
`LauncherSettingsTests`), the engine's reading of the command line among them; and the published launcher with its
engine, run: on its own it found a Steam install by `libraryfolders.vdf`; given the repository's install with BlackICE
GitHub ticked, Play started the engine in `engine/` with the line above, the launcher closed, and BlackICE's main menu
came up - the engine standing outside the install.

## 8. Saves and multiplayer

- **A save made under an enhanced engine is that engine's.** It should record the engine it was made with, and the
  launcher, asked to go on with a save, start that engine.
- **The file checksum does not cover an engine**, so two players on different engines of one mod show the same letters.
  Whatever this game checks between players has to check the engine as well - **built with multiplayer**: the play
  checksum a machine is let in by hashes the engine's version (`CPlayChecksum`; `mechanics/checksum.md`, section 8).

**The save's record is built**: an enhanced game's save holds `openhoi_engine`, the version of the
engine that wrote it, beside its rules (`enhanced.md`, *What is built*), and the play checksum hashes the version the
`engine.txt` beside the running program names (`CEngineFile.VersionBeside`), where it hashed an empty one. The
launcher going on with a save is not built.

## 9. A mod's repository and its release

A mod's repository holds the version it names, not the engine: an export is over a hundred megabytes, and a binary kept
in git stays in its history. The mod's release puts that engine into its folder - which is how OpenRA's mods are made,
each one naming an engine release that its tools fetch and package with it. **Nothing of a mod's release is built**:
BlackICE names no engine, being written for the original. Planned for BlackICE's version 16
(`blackice.md`): its release fetches a release of this engine (section 7) by the version it names, and its installer
puts the engine in the mod's `engine` folder and the launcher in its `launcher` folder (section 2), the one copy
playing the base game as well. **A test build of the mod takes the rolling build instead** (section 7.1; BlackICE's
`installer/fetchEngine.py --latest`) and writes into its `.mod` the version that build's `engine.txt`
says, so nobody names an engine for a test build and a release cannot ship one by accident.

## 10. Licence and trust

- The engine is GPL-3.0 (`readme.md`). A mod that ships it has to offer its source, which a link to the tagged release
  does; the mod's release carries the link.
- The launcher runs a program a mod brought. A mod can run code under the original already - a Lua native module, an
  injected DLL - so nothing new is let in, but the launcher says which engine it is starting: the line beside Play
  names it and whether it is its own or the mod's.

## Decided, and not built

- **Updates** (decided): the launcher starts what is there and says which engine is missing. Fetching engines,
  or updating itself, may come later.
- **Settings**: none of the game's in the launcher, which has only what must be known before an engine starts (section 5's
  graphics driver); the game options window writes `settings.txt`.
- **Steam**: Steam starts the install's own `launcher.exe`, which is the original's, and is left alone. A player adds
  the launcher to Steam as a non-Steam game.
- **Other systems**: the launcher is built and checked for Windows. Avalonia runs elsewhere; the engine's export and the
  install search have not been tried there.

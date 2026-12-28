# The log

What the game writes about itself as it runs, and where. Built as requested: "a logger to file
... in the place where the original puts them (so the documents folder)".

## 1. Where

**The original** writes its logs into `logs` in the player's folder - `Documents\Paradox Interactive\Hearts of Iron III`,
or with a mod the mod's user folder below it (`reversing/findings/FINDINGS-modlayer.md`, its rules and section 8: writes go to
the write directory and make their folders, and with a mod that is the mod's user folder). It keeps several files there - `game.log`, `error.log`,
`setup.log`, `system.log`, `ai.log` and others - each written afresh at every start.

**Here** the same folder (`CLogFiles.Folder`: the directory settings' `UserFolder` and `logs`), so a run with BlackICE logs
into `...\Hearts of Iron III\BlackICE GitHub\logs`. *Ours*: **the files are our own** - `openhoi3.log`, and a crash's
`crash-<time>.log` beside it - and none of the original's is ever written, so the two programs' logs stand side by side
and a check that reads the original's (`OpenHOI3.SaveCheck checksum` reads its `setup.log`) is not disturbed.

## 2. What

Everything the game prints: each line Godot logs - our own prints, the content's warnings (`CDiagnostics`), errors with
where they were raised, the engine's own messages - each stamped with the time (`src/Debug/CFileLog`, a Godot `Logger`).
The folder is known only once the install and the mod are, so what is printed before that is kept and written first.
Each line is flushed as it is written, so a crash loses nothing of it.

## 3. The runs kept

*Ours*: `openhoi3.log` is this run's; the four before it are kept as `openhoi3_1.log` to `openhoi3_4.log`, newest first,
each start moving them one place back and dropping the oldest (`CLogFiles.Start`) - so a run that went wrong is not lost
by starting again. The original keeps only the run it is.

A crash's file is named by its time and never overwritten. Godot's own copy of its console, in its user folder
(`user://logs`), is written as before.

## 4. The validation log

*Ours*, asked for - "a log file that acts as a validator for people": **`openhoi3_validation.log`**, beside the
run's log, lists **every fault found in the install's or the mods' own files**, one to a line, so that whoever writes a
mod has one list to work through. It is written afresh at each start, and the run's log says once where it is. **A line
is written once**: a file several readers parse - an interface file read for its sprites, its fonts and its objects - says
each of its faults once, however often it is read.

Each line is where the fault is and what it is, in the form compilers write, which editors and terminals open at the
place (`CDiagnostics.Located`):

    C:\...\BlackICE GitHub\localisation\zDD-tech.csv:13: 'TECH_INVEST' is given again and dropped; its first text, at ...:12, stands
    tfh/mod/BlackICE GitHub/events/event test.txt:490: 'limit' is no condition [UnknownKey]
    'C:\...\map\provinces.bmp': 14217 pixels in 21 colours match no row of 'definition.csv' and belong to no province

**What goes there and what does not.** A fault in the content - a key nothing reads, a name nothing declares, a value of
the wrong shape, a file that cannot be read or decoded, a sprite, font, window or effect technique an interface names and
no file declares, a localisation key given twice or given no text (`mods.md`, section 2) - is a problem
(`CDiagnostics.Problem`). What is about this program or this run stays in the run's log as a warning
(`CDiagnostics.Warn`): what is not built (a save's keys not loaded yet, a sound's pan, `debug_saves`), a deliberate
departure (`alwaysCounters = no`), a file that could not be written, the player's own `settings.txt`, the shipped
typefaces, the shader translator's own limits, a `-mod=` that names no mod, and the Lua's errors and unbuilt calls.

- **Each script problem is a line of its own** at its file and line, its kind in brackets (`script.md`, section 10) -
  where the run's log had one line counting them.
- **Each localisation line dropped is a line of its own**: a key given again, with where its first text is, and a key
  given no text in the language read, which shows as the key itself unless a later line gives it - the two the
  original logs as `Duplicate text-key` and `Empty key` into a log of its own it never writes to disk
  (`reversing/findings/FINDINGS-localisation.md`, section 2).
- **Every other loader's fault is a line of its own at its file and line too**: the Clausewitz reader
  keeps the line each entry begins on (`ClausewitzNode.Line`), a CSV row its row, and each report is
  `CDiagnostics.Located` at the entry the fault is about - the key, or the block where the fault is the block's - in the
  copy of the file that was read, a mod's where it was a mod's. What a loader gathered into one line with a count and the
  first names ("12 keys not understood: a, b, c, ...") is a line for each place. A missing texture, sprite, font, effect
  or sound is said where a file names it - the sprite's `texturefile`, the element's line in its `.gui` - since the
  interface's records keep their file and line. A fault of a whole file - missing, unreadable, a bitmap's - is
  `file: message`, and one about a name our code asks for, which no file writes, has no place.
  *Left*: a missing texture asked for by a map layer that passes no place (the air map, the battle markers, the
  buildings, the map pictures, the counters' plates) is said without one; the effect translator's own reports count
  lines of the preprocessed text and stay warnings; the save loader's keys not loaded yet stay gathered, being the
  program's.

(measured, 2026-11-19) A start of the base game, the main menu and a new game as Germany: 29 lines, among them the
script's 13 problems, three localisation keys given twice - `Tag`, `CHAT_ALLIES` and `desert_fox` - and four `xxxx` header
rows with no text. With BlackICE GitHub: 2,683 - 713 script problems, 121 keys given again and 1,831 keys with no English
text. The run's log of either had no warning left in it; every warning the runs before printed was a fault in the files.
Before keys were matched case and all (`mods.md`, section 2) the base game's showed 20 keys given twice, 17 of them
pairs like `MANPOWER` and `manpower` that the original keeps apart.

A tool reports to standard error unless it says otherwise: a problem as `PROBLEM: `. `OpenHOI3.SaveCheck modsurvey`
gathers problems and warnings alike as its findings.

## 5. The lines in memory, for a page

*Ours*, asked for - "a "logs" page to the debug imgui page which acts as a sink for all logs, but include
filtering options too": **every line the two logs are given is also kept in memory** (`OpenHOI3.Content.Logs.CLogLines`),
numbered from one at the program's start, stamped with the time and marked with its kind:

| kind | what |
| --- | --- |
| `info` | a plain line Godot logs - our prints, the engine's, a script's |
| `warning` | a line printed as a warning of the content library's (`CDiagnostics.Warn`, its word taken off), or one the engine raises as a warning, with where |
| `error` | a line printed as an error, or one the engine raises as an error, with where |
| `problem` | a fault in the files, as the validation log lists it - each once |
| `script` | a line a script sent of its own accord, through `OpenHOI3.Log` - a mod's debug output. **In memory only** |

**A script's own lines** (*ours*, asked for - "add a log sink in the engine to which it also gets sent,
and which gets displayed in the debug - logs page of the utility", of BlackICE's `Utils.LUA_DEBUGOUT`):
**`OpenHOI3.Log(text)`** keeps one line of the kind `script` (`CLuaLogSink`, a part of the global every Lua state has -
`mods.md`, section 6).

- **It is in every state and every game**, a faithful one too: the game's own state, each of those the hour's trading
  runs side by side, and the screens'. So a mod's one debug function serves all its scripts - the AI's, a country's,
  a page's. `CLogLines` locks, so lines sent side by side are all kept, in whatever order they came.
- **Anything but a text is written out** as Lua's `tostring` has it - a number, `nil`, `true`.
- **It asks no game and changes none**: no part of a save, of the hash or of a replay. A machine that follows
  another's game, or a replay, runs none of the AI's scripts and so has none of their lines.
- **Neither log file is given it**: a script's output is as long as the script likes, and the mod that sends it keeps
  its own file - BlackICE's `lua_output.txt` beside the executable, which `Utils.LUA_DEBUGOUT` goes on writing. The
  lines do take places among the 100,000 kept.
- **A mod made for both engines** asks `OpenHOI3 ~= nil and OpenHOI3.Log ~= nil` first: the global is nil on the
  original, and `Log` on an engine of ours from before it.

Checked by `LuaLogSinkTests` - a line kept under its kind, what is sent written out, a script logging as it loads, a
page reading a script's lines by their kind and sending one as it draws. And on BlackICE's working copy,
laid over an install linked together in a scratch folder: `Utils.LUA_DEBUGOUT` called in the screens' state and in a
second one, three lines kept as `script` beside a warning of the engine's, the mod's Logs page showing all four with
"Script (3)" on its tick box, and the same three in `lua_output.txt`; with `OpenHOI3.Log` taken away, and then
`OpenHOI3` itself, the function wrote its file and kept nothing. **Not seen in the client's window**, and no line of
the AI's own was seen: in 48 hours of a new game as Germany the mod's scripts called the function not once.

The last **100,000** are kept and the oldest go. A start of BlackICE gives 32,091 lines on 2026-11-30, 32,031 of them
problems - so the first count of 20,000 lost the run's first lines before a game began, and was raised at once. A
mod's page reads them through `OpenHOI3.Logs` (`modwindows.md`, section 6.7); BlackICE's is Logs, under its Debug
tab. The files are written as before; the page changes none of them.

## 6. The machine, the graphics and the memory

*Ours*, built after a player's report of memory that climbed to 40 GB while his game stood paused, which this
machine did not show in any run tried and his log could say nothing about: it named neither his graphics card nor
one figure of memory. The log now says both, in every game, a faithful one too - they are about the program, not a
game, and nothing of a game reads them.

**Two lines at the start** (`src/Debug/CMemoryLog.Install`, from `Main._Ready`):

    Machine: Windows 11 (build 26100); <the processor's name>, 16 threads; 31.9 GB of memory.
    Graphics: <the card's name> (NVIDIA, a card of its own), driver 32.0.15.6094; drawn through d3d12 12_0, forward_plus.

The system with its build, the processor, its threads and the machine's memory; the card, whether it is one of its
own, integrated, virtual or the processor drawing, its driver's version, and the driver and the method the engine
draws through - Direct3D 12, which `project.godot` asks for on Windows, or whatever `--rendering-driver` on the
engine's own side of the command line chose (`OpenHOI3.exe --rendering-driver vulkan -- ...`),
which the launcher's list of graphics drivers sends (`launcher.md`, section 5). With no screen the
second line says so.

**A memory line as it is owed** (`CMemoryWatch`): the node looks every ten seconds of real time, the game paused or
not, and writes a line **every five minutes, and at once when the process's own memory stands a gigabyte or more
from the last line's figure** - so a game that holds steady writes twelve lines an hour and one that climbs writes
its climb, a line a gigabyte:

    Memory: 4,122 MB the process's own, 2,015 MB resident; the collector's heap 753 MB of 775 MB committed, 167 collections, 14 of them full; video 2,028 MB, 183 of it textures and 241 buffers; 36,280 objects, 14,033 of them nodes and 92 resources.

| figure | what it is | from |
| --- | --- | --- |
| the process's own | the memory committed to the process alone: Windows' "commit size", which the system must keep for it | the system (`CProcessMemory`) |
| resident | what of the process is in physical memory now, a mapped file's pages counted in - the playthrough record's (`performance.md`, section 11). Task Manager's first column is this without the files' and the shared pages | the system |
| the collector's heap, committed | the .NET heap as its last collection left it, free space within it counted in, and what the collector holds from the system for it. Nothing is collected for the line | the runtime |
| collections, full | since the start, of any generation, and those through the whole heap | the runtime |
| video, textures, buffers | the video memory the engine counts as its own, and the textures' and the meshes' and other buffers' part of it | Godot's renderer |
| objects, nodes, resources | the engine's objects alive, of every class, and the nodes and the resources among them | Godot's monitors |

**What it cannot say.** Godot's count of its own allocations in ordinary memory is kept only in a debug build and is
nought in an export, so the difference between the process's own and the collector's heap - the engine's own
allocations, the graphics driver's in the process, the Lua states - is not split further in a line; the report of
section 7 splits it by what can be read. The video memory is the engine's own count, not the driver's.

**A tool** has the first seven figures and no engine's (`CMemoryFigures.HasEngine`); none writes the line yet.

Checked by `MemoryLogTests` - the line's wording with and without an engine's figures, a line owed at once, after
five minutes and a gigabyte up or down, the process read from the system - and in the client: the two lines and the
memory's, as above, on a start of the base game as Germany.

## 7. The memory report

*Ours*, asked for with the lines of section 6 - "a button in the debug utility to manually dump a "memory map" and
object counts": **a file `memory-<time>.log` beside the run's log that says what the memory is made of at one
moment**, never written over, for whoever looks into a game whose memory climbs. It is written

- **when a mod's page asks**, `OpenHOI3.Memory.Report()` (`modwindows.md`, section 6.11) - BlackICE's is Memory,
  under its Debug tab, with a button;
- **by itself the first time the process's own memory reaches 12 GB, and again at each 8 GB more**
  (`CMemoryWatch.ReportDue`), once a level however often the memory falls back under it and returns - no game played
  so far has come near twelve, so a player who never opens a page still has a report of the game that climbed;
- **on `--memory-report`**, a developer's switch, once what stands before it on the command line is done, and at a
  `--click=` script's step `memory`, at that place in the script - after a wait, what a game left standing has come
  to hold.

The run's log says where each went and how long it took - 131 ms on a new game of BlackICE's. It is made on the
main thread, in the frame that asks.

**Its parts**, each under a heading (`CMemoryReport.Text`; the first three from the content library, so a tool can
write them, the rest the client's, `CMemoryLog.WriteReport`):

| part | what it holds |
| --- | --- |
| why it was written | by itself at which figure, from a page, or by the switch |
| In all | the memory line of section 6 |
| The collector | the heap, each generation, the large and the pinned objects as the last collection left them, with the free space in each; collections by generation and the time paused; what was allocated since the start; **how many objects waited to be finalised** at the last collection - an engine's object the program's code let go of is freed only then; the machine's memory in use |
| The address space | **the memory map**: every allocation of the process's address space, summed - below |
| The most and the largest | asked for after the first report was seen - "naming the 10 most numerous/largest objects is also useful": **the ten classes there are most objects of** among those the program's code holds, and **the ten largest single objects whose size can be told**, each named - below |
| The machine | the two lines of the start |
| The minutes before | the figures that move - the process's own, resident, the collector's heap, video - a line a minute, the last 180 |
| The engine's objects the program's code holds, by class | every node, resource and other object of Godot's that C# holds a wrapper of, counted by class, the 40 commonest - `MeshInstance3D`, `ShaderMaterial`, `ArrayMesh`, `ImageTexture` at the head of a game's |
| The engine's other values it holds, by class | the same of the binding's values that are no objects: names, arrays, dictionaries - and **what the names say**: of the first 200,000 names met, the 20 texts most of them have. A name is made wherever a text is handed to the engine as a name - a signal's, a shader's parameter, a node's - so the texts tell which call makes them. They are counted as they are walked and none gathered: a game that leaks them holds tens of millions |
| The nodes in the tree, by class | every node under the root, the engine's inner ones too. **A class far commoner among the objects held than in the tree is nodes kept outside it** |
| The textures | the textures held, by class and size, those with the most pixels in all first, the 30 commonest sizes |
| The Lua states | each state open - the game's, those the AI runs side by side, the screens' - with the memory its own collector counts and the objects of the game's its scripts hold |

**The address space** (`CMemoryMapReader`, `CMemoryMapText`). On Windows every region is asked for in turn
(`VirtualQuery`) and gathered by the reservation it belongs to; on Linux the process's own map,
`/proc/self/smaps`, is read, a mapping an allocation (`CSmaps`). Each is the process's own, a mapped file or a
program file, with the addresses it takes and what of them is backed - committed on Windows, resident on Linux,
which commits nothing ahead. The report gives the three kinds' sums; the process's own by what each allocation has
backed, in six sizes; **the sizes that come more than once**, the 20 that hold the most - a driver's or an
allocator's blocks are one size many times over, so what grows by blocks shows as a count that grows; the 20 largest
allocations; and each file with 8 MB or more backed. On a new game of the base game's, on Direct3D 12, the process's
own 4.6 GB were 45 allocations of 64 MB, 47 of 15.8 MB, the collector's one reservation of 256 GB with 414 MB of it
backed, and little else (measured, 2026-12-21).

**The largest objects** (`CMemoryObjects`, `CMemoryTop`). Three kinds of the engine's objects can be sized, and the
Lua states with them:

| | its size | named by |
| --- | --- | --- |
| an image | the bytes it holds, counted | its width, height and format, and its file's name where it has one |
| a texture | its width by its height by the bytes a pixel takes in its format, a compressed one's by its blocks - **about** what the card holds for it, its smaller copies left out. A piece of another texture and a viewport's picture are left out, holding nothing of their own | its class, width, height and format, and its file's name where it has one |
| a mesh | its vertices by what each carries by its surface's format, and its indices at two or four bytes - **about** | its vertices, its own name where it has one, and the node that draws it |
| a Lua state | what its own collector counts, counted | its place among the states, in the order they were made |

A node, a material or a shader holds little of its own and is not sized: what there is much of in them shows in the
classes' counts. A size worked out is marked "about" in the list. On a new game of BlackICE's the classes are led by
21,424 `MeshInstance3D`, 13,008 `ShaderMaterial` and 9,503 `ArrayMesh`, and the largest object is a texture of 5616
by 2160 in two bytes a pixel, about 23 MB (measured, 2026-12-21) - so nothing single is large in a game that is
well, and one that is not shows either a class's count or an object's size out of that order.

**It names no folder.** A file mapped or loaded is listed by its name alone, and the report holds no path, no
player's name and nothing of the game played: it is made to be sent.

**What it found.** The first reports a player sent, of the game this was built for, showed the names held climbing
by a million a minute to 48 million, and nothing else out of order; a report of his save here, with what the names
say, gave five texts for all of them, the parameters of the battle plans' icons, and so the table that held them
(`docs/performance.md`, section 33). Before the names were walked without being gathered, a report at that size
allocated some gigabytes of its own - his last two, a minute apart, stand 6 GB apart.

**What it does not hold**: the .NET heap's objects by class, which the runtime gives only to a tool attached from
outside (`dotnet-gcdump`); a texture's bytes, the renderer's own list of them not being offered to a program - so
pixels are counted; and Godot's objects that no C# code holds, beyond their sum in the line.

**The objects held are read from the binding's own list**, which it keeps to free them at its end and offers nobody:
it is found by its shape (`CMemoryLog.Holding`), and the part says the list could not be read where a later binding
keeps it otherwise.

Checked by `MemoryLogTests` - a report's parts and its file's name, the address space summed from allocations given,
Linux's map read from lines written for the test, names counted, the ten classes and the ten largest objects taken
and worded, a report owed once a level, and this process's own
address space read on the system the tests run on - by `LuaStateTests`, a state's memory read and a megabyte kept in
it counted, and in the client on Windows, where `--memory-report` wrote every part above. **Not run on Linux**: the
map's reading there is tested on written lines alone.

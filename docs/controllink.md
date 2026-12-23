# The control link

Ours; the original has nothing like it. Another program on the same machine drives a running game: lets hours go by,
clicks, reads what the game holds, posts a command, takes a picture. It is for trying a mod or a change of the engine in
the real client, where `--click=` and `--screenshot=` can only play what was written down before the start.

## 1. Starting a run that is driven

| | |
| --- | --- |
| `--control=<port>` | opens the link on that port of 127.0.0.1, and on no other address |
| `OPENHOI3_CONTROL_TOKEN` | in the environment, at least 16 characters: what the driving program must know. Without it the link is not opened, and the log says so |
| `--control-parent=<process>` | the game quits when that process ends, so that no run is left behind |

Without the first nothing of this exists in a game. A run with it is a scripted one as with `--click=`: the window stays
as it was opened, the interface has no scale but `--uiscale=`'s and the map does not scroll at the screen's edges.

**Whoever has the token can do to the game all that its player can, and write a picture wherever the game may write.**
So the token is made anew for each run and never written down, and the link is not for a game between machines.

## 2. The lines

The first line sent is the token; the answer is `{"ok":true,"result":"OpenHOI3"}`, and a connection that sends anything
else is closed. Then a request is one line of JSON, `{"id":1,"op":"status"}`, and so is its answer:
`{"id":1,"result":...,"ok":true}` or `{"id":1,"ok":false,"error":"..."}`. Requests are answered one after another, in
their order. A line is a megabyte at the most.

Requests are carried out on the main thread, after the session's own part of a frame; one that reads or changes the game
waits for a frame on which no hour runs beside it (`mechanics/tick.md`, section 2).

| `op` | with | what it does |
| --- | --- | --- |
| `status` | | `phase` - `loading`, `menu` or `game` - and in a game the date, the hour, the country, the clock and the events that wait for the player |
| `clock` | `paused`, `speed` | the clock as a player sets it |
| `run` | `hours`, `seconds`, `untilEvent` | stops the clock and lets hours go by, several to a frame, for `seconds` at the most; `stoppedBy` says `done`, `time`, `event` or `the game's end` |
| `switches` | `switches` | the developer switches listed above `RunSwitches` in `src/CSession.cs`, in a game under way; not those of a run's start or end |
| `console` | `line` | a line of the console |
| `click` | `script` | a script of `--click=`'s |
| `elements` | `find`, `most` | the interface's elements shown whose name or text holds that: name, kind, what it lies in, box, text, and the interface file and line that declare it |
| `press` | `name`, `text`, `index`, `right` | clicks the middle of an element by its name, waiting up to three seconds for a button that takes no click yet and failing where it still takes none; `underMouse` is the element that took the mouse there |
| `screenshot` | `path`, `region`, `width`, `frames` | the screen's picture, `.png` or `.jpg` |
| `read` | `path`, `depth`, `most` | section 3 |
| `localise` | `keys` | the texts of those keys |
| `commands` | `find` | the game's commands and what each takes |
| `post` | `command`, `with` | section 4 |
| `answer` | `event`, `option` | an open event of the player's answered, its options counted from 0 |
| `quit` | | ends the run |

Every place on the screen is in points of the canvas, 1080 high (`mechanics/interface.md`), whatever size the window has.

## 3. Reading the game

A path of the public properties of `CGameState`, without regard to case: `Countries[GER].ResearchQueue`,
`Provinces[1861].Owner`, `Countries[*].Manpower`. In brackets stands a place counted from 0, a dictionary's key, or a
tag, a name or an id of what the list holds; `[*]` is every one. `Player` at the start is the country played. `depth`
says how far what is found is written out, and what lies deeper is given by its tag, name and id; `most` is how much of a
list is given. A name nothing has is answered with the names there are. It only reads (`CStateReader`).

## 4. Changing it

Only by commands, as everything else does: `post` makes one by its name and its constructor's parameters by theirs
(`CCommandMaker`), and carries it out at once if it says that it may be. `carriedOut` false is a command that makes no
sense as the game stands, or a playback, which takes none. What a command does not check - that a player could have given
it - is not checked here either.

## 5. A run that may not write into the install

`OPENHOI3_LUA_WRITES=<folder>` in the environment, with or without the link. A mod's Lua writes where the original's
does: BlackICE adds to a `lua_output.txt` beside the executable at every load. With the variable, what a script opens for
writing is made below that folder - a file it adds to is copied there first - and a script that reads a file it wrote
finds that one. It removes and renames nothing but what it wrote, and `os.execute` and `io.popen` run nothing, since what
a command writes cannot be told (`CLuaWriteGuard`). Without it a script's functions are Lua's own.

**What parts such a run from a player's:** a script that asks a command for something, a folder's listing or the making
of one, goes without it.

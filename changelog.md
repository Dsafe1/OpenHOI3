# Changelog

What changes in OpenHOI3 from one release to the next, for players and modders. The format is
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

A release is a tag `v<x>`, and its engine calls itself `openhoi3-<x>`. The builds published before 1.0.0 were early
ones for testing and have no section of their own.

## [Unreleased]

### Added

- In enhanced games, a mod can keep the AI from attacking or massing on stretches of front.
- In enhanced games, a mod can have the AI line up along a border before a war.
- In enhanced games, a mod can group the outliner's fleets and air units by command.

### Fixed

- A production licence for a unit you cannot build yourself now adds it to your queue.
- Event and decision tooltips name the country a war is declared on.
- In enhanced games, the AI no longer storms fortress lines at hopeless odds.

## [1.1.2] - 2026-12-25

### Added

- The launcher has a choice of graphics driver: Direct3D 12, Vulkan, Direct3D 11 or OpenGL.
- In enhanced games, a mod can offer a map mode that colours the land by faction.
- A mod's new version can take over your settings from the version you played last.

### Fixed

- A click on a column's icon in the Statistics screen sorts by it.
- Checkbox buttons now flip when their hotkey is pressed.
- The Home key centres the map on your capital.
- Event and decision tooltips name the ruling party whose organisation or popularity changes.
- Dropping a unit on its own commander in the order of battle moves it last.
- The outliner's arrows for moving fleets and air units follow their orders.
- A plains province without its own picture no longer shows the last province's.
- A fleet with every ship on upgrade no longer disappears; the ships rejoin it.
- Upgrading a carrier sends its air groups to the nearest air base.
- In multiplayer, the AI no longer runs players' armies after a load.
- In multiplayer, headquarters a player gave to the AI stay with it after a load.
- In multiplayer, a mod's pages show each player their own country.
- Battle plans are drawn over the units' counters, as in the original.
- In enhanced games, military access no longer stops attacks out of an ally's land.
- Loading screens show Chinese text correctly and centre lines that end in an ellipsis.
- In a Chinese translation, text in Western fonts is no longer drawn too small.

## [1.1.1] - 2026-12-21

### Fixed

- A game with battle plans on the map no longer takes more and more memory.

## [1.1.0] - 2026-12-21

### Added

- Linux builds on the releases page, beside the Windows ones.
- A mod's window page can move the map over a province.
- The enhanced mode can put message popups on the left or in the middle.
- The Arcade game mode can be chosen in the lobby.
- The log names the graphics card and says the game's memory every five minutes.
- A mod's window page can show the game's memory and write a memory report.
- A mod can list an earlier version's saves in the lobby, marked as compatible.

### Changed

- A locked IC or leadership slider keeps its amount when the total changes.
- A technology's unit figures stand indented under each unit type's name.
- With no `settings.txt` yet, the resolution is the monitor's, as in the original.
- A mod can declare its windows in `.ui` files, with styles, layouts and motion.
- A mod can offer several themes and densities, switched in the Video options.
- A mod can write its own window materials in `.shade` files.
- `OpenHOI3.UiCheck` checks a mod's declared windows without starting the game.
- A mod can give the loading screen a slideshow, the main menu a scene.
- A mod can give windows, buttons and sounds a look and motion of their own.
- A mod can give the map its own colours, a leaning camera and smooth motion.
- Unit counters, arrows and battles can move on the map, where a mod asks.
- A mod's own page can stand among the country screens or inside one.
- A Continue button can load the newest save, where a mod's menu has one.
- Saves, nations, ports and headquarters can be searched, where a mod has the box.
- Battle plans can be drawn on with a pen, where a mod has the tool.

### Changed

- A province right-clicked opens Diplomacy on its owner, in an enhanced game.
- A country screen opens with its tab's sound however opened, in an enhanced game.
- A paused game costs less, most of all with units selected.

### Fixed

- A click made while hours pass selects the unit that was under it.
- The statistics say which ship or wing sank each ship.
- The game follows the resolution and `fullScreen` set in `settings.txt`.
- A text box or button written `format = center` is set left, as in the original.
- The selection groups of Ctrl and a digit are kept in a save.
- The message log's category boxes follow `settings.txt` and are kept between games.
- The leader window comes up over the order of battle browser's second list.
- A queued technology that may no longer be researched no longer locks the queue.

## [1.0.0] - 2026-12-20

### Added

- **Initial release.** An engine for Hearts of Iron 3: Their Finest Hour that plays an install as it is - the base
  game from the main menu to the end date, alone or between machines, on the install's own script, interface
  files, Lua and saves, with a launcher that lists the mods to play. [`readme.md`](readme.md) says what is built,
  and [`docs/compatibility.md`](docs/compatibility.md) what is deliberately different from the original.
- **The enhanced mode**, for what goes beyond the original. A mod switches it on with the file
  `common/openhoi_enhanced.txt`; a game made without one is the faithful game. The larger things it has:
  - **The Wiki**: the playthrough as an encyclopedia - wars, battles, commanders, units, countries, a newspaper,
    war videos and the player's own notes.
  - **Replays of a whole game**: recorded beside its saves, watched through any country, taken over at any hour
    and given to somebody else as one file.
  - **Windows of a mod's own**, drawn by the mod's Lua, and pages of a mod's inside the game's own screens.
  - **More map modes**: a building's level, a resource's amount, the supply's and the weather's figures.
  - **Units dealt out again as units of one template**, from three or more selected in one province.
  - **A search in the leader window**, with a tick that lists the leaders already commanding a unit.
  - **The decision list folded into groups**, and a tick that takes a decision out of the alert.
  - **Event modifiers in the Strategic Effects window**, each with the day it ends, and a search of both lists by
    name or effect.
  - **Tooltips that show how a figure was worked out**: a production line's cost and time, a research line's, the
    consumer goods need, a unit's figures and its damage in a battle, the manpower need by branch. A tooltip or a
    popup taller than the screen can be read to its end.
  - **A country's own conversions**: energy into crude oil and crude oil into fuel, set by the player.
  - **More options**: a save some days before the month ends, a save by time played, scrolling at the screen's
    edge, where an event's window comes up.
  - **Rules of the lobby**: collect statistics, record a replay, the Wiki's fog of war. The statistics of every
    country, a value a day, and every finished battle are kept in the save.
  - **Fixes**: faults of the original mended in the economy, diplomacy, leaders, combat, the AI, script and the
    interface. Each is on unless the mod names it under `without`.
  - **Choices**: rules a mod may switch on under `with` - a ship's and a wing's defence that counts, seasons in
    the south, garrisons the AI moves by sea, and more.
  - **Figures and keys for a mod**: how many units a corps, an army and an army group may hold, and what a unit
    type of the mod's own is to the AI.

  [`docs/enhanced-features.md`](docs/enhanced-features.md) lists all of it: every fix and choice by name, how a
  player reaches each feature and what a mod supplies for it.

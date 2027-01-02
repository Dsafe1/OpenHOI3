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
- In enhanced games, a mod can name each country's new corps, armies and fleets its own way.
- In enhanced games, events and decisions have new effects, such as `if`, delayed events and damage.
- In enhanced games, a mod's decision can be taken against a chosen country.
- In enhanced games, a mod's modifier can be scaled with a variable.
- In enhanced games, a mod can fix the price of a unit already being built.
- In enhanced games, events can fire weekly for encircled or sieged provinces.
- In enhanced games, an event's units can appear elsewhere when their province is surrounded.
- In enhanced games, a mod can have the AI keep each corps together on the front.
- The debug menu can hide the command lines of garrisons.
- The debug menu can show the battle markers of every country's land battles.
- A game watched with nobody playing has the minimap and the map mode buttons.
- In enhanced games, the lobby can start and record an observer game, watched without fog.
- In enhanced games, a mod's page can set the volume of each sound effect.
- In enhanced games, a mod's page can read and set how the production sliders are automated.
- In enhanced games, a mod can stop a battle's sound when its window is closed.
- In enhanced games, events and decisions can ask for a minister's type.
- In enhanced games, a mission's dates take the mouse wheel and bigger steps.
- In enhanced games, the division designer shows and sets how divisions are named.
- In enhanced games, a mod can have refineries set how much crude oil is refined.
- In enhanced games, a mod can have battle plan texts take the chosen colour.
- In enhanced games, a mod can set the army a released country starts with.
- The battle plans' icon tool shows the icon under the mouse before you place it.
- In enhanced games, a mod can give the map its own climates and weather regions.
- In enhanced games, a mod can have the seasons turn gradually instead of in steps.
- In enhanced games, a mod can make the weather differ from year to year.
- In enhanced games, a mod can set how rain, mud, frost and weather fronts behave.
- In enhanced games, a mod can have good roads soften mud instead of preventing it.
- The map editor paints a mod's own climates and shows its weather regions.
- In enhanced games, a mod can add a convoy map mode to draw and remove convoys.
- In enhanced games, a mod can let players mark seas their convoys avoid or never enter.
- In enhanced games, a mod's convoy window can say why a convoy does not sail.
- In enhanced games, a mod can have the AI steer its convoys around dangerous seas.

### Fixed

- In enhanced games, events left open come back after a load or a multiplayer sync.
- In a game watched with nobody playing, units can be selected and the cursor is no longer stuck on busy.
- A save of a game no longer recorded offers no replay that ends earlier.
- Space no longer turns the debug menu's last clicked switch instead of pausing the game.
- Pasting into a text box keeps letters such as Š, ž and œ.
- The production screen no longer overwrites the slider automation on days the IC changes.
- In enhanced games, the slider automation counts the supplies other countries buy from you the same day.
- In enhanced games, an unplaced battle plan text goes when the window is closed.
- In enhanced games, weather fronts cross the date line.
- In enhanced games, low-pressure zones keep making new weather fronts after the first months.
- In enhanced games, ground frozen hard no longer shows as muddy.
- In enhanced games, "The game's own map mode" in a button's list switches to it.

## [1.1.4] - 2027-01-01

### Added

- A mod's new version can take over the battle plans you saved in an earlier one.

### Fixed

- In enhanced games, the decision list updates shortly after a decision, also while paused.
- In enhanced games, a province renamed by an event keeps its name after a load.
- The message of a bombing of a province with no units in it can be closed again.
- Texts on battle plans are black, as in the original, not red.
- In enhanced games, rebels no longer gain and keep impassable provinces beside a rising.
- Changing many leaders in a row no longer fills the video memory.
- The leader window opens without a pause in countries with many leaders.

## [1.1.3] - 2026-12-28

### Added

- In multiplayer, every player sees how far a game being synced has been sent.

### Fixed

- A production licence for a unit you cannot build yourself now adds it to your queue.
- Event and decision tooltips name the country a war is declared on.
- In enhanced games, the AI no longer storms fortress lines at hopeless odds.
- In enhanced games, ships of a type that cannot be built can be moved between fleets.
- In enhanced games, the faction invitation alert no longer names puppets, which cannot be invited.
- The orders window comes up over the order of battle browser, its checkboxes in reach.
- A unit's red cross says again when its attack or redeployment delay ends.
- A click on a message or a dialog brings it in front of the other windows.
- Loading several units onto a fleet or planes selects the fleet or planes.
- A unit placed from the deploy menu leaves its list at once, and quick clicks are no longer lost.
- In multiplayer, a player handing production to the AI no longer hands over everyone's.
- In multiplayer, what you handed to the AI stays so when the game syncs.
- In multiplayer, a new game no longer starts with your production sliders set by the AI.
- Country names lie across the map as in the original, most visibly Canada's.
- In multiplayer, one cause of players falling out of step at high speed is gone.
- In multiplayer, a player out of step is synced again instead of stopping the game.
- The interface updates its lists faster, with less stutter.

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
- A mod's theme can have windows and battle markers of its own.
- A mod's theme can have mouse cursors of its own.
- A mod can keep a density from windows too small to read it in.
- A mod can leave a window out of those drawn ahead while loading.
- A slider sets how much the map's camera sways, where a mod has it.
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

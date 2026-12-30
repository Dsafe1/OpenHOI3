# Mouse cursors

Read from `reversing/findings/FINDINGS-cursors.md`. Figures marked [exe] are hard-coded in the original;
[install] come from the install's files. Built in `Content/Cursors` (the files and their numbers), `Interface/Map/CMapCursor`
(the map's choice) and `src/Gui/CGameCursors` (showing one). At first this engine showed the system's arrow
everywhere.

## 1. The cursors

**Thirteen files, numbered by their place in a list** [exe], all in **`gfx/cursors/` of the install** [install]:

| # | file | | # | file |
| --- | --- | --- | --- | --- |
| 0 | `normal.cur` | | 7 | `attack_move.ani` |
| 1 | `busy.ani` | | 8 | `embark.cur` |
| 2 | `cant_move.cur` | | 9 | `exploration.cur` |
| 3 | `dragselect.ani` | | 10 | `deploy_valid.ani` |
| 4 | `selected.cur` | | 11 | `deploy_not_valid.cur` |
| 5 | `no_move.ani` | | 12 | `objective.cur` |
| 6 | `friendly_move.ani` | | | |

- **The install's folder alone**: the original hands the path to Windows, past its own search of the layers, so neither
  Their Finest Hour's `tfh/gfx/cursors/` nor a mod's is read - *inferred* from the two facts the reading gives. A mod
  cannot change them; BlackICE ships the same files anyway.
- **A missing file is the system's arrow**, and is said in the log [exe].
- **Windows loads and animates them**: a `.cur` is an icon directory whose pictures carry a hotspot, an `.ani` a RIFF
  `ACON` of such pictures with how long each step shows, in sixtieths of a second, and in what order (`CCursorFile`).
  Every file of the base game and BlackICE is one 32 by 32 picture in 32 bits; `deploy_valid` steps there and back
  through nine pictures; `friendly_move` and `attack_move` hold their sixth picture fifty sixtieths. Here the pictures are
  read the same way - 1, 4, 8, 24 or 32 bits with their mask, or a PNG - and shown by the engine's own cursor, an
  animated one stepped through at its own pace. *Ours:* a pixel whose mask would invert the screen under it is clear.
- **`cant_move` (2) and `exploration` (9) are loaded and never shown** [exe].

## 2. When each is shown

- **While anything loads** - the game's start, a game being made or loaded: **busy** (1) [exe].
- **The front end and its screens**: **normal** (0), set as the front end becomes the screen [exe]. The original's lobby,
  login and multiplayer screens set busy and normal around their own waits; this engine's networking is its own
  (`multiplayer.md`), and they are not followed.
- **In a game**: the map's choice, **made afresh every frame** (section 3) [exe]. *Ours:* not while the game's hours run
  beside the frame - the rule reads the game - when the cursor keeps what it last was (`tick.md`, section 2).

## 3. The map's choice [exe]

The first test that answers wins (`CMapCursor`):

1. **A drag under way** - the left button held and moved far enough to be one (`selection.md`, section 2): **3**
   `dragselect`.
2. **Nothing selected, or the button down and not yet a drag**:
   - nothing being placed from the deploy menu: **0**;
   - something being placed, and no province under the pointer: **none set** - the last one stays;
   - else **10** `deploy_valid` where it may go there, **11** `deploy_not_valid` where not - the test the map's green
     shows. **So the deploy cursors appear only with nothing selected.**
3. **A province selected** (and no unit): **0**.
4. **The pointer over the interface**: **4** `selected`.
5. **The first selected unit, or any above it in the order of battle, under the AI's command** (an agent of its own):
   **12** `objective`, whatever is under the pointer.
6. **Under the pointer**: one of the player's own units, or a building's picture or a battle's marker, **4**; another
   country's unit stands for the province it is in; else the province. None: **4**.
7. **A fleet selected**: over sea, **6** `friendly_move` where the seas join (`fleetsandair.md`, section 1), else **5**
   `no_move`; over land, **5** unless the province has an owner, a port and a naval base above nought, and the seas join
   - then **6** where the player holds it, else **6** or **5** by whether the fleet may move there.
8. **An army aboard ships** (its province is sea): **8** `embark` over a province with an owner, a port and a naval base
   above nought that the player may enter; else **5**.
9. **Anything else** - an army on land, an air unit:
   1. the player holds the province: **6**;
   2. the player is at war with its holder, or either is the rebels: **7** `attack_move`;
   3. the player has military access through its holder: **6**;
   4. an army over a sea: **8** where a fleet of the player's there can carry the first selected unit, else **5**;
   5. against the owner: an alliance, military access, a truce or a puppet either way **6**; any other owner **5**; no
      owner **6** - so an air unit over a sea is **6**.

**With nobody played** - ours, the original having no such game: a game watched, or a playback of one - tests 1 to 3 are
the same and anything selected is **4** wherever the pointer is, nothing there taking an order. The cursor is chosen in
such a game too, or the loading screen's busy one would stand for all of it.

**What looks wrong and is built so**:
- Over a battle's marker, a building's picture, a port or an air base the cursor is **4**, not a move, whatever is
  selected.
- An army at sea is **8** only for a port it may enter: a beach is **5**.
- The AI-command test (12) asks the first selected unit's chain only.
- With something being placed and nothing under the pointer, the last cursor stays.
- With units selected the interface is **4**; with nothing selected **0**.

## 4. The setting

`game_cursors = yes` or `no` in `openhoi_settings.txt` (`gameoptions.md`, section 5) - **ours**, asked for by the user:
`no` leaves the system's arrow everywhere. Read as the program starts, in any game, a faithful one too, as the
window's mode and the interface's scale are; written always. With no file, the original's cursors. **The game options'
Video tab sets it** where a mod declares the box, `openhoi_cursors_checkbox` (`gameoptions.md`, section 3; asked for by
the user): ticked is the original's cursors, and Apply puts the choice in force at once.

## 5. A mod's own cursors

*Ours*, asked for by the user for BlackICE's look: **in an enhanced game a mod's own cursor, by the
original's name in `gfx/openhoi/cursors/` of the frontmost layer that has one, stands for the install's**
(`CCursorFiles.ModFolder`); a name the mod does not give stays the install's. The original reads only the install's own
`gfx/cursors` - a mod's `gfx/cursors` is never opened, by it or here - so a mod has no other way to give its cursors, and
a folder under `openhoi/` keeps it valid in the original. A faithful game reads the install's alone.

**A theme of the mod's may have its own** (`uilanguage.md`, section 8.2), asked for by the user ("Each theme should have
their own cursor version"): `cursors` in the `theme` names the folder, whose files have the original's names:

    theme = { name = "military" cursors = "gfx/openhoi/cursors/military" }
    theme = { name = "restored" cursors = "original" }

- **A name its folder does not hold** is said in the log, and is the mod's own of `gfx/openhoi/cursors/`, or the install's.
- **`original`** is the install's own set, with the mod's passed by. Nothing of the install need be copied for it.
- **A theme that names none** has its parent's (`parent`), and where no parent names any the mod's own.
- **In force with the theme** (`CGuiContext.Cursors`, `CGameCursors.Take`): from the first loading screen on, as the theme is known - before
  that, for a second, the system's arrow -, and at each switch in the options, Back putting the old ones back; the one shown changes with the next frame.
- The hot spot, the pictures' size and an animation's pace are each file's own, as the original's are: no density and no interface
  scale changes them. A mod keeps the original's 32 by 32 with the hot spot at (1, 1), (16, 16) for `busy` and (14, 14) for the two `deploy` ones.

Tested on bytes made in the tests (`CursorFileTests`), and the theme's choice in `UiThemeTests`.

## Ours

- The selection here holds units apart from provinces and holds no port, building, battle or air base; the original's
  kinds for those (its tests 3 and 9) have nothing to answer here.
- "The first row's unit" is the first selected unit.
- The original sets busy around a save and a game's launch from the front end; here a save takes no frame, and a launch
  is a loading screen, busy.
- Not looked at on screen: a screenshot does not take the pointer, so how the pictures look was not set beside the
  original's. Tested: the files' reading on bytes made in the tests, the map's choice, and the setting.

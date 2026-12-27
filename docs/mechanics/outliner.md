# The outliner

The list down the right of the in-game screen: the player's battles, units, allied objectives and bombings, a section
each. Window `outliner` in `interface/outliner.gui`. Read whole in one wave of three readers
(`reversing/findings/FINDINGS-outliner.md`), against three screenshots of the original: a land battle row and its
tooltip, the land units' tree and an army's tooltip, the naval units' counts. Every figure in them is accounted for.

## 1. Where it is, and when

- **The top bar's `topbar_outlinerbutton`** opens and closes it, showing frame 2 while it is open and frame 1 while it is
  shut. The outliner is made with the top bar.
- **While any country screen is open** - production, technology, diplomacy, politics, intelligence, theatres - or the
  ledger, the outliner is shut and the button hidden; when the screen goes, the button comes back, and the outliner
  opens again if it was shut that way.
- **Open or shut from one game to the next**: the player's `settings.txt` key `outliner = { ... }` holds 10 when it is
  open (section 3). **Shutting it takes 10 out and opening it puts 10 back**, at once, and the file is written with them
  as the game is left (section 3) - so the outliner opens in the next game as it stood when the last
  one was left. Shut by a country screen counts as shut: a game left while one is up starts the next with the outliner
  shut [exe], kept (section 8).
- The window stands at the top right where its file puts it; the list's height is at most
  `((screen height - 358) / 16) x 16 - 48` - 672 at 1080 - and the window's foot (`outliner_bottom`) is put under the list.
  *Hardcoded*: the height; *mod-able*: everything in the file.

## 2. The sections

Nine, always in this order, each with a title row, and **shown only where its switch is on and it has an entry**:

| | section | title key | switch |
| --- | --- | --- | --- |
| 1 | land battles | `OL_COMBATS` | `outliner_view_landcombat` |
| 2 | sea battles | `OL_NAVAL_COMBAT` | `outliner_view_navalcombat` |
| 3 | air battles | `OL_AIR_COMBAT` | `outliner_view_aircombat` |
| 4 | land units | `ARMIES` | `outliner_view_landunits` |
| 5 | fleets | `NAVIES` | `outliner_view_navalunits` |
| 6 | air units | `OL_AIR_UNITS` | `outliner_view_airunits` |
| 7 | allied objectives | `OL_ALLIED_OBJECTIVE` | `outliner_view_ao` |
| 8 | our bombings | `OL_WE_BOMB` | `outliner_view_bombonus` |
| 9 | hostile bombing | `OL_BOMB_ON_US` | `outliner_view_bombonthem` |

A switch's tooltip is its section's title. **The two bombing switches look swapped** - `_bombonus` is our bombings -
and are built so. A title row (`outliner_header_entry`) shows the title in `entry_text` and nothing else: no count, no
tooltip, no collapse.

**What each holds:**

- **Battles** (1-3): every battle a unit of the player's is in, once, in the order met walking the player's units: a land
  battle in 1, a sea battle in 2, an air battle in 3.
- **Units** (4-6): the player's units in the order of its list. A unit is a **root** where it has no superior, or where it
  is a fleet or an air unit whose superior is a land unit. Land units: the roots that are land units. Fleets and air
  units: their roots, but not one with an AI agent above it (none, for the player's own) and not an air unit whose base is
  a carrier. **Each root is followed by its subordinates, depth first in their order, where the unit is expanded** - a
  collapsed unit hides all below it. A fleet or air unit under a land headquarters is listed twice: in the land tree and
  as a root of its own section.
- **Allied objectives** (7): first those asked of the player, then those it asked; one row a record - a province -
  an emptied record of the first kind among them, which the original keeps once its last asking is taken back
  (`provinceview.md`, section 6).
- **Bombings** (8, 9): every bombing a unit of the player's is in - in 8 where that unit is an air unit of the
  player's, else in 9. One with no unit of the player's in it is not listed.

The file's `outliner_province_entry` (with `occupied` and `siege`), `outliner_standard_entry` and `outliner_unit_entry` are
never used: no code names them.

### 2.1 Fleets and air units by the order of battle

*Ours: an enhanced game's choice `outliner_hierarchy`* [mod: `common/openhoi_enhanced.txt`, named under `with`]. Sections
5 and 6 are trees as section 4 is, in place of a flat list of roots:

- **The roots are the units with no superior** that are a fleet - in section 6 an air unit - or have one anywhere under
  them, in the order of the country's list. A theatre with none is not in the section.
- **Expanded, a headquarters shows only the subordinates that are or lead to one**, depth first in their order. A fleet's
  own subordinates, the air groups its carriers hold, are all shown; such a group is not an air unit of section 6, as in
  the original, and brings no fleet into it.
- **A headquarters' figure there is the ships or the wings of every unit under it that the section lists**, a whole
  number, and its tooltip is the row's whatever is under the mouse, its strength being on its row of section 4. Its name
  is written as there, the AI's green and the aggression's star with it.
- **Every row is indented** by `outliner_browser_offset`, a land headquarters' or not.
- **A unit is expanded in one section by itself**: a theatre can stand in all three, and opening it in one leaves it shut
  in the others. Without the choice the state is the unit's, as the original's is.
- Section 4 is as it was, a fleet under a headquarters in it too.
- **What it costs**: nothing more. On an export, BlackICE's start as Germany paused with every unit collapsed, three runs
  of each in turn: 0.08 to 0.09 ms a frame with the choice, 0.14 to 0.15 without, for fewer rows stand. With every
  theatre opened it lists more rows than the flat list and costs more; not measured.

## 3. The switches and `settings.txt`

`outliner = { 1 2 3 ... 10 }` in the player's `settings.txt`: 1 to 9 a section switched on, 10 the outliner open, in no
order. With no such key: open, with land units, fleets and air units (`{ 10 4 5 6 }`). *Hardcoded*: that default.

**The list follows the outliner as it changes** [exe]: a switch turned on puts its number on the end of the list where
it is not there, one turned off takes it out, and opening and shutting do the same with 10 - so the file's numbers stand
in the order they were last turned on, as the original writes them (`COutlinerSettings`). The list is the player's
settings', written whole with the rest **as a game is left**, as the original's in-game screen writes them on its way out
(`settings.md`) - not as each switch changes. Checked on the player's own `{ 2 3 7 8 9 1 10 }`:
shut and left, `{ 2 3 7 8 9 1 }`; shut, opened, Land Units turned on and left, `{ 2 3 7 8 9 1 10 4 }`.

A switch is a checkbox at the top of the window, read each frame; a change shows within a frame. The file's
configuration window (`outliner_configuration`) is made and never shown in the original, and is not built here.

## 4. When the rows are made again

Each frame while it is open the outliner gathers what each switched-on section would hold. **The rows are made again only
where that differs** from what is shown - a section's count, or the thing behind a row, in order (allied objectives by
count alone) - **or a country's control has changed hands**; otherwise every row brings its figures up to date. A unit
expanded or collapsed changes what the land section holds, so it is made again. The list keeps its scroll.
*Ours*: a row that is still there is kept and not made anew, its figure written as a new row's is; an allied
objective's is made each time (`docs/performance.md`, section 41).

## 5. A unit's row

Two windows: `outliner_unit_entry_bg`, whose button `outliner_standard` is the whole row, and in it
`outliner_top_unit_entry` with `expand_button`, `entry_text`, `info_text` and `movment`.

- **`entry_text`**: the unit's name cut at 21 characters to its first 18 and `...`; on a land row where the unit or any
  unit above it has an AI agent, first `§G`, never closed - **the player's own too**, a headquarters he has handed to the
  AI and all under it, for nothing asks whose unit it is (built, read on the listing; ours greens it once the
  AI's pass has taken the headquarters up, and when the original's agent comes was not read); otherwise, where the unit
  has an aggression of its own, a star after the name - `§R*§!` above a tenth, `§B*§!` below minus a tenth, `§g*§!` between
  (built, read on the listing; `reversing/findings/FINDINGS-outliner.md`, B.2); a unit in one of the player's
  selection groups `(§Yn§W) ` after that - the first group of ten holding it, no space before, one after. A fleet's or an
  air unit's row has neither the green nor the star.
- **`info_text`**: a land unit's strength as a share of the most its brigades may have, in percent to one decimal, cut:
  `100.0%`, `99.9%` - **red when the row is made** where its strength, against the most its brigades have had, is under
  its shatter threshold (`landcombat.md`), and written plainly once the strength changes; a fleet's ships and an air
  unit's wings as whole numbers.
- **`movment`** shown exactly while the unit has a way, asked every frame for every row. A fleet's or air unit's row
  sets it only as it is shown, but the outliner's pass sizes the list each frame, which shows every row in view again
  (`reversing/findings/FINDINGS-outliner.md`, B.4; the user saw it so in play).
- **`expand_button`**: frame 1 collapsed, 2 expanded, set when the row is made; disabled where the unit has no
  subordinates. A click turns the unit's expanded state over, and nothing else. **The state is the unit's and is never
  saved**: every unit starts collapsed. *Ours*: kept by the client, not in the game.
- **Indented**: a land row moves right by `outliner_browser_offset`'s x (10) for each unit above it; fleet and air rows
  never.
- **A left click** on the row, for a unit of the player's: the selection is that unit alone, and the map centres on it.
  No Shift, Ctrl, double click or right click.

**The tooltip**: over `movment` while moving, `OL_UNIT_MOVING` with the next province; over `info_text`,
`SHATTER_TOOLTIP` (its strength against its threshold and the threshold's three parts); anywhere else `OL_ARMY` -
`$COMMANDER$` `OL_COMMANDER` with the leader's name, or `OL_NOCOMMANDER`, and `$PROV$` where it stands - and while moving
a line more, `OL_ARMY_MOVE` with the last province of its way. A fleet's and an air unit's whole row: `OL_NAVY` /
`OL_NAVY_MOVE`, `OL_AIR` / `OL_AIR_MOVE`, the same way.

## 6. A battle's row

Window `outliner_combat_entry`: the province's name in `entry_text`, the figure in `info_text`, the whole row a button.
Which side the player is on is fixed when the row is made.

- **Land**: the attacker's share (`landcombat.md`), x 100 and cut to a whole number: `§G7%§W` where the player attacks,
  `§R-7%§W` where it defends. **The colour says the player's side, not how the battle goes.**
- **Sea and air**: the two sides' ships or planes, the attacker's first, the player's green: `§G a §W - §R d §W` or
  `§R a §W - §G d §W`. An air row starts at `0 - 0`.
- **Bombing**: the province alone; no figure, no tooltip.
- **The tooltip**, land: `OL_LAND_COMBAT_ATTACK` or `OL_LAND_COMBAT_DEFEND` - `$PROGRESS$` the attacker's share to one
  decimal, not negated; each side's highest ranked leader or `NO_COMMANDER`; `$ENEMY$` the adjective of the first of the
  other side's countries still fighting, `NONE` where there is none; each side's brigades at the front and in reserve.
  Sea and air: the battle's name, then each side's leader where it has one and its count of `OL_SHIPS` or `OL_WING`, the
  attacker's above a `-`, the player's green.
- **A left click**: the selection let go, the battle's window opened, the map centred on it. An air battle's row does
  nothing while that battle's window is already up.

## 7. An allied objective's row

Window `outliner_allied_objective_entry`: the province's name, `§R` where it was asked of the player, `§G` where the
player asked it. The tooltip: the countries that asked, each `§Y` named, joined by `, ` and ` and ` before the last,
`OL_AO_THEY_REQUEST`; or `OL_AO_WE_REQUEST` and the countries asked; then `OL_AO_DEFEND` where the province's controller
is in the player's faction, else `OL_AO_ATTACK`; then the province, `§Y` named, and a full stop. A click centres the
map on it.

## 8. Kept as the original does it

The bombing switches' names; the land row's minus where the player defends and the tooltip's figure without it; the
shatter red only until the strength changes; the expand frame only when the
row is made; the doubled space in " and "; the name cut at 21 with no regard to the box's width; a fleet or air unit
listed twice when a land headquarters commands it; `NONE` for an enemy with nobody left; **an outliner shut by a country screen written as shut** when the game is left
with the screen up. *Not kept*: the ten title rows
the original makes and never frees on every opening; the configuration window.

## 9. Not built

~~A unit's aggression star~~ (built, section 5). The custom game's bar.

**A row standing for a naval or an air base is not made on purpose by the original either**: its rebuild makes a fleet
or air row for a unit and nothing else - each row's constructor has one caller, handed the unit it walks (read on the
listing). The base row is what a fleet's or air unit's row becomes **when its unit has gone**: its name the
province's, its figure `0`, its tooltip `OL_NAVAL_BASE` or `OL_AIR_BASE` with the base's count of units, a click
selecting the province - and it stays, because such a row's test of whether it is still wanted answers yes outright for
a province with the base built. Not built, by decision: a leftover row (`docs/enhanced.md`). ~~The press-and-drag of a unit's row onto another~~ is built: a
unit's row picks its unit up as the unit panel's child rows do, to be dropped on the order of battle browser's rows
(`oobbrowser.md`).

## 10. The player's own order and groups: the enhanced mode's

**Ours.** A country with dozens of fleets and air units has a list too long to find one in. In an enhanced game whose mod
declares the window `openhoi_outliner_group`, the player arranges the naval and the air section himself. Land units stay as
section 2 has them: their list is their order of battle. **It is about what is shown and nothing else**: no commander, order or
AI is changed or asked.

**What is kept.** Each country has a layout of its fleets and one of its air units (`COutlinerLayout`): in order, units and
groups, and in a group its name, whether it is open, and its units in order; and whether the section itself is open. A group is
never in another. Each is empty until the player first changes it, and the list is then the original's. A layout names units by number:

- **A unit it does not name is listed after all it does**, in the original's order: so new units come last, in no group.
- **A unit made out of one in a group joins that group**, straight after it: by the split, the new-unit button, the
  restructuring, and an AI that divides a fleet or an air unit it was given.
- A number whose unit is gone is passed over, and taken out at the player's next change. One whose unit is there but not listed -
  an air unit aboard a carrier - is kept, so that the unit comes back to its place.

**By headquarters.** A button on the section's title shows the same units under the headquarters straight above each, and a second
press the player's groups again. Fleets and air units change each on their own, and each of the two lists keeps its own order
(`COutlinerLayout.Headquarters`), so nothing arranged in the one is lost in the other. Only the unit straight above counts: a
fleet under Home Fleet, under Admiralty, under Home Command is listed under Home Fleet. A headquarters is there while it has a
unit of the section's kind, and one that comes to have any stands last; a unit under none is in the main list, and one that
changes its commander changes its place in the list with it. The player moves, closes and sorts a headquarters as a group, but
cannot make, rename or delete one here, and a unit moves only among those of its own headquarters: **who commands it is never
changed by the list**. What is said below of a group is true of a headquarters but for this.

**The command** is `CArrangeOutlinerCommand`, one change at a time: a group made (at the top), renamed, opened, closed, sorted,
deleted or moved, units moved together, the section opened or closed, or shown by headquarters or in groups. It
changes the list that is shown. Before it, the layout is brought up to date with the units there are, which shows nothing different. A
deleted group's units stay in the main list where it stood. A name follows a production note's rules (`buildqueue.md`, section 10)
and holds 40 characters; one left empty is refused. A faithful game refuses the command.

**Sorting** a group is done once, when it is asked: what joins the group later is last in it. By name, a number in a name goes by its
value (`CUnitNameOrder`), so JG 26 is before JG 132, and capitals make no difference. By size, the most ships or wings first, and
by name where they have as many.

**The rows.** A group's row has its name, then its units and their ships or wings together, as `3 · 34`: only the units listed are
counted. Under an open one its units stand 10 further right. A group with nothing in it is listed, and so is its section's title.
A closed section is its title alone, with the same count for all its units. A new group opens its section.

**The mark.** A closed group or section has one while a unit in it fights - a battle, or bombing - or else while one moves. It
changes as they do. The tooltip says how many fight and how many move, on an open one too.

**The selection.** The rows of the units selected on the map are marked. It is one selection, the map's: what is selected in the
outliner takes orders, and what is selected on the map is dragged. As anywhere, it holds one kind of unit.

| The player | does |
| --- | --- |
| clicks the button over a section's title | a box opens there for the name of a new group |
| clicks a group | it opens or closes |
| clicks a section's title | the section opens or closes |
| clicks the button left on it | the section is shown by headquarters, or in groups again |
| clicks a group with the right button | a menu: rename it, in a box over its row, sort it by name or by size, or delete it |
| clicks a unit with Ctrl | it joins the selection, or leaves it |
| clicks a group with Ctrl | its units join the selection, or leave it where all are in it (`COutlinerSelection`) |
| types a name | Enter or a click elsewhere keeps it, Escape does not |
| drags a unit or a group | it lands where the line is, or in the group that lights up |
| drags a selected unit | all the selected units land there together, in the order the list had them in |

**Where a dragged unit lands** (`COutlinerDrop`): over a unit, before it in the row's upper half and after it in the lower, in the
same group; on the middle half of a group's row, last in that group; on the upper quarter, before the group; on the lower quarter,
first in it where it is open and after it where it is closed. By headquarters it lands only among those of its own, first
where it is let go over that one's row; of several selected only those under the same one go along. A group lands before or after the whole of another and never in it.
The section's title is its top, the row after the section its end; nothing lands in another section. A press is a drag once the
mouse has moved 4 points, and one let go over its own row is a click. Escape ends a drag. Held within a row of either end of a
longer list, or 24 points beyond it, the list scrolls a row every 0.12 seconds. While a row is dragged
or a group's menu is open the outliner shows no tooltip.

A unit dragged while the order of battle browser is up may still be dropped there (section 9); over the browser it is the
browser's alone.

The windows a mod declares, each put over the outliner's rows, which are 200 wide and 16 high:

| Window | In it |
| --- | --- |
| `openhoi_outliner_group` | `group_row` the button, `group_arrow` of two frames (closed, open), `group_name`, `group_count`, `group_mark` of two frames (moving, fighting) |
| `openhoi_outliner_section` | `section_row` the button, `section_arrow`, `section_count`, `section_mark` as a group's; put under a section title's text |
| `openhoi_outliner_selected` | what is put under the text of a selected unit's row |
| `openhoi_outliner_new_group` | `new_group` the button, over a section's title |
| `openhoi_outliner_switch` | `switch_list` the button, over a section's title; `switch_mode` of two frames (groups, headquarters) |
| `openhoi_outliner_naming` | `group_name`, an edit box |
| `openhoi_outliner_menu` | `rename_group`, `sort_group_name`, `sort_group_size`, `delete_group` |
| `openhoi_outliner_hq_menu` | the same for a headquarters: `sort_group_name`, `sort_group_size` |
| `openhoi_outliner_line` | the line where a row would land |
| `openhoi_outliner_drag` | `drag_name`, the name of what is dragged |

Its words: `OPENHOI_OUTLINER_NEW_GROUP`, `_NAMING`, `_RENAME_GROUP`, `_SORT_NAME`, `_SORT_SIZE`, `_DELETE_GROUP`; the tooltip of
a section's title, `_SECTION`; `_MOVING` and `_FIGHTING` with `$NUM$`; and the tooltips of a group of fleets and of
air units, `_FLEETS` and `_AIR_UNITS`, with `$NAME$`, `$UNITS$`, `$PARTS$` and `$STATUS$`, which is
those two lines; `_HQ_FLEETS` and `_HQ_AIR_UNITS` the same for a headquarters; and the switch's, `_IN_GROUPS` and
`_IN_HEADQUARTERS`, by what the section is shown in. Saved: `savegame.md`, section 34.

Not built: a mark for units short of supply, a group in a group.

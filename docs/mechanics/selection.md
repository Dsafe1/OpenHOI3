# Selection: the click, the drag box, Shift and several units

What the player selects on the map and what the screen does with several units selected. Read for this project in
the fact base's selection wave (`reversing/findings/FINDINGS-selection.md`, sections A and B), on the
user's decision: "implement the drag-box-selection; implement the shift-multiselect for units (combines
with the drag box)". The province's own click and Shift-click are `provinceview.md`, section 1; the single unit panel
is `unitpanel.md`; carrying several units at once is `transport.md`, section 12.

Every rule here is the executable's own, **hardcoded**, unless it names a file: nothing in `defines.lua` touches the
selection. What a mod may change is the interface - `multi_unitpanel` and `unitpanel` in `unitpanel.gui`,
`unitlist_start` and `unitlist_offset` there, the sprites, the localisation keys named.

## 1. What a selection is

A selection is a list, **in the order its things were selected**, of things **of one kind**: land units, fleets, air
units or provinces. A thing joins only where the list is empty or the first thing is of its kind - so provinces join
only provinces, and a fleet never joins land units. `confirmed`

**Only the player's own units may be selected.** A plain click on another country's counter empties the selection and
selects nothing; with Shift it does nothing. `confirmed`

Land units of every level are one kind: a theatre, an army group, an army, a corps and a division may be selected
together. A fleet in port and an air unit at its base are fleets and air units like any other.

## 2. The left button

**A left press stores the point of the map under the pointer; its release is what acts.** At the release the gesture is
**a drag where the pointer's point of the map has moved 2.0 map units or more** from the press - exactly 2.0 counts -
and otherwise **a click**. Map units are the map's own pixels, so the threshold is a long move close in and a tremor
from far out. `confirmed`, the figure a literal of the executable's.

### 2.1 A click

What is under the pointer is looked for in order, the first hit winning: a battle's marker, then counters and the
pictures of buildings, then the province (`mapunits.md`, section 3; `combatview.md`, section 8).

**With Shift and something under the pointer:**
- already selected - taken out;
- not selected and of the selection's kind (or the selection empty) - **added, nothing let go**;
- otherwise - nothing at all.

**Otherwise** (no Shift, or Shift with nothing under the pointer): the selection is let go - and the province view, the
orders window and the side menus with it - and what is under the pointer is selected where it may be. **With Ctrl, a
land unit brings every land unit under it**, in the order of battle's own order, each followed by its own command before the next, each where it is not
selected already: a headquarters with its whole command. `confirmed`

Where the click lands:

| on | plain click | Shift-click |
| --- | --- | --- |
| the player's unit's counter | that unit alone | added if of the kind, out if selected, else nothing |
| **the one selected unit's own counter** | **the next of the player's units in that province**, wrapping (`mapunits.md`, section 3) | **the next unit added** |
| another country's counter | nothing selected | nothing |
| a port or an airfield | the next of the player's fleets in the port, or air units based there (`fleetsandair.md`) | with units selected, nothing |
| a battle's marker | its window | its window only with nothing selected |
| a province | that province alone | `provinceview.md`, section 1 - with units selected, nothing |

There is no double click.

### 2.2 The drag box

**While the button is held and the gesture is a drag**, the box is drawn: **a white outline two pixels wide**, a
rectangle on the map between the press's point and the pointer's, square to the map. No fill. `confirmed`

**At the release**, in order:

1. **The old selection is let go, unless Shift is held and units are selected.** So Shift and a box add to selected
   units, and Shift and a box over selected provinces let them go first. The province view, the orders window and the
   side menus go with it - the deploy menu stays shut.
2. **Three walks of the player's units**, in the order the country lists them, every level of the order of battle:
   1. **land units standing in a land province**;
   2. **fleets**, at sea or in port;
   3. **air units**, in the air or at their base.

   Each is selected where it may join the selection (section 1) and **its point lies in the box grown by 2 map units on
   every side**. A unit's point is its province's unit point (`map/positions.txt`'s `unit`); **a fleet in port is at the
   province's naval base and an air unit at its base at the province's air base**, where the positions file puts them.
3. Nothing else: no province is ever taken by a box.

So **a box over land and sea takes only the land units**; fleets only if no land unit is in it; air units only if
neither. With Shift and units selected, theirs is the kind that wins. The box takes headquarters with their divisions,
units in a battle and units aboard an air unit; it leaves land units aboard a fleet, which stand in a sea province.
`confirmed`, but for the last two, *inferred* (`FINDINGS-selection.md` A.11).

## 3. The right click with several selected

**Every selected unit, in selection order, is given the right click on its own**, as if it were alone
(`movement.md`, `fleetsandair.md`): each land unit is sent there, or halted where it stands, or refused. With the
orders window up the click is the window's, as with one unit. `confirmed`

**Fleets and air units without Shift: the window comes up for the first selected unit that asks for it, and no unit
out of a battle moves** - each later one finds the window already up and does nothing, the window keeping its first unit.
**A unit in a battle is still sent**, wherever it comes in the selection: a fleet in a battle as with Shift, an air unit
in a battle straight there (`fleetsandair.md`, section 4). With Shift every fleet is sent straight there; **an air unit
is not** - its click never reads Shift, and one in no battle brings the window up all the same. `confirmed`
(`reversing/findings/FINDINGS-movement.md`, section 13.2). *Corrected*: this said every air unit was moved with
Shift, after the fact base's selection write-up, which its own `FINDINGS-seaair.md` section 1 contradicted; the client
had built the window for every air unit and so never followed it. Before that was corrected, a later unit was skipped once the
window was up, a fleet or an air unit in a battle with it.

The map's tooltip with several selected reads only the first: its warning line and its distance (`tooltips.md`,
section 7).

## 4. On the map

**Every selected unit's counter wears the white ring**; every unit under a selected one, not itself selected, the
second colour's ring (`mapunits.md`, section 2; `hierarchy.md`). **The lines of the hierarchy are drawn for the first
selected land unit only.** Each selected unit on the move shows its way.

## 5. The panels

**One unit selected: the single unit panel** (`unitpanel.md`). **Two or more: the multi-unit panel** -
`multi_unitpanel`, at its file's place - **and a row for each selected unit**, in selection order; the single panel is
never up with two selected, and with its battle rows, brigades and children absent. `confirmed`

### 5.1 The rows

A row is the single panel's header, the `unitpanel` window, for one unit (`unitpanel.md`, section 3), its name not to be
typed in. The rows stand one under the other from `unitlist_start` (0, 144) - `unitlist_offset` (16, 40) apart - as many
as fit: `(screen height - unitlist_start.y) / unitlist_offset.y - 1`, 22 at 1080 lines. **Where there are more**, the
rows move right by `unitlist_offset.x` and `multiunit_slider` stands at their left, `unitlist_offset.y` times that many
high; the first row shown is `trunc((rows - fit) x value / 100)` of the slider's value, its end buttons stepping 1 of
its 100, and **the mouse wheel over the rows moves exactly one row**. The rows are laid out and filled again every
frame. `confirmed` (*Ours*: made only while in view, and filled again only where something can have changed - section
9.) **The value is the original's, nought at the top**: a bar that runs up and down has its least value at the bottom here
(`interface.md`, section 2), so the panel reads the original's value as how far the bar is from its most, as a list box
does, and its first slider is made at its most. At first it read the bar's own value, and the slider stood at
the bottom while the rows were at their top and ran the wrong way, its arrows and a drag both.

A row has three buttons:

| button | does | tooltip |
| --- | --- | --- |
| `remove_unit_from_selection_button` | takes the unit out, at the end of the frame | `DESELECT_UNIT`, delayed `DESELECT_UNIT_DRO` |
| `only_unit_from_selection_button` | **this unit alone**; **with Ctrl, it and every unit under it**; **with Shift, marks the row**, its button 15 pixels right - and **when Shift is let go, the marked rows' units alone are selected**, of the first marked one's kind, in the order they were marked | `OSELECT_UNIT`, delayed `OSELECT_UNIT_DRO` |
| `leader_button`, `leader_photo` | the leader window for the row's unit (`leaders.md`, section 12) | the header's |

Nothing else on a row takes a click; a right click on its buttons does nothing.

### 5.2 The panel

`desc` is the count, a space and `ARMIES` "Land Units", `NAVIES` "Naval Units" or `AIRWINGS` "Air Units" by the
first row's unit: "3 Land Units".

| element | shown | enabled | does | tooltip |
| --- | --- | --- | --- | --- |
| `prio_checkbox`, `reinf_checkbox`, `upgrade_checkbox` | always | always | **ticked where any selected unit has the flag**; a click sets the flag of every selected unit that differs to the box's new state | `MULTI_SEL_PRIO_DESC`, `MULTI_SEL_PRIO_REINF_DESC`, `MULTI_SEL_PRIO_UPG_DESC`: NUM with the flag, MAX selected |
| `load_multiunit`, `load_on_air_multiunit`, `unmount_multiunit` | where the first row's unit is a land unit | where a fleet, an air unit, a passenger is found (`transport.md`, section 12) | a load or unload for each unit | `transport.md`, section 12 |
| `close_multiunit` | always | always | lets the selection go | none |
| `upgrade_all` | always | - | the window of what the selection may become (`upgrades.md`, section 6) | `MULTI_SEL_UPGRADE_DESC`: its count is of the brigades that may be upgraded where they stand |
| `reorganizebutton` | always | exactly two units that may be reorganised (`reorganise.md`, section 1) - and, in an enhanced game whose mod declares the window, three or more that may be restructured (`restructure.md`, section 1) | the reorganise window for the first and the second; the restructuring window for three or more | `REORGANISE_UNITS` or `NO_REORGANISE_UNITS` with `REORGANISE_UNITS_DRO`; with three or more where the restructuring window is declared, the mod's `OPENHOI_RESTRUCTURE_TIP` or `_NOT_TIP` |
| `mergebutton` | always | by the merge rule (section 5.4); where it holds but an AI agent runs one of the units, left as it was | one merge of every selected unit, unless an AI agent runs one | `MERGE_UNITS` with `MERGE_UNITS_DRO` |
| `detach_multiunit`, `highercomm_multiunit`, `disband_multiunit` | always | detach and higher command where some selected unit may take them, disband always | a detach for every selected unit, one new headquarters over them, or the disband dialog (`attaching.md`, sections 3, 4 and 6), built | `DETACH_ALL`, `HIGHER_COMMAND_MULTI_UNITS`, `DISBAND_ALL_TITLE` |

The carrying three (`FINDINGS-transport.md` C.3): **two or more selected**; walking the selection in order, the
whole weight adds up and the search fails at the first unit that is not a land unit, stands in another province than
the one before, stands in a sea province, is in a battle, or stands where no naval base (an air base, for the planes)
is built. Then in the last unit's province the first fleet whose passengers and the whole selection fit within
`trunc(transport_capability / 1000)` and which may carry **the last selected unit** - for the planes, the first air
unit at its base there that may load it. A press posts one load for each selected unit, all naming it; unmount posts an
unload from a plane for each unit aboard one, then an unload for each aboard a fleet, with no test of where the carrier
is.

**What takes a unit out**: any deselection; a unit that ceases to be. Of the land units put aboard
by a load command, **the first that is selected gives the whole selection up to the fleet or the air unit**, from the
single panel and this one alike (`transport.md`, sections 3 and 13.3) - `load_multiunit` and `load_on_air_multiunit` so
end with the carrier alone selected. This said a unit that goes aboard stays selected; the search behind it had not
looked at the load commands themselves.

### 5.3 The single panel: the ribbon and Ctrl on its rows

Read after a screenshot of the original's ribbon, "1 Army group(s), 4 Corps", and an account of it: "In the
original clicking the ribbon will select all subordinate units" (`FINDINGS-selection.md` A.12). `confirmed`

- **The ribbon** - `select_all_childunits`, the header of the units under the unit (`unitpanel.md`, section 8),
  pressable for a land unit only - **adds every land unit under the unit to the selection, the unit staying selected**:
  nothing is let go, so the multi-unit panel comes up with the unit first and its command after it.
- **Ctrl and a click on a row** of a unit above, a unit under it or a passenger: that unit alone, then every land
  unit under it. Without Ctrl, that unit alone, as before. The map goes to it either way.

Both walk the command as section 2.1's Ctrl-click does: each unit followed by its own command before the next, in the
order of battle's order.

### 5.4 Merge

Read (`reversing/findings/FINDINGS-merge.md`, and `reversing/findings/FINDINGS-selection.md` B.4 for the
button). `confirmed`

**The rule that greys the button**, asked of the selected units in selection order with the player's country - false
at the first unit that fails, each against the **first**:

- two or more units;
- each in no battle, not falling back, going nowhere, in the first's province, not on loan (`expeditions.md`), with
  no attack delay;
- **each of the first's level, and that a division, a fleet or an air unit** - no command above a division merges;
- each a group of carrier aircraft where the first is, and not where it is not; where the first is an air unit on a
  carrier, each on the same carrier;
- **where the first is a land unit, all their brigades together no more than a division may hold** - the define
  `BRIGADES_IN_DIVISION`, mod-able, 4 in the base game. A fleet or an air unit has no cap.

The owner is not asked. Where the rule holds, the button is enabled **unless an AI agent runs one of the units or a
unit above one**, and then it is left as it was. A press does nothing in that case either; otherwise it posts **one
merge of every selected unit**, in selection order.

**The merge asks nothing again** - the greying is the only gate - and passes over a unit gone since. Each brigade, ship
or wing it moves goes in among the taker's by its type's `priority`, as every one joining a unit does (`units.md`,
section 3, *The order of a unit's sub units*). It:

1. **chooses the unit the rest go into**: the highest of `brigades x 10 + share x 10 / 1000 + skill x 2`, where `share`
   is the unit's strength over its brigades' summed `max_strength` in thousandths (cut toward nought, so 95% gives 9;
   nought where the sum is nought) and `skill` its leader's, nought without one. **Strictly highest, so the first of
   equals**; the first unit where nobody scores above nought. The weights are exe-hardcoded;
2. merges each other unit into it and takes it out of the game;
3. gives the one chosen the best free leader where it has none and its country chooses its own leaders.

There is no message.

**One unit merged into another** - the merge's, and the AI's join-fleet and join-air orders' (`agents.md`, section
5.4):

- every brigade of the giver, in its order, to the taker;
- two fleets: the giver's passengers go aboard the taker, dug in no longer and their staging province forgotten; two
  air units: the giver's passengers to the taker the same way, their target forgotten. Nothing checks the taker's room
  until the next test of too much aboard;
- **the leaders**: where the taker has none, it takes the giver's; where both have one and **the giver's skill is
  strictly higher**, the taker's goes free and it takes the giver's; otherwise each keeps his own and the giver's goes
  free with it. The leader who moves loses the hours he banked towards a trait, and nobody loses organisation.

A carrier's air groups are aboard their ship and go where it goes.

## 6. The orders window with several

**Accept gives the order to every selected unit of the window's kind**: a naval order to every fleet, and a row is
greyed where any selected fleet may not take it; an air order to every air unit **but one changing its base**
(`fleetsandair.md`, section 4). The window is the first unit's in everything else. `confirmed` (`FINDINGS-seaair.md`
section 2, `FINDINGS-airorders.md` section 10)

## 7. Selection groups

The digits are selection groups, ten for each country, **kept in the game state** - a command sets one, so it is the
same on every machine - **and saved with the game**: a save holds every country's groups and a load gives them back
(`savegame.md`, section 32). `confirmed`

| keys | does |
| --- | --- |
| **Ctrl and a digit** | with units selected, the group becomes the selected units, in selection order; with nothing selected, nothing |
| **a digit** | the selection let go, and the group's units selected in order - each still there, the player's and of the first one's kind; one gone is skipped |
| **the same digit again** | with units selected, the map goes to the first selected unit's province, and nothing else |

"Again" is forgotten as soon as anything else is selected.

**Home** centres the map on the player's acting capital, the camera's height and the selection left as they are [exe]. `confirmed` (`FINDINGS-selection.md` A.8)

## 8. What looks wrong and is built so

- The drag threshold is in map units, not on the screen.
- **Land beats sea beats air** in a box; with Shift the selection's kind wins.
- Shift keeps the selection under a box only where units are selected: selected provinces are let go first.
- **A plain right click with several fleets or air units brings the window up for the first and moves nobody.**
- A Shift-click on a port, an airfield, a battle, a building or a province with units selected does nothing.
- A checkbox ticked where any unit has the flag, with no mixed state: a click on it sets every unit's flag off.
- A row's "select this" with Shift does nothing to be seen but move its button, until Shift is let go.

## 9. Ours

- **The box is a rectangle on the screen**: the map here is drawn straight down, so the original's rectangle on the
  ground is one on the screen as well. Its width is two pixels of the screen at any zoom.
- **The map wraps**: a box crossing the map's east-west seam takes what lies on either copy.
- **Alt does nothing to a box.** The original cancels a box in an input handler that reads two keys its keyboard
  never sets (`FINDINGS-selection.md` A.1, *inferred*), so in play Alt changes nothing; we do the same. An enhanced
  game's Alt and a click - no drag - selects nothing and opens the Wiki at what is clicked (`wiki.md`, section 1;
  `compatibility.md`, entry 44); a faithful game's is a click.
- **The rings follow the order of battle as it stands**, as they already did (`mapunits.md`): a unit taken out of a
  selection that keeps its superior wears the second colour here, where the original leaves it bare until the
  superior is selected again.
- The checkboxes post the support command with the new state for each differing unit, where the original posts a
  toggle; the end is the same.
- **A row is made only while it is in view** - as the selection changes, as the slider or the wheel brings it in - and
  let go as it goes out, where the original keeps one for every selected unit; and the rows and the panel's buttons are
  written again only where a command has run since or the selection changed, where the original writes them each
  frame. Every change to the game is a command, so what they show is the same; a box of 419 units was half a second
  and 62 MB made the other way (`docs/performance.md`, section 19). The checkboxes are still set each frame, which puts
  back a box clicked where no unit's flag changed. A row's name and lent mark are read as the row is made, as before,
  so a row scrolled into view shows them as they are then.
- **A list a mod declares holds the rows and scrolls by the pixel** (the user, 2026-12-31: "When selecting multiple units
  the selection scroll isn't smooth"; before, the rows went a whole row at a notch in BlackICE's themes too). Where the mod's
  interface files have a window `openhoi_unit_rows` with a list box `list` and the panel's declaration has the place
  `unitlist_start`, the window is put there and the rows are the list's: it scrolls as its declaration says
  (`uilanguage.md`, section 16), is as high as its rows as far as the window lets it, and has no `multiunit_slider`. A
  change of the selection keeps the rows of the units that stay and the place it was scrolled to; with none of them left
  it begins at its top. A row is made as it comes into view, written again only while it is seen, and let go once many
  lie out of view. The wheel over the panel's head moves the rows too. Without the window, all is as above.
- **A row says what its unit is doing** by the header's own `unit_activity` (`unitpanel.md`, section 3), the original's
  sign and its tooltip; a mod's declaration may put a word beside it by the sign's frame and the fact `regrouping`.

## 10. Not built

- ~~Upgrade-all, detach, higher command and disband: shown, never enabled - none of their systems is
  built for one unit either.~~ Built: upgrade-all opens the upgrades window (`upgrades.md`, section 6), and
  detach, higher command and disband post their commands for the selection (`attaching.md`, sections 3, 4 and 6).
- **Ctrl and a click on the single panel's battle row**: the original selects the battle - which opens its window -
  and with it the panel unit's land units, but not the unit (`FINDINGS-selection.md` A.12). Here a selection holds no
  battle, so the row opens the battle's window and Ctrl does nothing more.
- The province right-click menu. ~~The theatre map mode's box~~ is built (the theatre editor's,
  `attaching.md`, section 7), and ~~the cursor's picture while dragging~~ too, with every other cursor of the
  original's (`cursors.md`).
- ~~The selection groups are not saved, nor loaded.~~ Saved and loaded, as the original's (`savegame.md`, section 32).

## 11. Not established

- Whether the original ever sees Alt (`FINDINGS-selection.md` A.11).
- Which units lie in a stack's cycle and in what order: ours is `mapunits.md`'s.
- Whether a side menu moves the rows right: the rows here stand at `unitlist_start` whatever is open.
- Whether the merge button's shortcut, `g`, works while the button is greyed: here a shortcut goes through the button,
  which a greyed one refuses.

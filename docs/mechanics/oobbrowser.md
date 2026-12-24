# The order of battle browser

*Spec for `oobbrowser`: `reversing/findings/FINDINGS-oobbrowser.md`. Read out of the original, tried with `--click`, and it has not been reviewed in play. File: `tfh/interface/oobbrowser.gui`. Figures are exe-hardcoded; the window's layout is the file's.*

`COobTree`, `COobRow`, `COobBrowserText` (`Interface/Screens`); `COobBrowser`, `COobEntry` (`src/Screens`).

## 1. Opening and shutting

The unit panel's `oob_button` opens it, or shuts it if up. It does not pause and is not modal. It shuts itself whenever the units selected are not exactly one, so it lives as long as one unit stays selected. A country screen opening leaves it up. Beside it, the unit panel stands at the browser's width. The panel's leader window stays at its own place and stands over the browser, its second list among it (`leaders.md`, section 12).

## 2. The window

At (0, 109), its height the screen's less 260 and its list that less 90. `oob_label` is `OOB_LABEL`, the player's adjective written in. `split_window` is a second window at its right, hidden as the browser opens.

## 3. The buttons

| button | does |
| --- | --- |
| `collapse_button` | the list back to its roots |
| `uncollapse_button` | every row open |
| `theatre_forces_button` (main only) | the player's whole order of battle sorted into the theatres its units stand in, by `CTheatreForcesCommand` |
| `focus_button` | scrolls to the selected unit |
| `split_button` | shows or hides the second window, copying the first list into it as it opens |
| `match_views_button` (split only) | the first list copied into the second |

The two collapse buttons share a place: `uncollapse_button` where no row is indented and `collapse_button` where any is. Only `theatre_forces_button` has a tooltip. *Ours:* the original greys it in a custom game, which we do not have, and calls the sort straight from the button where we post a command. The production screen's `theatres_assign_button` is the same button, one handler for both (`productionscreen.md`, section 5). And the original's sort, called from either, spares under a theatre whose headquarters has an agent a unit whose nearest agent answers a question of its own nobody has read; ours spares nothing.

## 4. The tree

The roots are every unit of the player with no commander, as made; a child's order is its commander's. **There is no remembered expansion: a row is open exactly where the next row is deeper.** Opening adds the direct children only; closing takes every deeper row following; `ExpandAll` opens everything.

Each frame: any row whose unit is gone puts that list back to its roots, which loses what was open. A unit with a new commander, put again under the one it had, or new in the game, while the browser was up or shut, has its row and those under it removed, then goes in at the end if it has no commander, at the end of its commander's children if his row is open, or is left out. *Ours:* the change is found by comparing commanders and the order of their subordinates each frame (`COobMoves`), where the original is told by each command.

**Reordering** [exe]: a unit dropped on the commander it is under already is attached to him again and so goes last among his subordinates (`agents.md`, section 4.3). Here that is the very bottom of his rows, below his fleets and air units, for the tree has the order the commander holds them in; the unit panel's list sorts by level, so there it is the last of its own level, above the fleets and the air units (`unitpanel.md`, section 8). A commander who is full refuses the drop, the unit itself being counted among his (`attaching.md`, section 8).

A scroll to a unit opens every row above it, then brings it to the last row in view, plus one more row for each row under it up to two short of the rows in view, not below the first.

## 5. A row

A row stands in by 16 a level (a deep row runs under the scrollbar's side). `unit_name`; `unit_info` is `£type ` for each of its first five brigades and `...` after them where there are more; `leader_photo` his portrait; `counter_type` the first brigade's; `counter_size` by level - theatre 6, army group 5, army 4, corps 3, a division 1 with one brigade or 2 with more, a fleet 2, otherwise 1; `expand_button` shown where it has children, its second frame where open. `drag_button` is the row: its second frame is the selected unit's row, and any row a valid drop is under; while a drag is on, a row a drop is not allowed on is disabled.

A click selects its unit and centres the map on it, closing any country screen, and does not scroll the list. Selection made anywhere else does.

**The tooltip.** Over the portrait, the leader's own. Anywhere else: the leader's name in yellow, the unit's, its province's, then for each brigade type held `%d £type ` and a `{NN` bar of tenths for each brigade. Delayed: `OOB_UNDER_COMMAND`, a line `%d word` for each level with units under it (`NUM_GROUPS`, `NUM_ARMIES`, `NUM_CORPS`, `NUM_DIVISONS` - so spelled - `NUM_SHIPS`, `NUM_WINGS`, `NUM_UNKNOWNS`), a blank line, and every brigade under it by type, `%d £type  `.

## 6. Dragging

A press on a row's `drag_button` picks its unit up, on its portrait its leader. A press on a brigade's row of the unit panel picks the brigade up; on one of its child rows, or on a unit's row of the outliner, the unit; on its leader button, the unit's leader. A plain click on any of them does what it did, the drag beginning only once the mouse moves. It is a drag once the mouse has moved more than **2 pixels** on either axis. A floating row follows it, with no expand button; a leader's at 10 to its right. A closed row the mouse stays on for a second opens. Above or below a list, in its column, the list creeps by `sqrt(distance) * elapsed`, a line each time that passes 1.

**On release, on a row** (the main list first):

| dragged | test | posted |
| --- | --- | --- |
| a unit | the commander ranks above it, a land commander short of a theatre holding under five land units, a fleet or air unit only under a corps or above | `CAttachUnitCommand` |
| a brigade, ship or wing | the row's unit is not its own, and the transfer's eleven tests | `CTransferSubUnitCommand` |
| a leader | may command the row's unit; where it has one, he may command the dragged leader's | `CAssignLeaderCommand`, and a second the other way - a swap |

A drop not on a row does nothing. Nothing is undoable.

**After a drop every row in view shows what the command did**: a unit moved takes its place in the tree, a row's brigades
and name are written again each frame, and a leader moved shows on his new row - and **his old row shows the file's own
picture**, where at first it kept his portrait when the unit was left with none, so that he seemed to stand on both.

## 7. The second list

The same as the first, with its own rows, scroll and expansion.

## Ours: a mod's look for the browser (2026-12-18)

- **The unit panel stands at the browser's window's own width**, each view's, as its file gives it, where it stood at
  the original's 373 a view: the original's file is 373 wide, so nothing changes there, and a mod's wider window pushes
  the panel as far.
- **A row tinted by its unit's kind**: `drag_button`'s picture with 14 frames or more shows its unit's kind's two (the
  row and the row lit), in `CUnitTint`'s order (`unitpanel.md`, *Ours*); with fewer, its first two, as before.
- **A window drawn with a scene** (`frontendlook.md`, section 10) holds its elements in the scene's nodes rather than as
  its children: the browser finds its list and its buttons there too (`CGuiWindow.TryFindOwn`), each view its own
  (2026-12-20, BlackICE's order of battle as scenes).
- **A browser a mod declares in the interface language** (`uilanguage.md`): each view its own window, the second beside the first by its
  own `place`; a row has the fact `level`, how deep in the command its unit stands, for the declaration to stand it in by. The unit panel
  follows the browser's width as that changes. BlackICE's is `interface/openhoi/ui/oob.ui` (2026-12-22).
- **Rows are made as they come near view**, and written again where a command has run, another unit is chosen or others come into view -
  every frame only while something is dragged (2026-12-22).
- **`openhoi_branch`**, an element of a mod's row, is shown on every row but the roots: a branch drawn towards the
  commander's row.
- **A declared view may have an X** (`close = yes`, `uilanguage.md`, section 13.5): the browser's shuts it as the panel's button does, the
  second view's that view alone. A row has the fact `more`, how many brigades the three dots stand for (`+2`). As another density
  comes, and with it rows of another height, the unit chosen is looked for again (2026-12-24).

## 8. What is missing and what is the original's

- **The deploy menu's line** is a source too (`reversing/findings/FINDINGS-deploymenu.md`, section 6,
  `confirmed`; `mapunits.md`, section 6): handed over once the pointer is in the browser's window, a unit of one brigade as
  that brigade and any other as the unit, the sub-unit test asked anywhere rather than in the same province; its drop posts
  the deploy command and then the browser's own. Every source of the original's is built. The window of the original has no
  leader list: `oob_leader_entry` is the floating row alone.
- *Ours:* a row with no leader keeps the file's picture where the original draws its null leader's.
- *The original's, kept:* the split button's opening copy, losing what the second list held; a row's unit gone loses the list's expansion; `theatre_forces_button` on the main window alone.

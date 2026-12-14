# The restructuring window: several units dealt out again as units of one template

An enhanced game's own. Asked for on 2026-12-13: "a restructuring tool for selected units" - three or more units in one
province selected, the reorganise button live again, and a window with what the units hold on the left, a template
division put together from it in the middle, and on the right how many units of that template to form and the button
that does it; for land, air and naval units alike; the first brigade of a corps or anything higher left out, being its
headquarters; and an option to take the brigades that switch combined arms on as one, BlackICE having hundreds of
unique division headquarters. And, the same day: "an option to select a neighbour province to which the reorganised
units automatically walk after", above the button.

**Nothing of it is the original's.** The original hands brigades between exactly two units, one at a time
(`reorganise.md`), and greys its button for three. What is the original's here is **what a move is** - which brigades
may leave a unit, how a brigade joins one, what becomes of a unit that gave or took - and that is `reorganise.md`,
sections 4 and 5, read from the executable; every rule below that goes beyond it is marked *ours*.

What a mod may change: the window and its lines are the mod's `interface/openhoi` files [gui], and the lines' colours
the brigade builder's own sprites [mod: `interface/*.gfx`]; every
word is the mod's localisation [mod: `localisation/openhoi`]; the most brigades a division may have is
`BRIGADES_IN_DIVISION` and the technologies' `division_size` [defines]; which types may be moved is the unit files'
`is_buildable` [mod: `units/`]; which groups are a division's base is `common/combined_arms.txt`'s `base = yes` [mod];
which provinces are neighbours is the map's [mod: `map/`]. The rules of sections 1 to 5 are the engine's.

`CRestructure`, `CRestructureSlot`, `CRestructurePlan`, `CRestructurePlanUnit` and `CRestructureCommand` in
`lib/OpenHOI3.Sim`; `CRestructureDesign`, `CRestructureRow` and `CRestructureText` in `lib/OpenHOI3.Interface/Screens`;
`CRestructureWindow` in `src/Screens`, brought up by `CMultiUnitPanel`.

## 1. Which units

The multi-unit panel's `reorganizebutton` brings the window up where **the mod declares it** (section 7), the game is
an enhanced one, the units are the player's own, and they may be restructured together (`CRestructure.MayRestructure`):

- **three or more**, each named once. With two the button is the original's and opens the original's window;
- **of one owner and one branch**: land units - divisions and headquarters of any level together - or fleets, or air
  units;
- each **as the original asks of the two it reorganises**: not on loan, in no battle, not falling back, going nowhere,
  with no attack delay, standing in the first's province, a group of carrier aircraft only with others;
- *ours*: **all aboard the same carrier or none aboard one**; **none carrying anything and none carried** - a fleet
  taken out of the game takes what it carries with it; and **none run by an AI agent**, at its own level or any above.

With three or more units selected and the window declared, the button's tooltip is the mod's: `OPENHOI_RESTRUCTURE_TIP`
where they may be restructured, `OPENHOI_RESTRUCTURE_NOT_TIP` where not. With none declared - or in a faithful game -
the button and its tooltip are the original's.

## 2. What may be moved

Everything the units hold, but what the original's own move refuses to take out of a unit (`reorganise.md`, section 4,
tests 2 and 6; `CRestructure.IsMovable`):

- **the first brigade of a corps, an army, an army group or a theatre** - its headquarters, whatever its type; and
- **a brigade whose type is not buildable** (`is_buildable = no`).

Those stay where they are and are in no list. What a headquarters holds beyond its first brigade is moved like any
other brigade.

## 3. The template

A template is **a place for each brigade, ship or wing of one unit**. A place asks for

- **a type** - one brigade of exactly that type; or
- **a combined arms group** - any brigade whose type's `unit_group` is that group. Land units alone. The window offers
  it for the **base groups** (`base = yes`), which is what "the brigades that switch combined arms on" are: with
  BlackICE's files the plain, the veteran and the elite division headquarters and the Kampfgruppe, 825 of its 1,651
  unit types in four lines (decided by the user, 2026-12-13: a line a base group, not one line for all of them - their
  values differ, and a template may say which it wants). The order itself takes any group.

A land template has **no more places than a division may have brigades**; a fleet's and an air unit's have no limit, as
the original's move has none for them. **One place is enough**: a division of one brigade may be formed, as the
original's window may leave one.

**How many units a template can be made of** (`CRestructure.Most`): the least of

    for each type asked for      what there is of it  /  how many places ask for it
    for each group asked for     what there is of the group  /  how many places ask for it or for a type of it

both cut to a whole. A place for a type draws on its group's brigades too, which is why the second line counts both.

## 4. The plan

For `n` units of the template (`CRestructure.Plan`). All of it *ours*; the three choices that shape it were the user's,
2026-12-13: the selected units are used before any is made, what is left over stays where it can, and a base group is
one line.

1. **Which units become the template's.** A selected unit may be one where it is a division, a fleet or an air unit -
   never a headquarters - and holds nothing that has to stay in it (section 2). Each such unit is given the number of
   the template's places its own brigades fill - each type's places first, then each group's from what is left of the
   group. **The `n` with the most become the template's units, the earlier selected of equals**, and keep their names
   and their leaders. Where the selection has fewer than `n`, **a unit is made for each one missing**.
2. **What each keeps**: for a type's places its own brigades of the type, in the order it holds them; then for a group's
   places its own of the group.
3. **The places still open** are filled, the template's units in the order they were chosen: a type's places first,
   then the groups'. A brigade is taken **from what the template's units hold and do not need**, in the order of the
   selection; then **from the other selected units**, in that order; and - for a type's place alone - last from what a
   template unit kept for a group's place, whose place is then open again and filled like the rest. So nothing is
   taken out of a unit that stays outside the template while a template unit has one to spare.
4. **What a template unit holds beyond the template** goes to **the first other selected division, fleet or air unit
   with room** - never into a headquarters - and, where none has room, **into units made for it**, each filled to a
   division's most before the next is begun. A fleet and an air unit have no limit, so all of it goes to the first.
5. **Everything else stays where it is.**

The plan says what it comes to - how many units of the template, how many of them kept and how many made, how many
brigades change their unit, how many are in no unit of the template, how many units are made for those, how many
selected units are left with nothing - and that is what the window shows before the order is given.

## 5. The order

`CRestructureCommand`: the country, the units in the order they were selected, the template as the types asked for -
each as often as a unit holds it - and the groups asked for the same way, `n`, and the province the units formed are
sent to after, nought for none. **An enhanced game's alone**; a faithful one refuses it. It names everything it acts
on, so it does the same on every machine and in a recording, and it is the owner's to give (`multiplayer.md`,
section 4.1).

**Refused whole** - nothing is changed - where a unit is not the owner's or not in the game, the units may not be
restructured together (section 1), a type or a group is not one of the game's or not of the units' branch, a land
template is larger than a division may be, there is not enough for `n`, or a province is named that is not a
neighbour of the units' own by an edge something may pass - and any province for air units, which go nowhere by a
way (`CRestructure.MayForm`, `IsNeighbour`).

Run, it makes the plan again from the game as it stands and carries it out (`CRestructure.Apply`):

- **A unit is made** for each the plan has none for: a division, a fleet or an air unit as the units are, where they
  stand, under the commander of the unit its first brigade comes from - under that unit itself where it is a
  headquarters - if he may take it; aboard the carrier the units are aboard, where they are. *Ours.*
- **Every brigade is moved as the original's window moves one**: out of its unit and in among the other's by its
  type's priority (`units.md`, section 3).
- **A unit made is named** for its first brigade, as any unit that had no name is (`reorganise.md`, section 4).
- **A selected unit left with nothing goes**, as the original's window disbands one on closing - unless a production
  line is upgrading a brigade of it, when it stands and only loses its leader. **A division left with one brigade
  loses its leader**, as the original's move has it. *Ours*: a headquarters left with its own brigade alone keeps its
  commander, where the original's move would take him.
- **A unit that took something and has no leader** is given the best free one where its country chooses its own and it
  is not a lone land brigade - the original's rule for a unit a brigade is moved into.
- **A unit made, or one that took its only brigade, looks for a battle** where it stands.

**Then, with a province named, the template's units are sent there** - the selected units kept as such in the order
they were chosen, then the units made for it; *ours*, and by the user's word only they: what is left outside the
template stays. **Each is sent as a player's click sends a unit** (`movement.md`, sections 1 and 7): it is asked the
click's whole test of where a unit may be sent (`CMovementRules.MayMoveTo`) and the move order's own - a fleet's range
among it - and given its way by that order (`CMoveUnitCommand`), which is the route finder's, so nothing here is a
rule of movement of its own. **A unit that may not go stays where it is, formed all the same**: the province is asked
of each unit as it then stands, an hour or a machine after the player chose it. A fleet is sent as a click with shift
sends one - a plain move, no mission.

*Ours:* **the player is told nothing.** The original's move tells him of each brigade (`TRANSFEREDSUBUNIT`), which
here would be a message for every brigade of a dozen divisions.

**Nothing is added to what the game holds**: units and brigades as the original has them, and nothing of it in a save -
a game saved after the order and loaded plays on as it would have. The order is in a recording as every order is.

## 6. The window

The mod's `openhoi_restructure_window` (section 7). `CRestructureDesign` holds what it shows; the game is changed by
the order alone.

- **The left list**, `available_list`: a line for each type the units hold that may be moved, with how many - and, with
  the tick on and for land units, one line for each base group in place of its types' lines. **Sorted as the lists a
  brigade is built from start: by priority, the highest first**, equals in the order the game holds the types
  (`builders.md`, section 3); a group's line by its highest type. **Coloured by combined arms group as those lists'
  lines are** (section 7). A click adds one place for it to the template; the line is greyed where the template is full
  or there is not enough of it for one unit more of what the template then asks. Once the template asks for any of
  it, the figure reads `6/14`: six taken by the units to be formed, of fourteen.
- **The tick**, `group_headquarters`: on as the game starts and kept from one window to the next. Turned on, a place of
  the template for a type of a base group becomes a place for its group; turned off, the groups' places are taken out
  of the template, there being no type to put for them.
- **The template's list**, `template_list`: a line for each thing the template asks for, with how many places, sorted
  the same way. A click takes one place out.
- **`size`**: the template's places over a division's most. **`combined_arms`**: the bonus a unit of the template would
  have, reckoned as the division designer reckons a design's (`builders.md`, section 4), a group's place counting as a
  brigade of the group.
- **`units`**: how many units to form over how many there is enough for. **It follows what there is enough for until
  the player changes it**; then his number stands, held between one and that. `units_fewer` and `units_more` change it
  by one, by five with Ctrl; `units_most` has it follow again.
- **`summary`**: the mod's `OPENHOI_RESTRUCTURE_SUMMARY` with the plan's figures put in - `$FORMED$`, `$KEPT$`,
  `$NEW$`, `$MOVED$`, `$LEFT$`, `$SPARE$`, `$EMPTIED$`, and `$MADE$` for every unit made - or
  `OPENHOI_RESTRUCTURE_SUMMARY_NONE` with nothing to form.
- **`destination`**, above the button: where the units formed are sent once they are formed - a neighbouring
  province's name, or the mod's `OPENHOI_RESTRUCTURE_STAY` while they stay, which is how the window comes up.
  `destination_previous` and `destination_next` step through **staying and then each neighbour one of the selected
  units may take a step into as it stands** (`CMovementRules.MayStep`: not over an edge nothing passes or a closed
  crossing, not into a country it may not enter, a fleet only between a port and its own sea), **round the compass
  from the north by the east**, and round again; both are greyed with no such neighbour. A choice is marked on the map
  as an order to go there is (`movement.md`, section 7), and again as the order is given. A choice the units may no
  longer step into falls back to staying. The tooltip of all three is `OPENHOI_RESTRUCTURE_DESTINATION_TIP`.
  **The choice is kept** (the user's word, 2026-12-14): the next window brought up for units standing in the same
  province comes up with it - the one for what an order left over first of all - where those units may be sent
  there, and at staying otherwise. Kept for the game being played, and for that province alone: a stack elsewhere
  with the same neighbour starts at staying.
- **`execute`** gives the order; greyed with nothing to form.
- For fleets and air units the tick, `size`, `combined_arms` and the label of each (the element of its name with
  `_label` after it) are hidden; for air units `destination`, its two buttons, `destination_label` and
  `destination_bg`.
- **A line's tooltip** is `OPENHOI_RESTRUCTURE_ADD_TIP` in the left list and `OPENHOI_RESTRUCTURE_REMOVE_TIP` in the
  template's, and under it, for a group's line, each type the units hold of the group with how many.

**Where the player drags it, it comes up again** (the user's word, 2026-12-14): the window is made anew each time,
and one that has been dragged leaves its place on the screen to the next - after an order and from the button alike -
which goes there as a drag would take it, and so is held on the screen as it then is (`CGuiWindow.DragTo`;
`interface.md`, section 7). Kept while the program runs, as the tick is, and not written to the settings; until one
is dragged the window comes up where its file puts it.

**It shuts** where the selection is no longer exactly its units, or they may no longer be restructured (section 1).
Where what the units hold changes under it, its lists are made again and the number held to what is then enough.

**After the order has run**, *ours*: **the units that are not of the template stay selected** - the selected units
that were not chosen, and the units made for what was left over - and the window comes up again for those where they
may be restructured, for the next template; with fewer than three it shuts, and the panel is the original's for two or
one. Where every unit is of the template, the selection is left as it is. An order still not run after ten seconds was
refused, and the window is as it was.

## 7. What a mod declares

In `interface/openhoi/`, which the original never opens. **Without the window and both kinds of line there is no
restructuring.** BlackICE's is `interface/openhoi/restructure.gui`, whose own comments list the elements.

| window | elements |
| --- | --- |
| `openhoi_restructure_window` | `available_list`, `template_list` (lists); `group_headquarters` (a checkbox); `size`, `combined_arms`, `units`, `summary`, `destination` (texts); `units_fewer`, `units_more`, `units_most`, `destination_previous`, `destination_next`, `execute`, `closebutton` (buttons). Anything else is the mod's own - labels, pictures. A window without the three `destination` elements has no sending |
| `openhoi_restructure_entry` | a line of the left list: `select` (the button), `name`, `count`, and `counter_type` and `counter_size` as a builder's line has them |
| `openhoi_restructure_template_entry` | a line of the template's list: `remove` (the button) and the same four |

**A line's colour.** As the lists a brigade is built from colour a line - the button takes its sprite's name with the
number of the type's group after it, where there is a sprite of that name (`builders.md`, section 3). **A button
that is a built-in picture has no name to number, and takes the number on the sprite it has its colour of**
(`color_of`; `builtin.md`, sections 2 and 4): BlackICE's lines say `color_of = "GFX_brigade_listbutton"`, the brigade
builder's own line, and a line of the fifth group of `common/combined_arms.txt` is painted in the colour of
`GFX_brigade_listbutton5`'s picture. With no such sprite, or a type in no group, the line keeps its own picture - the
colour of the unnumbered sprite (`CRestructureText.RowSprite`).

**So the colours are kept in the builder's pictures alone** (the user's word, 2026-12-14). As first built, a line took
a style by its group's number, `restructure_row_5`, and BlackICE's styles file held nineteen colours read off those
pictures by hand - a second list to keep in step with the first, by which sprite a number means and not only by
colour; that way is gone and nothing reads a style by number.

The texts, all the mod's: `OPENHOI_RESTRUCTURE_TIP` and `_NOT_TIP` (the button), `_ADD_TIP` and `_REMOVE_TIP` (a
line), `_SUMMARY` and `_SUMMARY_NONE`, `_STAY` and `_DESTINATION_TIP`; a type's name is its key's and a group's its
name's, as everywhere (`infantry_brigade`, `division_HQ_unit_type`), and a province's is the game's. Whatever else the
window says is written in its file.

## 8. Checked

- Tested: which units, the pool, the most, the plan for each of the cases of section 4 - the best fitting units kept
  with names and leaders, more units than were selected, units left with nothing, a corps giving what it holds beyond
  its headquarters, a brigade kept for a group's place given up for a type's, fleets - the order whole and refused,
  written for a recording and read back; the sending - which neighbours are offered, a province that is none refused,
  one the units may not enter leaving them standing, the template's units and one made for it sent and the others
  not, fleets in a port offered the sea it opens onto alone and putting to sea, air units offered none
  (`RestructureTests`); the lists, the template, the number, the tick, the stepping round the neighbours, the texts and
  a line's colour (`RestructureWindowTests`).
- Tried with `--click` on BlackICE's working copy, 2026-12-13: six of France's divisions at Mirecourt, a template of
  a division headquarters, two infantry, artillery and engineers formed twice, the four other divisions and the one
  made for what no unit had room for left selected with the window up again; five British fleets at Scapa Flow, the
  land unit's three elements hidden; five groups of Bomber Command at Liverpool, three formed of two heavy bombers and
  a medium, the two other groups left selected and the window shut.
- The sending, tried the same way that day: the six divisions with Charmes chosen - the map marking it - and the two
  formed standing apart from the rest with their way into it drawn; the five fleets offered Moray Firth, the fleet
  formed gone from the selection; the air units' window without the three elements. **Not seen**: the fleet at sea -
  the run's view did not reach Scapa Flow, and the test stands for it.
- What is kept, tried the same way on 2026-12-14: Charmes chosen, the window dragged two hundred to the right and a
  hundred down, the order given - the window for the five units left came up where the first had been dragged, with
  Charmes in it. The choice taken over, and dropped for units that may not be sent there, is tested too.
- **To be tried by hand**: a line's tooltip, a list long enough to scroll, the window dragged, Ctrl on the two
  buttons, a headquarters in the selection, units aboard a carrier, the province's tooltip, a province with a closed
  crossing or a neutral beside it, and the order between machines.

## 9. Not built

- **Ships and wings have no groups.** BlackICE's capital ships are a type each, as its headquarters are, and a
  fleet's template can ask for one only by its own type. What a line would group them by - the type's class, what it
  counts as to the AI (`units.md`, section 10.1) - is not decided.
- **A template is not kept**: nothing ties the window to the division designer's twelve templates (`builders.md`,
  section 5), neither to start from one nor to save one.
- **The AI does not use the order.**
- **A unit made is not named by the player**, and which brigade of several of one type goes where is the plan's - the
  first in the order of the selection - with no regard to strength, experience or model.

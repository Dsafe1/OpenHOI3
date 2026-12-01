# The AI debugger

**Ours**, a developer's tool and no part of the game: nothing of it is in the original, nobody sees it without asking
for it, and it is in English, not the localisation's. Asked for on 2026-12-01: "an ingame debugger for the AI unit
logic ... select any unit and get a visualization of the AIs judgements for this single unit, and for theatres". The
user's choices the same day: **land first**, **a dedicated developer window** (not a mod's page), **AI countries for
now** (not a "think now" for the played country's own units), and **text written on the map wherever a map mode is not
the best way to show a thing**.

It is built in three stages:

| | | |
| --- | --- | --- |
| 1 | **the inspector**: what the agents keep between hours, in a window and written on the map | built 2026-12-01 |
| 2 | **the decision journal**: why - each decision of the land AI with what it weighed and the test that settled it, kept for the last days | not built |
| 3 | **replay to an hour** with the journal on, for any hour of a recording | not built |

The AI it shows is `docs/mechanics/agents.md` and `docs/mechanics/moving.md`; this file names their sections and
repeats none of their rules.

## 1. Opening it

- `--aidebug` opens it from a game's first frame, `--aidebug=GER` on that country - a switch of
  `RunDeveloperArguments`, so in a game `--country=`, `--load=` or `--replay=` started.
- The console's **`debug ai`** opens it where it is shut and shuts it where it is open; **`debug ai GER`** opens it on
  that country, the tag read in any case, an unknown one answered `Invalid country Tag`. `debug`'s words are the
  original's, which answers nothing to one it does not know, so the console's table and its `help` are as they were
  (`mechanics/console.md`).
- **Shift and 5** shows and hides it once either has made it - beside the debug menu's Shift and 4 and the console's
  Shift and 3. Without the switch or the console nothing of it exists.
- Between machines only the host keeps the AI's state (`multiplayer.md`): a client's window says so and shows nothing.

## 2. What it reads, and when

**Once a second of real time, between the game's hours, it copies the chosen country out** (`CAiDebugGather`, in
`OpenHOI3.Interface/AiDebug`), and the window and the map draw from that copy every frame, the frames the hours run in
among them - as a mod's page gathers and draws (`mechanics/modwindows.md`, section 3). At the top speed the worker runs
hours back to back, so the copy is taken at the turn of each day, and may stand some hours behind the clock; paused,
it is the present. **Freeze** keeps the copy as it is.

**It changes nothing**: the copy is made of the agents' own lists and figures, nothing sorted in place, nothing made on
first use asked for, nothing drawn on a generator, no command posted. *Checked*: Poland on 1 September 1939 with seed
12345, five days with the window open on Germany and five without, `--hash` - the five midnights' hashes the same, the
window's copy dated the last midnight, so it gathered all the way.

The copy:

- **each agent** of the country (`CAiDebugTheatre`): the theatre's number and provinces, the headquarters bound and
  where it stands; the plan's switch and stances on the headquarters; our, their and the enemy power, the division need
  and count, the coverage; the frontier at war and war candidate, plan posted, full pass pending, area dirty; the
  command province; the counts of land units, fleets and air; the area of operations, the front provinces, the
  provinces threatened from the sea, the hostile routes, the second ring, the target provinces (in ascending number:
  the agent keeps a set); the scored positions with want, have, standing and cap, the hold positions of the Withdraw
  stance, which of the two the line is shared over, the scores' sum; the hold provinces with their scores; the
  objectives, the two ways of the axis, each front province's nearness; the divisions committed and held back.
- **each land unit** of every level (`CAiDebugUnit`): where it stands, its parent, **the agent at or above it**, its
  **role**, where the AI has it bound, the end of its way, its order, whether it fights, the mean of its brigades'
  strength and organisation shares, its attack delay and its sealift target. The role: a headquarters for anything above
  a division; for a division **garrison** where it carries the mark (`moving.md`, section 7.2), **held back** where it
  carries that one (section 2), **committed** where its agent's committed list holds it, **other** under an agent but
  neither - reserved for a sealift, or not sorted yet - and **none** under no agent.

A played country's agents are never bound and its units are judged by nothing (`agents.md`, section 1): the window
says so over its figures. A country whose unit AI is stopped (`aipause`, a revolt), or still waiting at the gate for its
headquarters (section 2), is said so too.

## 3. The window

Dear ImGui, in the typeface the mod's pages use (`CImGuiTypeface`); where the player leaves it, it stays. Over the
tabs: the country, chosen from every country with land units, those nobody plays first, with a filter by name or tag;
the copy's date and hour, its counts and **Freeze**, whose tooltip says what it does: no new copy is taken, so the
window and the map keep the hour they show while the game runs on.

- **Theatre**: the agent, by its headquarters' name, and **Show**, which centres the map on the headquarters; its
  figures in a table; the positions as a table - province, score, want, have, standing, cap - each row centring the map
  on its province when clicked; the objectives and the axis; the hold provinces; the committed and the held back, each a
  unit to choose; the area and its fronts as lists.
- **Unit**: **Pick a province on the map** - the next left click on the map chooses its province and reaches nothing
  else, a right click gives it up - and the country's land units there, each to choose; or a unit chosen in the Theatre
  tab's lists. Of the unit chosen: where it is, its agent, its role, its parent, where the AI has it bound, where it walks,
  its order, whether it fights, strength and organisation, its attack delay and sealift target, and **Show**. Choosing a
  unit makes its agent the one shown.
- **Map**: what is drawn on the map, each on and off (section 4), with the legend of the roles' tags under their box
  and as its tooltip: **L** committed to the line, **HB** held back, **G** garrison, **?** under an agent but neither
  committed nor held back - reserved for a sealift, or not sorted yet.

**It cannot be driven by `--click`**: the library reads the pointer's place from the system, not from the events the
script sends, so a scripted click lands where the real pointer is. Its tabs are tried by hand.

## 4. On the map

`CAiDebugLayer`, a child of the map in its pixels, over the counters. **Its text and lines keep their size on the
screen at any zoom**, and **in the far view it writes no text**: there the labels would lie on top of each other. All
of it is the chosen agent's.

| | near | far |
| --- | --- | --- |
| **area, theatre, front** | a dot left of each province's name: blue for the area of operations, red for the front, a small grey one for the rest of the theatre; an orange ring for a target, a yellow one for a province threatened from the sea | the provinces coloured so - blue, red, grey-blue, the rest grey, the targets striped orange and the threatened yellow - over the map mode |
| **positions** | below each scored position's name `120  W3 H2 C4` - its score, then want, have and cap; red where it has fewer than it wants, yellow where more | - |
| **roles** | below each province's counters, the theatre's divisions there by role: `L2 HB1 G1 ?1` | - |
| **objectives and axis** | `OBJ 40` above each objective, `HOLD` or `INV` for those kinds; the axis's two ways as cyan lines | the lines |
| **hold provinces** | `H 75` | - |
| **command province** | `CMD` | - |
| **the chosen unit** | a green ring where it stands, a dashed white line along its way, a green line to where the AI has it bound | the same |

**Colour where it reads, text where it does not**: up close the surface shows a province's colour only faintly
(`mechanics/mapdraw.md`, section 5), so near, the area is marks and not a tint. The colours go to the map through
`CMapView.OverrideColours`, which a province it answers for takes over the mode's; **while it is set the surface is
drawn unfogged**, an AI country's theatre lying mostly where the player knows little. Shutting the window gives the
mode its colours back at the first moment between the game's hours.

## 5. Not built

- **Stage 2, the decision journal.** Typed records of each decision of the land AI, kept by the simulation for one
  country while the window asks for it - nought otherwise, as `CGameState.AiTrace` costs nothing unset - and handed over
  between hours: the commitment and the reserve (`moving.md`, section 2), the split and the garrisons (7.2), the line's
  share and fill with the key that picked each unit (7.3), each target's weight and its parts (11.1), each candidate's
  cost and the test that passed it over, or that it must stay and why (11.2), the decision against the bars, and the
  moves, halts and fallbacks. The Unit tab's decisions of the unit, newest first; a slider over the hours kept; the
  attack's lines on the map - green sent, dashed blue support, grey passed over with the reason - and the odds against
  the bar at the target. **Its gate**: a recording played back with the journal on and off gives the same hashes.
- **Stage 3, replay to an hour** with the journal on (`replay.md`, the seek).
- The air, the fleets and the invasions; a "think now" for the played country's units, on a copy of the game.

## 6. Checked

`AiDebugTests` (the copy, each unit's agent and role, the country list, the words and labels) and `ConsoleTests`'
`debug ai`. Screenshots on 2026-12-01, Poland on 1 September 1939 thirty hours on, the window on Germany: OB West's
figures and positions, the western front's positions written beside their names, the divisions by role under the
counters, the hold provinces, the objectives and `CMD` at Bensheim, and the marks of the area and the front along the
Rhine. The hashes of section 2.

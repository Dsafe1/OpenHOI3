# The AI debugger

**Ours**, a developer's tool and no part of the game: nothing of it is in the original, nobody sees it without asking
for it, and it is in English, not the localisation's. Asked for: "an ingame debugger for the AI unit
logic ... select any unit and get a visualization of the AIs judgements for this single unit, and for theatres". The
user's choices the same day: **land first**, **a dedicated developer window** (not a mod's page), **AI countries for
now** (not a "think now" for the played country's own units), and **text written on the map wherever a map mode is not
the best way to show a thing**.

It is built in three stages:

| | | |
| --- | --- | --- |
| 1 | **the inspector**: what the agents keep between hours, in a window and written on the map | built |
| 2 | **the decision journal**: why - each decision of the land AI with what it weighed and the test that settled it, kept for the last days | built: the commitment, the whole land block - split, line, garrisons, reserve, fallback, march check, paradrops - the attack, the sealift, the invasions and their planner, and every move with its caller |
| 3 | **replay to an hour** with the journal on, for any hour of a recording | not built |

The AI it shows is `docs/mechanics/agents.md` and `docs/mechanics/moving.md`; this file names their sections and
repeats none of their rules.

## 1. Opening it

- `--aidebug` opens it from a game's first frame, `--aidebug=GER` on that country, `--aidebug=GER:2` on its second
  agent - a switch of `RunDeveloperArguments`, so in a game `--country=`, `--load=` or `--replay=` started. A part
  `:sectors` draws the corps' sectors from the first, `:selected` only those of the units selected on the map (section 4); a last
  part `:full` or `:min` leaves it as its title bar's buttons would (section 3, *The title bar*).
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
  carries that one (section 2), **on the line** where its agent's committed list holds it and it is in or bound for a place of the line that
  wants a division, fights or is bound for an enemy's land, **waiting** where the list holds it and none of that is so - as behind a front whose
  places a mod limits (`moving.md`, section 11.7) - **other** under an agent but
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
  else, a right click gives it up - and the country's land units there, each to choose; **Take the unit selected on the map**, the
  first of the land units selected, the window going to its country where that is another; or a unit chosen in the Theatre
  tab's lists. Of the unit chosen: where it is, its agent, its role, its parent, where the AI has it bound, where it walks,
  its order, whether it fights, strength and organisation, its attack delay and sealift target, and **Show**. Choosing a
  unit makes its agent the one shown.
- **Map**: what is drawn on the map, each on and off (section 4), with the legend of the roles' tags under their box
  and as its tooltip: **L** on the line, **W** waiting behind it with no place there, **HB** held back, **G** garrison, **?** under an agent but neither
  committed nor held back - reserved for a sealift, or not sorted yet.

**It cannot be driven by `--click`**: the library reads the pointer's place from the system, not from the events the
script sends, so a scripted click lands where the real pointer is. Its tabs are tried by hand.

### The title bar

A desktop window's, as the Wiki's and the mod window have it: no collapse arrow, and left of the close box a button
that leaves the bar alone and one that puts the window over the whole screen, a double click on the bar doing as that
one does. Tried on this window first; what each does and how it is made is
`mechanics/modwindows.md`, section 7, *The title bar*. `--aidebug=GER:1:full` and `--aidebug=GER:1:min` open the
window as each button would leave it, for a picture.

## 4. On the map

`CAiDebugLayer`, a child of the map in its pixels, over the counters. **Its text and lines keep their size on the
screen at any zoom**, and **in the far view it writes no text**: there the labels would lie on top of each other. All
of it is the chosen agent's.

| | near | far |
| --- | --- | --- |
| **area, theatre, front** | a dot left of each province's name: blue for the area of operations, red for the front, a small grey one for the rest of the theatre; an orange ring for a target, a yellow one for a province threatened from the sea | the provinces coloured so - blue, red, grey-blue, the rest grey, the targets striped orange and the threatened yellow - over the map mode |
| **positions** | below each scored position's name `120  W3 H2 C4` - its score, then want, have and cap; red where it has fewer than it wants, yellow where more | - |
| **roles** | below each province's counters, the theatre's divisions there by role: `L2 W1 HB1 G1 ?1` | - |
| **sectors** | with the choice `front_sectors` (`mechanics/sectors.md`): a ring in a colour of its own at each position of a corps' stretch, one inside the other where several share it; the corps' name and its army's at its first; a thin line home from each of its divisions outside it. A square is a garrison post. **Only of the units selected on the map** beneath it leaves only the selected commands and all under them, a division showing its corps, in whichever theatre they are. Not on at first | the rings and lines |
| **objectives and axis** | `OBJ 40` above each objective, `HOLD` or `INV` for those kinds; the axis's two ways as cyan lines | the lines |
| **hold provinces** | `H 75` | - |
| **command province** | `CMD` | - |
| **the chosen unit** | a green ring where it stands, a dashed white line along its way, a green line to where the AI has it bound | the same |

**Colour where it reads, text where it does not**: up close the surface shows a province's colour only faintly
(`mechanics/mapdraw.md`, section 5), so near, the area is marks and not a tint. The colours go to the map through
`CMapView.OverrideColours`, which a province it answers for takes over the mode's; **while it is set the surface is
drawn unfogged**, an AI country's theatre lying mostly where the player knows little. Shutting the window gives the
mode its colours back at the first moment between the game's hours.

## 5. The decision journal

**Built for the land AI.** While the window is open on a country, the game keeps a journal of that country's
decisions (`CGameState.AiJournal`, `Sim/Agents/Journal`) - set and taken away, like everything the AI reads, only between
the game's hours, and null otherwise, when it costs nothing. The AI writes into it **only figures it works out anyway**:
a test that refuses names itself where it refused, a weight notes each part as it adds it, and nothing is asked that the
AI would not have asked. Not saved, not hashed, not sent; the countries' passes keep running side by side, the one
country's writing behind a lock. The window takes what was written every frame between the hours and keeps the last
five days (`CAiDebugJournal`).

What is written, in the order the agent's hour writes it (`moving.md`, sections 2, 7 to 11, 15 and 16) - the whole land
block, the attack after it, the sealift and the invasions:

| | the record | what it holds |
| --- | --- | --- |
| commitment | `CJournalCommitment`, `CJournalReserve` | each division: committed or held back by the test - its strength and organisation against the bars - kept held back, held back as airborne, committed at peace or outside the largest area, passed over for a sealift or air transports; the reserve's surplus; each recall and detach with its score |
| split | `CJournalSplit`, `CJournalGarrison` | the divisions, positions, front, enemies and strong targets counted, the garrisons and line it came to, the targets in order; each garrison brigaded, kept, unmarked, dropped or marked - or, with the choice `garrisons_by_sea`, marked for another block and shipped there |
| line | `CJournalLine`, `CJournalPull` | each committed division left to its attack, staying, refused leave, already at its best, sent to the lowest key it can reach, sent to the second ring or nowhere - or, with the choice `sealift_line_need`, sent by sea or left to the sealift - with the keys it was weighed by; each short position's pull: its want and count, the divisions keyed, the one pulled - by sea, with the fix - or the reserves sent, or nobody |
| garrisons filled | `CJournalGarrisonTarget` | each garrison target: what it wanted - its share, with what is bound for it from the sea where it is threatened, up to the stack - and had, the garrisons sent, nearest first, and what it still lacked when nobody else could come (section 7.4) |
| reserve placed | `CJournalReservePlace` | each held-back division: busy, bound for a ring province with room - what is there against the room - holding a strong place, outnumbered, sent to the ring province with the lowest key, or with nowhere to go (section 7.5) |
| dispatch | `CJournalDispatch` | the allied-soil budget, the line and garrisons the split gave, and which of the line, the garrisons and the reserve ran - each only where the one before moved nothing - and whether each moved anyone (section 7.1) |
| sectors | `CJournalSectorCut`, `CJournalRelief` | with the choice `front_sectors`: each sector cut - whose, the misfit that caused it, and each command under it with its divisions and positions; each two divisions that changed places, where to, how much nearer home and how much further to march (`mechanics/sectors.md`) |
| fallback | `CJournalFallBack` | each land battle the country defends in the area: held for its depot or its forts, not old enough, not losing enough - its age against the age asked, the attacker's share against 0.7 - no way back for an enemy across a river, held for a friend coming in, no neighbour to go to, or fallen back: the ways best first, and each defender with the way it was sent to and whether the move was taken (section 8) |
| march check | `CJournalMarch` | each unit made a strategic redeployment for a long march, stood down with a battle ahead, a headquarters stood down whose way crosses enemy land, or a division cut to its next step - with the province that decided it (section 9) |
| paradrops | `CJournalParadrop` | each target chosen with its base, each army staged, each transport rebased, each army boarded, each drop ordered (section 9.1) |
| attack | `CJournalTarget`, `CJournalCandidate`, `CJournalAttack` | each enemy front province's weight and its parts - ramp, small area, priorities, the axis, every approach a target, nearness, approaches, routes, a dead end's cut, salients, disconnected approaches, naval base - and its rank, or why it was dropped; each unit beside a target: why it was no candidate, or its cost and the test that passed it over, or joined and whether it must stay, with the odds after; the decision - the stance, may it attack, the defenders, the odds before and after, the two bars, launched, called off or why not - and the units sent, supporting and stood down |
| sealift | `CJournalSealiftTarget`, `CJournalSealiftArea`, `CJournalSealiftPick`, `CJournalSealiftPlan`, `CJournalSealiftBoard`, `CJournalSail`, `CJournalArrivalBoard` | each sealift target set or cleared and why - outside the theatre, surplus, may not be shipped, the fill, a headquarters given its children's area; each area the fill met in its order: enemy or not, need, have, the stranded it may take, what it wanted and its target, or none found; each pick: every candidate's score and the one taken, or none above nought; the embark and debark as they were and came to, cleared or not, the targets' votes and those tried without an embark port; the boarding: the troops and the room, those boarded and marched, the transports sent, a merge; each sailing: who is still to come and whether they fit, the hours of the nearest, whether the fleet may stand in debark, and waits, stays for the naval stance or for escorts - which are named - or sails under a transport or an invasion; a division boarded on arriving at embark (section 15) |
| invasions | `CJournalInvasion`, `CJournalNote` | each step of an invasion's hour that decided anything: over and why - no force, all can walk, no room, the objective no enemy's, a unit worn - no port, the port chosen, fleets merged, the force loaded or waiting for those walking - with the weight aboard, the room and the weight still walking - to the port, carried to an objective no enemy holds, the landing ordered, no landing left; and **the invasion planner's own lines**, as its trace writes them - the candidates and their scores, the staging areas, each plan's landing, divisions, transports and escorts, or why none was made. Both the country's, not an agent's, and shown with every agent's hours (section 16) |
| moves | `CJournalMove` | every move, redeployment and stand-down the AI posts, with **which part of the AI asked**, the compiler's caller (`CLandAttack.Attack`, `CLineFill.SendEach`, `CGarrisonFill.Fill`...), and a stand-down's reason |

In the window:

- **Theatre** tab, **Decisions**: the hour shown - the newest the agent decided anything in, while **Latest** is ticked,
  or any of the days kept by the slider, which writes the hour's date. Its targets best first, each a tree - the weight
  as its parts, the decision with its figures, the units beside it, the candidates cheapest first and then the rest,
  each line choosing the unit - coloured green where launched and orange where called off; a right click centres the
  map. The dropped, then trees of the **Commitment**, **Garrisons and line**, **Line** - the divisions sent first, each
  with its keys, the one taken starred - **Pulls of short positions**, the dispatcher's line, **Garrisons filled** - the
  short first, in orange - **Reserve placed** - the sent first - **Sectors** - the cuts, then the reliefs - **Fallback** - the battles fallen back from first, in
  orange, each centring the map - **March check**, **Paradrops**, **Sealift** - the areas, each with its pick beneath,
  the targets set, the plan, the boarding, the sailing - **Invasions** - each step centring the map, then the planner in
  its own words - and the **Moves posted**.
- **Unit** tab: **Decisions about it, the newest first**, each with its date: its commitment, garrison, line and pulls,
  each attack it was a candidate in and what became of it, the attacks it was sent to or supported, the garrison it was
  sent to fill, its placing as a reserve, its falling back, the march check's rulings, its paradrop steps, its sealift
  targets, its pick, its boarding or march to embark, a transport's sailing and escorts, its invasion steps, its moves.
- **On the map**, with the Map tab's **attack** box (on at first): at each target of the hour shown `#rank odds/bar` -
  green launched, orange called off, grey not, odds of ten or more written `>10`; from each candidate a line - green it
  joins and marches in, dashed blue it joins and supports, grey passed over with the test's word partway along
  (`enough`, `worn`, `odds`, `delay`...). Its second box draws faint lines from the units beside a target that were no
  candidates, with the reason. From a battle fallen back from, an orange line to the way each defender was sent, and
  `back` with the attacker's share at the battle. **The Map tab opens with few things on** - colours, the attack, the
  command province, the chosen unit - for along a front the rest lie on each other.

`--aidebug=GER:2` opens the window on the country's second agent, for a scripted look.

**Its gate**: the save check's `headless ... hash journal=TAG` keeps the journal for that country, takes it each hour as
the window does and tells each day's records by kind. *Checked* 2026-12-01: ten days from 1 September 1939, nobody
playing, with Germany's journal, without it, and on main's build before the journal - the ten midnights' hashes the
same in all three. A day of war writes some three thousand records for Germany: on 3 September 726 divisions committed
and 115 kept held back, 32 garrisons marked and 2 dropped, 849 stays and 6 sends on the line, 659 targets weighed, and
214 pulls of short positions that found nobody and no reserve. And with the rest of the land block, the same day: the
ten midnights from 1 September 1939 again as main's before the journal; five from 22 June 1941 with the Soviet Union's
journal and without, the same. Barbarossa's first day for the Soviet Union: of the battles it defends in its areas, 16
fallen back from, 42 with no way back for an enemy across a river, 13 held for a depot, 118 not old enough and 37 not
losing enough; 165 garrison targets left short; of its held-back divisions 95 sent to the ring, 270 staying for the room
where they were bound, 32 outnumbered and 28 in strong places; nine long marches made redeployments. And with the
sealift and the invasions: Britain's ten midnights from 1 September 1939 as main's before the journal; Japan's five from
7 December 1941 with its journal and without, the same. Britain's sealift met 34 areas a day wanting divisions with a
target found, and in each no candidate scored above nought; Japan's planner wrote some eighty lines a day and launched
no invasion in those five days, its sealift boarding and waiting for those still to come.

## 6. Not built

- **Stage 3, replay to an hour** with the journal on (`replay.md`, the seek).
- The air and the fleets; a "think now" for the played country's units, on a copy of the game.

## 7. Checked

`AiDebugTests` (the copy, each unit's agent and role, the country list, the words and labels), `AiDebugJournalTests` (the
journal kept and found by agent, hour and unit, its dating, the words of every record) and `ConsoleTests`' `debug ai`.
Screenshots, Poland on 1 September 1939 thirty hours on, the window on Germany: OB West's figures and
positions, the western front's positions written beside their names, the divisions by role under the counters, the hold
provinces, the objectives and `CMD` at Bensheim, and the marks of the area and the front along the Rhine; and the
Ob.kdo. des Heeres' decisions of 2 September 06:00 - thirty targets in their rank, Danzig first with all its units
having to stay, Brodnica, Ostroleka and Mlawa launched - with their labels on the Polish front and the candidates' words.
The hashes of sections 2 and 5.

**The title bar**: `WindowFrameTests` - each state's place and size frame by frame, the place gone
back to, a bar dragged, a full window minimised and back, a state asked before the first frame. In the client, Poland
on 1 January 1936, the window on Germany at 1760 by 990, the library's `imgui.ini` in a folder of the run's own and
made anew each run:

- *Pictures of the three states* by `--aidebug=GER`, `GER:1:full` and `GER:1:min`: the bar without its arrow and the
  three signs at its right; the window over the whole screen, the top bar under it, its second sign two squares; the
  bar alone, 620 wide, where the window stood.
- *The buttons pressed by `--click`*, with a change to the library's code for these runs and not kept - its pointer
  given the click script's point, as in the Wiki's checks (`wiki.md`, section 5): the full-screen button filled the screen and
  its second press gave the window back at 940, 120; the minimise button left the bar and its second press the window;
  a double click on the bar filled the screen, **one click did nothing** (the control); the close box shut the window;
  the bar dragged the window, and the bar alone, the window then opening where the bar was left; a drag on the bar of
  a full window moved nothing.

**Not tried**: the real pointer - the disc under it was seen once, where a scripted click left the point on a button;
the map's edge scrolling held under a full window, a scripted run having the edges off; the resize grip's double
click; and the place in the player's own `imgui.ini` after a game shut with the window full. Another window of the
library's with a full one was tried on the Wiki and the mod window (`mechanics/modwindows.md`, section 7).

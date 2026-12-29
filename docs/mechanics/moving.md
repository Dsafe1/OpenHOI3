# Moving and attacking

Stage 5's seventh piece, and **the military AI's third**: what moves the AI's units and makes them attack. The second
piece (`agents.md`) gave every theatre of a country the AI runs an agent, a ladder of commands and a plan; this one
places its divisions - garrisons, a line on its area of operations, a reserve behind it - sends them into battle where
the odds are good enough and calls them off where they are not, and pulls defenders out of a battle they are losing.

Read out of the original in `reversing/findings/FINDINGS-moving.md` (the moving wave, sections A to F), with
`reversing/findings/FINDINGS-aiconsumer.md` (the attack), `reversing/findings/FINDINGS-attackodds.md` and
`reversing/findings/FINDINGS-aihelpers.md` (its odds), `reversing/findings/FINDINGS-opsarea.md` (the area's scores),
`reversing/findings/FINDINGS-power.md` (committing and holding back) and `reversing/findings/FINDINGS-agents.md` (the
frame: the pass, an agent's hour, its lists).

**Mod-able or fixed.** Every count, weight and bar below is **exe-hardcoded** unless said. A mod reaches:
`BASE_STACKING_PENALTY` (the most divisions a position wants, round(0.5 / -value), 5 in Their Finest Hour), the combat
defines the odds read (`COMBAT_LEADER_IMPACT`, `COMBAT_DISSENT_IMPACT`, `COMBAT_SUPPLY_LACK_IMPACT`,
`RIVER_CROSSING_PENALTY`, `AMPHIBIOUS_LANDING_PENALTY`, `BASE_FORT_PENALTY`, `DIG_IN_FACTOR`, `ENCIRCLED_PENALTY`,
`ENVELOPMENT_PENALTY`, `STRAT_REDEP_BASE_SPEED`); the unit files - which types are `garrison_brigade`,
`militia_brigade`, `police_brigade`, `infantry_brigade`, `bergsjaeger_brigade`, `marine_brigade`, `paratrooper_brigade`
and the armour and mechanised types, by key, and every type's attacks, defences, softness, toughness, terrain figures and
speed; the map - forts, infrastructure, victory points, depots, regions; and the strategy's threat, antagonism and
`defend_prov`. Nothing reads Lua.

"An edge", "a real area", "a country's number" and the agent's hours A0 to A9 are as in `agents.md`. **Hostile** is
`agents.md`'s 7.2 test; **friendly land** a province whose controller is of the country's side, or fights beside it and
is not its enemy.

## 1. When (`FINDINGS-moving.md` A.2)

In an agent's hour (`agents.md`, section 3), after its subordinates are sorted:

1. **Every hour**: the provinces threatened from the sea (section 6).
2. **On a full pass, or at war, in an undeclared war or with provinces in revolt every third hour**: the land block -
   positions (section 7), then the fallback (section 8), then the march check (section 9).
3. **Then, on the same gate**: the attack (section 11).

The scores and lists the land block works from (sections 2 to 5) are made again on every **replan** - whenever the area
of operations is set (`agents.md`, 8.1) and whenever the plan's stance changes - and the committing (section 2) whenever
the subordinates are sorted.

## 2. Committed and held back (`ManageSubordinates`, `FINDINGS-power.md`, `FINDINGS-agents.md` C.6)

As the subordinates are sorted, each **division** of the agent's land list that the transport reservation (`IsUnitReservedForTransport`, section 11.2)
does not claim is **committed** or **held back**:

1. The bar: r = our power / their power (`agents.md`, 7.3); **factor** 0.7 above 2, 0.6 above 1.5, 0.2 under 0.25, 0.3
   under 0.5, 0.4 under 0.75, else 0.5.
2. **A theatre agent's division outside its theatre's largest area** is committed and its mark cleared. **With the frontier not at war** a division
   held back stays held back, any other is committed.
3. Otherwise one already held back stays so, whatever its figures - the bar for its coming back, at factor + (1 - factor) / 2 and 0.65, lies behind a test it has already failed and is never reached [exe, `reversing/findings/FINDINGS-liveread.md`, section 16]. And with strength and organisation each the mean of its brigades' shares - **a brigade's strength share is of its most as the game gives it, a reserve's held under its type's by the law's penalty while its country has not mobilised**, so a reserve at its ceiling counts as whole (`reversing/findings/FINDINGS-liveread.md`, section 38): held back where strength < factor
   or organisation < 0.3. The rest are committed.
4. An airborne division (role 8) is held back whenever the test runs, and passed over where the agent has air
   transports.

Then **the reserve**, only with the frontier at war: with c committed and n provinces in the area of operations, where c
> 10 or the agent is below a theatre: surplus = 0, or where c > 1.5 n, c / (10 at stance 4 or 1, 7 at stance 3, 5
otherwise); and where n > c - surplus, surplus = c - n. Otherwise surplus = -2. Then:

- **Recall**: while more than surplus + 2 are held back, the held-back division with the most strength + organisation
  (+1 for airborne), organisation at least 0.33 and strength at least 0.75, is committed again - in single precision, the
  first of equals winning, so divisions near full strength are told apart by what a float keeps of their shares (*confirmed* on the
  running game: Smolensk HQ's 23 held back entering July 1941 the original's in order, where thousandths had
  made three full divisions tie and recalled the 18. Tankovaya in place of the 115. Strelkovaya; `FINDINGS-liveread.md`,
  section 49).
- **Detach**: while fewer than surplus are held back, the committed division with the highest score is held back.
  Bound for (or standing in) a province: skipped where - for a theatre agent - it lies outside the theatre's largest
  area and its focus areas, or where a neighbour, by an edge not impassable, on land in a real area, not its country's, is
  held by a country it prepares war on; on a frontier (an enemy neighbour) skipped where a land battle is on there, or where fewer than two land
  units of more than one brigade stand there [exe, the same section]. Score = ((1 - organisation) + (1 - strength)) x 5, +1 with an attack delay running, +0.9 airborne,
  +0.2 already held back; at stance 3 or more -2 armour, -1.5 fast, and its first brigade militia
  +2, mountain troops -2; below stance 3 +2 fast, +1 armour and the first brigade not looked at; on a frontier, less the divisions already held back standing in the province it is bound for this pass, by the test or by this [exe, `reversing/findings/FINDINGS-liveread.md`, section 19].

A held-back division carries **held back**; one the land block makes a garrison (section 7.2), **garrison**. Committed
divisions standing on a friend's land within the capital's block of land are counted, for the allied-soil budget.

**The split, the allied-soil budget and the garrisons count every division that passed through this**, those held back by the test or since: the list the line itself walks is the committed one after (`reversing/findings/FINDINGS-liveread.md`, section 14; `CAgent.CommittedAtFirst`).

## 3. The area's scores (`ScoreOpsAreaProvinces`, `FINDINGS-opsarea.md` section 2)

Each province p of the area of operations, n of them, m committed divisions, in the area's order:

- Its neighbours by edges not impassable, on land: **friendly** ones counted; **front** ones (in the agent's front list)
  counted; a sticky **interesting** where one is held by a war candidate; a sticky **worthy** where one is held by a
  front-worthy enemy that is major or over 100 IC. The distinct holders of interesting or worthy neighbours (not the
  rebels): where their brigades' combat value, averaged, is at most 15% of the country's, the score is scaled by
  max(r / 0.15, 0.05).
- **Frontier not at war**: 10 x fort + 10, +10 where worthy, and +20 for m mod n of the n provinces, spread by a
  carried fraction in the area's order - **the fraction and the carry in single precision**, each step worked in double
  and rounded back, the carry compared with 1 and 1 taken off. Czechoslovakia's 25 divisions over 35 provinces give 25
  of them +20, where thousandths gave 24; with 25 the sum is 2090, above the 23-division line times the best score of 90,
  so the line fill hands no position a share, every position wants one, and the 10. and 6. divize are stopped where
  they stand (`confirmed` on the running game, `reversing/findings/FINDINGS-liveread.md`, section 69).
- **At war, stance under 3**: from 10; 10 x friendly - 10 where its area holds more than 5 provinces; + 2 x fort + 20
  unless it has at most one friendly neighbour and three front ones; +100 for its own supply depot.
- **At war, stance 3 or more**: 10, or 15 for a depot; doubled for each province of the hostile routes (section 4) it
  borders.
- Then: for a theatre agent, x3 where the province's front of its area is shorter than a fifth of the area of operations
  (the first of its area's fronts holding it; on none, 0 - so a province on no front is always tripled - and the fronts
  always made, the original making them with the area: `theatres.md`, section 2);
  + the strategy's `defend_prov` for it, / 2 at peace, / 8 at war; +100 for each of its regions marked `ai_prio` in `map/region.txt` (*mod-able*; `reversing/findings/FINDINGS-liveread.md`, section 14); x the scale
  above; and **nought** at war where no neighbour was interesting.

The records go in descending order of score, and the scores' sum is kept: the line is shared out by them (section 7.3).

### 3.1 The hold positions at Withdraw (`RebuildOpsAreaProvinceRecords`, `FINDINGS-agents.md` E.4)

Built (`CHoldPositions`), read whole on the listing. Where the plan's stance is 0, Withdraw - which the AI never
picks, and a player may give a headquarters he hands to the AI - a second list is made beside the scores, each time they
are made: wherever a new area is set, and when the stance is set, there where the stance asked is Withdraw (the scores
ask the plan's as it stands). Over the area's provinces in its order, each province at most once a position:

- a province that is **its own depot** and not a position yet is one, **weighted 100**;
- any other - and a depot already a position - names a position **weighted 50**. Over its edges not impassable, to land:
  an enemy holding it across a crossing or a river counts a **crossing**; a friendly holder (on its side, or fighting
  beside it and no enemy) counts, and is **kept** where it is outside the area (the last of them) or, while nothing is
  kept, inside it (the first); a sticky mark is set whenever a neighbour is kept across a crossing or a river. With more
  than one friendly neighbour outside, or none kept, the position is the province itself; with none outside, the kept
  one inside; with exactly one outside, that one where 10 x its forts, + 10 with the mark, exceed 10 x (the province's
  forts + its crossings), else the province itself.

The list stays as it was at any other stance. At Withdraw **the split and the line take it in place of the scores**
(section 7), and the front's coverage (`agents.md`, section 8.4) - each position's share of the line being its weight over
**the scores' sum**, which the hold positions do not make: the original's, kept (`enhanced.md`). *Mod-able*: forts, depots
by the map and the buildings; the weights and the test exe-hardcoded.

## 4. The approaches (`RebuildFrontAndApproaches`, `FINDINGS-opsarea.md` section 3)

After the front list (`agents.md`, 8.2):

1. **Nearness to the objectives**: each front province's mean distance to the plan's objectives in its area; where the
   means differ, each becomes (max - mean) x 100 / (max - min) - 100 for the nearest. Read by the attack at stance 3 and 4.
2. **Target areas** - the way out: the country's own areas, not its capital's and bordering land held against them, that
   the area of operations' areas reach within two steps of area but not without crossing an enemy's - a pocket or a
   colony cut off. Every province of each goes on the **target provinces**; from the three provinces of the area of
   operations nearest each, the way there, every province on it the country does not control and is at war with (or the
   rebels') goes on the **hostile routes**.
3. **The second ring**: friendly land two steps out from the area of operations - not in it and not beside it - each step
   in an area of the supply network and held by the country's side or a country fighting beside it that is not its enemy.

## 5. The hold provinces (`RebuildHoldProvinces`, `FINDINGS-agents.md` C.7, `FINDINGS-moving.md` D.4)

Made again where none are kept, where provinces are threatened, or on a full pass on a day of the month that, **counted
from nought, is divisible by 7** - the 1st, 8th, 15th, 22nd and 29th (`confirmed` on the running game: East
Africa Command's list made again at 09:00 on 1 January with a fifth division come in, its line left at nothing and its
Tanganyikan Colonial Army where it stood; `reversing/findings/FINDINGS-liveread.md`, section 68):
each objective of the plan held by the country's side, scored by its hold score plus its priority; each priority
province the country controls, scored hold score + 200; for a theatre agent, the provinces of focus areas a puppet of the country holds, each but where one of the puppet's land
units stands or is bound - province by province, not the area as a whole (*confirmed* on the running game:
Yemen's 9768 on Britain's East Africa list of July 1941 with Yemen's army in 9750, `FINDINGS-liveread.md`, section 52)
- not for a subject - and its theatre's provinces - for a subject too - scored by their hold score where that is 0.1 or more, rounded a half to the even, and a province in both lists coming twice. In descending order, cut to the agent's
divisions (or the objectives' count, if more) [exe, `reversing/findings/FINDINGS-liveread.md`, section 15].

**The hold score** (`CAIUnit_ScoreHoldProvince`): nought below 200 infrastructure; nought outright for a province without
victory points or a depot beside a war candidate; for France each neighbour Belgium or Luxembourg holds, and for Belgium
each Luxembourg holds - the holder not the country's subject, while Germany holds land, is in another faction than the
country's and is at peace with the holder - **adds 4000 and is counted**, in place of the rest; otherwise, over its
neighbours' holders that are no friend: t = the holder's threat towards the country (+ the country's antagonism of it at
peace) - where t is 100 or more and the holder's surrender progress is under a tenth, t is added and the neighbour
counted (the record's reading, `CAIUnit_ScoreHoldProvince`; on 6 September 1939 it puts Paris before the Belgian border
among France's garrison targets, as both runs of the original send their garrisons); score = their mean / 20 + the count, + what it is worth with **hold** (`agents.md`, 7.6), + 200 where it is
threatened (section 6), + the holder's `defend_prov` for it.

## 6. Threatened from the sea (`FINDINGS-moving.md` A.1)

Every hour: a listed province stays only while it is in the agent's theatre and a sea province beside it holds a hostile
land unit aboard a fleet whose next step is it. Then each enemy fleet handed to the agent (section 12) carrying land
units whose way ends in a province the country owns adds that province. A land unit at sea given a way of one province
into enemy land adds it at once.

## 7. Positions (`CAIUnit::PositionLandUnits`, `FINDINGS-moving.md` A.2 to A.5)

### 7.1 The dispatcher

The **positions** are the area's scored records (section 3), or at the Withdraw stance the hold positions (section 3.1).
n = the committed divisions. The **allied-soil budget** - n
/ 2 where the country leads a faction, else n / 5 where its capital's area borders land at war with it, else n / 3 - less
those on a friend's soil already. Then: **the split** (7.2); **the line** (7.3) where there is a line and positions;
**only where that moved nothing**, the garrisons (7.4); **only where neither did**, the reserve (7.5). Full pass pending
is cleared - on every pass that runs the dispatcher, full or every third hour, and nowhere else
(`CAIUnit::PositionLandUnits`' end, `FINDINGS-liveread.md`, section 134).

### 7.2 The split

1. Each committed division with a `garrison_brigade` is a **garrison**; one marked already stays so only while it stands
   in land the country controls and is not airborne with air transports about.
2. **Garrison targets**: from the hold list, best first, those scoring 20 or more that the country controls, but not a
   province of the area under 10 victory points that is not its own depot. **strong** = those scoring 50 or more.
3. With p positions: garrisons g and line l. No positions: g = n. No hold provinces: l = n less the garrison-brigade
   divisions. Otherwise: front = the front list's size; enemies = the land units on it whose controller is front-worthy and
   whose owner is no friend by the original's `IsFriend`, military access counting (section 38 of the live reads); at war on the frontier front x 2, at least 2 x enemies where their areas hold fewer than 7 provinces in
   all (else enemies), strong = 1 where front <= enemies / 3, enemies x 2; want = min(max(enemies, front), 10 p); g =
   min(hold provinces, n, n - want), raised where below it to min(min(max(targets, garrison-brigade divisions), n), n -
   front), and at least strong; l = n - g, anything over 10 p back to g.
4. Targets are topped up from the rest of the hold list until there are g of them. The list is **kept in descending score**, so one
   added here stands in its place by score, of equals the earlier first (`FINDINGS-liveread.md`, section 21). A **record** already
   taken is skipped, not a province already listed: the hold list can name a province twice, and both records then become targets,
   each wanting its garrison (section 36). Bulgaria's list on entering the save of July 1941 names 4368, 4555 and 4870 twice.
5. **Per block of land** of **the first g targets** (the shortfall to the theatre's largest area's) - **the blocks in the
   order their region groups were made**, standing in for the original's, which is that of the groups' addresses and
   differs from run to run (*Ours*; `reversing/findings/FINDINGS-liveread.md`, section 130) - the garrisons, as the
   garrison list has them, standing in the block or else moving there (the movement reader, section 10) - one standing in
   one block and bound for another counted in both: Poland's 55. reserve division, at 2447 for
   2701, is Warszawa's garrison on 6 September 1939 - are matched to its count: too many - the non-garrison-brigade one with the lowest score is unmarked, the score
   being **that of the last garrison target on the province where it stands or is bound, 1 where no target is** (+1000
   for militia, +500 for police), the first of equals going - Poland's Warszawa HQ at 10:00 on 1 January, its 9th and
   15th Dywizja at 1626 and its 55th Reserve at 2158 all on no target, drops the 9th, which then goes to the line
   (`confirmed` on the running game, `reversing/findings/FINDINGS-liveread.md`, section 70). **A dropped
   division leaves the block's list and the garrisons by the original's swap with the last entry**, so the rest do not
   close up in order: the next drop's first of equals and the order the garrisons are sent in both hang on it - China's
   Yan'an HQ at 15:00 on 1 January, marked 4., 30., 31., 27. and 28. Jun for three targets, drops the 30. and then, the
   28. now standing second, the 28., and sends 4., 27. and 31. Jun in that order (`confirmed`, section 71); too few - of the unmarked committed divisions standing or bound there, facing
   from where they are bound no neighbour the country prepares war on, carrying no armour or mechanised brigade **where the
   agent's frontier is at war** (not the country's wars) and no paratroops with air
   transports about, the one with the best 10 x garrison rating (section 11.3) + (its mean distance to the area + 10) / 5,
   x 0.75 on a front province, x (1.5 - its mean strength share) is marked. **Its strength, not its organisation**:
   `confirmed` on the running game, where every candidate's figure was the strength share
   (`reversing/findings/FINDINGS-liveread.md`, section 34); this said organisation until then, after the fact base's prose.
   A reserve's share, and its garrison rating's fill, are of its reduced most (section 38): Germany's reserve infantry in
   August 1938, at their ceiling, rate at 1.5 - 1 and not 1.5 - 0.75, and the 3. Panzer-Division is marked before them.
   The pick is in the original's precision - the rating's fill a single per brigade, the score a single with double steps,
   compared strictly - so two divisions a thousandth of a share apart do not tie (section 35).

   *What looks wrong and is built so.* **A block short of garrisons takes them only from its own ground**, so the divisions
   a vanished front leaves behind water stay for good: a BlackICE save of June 1941, its Irish front gone, keeps 35 in
   Northern Ireland against the 5 its garrisons want while Great Britain's block lacks 43 - and the drop never lets a
   garrison-brigade division go, so a block holding too many of those keeps them all. **An enhanced game's choice
   `garrisons_by_sea`** (`CGarrisonsBySea`):
   - a division with a sealift target in another block than the one it stands in counts as a garrison of that block alone,
     and may be marked for it alone;
   - after every block's own drops and marks, each block still short - in the blocks' order - takes, by the same best
     pick, a division of another block that is no garrison, is not already shipped elsewhere and may be shipped
     (section 15's `MayShip`) to the area of the block's first target; with none left, an over-full block's surplus
     garrison, a garrison brigade's too, the least by the drop's score first. Each is marked and given that area's
     sealift target - the port near the objectives, or a landing province, the sealift's own - only where its country
     has transports;
   - **short by sea means short of its own targets, except at home** (the user's word, of three ways put
     to him: "B, build it"). The shortfall the split gives the theatre's largest area's block - every garrison beyond
     the targets, which with no front is every division the theatre has beyond its hold provinces - is brought to
     that block by sea only where **the theatre holds the province the country is governed from and the block is
     that province's** (`CGarrisonsBySea.BringsTheRestBySea`); in any other theatre the block takes by sea up to its
     targets' count and the rest stay where they stand, unmarked, as the original leaves them. Britain's home theatre
     so brings Northern Ireland's thirty to Great Britain; the United States' Pacific theatre, whose largest area is
     Alaska's, no longer empties Hawaii for it. A block's own marks from its own ground still count the shortfall,
     the original's; and in a block whose rest is held back so, a division that is the block's only by being bound
     there by sea is marked after those of its own ground and within the targets' count, so one a save of an earlier
     build holds bound for it is left unmarked and the sealift lets it go. *Measured* (`savecheck.md`, `load`): the
     user's game of 11 November 1941, a hundred days - the Pacific theatre's main block "wants 336, 282 of them the
     rest, not brought by sea", the 25th Infantry Division at Honolulu and the 166th let go of their targets in
     Alaska in the hour of the load, Hawaii's block 3 against 3 to the end; the friend's save and the 1936 game as
     before it;
   - the agent's divisions on their way by sea that the commitment leaves out - aboard, or waiting for a transport -
     count for the block they are bound for, by their targets alone, so it does not take more for those coming, and
     are marked its garrisons while it has room for them beside its own; one marked keeps its mark, room or none;
   - **none is shipped in for a garrison that has not gone** (the user's word: "fix the invasion planner
     thing too"). The split counts the committed alone, and three kinds of marked garrison are out of that for a
     while and their block's all the same: one the invasion planner holds - it takes a division at 06:00 and lets it
     go at 07:00 a day or three later, as often as not without sailing; one it has let go that the agent's lists,
     sorted at the day's full pass, do not hold until then; and one waiting for a transport with no target in another
     block. Each is counted for the block it stands in or, where it is bound by sea for another, for that one
     (`CGarrisonsBySea.Away`, over every unit under the agent's headquarters and under no agent below it), and a
     block is short by sea only beyond them. Not one aboard a transport: that one is leaving. The block's marks from
     its own ground still count without them, the original's. Without this a block one short for a day marked
     another by sea, which was dropped the day the first was counted back and let go by the sealift the next noon.
     *Measured* (`savecheck.md`, `load`): the user's game of 11 November 1941, a hundred days, where the planner
     takes divisions about a hundred times - 31 marks by sea before, the 10th Marine Division's five among them and
     none of the 31 for a garrison that had gone, and none with this; the same 17 landings, the original's own. The
     friend's save as before it - Northern Ireland 5 against 5, Great Britain's block 93 of 101 on 12 July with 3
     coming and 8 the planner holds, 113 of 114 on the 25th with 13 - its landings 69 where 76; the 1936 game the
     same eleven, once each;
   - **a shipped garrison** is a marked garrison holding a sealift target in a block it does not stand in - on other
     ground or at sea, where it counts for that block still and is given no other target. The sealift neither
     releases one as surplus nor lets one go at sea, where at war it lets go every unit standing in no area
     (section 15); the garrison fill sends none anywhere on its own ground;
   - **it keeps its mark all the way**, where the original clears a unit's as it goes aboard, as it comes ashore and
     at any count that finds it standing where the country holds no land - a friend's port, the sea - and the drop
     takes none that is aboard; **and the sealift fills no area with a marked garrison** - one stranded outside the
     theatre excepted, which it brings in. The two rules count differently, the split a block's garrison targets and
     the sealift each area's need in divisions, and the sealift looks at its areas the hour a unit lands, a day
     before the split's next count at peace: without this a garrison shipped to a block wanting two, its area needing
     one, was sent back for the largest area's need the hour it landed, and the split shipped the next.

   **Nothing is kept of which were shipped**: the target, which a save keeps, and the mark tell it. At first the
   agent kept a set of them, empty after a load and - what did the harm - losing a division for good whenever it was
   out of the agent's land units at one count, as one the invasion planner takes for a day or three is: the sealift's
   next daily pass released it as surplus and the split gave the target back three hours later. A load still loses
   every mark, as the original's own: the first split after it, which comes before the sealift's first pass, marks
   those on their way again, block by block, while there is room.
   *Measured* on a BlackICE game of the United States', nobody playing, 500 days from 1 April 1936 (`savecheck.md`,
   `load`'s `voyages=`): without the fix two divisions come ashore, once each; with it as first built fifteen come
   ashore 41 times, ten of them more than once - the 1st Marine Division eight times between the West Coast and
   Honolulu; **as corrected eleven come ashore, once each, and stay**, twelve marked by sea in all. Each crossing of
   BlackICE's North Pacific cost a division most of its men in those runs (`north_pacific`, attrition 500, in the mod's
   `map/terrain.txt`), which is what made the loop so dear: a fault of this engine's, mended too - troops
   aboard take no attrition at sea (`upkeep.md`, section 3a). Run again with it mended: without the fix two ashore once
   each, main's build fourteen ashore 53 times - the 1st Marine Division eleven - and as corrected eleven once each,
   landing whole. On the
   user's BlackICE game of 11 November 1941, a hundred days: as first built 39 are marked by sea and 54 targets
   released as surplus, 17 of them in the hour of the load; as corrected 20 and 42, one in the hour of the load,
   where the game without the fix releases 47 of its own.
   *Measured* again on the friend's save, six weeks, as corrected: Northern Ireland 5 against its 5 throughout, Great
   Britain's block whole from 12 July - 93 against 93, and 115 against 115 from the 19th, where the first build's is
   whole on the 22nd - and Britain's theatres holding 357 committed at the end where the first build's hold 353.
   *Measured* on the friend's save, as first built, six weeks on with the fix and without (`savecheck.md`, `load`): without, Northern
   Ireland's block keeps 35 against 5 throughout; with it, 41 divisions are given a target - the field divisions first,
   then the city garrisons carried there with the line - and Northern Ireland ends with 5 against its 5, Great Britain's
   block with 108 against 108 from 22 July, no division lost, Britain's theatres holding 413 committed where 377 are
   without. Before the shipped garrisons were kept and counted, the same six weeks gave 96 divisions a target for a
   shortfall of 43, each left out of the count once it waited for a transport, and Britain's theatres ended with 298.

### 7.3 The line

**An enhanced game's choice `front_sectors`** gives each command a stretch of the line and weighs a division's distance from it in
steps 6 and 7, and after the land block has divisions change places (`sectors.md`, section 5). The wants below stay as they are.

1. **Small fronts**: front provinces whose area has at most 3 provinces and fewer than 5 enemy land units, which a
   committed division stands in or is bound for.
2. **Share**: for each position in friendly land (others keep their old want), have = 0; one whose only front neighbour
   is a small front wants -1000; otherwise cap = **the position cap** and want = trunc(l x score / the scores' sum) up to
   the cap, the rest carried. **The position cap**: nought unless it borders enemy land or lies in the area; the stack
   cap (5) less min(6, 2/3 of its fort), at least 1; where every enemy neighbour's area has fewer than 6 provinces, at most
   the enemy land units beside it (at least 1, doubled where one of those areas is coastal).
3. **Count** [exe, `reversing/findings/FINDINGS-liveread.md`, section 13]: every committed division, garrisons too: the first position in the list that is where it stands or where it is
   bound takes it - standing there it counts as standing and heading unless it is on its way to a province no enemy holds, when it is
   counted nowhere; bound there, as heading. One falling back with under half its organisation is not counted. **For the line**, with focus areas and the frontier at
   war, every land unit of each country fighting on our side that holds a focus area's first province is counted the same way.
   **Ours: an ally's unit is counted by where its country's AI had it bound as the hour's passes began.** The original
   runs the countries' passes side by side on worker threads (`reversing/findings/FINDINGS-ai.md`), and the AI writes a
   unit's destination the moment it sends it, so whether one country's count sees another's orders of that hour is a
   race. A small country's pass is usually done before a great power's orders are given: at 09:00 on 16 July 1941
   Tannu Tuva's pass began 43rd and the Soviet Union's 98th, so Kyzyl HQ counted the three Soviet divisions in 2390
   standing and gave no order. Here the passes run one after another and the Soviet Union's comes first, so its orders of
   that hour sent them away first and Tuva marched its army into 2390. Both July 1941 recordings agree with the hour's
   start (`reversing/findings/FINDINGS-liveread.md`, section 111). **But Germany's orders of the hour are read as given**:
   the main thread runs the list's first six - `---`, REB, Germany, Britain, the Soviet Union, the United States - and
   Germany's pass begins about eighth of 102 every hour, Britain's about 81st, the Soviet Union's about 92nd and the
   United States' about last (192 hours of four recordings). At 09:00 on 16 July Germany's pull sent the 169.
   Infanterie-Division, the 6. SS 'Nord' and the 1. Gebirgsjäger to 1306, and in both runs that hour gave it the Slovak
   2. Pesi divize's count saw them, sending it to 2508 where the hour's start sent it to 1306; Slovakia's pass began
   before Germany's ended in one of the two and after it in the other (section 143). So **ours**: the countries of the
   list up to Germany are read as their orders stand, the rest as the hour began. It is a race all the same - Hungary and
   Bulgaria, whose passes begin soon after Germany's, often give their own orders before Germany's first - and a
   country whose pass begins at once on a worker thread may count before Germany's orders are given. A country's own
   units are read as they are. **Every place** that asks where a unit is going reads another country's
   unit so, not the count alone (`CAgentUnits.Destination`, as `CAiRun.IsForeign` says): two allies' passes had sent
   each a unit to the one province, which of them did hanging on which ran first - which, with the passes side by side
   (`agents.md`, section 12), it may not.
4. **The rest**: nothing given out - every position wants 1; otherwise while the carry is
   over 0.1, +1 to the position with the least want (an over-cap one sorted after), one scoring under 1 left out where the scores come to 1 or more.
   The original gives 2 where a unit standing there has an entry on a list of the unit's own, **not where it is dug in**
   as this said at first: not one of the 2,588 units in the running game at noon on 17 July 1941 held one, and
   nothing here keeps it, so every position wants 1 (`confirmed` on the listing and the running game,
   `reversing/findings/FINDINGS-liveread.md`, section 102). Iraq's Baghdad HQ, its positions made again at 12:00 on 17 July
   as 5463, 5485 and 5552, wanted 2, 1 and 2 by dig-in and pulled the 1. Iraqi Infantry Division off its way to 5485; by
   ones none is short and it marches on, as in both runs.
5. **Supply cut**: where want > trunc(3.5 x cap) and the province's supplies are nought, or its need is five times its
   supplies, want is cut to that and the rest goes to the others under their own 3.5 x cap.
6. **Each committed division** (not a garrison, not airborne with transports), d where it is bound or stands. **Bound
   for enemy land** (held by a country at war with it or by the rebels): **passed over** with a way of fewer than 2
   provinces - an attack on a neighbour is left to run - or where d's area has 3 provinces or fewer; otherwise on as
   below. **Bound for a province that is not an enemy's**, not retreating, holding ground in a battle, and d not a depot:
   sent on to its next step (to d with a way of one), and on as below all the same (`FINDINGS-moving.md` A.4b). Then:
   **staying** where d is a position that wants divisions and whose standing are within its cap - not its have within
   its want; **then only where the may-leave test lets it go** (7.6), strictly for an agent below a theatre, the battle
   it defends not asked about (`FINDINGS-moving.md` A.4e); otherwise, over the positions in their order with a want and under their cap: one where it stands is taken at once - where it is bound for a target province away from the hostile routes, only a position beside one is considered, and scored. Else the reachable position with the lowest key, in single precision [exe, `reversing/findings/FINDINGS-liveread.md`, section 17] - have / want x 100, and the excess over 1 x 100 again;
   at war instead the distance from where it is bound x (have / want + 0.1), x 0.66 for a land battle there; then -50 x its terrain figure there (section 11.3); then x 0.66 for a depot and for a province beside a hostile route; with the allied-soil budget spent, not onto a friend's soil from the
   capital's area (**the soil test**, below). No position and d none: a second-ring province, drawn on a generator seeded with
   **the original's own number for the unit** - the serial of its save pair, which for a unit minted in play is not this
   game's one count (`savegame.md`, section 5; `CGameState.OriginalSerial`) - the first draw's signed remainder by the ring's
   size; not where the unit is bound or stands, only where the land reach test lets it, and the line counted moved whether
   or not the move posts anything. Guangxi's Duli Di'28 Shi, number 6200 of type 4713 in the war start's save, draws its own
   province, so the line moves nothing and the garrisons go, as in both of the original's runs
   (`reversing/findings/FINDINGS-liveread.md`, section 91).
7. **Each position still short** - its fill worked out once, before anybody is pulled to it - pulls the division with the least squared distance x 16 + its dig-in / 100 + its attack
   delay / 1000 - 100 x its terrain figure here (x 0.25 where it is bound for no position or one that wants none, else
   + 100 x its figure where it is bound), the first of them that can reach it and that the may-leave test lets go, as in
   step 6. **Only from a position fuller than this
   one** (`FINDINGS-moving.md` A.4d): this one's fill is (have + 1) / want, the 1 left out where it is its own depot;
   the other's is (count - k) / want, count being those standing there where the division stands in it and those it has
   otherwise, and k - the division itself - 1 unless this one is its own depot, or has nobody and the other more than
   one; a division bound for no position, or one that wants none, or - standing elsewhere than it is bound - standing
   here where nobody stood **as the pull began**, is taken without asking: that standing is the pull's own copy, which
   its picks do not raise, so a division standing here, picked once and still bound elsewhere, is taken again - the German
   71. Infanterie-Division in 2443 on entering September 1939, on a strategic redeployment to 2700 and halted twice
   (`reversing/findings/FINDINGS-liveread.md`, section 149). One standing where it is bound goes to the test with that
   position's standing as its count. At war below stance 2 a division whose position is not over-filled moves only two steps. A pull
   takes one off the other position's count, and off those standing there where it stood in it. **The pull counts its
   picks on a count of its own** - the position's have as the pull begins, one more for each pick - and stops when that
   reaches the want; "has nobody" in k is that count. **A division already bound here is not passed over**: its other
   position is this one, so picking it takes one off this position and puts one back, and the pick is spent. At 10:00 on
   16 July 1941 Smolensk HQ's pull for 2390 took the 124., the 111. and the 31., then the 124. again, which left the
   176. Strelkovaya free (`reversing/findings/FINDINGS-liveread.md`, section 110). **Never pulled**: one retreating, a garrison, one
   airborne with transports about, **one bound for land of a country at war with it beside where it stands** - an
   attack under way - and **one in a battle whose own province is a position that wants divisions** (A.4b). Also never pulled: bound for its own depot under a blocking order, and with the allied-soil budget spent, onto a friend's soil from the capital's area (the soil test).
   **The soil test** (`CAIUnit_IsMoveFromHomeAreaToAlliedSoil`, `reversing/findings/FINDINGS-liveread.md`, section 37): the
   position's province held by a friend - not the country, nobody or the rebels; on its side, or fighting beside it and not
   its enemy - and the division in the capital's area **by where it is bound** (where it stands, bound nowhere) where the
   country holds that; bound for enemy ground, by where it stands, the country holding that. A division standing on a
   neighbour's land and bound home is in the capital's area; it is the send's and the pull's alone. Finding none, with the frontier at war, the nearest fit held-back division (strength 0.75, organisation 0.9, off the front,
   within 80) is sent, one at a time while the position is short, to a position with nobody, or to one with somebody only beside a hostile route or under an attack going against it, and is no
   longer held back - "short" and "nobody" by the pull's own count.

**An enhanced game's choice `sealift_line_need`** (`docs/enhanced.md`; on wherever the country can carry a unit by
sea, and the original's way otherwise): the line ships what it cannot walk - **one way, from the theatre's largest area
into its others, and only to a position short of what it wants**. In step 6 a position the division cannot reach by land,
short of its want, in another area of the theatre the sealift may ship it to (`MayShip`, section 15, step 3), is weighed
by its key with the rest where the division stands in the largest area; in step 7, where neither a pull by land nor a
reserve fills a position in such an area, the keyed division in the largest area that may be shipped there, the lowest
first, the may-leave test letting it go, is chosen. Either way the division is given **the target the sealift itself
gives for that area** (section 15, step 4: a landing province in an enemy's, else the port nearest the objectives), so
that every division bound for one area shares one target and the plan's single embark and debark carries them together;
it is counted at the position on its way and off where it was, and the agent's reassign flag set, so the sealift run
after the land block that hour takes it up. A division standing on a position takes it, as ever, whatever an earlier
position's key was. A division with a sealift target is left to the sealift by steps 6 and 7 until it is ashore in its
target's land, where the sealift drops the target.

At the count of step 3, each of the agent's divisions on its way by sea to an area **other than the theatre's largest** - every one of the agent's, since one
paired with a transport is reserved for it and not committed - counts at the first of that area's positions, in their
order, short of its want, else at the first that wants any and is under its cap; one not yet aboard whose target is not
the area's as it stands now is given that one. **Those counted are the line's, and the sealift's release of the surplus
passes over them**: an area's have counts its garrisons and reserves as well as the line, so what the line sent would
otherwise be released in the hour it was sent. Sent only while a position is short of its want but kept to the cap, so a
want scored a little lower the next day does not undo a sailing. The sealift's need for each area is raised to what its
positions want (section 15, step 1). Which divisions were counted is the agent's, made at each count and empty after a
load until the line's next. **One bound for the largest area is not counted**: the line ships nobody there, and those
waiting overseas for a ship home once stood on paper at its best position - five of Sarreguemines' seven in BlackICE's
October 1939, two being there - so that nobody was sent on foot and the fort was stormed (`savecheck.md`, *The AI's odds
over a war*).

**Only as many as the area can be fed** (the user's word). An area not joined by land to its holder's acting
capital lives on convoys: its industry's supplies are made at home (`supply.md`, section 15), and convoys land no more
of a good in a day than its harbours can (`convoys.md`, section 2). So steps 6 and 7 ship a division there only while
its day's supplies and its day's fuel each fit in the area's **room**: what its harbours land in a day, less what every
unit drawing on the area asks in a day (`supply.md`, section 11, as the pass counts them - its land units, the wings
based and the fleets in port there, anybody's), less what the country's divisions already bound there by sea will ask;
each division shipped taking its own off. An area joined to its holder's capital has no such limit. The transports the
convoys need are not counted, nor the harbours' fifteen days of room: the harbours' daily landing is the ceiling the
convoys cannot pass. *Ours* throughout. The room is made on first asking in each pass of the line, and only read; with
`trace=` the load check writes it (`savecheck.md`).

The first build gave each division its position's own province as its target, and a player's save showed
what followed, mended the same day: the divisions bound for one area held a handful of targets, and the plan carries
only those bound for its one debark, so the rest stood at Kiel beside the transports for good; the sealift released the
line's divisions as surplus every pass and the line sent others; a division the sealift had landed in East Prussia was
shipped straight back to a position short in the west, which shipping only out of the largest area ends; and the line,
which spreads spare divisions to the cap by land, overfilled East Prussia by sea, 36 divisions for a need of 18. A
division the sealift lands in a cut-off area to fill its own need there is the sealift's to bring back.

### 7.4 The garrisons

**Each target is a record**, a province listed twice being two, each counted apart, a province looked up as its last
record. Each target wants the garrisons / the targets, the first remainder ones one more; a threatened one adds the brigades of
hostile land units bound for it; at most the stack cap. **For the human's delegated AI** every division of the
country's with no agent anywhere above it - every one the player commands - is counted where it stands or is bound, after
the garrisons in the country's units' order, so a target it holds wants no more; but **it is never sent**: the original
pushes those divisions onto a copy of the garrisons that only the count reads (`confirmed` on the listing and on the
running original, `reversing/findings/FINDINGS-liveread.md`, section 156; `FINDINGS-moving.md`, C.2b). At
first this took them as candidates too, after a reading that had them so, and a player's BlackICE save
showed a delegated headquarters round a revolt drawing in divisions of two theatres the player held; for a day an
enhanced fix, `delegated_own_units`, stood in for the faithful rule. Candidates: the garrisons alone - not holding ground nor falling back,
that the may-leave test lets go strictly (7.6), in the
target's area (anywhere for a focus area), not in a threatened province, and not taken from a fuller hold position unless
the target is threatened. The nearest **from where it is bound** by squared distance goes (x2 for a role-5 division leaving a
better-scored position); **a tie goes to the earlier garrison in the split's order**: those with a garrison brigade and those
still marked, in the committed order, less any dropped - each by moving the last into its place (section 5 above) - then
each new pick as it was picked - the vector the original's split hands its fill (`reversing/findings/FINDINGS-liveread.md`,
sections 35 and 71).

### 7.5 The reserve

The second ring's provinces, each with room for round(10 x its infrastructure). Each held-back division not falling back,
**not holding ground in a battle** (ours had left both out, and moved held-back defenders out of their
battles to the rear), with no order but a plain move, not a garrison, not already in such a province within its room
(counted as a position's units are, 7.3, so one standing in a ring province and bound for another counts in neither): **stays** beside a war candidate across a river
or in a fort with strength and organisation over 0.3, or beside a war candidate's units, fit, with none of the country's
idle divisions there or fewer than half of those - **the half in whole numbers**, the units over two truncated, so two
idle divisions are enough against five (`reversing/findings/FINDINGS-liveread.md`, section 144; ours had kept it while
twice the idle were fewer, and held the German 206. Infanterie-Division in 1808 against five Soviet units where the
original sent it to the ring); otherwise goes to the ring province, never the one it is bound for, with the lowest distance + 20 x those there
- 30 x (its depot's distance in steps - that province's). With the choice `front_sectors` twice its distance from its corps' sector is
added (`sectors.md`, section 5.5).

### 7.6 May it leave (`CAIUnit_UnitMayLeave`, `FINDINGS-moving.md` A.4e)

Asked by the line (step 6 and the pull, 7.3), the garrisons (7.4), the sealift (section 15), the division picker
(`agents.md`, 10.2) and the province lost (7.7) before a unit is taken
away from where it stands. **Not where it is falling back.** In a battle: not while landing from the sea on enemy ground
with its landing under way, nor in a sea battle's first four hours; and, where the caller asks, not from a battle it
defends - a land battle holds nobody else. Then **the border**: over its province's edges that may be passed, to land
held by an enemy, the **enemies** - land units of countries at war with it - and the **incoming** - land units of
countries it may operate in, bound for its province. Not strict and nobody incoming: yes. Otherwise the **idle count**:
with no neighbour held by a war candidate, 1000; else the other divisions in its province, **whoever's**, with nowhere to
go and no way left, and not on the caller's list. With somebody incoming, no where the count is under 1; strict, no where
the count less the enemies is under 1; else yes.

So a division of an agent below a theatre facing enemy units across a border stays unless more idle divisions stay in
its province than there are enemy units beside it - **a lone defender facing an attacker is not sent elsewhere**, though
the battle itself never holds it. *Hardcoded*: the 1000, the four hours, every rule.

### 7.7 A province lost (`CAIUnit::OnProvinceControllerChanged`, `FINDINGS-moving.md` A.4e)

**At the moment a province changes hands**, every agent of the country that held it is told - inside the game's own
pass, a battle's capture or a rising at midnight - and one answers where the province is beside its theatre (an edge
that may be passed to a land province stamped with its theatre) and **its area now has three provinces or fewer**:

    enemy = the brigades of land units in the area's provinces whose owners are its enemies there
    ours  = the brigades of the agent's land units bound for, or standing in, the area or a province beside it - listed
    while 2 x enemy - ours > 0:
        of the agent's land units not listed, that may leave (7.6, not strict, not from a battle it defends), not
        reserved for a transport, at a third of their strength or more and with a speed of a whole unit or more:
            idle  = the idle divisions beside it (7.6), the listed left out;  under 1: passed over
            score = map distance to the province / speed,  x 10 for a headquarters,  x max(10 - idle, 1),  x 2 fighting
        the lowest under 10,000,000 that can reach the province and may leave strictly is listed, its brigades taken
        off, and sent by the plain way (section 10); none: done

So a counter-attack into a small area - an island, an enclave, a province risen in revolt - and never a defender taken
from its battle. Seen on a recording of July 1941 (`reversing/findings/FINDINGS-liveread.md`, section 122): the rebels
take 6151 in Indochina at midnight on 18 July and Saigon HQ sends the 77th, 81st and 86th Hoheishidan in at once, as
ours now does; the march check makes them strategic redeployments the next hour, an enemy's province at their end
notwithstanding - the AI's redeployment is refused only where the unit is not a land unit (`CSetUnitOrderCommand`, the
original's `CSetOrderCommand::IsValid`). *Hardcoded*: the three provinces, the third, the 10, the 10,000,000. **Ours**:
the agents of a country the AI does not run answer only where the player has handed their headquarters to it.

**It is the only step that answers a rising**, and only at the moment: units busy then, or sent to an earlier rising and
retaking it first, are never sent again, an empty province wants nobody (twice no brigades is none), and the line and
the attack reach rebel land only where the split leaves a line - so in the user's BlackICE game of 2026-12-03 France's
Indochina left Xuan Loi and Thai Binh to the rebels from May and June 1936 until Indochina was freed on 1 July 1937, its
two mobile divisions standing idle a few provinces off for seven months (the user: the original "seems to have the same
problem. Of 3 rebels it only takes out one"). **An enhanced game's fix `rebels_answered_daily`** (`docs/enhanced.md`;
`CProvinceLost.AnswerRebelHeld`): once a day, at the country's own hour after the balancing, every province a country
the AI runs owns and the rebels hold is answered again by each of its agents, in the provinces' order - with two
changes: an empty province wants **one** brigade, and a unit already bound for enemy land is left on its way, so two
risings answered each day do not send the same units back and forth. A province of one level of infrastructure is still
never answered: it is in no area, and no land unit may stand where there is none (section 10; `MayStandIn`) - the
rebels' Cao Bang stays theirs, as in the original.

## 8. Falling back (`CAIUnit_FallBackFromLosingDefences`, `FINDINGS-moving.md` A.6)

For each province of the area that is not its own depot and has a fort under 3, each land battle there at least 12 hours
old (25 at stance 3 or more) in which the country defends and **the attacker holds more than 70% of the strength**:
its neighbours are scored - one at war with the country across a river or a crossing ends it; one the country may operate
in (its side, or a co-belligerent not at war with it), infrastructure + 2 x fort, +10 across a river, +100 for the
province's depot, / 100 inside the area. With no friendly land unit standing beside the province and bound for it, every
defender with no blocking order is sent, **the last of the side first**, one to each neighbour in score order, round again
(`FINDINGS-liveread.md`, section 24) - **but where a neighbour outside the area exists, the walk ends at the first one
inside it**, and that ends the sending: the list is gone round again only when the walk reached its end
(`FINDINGS-liveread.md`, section 118). So with two neighbours outside and any inside, two defenders go and the rest stay
for the next pass: the July 1941 save's 1809 sends the 119. to 1810 and the 125. to 1929 at 15:00 on 17 July and the 64.
an hour later, where ours had sent the 64. back round to 1810 with them. **An ally's defender is sent too** - the
battle is one the country defends where it is among the side's countries still in the fight (`CCombatSide.Standing`),
and the loop over the side's units asks only that a unit is a land unit with no blocking order, never whose it is: read
again on the bytes (the side's list of units, a land-unit test and `UnitHasBlockingOrder`, then `CEU3AI::MoveUnit`
with nothing between). So an AI moves another country's defenders, **a player's among them** - kept as the original's
and listed in `docs/enhanced.md`. Built (`CLandBlock.FallBackDefenders`); before that only the country's own
went. *Ours*: such a move is posted as its own country's command, which finds the unit and routes it by its own country's
rules as the original's command does, and the unit is not marked bound in the pass - another country's pass reads it as
the hour began (`agents.md`, section 12), so a mark made at once would be read differently side by side. A sent unit
sets full pass pending, after the dispatcher has cleared it, so **the next hour's pass is full**, whatever the hour
(`agents.md`, section 3; `FINDINGS-liveread.md`, section 134).

## 9. The march check (`CAIUnit_CheckLandMarches`)

Over the agent's land units **not retreating**, with a destination and a way: a march long enough - not to a neighbour,
and the distance at least the unit's speed x 0.25 x (200 at war, 600 at peace) - becomes a **strategic redeployment**
(section 10); **with more than one province left**, a unit in a battle whose next step is enemy-held is stood down - so an
attack, whose way is the one province attacked, is left alone; a headquarters whose way crosses enemy land in an area of
more than 3 provinces is stood down, a division cut to its next step.

**A unit the same pass has just sent elsewhere is looked at too** (`reversing/findings/FINDINGS-liveread.md`, section 148,
on the listing and the recording `wr20`): "a destination" is the AI's - where this pass sent it, its command still waiting -
and the redeployment is asked of it; the way walked is the one the unit still has, the old one, so a division whose old way
crosses enemy land is cut to that way's next step after its new order, and the cut, run second, stands. The Soviet 15.
Tankovaya Diviziya at 01:00 on 18 July 1941: the line sends it to 2509, its old way to 2275 crosses 2390, Germany's since
that hour, and it is cut to 2770.

### 9.1 Paradrops (`CAIUnit_PlanParadrops`, `CEU3AI_RebuildWeakEnemyPorts`; `FINDINGS-liveread.md`, section 127)

Built. **The targets** are made again once a day, at the country's hour of the day (`id % 24`), beside the
invasion ranking: over the countries the country is at war with, in the database's order, and then its prepared wars'
targets - not deduplicated, so a country on both is walked twice - each target's own **capital** (not where its
government sits) where no land unit of anybody's with a brigade stands, and every port of each of its areas of **at most
5 provinces** where none stands. Each is scored, in single precision, **100 a whole level of naval base built** + **10 a
level of air base working, in fractions** + **1000 where the province is its own depot**, kept above nought, highest first
and a new one after its equals. A loaded game has none until its hour, as the original's list is not saved.

**The planner** runs in the land block between falling back and the march check, only for an agent with air transports
(`agent.AirTransports`), and only where its headquarters has a theatre. Its airborne armies are its land units of the
airborne role, of every level, in the order of its land units, put on their list as they are sorted - and there **a staging
province with no air base built to level 1 is cleared**, with the set-param command (sealift target kept, staging nought).
k is the lesser of the airborne armies and the transports.

1. **Targets**: down the list while fewer than k, each takes **the nearest air base** of any area held by the country or a
   country it is not hostile to (itself first, then the database's order) - at war, only its own where the target lies on
   another continent from the headquarters - if its distance x 1000 is within **the first transport's range** (ours: the
   unit's shortest wing range). An area's air bases are its provinces with an air base built to a whole level, the
   largest first. The base is the slot's **staging**.
2. **Staging**, round the slots in turn: each base takes the nearest free airborne army not aboard a fleet and not holding
   ground - one already standing there or bound there at once - the distance in single precision, **100,000 more where
   the country cannot get from the base to the army by areas** (enemies avoided). Its staging becomes the base (set
   directly and by the command). Bound there already, nothing more; joined, **it marches there** (the AI's move, very
   safe); else it marches to the nearest air base of its own area, if it is not bound there; else, with no sealift target
   yet, its target becomes the base's area's nearest port (the command, staging the base) - a call for the sealift. A slot
   that finds no army ends the round; the rounds go on while one gave somebody and armies are left.
3. **Boarding**: each airborne army not aboard a fleet and not holding ground, whose destination (or place) has an air base
   built and a holder it may operate in, takes the nearest empty transport (measured from the transport's base to where
   the army stands), each transport once. A transport based elsewhere is sent there with `rebase_air`; one based there
   loads the army (`CLoadOnPlaneCommand`) and is sent on `paradrop_mission` **to the army's staging** - unless the army
   is at its staging, is not standing there, or may not board.
4. **Dropping**: for each slot whose target is now held by an enemy (a war, the rebels, or a war nobody declared over it),
   every transport based at its base, going nowhere and with no order (or `support_attack` or `carrier_protection`):
   empty, it loads one airborne army standing at the base and not yet loaded and flies `paradrop_mission` at the target;
   carrying, with no order, in no battle and at its base, it is sent.

**A land unit aboard an aeroplane still walks.** The 1. Fallschirmjäger Division of the July 1941 save is aboard the 14th
Air wing, based at Oslo, while it stands in Berlin - the running game's `carried_by_air` points at the plane and the
plane's carrying list holds it. At 03:00 on 18 July Oslo, Norway's capital and empty, comes on the list with Oslo itself
as its base, and the planner marches the division there by strategic redeployment through Sweden, where Germany has
military access; it walks, still aboard. So nothing here holds a plane's passenger back from a way of its own
(`transport.md`, *Ours*, struck through; `enhanced.md`).

**An enhanced game** with the fix `plane_passenger_march`: a land unit aboard an air unit that is given a way
gets off first - where it may get off, standing on land with its air unit at its base - and is given none otherwise,
the move test refusing it. So the planner's march of step 2 lands the army at its staging base as a plain unit, and step 3
boards it there; an army whose air unit is in the air is left alone until it is down (`docs/enhanced.md`).

## 10. Moving a unit (`CEU3AI::MoveUnit`)

To a province: a retreating unit is not moved; **nor one the click's test refuses there** (`movement.md`, section
1) - so a unit marching into a battle is neither halted nor sent anywhere, and the pull-in of a headquarters attacking
(6) does nothing: Poland's Armia Modlin, attacking 1749 from 1809 at the war's start, is picked 1809 and kept on its
attack, where ours had halted it (`confirmed` on the running game, `reversing/findings/FINDINGS-liveread.md`, section
88); where it is the province the unit stands in while it moves, a
**stand-down** - no order, no way, out of the battles it attacks in, where it stands (`CCancelMovementCommand`); where it
is going there already and not fighting, nothing - **in a battle it is ordered again, which takes it out of the battle**,
so a caller that does not want that skips it (11.2); otherwise the march (`CMoveUnitCommand`), or a strategic
redeployment where 9's test says so (`FINDINGS-moving.md` A.4c) - **whatever order the unit already holds**: a division
redeploying that is sent somewhere else far off is given a new redeployment, and keeps its pace. Ours had passed over a
unit already redeploying and sent it a plain march, which left it standing a day until the next pass redeployed it -
the United States' 43rd and 1st Cavalry Divisions re-aimed at 11:00 on 1 January (`confirmed` on the listing,
`reversing/findings/FINDINGS-liveread.md`, section 75).

**Where a unit is bound** is asked two ways, by two readers of the original's. **The pending destination**
(`CUnit_GetPendingDestinationProvince`, `CAgentUnits.Destination`): where the AI sent it this pass, or its way's end;
**with neither, the province of an order still under way** - anything but none or a plain move, a support attack's
among them. **Every order the AI gives binds its unit at once but a support attack**, which binds nothing until its
command runs: so a unit the attack (11) has just told to support one target is still free for a later target of the same
pass, and is sent there if it joins - the Soviet 3. Gvardejskaya Strelk. Volnovakhskaya Div. at 1750 joins the attack on
1689 at the load of July 1941 as a unit that must stay and support, and is then sent to 1749, where the original's own
run sends it (its support order itself is not in the recording) (`confirmed` on the
listing, `reversing/findings/FINDINGS-liveread.md`, section 124). A stand-down clears the first at once and posts its "no order" as a command, so a division the AI halts on a
strategic redeployment answers the redeployment's province for the rest of the pass: the second ring "halts" the Soviet
99. Strelkovaya Diviziya where it stands at 144 at 06:00 on 17 July 1941, and the pull, seeing it bound for 1589 and so
for no position, takes it to 619 without the fullness test, in all three runs (`confirmed` on the listing and the
running game, `reversing/findings/FINDINGS-liveread.md`, section 101). The attack (11) asks this one, and so does the
line's look at each committed division (7.3, step 6) (`reversing/findings/FINDINGS-aiconsumer.md`,
`reversing/findings/FINDINGS-moving.md`, A.4b): so a division waiting beside a province on a support attack counts among
its attackers - Poland's 30 Dywizja Piechoty at 1808 at the war's start keeps the odds on 1749 at 1.5 and the attack
going, as in both runs, where without it they fall to 0.04 and the 13 Dywizja Piechoty is halted. **The movement
destination** (`CUnit::GetMovementDestinationProvince`, `CAgentUnits.MovementDestination`): **nowhere under a support
attack**, whatever its way; otherwise the same. The pull and the count of a line's positions ask it (7.3), as do the
headquarters' places (`agents.md`, section 6), the detach (2), a unit's anchor and the embark tally of the sealift (15) and an
invasion's march to its port (16) (`reversing/findings/FINDINGS-liveread.md`, sections 14 and 101;
`reversing/findings/FINDINGS-power.md`; `reversing/findings/FINDINGS-subdivide.md`;
`reversing/findings/FINDINGS-theatre2.md`) - a division on a support attack counts at the province it waits in. Which
reader the rest of the original's callers use was not looked up; they ask the pending one here. Set against the July
1941 series' three runs: 102 alone where there were 109, the 1. Gebirgsjäger-Division at hour 29 among them; the war's
start, entering and 4 January unchanged.

**The way.** A move asked for safely - the line's, the garrisons', the rear's and the reserves' - takes the **very safe**
way: short of the goal, a land unit does not step into a province held by a country at war with it or the rebels, nor
into one with a land battle in it. The line's reach tests (7.3) - the send's and the pull's - ask what the original's
asks of a land unit (`FINDINGS-balancing.md`): **no way at all, but whether the areas are joined** (`CAiMoves.ReachesByLand`),
as the balancing does. They asked the safe way until the running game's new game showed the difference: at
its second hour Italy's line sends four Eritrean divisions to 9734, already full, and none to 9960 or 9980 in Somalia, which
no land of Italy's joins to Eritrea - where the safe way, through weakly held Ethiopian land, had chosen them, the very safe
move had then found no way, and the pull had seen both positions filled (`reversing/findings/FINDINGS-liveread.md`, section
60). The marching loop the safe way once ended (`FINDINGS-moving.md` A.4c) does not come back: no area held by an enemy joins
two areas. Other reach tests - the garrisons' - still ask the safe way, not having been set beside the running game. The fallback and the march check's cut take the plain way, which only the step rules hold back
(`movement.md`). **A strategic redeployment** always takes the very safe way, whoever orders it (`movement.md`, section
3). It is an order: the unit goes at `STRAT_REDEP_BASE_SPEED` x its province's infrastructure (between a hundredth
and a whole) instead of its own, and does not fight on the way (`movement.md`); each hour of the way starts its attack
delay again (`landorders.md`, section 8). **A support attack** is an order: the unit is stopped where it stands, waits
beside the province until a land battle begins there, is given the way in then and joins it without making progress -
it attacks and does not enter - and the order ends with that battle (`landorders.md`, section 7). Its way into a
province where nobody fights yet is taken away with the order.

## 11. The attack (`CAIUnit_ManageLandUnits`, `FINDINGS-aiconsumer.md`, `FINDINGS-moving.md` B)

Nothing for an agent with no committed division or whose frontier is not at war - which the rebels' land beside the
area makes it, and a war nobody declared, as a declared war does (`agents.md`, section 8.2, step 7).

### 11.1 The targets

**The ramp**: the front provinces' distances from the area's first province's depot, max and min. For each front
province p held by an enemy: weight 1, or (max - its distance) x 500 / (max - min); **in the Arcade game mode a flat
100, the distances not measured** [exe] (`supply.md`, section 19); x2 where its area has under 3
provinces. Its land neighbours: an enemy one adds half its objective priority; one the country may operate in is an
**approach** (all approaches in the target provinces makes **all targets**), and makes it worth attacking where it is the
country's own or a country's that exists. Not worth attacking: dropped.

- **Stance 3 or 4**: + p's objective priority; + 90 on the plan's way, + 45 beside it, for each of its two ways; + 1000
  for all targets; + its nearness to the objectives (section 4).
- **Every stance**: + (approaches - 1) x (20 at stance 3, 10 at 4, else 50); for each hostile route + 1000 where it is p,
  + 500 where beside it.
- **The dead end**, off the routes: a single approach, in an area of more than 5 provinces, leading to an area of more
  than 3, from which fewer than 3 approaches go on and no sea that p touches too (a sea beside the approach alone does
  not count; *read* in `reversing/findings/FINDINGS-liveread.md`, section 59: Italy's 9807, inland behind Eritrea's
  coast, dropped as the original's), while another enemy front province of p's area has an
  approach p lacks - dropped where that approach has fewer than 2 ways on or below stance 3, else x0.25 (stance 3) or
  x0.5.
- **Stance 3 and up**: for each enemy neighbour with a friendly neighbour of its own and fewer than 3 enemy ones, +125
  (+250 at 4); approaches cut off from each other, +200 (+400).
- A naval base: + 5 x its level + 100.

Kept in descending order.

### 11.2 Each target, best first

**Stance**: 4 where the weight is 500 or more, else the plan's. **May attack**: the plan's stance over 1; or the province
the rebels'; or its area under 6 provinces; or nobody standing there and stance 3 or more; or its friendly neighbours
lying in more than one block of land (**shared**).

**Candidates**: the childless land units beside p - **where bound somewhere**, not bound for enemy land, not a garrison and
this agent's; **one standing still is a candidate whichever it is**, a garrison or another agent's unit among them
(*measured*, `reversing/findings/FINDINGS-liveread.md`, section 58: Italy's Divisione Libia, picked a garrison at a new
game's second hour, joins the attack on 9987 the same hour); may attack; not in a battle - **on either side**, `IsHoldingGround` - where bound somewhere, or not shared, or not standing in a
target province; not dry of
fuel; not held back unless shared; not reserved for transport - bound by a sealift for the plan's debark and walking to or waiting in the embark area or bound into the debark area. **Cost** = 10 x the enemy land neighbours of
where it stands - 10 x its terrain figure at p (11.3) + 100 where its garrison rating is over 95; / 10 for another
agent's unit, else / 5 with a blocking order. Taken **lowest cost first**, equals in the order met - the list kept
ascending, a new candidate put before the first of a higher cost (read again, section 58).

**The defenders**: p's land units at war with the country, the rebels', or of an undeclared war covering p. **The odds**
(11.4) of the units already bound for p against them.

**Committing**, each candidate: skipped with a combat cooldown and defenders; retreating; where the odds are at least the
stance's bar (5 at stance 2, 3 at 4, else 4) and its province has more than one enemy neighbour; and, where p's area has
more than 5 provinces, not shared, and p is defended or the stance under 3, strength under 0.7/0.5/0.6 or organisation
under 0.75/0.5/0.6 (stance 2/4/else). It **must stay** - and supports rather than marches - where something beside it is
**uncovered**, where it stands draws on a depot, nobody there can stand in for it, and it does not stand in a target
province. **Uncovered** neighbours of its province, by edges not impassable, in a real area and held by an enemy - **p
itself left out** - are those where anybody stands or a land unit of the holder's or a friend's beside it is **bound there - its way ending
in it, not merely its next step**, as the original's collector asks the path's last province (`confirmed` on the listing,
`reversing/findings/FINDINGS-liveread.md`, section 94: at 21:00 on 16 July 1941 the Soviet 5th Army passing through 1351
on its way to 1530 leaves 1351 covered, and the 5th H Arm Division goes into 1395 by a plain move, as in all three runs,
where ours had given it a support attack and so its way an hour later) (any, where the unit's area is
one province and the neighbour's more than five) that no land unit of the country standing in the unit's province is bound
for - at stance 4, none of the country's at all (*read* on the listing, `reversing/findings/FINDINGS-liveread.md`,
section 85: at 21:00 on 6 September 1939 the 36. Infanterie-Division (mot) beside nothing but its target goes in). A stand-in is a land unit there that is not a headquarters, in no battle, bound
nowhere, not reserved for transport and **not already joined to this attack**, of the country's own or of a co-belligerent
it is not at war with, neither of them the rebels. So of three units in one province the last to join supports, the two
before it each having had a stand-in (*measured* on the running game, `reversing/findings/FINDINGS-liveread.md`, section
54). It joins; the odds are worked out again, and where they fell it leaves.

**The decision**: attack bar 3 at stance 2, 1.1 at 4, else 1.5; cancel bar 0.8 - 0.2 and 0.01 where shared or where an
attacker draws on no depot while p has a working port. Where it may attack, the odds reach the bar and at least one
joined unit need not stay: each not bound for enemy land - **p included, so a unit already on its way in is not ordered
again** - and not retreating attacks - **a move into p**, or a **support
attack** for one that must stay. Otherwise, where the odds are under the cancel bar before and after: each joined unit
bound for p, not retreating, **stands down**. **The human's delegated AI** neither sends nor stands down a unit with no
agent anywhere above it - the player's own (built; the launch and the cancel of `CAIUnit_ManageLandUnits` on the listing).

### 11.3 A unit's figures

- **Garrison rating** (`RateUnitAsGarrison`): over its brigades, score 100 police or garrison, 90 militia, 75 paratroops or marines,
  20 infantry, 10 mountain, 1 else; r = (score / n + (2 - n) x 20) x (2 - mean strength share), between 1 and 100; nought
  with no brigades.
  **An enhanced game** with the fix `garrison_rating` leaves the last factor out: r = score / n + (2 - n) x 20,
  so that a unit rates as what it is, worn or whole - two militia brigades 90 at any strength, where the original's rate
  99 at nine tenths and are held back from the attack as a garrison (section 11.2). The pick of a garrison (section 7.2)
  keeps its own factor of 1.5 less the strength share, which sends the worn first (`docs/enhanced.md`).
- **Terrain figure** (`GetUnitTerrainModifier`): its type's terrain figures for p's terrain - attacking, attack + movement; otherwise its
  defence, + the same attack + movement where a land neighbour is held by a war candidate.
  **An enhanced game** with the fix `ai_terrain_neighbour` reads that second term on the neighbour's ground,
  which is the ground the unit would attack into: the best of such neighbours' attack + movement, nothing for one with
  no terrain (`docs/enhanced.md`).

### 11.4 The odds (`CAIUnit::EstimateAttackOdds`, `FINDINGS-attackodds.md`)

Each side's units u, weight = mean strength share x mean organisation share x (engagement + its modifier): A += (1 + the
country's `soft_attack` modifier) x soft attack x weight; B the same for hard; C the mean softness; D the mean
toughness (theirs: defensiveness) x its last combat's defence product x its landing's defence scale / 10^6 - **the
product of the last hour any battle worked it out, kept when the battle is over**, nothing clearing it, and nought on a
unit no battle has worked out since it was made or loaded, a save keeping none (`FINDINGS-attackodds.md`, section 7).
So the four German divisions whose attack on 2390 has ended by 10:00 on 16 July 1941 still count their toughness at
noon: the original's odds stay about 10 in all three runs and its 6th H Arm Division keeps its way to 2448, where ours,
counting toughness only while a unit fought, had fallen to 2.8 and sent it in (`confirmed` on the running game,
`reversing/findings/FINDINGS-liveread.md`, section 93). *Set beside the running game on 2026-11-10, 81 estimates of 16 July 1941: within 11%, half within 4%, Germany's single-unit estimates within 0.5% but one (`reversing/findings/FINDINGS-liveread.md`, section 6).* Ours: engagement x (1 - the attacker's
share) for each battle it defends in, again where that share is over a half. Theirs: for its first battle as an attacker,
x min(that battle's odds, 4) / 4 (0.01 for nought). Their damage = (1 - D_ours / 100)(A_theirs C_ours + B_theirs (1 -
C_ours)); ours the same the other way; **odds = ours / theirs** - nought with no unit, 100 with no defender, 50 with no
damage of theirs. The modifier (`FINDINGS-aihelpers.md`): the sum, not the product, of the combined arms, experience,
leader, dissent, supply and difficulty terms, the stacking from brigades over 3 a province, the weather, a river or a
landing, the terrain and the fort - for attackers; the fort defence, combined arms, experience, leader, dig-in, terrain,
dissent, supply, difficulty, encirclement, stacking and envelopment - for defenders. The stacking is less the country's
`unit_cooperation` and a hundredth for each point of the theatre leader's skill, as in a battle, and the country is the
lender's for a lent unit. *Set beside the running game on 2026-11-12, an hour after a save with every unit's cached half
fresh: 183 attackers' modifiers and 130 defenders' of Germany, the Soviet Union and Italy, every one the same
(`reversing/findings/FINDINGS-liveread.md`, section 55) - Germany's 0.050 apart wherever crowded until `unit_cooperation`
was taken off.* So the Soviet Union's estimates that stood about 4% high in section 6, read in the first hours after a
load, were most likely its units' cached halves still nought there (*inferred*: nothing differs once they are fresh). Nothing holds the odds above
nought: an attacker whose modifier is below -1 weighs negative, and the odds with it (`FINDINGS-liveread.md`, section 46).

**An enhanced game** with the fix `ai_odds_fresh_defence` does not read what a unit's last battle left. For a
unit **no battle is working out** - in none, or in one whose first hour has not come - D counts the defence product
**the battle weighed would give it**: every term of a battle's hour (`landcombat.md`, section 4), multiplied as there,
over the target province, an attacker from where it stands; the directions are the provinces the attackers stand in, the
crowding the AI's own count of brigades over three a province (the defenders' held to a hundred), with the night, the
cut-off land, the fleets beside the province and a coastal fort met from the sea as a battle there would have them. **A
unit in a battle keeps the battle's product.** So a fresh attacker counts its toughness and a fresh defender its
defensiveness, where the original's count none, and a veteran is not judged by a battle long over. *Ours*: the
original has no such rule. The landing's defence scale is the unit's as it stands (`docs/enhanced.md`).

*What looks wrong and is built so.* **Nothing holds (1 - D / 100) or a unit's weight above nought** [exe], and with a mod's
larger figures both go under it. Their Finest Hour's infantry has toughness 3, BlackICE's 28 [mod: `units/`], a unit counting
it twice. **With D of the attackers at a hundred or more their damage is nought and the odds are 50**, whoever defends. **With
D of the defenders over a hundred and the attackers' weight below nought** - eleven levels of fort at BlackICE's -0.23 take
2.5 off [mod: the province's buildings, `BASE_FORT_PENALTY`] - two minuses make a plus, and **every division more makes the
odds better**. *Measured* on a BlackICE game of this engine's, nobody playing, from the 1936 start: on 1 October 1939,
1 January and 1 April 1940 every French division beside the Westwall whose D was a hundred or more read exactly 50 against
it, 136 of 136, and none other did; on 1 January 1940 all 55 German divisions beside Wissembourg read 18.7 against its
four. By 1 April the attacks had cost the Axis 1,062,729 men in France against 55,720, and the Allies 303,041 in Germany
against 27,109. That the original's BlackICE does the same is *inferred* from its formula, and was not watched.

**An enhanced game** with the fix `ai_odds_as_battle` counts hits as a battle's shots land (`landcombat.md`, section 5):

    a unit's weight = strength share x organisation share x engagement x the product of the battle's terms
    shots           = the side's soft attack x the other's softness + hard attack x (1 - it), none below nought
    met             = the shots up to the other side's whole toughness or defensiveness, its units' summed
    hits            = met x (100 - the chance to avoid a shot met) + the rest x (100 - the chance past it)
    odds            = our hits / theirs; 50 where theirs are nought, as before

The chance to avoid a shot met is `BASE_CHANCE_TO_AVOID_HIT` with the owner's `ground_defence_effiency`, the mean of the
side's units; past it `CHANCE_TO_AVOID_HIT_AT_NO_DEF` [defines] - each held to 99 and cut to a whole per cent as a shot's
is. **The product** is of every term a battle's hour would give the unit (`landcombat.md`, section 4), by day, each (1 + it)
and a hundredth at the least, the crowding by the AI's own count of brigades. **Multiplied and not added**, as the battle
does: added, a tank division's experience, combined arms, leader and pride outweigh eleven levels of fort, where in the
battle they multiply the hundredth it leaves - *measured* on a game of 1 July 1940 at Sarreguemines, a motorised division
0.31 added and 0.06 multiplied, the French division there 1.99 and 1.27, and the odds of the battle 1.26 and 0.64 beside a
bar of 1.1. *Ours* throughout. Everything else of the odds stands: which units are weighed and the bars (11.2). So a front's width is still not
asked: more divisions than can fight at once count whole.

The original keeps the half of each modifier that hangs on the unit alone - for attackers everything before the stacking,
for defenders everything but the stacking and envelopment - from the unit's hour to the next, and **never initialises that
cache**: after a load each unit's first look counts the real half or nought, by what memory held, a quarter of them nought
in one run of the 1941 save and others in the next (*measured*, section 46). **Ours** counts the real half always - it
cannot do otherwise and it is what most units used - and works it out at each look rather than once an hour
(`docs/compatibility.md`, entry 24). Entering a loaded game can therefore attack where the original happened not to: Japan's
11\. Hoheishidan on 9381 in August 1938, whose half was nought that run. **The savegame tool's playback hands over a
recorded run's halves** for entering alone (`CGameState.FirstLookModel`, `docs/replay.md`, section 9), memory's float
where the dirty byte was nought - nought nearly always, now and then leftover bits, and now and then not a number: a
defender's NaN makes the original's damage not a number, which its test against nought (`comiss`, `jbe`) takes as no
damage, so **the odds are 50** and the attack goes in (`CAiCombatModel.NotANumber`; *measured*, the Soviet attack on 2701
on entering July 1941, `reversing/findings/FINDINGS-liveread.md`, section 109).

### 11.6 The axis (`CAIUnit::UpdatePlanAxis`, `FINDINGS-agents.md` E.5)

At the agent's hour A0, while its plan has not been posted, and at every change of stance, for a theatre
agent of a country the AI runs: at stance 3 or 4, of every pair of a province of its area and one of its plan's
objectives the nearest, and the way between them from that province on, is the plan's **path**; at any other stance
the path is empty; a second path is always empty. Posted only where it differs. The attack weighs it (11.1).

### 11.5 Calling off (phase 3)

Each land unit of the agent in a battle, bound for an enemy province not on a hostile route: standing in a target
province, stood down where every friendly neighbour of where it is bound lies in its own area; defending where the
attacker holds more than half the strength, stood down, falling back or not; on a support attack where every attacker of its
battle has an order that is neither a plain move nor none, stood down (`FINDINGS-liveread.md`, section 20).

### 11.7 Quiet fronts (ours, an enhanced game's)

A mod keeps the AI from attacking into a stretch of front for a time with `common/openhoi_quiet_fronts.txt` `[mod]`,
which the original never opens and a faithful game does not read (`CQuietFrontReader`, `CQuietFronts`). No odds can do it:
a province nobody holds is worth any attack. An entry is a block of any name:

    maginot_line = {
        no_attack_into = france_alsace     # a region of map/region.txt or a land province's id, a line each
        no_attack_into = 2684
        trigger = { faction = axis }       # asked in the scope of the country that would attack; none always holds
        unless_defenders_below = 10        # optional
        max_divisions = 4                  # optional
    }

- **Before the hour's passes** each country the AI runs that is at war is given its barred provinces: those of every
  entry whose trigger holds for it, where an enemy of its holds the province at that hour. A country a person plays has
  none, its theatres handed to the AI neither.
- **`unless_defenders_below`**: the entry bars nothing while fewer enemy divisions than this stand in its enemy-held
  provinces, counted together. So a line a person strips is open.
- **A barred province is kept clear by land units**: it is no target of the attack (11.1) and of a paradrop (9.1); no
  move is posted to it or by a way through it (10); and a land unit already on its way in, or supporting an attack on
  it, is stood down at the start of its country's pass, unless it is falling back.
- **Not held back**: a person's units, ships and aircraft - bombers still fly over the line - and a landing from the sea,
  which is planned by areas (16).
- **`max_divisions`**: the most divisions each country it binds lines up in a province that faces the quiet front, the
  rest its reserve. Without it an AI at rest puts its whole army on the line: 8 or 9 divisions in each of the Westwall's
  provinces. Where every enemy-held province beside a position has a limit - the highest of them counts - it is the most
  the position takes (7.3, step 2), and with a limited position in the line no position is given more than its cap
  (step 4). What the line then has no room for - the divisions that are no garrison, committed or held back, over the caps
  together - is **held back** (section 2) beside what the original's rule holds back, whichever is more: off the limited
  province most over its limit, the most worn first, none that fights or falls back. They stand on the second ring
  behind the line (7.5), and one held back in a limited province leaves it, strong place or outnumbered, where as many as
  the limit stand there without it. **Lifted** where a battle is fought in the province or beside it, and where an enemy
  no entry names holds a province beside it: the line has room again, and the reserve is called up by section 2's
  recall. A neutral beside it does not lift it - counting the front's neutrals put 39 divisions in Saarlouis, which
  borders Luxembourg.
- What is barred is worked out afresh every hour from the mod's file, so nothing of it is saved. A region or a province
  nobody has, a key misspelt and an entry of no province are reported in the log.

### 11.8 Prepared fronts (ours, an enhanced game's)

A mod has the AI line up along a border before a war, or keep fewer divisions on one, with
`common/openhoi_prepared_fronts.txt` `[mod]`, which the original never opens and a faithful game does not read
(`CPreparedFrontReader`, `CPreparedFronts`). The original's theatres ask for divisions by the divisions across the
border, so a small neighbour's border stands nearly empty until the war with it begins, and a neutral's with a large
army takes what a war elsewhere needs. An entry is a block of any name:

    yugoslavia = {
        facing = YUG                       # a region of map/region.txt, a land province's id or a country's tag, a line each
        from_allies = yes                  # optional: its faction members' borders count too, at war or at peace
        count_allies = yes                 # optional, with from_allies: allies' divisions fill its places there too
        trigger = { tag = GER }            # asked in the scope of the country that lines up; none always holds
        min_divisions = 40                 # one of the two figures at the least
        max_divisions = 60
    }

- **Before the hour's passes** each country the AI runs is given the provinces it faces: those the entry names, a
  country's tag standing for all it holds, that no friend holds and that border the country's own land. A province two
  entries name is the first one's. A country a person plays has none.
- **The figures are the whole entry's.** What the faced provinces come to in a theatre's need (`agents.md`, section 7.5)
  is held between them, a share of each for the part of the front an area faces, and the least is not cut by the few
  brigades a small neighbour has.
- **With a least**: the front is lined up though the theatre is at war elsewhere (`CAgentArea.IsTaken`); in the daily balance of the
  theatres one short of its need is given to as one facing a war candidate is, and gives only what it has over its need;
  and in the line each position on the border has its share before the rest, first from divisions no position wants, then from the
  fullest (7.3), the garrisons leaving it that many.
- **With a most**, the theatre is given no more than its need.
- **The least is let go while an enemy holds a province the country owns and has a core on, on its capital's continent**
  `[ours, fixed]`: filled before anything else, it held divisions on a quiet border while a landing went unanswered. Without a core
  it is no home: Greek troops in what Germany had annexed of Yugoslavia emptied its line against the Soviet Union for a month.
- **The country faced with a least is closed to land units while the two are at peace.** War cannot be declared on a
  country with a land unit of one's own standing in it (`war.md`, section 5), and with military access the AI marches through
  it to somewhere else at any time. So no move ends in it, a way does not enter it from outside, a unit on its way in is
  stood down, and one standing in it that is bound nowhere outside is sent to the nearest province out
  (`CPreparedFronts.LeadOut`); a step inside costs ten times as much, so that a way that begins there leaves soon. The
  countries kept out of go with the order (`CMoveUnitCommand`, `CSetUnitOrderCommand`), so that every machine and a
  replay work out the same way.
- **`from_allies = yes`**: the borders of the country's faction members that nobody plays and that are no enemy of it
  count as its own, and the first of its
  theatres with a border of its own against the entry takes them into its area - the leader of the faction alone, as the original lets
  only the leader's agents into its members' areas (`agents.md`, section 8.2). **Only on the continent of the
  country's capital** `[ours, fixed]`: with Japan and Manchukuo in the Axis, Germany's 80 divisions against the Soviet Union were
  shared over Manchuria's border too. **Those areas are the focus areas of the theatre that takes them, and of no other**
  (`CPreparedFronts.ShareFocus`): by the borders they share (`agents.md`, section 8.3) Hungary and Romania at war were the
  Balkan theatre's, which lines up nothing against the Soviet Union, and their part of the front stood empty. **What they
  call for is added to the theatre's need by itself**: asked by way of one another, as focus areas are (`agents.md`, section 7.5),
  the 37 divisions of Hungary and Romania were halved at every step to two, and the theatre gave its divisions away. How many of its divisions the original lets go from
  home onto allied soil still holds (section 2). The readiness for a war counts the country's own border alone.
- **With `from_allies` only the country's own divisions fill its places**, unless the entry says `count_allies = yes` `[mod]`. What
  a theatre needs and has is its own divisions in either case. But where its line is shared out (7.3), the original has a theatre at war count
  the divisions of the countries fighting beside it that stand on a position or are bound there: Hungary's and Romania's
  armies on their own borders would take the places of the divisions the entry asks for (`CPreparedFronts.OwnAlone`).
- **A member at peace opens its land for it** `[ours, fixed]` (`CHostLands`). A unit may stand in any faction member's land,
  fall back into it and be supplied there; but the original's agents line up only in that of a country on their side or
  fighting a war beside them (`CanOperateIn`). So for a least figure with `from_allies`, the members at peace that hold a
  province beside one faced are the country's hosts while the entry holds: its agents use their land as a fellow fighter's,
  their fronts against the entry alone, and their land and its own are one block in the AI's grouping (`supply.md`,
  section 3.1), or it would be land to be reached by sea. They are opened before the hour's passes and closed after them, so that
  nothing else finds them open, and nothing of it is saved. The host goes into no war by it, and a division
  standing in its land or bound for it is not lent (`agents.md`, section 10.5): lent to a country at peace it would sit the war out. When the entry's trigger ends, the
  divisions still there are strangers again and are brought home (the recall of stranded units).
- What is faced is worked out afresh every hour from the mod's file, so nothing of it is saved. What the file says
  wrongly is reported in the log.

## 12. The sea targets (`CEU3AI_AssignSeaTargetsToAgents`, `FINDINGS-moving.md` D.1)

Once a day, at the country's hour (its number % 24), for the played country too, with **no sighting asked**:

1. **The hostile**: the countries at war with it, then those it has a war nobody declared with, then those it prepares war
   on, each once (`reversing/findings/FINDINGS-liveread.md`, section 138: the USA's 17th and 29th Navies, near Germany's
   ports, handed to Berlin HQ through the Atlantic's undeclared war in July 1941). Other AI passes that list the enemy ask
   the enemies and the prepared wars alone.
2. Every agent's lists are emptied; an agent's theatre gives its ports.
3. **Their convoys**: for each agent whose theatre has ports, over every pair of a step of the convoy's way and a port within
   3000 by sea: the ports' naval base levels summed and the distances summed. Every agent with a level or more is given the
   convoy; the one with the least `max((its want so far + the convoy's transports) / 20 / levels, 1) x distances / ports`
   adds the convoy's transports to its want.
4. **Their fleets**, wherever they are: over each agent's ports within 2000 by sea of the fleet, the distances, the levels
   and their number, a level or more needed; the least `max((the ships handed it so far + the fleet's) / levels, 1) x
   distances / number` - a fifth **where the acting capital's area is among the theatre's areas**, which need not be the
   theatre the capital province is filed under, and may be more than one (section 138: Berlin HQ's fifth, Berlin being Ob.kdo.
   des Heeres' province) - is handed the fleet.
4a. **Their war industry** (built in `CSeaTargets`; `reversing/findings/FINDINGS-moving.md`, D.1, read again on
   the listing), after each listed country's fleets: each province of the area of that country's acting
   capital, in the area's order, that is held by its owner - whoever the owner is - **while we are that listed country's
   enemy** (at war, either of us the rebels, or a war nobody declared over the province; so a war target we are not at war
   with gives none), and that has **a whole working level of industry or produces a whole unit of crude oil a day**. Each
   agent sums, over the air bases of every area of its theatre (an area's provinces with a whole level of air base, the
   largest first, `CParadropPlanner`'s list) **within 800** of the province in a straight line, their **working** levels
   in whole levels and their distances, a whole level or more needed; the score is the distances over the levels, **halved
   where the province has a strategic resource** - all in single precision - and the agent with the least, strictly below
   10,000,000 and the first of equals, is handed the province. Its strategic bombers fly at what it is handed (17.4), and
   its strategic air base list measures to them (17.1).
5. **The raided waters**: the province of each finished battle that was a raid on a convoy, its defender a real country
   other than the rebels and on our side (ourselves, our overlord or its subjects, or fighting beside us and no enemy),
   ended within the month, goes to every agent with a port within 2000 by sea and an open way to it, once
   (`reversing/findings/FINDINGS-liveread.md`, section 115). A neutral whose convoys nobody raided has none, so it sends
   no patrol over another country's raided waters.
6. **Its own fleets** and its fellow fighters': each to the agent with the least mean distance from its ports - the same
   fifth - **over its ports within 2000 by sea, with a naval base level or more among them**, as the enemy's
   (and 2000 itself within reach for both; `confirmed` on the listing, `reversing/findings/FINDINGS-liveread.md`, section 78).
7. Each agent's **submarine want** is its want / 20.

The enemy fleets handed to an agent are what threatens its coast (section 6), and they and its own side's are what its
naval bomber want weighs (`agents.md`, section 9): a heavy cruiser 0.07, else a capital ship 0.15, else any ship but a
submarine 0.02 of theirs - **one of the three and never more**, so a heavy cruiser, a capital ship in the unit files, counts
0.07 alone - the same off for its side's but for a transport; so at peace the want is nought or below (section 78).

## 13. The pass's remainders (`FINDINGS-moving.md` F.8, F.9)

**Leaders**, for a country the AI runs, at hour (number + 8) % 24: each of its units with no leader, in order, is given the
first leader in service with a rank, commanding nothing and not given this pass, who may command it; a later one only
where he is fit for it by a quarter more. **Fit**: his greatest skill x 100, then for each effect of each of his traits x1.2
for surprise, defence, offence, encirclement and envelopment, x1.5 for combined arms where the unit has it, for
out-of-supply where it is short, for winter attrition where it stands in a weather picture below -5, x (half its brigades'
supply and fuel use) for supply consumption, x1.1 otherwise; half for a police or garrison division. The leader is put on
with both costs - his banked hours and the unit's organisation. **A leader in place is never changed.**

**Promotions**, for a country the AI runs, at hour (number + 16) % 24: its headquarters with no leader counted by level,
divisions left out; then from the corps up to the theatre, one each, the first free land leader in service is promoted
by (4 - his rank) - (the level - 1, or nought) ranks where that is one or more - a theatre or an army group to rank 4, an
army to 3, a corps to 2 - so that the leader pass can put him in command; fleets and air units are never promoted for.
Luxembourg's theatre, Force Publique, has Felix Bourbon-Parma raised from rank 2 to 4 on a new game's first day and given
him on the second, its organisation halved by his coming - the enemy power Paris and Strasbourg see falls with it
(`confirmed` on the running game, `reversing/findings/FINDINGS-liveread.md`, section 80; `CEU3AI_PromoteLeadersForCommands`).

**Stranded units**, for a country the AI runs, at its first pass and at hour (number + 16) % 24: each land unit standing,
not aboard, not fighting or retreating, in a province another country holds - not an enemy - in an area it may not widen
its fronts into, and not bound for its own land, an enemy's or such an area, is sent home: the nearest of its own
provinces it can reach, a quarter as far in its capital's area; else the nearest of a neighbouring area of its side that
borders no land held against it, 10000 nearer where it holds the province; else, a division, its area's nearest port;
else the capital. With nowhere, it is disbanded. **A trespasser holding a sealift target** - one standing where its
country may not go (`war.md`, section 16) - is sent only where the place found is held by a friend of its country's, as
the holder sees it with leave to pass counting, the country's own ground too, and its target is taken away as it is
sent - by no command in the original, here by the sealift's own (`CSealift.SetTarget`), which writes it at once; held by
anyone else, or with no place, it is left where it stands with its target, and not disbanded (built, read
on the listing; `reversing/findings/FINDINGS-moving.md`, F.8). **Every other unit is sent whatever else the AI has it
doing**: the recall asks nothing about a sealift target or an invasion, and its order replaces the way the sealift's
march to the embark port (section 15) or an invasion's gathering (section 16) gave - which gives its own again at its
next pass, and where the two ways leave by different provinces what was walked is lost each time. Kept
(`docs/enhanced.md`, *AI*). **An enhanced game's fix `recall_spares_shipped`** (`CStrandedRecall.IsMovedBySea`):
the recall passes over a unit that is no trespasser and that the AI is moving by sea - one holding a sealift target,
where the country's units can carry at least one whole unit of troops, which is when the sealift runs and so keeps or
releases every target each day (section 15); and one in the land force of an invasion not yet over. A trespasser is
recalled as the original's. **Ours**: which of its own provinces it can reach is one walk of the
steps a plain route may take (`CRouteFinder.Reachable`), the first in distance order that it reaches and may stand in
taken - the same province as a route search for each in turn, which for a unit with no way home searched all it could
reach once for every province of its own: 12.9 of the 1944 bookmark's first ten days' 31 seconds, 0.06 now, the state's
hash the same each midnight (2026-11-21).

## 14. The fleets (`CAIUnit_ManageNavalUnits`, `FINDINGS-moving.md` D.2, `FINDINGS-airnaval4.md`)

**The Allies' Baltic ban** (built in `CBalticBan`; `reversing/findings/FINDINGS-moving.md`, D.2, phases 7 to 9,
the patrol's order read on the listing). A country nobody plays, in the United Kingdom's real faction, keeps
out of a sea province of the region named exactly `baltic_sea_region` [file: `map/region.txt`] - the province's own list of
regions asked - **unless the province of the defines' `BALTIC_BLOCKER` [defines] is held by a great power of that faction
owning land**; a blocker held by nobody bars nothing. It is asked of a raid's route, whose barred steps are neither seen
nor candidates - nor are **10535 to 10538**, passed over by their numbers [exe] - of the patrol's waters, the raided ones
taken out first and the ports' seas, taken only where none is left, the same way; and of each enemy fleet the intercept
looks at. The ports' tonnage a raid weighs still counts every step. *Checked*: the six July 1941 recordings play back as
before - none of those 48 hours puts a British patrol or intercept in the Baltic.

For a country the AI runs, around its regrouping (`agents.md`, section 5.2): **every hour while it is at war or in a war
nobody declared, and at peace only on the agent's full pass or when its fleets are to be planned again** - and **phases 6
to 9 only on that forced pass**, at war as at peace (`FINDINGS-liveread.md`, section 25) - a foreign unit carrying troops seen
(`FINDINGS-agents.md`, A.5, row 19; `FINDINGS-reorganise.md`). **At war means at war with some country**: a war whose
other side has emptied - Ethiopia's capitulation leaves Italy alone in theirs, and the original never ends such a war -
makes nobody at war (`war.md`, section 1).

1. **A losing sea battle**: a fleet whose side holds under half of one goes home.
2. **Idle fleets home**: one not moving, with no order, away from its base, sails home - a troop carrier stays where it is
   while the plan has an embark.
3. *(the regrouping's port and repair, which leaves the fleets that are **ready**)*
4. **Orders that no longer make sense**, of each ready fleet: a join is left to run, the fleet and the one it joins
   handled; **any other order of a fleet holding a transport and carrying nothing** - a rebase under way among them, as
   the running game's French transport fleet lost its own at sea (`reversing/findings/FINDINGS-liveread.md`, section 65)
   - a raid or an escort at peace, a
   patrol at peace (a war nobody declared counting as war), and any other order of a fleet standing still at its base or an intercept standing still, are
   cancelled - the order taken away and the fleet sent to its base by a plain move, so it sails on with no order.
   **A raid at war is one of those "any other" orders** - only a patrol at war and an escort whose convoy is still there
   are kept before that test - so a submarine flotilla given a raid from its own base that found no way to its waters is
   cancelled at the next pass, still standing in port. The cancel is a command, so phase 7 of that same pass finds it
   still raiding and draws nothing for it; the pass after, it is free and drawn for again (`confirmed`, the Soviet 4th
   Navy at 782 on 17 July 1941, `reversing/findings/FINDINGS-liveread.md`, section 142). *Ours:* a reserve, a rebase, an
   invasion and a transport standing still at their base are still kept out of the test; whether the original's is
   reached by them was not looked at.
5. *(the regrouping's split and merge, whose joins - the fleet and the one it joins - are handled too)*. **On the
   handled list the fleet joined goes first and the joiner after it**, in phase 4 and in the merge alike, which the removal
   below follows: Britain's eight light cruisers split off the Home Fleet are then sent to the original's ports, 27th,
   26th, 24th, 22nd, 28th, 25th, 23rd and 21st in turn (`confirmed`, `reversing/findings/FINDINGS-liveread.md`, section 77).
6. **The handled fleets are taken off the ready list**, and nothing below touches them this pass - each in the order it
   went on the handled list, by the original's swap with the last entry, so the fleets left are not in their first order
   and the ports below are handed out in the new one: Japan's Imperial General Headquarters at the second hour of a new
   game then sends 14., 16. and 20. Kaigun to 5346, 19. to 5218 and 18. to 4986, as the original, where the first order
   sent the 18. to 5346 and the 20. to 5218 - which moved three home provinces' hold scores by the ships based there and
   the noon garrison drop with them (`confirmed`, `reversing/findings/FINDINGS-liveread.md`, section 72). **The survey**: the power of every fleet of a country at war with it within 1000 by sea of the theatre's ports, troop
   carriers listed first.
7. **Each ready fleet**, not retreating: **a wolfpack** - all submarines, not busy, at war, the naval
   stance not 0 - raids: over the enemy convoys handed to the agent, each step of a way but its ends, in its range, weighs
   the convoy's transports x |its place + 1 - the way's length / 2| - heaviest near the ends, nothing at the middle; one
   is drawn on the AI's generator by weight and the fleet given a **convoy raid** there for 504 hours. With no candidate,
   or fewer than half the steps seen **by whole division** (10 of 21 is not fewer), it **relocates**: to the port with the
   most raidable tonnage - 10 a transport whose step is strictly within its range of the port, **every step of the way
   but its ends counting, one already a candidate and one out of the fleet's reach as much as a new candidate**
   (`reversing/findings/FINDINGS-liveread.md`, section 132: the Soviet submarines of 17 July 1941, 10 at 906 and 986 and
   8 at 820 where until then 3 at each) - less 20 a ship over the port's
   level, the ships being those based there, those sent there earlier in the pass less those sent away (the tally the
   rebase below keeps, which this joins) and the fleet's own where the port is not its base; half again for its own base.
   **Where no port scores above nought or the best is its own base, it raids all the same** (`reversing/findings/
   FINDINGS-liveread.md`, section 114). Which of two equal ports wins is the original's hash map's order of addresses,
   which nothing here can repeat. **A fleet not
   busy is rebased** - **whatever it holds where its base lies outside the theatre** (the base province's theatre not the
   agent's), otherwise only with no submarine, where its base lies in another area than its commander's or is crowded past
   its level and two - to the theatre's port in its commander's area with the least distance from the commander + 10,
   +2000 a ship over the port's level, x0.75 for staying, in single precision, a fleet leaving taken off its old base's
   count (read on the listing, `reversing/findings/FINDINGS-liveread.md`, section 64: the USA's 2nd USN
   Submarine Fleet, based at Manila, which the Philippines own, sails for Honolulu at the eleventh hour). **A fleet rebased
   so goes no further**: its turn ends there, neither counted nor free, though its order is still none until the command
   runs - so the patrol and the intercept cannot take it in the same pass (`reversing/findings/FINDINGS-liveread.md`,
   section 128: the British 10th Navy rebased to 2021 at 09:00 on 17 July 1941, and the 11445 patrol going to the 16th
   Navy). **So does a submarine fleet sent raiding or to a better port to raid from** (section 137: the British 41st Navy,
   sent to raid at 10590 at the same hour, is no part of the intercept on the Italian 11th Navy, which the 31st Navy is
   given alone). **A fleet holding a transport goes no further**: neither counted
   nor free, it is sent on no patrol and no intercept (`reversing/findings/FINDINGS-liveread.md`, section 42). Any other's
   power, with no rebase or raid, adds to the own power; a fleet not busy - or on patrol or escort - is **free**.
8. **Patrol**, with the naval stance not 0 and at war or with raided waters: the raided waters, or else the sea of each of
   the theatre's ports; while any are left, a centre is drawn and the four nearest to it taken with it; the nearest free
   fleet with no order, no submarine and a screen is given a **patrol** over them for 168 hours. None left: the phase ends.
   Each sea taken, and each fleet sent, leaves its list by the original's swap with the last, so which of two equally near
   comes first after it is the original's (`FINDINGS-moving.md`, D.2) - at first the rest closed up in order.
   **Every order of the fleets' body goes as the AI's** - its rebases, raids, patrols and intercepts - which asks only for
   the unit, a province and a base and **no range**, as the original's `CSetOrderCommand` does (`reversing/findings/
   FINDINGS-liveread.md`, sections 122 and 128): at first a patrol whose centre lay beyond the fleet's reach from
   its base was refused, and the fleet left with no order was taken again by the next pass.
9. **Intercept**, for each surveyed enemy fleet at sea: passed over where the enemy's power is over 1.5 times the own (2
   at naval stance 1) unless it carries troops; the nearest free fleets, reachable, with power, not on patrol unless the
   enemy carries troops, with a screen against all submarines, are gathered until they hold twice its power; holding its
   power - two thirds of it for a troop carrier - the first is given an **intercept** at it and the rest **join** it.
   The intercept is given on the enemy fleet, which the order names as its `target` (`CMission.OrderTarget`) and
   nothing in its hour reads: the fleet it chases is the one its own search finds (`savegame.md`, section 9). Named
   since the save writer found all six of the original's saved intercepts naming theirs.

## 15. The sealift (`CAIUnit::AssignAreaTargetsAndSealift`, `FINDINGS-moving.md` F.1 to F.7)

At the agent's hour A6 - and at its next hour while its **reassign** flag is set, which a new agent's is, so a loaded game's
agents run it in its second entering pass (`reversing/findings/FINDINGS-liveread.md`, section 43) - **and which is set again
when a land unit is taken off one of the agent's fleets** (its held-back and garrison marks cleared with it), **when a land
unit of the agent comes ashore from the sea, and when one reaches its sealift target's area**, and not when a unit is made
for the agent (built; `reversing/findings/FINDINGS-moving.md`, F.7a) -
for a country the AI runs - **and only where its units can carry at least one whole unit of
troops**, else nothing at all:

**A land unit taken off a fleet** is told to the first agent up the fleet's chain, a unit agent or an invasion, before it
is off, with the province it comes ashore in - the one it steps into, or the fleet's. A unit agent first takes the
fleet's order away where it is the fleet's last passenger and the fleet has a base, the base its destination at once
(built; what the original asks there is the fleet's home base, which the record had read as a second list of
objectives). An invasion lets it be where that
province is in its embarkation port's area; otherwise, and for a unit agent always, the unit is **hung under a theatre's
headquarters** (built in `CLandedUnits`; `reversing/findings/FINDINGS-landed.md`), where the AI runs the
country's units, the province has an area and the top of the unit's chain is a theatre's headquarters - a unit standing
alone is left so. The theatre is:

1. on the country's own ground, the province's theatre where it is the country's;
2. on ground it may operate in, the theatre of the first of its agents whose focus areas take the province's area in;
3. on an enemy's, the theatre of the first land province beside it - an impassable edge passed over - that the country
   holds and whose theatre is its own; else as in 2, with the area of the last one beside it the country may operate in;
4. failing those - and at once in 2 and 3 where the first agent taking the area in has no theatre - the theatre of the
   country's port nearest the province by sea, over its areas in the network's order and each area's ports in theirs, the
   first of equals, a port with no way by sea counting as nought as the original's table has it, only a port whose
   theatre is the country's counting;
5. failing that, the acting capital's theatre, whoever's it is.

Where that theatre is the one the unit's chain is under already, or has no headquarters, nothing is done; otherwise the
unit is attached under its headquarters by an order, as a player would. It is the AI's decision made in the march, so a
replay records and plays it back as a step (`docs/replay.md`, section 3).

1. **The areas** are its theatre's, each with a **need** (`agents.md`, 7.5) relaxed where the country is at war and the area
   borders no land held against it - halved then in its capital's area - and a **have**: its divisions whose sealift
   target, else where they are bound, else where they stand, lies there. **For the human's delegated AI** the plan's
   objectives stamped with the theatre are counted by their areas, and while those outside the theatre's largest area
   outnumber the ones in it by more than its surplus (have less need), its need is lowered one at a time, not under one
   (built; `CAIUnit::AssignAreaTargetsAndSealift` on the listing). **An enhanced game's choice
   `sealift_line_need`** raises each area's need, before anything else, to what the line's positions in it want together
   where that is more, a position wanting nobody or shut out by a small front counting nothing (7.3, the fix's paragraph).
2. **Released**: a target in a real area out of the theatre, but a headquarters' in land the country may use; while an
   area has more than its need, the division bound there from farthest (outside the embark area first) - in an enhanced
   game with `sealift_line_need`, never one the line counted on its way (7.3, the fix's paragraph); a target that
   may no longer be shipped (below). The rest with a target are **listed for the sea**, their weight summed - each unit's
   the transport weight of the brigades that count towards it, in whole units cut on their own, so a worn-out brigade of no
   width weighs nothing and a headquarters at no organisation nought (*confirmed* on the running game: Italy's
   4a Armata waiting alone at the Metropolitana's embark entering July 1941 weighs nought, and no transport is sent for it;
   `FINDINGS-liveread.md`, section 50). The boarding and sailing use the brigades' whole weight. A division
   with no target standing or bound in the country's own area outside the theatre is **stranded**.
3. **May a unit be shipped to an area** (`CAIUnit_MayShipUnitToArea`): never within its own block of land - so a target
   is never inside one piece of the side's land, and is dropped once the unit is there; never to a portless area it
   cannot walk to - **the area it is bound for or stands in** being the one asked whether it is landlocked or portless,
   and the one asked about the one it must reach on foot; not one bound for or standing in enemy land, holding ground,
   falling back, or that the may-leave test does not let go strictly with a unit defending a battle held (7.6,
   `FINDINGS-moving.md` A.4e); not into an enemy's area a headquarters or a garrison; not armour or
   fast troops to a friendly area with no neighbour but the capital's, or from an area bordering an enemy; and then only
   where the sea between them is open - **a unit standing in no area, at sea aboard, has no port to sail from, so at war
   never** (the original's null area; seen on the running game: Britain's 1st 'London' Division, aboard for Lerwick and at
   sea at 09:00 on 7 September 1939, refused and its target released, so Lerwick is filled again;
   `reversing/findings/FINDINGS-liveread.md`, section 89) (`CCountry_IsSeaRouteOpen`: at peace always; at war shut into or out of the
   Mediterranean where Gibraltar and Suez are both held by enemies, into or out of the Black Sea where its blocker is).
   **An enhanced game's fix `sealift_liftable`** (`docs/enhanced.md`): not a unit standing in an area that
   weighs more than all the country's transports together carry (`CSealift.IsLiftable`: `CTransport.Weight` against
   `SumCapacity`), so its target is released in step 2 and the fill never gives it one. The original lists such a unit
   for the sea for good, and a theatre with troops of its own listed lends its transports only to one landing against an
   enemy (`agents.md`, 10.4): BlackICE's garrison detachment weighs 9020 against a transport ship's 120, and France's
   Mediterranean theatre, its Corsican fortress division listed every day, kept seven of France's ten transports from
   Indochina for good.
4. **The short areas**, the country's own in descending order of shortage - one with the head's shortage and more
   provinces than the head's area put in front - others' before them in ascending order: each
   wants its shortage, or the stranded where they outnumber it in an area bordering hostile land or the theatre's
   largest. Its **target**: a landing province for an enemy's area - near the objectives in it, a naval base and its
   holder's provinces beside it, fewer than six enemies, 1000 worse reached only over straits, 34 an enemy - or else the
   area's port nearest the objectives by sea. While its want is at least the next area's shortage - or any, for an enemy's
   - the best candidate goes: a division with no target, in a real area, that may be shipped, not airborne with air
   transports, **no enemy area beside its own touching the target area too**, from an area with more than its need, scored
   by that surplus, +10000 stranded, + its fitness for an enemy's area (`CAIUnit::RateUnitForInvasion`, read whole on the listing:
   its brigades' mean strength share, times their mean weight by type - marine 100, infantry 50, police,
   garrison, militia and headquarters 1, any other (22 less its transport weight) times (its amphibious attack and 1),
   the type's file's figures - times a quarter of its brigades, held to 100), + its garrison rating (or 101 less it) by which of
   the two areas border hostile land, + twice its rating for an area with no neighbour, +100 where its commander is bound
   there, **+50 for each other land unit under that commander anchored there**, x2 a garrison or x0.25 where it is
   anchored - bound, or standing - in the area of operations, where its own area borders an enemy; **all in single
   precision, the garrison rating in its own** (`CUnitRatings.GarrisonExact`, as the garrison pick's), so two divisions a
   ten-thousandth of a share apart score apart - the 2a Divisione Eritrea's 69.0068 over the 1a's 69.0045 for the
   Dodecanese, as the running game logged them (`reversing/findings/FINDINGS-liveread.md`, section 61). (The order of the areas, the enemy-area rule and the siblings were
   missing at first, `reversing/findings/FINDINGS-liveread.md`, section 59: in a new game's second hour Italy's
   targets were seven divisions for Somaliland, where the original's are 23 Marzo for Rodos and an Eritrean division for
   the Dodecanese, and Sardinia and Dalmatia's two divisions swapped.) It is given the target and marched where it can walk, else listed for the sea.
   **An enhanced game's choice `garrisons_by_sea`: a division the split has marked a garrison is no candidate**, unless
   stranded - it is its block's, and a unit keeps that mark going aboard and coming ashore while it holds the target
   it was shipped with, where the original clears it at both (section 7.2).
5. **Headquarters** whose land children stand mostly in another area are given that area's port, and not moved. **One standing in no area - aboard at sea - has no area of its own**, so any area its children stand in will do:
   Canada's 4th Corps, at sea in July 1941 with its target released by the keep-or-release (3), is given its port again in the
   same pass, and its divisions stay under it, as in the original (`reversing/findings/FINDINGS-liveread.md`, section 92).
6. **Embark and debark**: cleared where only one is set or nobody listed for debark is **bound for, or stands bound nowhere
   in,** embark's area (the original's tally asks the destination; section 43). With no
   debark, troops listed and transports: each listed unit votes for its target - 1, 4 from an area with no need, +10 for
   land not the country's; the best not tried is the **debark**, **a tie going to the first in the walk of the original's
   hash map** - eight buckets by its runtime's hash of the province, a target whose bucket is empty put at the end, any
   other into its bucket's run in ascending order, a target tried keeping its place (`CStdHashMap`;
   `reversing/findings/FINDINGS-liveread.md`, section 62) - and the **embark** the port nearest by sea to those
   bound for it in the area where most of them stand, with a way by sea to it - the area's provinces walked in their order,
   each with a naval base built, the first of equals kept (section 43). With both: those standing at embark are
   boarded, the others in its area marched there; transports - neither bound for embark nor there already, not busy (a
   fleet whose order is a busy one and which is under way or held by it; **one on a plain way, home from a change of base,
   is sent**: France's at sea for Bordeaux, sent to Alger on 2 January in both of the original's runs; section 84), fit,
   the nearest by ((1 - strength) + (1 - organisation)) x 2 + 1 times the distance by sea - are sent there until they can carry the
   troops, each by the AI's own move (section 10), so its destination is written at once and the naval body after it in
   the pass finds the fleet under way and does not split it (`reversing/findings/FINDINGS-liveread.md`, section 57: New
   Zealand's five transports sent to 7990 in a new game's second hour, kept whole).
   **Then, once**: the first of the agent's transports, in its list's order, idle at embark **puts off and merges**
   (built, read whole on the listing, `CAIUnit_UnloadAndMergeAtEmbark` and its caller, `CAIUnit::AssignAreaTargetsAndSealift`'s tail): every transport of the
   agent's lying at embark, in the province's order, has its land units bound elsewhere than debark put off, and two or
   more such transports are merged where they may be (`selection.md`, section 5.4). Where none is merged, that first
   transport asks the sailing for itself; no later one is tried in this pass, a fleet taking troops aboard asking it as
   they board. *Ours had asked the sailing of every idle transport at embark and put off and merged nothing.*
   **The sailing** (`CAIUnit_SailTransportOrWait`): a transport at embark carrying troops - or taking them aboard in the
   same pass, counted aboard - sails them to debark when everyone bound for debark in embark's area is aboard; with one
   still to come that the transports have room for, only where the fleet may stand in debark and the nearest such is more
   than 50 hours off; with none that fits, where it may stand in debark. **Where it sails** (read whole on the listing,
   `CAIUnit_SailTransportOrWait`): where it **may stand in debark**, under a transport order - unless debark's area
   touches hostile land, nobody still to come has units under it, and the agent's land units of every level bound for or
   standing in that area, or in another's area of its group it may operate in, are more than the area's provinces times
   the stack (`CPositionCap.Stack`, 5 at the base game's `BASE_STACKING_PENALTY`); then, given the nearest coastal
   province of an enemy's area beside debark (34 an enemy land unit on it over the distance by sea, `CInvasionNeighbours`),
   under an invasion of that province, which the agent takes among its invasion targets. Where it **may not**, nothing at
   the plan's naval stance 0; where the enemy's fleets near the theatre's ports (the naval body's survey, kept on the
   agent) are stronger than twice it, it adds those joining it already and then sends the nearest fit warship of the
   agent's - order none, a plain move, a convoy escort or a patrol; half strength and organisation; no transport or
   submarine; its distance by sea over its carriers' air groups and one and over its carriers, battlecruisers and
   battleships and one - to join it, one after another while they are still weaker, and does not sail in a pass it sent
   one; else under an invasion of debark. **It adds debark to the invasion targets only where debark is among them
   already**, a second entry, and otherwise nothing - the original's, kept (`docs/enhanced.md`). The time a unit still
   to come needs is its distance over its top speed - redeploying, that and the strategic redeployment's base speed by
   the share of the road where it stands, between a hundredth and whole. *Ours, at first: an invasion where
   debark was enemy-held, a transport otherwise, and no escorts, no re-aim and no road in the redeployment's speed.* *Ours
   still*: "an order that keeps it busy" for the original's order's own test of that, as the naval body reads it. *Ours*: the original asks it as each unit boards (`CAIUnit::OnUnitBoarded`, from
   `CNavy::AddCarried`, which also clears the unit's held-back and garrison marks) and its order runs in the boarding's
   hour; here it is asked as the AI posts the load, so the order goes out right behind it, the drain here running a command
   posted by another command only at the next.
   **On arrival** (`CAIUnit::OnUnitEnteredProvince`, from `CUnit::AdvanceMovement`): as a land unit with a sealift target steps into a
   province, its agent is told at once - where it now stands in its target's area, the areas are looked at again the next
   hour; where its way is done, not aboard, at the plan's embark port, it boards the first transport of the agent's lying
   there that can take it, and the sailing is asked. Britain's 1st 'London' Division reaches Newcastle at 06:00 on 7
   September 1939 and is aboard the 4th Navy in that hour, which sails at 07:00 - both as the original's
   (`reversing/findings/FINDINGS-liveread.md`, section 89). Ours had boarded only at the agent's next daily pass.

## 16. Invasions (`FINDINGS-moving.md` E, `FINDINGS-invasion.md`)

**When**: every hour, every invasion of every country has its hour and finished ones are dropped; on the 1st of each
month at hour 1 the failed areas are forgotten; at a country's hour, for a country the AI runs, the areas are ranked and
the invasions planned. **A prepared war holds the planning back** (`reversing/findings/FINDINGS-moving.md`, E.4, step 1; checked on the
listing, `CEU3AI::PlanAmphibiousInvasion`): while the country prepares any war, each neighbour it prepares
war on stops it - unless the country is a great power (a major, or more than 100 IC) and that neighbour is not, and then
only until a month after the war was first prepared. A war prepared on a country not beside it stops nothing. So
Hungary preparing war on Romania plans no invasion anywhere until it declares, and Germany preparing war on the Soviet
Union beside it none either; Germany preparing war on Poland plans again a month after it began to. **For the played
country**, on every even hour, each of its agents in turn - each headquarters it
has handed to the AI - ranks and plans with itself given (built, `reversing/findings/FINDINGS-invasion.md`; the
listing of `ProcessAI`'s played branch and the planner's agent tests): the candidates are the areas of its
plan's objectives, in their order and each once, that are not the country's own, are held by a friend or an enemy, are
not landlocked and hold none of the agent's front provinces; one touching the country's coast is not failed for it; only
units under that agent are taken, fleets as well as divisions; there is no cap; Germany's year rule on London's area is
not asked; a division that would take the troops past the lift counts at twice its distance by sea, where the AI's own
planning passes it over; and the agent keeps **two tallies**, cleared as its planning starts: the transports short -
`(weight - lift) / one transport ship's transport_capability + 1`, where an enemy's area's troops outweigh the lift - and
the divisions short, N less those picked where none was or fewer than N for an enemy's area. The divisions short go into
its plan's brigade demand (`agents.md`, section 9); the transports short are its force planner's, the land and ship half
not built (`agents.md`, section 13). The areas the standing invasions take are worked out once for the hour, before the
first agent, and only read: a second agent may plan an area the first has just taken up. **Ours**: the original asks this
of the played country alone, the game's one player; here of every country the AI does not run - every played one.

**The ranking** - only where the country's units can carry four infantry brigades: the coastal areas of the countries at
war with it (Germany, with its capital's area bordering land held against it, only Norway's, Sweden's, Finland's and
Denmark's; in two real factions never Finland's, nor the capital areas of Romania, Bulgaria and Yugoslavia). **Failed for
the month**: an area touching the country's own coast, one it may not invade (below), one no port of which reaches a port
of the country's or - its capital's area bordering no hostile land - its fellow fighters' under 5000 by sea (2000 with
it bordering) by an open sea, **a fellow fighter's port counting only where one of the country's own ports reaches it
under that range, or it is in Britain's capital area** (`FINDINGS-moving.md`, E, step 5) - built: before that
any fellow fighter's port served, and Italy, its ports and Germany's to reach from, scored 24 areas at 08:00 on 16 July
1941 where the original scores 5, Gibraltar's, Malta's, another of Britain's and two of Greece's, the same five now
(`reversing/findings/FINDINGS-liveread.md`, section 105). **Touching it** is its own side's coast beside it, and also - the candidate being its holder's capital
area - a neighbour held by a friend at war with that holder, not played, of its faction where both have one, not in its
capital's group of areas, its subject or (not Japan) nobody's subject and not Japan, Poland or Denmark: so Germany's
capital area, beside France's, is failed for Britain. Each such neighbour, and its own beside it but the capital's, is a
**staging area**, gathered before the failed list is looked at. **Score**: 100001 with a priority province; a small island (ports, under 5 provinces, no
neighbour) 10 a port level + 51, or -99 for Germany before 1944; an enemy's capital area its provinces + 1, at most 101,
halved for a subject's (the half kept); else 1; +900 for Germany's capital area with the Soviet Union owning land and past
300 of surrender or under 90 manpower and the country a great power or of more than 100 IC; for the United States against
Japan +200 unless that holds, and +600 more for an area of under 5 provinces with no neighbour; for Japan against the
United States +600 for such an area, against the Netherlands +200 and the Philippines +100 - plus, for Britain and the
United States, 120 for each of Gibraltar's and Suez's blocker provinces in it; plus, over its first 60 provinces, 8 a
whole naval base level, 40 for victory points, 30 for one yielding crude oil, metal, energy or rare materials now, 40 for a
strategic resource, 5 for one the country owns, **shared by the provinces walked in whole twenties only where those are
more than one** (an area of 21 to 39 provinces not at all, one of 60 or more by 3); plus a draw on the AI's generator below
a fifth of it rounded half to even (at least 5), the remainder signed; over its least port distance to the capital's area /
200 as a whole number; in single precision, rounded half to even at the end (`reversing/findings/FINDINGS-liveread.md`,
section 100); kept by descending score, an equal after its equals. The ten best. Then the **staging areas**: the areas of its priority provinces held by a country on its side or
fighting beside it and not its enemy added; each not failed, its sea route from the capital's area open (else failed), one
of its own only with 40 provinces of enemy-held land beside it (25 where one is a capital area), scored 500 - 10500 for a
priority area - and a draw on the AI's generator below a fifth of that, less 5 a province, doubled for its holder's capital
area, in single precision rounded half to even: France's area, 309 provinces, -1926 in the original and -1938 here at the
war's start (`reversing/findings/FINDINGS-liveread.md`, section 89). Last, from the tail while more than one is left, those
under a tenth of the head's score dropped.

**May invade** (`CEU3AI_MayInvadeArea`, `reversing/findings/FINDINGS-moving.md` E.3), the tests in order:

1. An area whose first province the country owns: yes.
2. A faction member that is not its leader: no without any transport capability; and no under 50 IC *where the AI runs
   the country's units* - the played country's agents, ranking for a theatre handed to the AI, are not asked the IC.
3. The area's holder no great power (not `major` and 100 IC of its provinces or less), in no faction, or Japan; or the
   country not in the faction keyed `allies`: yes.
4. **The Allies' brake.** Two areas are kept from it: the one the holder's acting capital stands in, and - for the
   country tagged ENG - the one province 812 (Oslo) is in while the country tagged GER holds it. Any other area: yes.
5. A braked area is opened two ways, the first that holds: **the country has the use of the type keyed `assault_ship`** -
   the type exists, the country has it unlocked (`active` not `no`, or a technology of its own names it in
   `activate_unit`) and its `usable_by` admits the country, the two tests the builders ask (`builders.md`, section 2); or
   **a neighbour of the holder's is at war with it** - one owning land, not in exile and not the country itself.
   Neither: no, and the area is failed for the month.

[exe: the faction key `allies`, the tags ENG, GER and JAP, province 812, the key `assault_ship`, the 50 and the 100 IC;
mod: the technology that activates `assault_ship` - Their Finest Hour's `advanced_invasion_craft` - and the type's
`usable_by`.] Built whole; before that the IC was asked of the
played country too, and neither Oslo nor the assault ship was there.

**Planning**, while the country has fewer than 2 invasions (Japan 8, the United States 4), prepares no war, and some
ranked area is not invaded: the **divisions** are those of two brigades or more, ashore, ready (organisation 0.8,
strength 0.75), not garrisons or airborne, in an area with a port that is the capital's or in land bordering no enemy,
and spare - more there than the area needs, the capital's need halved where it borders no hostile land and is not well
ported (`COwnerArea_IsWellPorted`: its naval bases' working levels over its provinces more than half a level a province) -
or marines; **the count and the need are kept for the area of the unit before alone**, made again by this unit's agent
whenever the area changes, and those taken from the area so far are counted off each time - so an area met again after
another is worked out again, by the agent its next division answers to (`reversing/findings/FINDINGS-liveread.md`,
section 100);
the **fleets** those carrying nothing; the **lift** their carrying. For each ranked area, best first, while the lift
holds four infantry brigades: dominions skip every area before 1942 and Germany London's before 1943; N = its **enemy
strength** (below), at least 1 - passed over where N brigades' weight is over twice the lift or
fewer divisions are free; the **landing** (below); the divisions nearest by sea - marines at half the distance, fast
troops at twice, no armour or garrisons, none bound there already, none past what is left of the lift - while fewer than
N, **tripled for the picking alone** at a great power's capital, and their supplies under what the landing's ports land
a day and 2; with fewer picked than N - **the untripled figure** - or with twice the lift's weight, nothing, and the area
is only passed over that hour, not failed. *Corrected on the listing* (`CEU3AI::PlanAmphibiousInvasion` reads the untripled figure, and
the planner writes no failed list): ours had asked the tripled figure and failed the area for the month on weight, so
it gave up an invasion of a great power's capital area the original goes on with. **A friend's area** - or, for Britain and its dominions up to 1941, one holding Paris, Brugge or
Amsterdam, whoever holds it - is **reinforced**: N is one and the enemy strength of each enemy area beside it, not held to 10,
less one for each of the country's land units not a headquarters already in its group of areas, each it lent the holder
there and each of its invasions' bound there, at most 5 for those three areas and 20 otherwise, their supplies what the
force's start from; it lands at its port nearest the country's true capital, the distance times 3000 over the working
naval base level, its capacity the area's ports'; armour and garrisons may go; nothing is tripled, nothing passed over
for weight, one division enough - **an enemy holding one of the three special areas changes none of this**, its landing,
capacity and troops being a friend's area's in every step (corrected: ours had taken an enemy-held special area
as an enemy's in all but N). Britain at the war's start sends the 1st Royal Marines alone from Pembroke to Newcastle for
Cherbourg, as the original does (`reversing/findings/FINDINGS-liveread.md`, section 89). Then transports until they carry them and escorts until their power is half their weight - each
fit, the nearest of each a round, an escort with a submarine a hundred times as far, a carrier a third, a capital ship a
half. With a transport and room for the smallest division, the **invasion** is made with them all.

**An area's enemy strength** (`CountEnemyUnitsInArea`, `CAreaEnemies`) is brigades, not units: the brigades of the units
there at war with the country (or rebels) that can fight - a headquarters' brigade cannot - in thirds, at least 1 where
there are any; less a quarter, rounded half to even, of the brigades of the country's friends fighting the area's holder,
there and in the areas beside it held by the holder's enemies; **twice the thirds instead, with nothing taken off, in an
area of under 4 provinces and one port**; a figure above nought at least 5 where the area is its holder's capital's and
the thirds reach 5, at least 1 otherwise; nought at the least, and 10 at the most unless the caller asks otherwise. The
Soviet Union on 17 July 1941: Bornholm 2, Tromsø's area 1 and Hammerfest's 1, each holding a German division beside
headquarters (`reversing/findings/FINDINGS-liveread.md`, section 100). The same figure is an enemy-held area's need
(`agents.md`, 7.5).

**The landing** (`CEU3AI::PickInvasionLandingProvince`): of the area's provinces, the least score among those with a naval
base, beside real sea not the Black Sea's or the Baltic's, held lightly enough (or near a priority province) where the
area has more than one province, its lead transport able to enter a sea beside it, and reached by an open sea from a
port of the capital's area: the mean distance to the area's priority provinces (a tenth where it is one), less 10 a unit
of its port's day, less half the worth of the enemy land beside it on the same sea, less 1 a neighbour, less 20 x (2 -
its defence), +10000 reached only over straits, + 34 x its defence, less 2 a victory point, less 20 for a capital, +1000
where another invasion lands; in Germany's capital area, for a great power with the Soviet Union weak, doubled in its
favour, and France's provinces a quarter more. **Its defence**: the enemy's brigades there by strength, a headquarters
brigade a third, raised a fifth for each coastal fort level.

**An invasion's hour**: **over** once its fleets or troops are gone, every division can walk to the objective, its fleets
cannot carry the smallest, the objective is in nobody's hands it may enter, or its troops landing are worn under a third;
**the embarkation port** while it has none or a stranger holds it: of the side's ports reaching the objective by an open
sea within 2000 (1000 with the capital's area bordering hostile land), the least (1.5 - its level / 10) x 10 on a front x
0.3 the country's own x 0.75 the capital's area, x 2 or 4 where its area borders hostile land, x the distance, x 3 where
the troops stand nowhere in that area - none, and it is over. Then three stages, in order, every hour
(`CInvasionTick`; read on the listing again when the stages as first built here were found to leave
every invasion across water waiting in port for good - `OpenHOI3.SaveCheck profile <install> 45 IRE from=1941.12.11`
had no division aboard a fleet in 45 days, and has since).

**Stage 1, the troops** (`MarchLandForceToPort`), each unit ashore: one that can walk to the objective is **let go**.
Its bound - where it is going, else where it stands - being **the embarkation port**, the port is its staging; being
its staging already, it is on its way. Any other marches (the AI's move, very safe) **to the port where a way by land
leads there**; and **where none does, to a port it can reach**: of its own area, else of a neighbouring area a friend
holds, the nearest to the embarkation port by sea with the straits between them open, the first of equals - that port
is its staging, and **where the fleets were to meet at the embarkation port they meet there instead**. With every unit
settled and the meeting place still the embarkation port, it becomes the staging of the last unit found on its way.

**Stage 2, the carrier aircraft** (`SendCarrierAirSupport`, built): only with the one fleet under its
`invasion` order, the objective held by an enemy with an enemy land unit in it, and **at least three hours to the
sunset over the fleet's province** (17.4's sunset, and an enhanced game's `ai_air_local_sunset` with it). Up to three
times the best air unit not yet chosen is taken: over the fleet's carriers in order and each one's air units in order,
one standing in the fleet's province, in no battle and going nowhere, its **mean organisation at least 0.5 and mean
strength 0.33** of their most, the largest of the two together, the first of equals. Each gets `ground_attack` on the
objective from now till that sunset, at the defensive stance. **Nothing asks what order it has, its range or the
weather.** *Exe-hardcoded*: 3 hours, 3 units, 0.5 and 0.33. *Mod-able*: which ships carry (`carrier_size`).

**Stage 3, the fleets** (`SailAndIssueInvasionOrder`). *Each fleet's order first*: **an empty fleet under any order has
it taken away, its way kept, and sails an hour later**, the order's taking writing the meeting place as where the AI
sends it so that the sailing passes it over that hour (`reversing/findings/FINDINGS-liveread.md`, section 139: the
Soviet Cernoje Flote, on a patrol, taken for an invasion at 04:00 on 18 July 1941, sails for 1218 at 06:00) - which is
also what brings back a fleet that has put its troops off, a transport's or an invasion's order still on it; a fleet
carrying, not sent anywhere this hour, under no order a halt would cancel (any but a support attack and carrier
protection) and away from the meeting place is given a `transport` there where a land unit aboard is as free. *Then each
empty fleet* in no battle it defends and not falling back: at the meeting place, arrived; bound there, left alone; else
sent there by **the AI's own move, which asks no range**. Two or more arrived that may be merged are merged, and the
hour ends. *Then only with one fleet, at the meeting place, not sent anywhere this hour and under no order a halt would
cancel*: every unit of the force standing there, outside the objective's area, that the fleet can carry is **loaded**;
while others are still walking there and **the smallest of them would still fit**, it waits (weights and capacity in
whole units, cut). Otherwise, **the same hour**: away from the embarkation port, a `transport` there, which becomes the
meeting place - the troops are put off in that port by the transport and loaded again the hour after the fleet's order
is taken away; at the port, the **invasion** on the landing picked again where an enemy holds the objective - none
left, and the area fails for the month - and a `transport` to an objective no enemy holds. **Nothing asks whether
anything is aboard.**

**Given up** when its area is neither ranked nor beside a ranked one - for the played country, when none of its agents
has a plan objective in that area (`CEU3AI_PruneInvasions`, read on the listing) - its fleets sent home, troops
aboard a fleet in port put off.

## 17. The air (`CAIUnit_ManageAirUnits`, `FINDINGS-reorganise.md`, `FINDINGS-airnaval4.md`, `FINDINGS-airstance.md`)

Every hour, for every agent with air units, in four phases; the third is the regrouping (`agents.md`, section 5.3).
**Full** is the agent's full pass (`agents.md`, section 3). Every figure here is **exe-hardcoded**; a mod reaches the
unit files' types by key (`interceptor`, `cas`, `cag`, `tactical_bomber`, `naval_bomber`, `strategic_bomber`,
`transport_plane`), every wing's `range`, `sea_attack` and `strategic_attack`, the air base buildings, the weather's air
defines (`AIR*` in `defines.lua`, which make the weather penalty) and the map's latitude.

### 17.1 The air base lists (`CAIUnit::BuildAirTargetProvinceLists`)

On every full pass, and on the first pass after a replan, four lists are made of the **candidate bases** - the provinces
that hold a built air base: the country's own in the agent's theatre, and its overlord's and its puppets' wherever they lie
(`FINDINGS-liveread.md`, section 27) - each
base scored by a **mean distance**, lowest first, a base of equal score after those already there:

| list | for | the mean distance to |
| --- | --- | --- |
| default | anything else | the area of operations with the frontier at war, else the enemy's bases - the bases of each country at war with it in the area of that country's acting capital; with any invasion targets, 0.75 of the mean to them and 0.25 of that |
| strategic | a strategic bomber, or a first wing with strategic attack over 50 | the enemy's war industry handed to the agent (section 12, step 4a) |
| naval | a naval bomber | where the enemy's fleets handed to the agent stood at the last count of the aircraft wanted |
| transport | a transport plane | the invasion targets, and only while the agent has airborne divisions - never here |

The mean is over map distances (four to a pixel), **doubled where the base is itself one of them**; with nothing to
measure, the mean distance to the plan's objectives; with no objectives, 10000. Single precision. The **invasion
targets** are the provinces of every fleet of the country under an invasion order, made as the subordinates are sorted.

### 17.2 Triage (phase 1)

Each group, not retreating:

1. **Joining** a partner that still exists: it and the partner are **taken** (passed over by phases 3 and 4); one whose
   partner is gone has its order dropped and goes on.
2. **In no war**, declared or undeclared, **or with no base**: a **candidate**, whatever its state - the steps below are a
   country at war's (*measured* in a new game's first days, `reversing/findings/FINDINGS-liveread.md`, section 56: Japan's
   bombers, landed at half their organisation, merge at its next full pass; Italy's Aeronautica AOI, tired in the war on
   Ethiopia, rests and merges with nobody).
3. **At war, its airfield marched on** - an enemy land unit beside it whose way ends in it (section 94 of the same): phase 2 is forced; a
   busy group not rebasing has its order dropped; it is a **candidate** whatever its state.
4. **Unfit** - a wing under 0.5 of its strength or of its organisation at air stance 2, else 0.7: under any order it is
   called off - a carrier's group of only CAG put on **carrier protection**, any other's order dropped. **Wanting rest** - a
   wing under 0.75 of either at air stance 2, else 0.85: with no order, at its base, it rests. Both bars halved for a
   carrier's or an interceptor group (`FINDINGS-liveread.md`, section 27).
5. On the move, under an order or fighting: passed over. Otherwise a **candidate**.

### 17.3 Rebasing (phase 2)

On a full pass, or forced: each candidate not taken and holding no CAG takes its role's list (17.1) and starts at its
own base with a score of 1,000,000; for each listed base no enemy marches on, the score is the listed one -
**averaged with the distance from the headquarters to the base** when the group's parent is anything but a theatre -
and, but for a transport plane, **times the crowding** where it is over 1: (the wings sent there this pass + the wings of
every air unit based there, nested under a headquarters or not, **but a carrier's air group**, which is on its carrier's
list and not the airfield's - Britain's at Scapa Flow had crowded it for its first new-game pass, sending its bombers to
1521 where the running game sends them to 1127, `reversing/findings/FINDINGS-liveread.md`, section 66 - + the group's own
unless it is based there) / the base's working level. A base scoring lower
than the best so far is the best. A best that is not its base: **rebase** there, the count of wings sent there and taken
from its old base kept for the rest of the pass, and the group taken.

### 17.4 Missions (phase 4)

Nothing while a regrouping is pending after phase 3, at peace on a pass not full, or at air stance 0 (the AI keeps every
agent at 2, `agents.md`, section 7.2). Each candidate not taken, out of battle, **at its own base** and not busy goes to one
pool, by the wings it holds, the first wing's figures standing for the group's:

1. any tactical bomber, CAS or CAG: with a **naval budget** left - four for each province threatened from the sea
   (section 6) - and sea attack above nought, **naval strike** (one off the budget); else **close support** where the area
   of operations has a province, at peace, below a strategic attack of 1, or with any CAG; else **strategic**;
2. any strategic bomber, or strategic attack over 50: **strategic**;
3. any naval bomber: **naval strike**;
4. any interceptor: **intercept**;
5. else none - a group of multi-role wings alone flies nothing. **An enhanced game's fix `multi_role_intercepts`**
   (by the user's word: "lets fix that mission bug") sends such a group where the interceptors go, step 4's
   intercept; a group of types the original names none of still flies nothing.

Every order is given at the **defensive** stance (`stance=1` in the save's), flying day and night. A province is **in
reach** when the group's range is at least its distance from the group's base; **the weather** over it is the air's
weather penalty (`aircombat.md`); **seen** is an intelligence of 2 or more (`intelligence.md`). **Till sunset**: the hour
the game's clock stands at, set against 12 + q, q = (latitude x the month's figure / 1000 + 12000) / 2000 in whole hours
over the group's base, the month's figure being the night's table (`landcombat.md`, section 4; south of the equator six
months on) - at least three hours left, and the order ends then.
**An enhanced game** with the fix `ai_air_local_sunset` sets the sunset against the base province's own
hour - the game's, moved on by how far east the base lies, as night is told for a battle (`landcombat.md`, section 4) -
where the original's daylight missions keep one set of hours from Lisbon to Vladivostok (`docs/enhanced.md`).

- **Close support** (`ground_attack`), till sunset: the first of the **invasion targets** where an enemy land unit stands,
  in weather to 0.400 and in reach; else the first **battle on the front** - a province of the agent's front (section 4)
  it sees, with a land unit in a battle - in weather to 0.330, over which at most one of the agent's groups
  already flies close support, in reach; **a battle so chosen is not chosen again this pass**.
- **Intercept** (`air_intercept`), at war, for 120 hours: every province in reach, in order, that the country may enter,
  sees and that is not an enemy's air base; the first is the order's province. No weather test.
- At air stance 2 only:
  - **Logistical strike**, for 24 hours, while the plan's power ratio - its own power x 1000 / the enemy's, 1000 with the
    enemy's below nought and -1 at nought - is **below 750**: every one in reach and in weather to 0.330, in order, of the
    provinces one step behind the front - land beside an enemy-held front province, held by an enemy, with infrastructure
    of 0.2 or more, touching none of its holder's enemies by land - the first the order's province (read on the listing;
    until then the first alone was the mission's).
  - **Strategic bombing**, for 24 hours, by the same pool after the logistical strike (built;
    `reversing/findings/FINDINGS-airnaval4.md`, the strategic arm, read again on the listing): the enemy's war industry
    handed to the agent (section 12, step 4a), each province **held by an enemy** of ours (or the rebels, or a war nobody
    declared over it), in the order handed - and **while the country has a whole bomb in stock, only where the province's
    holder has a core**; every one of them in weather to 0.330 and in reach is the mission's, in order, the first its
    province. With a whole bomb in stock the order is **`nuke_mission`** for every group, else `strategic_bombing` - asked
    group by group, but the stock moves only as an order starts, so **one bomb turns the whole pool onto nuke missions**,
    and only the first to start carries it (`nukes.md`, section 3). **The logistical strike marks nobody as taken**, so a
    group given one in the pass is given this too where it has a target, and this one, posted later, is the one that
    stands. No test of what the country sees, and none of daylight.
    **Set beside the running game** (2026-11-21, *measured*): the original from the 1944.6.20 bookmark's first screen
    as Ireland, which anybody's new game gives, the clock run and saved every hour for a day - that day one game's - gives its first strategic orders at 06:00 - the 8th and 15th
    Air Force, at 2687 and 2884, and the 12th - then the 48th Air wing by 08:00 and Britain's 3rd and 6th Group, 5th
    Group and two Air Commands by 18:00, nine standing then, each over a list of Germany's provinces held by their owner;
    after five days of the same game three stand, given on the 24th. Ours from the same
    save gives the 8th and 15th Air Force theirs at 05:00 - an hour early, as Italy's intercepts are (section 21) - the
    48th Air wing at 10:00 and 3rd and 6th Group at 15:00 and 20:00, and 8th Group, which the original's does not. **Ours
    then gives none of them another in the five days**, the groups never coming back to the pool, where the original's
    three stand on the 25th: how soon a group is a candidate again after a raid - its organisation, its rest at its base,
    its rebase (8th Group stands at 1964 here and 1857 there) - is what to look at next, on an hourly series of more days.
    **Looked at on 2026-11-21** with the original's hourly saves of the first day: the groups rest because they come back
    shattered - the 8th Air Force at nought organisation and a quarter of its strength after its first raid, where the
    original's is at 27 and 83 - and **neither the bombing nor the air battle is what differs**. Over 2687 the bombing's
    losses are the original's to the thousandth (47.64, 47.45, 47.34, 46.19 against 47.64, 47.30, 46.09, 45.99), and the
    original's own air battle over 2023 played on from its 15:00 save costs ours 5, 7 and 5 organisation an hour to the
    original's 3, 6 and 6. What differs is **whom the bombers meet on the way**: at 09:00 only 5 of Germany's 18 air units
    stand where the original's do, so ours flies into more fighters - and in a new game made at the bookmark, the 6th Air
    wing on its intercept at 2687 engages the 8th Air Force where the original's, there on the same order, does not. So
    the second raid waits on the German fighters' places and on when an intercept engages; and a game loaded in the middle
    of a day holds its groups to the other stance's bar (0.7) until the AI's next pass sets stance 2.
  - **Naval strike**, till sunset: over the seas of the enemy fleets handed to the agent at sea - and the sea each sails
    into next - in weather to 0.330, **every one in reach, in that order and repeats and all, is the mission's**, the first
    its province; with none, a **port strike** over the harbours of those in port the same way (`reversing/findings/
    FINDINGS-liveread.md`, section 129: the Italian 1st Air wing of 18 July 1941 strikes 10571 and moves on to 11456,
    where until then its mission held 10571 alone and it turned for home).

## 18. Kept as the original does them

- **Only one of line, garrisons and reserve moves anything in a pass.**
- **The attack takes the cheapest unit first**, and a garrison's +100 puts it last.
- **A called-off attack halts where it is**; nothing sends it back.
- **The terrain figure's neighbour term re-reads the province's own terrain.**
- **A garrison is rated higher the weaker it is.**
- **A unit nobody has attacked counts no toughness in the odds**, its defence products being nought until it fights;
  **and one whose battle is over counts its last hour's**, which nothing clears.
- **Nothing holds the odds' terms above nought** (11.4): toughness past a hundred reads as no danger, and a fort that takes an
  attack below nought reads as good odds - mended in an enhanced game by the fix `ai_odds_as_battle`.
- **A province of 500 or more is attacked as at stance 4.**
- **The air's sunset ignores longitude** (17.4): the hour of the game's clock is set against a sunset worked from latitude
  alone, so the AI's daylight missions keep the same hours from Lisbon to Vladivostok.
- **A group of multi-role wings alone joins no pool** (17.4) and flies nothing - mended in an enhanced game by the fix
  `multi_role_intercepts`.
- **The recall sends home a unit the sealift is marching to its port, or an invasion to its own** (13), each replacing
  the other's way a day or an hour apart, so that a unit more than a day's march from the next province either way
  never leaves - mended in an enhanced game by the fix `recall_spares_shipped`.
- **The transport list is made only when the agent has airborne divisions and read only when it has none** (17.1, 17.3),
  so a transport plane is never rebased.
- **A group rebased in a pass is no partner for a merge in it** (17.3; `agents.md`, 5.3).
- **The Allies' brake names the base game's own** (16, *May invade*): the faction keyed `allies`, the tags ENG, GER and
  JAP, province 812 and the unit type keyed `assault_ship`, whatever a mod's map and units are (`enhanced.md`, *AI*).
- **An area cut off by land is shipped its own need, not what its positions want** (7.3, 15): the line shares the
  theatre's line divisions over all its positions and fills them only by land, the sealift fills an area only up to its
  division need (`agents.md`, 7.5), and nothing sets the one against the other. Germany's East Prussia, behind the Polish
  corridor, stays short: the area of Cranz needing 10 and having 10 with its fronts short more than 20, in a BlackICE game
  here and in the user's test game in the original (`enhanced.md`, *AI*) - mended in an enhanced game by the
  choice `sealift_line_need` (7.3).

## 19. Ours

- **A game with no `assault_ship` type has no assault ship to open the Allies' brake** (16, *May invade*). The original
  keeps the type it met under that key and looks at what it kept; what it looks at where no file defined the key is
  not established (`reversing/findings/FINDINGS-moving.md`, E.3), and BlackICE is such a game. **And the original's
  third exit - yes at once in a game started from an isolated scenario - is not built**, there being no such start
  here (`compatibility.md`, entries 1 and 17).

- **The split's blocks go in the order their region groups were made** (7.2, step 5): the original keeps them in a map
  ordered by the groups' addresses, which the heap decides - on one run 132 of 216 neighbouring groups of its list lie in
  rising order - and two of its runs of one save differ on Trondheim HQ's blocks of 17 July 1941, one sending the
  3. Infanterie-Division to Oslo and one not (`reversing/findings/FINDINGS-liveread.md`, section 130). The order of making
  agrees with the running game's addresses on that pair; nothing here can repeat them in general (`enhanced.md`).
- ~~**The ways** (section 10): the safe and very safe finders weigh a fleet or an air unit otherwise, which is not built:
  neither holds them back.~~ Built (`movement.md`, section 3).
- **The target areas' two steps** (section 4) are taken through the areas' neighbours, enemy-held after the first; the
  original's area path finder and its two cost functions are not read.
- **The transport reservation** (section 2) is asked of a unit with a sealift target only; no
  paradrop is built.
- **Committing** (section 2) leaves out the reading's "cannot reach the area" test, which was not read.
- **The regions marked to be held** (section 3, +100 each) are none: the region's mark was not read.
- **The threatened provinces** (section 6): the warning the original gives as a landing's way is set is taken in the hour.
- **The axis** (11.6): the original also asks a test of each pair that was not read; here the nearest pair is
  taken, and with no way between them the path is empty.
- **The fleets** (section 14): a patrol's centre is drawn on a C runtime `rand()` of its own, made afresh for each
  patrol phase and seeded 1 as a new thread's is - at first on the AI's generator, which took a draw the
  original never takes there and moved every later AI draw of that country, the invasion ranking's among them (seen
  with the original's draws played back, `docs/replay.md`, section 9). The original draws on the C
  runtime's `rand` of whichever worker thread ran the country, which nothing here could repeat - a fresh worker's stream
  starting at 41, 18467, 6334, the main thread's carrying on from every draw since the process began (*measured* on the
  running game, entering July 1941: Germany, Britain, the Soviet Union and the United States drew on the main
  thread, Britain's Middle East Command 1229 for 10582 and Moskva HQ 20857 for 10508, behind the closed Baltic strait, so
  the Baltic Fleet stands; `FINDINGS-liveread.md`, section 53). A playback of a run recorded with the patrols' draws hands
  them over (`docs/replay.md`, section 9). An agent with no fleet stops before phase 1, as the original's does, so it
  makes no patrol draw (`FINDINGS-liveread.md`, section 112); a fleet leaving a losing
  sea battle is sent home, the reading saying only that it disengages; an empty transport's order is always cancelled,
  the flag that spares one not being read.
- **The sealift** (section 15): ~~the original's steps after boarding - unloading, merging and sailing a transport - are named
  by their calls only~~ - the putting off and merging and the sailing built (section 15); so here a fleet at embark carrying troops, or taking them aboard in the same pass, with nobody
  left waiting there unboarded, is given the transport mission to debark - boarded and sent in one pass, as the running
  game's Ceylon Command was on 3 January at 09:00, where ours waited a pass for the troops to be aboard and sailed a day
  late (`reversing/findings/FINDINGS-liveread.md`, section 63) - the mission held to no range, as the AI's orders are
  not (section 84, where the original's step is read in part: it sails at once with everyone bound for debark aboard,
  and waits while another could still fit and is near); ~~a division's fitness for an enemy's area is its strength share, the original weighing it by its
  type as well~~ - the original's now (section 15, step 4); the embark port's way to debark is any distance by sea; a tie in the embark area, which the
  original breaks by a hash map's order of areas by their address, goes to the first found; and a unit trespassing in another country's land - a
  flag nothing here holds - is not looked for.
- **Invasions** (section 16): ~~a country preparing any war plans none, where the original lets a great power invade a
  lesser one it prepares war on a month after the plan~~ - the original's now (section 16, *When*); an invasion is over where the objective is held by someone the
  country is neither at war with nor fighting beside, the original asking whether it may enter it; the empty fleets
  merge by the join command; and the ranges and the port radius are in the map's own units throughout.
- ~~**The raided waters** (section 12, step 5) are the sea provinces on the side's convoys' ways whose last raid was within
  a month: the list of finished battles here keeps a week and not whose convoy a raid was on.~~ Built as the original's
  from the list of finished battles, which keeps each raid's defender (section 12, step 5).
- **The hold list** (section 5) holds a province once.
- ~~**The second ring's draw** (7.3) is the game's own generator seeded with the unit's number; the original seeds an
  MT19937 the same way, its seeding not read.~~ Read: the game's own seeding and twist, seeded with the unit's
  serial (`reversing/findings/FINDINGS-liveread.md`, section 91).
- ~~**A support attack ends** once the province is no longer held against the unit, nobody stands there to fight, or its
  way is gone: what ends the original's order was not read.~~ Read and built as the original's
  (`landorders.md`, section 7).
- **The odds** (11.4): the technologies' free stacking (`unit_cooperation`) is taken off (section 11.4), and
  encirclement is weighed (`landcombat.md`, section 4). The country's difficulty is weighed (`frontend.md`, section 4.3).
- **The air** (section 17): a "busy" group, which the original asks of its order, is one under any order; a group the original
  gives the order "none" at its base has its order dropped; the places enemy fleets were seen are made again at each
  count of the aircraft wanted, where the original pushes onto them with nothing found clearing them; every enemy's bases
  count, a flag the original asks of each not being read; a battle on the front is a land unit there
  in a battle, the original also asking that a figure of the unit's battle be nought, which was not read; a country's air bases are the
  provinces it holds with one built; and the wings based at a base are counted over every country's air units.
- **A move with no way** (section 10): the AI posts nothing for a unit that has no way to where it is sent, and the move
  counts as none - so a step that only tried an impossible move does not stand in for one that moves. The original's
  `MoveUnit` posts its command whatever; the reach tests the reading has (7.3, steps 6 and 7) are asked as well.
- ~~**The march check** (section 9) passes over a unit the same pass has just sent somewhere else.~~ Gone: the
  original looks at it, by its new destination and its old way, and a cut it posts runs after the new order and stands;
  the unit is sent on normally after (section 9; `FINDINGS-liveread.md`, section 148).
- **The areas a plan keeps** - its theatre's areas and fronts, an agent's focus areas, the areas its attack failed in or
  ranked - are made again whenever the supply network is (`supply.md`; at any change of hands, and daily), and each kept
  area is carried over to the new area holding its first province under the same holder, or dropped. How the original's
  areas outlive a change of hands was not read; kept as they were, they went stale and a block's positions with them.
- ~~**Where a unit is bound** (section 10): the original's reader answers nowhere for a unit under a support attack; ours
  answers its way's end, the exception not yet set against the comparisons.~~ Built as the original's two
  readers; which one each of the original's other callers uses was not looked up, and those ask the pending one here.
- **The pull** (7.3, step 7): two of its tests were not read - a destination the original takes from another helper,
  and a test of a division bound for its own depot - and are left out.

## 20. Not built

- ~~Paradrops (`CAIUnit_PlanParadrops`)~~: built (section 9.1).
- ~~The Allies' Baltic ban on patrols and intercepts (`CAIUnit_IsBalticBarredToAllies`), and the four provinces the raid
  passes over.~~ Built (section 14, *The Allies' Baltic ban*).
- Of invasions: ~~the reinforcement of a friend's area by sea (the ranking's second list and the planner's friendly branch)~~ - built (section 9, `CInvasionPlanner`);
  ~~the tallies of transports and brigades short~~ - built with the played country's invasions (section 16),
  the brigades in the aircraft wants' demand; the transports wait for the played country's force planner, whose want of
  transport ships they go into (`agents.md`, section 13) - nought for every AI country in the original too (both adds test
  for an agent, `reversing/findings/FINDINGS-forceneeds.md`, section 7); ~~the carrier aircraft sent over the
  beach~~ - built (section 16, stage 2), on `CDaylight.HoursToAiSunset`, so an enhanced game's fix
  `ai_air_local_sunset` holds for it too; ~~a landed division put under a theatre's headquarters~~ - built
  (section 15); ~~the played country's invasions over its own units~~ - built (section 16); and, of stage 3, **the landing beside an objective no enemy holds any more** - where
  its area has under four provinces and more than ten friendly land units a province the original gives the `invasion`
  on the nearest neighbour province it may invade (`PickNearestInvadableNeighbourProvince`), and here the fleet is given
  the `transport` to the objective as in every other such case.
- ~~The enemy's war industry handed to the agents whose air bases are nearest (section 12): so no strategic bombing or nuke
  mission (17.4; `nukes.md`, *Ours*), and the strategic list (17.1) measures against the objectives.~~ Built
  (section 12, step 4a; 17.1; 17.4).
- The scenario game's rules (nine tenths of the garrisons to the line): there is one start.
- ~~A strategic redeployment's cost in supplies (`STRAT_REDEP_SUPPLY_MOD`)~~: built, twice the
  supplies and no fuel (`upkeep.md`, section 1). Its cost in organisation, `STRAT_REDEP_ORG_LOSS`, is built
  too (`organisation.md`, section 3).
- ~~The human's delegated AI: the objectives' areas (11.1), the agentless divisions of the played country (7.4).~~ Built:
  the agentless divisions among the garrisons' candidates (7.4), the attack leaving them alone (11.2), the
  sealift's objectives per area (15, step 1) and the need's objective areas (`agents.md`, 7.5, step 3). The attack's
  targets (11.1) have no such branch, which the listing shows; its own force planner, which the transports short go
  into, is built too (`agents.md`, 9.1).
- ~~**A province lost**~~: built (section 7.7).

## 21. Checked against the saves

`OpenHOI3.SaveCheck agents` (`agents.md`, section 14) also sets each division of a country nobody plays, found by its
number in both saves, beside the later save: where it stands, whether it has left its first place or is on its way as the
save's has, and - for one the save has moving - whether it is bound for the same province. A save keeps a moving unit's
way, so "on its way" is read off it: the original had **542 of 908 divisions moving by 4 January**, many not yet out of
their first province.

On 2026-10-19, Germany's first screen of 1936 to the German week's save of 4 January 12:00 - what the original's AI did
in one game (`docs/savecheck.md`, *The games the checks were run on*): **moved or not 708 of 908** (about 366 with nothing moving),
**bound where the save's is 208 of 542**, standing where the save has them 725. What differs is which position a
division is sent to - the line's shares hang on the scores, the hold list and the balancing, each with its own gaps
(`agents.md`, section 14). Italy against Ethiopia: 35 of 49 divisions move or stay as the original's, 14 of 31 bound for
the same province; the attack takes Ethiopian provinces, eight lost by July. ~~Where the original's Italy has taken none
of the 21 by 20 April~~ - that save is the outlier, by an account of the original: in the Ireland game's save of 2 February
1936 the original's Italy holds 8 of them.

With the whole piece built, the same run: **the axis 106 of 106** (Italy's way to Addis Abeba among them), **embark and
debark 93 of 106** - nine of the save's twelve sealifts have one here, five with its embark - moved or not 710, bound 212.
**To 20 April** (`_04_20_03`, 2619 hours, 132 s): moved or not 651 of 879, bound 101 of 572, standing where the save has
them 258 - what differs grows over months, every choice resting on positions already different; the plans' stances 103 of
106, areas 91, the axis 105, fleets 221 to the save's 205.

~~**The fleets move too much**: 242 against the save's 222 on 4 January (211 before the naval body). Italy, at war, keeps
28 to the save's 18 - a fleet on patrol is never merged, and 21 without the patrols - and Britain at peace 41 to 36;
which of the naval body's steps keeps fleets from merging that the original merges is not found.~~ Found:
the ports spread a fleet just ordered to join, or the one it joins, and the rebase took the place of the join - see *A
war that never ended* below.

**The air** (section 17): the check also sets each air unit of a country nobody plays, found by its number, beside the
save - where it stands, its mission and, where both have the same, the mission's province, stance, end and provinces in
order. To 4 January: **air units where the save has them 51 of 57** - before the rebasing nearly all stood on their
first fields, where the original had moved Italy's to 3630, 3692 and 10004 - and **the mission 57 of 57**: ~~the save's one
AI air order, an Italian intercept given at 05:00 on 1 January, is ours province for province, all 36, at stance 1 and
ending at 05:00 on the 6th~~ - a coincidence of the AI running twice in the first hour, which merged two of Italy's three
air groups away; see *Units that never stopped moving* below for the figures since. The count of air units per country goes from 99 to 96 of 101: Japan keeps 9 groups to the
save's 6, a group rebased being no partner for a merge in that pass (section 18), and too worn by the flight to be fit to
merge for days after - measured on 2026-10-20 with the trace's daily air line: every one of Japan's eleven land-based
single wings is rebased on its agent's first full pass, before any merge, and lands at about 0.56 of its organisation,
under the 0.75 the offensive air stance asks; the four at 4986 are fit and merge on 7 January, the five at 4691 later.
**The original merges first**: its merged 3. Nihon Koukuujieitai stands at 4691 on 4 January at about 0.62 - worn by
one flight, not by two - and 5. Nihon Koukuujieitai and the 3 Zerosen no Hikodan, which others joined, never left 5020.
Which of the first hours' passes merges before the first rebase is not found; it wants a reading of those hours. **Read**
(`reversing/findings/FINDINGS-liveread.md`, section 56), a new game logged hour by hour beside its own saves:
the original too rebases first and lands its wings at half their organisation, and merges anyway - at peace the triage
lists every group, worn or not, and the orphans attached at the second hour set their agent's **regroup air pending**, so
the Zerosen merge at the third hour and the worn bombers at the full pass of the twelfth. With both built, the 4 January
check against that new game's own save of the hour gives air units 101 of 101 countries and the Italian intercepts' end
hours 3 of 3; against the reference save Italy too is the save's, and Japan's 7 to 6 and the intercepts' hour are that
game's own (the new game gives Japan's count exactly).
To 20 April: air units 98 of 101 countries, where they stand 41 of 53, the mission 52 of 53 - China flies an intercept
the save does not have.

**Four corrections a look in play found** (after Germany's divisions were seen to stay in Gera and Leipzig
and an Italian division sent to Bender Beila). The check takes `player=TAG` - the Ireland game's saves have Germany run
by the AI - and `trace=TAG`, which writes each pass of one country's land block and attack; and it sets the land each
country holds of another beside the save's.

1. **The line took a position no way led to** - Germany's 11. Infanterie-Division sent from East Prussia across the
   Polish Corridor every pass, which counted as the line moving and so kept the garrisons and the reserve from ever
   running. The reading's "reachable" was not built (7.3, step 6).
2. **The split counted every garrison target**, where the record counts the first g: a block of Germany's wanted 14
   garrisons for a split of 5, leaving the line 4 divisions for 13 positions (7.2, step 5).
3. **The march check stood down every attacker**: the record has it look only at a way of more than one province, and
   not at a retreating unit (section 9).
4. **The line and the pull took divisions out of their attacks** every three hours and the attack sent them back, so no
   attack ever arrived: the listing has both pass over a division attacking a neighbour, which the reading had left out
   (7.3, steps 6 and 7; `FINDINGS-moving.md` A.4b, read for this). Divisions taken out of a battle were also left
   marked retreating for good (section 19, the march check).

With all four, to 4 January: **moved or not 763 of 908** (710 before), **bound 276 of 542** (211), standing where the save
has them 738 (723). To the Ireland game's 2 February save: Germany's divisions left standing where the original's moved
fall from 16 to 1. **Bender Beila is the original's too**: by 20 April its Italy has sent the 7a CCNN Cirene there, and the
province is in its African theatre's area; ours sent divisions there from the second ring when the line pulled them out
of an attack, which it no longer does. ~~Italy is still slower than the original: 4 Ethiopian provinces held on 2
February to its 8~~ - see the next paragraph. The figures against a save of February move by tens from one build to the
next, a few hundred divisions hanging on whether the Spanish Civil War's events fire.

**Attacks that stopped and started** (a look at a game in play: Italian divisions in Ethiopia "joining
an attack, then stopping, then attacking again, over and over"). The trace (`trace=ITA`, which now also names what each
move and each halt came from) showed two causes, both departures from readings the fact base had (`FINDINGS-moving.md`
A.4c):

1. **The attack re-ordered its own attackers.** Its commit loop passes over every attacker bound for enemy land, the
   target included (11.2); ours exempted the target, and a move to a unit already attacking - which `MoveUnit` posts for a
   unit in a battle - takes it out of the battle (section 10). Every three hours each attacker left its battle and joined
   it again.
2. **The line chose positions only enemy land led to.** Its reach tests ask the safe way and its moves the very safe way
   (section 10); ours took the plain way, so a position past Ethiopian land was chosen, the march check cut the march at
   the first hostile province, and the next pass chose it again. The 26a Divisione 'Assietta' was re-ordered every three
   hours from 8 January; now it is ordered into 9846 once, takes it and goes on.

With both: halts in Italy's land block from 197 to 2 to 2 February, and **Italy holds 9 Ethiopian provinces on 2 February
to the original's 8**. To 4 January: moved or not 767 of 908, bound 273 of 542, standing where the save has them 738.

**A defender that never took its province back** (seen in play: an Ethiopian unit sitting in a province
Italy held, taking it back only when another unit walked in). A unit takes the province it stands in each hour only while
it has no way, is in no battle and is not falling back (`landcombat.md`); these were marked falling back with no way left,
which nothing clears. Three ways the AI left them so, each against a reading:

1. **The pull took a division defending a position that wanted it** - the line had just sent it on, which marks a unit
   leaving a battle as falling back, and the pull sent it back to where it stood, which is a halt. The pull passes over a
   division in a battle whose position wants divisions (7.3, step 7): the "map not read" of A.4b is the line's own
   position map, read for this.
2. **`MoveUnit` moved a unit falling back** - its first gate refuses one (section 10).
3. **The attack took a defending division as a candidate** and its call-off then halted it: the original passes over a
   unit in a battle on either side (`IsHoldingGround`), ours only one attacking (11.2).

The check now counts each day the land units left marked falling back with no way: **0 to 2 February**, where there had
been four sitting in Italian-held land on that day.

**Units that never stopped moving** (a reference game as Ireland: China's divisions all marching north
for some days, then south for a day, then north again; Italy's army and navy "always moving" at home). Not a rule that
lets a unit arrive before it is asked again - the original asks every pass, as here - but four faults of ours:

1. **China: the areas went stale.** Every change of hands makes the supply network again, with new areas, and a plan's
   theatre, fronts and focus areas still held the old ones - so a block's positions came and went with each network made,
   and its divisions were sent after them. The kept areas are now carried over (section 19). China's orders to 2
   February: 1006 to 46.
2. **Italy's army: the pull's fuller test was a guess.** Divisions were pulled from one position to fill another and
   pulled back the next pass; the test is read now (7.3, step 7; `FINDINGS-moving.md` A.4d). With it **the supply gate
   of a route** (`movement.md`, section 3): a division given no supplies is not routed onto an enemy's land, where ours
   had sent it and the march check halted it.
3. **Italy's navy: the AI ran twice in the first hour** - once as the new game's two days end and again as the session
   starts - and the second pass undid the first's joins and rebases. It runs once an hour now. **That moved Italy's air
   orders**: the doubled pass had merged two of its three air groups into the third, and the one left was given an
   intercept at 05:00 on 1 January, as the save's is. Now all three stand, as in the save, and each is given the save's
   intercept at the save's stance - **an hour before the save's**, 04:00 for the first two and 05:00 for the third where
   the original's are 05:00 and 06:00, and so without 10575, which the save's lists among 36. Italy's own full pass falls
   at 14:00, so these come from the hourly pass of a country at war; which of the first hours' steps the original takes
   an hour later is not found. Air units 59 of 59 by mission, where they stand 53 of 59.
4. **And a fleet's join was answered by its partner's**: the record's existing-orders phase (section 14, step 4) puts a
   fleet joining another, and the other, among those handled before the merge; ours did not, and pairs ordered each other.

Italy's fleet orders to 2 February: about 560 to 102, none over 14 a fleet; Italy still keeps 25 fleets to the save's
17 - ~~a fleet on patrol is never merged (section 18)~~ corrected in the next paragraph. To 4 January: **moved or not 774 of 908, bound 275 of 542, standing
where the save has them 740**, fleets 237 to the save's 222. To 2 February: moved or not 806 of 930, bound 249 of 601,
standing where the save has them 496, and Italy holds 7 Ethiopian provinces to the original's 8.

**A war that never ended** (seen in play: Italy's navy "still looks wrong. In the original the AI puts
their navy back at base if it goes to back to peace"). Run to 20 April, Ethiopia capitulates on 30 March and Italy's
patrols went on for three weeks after. Three faults of ours, each against the record:

1. **Italy was at war with nobody and still at war.** A capitulation, like a peace, takes the loser off its side and
   leaves the war standing - the original's, which never ends a war whose side empties - and ours asked whether a country
   was on a side of any war, where the original asks its own flag, made from whether it is at war with any country. So
   Italy's patrols were never cancelled and its land block kept the three-hourly pace of war. "At war" is the flag's now,
   everywhere it is asked (`war.md`, section 1).
2. **The naval body ran every hour at peace**, where the original runs it at peace only on the agent's full pass or a
   replan of its fleets (section 14).
3. **A join was undone in the pass that ordered it.** The original takes the fleets a join was ordered for, and the fleets
   they join, off the ready list before it spreads fleets over the ports; ours spread them from every fleet, and a
   crowded base's rebase took the place of the join. Hourly passes at peace had half hidden it, merging what the next
   hour's join reached. This, not patrols, was why Italy kept 25 fleets to 17.

With all three, the day after the peace every patrol is called off and by 10 April every one of Italy's fleets lies in
its base, and nothing moves after. Fleets to 4 January **221 to the save's 222** (237 before), Italy's 20 to 18, Britain's
34 to 36 and Japan's the save's; to 2 February Italy's 18 to 17; to 20 April 211 to 205 and Italy's 17 to 14. Divisions to
4 January as before; to 2 February moved or not 810 of 930, bound 247 of 601.

**Ethiopia's surrender left it Italy's puppet**: the history's war (`history/wars/SecondItalyAbyssinianWar.txt`) gives
Italy the goal `casus_belli = puppet`, and a capitulation carries out the victor's goals (`war.md`, section 13) - the
original's rule. No event or decision of the base game annexes it afterwards.

**A headless run** (`headless.md`): to 1 July 1936 in 214 s with nothing thrown and no Lua error; the unit AI's pass
about 10 ms an hour, its hold lists and the day's balancing the dearest parts (`OpenHOI3.SaveCheck profile` lists them
under the pass).

**The Marco Polo Bridge a year late** (the reference Ireland game played on to August 1938, Japan and
China both the original's AI). The original's Japan took `marco_polo_bridge_incident` between 1 July 01:00 and 2 July
16:00 1937 - the autosave of 1 July has no flag and no war, the save of 5 July both - and ours in July 1938. The decision
is posted when the prepared war is ready (`foreignminister.md`, section 7): at most 30% of the front facing China empty.
On 1 July 1937 the original's Japan held 5 of its 6 China front provinces with the divisions it started with there; ours
counted 2. `OpenHOI3.SaveCheck agents ... ready=JAP:CHI,CSX` set the two side by side, and three faults came out:

1. **A province's front was read off a cache.** The scores (section 3) triple a province on a narrow front, and ours read
   the front's length off the area, where the fronts are made only on the first asking - so an area nothing else had
   asked about since the network was made again looked to have no front and was tripled. Which provinces were tripled
   changed from day to day, the scores flipped between 10 and 30 and between 30 and 90, and each flip sent a division
   off a position that now wanted none: Japan's 15th Division left Jixian on 9 July 1936, and the 17th and 6th Miyun and
   Huailai after it. Read in full since, ours kept the China front manned to April 1937.
2. **That rotation cut organisation.** A division sent to a far corps (`agents.md`, section 4.2) lost its army's commander
   for a day, and its organisation fell to the bare ceiling (`organisation.md`, section 2) and took five days to climb back:
   on any day most of the front stood under the 99% the readiness test asks. With the front settled, every division on
   it is at its ceiling on 1 July 1937; whether a corps still rotates its divisions elsewhere was not looked at again.
3. **Japan built eight divisions too many**, and each that came in moved the `m mod n` bonus (section 3) and with it
   which positions wanted nobody: from April 1937 the front emptied again. The cause was the consumer goods demand, which
   left out the standing army (`production.md`, section 3).

With all three, on 1 July 1937 Japan holds **all six China front provinces**, five with the save's own divisions,
**74 divisions and 12 corps to the save's 74 and 12**, and is ready; divisions where the save has them 41 of 65, from 33.
To 4 January nothing changed - moved or not 774 of 908, bound 275 of 542, standing 740, fleets 221 to 222; to 2 February
moved or not 810 of 930 as before, bound 245 of 601 (247), standing 491 (496).

The check gained three switches for this: `ready=TAG:TARGET,...` - the readiness count, the front day by day for the
last 45 days, the country's corps and its brigades' organisation against the save's; `unit=NAME` - that land unit hour
by hour for the last eight days, with its ceiling, its commander's bonus and the chain above it; and `tracedays=N`, the
trace for the last N days only. The land block's trace now writes each position's score.

**A defender ordered out** (2026-11-03). China's army fell from 90 units to 54 by December 1937 where the original's kept
80 to 88, and 113 of its 395 retreats to the end of the war were the AI ordering a division out of a battle it was
defending rather than a battle lost. The question for the fact base was whether the original's AI does that at all. Its
answer (`FINDINGS-moving.md` A.4e): **it does** - no battle holds a land unit the line wants elsewhere - but the line,
the pull and the garrisons ask the may-leave test first (7.6), which ours did not have anywhere, and the line kept a
division where its position's standing were within the cap, not its have within its want. The sealift's test was read
again with it and had two misreadings, and the division picker gained the idle count it weighs candidates by. To 4
January: moved or not **777 of 908** (774), bound **298 of 542** (275), standing 747, fleets 221 to 222, the rest as
before. The rear (7.5) had left out its own two tests, falling back and holding ground, which the record had, and was
the largest single mover of China's defenders out of their battles - 80 of 194 such moves in 1937.

**And China lasts less, not more.** One run against another says little here: every country draws on one generator, so
a rule that moves one Italian division in January 1936 changes Ethiopia's fall, the Spanish war's start and China's own
production, and the two runs enter July 1937 with 86 and 77 Chinese units. So the rules were tried on a probe that
switched them on only on 1 July 1937 - the runs alike to the hour until then - against the build without them, to
September 1938, nobody playing: China's land units on the first of each month, 1937 July to December, 86 85 84 84 85 83
without and 86 85 82 78 73 68 with, and its surrender on 19 March 1938 without and **28 January 1938 with**; the
original's China keeps 80 to 88 and surrenders in mid-August. The AI moved China's defenders out of their battles 36
times from July 1937 with the rules - 30 of them the line's re-order of a division passing through to its next step
(A.4b) and 6 the fallback from losing defences - where the same rules with the rear's two tests still left out had moved
them 194 times (the build without was not traced). So **taking defenders out of their battles was what kept ours alive
longer, and is not the gap**: what is left is how its battles go. The trace
is `OpenHOI3.SaveCheck headless ... inspect=TAG`, which now also writes each move the AI posts for one of the country's units in a
battle, with the step that posted it.

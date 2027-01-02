# Fleets and air units on the move

How a fleet and an air unit are sent somewhere: where they may go, how far, the window that
asks what they are to do there, and the orders that take them. Read out of the original:
`reversing/findings/FINDINGS-seaair.md`, on top of
`reversing/findings/FINDINGS-movement.md`. `confirmed` means read; *ours* means decided here.
Section 3's table is also **checked against the original's own cache, cell for cell**, and
sections 1 and 6 **against savegames an hour apart**.

**In one line.** A fleet and an air unit go over the same provinces as a division, by the
same route finder and the same hourly march (`movement.md`), at their own speeds. What is
their own is how they are told to: a right click brings up **a window of orders** for the
province, one of which is ticked and accepted, and the unit then holds **an order** that sets
it on its way and is looked at again every hour. A fleet goes between land and sea only
through **a port**, and only as far from its base as its range, measured **by sea**; an air
unit's range is a straight line.

---

## 1. Where they may go

The route and the march are `movement.md`'s, sections 3 to 6. What a fleet and an air unit
add to "where a unit may go": `confirmed`

**A fleet may be in**

- any **sea province**, but for a closed water (below);
- a **land province** only where it has an owner, **a port** (section 2) and a naval base,
  and whoever holds it is no enemy of the fleet's country and is counted a friend by it.

**A fleet takes a step**

- never from land to land;
- **between a port and the sea only through the one sea province the port opens onto**,
  whatever else the land province borders;
- out of a port it may no longer lie in - one that has changed hands - always.

**A fleet is sent somewhere** only where there is sea at both ends - the province itself, or
the sea its port opens onto - joined by closed waters (below), and not while something it carries is on the move itself.

**Seas closed waters cut off** (`SeaConnected`, `confirmed`, read whole for `movement.md`, section 1): each end
that is land with a port stands for the sea the port opens onto; both must then be sea; and the test below must hold
**both ways**. It goes by each sea's **first region** in `map/region.txt` and the three regions named
`black_sea_region`, `baltic_sea_region` and `mediterranean_region` - by name, so a mod changes which seas they are; a sea in
no region counts as in the region of a name the map lacks. From one sea to another, one way:

    the same first region                                                   -> joined
    from the Black Sea:   BLACKSEA closed                                   -> not
                          to the Mediterranean                              -> joined
                          GIBRALTAR and SUEZ both closed                    -> not
    from the Baltic:      BALTIC closed                                     -> not
    from anywhere but the Mediterranean                                     -> joined
    from the Mediterranean: to the Black Sea                                -> joined unless BLACKSEA is closed
                          GIBRALTAR and SUEZ both closed                    -> not
    otherwise                                                               -> joined

"Closed" is the closed water below, asked of the define's sea province. The click asks it of a fleet first, and the whole
test of where a unit may be sent asks it last (`movement.md`, section 1). The route asks it of a fleet's
goal before it searches, as the original's does (`CRouteFinder`).

**The five waters a country can close.** The defines' `map` section names five pairs, a sea
province and a land one: `SUEZ`, `PANAMA`, `BALTIC`, `BLACKSEA` and `GIBRALTAR`, each with its
`_BLOCKER`. **A fleet may not be in one of the five sea provinces while an enemy of its
country holds that water's blocker.** So a canal or a strait is closed by holding one named
province, and to enemies only.

**An air unit** has no rule of its own for where it may be: it flies over the sea, over its
own country's ground and a friend's, and over ground at war with it - and **not over a
neutral's**. It is not sent to a province whose sky is as much cloud as
`ALLOWEDTOFLYTHRESHOLD`, the province's weather's cloud since the weather was built
(`weather.md`; `CMovementRules`).

*Ours:* a friend is the country itself and the members of its faction (`movement.md`,
section 3). The original also asks a province's owner area one thing that was not read, and
before any search asks whether the two ends lie in seas that closed waters cut off from each
other - the Black Sea, the Baltic, the Mediterranean - which only saves a search that would
fail anyway: the test is built (above), and the route asks it. Read whole
(`reversing/findings/FINDINGS-movement.md`, section 14): closed water is refused step by step as well, each step
asking where the fleet may stand, and a fleet whose search fails keeps its path and order - there is no way to the
nearest sea it can reach.

## 2. Ports

**A land province has a port where the pixel its `naval_base` position falls on belongs to a
sea province that is not a lake.** That sea province is the one its ships put out into.
`confirmed`, and checked - section 3.

- The position is `positions.txt`'s `building_position = { naval_base = { x y } }`, cut to
  whole pixels. A position on land makes no port, however near the water: the original looks
  at three pixels beside it and then at the position again, and keeps only the last look.
- **A lake** is a sea province none of whose neighbours is sea, or one `continent.txt` lists
  under the continent `lake`.
- A province with a naval base and no port can hold no fleet. The base game gives every
  coastal province a position in the water.
- **A new game's history gives no naval base to a province with no port** (*measured* in the running game
  under BlackICE: the level is never written, and the start save holds none): BlackICE's Djibouti (9867, `naval_base = 5`),
  New Zealand's 6617 and Oman's 14180 keep none. The rule is the naval base's - the building with its role
  (`buildinglines.md`, section 1.1) - and not every `port = yes` building's: the nine provinces with no port that the history
  gives a shipyard keep it. Where in the executable the line is dropped was not found.

### 2.1 A fleet's base as it is read

`confirmed` (`reversing/findings/FINDINGS-seaair.md`, section 3, read in the running game and on the listing).
A unit block's `base` - an order of battle's, `load_oob`'s or a save's - **is kept only where that province has a naval base
built**; otherwise the fleet is left with none. Then, as the block closes, the fleet's **base check** runs - the one that
also ends every hour of a fleet's: the last step of a unit's hour on the tick thread is its own check, for every unit of
every country in turn, idle or not, so a fleet's base an enemy has taken is traded the same hour
(`reversing/findings/FINDINGS-fleetbasehour.md`, section 1; built at the end of each fleet's turn in
`CMovement`, whose hour otherwise passes an idle unit over):

1. A fleet with a base no enemy of its country holds keeps it.
2. Otherwise its base is taken away, and **its country's naval bases** - the provinces it controls with a naval base
   built, in the order it took them, which at a new game is the provinces' numbers - are measured by sea from where the
   fleet lies (section 3), the first strictly nearer than 999,999 winning. **A province with no place in the table of
   distances measures nought**, so from a coast with no port the first base of the list is taken.
3. With none, its faction's members' bases are measured the same way, in the faction's order.
4. With none at all, and no port left to the country - `total_num_of_ports`, every province it owns with a port and a
   naval base built, whoever holds it - **the fleet is queued for removal**, and the end of that hour takes it out of the
   game as every queued unit goes: its officers lost, what it carries with it (`effects.md`, section 9;
   `reversing/findings/FINDINGS-fleetbasehour.md`, section 2). A fleet whose country still owns a port an enemy holds is
   left with no base and kept.

*Measured* at BlackICE's start: the French fleet at Djibouti, which its file bases where the province has no naval base,
gets Guadeloupe (485), France's first, as the save has it; Japan's "11 Kaigun", based by its file in a Chinese province,
gets 5425, where it lies. With the Djibouti fleet drawing on Guadeloupe and not on British Somaliland's depot, Britain is
no longer paid 0.325 supplies and 0.363 fuel a day for it - which over the 502 passes of a new game's filling had left
Britain 163 supplies and 182 fuel above the save (`supply.md`, section 16). Britain's stockpile is the save's since, to
0.065.

**Ours: a country's naval bases are kept until the map moves** (`CNavalBaseLists`; `docs/performance.md`,
section 15). A fleet with no base asked for them at the end of each of its hours, and its faction's members' too, and
each ask walked the country's provinces: two fifths of the movement's hour on BlackICE's 1960 save, where provinces
change hands between one fleet's hour and the next and a faction has fifty members. Every country's are made at once
from the provinces with a naval base built - each put on its controller's list, each list in its places' order and the
province's number between equals, which is the controlled list's order with the rest left out - and made again by
everything that can move them:

- a province changing hands - a battle's, a peace's, an effect's, a surrender's, the day's return of occupied land -
  which moves `ControlChanges`; a base captured is one of these;
- a save's load, which sets the places in the controlled lists afresh and drops these with those lists (`CSaveLoader`);
- a naval base's built level set - built, finished by a building line, given or taken by an effect, destroyed - which
  moves `BuiltChanges`, and alone makes the provinces with a base gathered again.

A base damaged or repaired moves nothing: what is built counts here, not what works. Nor is a fleet's own base, where it
lies or an enemy at its base among them; the check reads those afresh. `headless ... checkkept` works the list out again at
every ask and throws where the two differ.

## 3. Range, and the distances by sea

A unit's **range** is the shortest `range` among its ships or wings, with their
technologies. **A range is in quarters of a pixel of the map.** `confirmed`

**An order is out of range** where the province is further from **the unit's base** than its
range. Not from where the unit is. Two things are never out of range: **a change of base**,
and anything for a unit that has no base. **Range is asked where the player orders** - the right click and the orders
window - **and not by the commands themselves**, so the AI's own moves and orders go anywhere: France's transport fleet,
based at Bordeaux with a range of 2000, is sent to Alger 2375 away and sails its passengers on to Nice
(`reversing/findings/FINDINGS-liveread.md`, section 84).

- **An air unit's distance is a straight line**: four times the pixels between the centres of
  the two provinces' bounding boxes, the short way round the map, rounded down. Its reach is
  a circle about its base.
- **A fleet's distance is by sea**, out of a table:

      the places of the table are the ports, and the sea provinces that are not lakes
      two places are joined where their provinces have an edge
      a step is as long as the straight line above between the two provinces
      the distance is the shortest sum of steps, kept in 16 bits

  A land province with no port is looked up by nothing and is **no distance** from anywhere;
  so is a pair of places with no way between them. No distance is always in range.
- **A port is a place of the table like a sea province**, joined to every sea province and
  every port it borders - so a way "by sea" may cross a neck of land where two ports touch.

The places are numbered: the ports first, in the order `positions.txt` names them, then the
sea provinces by id. The order only matters to the file below.

### Checked

The original works the table out once and keeps it in `map/cache/navaldist.bin`, which the
base game ships: the half of the table on and above its diagonal, row by row.
`OpenHOI3.SaveCheck navaldist <install>` builds it from the map files by the rules above and
compares (2026-10-09, Their Finest Hour):

| | |
| --- | --- |
| places | 5,936 here and there: 2,406 ports and 3,530 sea provinces; 17 lakes left out |
| distances | **17,621,016 of 17,621,016 agree** |
| pairs with no way between them | 23,735 |

*Ours:* the table is the map's, and one serves every game on it (`CMap.NavalDistancesFor`). The
first world built on the map - the front end's, or a tool's load - has every row measured side
by side from then on, beside the rest of the loading and on every core but one (`CNavalDistances.MeasureAllBeside`);
a row asked for before it is measured is worked out by the asker, the same row. Earlier
a row was worked out the first time a fleet based there asked, and a load's
first hours stalled on the some 2,700 rows their sea targets asked (`docs/performance.md`,
section 27). The `navaldist.bin` of the map's cache is not read: the folder is the client's
alone, where the table is measured long before a game asks; on Their Finest Hour's map the
distances are the same both ways (the check, 13 December 2026: none of 17.6 million differs),
so its one triangle would serve.

*Ours:* **half of the table is kept, as the original keeps half**, and a pair is looked up from
the later of its two places. A step is as long from either end, so the way back is as long as the way
there wherever each step is there both ways - which is looked at as the table is made, and where a mod's
map has a step one way alone the whole table is kept (`CNavalDistances.KeepsHalf`;
`docs/performance.md`, section 57). On Their Finest Hour's map and on BlackICE's, whose 17,739,946
agree with its own file too, all 35 million asked as a game asks them are the ones measured from the
place asked from (1 January 2027).

## 4. The window of orders

**A right click with a fleet or an air unit selected does not send it: it asks** - unless it is in a battle. `confirmed`

| | |
| --- | --- |
| a fleet, plain click | the window `naval_unit_order` for the province |
| a fleet, **shift** held | it is sent straight there, if the province is in range: a move with no order |
| a fleet under way, clicked where it is | it halts |
| a fleet, a province it cannot reach by sea | nothing, and the error sound |
| a fleet in a battle | as with shift |
| an air unit in no battle, shift or none | the window `air_unit_order` |
| **an air unit in a battle**, shift or none | **sent straight there**: the sent mark and a move with no order |

**An air unit in a battle is sent with nothing asked** (`confirmed`, `reversing/findings/FINDINGS-movement.md`, section
13.2, read whole): not the click's test of the province (`movement.md`, section 1) - so not the clouds
either - nor its range. It is never marked refused; it is marked sent (`movement.md`, section 7) and given the plain move
(`CMoveUnitCommand`) that replaces whatever way it had, Shift being let go of for a unit in a battle. Whether it gets there
is the route's alone, when the move runs; with no way there it keeps what it had. Given its way it leaves the battle,
falling back where the other side still has somebody, and is left with no order (`landcombat.md`, section 7): where it
ends up with no order, the hourly look sends it home as any air unit away from its base (`aircombat.md`, section 1). It sounds
`air_move` as the window does (`sound.md`, section 7). **Several air units selected** are each given the click in turn
(`selection.md`, section 3): one in no battle after the first finds the window up and is left alone, one in a battle is
sent wherever it comes. Built (`src/CSession.cs`, `OrderUnit`). That the AI's own move takes no air unit is
ours: its air units go by orders.

The window is headed with **the province's name** and lists orders, one to a row - an
`order_entry` with a box and a name. **One box is ticked at a time**; `accept` gives that
order to the selected unit and closes the window, `cancel` and Escape only close it, and
`accept` cannot be pressed while nothing is ticked.

**It stands over the order of battle browser**, whose one list ends where the window's boxes stand: a window made by
name comes up in front of those made before it [exe], and this one is made anew each time
(`reversing/findings/FINDINGS-guistatic.md`, section 6.5). The land window and the windows of reorganising and
restructuring stand so too. *Ours*: their one place, over the browser and the leader window and under the brigade cards.

**A fleet's list is every naval order there is**, always, in this order - and a row whose
order cannot be given has its box greyed:

    Move Order, Rebase, Reserve, Patrol, Intercept, Sortie, Convoy Raiding, Transport, Invasion
    and an escort order for each of the player's convoys through the province

**An air unit's list is only what its wings could ever fly**, by what they can attack and
whether the province is land:

| rows | shown where |
| --- | --- |
| Air superiority, Air Intercept | a wing has `air_attack` |
| Air Supply | land, and a wing has `transport_capability` |
| Strategic Bombing, Logistical Bombing, Runway Cratering, Installation Strike | land, and `strategic_attack` |
| Ground Attack, Interdiction | land, and `soft_attack` or `hard_attack` |
| Port Strike | land, and `sea_attack` |
| Naval Strike, Convoy Raiding | sea, and `sea_attack` |
| Reserve, **Rebase** | land |

**An air unit's row is greyed**, its box not to be ticked, where the province is **out of the range of its base**
(section 3; a change of base, to an airfield or a carrier, asks none), or where the order may not be given - asked of
every air unit selected, one that fails greying it for all (`selection.md`, section 6). `confirmed` (`reversing/findings/FINDINGS-seaair.md`,
section 2). **The range is the window's question alone**: a command that gives the order, the AI's among them, does not ask it.

**An air unit's window has no plain move.** It goes somewhere to stay only by changing its base; the plain move is a
right click's alone, and only from a battle (above).

**The row ticked when the window comes up**: the change of base, where the unit may be in
the province, whoever holds it is not at war with the unit's country, it has the base for it
and the order can be given; for a fleet otherwise the move, where that can be given; and
otherwise none. An air unit has more - below.

Under the list are the **stance** - Aggressive, Defensive, Passive, the first to start with -
and the **priority**, 0 to 4, each with a button either side that steps it and goes round at
the ends. They belong to the orders that fight.

**While the window is up, a right click on the map is the window's**: the naval one does
nothing with it, the air one aims or moves its area (below). `confirmed`

### The air window

`reversing/findings/FINDINGS-airorders.md`. `confirmed` throughout but
where a line says otherwise.

**What it opens with.** The **first** air window of a session: priority 0, the aggressive
stance, the **point** shape. **Every later one: the last one's priority, stance and shape.**
"Both" is ticked and day and night clear, "continuous" is ticked, the start date is the hour
now and the end a month on (the day of the month kept, so 31 January runs on to 3 March), and
the three sliders stand at 0 for the range, 0.016 of a turn for the angle and 0.25 for the width
- the `.gui` file's own starting values are not used.

**The row ticked** is, in order: the change of base as above; otherwise the order **kept** -
the last window's, or for a session's first window the unit's own - where its row can be
given; otherwise a ladder, by what the unit's wings are - a wing that is no bomber is a
fighter, a bomber whose strategic attack is above half its soft and hard attack together a
strategic bomber, any other bomber a tactical one:

    fighters outnumber each kind of bomber: air superiority over an enemy's province,
        otherwise the intercept
    then, whatever that ticked, a wing with sea attack: the port strike at an owned
        province with a port and a naval base, otherwise the naval strike at sea
    then, where nothing is ticked, more strategic bombers than tactical, over a province
        at war with the unit's country: runway cratering where it has an air base, the
        installation strike where it has a radar station, a reactor or a rocket site,
        otherwise strategic bombing where it makes IC
    then, where nothing is ticked, a soft or hard attack: ground attack, otherwise interdiction

each only where its row can be given. **The second rung asks nothing of what the first
ticked and replaces it.**

**The area.** The ticked order has a list of provinces, made by one of four shapes - point,
region, circle, cone - with the three sliders and the right click: `aircombat.md`, section 2,
has how. A shape's button is drawn pressed; **the range slider works for the circle and the
cone, the angle and width sliders for the cone alone**, and the others are locked.

**A slider is taken only when it has moved by more than a twentieth of where it now is** from
the value taken last. The range is the slider's share of how far the unit can fly, the angle
and width its share of a turn. The three figures beside them are the values taken -
`ORDER_RANGE_VAL` to the whole, `ORDER_ANGLE_VAL` and `ORDER_WIDTH_VAL` in degrees to two
places - **and not what a right click gave the area**.

**Day, night and both act as one choice**: ticking one clears the other two and sets the hours
the mission flies - but **clearing the ticked box leaves none ticked and the hours as they
were**. Under them, `ORDER_DAY_TIME` with the province ("Locally in Poznan:") and whether it is
night there at the start date's hour and month, as a picture and a word.

**The dates**: two `datewidget`s, at the `positionType`s `mission_timewidget_start` and
`_stop`, each with an arrow up and down for the year (8,760 hours), the month, the day and
the hour, **held between the defines' `start_date` and `end_date`**. While "continuous" is
ticked their arrows are switched off and the mission ends on the defines' `end_date`;
otherwise it flies from the first date to the second. Before its start an air mission is not
fit to fly (`aircombat.md`, section 1). **While a paradrop's row is ticked the start is held
every frame at the hour now and `PARADROP_MIN_TIME` hours or later**, and again as it is
accepted - so in a window left open the start follows the clock (`transport.md`, section 13.4).

*Ours, an enhanced game's*, with the choice `quick_mission_dates` [mod: `common/openhoi_enhanced.txt`, named under
`with`], for these two dates and the land window's one (`landorders.md`, section 2):

- **an arrow moves its date by 5 with Alt held, 10 with Ctrl and 100 with Shift** - the most of those held together -
  still held between the defines' dates; the three figures are the engine's;
- **the mouse wheel over a date**, from its upper arrows to its lower ones, is a press of the arrow of the nearest column,
  up for a notch away from the player, with the same keys;
- **moving either date of the air window clears "continuous"**, whose tick then no longer switches the arrows off. The start
  a paradrop is held at is no such move, and neither are the boxes of day, night and both: a mission by night alone may go
  on for good. Ticking "continuous" again keeps the two dates as they were set.

**`second_target`** reads `ORDER_NO_SECOND_TARGET` - "Right-click on the map to select a
second target province." - whenever accept cannot be pressed, and is left alone when it can:
**so it is empty until the first time accept is greyed, and the hint from then on.** The
original never shows `ORDER_SECOND_TARGET`: what it would name is never set. **The hint is
wider than its box, 172 by 18, and is broken onto lines as the font breaks every text box's
text - at the box's width, its height playing no part - each line centred, running on down
past the box** (`interface.md`, section 6; `reversing/findings/FINDINGS-textdraw.md`): in
`Arial12_black`, "Right-click on the map to select a" over "second target province.".

**Accept** can be pressed with a row ticked and a province on the area's list. It gives the
order with the list, the stance, the hours, the start and the end - **and not the priority,
which the air window shows, steps and remembers and never sends** - unless the unit's own
order is a change of base still under way, which is left to finish. The window then closes.

**The map while it is up** is the window's, in a mode of the game's own, the original's 15, drawn in its map
style 16; closing sets again the mode the window opened in - or the terrain where that was another of the game's own
(`minimap.md`, section 4) - each province's ground and stripes alike:

    out of the unit's range of its base        nothing: (0, 0, 0) and alpha nought
    sea, or land the unit's country holds      (0.6, 0.9, 0.6)
    land of a country at war with it           (0.9, 0.6, 0.6)
    other land                                 (0.6, 0.6, 0.6)
    then the area's list:
        in range                               (0.5, 0.8, 0.8)
        out of range                           (1, 0, 0), pure red

**A province on the list out of range is red**, which corrected the fact base:
the strategic bombing, the installation strike and interdiction take a province with no test of
range (`bombing.md`, section 1), so shift and a right click past the unit's reach adds one.
**"Nothing" is handed to the map's shaders as it is**, and in style 16 they draw it as the
original's do: the land shader lays three tenths of the colour less 0.7 over the ground turned
grey and takes half as much again - **the ground greyed and darkened, 1.05 times its grey less
0.315** - and the water shader lays it 0.8 over the water - **a fifth of the water left, near
black** (`reversing/findings/FINDINGS-airorders.md`, section 8; `mapdraw.md`, section 4). That
the land is drawn and not dropped rests on the alpha test being off at the land's draw, which is
*inferred*: were it on, the air and naval modes' land, whose colours carry an alpha of a half,
would be dropped whole. Not set beside the running game. **The window's title is not written
again** when a right click moves it to another province, which is the original's. Its tooltips
are section 8's.

*Ours:* a click at the base province of an air unit cannot pick it out from under the land units
there: `--select=` does it for a trial. The flat map, drawn only with no map cache, has no
shaders and is given "nothing" already worked out as they would draw it.

*Ours:* **a fleet's move, its change of base and its eight missions are built** - the missions
are `navalmissions.md`, and the transport and the invasion `transport.md` - **and an air unit's
change of base, its two fighting missions (`aircombat.md`) and its eight bombing missions
(`bombing.md`), and carrier protection, the paradrop, the rebase to carrier and the
air supply (`transport.md`, section 13.6), and the raid on convoys
(`navalmissions.md`, section 8.1), each listed where the original lists it, and the air unit's reserve (section 5.1).** A
fleet carrying anything opens the window on Transport where it would on Rebase, and a plain right
click on a coast the sea does not reach opens it where its first passenger may land there
(`transport.md`, section 12). The nuclear bomb's row is `nukes.md`'s. The stance and the priority go with a fleet's order and mean something
to its missions. In the original a row and `accept` say in a tooltip why they cannot be used.

## 5. The orders

A unit holds one order, or none. `CSetUnitOrderCommand(country, unit, order, province)`
gives one; it replaces the one the unit had and at once sets the unit on its way. `confirmed`

| | may be given where | giving it |
| --- | --- | --- |
| **move** (a fleet) | the province is in range, and the fleet may be sent there (section 1) | the way is found; with none, the fleet keeps the path it had |
| **rebase** (a fleet) | the province has a naval base, the fleet may be sent there, and whoever holds it counts the fleet's country a friend | the way is found, and **with none the fleet's path is emptied** |
| **rebase** (an air unit) | the province is land with an air base, held by someone not at war with the unit's country who counts it a friend | the way is found; with none, nothing |

A change of base asks nothing of the range, and an air unit's not even whether the unit may
fly there.

**Every hour, before the unit moves, its order is looked at**, and dropped when it is done:

    move      the unit is in the province, or has no path left          -> done
    rebase    the unit has no base                                       -> done
              the province becomes the unit's base, if it is not
              the unit is in the province, or has no path left           -> done
    rebase    the unit has no base                                       -> done
    (air)     the province becomes the unit's base, if it is not; a unit
              based on a carrier leaves the carrier
              the unit is in the province: every wing's organisation is
              halved                                                     -> done
              it has no path: the way is looked for again; still none    -> done

- **The base changes the first hour the order is looked at, not on arrival.** A savegame
  shows it: an air unit seventeen provinces short of its new airfield already has it for its
  base. So the range of a unit under way is already measured from where it is going.
- **An air unit lands at a new base with half its organisation**, each wing's cut to the
  thousandth.
- The look comes before the hour's march, so a unit that arrives is still under its order
  until the hour after.
- A fleet sent straight somewhere with shift, and any unit halted, has no order afterwards.

*Ours:* an order starts the hour it is given. The original keeps a date on a unit before
which it does not move, which the window sets to the hour it was opened.

### 5.1 An air unit's reserve

[exe; `reversing/findings/FINDINGS-seaair.md`, section 3a.] An order of its own, not "no order". Built
(`CAirReserve`), tried by tests and not on screen.

- **The row** is there for any air unit where the window's province is land, just before the change of base. It may
  be ticked where the province is in the unit's range, the unit is in no battle, the province has an air base built -
  whatever bombing has left of it - and the unit may stand there. Nothing more is asked of who holds it.
- **Given, it makes that airfield the unit's base at once**, and a unit elsewhere flies there. It is a change of
  base that takes nothing off the unit's organisation on arrival.
  **An enhanced game's choice `air_reserve_rebase`** (the user's word: "air reserve mission should take away
  org like rebase when the wing needs to move to another base") charges it as a change of base does: where the order
  makes another airfield the unit's base, the first hourly look that finds the unit in the province halves every
  wing's organisation, cut to the thousandth, once (`CUnitOrders.LandAtNewBase`, the change of base's own). A reserve
  at the unit's own base costs nothing. What is owed is kept on the order (`CMission.RebaseOwed`), so a new order or
  a cancel on the way drops it, and an enhanced save keeps it (`savegame.md`, section 21, `openhoi_reserve_rebase`).
- **Each hour it does nothing but ask whether it goes on**: with no base it is over; while the unit is returning to
  base it goes on; otherwise it goes on only while the unit lies in its province with no way. What every air order
  asks each hour is run and its answer thrown away, so **no date and no range ends a reserve** - a new order, a
  cancel, the loss of its base, or being driven off does.
- **It starts no battle in the air**, and is fought at its base only while it is fit to fly. Nothing gives it its
  organisation back faster.
- **Once a day, lying in its province**, for every other unit based there that has an order and that no air unit
  has been ordered to join, in the base's order
  (*ours*: the units' numbers) and until the reserve has no wing left: for an air unit of its own country in the
  same province, the unit's most worn wing - by strength over its most, under `DEFENSIVE_STRENGTH_LIMIT`, or
  `PASSIVE_STRENGTH_LIMIT` for a passive stance [mod: defines.lua], and under the whole - changes places with the
  reserve's soundest wing of the same type that is sounder than it, pair after pair. An aggressive stance reads the
  defensive limit too, as a fleet's reserve does (`navalmissions.md`, section 2).
- Its row is `ORDER_AIR_RESERVE`, its tooltip `ORDER_AIR_RESERVE_DESC`, its line in the unit panel
  `ORDER_AIR_RESERVE_SHORT_DESC`, with nothing filled in.

**The player is told of each unit served** by `REINFORCE_AIR`, with the reserve, the unit and the pairs that changed
places - a type the install does not declare and has no text for, so it arrives as no type at all, a line of the log
(`messages.md`, section 1); a mod may declare it. **The unit passed over**
[exe; `reversing/findings/FINDINGS-seaair.md`, section 3a]: the original keeps a mark on a unit, set on the unit an
air unit is ordered to join as the order is given, and both reserves' exchanges - the air's and a fleet's - pass over
a marked unit. **The mark is never taken off**: the order's end writes it set again, a join-fleet order's end sets it
on its fleet too, and nothing saves it, so a unit once joined is served by no reserve until the game is loaded
(`docs/enhanced.md`). *Ours*, built: the air reserve passes over a unit while an air unit holds an order
to join it - read off the orders standing, as the AI sees a join's partner, so a loaded join does not count, as in
the original - and serves it again when that order is over; a fleet's reserve passes over nobody. The mark itself is
not kept: no save holds it, and a game loaded or joined would part from one that was not. The original has a second step it never reaches, sending wings off as a
new unit to join a short one: both counts it rests on are made into a copy that is thrown away
(`docs/enhanced.md`).

## 6. Speed and the march

`movement.md`, sections 5 and 6, with these terms: the unit's top speed is the lowest
`maximum_speed` among its ships or wings; **a fleet that burns fuel** keeps a tenth of its
speed with none and all of it with its whole ration; the terrain and river terms find
nothing on a ship or a wing; and none of the land terms apply. The result is scaled by
`NAVAL_SPEED_MODIFIER`, 0.5 in the base game, or `AIR_SPEED_MODIFIER`, 0.3. `confirmed`

A wing at 200 covers 60 an hour and most edges are under 15, so **an air unit goes through
several provinces in an hour**: the hour's speed is added once, and the unit enters province
after province for as long as what it has left covers the next distance.

### Checked

`OpenHOI3.SaveCheck march <install> <earlier save> <later save>` gives every fleet and air
unit that has a path in the earlier save its ships or wings, its fuel, its place, its path
and its progress, moves it here hour by hour for the hours between, and sets it against the
later save. *Measured* against saves of one reference game made on 2026-10-09 with a
submarine flotilla sailing from Kiel for Königsberg and an air fleet changing its base to
Königsberg, the AI having some fifteen more fleets under way:

| saves | the province it is in and the path left | progress along the next edge |
| --- | --- | --- |
| 8 January 06:00 to 07:00 | 17 of 17 fleets, 1 of 1 air units | 17 of 17, 1 of 1, to the thousandth |
| 8 January 03:00 to 06:00 | 17 of 17 fleets | 17 of 17 |
| 7 January 22:00 to 8 January 02:00 | 12 of 12 fleets | 12 of 12 |

- The player's submarines gain 5.75 an hour: 11.5 with their technologies, times a half.
- **The air unit crosses six provinces in its hour** and ends 6.7 along the seventh edge,
  here and in the save: the carrying over of section 6 of `movement.md`, which had only been
  read.
- **The route**: for all 17 fleets and the air unit the way found here from where they are
  to where they are going is the path the save has - section 1's rules, the ports and the
  order of the edges together. The air unit's seventeen provinces run over land and sea.
- **Range**, for information: 14 of the 17 fleets are bound for a province within their
  range of their base. The three that are not are transport flotillas of the AI's, under
  orders that were not read.

## 7. On the map

- **A fleet in port and an air unit at its own base have no counter.** They are seen, and
  picked, by the province's port and airfield: `mapunits.md`, section 9. At sea or in the air
  they have a counter like any unit, and the air units of a province stack by themselves.
- **A selected unit's way is drawn** as a land unit's is (`movement.md`, section 7), with
  two differences: a fleet's arrow starts at the port where the fleet is in one, and ends at
  the port where its way ends in a land province. `confirmed`
- **The unit panel** names the order and the province it is for, the unit's base with its
  range, and counts a fleet's ships and an air unit's wings: `unitpanel.md`.

## 8. The window's tooltips

Read in `reversing/findings/FINDINGS-orderstooltips.md`; built in
`COrdersTooltips` (`lib/OpenHOI3.Interface/Tooltips`) and tried with `--click`. The window
answers for its elements by name and each row of its list for itself; `tooltips.md` has how a
tooltip is asked for. `confirmed` unless marked.

The fleet's window:

| element | what it says |
| --- | --- |
| `accept`, **only while it cannot be pressed** | `OV_NO_VALID_ORDER` with no order ticked; else `OV_OUT_OF_RANGE` where the ticked order is out of reach - a key with no text in either table, and never reached, `accept` being pressable whenever a row is ticked |
| `stance_label`, `stance_value`, the two stance buttons | `OV_STANCE` |
| `priority_label`, `priority_value` | `OV_PRIO` |
| a row of the list | what its order calls itself (`unitpanel.md`, section 10.3); and after a moment, where the province is out of the fleet's reach (section 3), `OUT_OF_RANGE` with `MYRANGE` its range to one place and `RANGE` the distance by sea from its base, with only the places it needs |

The air window:

| element | what it says |
| --- | --- |
| `daytime_title`, `daytime_icon`, `daytime_icondesc` | `ORDER_DAY_TIME_DESC` with `PROV` the window's province and `TIME` `ORDER_NIGHT` or `ORDER_DAY` - whether it is night there at the mission's first hour, as the window's own readout says (section 4) |
| `accept`, only while it cannot be pressed | `OV_NO_VALID_ORDER` with no order ticked; `OV_NO_VALID_PROVINCES` where the mission's area is empty |
| the stance's four, `priority_label`, `priority_value` | `OV_STANCE`, `OV_PRIO` |
| `continous_checkbox` | `OV_CONT` |
| `point_target_button`, `region_target_button`, `circle_target_button`, `cone_target_button` | `AirOrdersBtn_Point`, `_Region`, `_Circle`, `_Conic` |
| a row of the list | what its order calls itself; no range line |

**The two windows' priority buttons say nothing**: the original asks twice for a name that is
not in the file, `priority_stance_button`, where the buttons are `decrease_priority_button` and
`increase_priority_button`. Kept as read. The rows of the orders built later - transport and
invasion, the supply flight, the air's raid on convoys and
the air reserve - say their order's description as every row does, and in the fleet's
window whether the province is out of reach is asked of each. `pdx` keys of the `.gui` files
play no part (`tooltips.md`, section 9).

## What is not built

- ~~**An air unit's reserve.**~~ Built (section 5.1). The air window's other controls
  are built. A fleet's reserve, patrol, intercept, sortie, convoy raiding and
  escort are built and are `navalmissions.md`, its transport and invasion
  are `transport.md`; an air unit's air superiority and intercept
  are `aircombat.md`; its eight bombing missions are
  `bombing.md`; and its raid on convoys is `navalmissions.md`, section 8.1.
- **Carrying by air** is built - an air group based aboard a carrier, a land
  unit aboard aeroplanes, the paradrop, the air supply: `transport.md`, section 13. Troops aboard a
  fleet are built.
- **A fleet meeting another** is built and is `navalcombat.md`. One thing
  of it belongs here: **a fleet in a battle that is sent somewhere is not given its way** -
  the province is kept, and it sets off four hours on (section 6 there); and a right click
  with such a fleet selected sends it without asking, as shift does, which is the
  original's.
- **An enemy otherwise**: ~~a crossing closed by an enemy fleet~~ - built (`movement.md`, section 3), a
  fleet as much as a land unit; ~~and an air unit with no base~~ - built:
  at the end of its hour an air unit with no base is given the nearest, in a straight line from where it
  is, of the provinces its own country holds with an air base built - strictly nearer, the first of equals; no
  faction member's is tried, no base it has is ever questioned, and with none it stays as it is, never removed
  [exe; `reversing/findings/FINDINGS-fleetbasehour.md`, section 5]. A fleet's own check is built
  (section 2.1), and a base that changes hands rebases what is based there (`war.md`, section 11).
- ~~**An air unit sent home**: away from its base and worn down, the original orders it back.~~ Built: one
  with no organisation left loses its order and is given the way home, and one with no order is given it each hour
  (`aircombat.md`, section 1; `CAirMissions.SendHomeEmpty`).
- ~~**Several units selected** given one order together.~~ Built: each is given the click in turn, as the original gives
  it, and the window's order goes to every one (`selection.md`, sections 3 and 6).
- ~~**The sounds of the click**, and the mark it leaves on the province.~~ Built (`sound.md`, section 7; `movement.md`,
  section 7), and the air unit in a battle sent straight on (section 4). The window's tooltips
  are built (section 8).
- ~~**The land window**, `land_unit_order` (the original's `CLandOrdersView`), which a land unit's right click brings
  up with **Ctrl** held - settled - and which is the only way a player gives a land unit a
  strategic redeployment or a support attack. Not read, not built.~~ Read and built: `landorders.md`.

## What is not established

- how the original shows **a row that cannot be ticked**: here the box is greyed as any
  button that cannot be pressed is;
- which **order the shift click's range is measured under** - taken to be the unit's own;
- a naval order's own part in "still going", which reads three fields that were not named;
- what the **owner area** of a province is asked;
- whether the window keeps its place when it is dragged: it is declared movable, and here it
  stands where the file puts it.

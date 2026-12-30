# Supply: who draws from where

How supplies and fuel get from a country's stockpile to a unit in the field. Written as rules
this project can implement. No addresses and no offsets. Each rule says how sure it is -
`confirmed`, `likely`, `inferred` in the fact base's vocabulary - or **measured**, meaning
checked on 2026-10-09 against three savegames of one unmodded game played as Germany: 1
January, 8 January and 20 April 1936. Where this project chooses its own behaviour the
paragraph is marked **Ours**.

Sources: `reversing/findings/FINDINGS-supplynetwork.md` (the network, read for the first piece),
`reversing/findings/FINDINGS-supplypass.md` (the pass, the unit's draw, what a unit carries and
what a new game does, read for the second), `reversing/findings/FINDINGS-supply.md` (how the
distance is spread) and `reversing/findings/FINDINGS-distribute.md` (where supplies are made).

**Supply was cut in three, and all three pieces are built.**

| | | |
| --- | --- | --- |
| 1 | **the network**: which depot every province draws on, how far it is from it, and what a province can pass and what it takes | **built**, sections 2 to 8 |
| 2 | **the daily pass**: supplies and fuel going out from the depot province by province, and a unit drawing on the province it stands in | **built**, sections 11 to 17 |
| 3 | **the sea and the screen**: convoys to a depot across the sea, and the supply map mode | **built**: `convoys.md` and `supplymap.md` |

**A unit draws on the province it stands in**, and no longer on its country's stockpile. **A
depot across the sea is reached by convoy**: into its block's harbours, as much as the harbours
and the ships allow (`convoys.md`). **The Arcade game mode**, the lobby's other choice, leaves the
network out and has every unit draw on its stockpile: section 19.

Code: `lib/OpenHOI3.Sim/Supply` - `CSupplyNetworks` makes a `CSupplyNetwork` of `CSupplyArea`
and `CSupplyGroup`, `CSupplyRelations` says who is on whose side, `CSupplyFigures` has what a
province passes and takes. `CSupplyDay` measures a day, `CSupplyOrder` orders its provinces,
`CSupplyNeed` counts what units ask for and `CSupplyPass` carries; `CSupplyDraw` is a unit's
draw and `CSupplyCarry` what it brings; `CSupplyMaking` puts a day's supplies where the
factories are and `CSupplyStart` fills a new game's provinces; `CArcadeUsage` counts a country's
use in the Arcade game mode. `lib/OpenHOI3.Sim/Convoys` is
the sea. `CDiplomacyReader` in `lib/OpenHOI3.Content/History` reads who is whose puppet.

---

## 1. In short

The land is cut into **areas**: blocks of provinces one country holds that touch one another.
Areas that touch and are **on one side** - a country's with its puppets' and its master's -
make a **group**, and a group has one **depot**: the capital, where it has one, and otherwise
its best port. Every province of the group draws on it. Land that is in no group with a depot -
no capital, no port - draws on a friend's depot where it lies beside a friend's land, and on
nothing where it does not. And every province is some **distance** from its depot, by the size
of the provinces on the way and the state of their roads.

## 2. Areas

`confirmed`, and **measured**.

**A province is in an area when somebody controls it and it has more than one level of
infrastructure.** Not the level it has left under damage: the most it can have. Exactly one
level is not enough. The figure is the `infra` building's, where the original keeps that of whichever infrastructure
building it wrote last - a deliberate departure for BlackICE's `extra_infra` (`docs/compatibility.md`, entry 29).

- The sea is in none, and neither is land nobody holds.
- **It is who controls a province that counts, not who owns it.** Land taken from an enemy is in
  its taker's area from the hour it is taken.
- **An area's harbours are kept in the order of their naval bases, the largest first**, and of
  two alike in the order the area's provinces were found. So an area's "first harbour", which
  section 4 and `convoys.md` ask for, is its largest. `confirmed`; found on 2026-10-10, when
  the harbours in the order they were found put 49 of a save's 261 convoys in the wrong one.
- **Measured:** of the 4,400 provinces a save marks as out of supply, 4,383 are these - the
  sea, unowned land and land with one level or none - with none left over the other way.

**An area is as much of that as touches.** From a province, every province across one of its
edges that the same country controls and that counts is in the same area, and so on from
those. **Every edge joins**: a crossing over a strait does, and so does an edge nothing may
march over. So an island joined to the mainland by a crossing is one area with it.

- A province with too little infrastructure is not in the area **and cuts it**: land behind a
  belt of such provinces is an area of its own.
- The areas are found country by country in the order of the countries, each from its
  **list of the provinces it controls**, and an area's provinces are kept in the order the
  walk finds them: a province, then at once everything reached through its first edge, then
  its second. That order is what settles a tie in section 4.
- **A country's list is in the order it took the provinces** (`confirmed`: `CCountry_AddControlledProvince` puts a
  province on its end, and the history's `controller` entries go through the same setter as a capture). The original
  replays the history in passes - to year 2, to the defines' start date, and as a bookmark is chosen on to its date -
  each province by province in the order of their numbers; so at a new game of 1936 the list is in the order of the
  provinces' numbers, and at a later start the land the history gave a country after 1936 comes after the rest
  (`CProvince.ControlOrder`). At both bookmarks of 1941 Norway is the last of Germany's areas, and its theatre the last
  of Germany's three, as their first screens have them; with the provinces' numbers it was the first (**measured**;
  anybody's - a new game at either bookmark saved before the clock is started). A change of hands in a game puts the province on the end of
  its new controller's list. *Ours*: a save keeps no such order, so a loaded game's lists are in the order of the
  provinces' numbers (`docs/enhanced.md`).

**A port** is a province of the area that has an owner, a port onto the sea - which only a
province whose naval base stands on the sea has (`fleetsandair.md`, section 2) - and a naval
base above level 0. Two things are kept about an area:

| | |
| --- | --- |
| **landlocked** | not one of its provinces is a port |
| **may hold a depot** | it has a port, **or** it is the area its controller's capital is in and one of its provinces has industry |

**Areas beside it.** An area knows the areas it touches - across any edge of any of its
provinces - in the order it first meets them, going through its provinces in order and each
one's edges in order.

*Ours:* the original keeps the areas up to date as each province changes hands - taking the
province out of one, splitting what it leaves in two where it must, merging two of the new
holder's where the province joins them. This makes them all again, which comes to the same
areas; what could differ is the order of an area's provinces after a merge, and with it a tie.
**Not the same where a province's infrastructure changes in play** (not built;
`reversing/findings/FINDINGS-extrainfra.md`, section 3): the original makes its areas from scratch only as a game is
entered, and in play a building's level set by an effect only ever *joins* a province to an area, where its figure
rises past the least - a fall takes it out of none. So a province an event takes to one level or none stays in its
area until it changes hands or the game is loaded; ours is out of it at the network's next making, which is how a
loaded game of the original's has it. The worklist's *Loose ends* has it.

*Ours: the making made cheaper, the network the same* (`docs/performance.md`, section 16). A long war
makes the network whole some 280 times a game day - every change of hands outside a run of `CProvinceHands.Batch`,
and every province given back at a peace's midnight, the next province's day reading the network it left (section
18). Nothing it gives has changed, and at first none of it was kept from one making to the next but its working
arrays (what is kept since is the next paragraph):

- **Each holder's list** is gathered for the provinces an area can start from only, into one array by country, and
  sorted into its places only where they are out of the provinces' order (the order's ties fall on the number, so
  any sort gives the one order).
- **An area's neighbours** are told apart by a mark per area (`CSupplyArea.Number`, its place in the network), where
  each was looked for in the list met so far, on every edge.
- **A province's depot by asking** (section 5) is asked once for each area: the asking reads nothing of the province
  it starts from but that it has an owner and its holder, which every province of an area shares.
- **A group's depot** (section 4) is found among its capitals first: a province that is no capital is worth an
  average of terms each at most the most infrastructure and the largest port anywhere, so where a capital is worth
  more - a free country's, by its million - the first capital worth the most is the depot the walk of every province
  would keep, and the rest are not scored.
- **The working arrays** - a province's most infrastructure, its owner's capital area, a capital's holder, its
  holder's place - are kept by the game from one making to the next and cleared before each
  (`CSupplyScratch`): three of them were over the size the runtime keeps for its full collections.
- **A province's step** (section 6) is kept from one making to the next beside the version of the province's modifier
  it was worked out at, and worked out again where that has moved: a step is made of the province's modifier and its
  size alone, and the modifier's version moves on with every change to it.
- **An area is walked** going through each province's edges in place, a province's holder told by its place among the
  countries worked out once for the making, where the walk put itself back on its stack for every edge.
- **A theatre's areas** (`theatres.md`, section 12), made again with every network, are gathered from its own
  provinces and sorted by their places, where every area of the network was looked for in a set for each theatre.

The savegame tool's runs and a scratch program that digests every depot, distance, area, port, neighbour and group, and
every area the AI keeps, set the network beside the build before - the same on the base game's 1942 save and on
BlackICE's 1960 save, made whole and after hundreds of provinces handed back one by one; `SupplyNetworkTests` set a
making in the kept arrays beside one in new arrays after a run of changes of hands and of a capital.

*Ours: what the last making worked out, taken again* (`docs/performance.md`, section 30). The network is
still made whole, in the same order and with the same ties - but a making takes again what the last one worked out
where nothing it was worked out from can have moved, and works out the rest (`CSupplyScratch`, kept by the game,
never saved: a loaded game's first making is one from nothing). What each part reads, and so what makes it worked out
again:

| kept | worked out again when |
| --- | --- |
| each province's most infrastructure, and the most a province that is no capital can be worth as a depot | a road or a naval base is built anywhere - the game's count of each (`CGameState.BuiltChangesOf`), which every setting of a built level moves |
| a country's areas, each its provinces in the walk's order | the provinces an area can start from at its place among the countries are not the last making's one for one in their list's order - a province taken or lost, its roads falling to one level or rising past it, its place in the list moved - or province nought's holder has changed. The walk crosses only provinces at its own place, so those and the map's edges are all it reads |
| a group's depot that no capital decided, by its areas | its areas are not, in the same order, areas a country's kept whole took again; or what is built has moved; or any of what scoring every province reads has: which area is each area's first province's owner's capital's, whether an area may hold a depot, and for each province its holder's capital term where it is the holder's acting capital (a puppet's overlord and the faction's first member in it) and whether its owner's capital is in its own area. The provinces near each are the map's |
| a depot's distances and hops | the provinces drawing on it are not the last making's, or one of their steps has moved. The spread crosses only those provinces and reads only their steps; one whose step was never asked was out of the spread's reach through the same provinces, and is still |

The rest - ports, neighbours, groups, the AI's grouping, each province's depot - is worked out at every making. What
is not done, as it could not be made exact cheaply: a province's own area split or merged where it changes hands (the
original's way; a merge would leave its provinces in another order than a whole making's, and with it a tie in
section 4), and the AI's areas carried over (`theatres.md`, section 12) - each theatre's areas and harbours are
gathered anew from its provinces at each making, most of the carrying over, and telling which of a theatre's provinces
lie in kept areas is a walk of them all again.

Where what is kept is checked (`checkkept`), every making is made again from nothing beside it and the two are set
beside each other in everything they give - each province's depot, distance, hops and area, each area's holder,
provinces, ports, neighbours, flags, group and AI grouping, each group's depot and areas (`CSupplyDigest`) - and a
difference is thrown.

## 3. Sides and groups

`confirmed`. An account of the original, before any of it was read: "puppets are part
of their masters network, unless they are not directly reachable (overseas or no direct
country with master, even if that country is an ally). Allies keep their own networks, but ofc
supply the allied units on their territory." The reading agrees with every word of it.

**On one side** are: a country and itself; a puppet and its master; two puppets of one master.
Never the rebels. **Not** two members of a faction, and not two allies.

**May use another's ground**: a country on one side with it, or one fighting a war beside it -
both among the attackers of some war, or both among its defenders - that is not at war with it.

**A group** is started from every area that is in none yet, country by country and area by
area in the order they were found, and takes in at once every area beside it that belongs,
and every area beside those. An area with no group yet **belongs** when, with *first* the
country that holds **the area the group was started from**:

- its holder is on one side with *first*; **or**
- it is landlocked, it is not the area its holder's capital is in, and its holder may use
  *first*'s ground.

So:

- **A puppet's land that touches its master's is one group with it** - Manchukuo with Japan's
  Korea, Mongolia with the Soviet Union.
- **A puppet the master does not touch is a group of its own** - the Philippines.
- **Allies stay apart**, each with its own depot, however long their border.
- The second rule is for a pocket: a block of an ally's land with no port, away from its own
  capital, is taken into the group it lies beside.

**Who is whose puppet** is read from `history/diplomacy`: a `vassal` entry makes its `second`
the puppet of its `first` from `start_date` up to, and not on, `end_date`. An `alliance`
entry is kept the same way, for section 5. Guarantees, pacts and relations are read past.
**The dates are read only up to the start**, as the original reads them: nothing in a game already running applies a
history entry, so Mengjiang, Japan's from 12 May 1936 in the files, is so at a later bookmark's start and never in a
game begun before it. `confirmed` on the call graph, and *measured* on the reference games
(`reversing/findings/FINDINGS-bookmarks.md`, section 2.6); before that this said it as ours. A puppet made or freed
during a game - by a capitulation, a
release or a liberation (`war.md`, section 13; `rebels.md`, section 12; `politics.md`, section 11.1) -
is grouped by the rules above at once, the network being made whole each time it is asked for.

### 3.1 The AI's grouping

The original keeps a second grouping of areas, which supply does not read and the unit AI does: **the land a country and those
fighting beside it hold in one piece** (`CSupplyArea.RegionGroup`; `reversing/findings/FINDINGS-supplynetwork.md`, section 8). A
neighbouring area joins where its holder is not the rebels and is on one side with whoever holds the group's first area, or
fighting a war beside it and no enemy of it. It is the supply group without the "landlocked and away from its capital" limit on
the second arm, so at peace the two are nearly always the same. At war they are not, and an AI country's focus areas, the keep
of a theatre's divisions and everything else in `Sim/Agents` that asks "the same land" asks this one.

## 4. A group's depot

`confirmed` as read, and **watched in the original** in three cases that
turn on three of its terms (section 9); in the saves it shows only in where the supplies lie.

**A group of one area that may hold no depot has none.** Every other group - more than one
area, or one that may - scores every province of every area of it and takes the best. Of two
provinces with one score the earlier stays: the group's areas in the order they joined, each
area's provinces in the area's order.

A province's score, with infrastructure counted as 1000 for ten levels and a naval base as
1000 a level, and whole-number division:

    home  = the area the capital of the province's area's OWNER is in
            (the owner of the area's first province)
    near  = every province within two edges of this one, each once - which, for a province
            with any neighbour, includes the province itself; and sea provinces

    score = its most infrastructure
          + its naval base's level                 where its area is not home
          + for each province of near that is in an area of this group:
                that province's most infrastructure
              + THIS province's naval base's level  where that province's area is not the
                                                    area its own owner's capital is in
    score = score / (how many provinces are near + 1)

    + 2000         where the province is its controller's capital
    + 1000000      more, where that country is nobody's puppet
    + 10000000     more again, where that country is the first member of its faction - asked
                   beside the puppet's test, not inside it

- **The capital of a country that is nobody's puppet wins outright.** Nothing else comes near
  a million.
- **A puppet's capital is worth two levels of port and no more.** Manchukuo and Japan's Korea
  are one group with no free country's capital in it, and its depot is the port of Hamhung,
  not Hsinking.
- **Away from such a capital the naval base decides**: a level of port is worth as much as the
  most infrastructure a province can have, and it is counted once for the province and once
  more for every province near it. So the depot of land across the sea is its largest port,
  or the port with the most land around it.
- A province's own infrastructure counts twice, once for itself and once as one of the
  provinces near it. It is how the original's list is made, and it is kept.

**The faction leader's ten million changes no depot**: a group holds one capital of a country that is nobody's
puppet at most - all the joining rule of section 3 allows - and that capital wins by its million already. It is built
all the same (`CSupplyNetworks.CapitalTerm`), read again on the bytes: the faction's
list of members with members and its first the controller. At first it was left out for that reason; the supply check of the
Ireland game's save of 23 May 1940 says the same with it and without it.

## 5. A province's depot

`confirmed`, and **measured**.

A province with no owner, or in no area, **draws on nothing**. Any other:

- **where its area's group has a depot** - and has more than one area, or the area itself may
  hold a depot - draws on **that depot**;
- otherwise asks for one, as below, of the country that holds it.

**A province that draws on nothing counts its days out of supply**, which is what a save
writes as `out_of_supply_days` (section 18).

**Asking.** A country is asked about a province *for* a country, itself at first; the areas
already asked about are remembered, and an area is never asked about twice. With the area
the province is in, in this order, the first answer that is a province being the answer:

1. Where the area may hold no depot: each area beside it, in order, whose holder is a
   **friend** of the country asked for - that holder is asked about that area's first
   province, for itself.
2. Where the country asked for is a puppet: each area beside it that its master holds, the
   same way.
3. Where the area is the one the capital of the country asked for is in: **that capital**.
4. Where the country asked for is the country asked, and the area has a port: the province of
   the area with the most infrastructure in it and in the provinces across its edges that are
   in the area.
5. Each area beside it held by the country asked for, by a puppet of it, or by a puppet of its
   master.
6. Each area beside it held by a friend, as in 1.
7. Where the country asked for is the country asked: the area's first port. Otherwise nothing.

**A friend** is wider than "on one side": the same faction, an alliance, and a country
fighting a war beside this one that is not at war with it all count.

What that comes to:

- **The land around a capital draws on the capital** even with no industry and no port - step 3.
- **A block with no port, away from the capital, beside a friend's land draws on the friend's
  depot** - step 1 or 6. This is the other half of "allies keep their own networks": they do,
  and an ally's cut-off troops are let into them.
- **A block with no port beside nobody's draws on nothing.** **Measured:** the 17 owned
  provinces with roads enough that a save still marks as out of supply are all of this kind,
  and this gives every one - the three of the Canal Zone and the two of Panama it cuts off
  from Panama City, six islands with no naval base, six blocks on the mainland.
- Step 4 is nearly dead: an area with a port may hold a depot, so its group gave it one. It is
  reached only for an area asked about through another's asking, and may then name a province
  that is not that area's own depot. It is built as read. `likely` a slip of the original's.

## 6. How far

`confirmed`. A depot is a province that draws on itself, and it is 0 from itself. Every other
province that draws on it is as far as the nearest province beside it that draws on the same
depot, **and its own step further**:

    step = roads x size

    roads = 1   where its infrastructure is over a half
            2   over a quarter, up to a half
            3   a quarter and under
    size  = 1   where its bounding box's width and height together are under 30 pixels
            2   under 60
            3   under 90
            4   90 and over

The infrastructure is what the province has the use of - what is built, times one plus what
applies to the province and to its holder, held between a hundredth and one - and not the
most it can have. So a step is between 1 and 12, and **the cost is the province's that is
entered, whichever way it is entered from**.

- The distance is by the cheapest way, not the shortest: a province whose distance improves
  is looked at again until nothing does.
- Every edge counts, as in section 2. Only provinces that draw on the same depot are crossed.
- A province that draws on a depot no way leads to is **100000** away. None is, in any of
  the three saves.
- How many provinces the cheapest way goes through is kept beside the distance.

The daily pass goes through the provinces furthest first and lets supplies go only from a
province to one strictly further out: sections 11 and 12.

## 7. What a province can pass

`confirmed`; **measured** as far as section 9 says.

**A capital and every province that touches it pass without limit.** "Its controller's
capital, or a province with an edge to it" - the original works it out every day and a save
writes it as `capital=yes`. **Measured:** the same 402 provinces on 1 and 8 January and the
same 400 on 20 April.

Any other province, in a day:

    level    = its infrastructure in levels, 10 at the full        from the infrastructure it has
                                                                    the use of, as in section 6
    worth    = level x level                                        never less than 1
    worth    = worth x INFRA_THROUGHPUT_IMPACT                      4
    worth    = worth x OWNED_AND_CONTROLLED_THROUGHPUT_CAP_BONUS    2, where its owner holds it
    capacity = worth x (1 + its holder's supply_throughput modifier
                          + its holder's technology's supply_throughput)

Ten levels on a country's own ground pass 800 a day and five pass 200; five on occupied
ground pass 100.

## 8. What a load loses

`confirmed`, and **measured**: the save has fuel asked for along a line of provinces out of
Moscow as 5.250, 5.200, 5.150, 5.100, 5.050, 5.000.

**It is an amount and not a share**: so many units of supplies, and as many of fuel, whatever
the size of the load. A province asks for it on top of what it wants and it is taken off what
arrives (section 12). On arriving in a province, a load loses

    tax  = SUPPLY_TAX                                               0.1
    tax  = tax / 2                                                  where its owner holds it
    tax  = tax x (1 + mud + partisans)
    tax  = tax + its holder's technology's supply_transfer_cost     negative in the files
    never less than nothing

    mud       = muddyness x MUDDYNESSSUPPLYTAXMODIFIER (0.25)       not on frozen ground (in an enhanced game with
                                                                    OPENHOI_FROZEN_GROUND_AT, frozen to that share)
                                                                    in an enhanced game with OPENHOI_MUD_ROADS_FROM,
                                                                    less the roads' share (weather.md, section 1a)
    partisans = PARTISAN_EFFECT_ON_SUPPLY_TAX (0.1) x the province's local_partisan_support
                x (1 - suppression, held between 0 and 1)           only where its holder is
                                                                    at war with its owner

~~*Ours:* suppression is not built and counts as none, so the partisans take their whole share.~~ **The suppression is
built** (`confirmed`, `SupplyLoss` read on the listing): the province's own figure, the suppression in
and around it its last day made (`revolt.md`, section 2) - so a new game's first day and a loaded game's first day read
nought - held between 0 and 1. Each product is truncated in turn: the partisans' share is
`PARTISAN_EFFECT_ON_SUPPLY_TAX x local_partisan_support`, then times `1 - suppression`, then added to the multiplier.
*Measured*, with no save to set the loss beside - none keeps it: the first screen's supply need (section 11 and
`FINDINGS-laterstart.md` section 18) is Germany's 12.288 at 1936 as before, 59.371 at 1941.6.22 where it was 64.716,
and 77.882 at 1941.12.11 where it was 129.496, its divisions deep in the Soviet Union standing on ground its garrisons
suppress; with it every brigade's strength of the 1941.12.11 start save is ours, 5513 of 5513 where 5505 were, and
Germany's fuel used there the save's to the thousandth.
~~There is no weather yet, so the mud is nothing.~~ The mud is the province's own (`weather.md`).

## 9. Checked against savegames

`OpenHOI3.SaveCheck supply <install> <savegame>` makes the network from the install with the
save's own owners, controllers and capitals, and sets it against what the save says. A save
does not write a province's depot; it writes three things the network decides.

| | 1 January | 8 January | 20 April |
| --- | --- | --- | --- |
| provinces the save marks out of supply, and ours that draw on nothing | 4400 and the same 4400 | the same | the same |
| provinces the save marks `capital`, and ours that are a capital or beside one | 402 and the same 402 | the same | 400 and the same 400 |
| provinces that passed more in the day than section 7 lets them | none of 2561 | none of 2528 | none of 2363 |
| convoys carrying supplies that do not run between land on the sender's capital and land on another depot | none of 261 | none of 232 | none of 109 |
| networks of more than one province where the most supplies lie at our depot | 104 of 113 | 107 of 115 | 110 of 121 |

The first two rows are sections 2, 3 and 5 province for province. The third is a bound and
not a match: nothing in these saves is at its limit. The fourth says no convoy runs inside
one of our networks - which a wrong grouping would make happen. **The fifth is all a save
has on which province a group's depot is**: where it is not the depot, the most supplies lie
at another port of the same network or where the garrison stands, a little ahead of the depot.

**And the original was watched picking a depot**, which is the one
thing the saves could not show. To see whether Manchukuo's depot at Hamhung matched the
running game, countries were released out of Japan's Korea and looked at:

- At the start Manchukuo exists and is supplied from Hamhung.
- With only North Korea released, the depot changes to Pusan for Manchukuo and North Korea.
- With South Korea released as well, they all switch to their own capital, even though Japan
  still has a port in Dairen.
- **But** after the game runs a few days, the puppets and Dairen all switch to Pyongyang.

`OpenHOI3.SaveCheck supply <install> <savegame> release=PRK:JAP release=KOR:JAP` does the
same here - a country is given every province it has a core on that its master owns and
holds, and made its puppet - and section 4 gives **each of the three settled states seen**:

| | seen in the original | ours |
| --- | --- | --- |
| as the game starts | Manchukuo on Hamhung | Manchukuo and Japan's Korea on Hamhung |
| North Korea released | Manchukuo and North Korea on Pusan | Manchukuo, North Korea and what is left of Japan's Korea on Pusan |
| both released, some days on | the puppets and Dalian on P'yongyang | Manchukuo, both Koreas and Dalian on P'yongyang |

That is three of the score's terms seen at work: Hamhung stops being the depot the day it is
in its own country's home, **because a port at home counts for nothing**; Pusan, four levels
of port on land that is not Japan's home, **beats two puppets' capitals**; and with no such
port left **a capital wins**, the best built of three.

**The days in between are not ours.** With `:free` after a release the country is given its
land and left nobody's puppet, and then each Korea draws on its own capital and Manchukuo
and Dalian on Hsinking - what was seen "even though Japan still has a port in Dalian". So in
the original the areas are grouped again when the land changes hands, **before** the new
country is its master's puppet, and not again until something else calls for it some days
later. `inferred`: it fits what was seen and it was not read. **It also foretold something the
account had not said**: that with North Korea alone released the move to Pusan would not come at
once either. Asked, the answer was "Only after a few days." *Ours:* the network is made whole
whenever it is asked for, so here a released puppet is in its master's group at once -
**kept so on purpose**, by decision: `docs/compatibility.md`,
entry 9.

On the first day there are 260 areas in 248 groups and 234 depots. Germany's land draws on
Berlin and East Prussia's on Königsberg; the Soviet Union's and Mongolia's on Moscow;
Manchukuo's and Japan's Korea on Hamhung, the best port of a group with no capital of a free
country in it; the Philippines on Manila.

## 10. What the areas changed elsewhere

Three rules written before this asked "is this province joined to the capital?" and each
answered with a guess. **They now ask section 2**, through one routine:

- **Home production** (`resources.md`): a province's resources reach the stockpile on their
  own when it is in the capital's area. **Measured:** Australia's and Canada's metal, which
  were 1.1 and 5.5 a day over the save's, now agree - 78 of 78 countries, from 76. Both have
  mines behind land with one level of infrastructure.
- **`overseas`** (`modifiers.md`, section 2): a province is overseas when it is in another
  area than its controller's capital and on another continent. Nothing in the start-date
  check moved.
- **Placing a unit** (`buildqueue.md`, section 7): a finished unit goes in the capital's
  area, which is land the country *holds* - the guess had been land it owns and holds.

## 11. A day's pass: when, and in what order

`confirmed`. **Once a day, before any country's own day.** So a day runs: supplies are carried;
then, country by country, each unit loses its rotated men and draws (`upkeep.md`, sections 2
and 3) and the country makes its supplies and fuel; and what was made is carried tomorrow.

Before the pass every country's counts of the day start from nothing: what its ground's units
asked for, **its usage**, what it made away from its capital, what came back, and what it paid
and was paid for friends' units.

**What its ground's units asked for** (the original's `unit_demand`, which the supply slider's need
is made from, `upkeep.md` section 8) is added to by every unit's draw, whatever it was given
(section 13), by every finished unit waiting to be placed, and then - `confirmed`, read
(`reversing/findings/FINDINGS-laterstart.md`, section 18) - by **the carriage**: in the country's own
day, straight after its units and its waiting units have drawn, every province it controls

    with a unit in it, anybody's,
    or, with none, a naval base built and nothing of supplies passed through it today,

adds its hops to its depot (section 6) times what a load loses crossing it (section 8). Nothing else
writes it, and **entering a game does not**: a new game's first screen shows the second day's, and a
loaded game none until its first midnight, since no save keeps it (`upkeep.md`, section 8). *Built*
(`CSupplyCarriage`), and not set beside anything - no save keeps the figure; it moved no share of the
four start saves' first screens but made the writer's `distribution` the save's for 7 more countries at
1936 (`write ... new`, 67 written otherwise where 74). At first there was no carriage, and an
estimate of the units' daily use was laid over the second day's as a game was entered.

**The usage is one pool, the original's `usage`** (`reversing/findings/FINDINGS-supplypass.md`,
sections 2 to 4): cleared here, at the head of the day, it takes **what the provinces beside a
capital take out of it** in the pass (section 12) and **what a unit standing in the capital is
given** (section 13), and then, in the country's own day, what its industry is charged
(`production.md`). So the supplies and fuel that leave the stockpile for the network are in it,
and with them in the day's expense - the Lua's `GetDailyExpense` and `GetDailyBalance` (`lua.md`,
section 4.2), the top bar's colour and ledger (`topbar.md`, sections 2 and 14), the production
screen's bracket (`productionscreen.md`, section 2) - and in a save's `usage`. Nothing else is
kept of them. A new game's first screen shows the second day's usage, and a loaded game the
save's: entering a game puts nothing into it. **Measured**, `firstdays` with a new game's two days
run: the 1936 start save's `usage` supplies for Germany 92.666, Britain 75.262 and Ireland 0.300,
the save's each, and `write ... new` 52 of 70 countries' `usage` supplies the save's (the rest
not chased: the network's own differences, section 17, reach the capital's takes); at 1941.12.11 Britain's 178.246 to the
save's 178.293 and Germany's 775.131 to 697.444. At first this project kept the capital's
takes in a pool of its own, left them out of the expense and the save, and put an estimate of the
units' daily use in their place as a game was entered.

**Measured once, before the pass**, for every province of land somebody holds:

- what it can pass (section 7) and what a load loses on arriving (section 8);
- **what its units ask for**: the supplies and the fuel of `upkeep.md`, section 1, added up over
  the land units standing in it whose owner holds it or is not at war with its holder - neither
  being the rebels - over the wings based there, and over the fleets whose port it is,
  **wherever they are**. Fuel is counted whether or not anything moves. An air group aboard a
  carrier is counted nowhere.

**The provinces are taken furthest from their depots first.** Provinces equally far come in
no chosen order: in the order the original's sort happens to leave them in, which decides who
takes first from a province with too little. So the sort is done here as the original's is
done, step for step, on the provinces by number, the sea and number 0 with them. It is the
sort of the original's C runtime: a run of eight or fewer has its last picked out again and
again; a longer one is split about the middle one of its first, middle and last.

## 12. The pass

`confirmed`, and **measured** (section 17). A province holds supplies for `SUPPLYPOOL_DAYS` of
what its units ask for: 15 in Their Finest Hour. "Nearer" below is always a province across one
of this one's edges that **draws on the same depot and is strictly nearer it**. Supplies and
fuel are worked side by side, the same way but for one thing, and never mixed.

**First**, every province's figures of today become yesterday's and today's start from nothing:
what was asked of it, and what passed through it.

**Then, the furthest first**, each province. A capital only notes what it holds: a stockpile is
where supplies come from. Any other:

    need   = what its units ask for                             section 11
             taken for 1 where it is under that and the province holds under 5
    want   = 15 x need - what it holds                          never under nothing,
                                                                never over 2 x need
    asked  = want + everything the provinces behind it asked of it
    nothing asked: the province is done

    asked  = asked + the loss                                   section 8

1. **It takes goods** from each nearer province in the order of its edges, until it has what
   it asked for:

       offered = what that province held WHEN THE PASS LAST CAME TO IT
                 never more than it can pass in a day, never more than it holds now
       where yesterday that province passed less than was asked of it:
           offered = offered x (asked / what was asked of it yesterday)     at most all

   What is taken counts as asked of that province and as passed by it, and arrives **less the
   loss**. Taken out of a province that is its controller's acting capital, it is taken out of
   that country's stockpile and **counted in its usage** (section 11).
2. **What it still wants is asked** of the nearer provinces in equal shares, each as far as it
   has room to pass more today.
3. **What is left after that** is asked of them one after another, each up to all it can pass
   in a day.

Steps 2 and 3 move a demand and no goods. Then it notes what it holds.

Four things in that are worth saying twice:

- **Goods move one province a day.** A province is visited before the one it takes from, so
  what it is offered is what that one held yesterday. Nothing but a capital hands on the same
  day what it was given.
- **Demand moves the whole way in a day.** By the time the pass reaches a depot's neighbours
  every want in the network has been passed in to them.
- **A province asks for two days' worth at most**, so one that is empty is fifteen days in
  filling, and a province nothing was asked of today is not noted, and offers tomorrow what it
  held when it last was.
- **The original's oddities are kept**, because who goes short on a full road is decided by
  nothing else: for fuel the test "was more asked of it than it passed" looks at today where
  for supplies it looks at yesterday; a share cut by one province's room stays cut for the
  provinces after it; and a province already asked for more than it can pass throws the
  difference back on the asker, who then asks it of the next.

**Last, the nearest first**, each province that is no depot's capital. One empty of both, and
one holding less of both than was asked of it, keeps what it has. Otherwise

    spare = what it holds - (what was asked of it today + 15 x what its units ask for)

and **all of it goes to the first nearer province in the order of its edges**, with no limit.
The nearer were visited first, so **what is spare moves one province a day** too. At a depot
that is no capital it goes home over the sea (section 15).

**A capital that draws on another's depot is drained by this**: its stockpile is "spare" beyond
its own garrison's fifteen days, and goes inward a province a day. **Measured:** Manchukuo's
capital, which draws on Japan's Hamhung, holds 7.8 supplies two days in, where a stockpile
starts with ninety days of what all its units use.

### 12.1 A narrow road in a long war: the stockpile parked in the provinces

`confirmed` off the bytes (the second step's share is taken off what is wanted with its sign,
`reversing/findings/FINDINGS-supplypass.md`, section 3), and **measured** in the original's own
saves. Two of the rules above together **empty a stockpile into its provinces** once the demand
behind a road is more than the road can pass:

- **a province asked for more than it can pass throws the difference back** on each asker, once
  for itself and once more for every nearer province after it, the share staying cut - and the
  asker asks all of that again, one nearer province after another, up to all each can pass. So
  demand grows on its way in, and the provinces beside a capital, which pass without limit, take
  it all;
- **each province keeps what was asked of it**, and sends inward only what it holds beyond that
  and its own fifteen days. So every province on the way in keeps the swollen demand behind it
  as goods.

Nothing is lost - the stockpile and the provinces together hold what they did, less what the
units eat - but it lies in the provinces nearest the capital, and **the stockpile, which the
units in the capital, a friend's payments, trade and a new unit's days are paid out of, runs
dry**. It goes up and down by thousands from one day to the next as the throwing back comes
and goes. A test sets it out on six provinces: 30.20 asked where 22.10 is wanted.

**Measured, in the original's own game** - the reference Ireland game from 1936: Japan's
provinces held 6,026 supplies in July 1937, 27,713 that December, 65,844 in September 1939 and
**112,729 in May 1940, with 527 in its stockpile**, one province 60,414; in September 1939 forty
of Japan's provinces were asked for up to eight times what they can pass. Britain's network at
the 1941.6.22 bookmark's save has 97 such provinces. Germany's has none in any save of that game
and holds over 30,000 throughout: its road east was wide enough for what was asked of it.

**Here**, as a look (`OpenHOI3.SaveCheck supplyledger`, which tells a country's stockpile, its
provinces' supplies and the day's ledgers each midnight): at the 1941.12.11 bookmark Germany's
eastern armies stand 30 to 39 provinces out, behind occupied Polish provinces that pass 473 a
day; within two days they are asked for more, and **Germany's stockpile goes from 29,674 to
1,996 by 31 December while its provinces go from 29,571 to 66,676**, Berlin asked for up to
8,887 in a day. Loaded from the original's own save of that bookmark the game does the same,
from 26 December. At the 1939.9.1 and 1941.6.22 bookmarks Germany holds - 27,867 on 10 October
1939, 25,048 on 21 July 1941 - and Japan empties as the original's did: 9,076 to 3,698 by 10
October 1939 and 11,742 to 53 by 21 July 1941. **Whether the original's own Germany does so
from the 1941.12.11 bookmark was not seen**: only its first hour is saved. It is the original's
rule and is kept (`docs/enhanced.md`, *Economy and production*).

## 13. What a unit draws

`confirmed`. Once a day, after its men are rotated (`upkeep.md`, section 3).

**Where.** An army on the province it stands in. A wing and a fleet on the province they are
based in, wherever they are; an air group aboard a carrier on its fleet's port; a land unit aboard a fleet or an air
unit on its carrier's base (`transport.md`, sections 5 and 13.3). A unit that is
nowhere yet - finished and not placed - on its country's capital.

**Whose depot.** Where the depot that province draws on is held by a country that is **no
friend** of the unit's (section 5), the unit is given nothing. Where it is held by a friend,
the unit's country **pays the friend** for what the unit asks: out of its stockpile into the
friend's,

    price = 1 + 0.25 x (1 - what the province holds / (15 x what its units ask for))

of supplies and of fuel apart - so a quarter over on an empty province and a little under on a
full one. What is paid is the friend's to supply: it counts as asked for by the friend's units.
**A government in exile pays nothing**: its unit draws as on its own side's depot, and what it asks
is counted as asked by the province's holder (`reversing/findings/FINDINGS-supplypass.md`, section 4;
`war.md`, section 14). At first an exile paid, and at a new game's filling of the provinces,
which puts each stockpile back after every pass, the exiles' payments piled up in London - 2,000
supplies too many at 1941.6.22 once the exiles had any to pay with.

**Ground that draws on nothing is paid for, into nowhere** (`confirmed`, read in
`reversing/findings/FINDINGS-supplypass.md`, section 4): its depot is province 0, which the null country holds, and the
friend test's first arm - the other's overlord is this country - holds between the null country and **every country
with no overlord**, both ids being nought. So such a country's unit there pays as on a friend's depot, a quarter over on
an empty province: the payment is counted as **traded away** - which the supply share's need adds (`upkeep.md`, section
8) - and leaves its stockpile for the null country's, and nothing of it is counted as its units' own ask. A puppet,
whose overlord is somebody, pays nothing and draws as on its own ground. The province's pool gives the unit what it
holds either way, the depot test that follows being only for a real depot. *Measured* at BlackICE's start, where
Shanxi's government sits in China's Beiping through the two days and its land draws on nothing: Shanxi pays 1.701
supplies and 0.065 fuel and ends with no supplies, all three the save's, where it had paid nothing and kept 3.944; the
province-less network of the supply pass agrees in 665 of its 665 provinces, 659 before. A fault of the original's,
kept (`docs/enhanced.md`).

**How much.** The province holds what it holds:

    where it holds less than its units ask for:
        the unit's share = what it holds x (what the unit asks / what all its units ask)
    given     = the least of that and what the unit asks
    received  = given / asked                                    kept by the unit until it next draws

What a unit standing in the holder's acting capital is given - its fuel only where it burns it, below - is counted in
the holder's **usage** (section 11). A capital counts no need of its own, so a unit in one is given what it asks while there is any. **Where its pool has
gone below nought** - a capital's pool is its country's stockpile, charged whatever it holds during the day - the need
of nought makes the share's division the original's fixed-point division by nought, which answers -1: the unit's share
is the pool's size over a thousand, truncated, so it gets nearly nothing, and nothing fails. Read after the
headless run met it as a division by zero on 29 April 1938 (`FINDINGS-supplypass.md`, section 4).

- What a unit asks is counted for **the country that holds the ground**, friend's payment
  aside: it is that country's supply share that has to make it (`upkeep.md`, section 8).
- **Fuel is given the same way but burnt only by a unit that is moving, and by a fleet that is
  not in its own port.** A unit standing still is told how much it would have had and the
  province keeps it. So a province holds fifteen days of fuel for the tanks standing in it.
- A fleet ordered to another port is seen to out of its country's capital on the way.

**A unit on loan to another country is billed to its lender**: the lender is the one that pays a
friend's depot, so a Romanian division lent to Germany pays Germany for what it draws on a
German depot (`expeditions.md`, section 4). Built with the expeditions; and an
order of battle's `expeditionary_owner` line makes its unit lent, so the 1941 bookmarks' lent
divisions are paid for - **measured** at 1941.12.11, Canada pays 11.872 supplies where the save
has 11.886 and Hungary 12.103 where it has 11.588, both nothing before. In the original's Arcade game mode every unit
draws on its country's stockpile and none of this runs (section 19).

## 14. What a unit brings

`confirmed`. **A land unit entering a land province takes fifteen days of what it uses with
it**, supplies and fuel, out of the province it is leaving - as much of that as the province
has. Coming off the sea, or out of nowhere - a unit just placed - it takes them out of its
country's stockpile; but in a game under way a unit from nowhere on ground **another owns and
it holds** takes from that ground's depot, and on ground it neither owns nor holds it comes with
nothing. On ground it owns it takes from the stockpile whoever holds it. **Corrected**
off the listing of `CUnit::CarrySupplies` (`reversing/findings/FINDINGS-supplypass.md`,
section 5): the owner is tested first, and the depot is the one of ground held and not owned -
this said the other way round before that.

**Every land unit put in a province from nowhere brings its days**, because the original puts it
there the way a marching unit enters one, before its province is written: a unit placed from the
deploy menu, **a new theatre headquarters** the AI makes (`theatres.md`, section 10), **a new
command over a unit** (`agents.md`, section 4.4; `attaching.md`) and **a rebel army** as it rises
(`rebels.md`) - all read. What it uses is worked out with no commander's reach coming
down to it, the unit being nowhere yet. **Measured:** a new headquarters of a fifth of an
`hq_brigade` brings fifteen days of 0.134 - **2.010 supplies** - and that is what a country given
one in a new game's first hour has less in its stockpile on the first screen (1.800, 1.335 and
1.140 where a law or a minister cuts what units use, and twice for a country given two): with it,
27 more of the 1936 start save's countries have its supplies to the thousandth, and 16, 17 and 20
more of the three later starts' (`bookmarks.md`, section 3.1).

That, and not the network, is what feeds an army that has walked beyond its supply lines: it
eats what it carried, for a fortnight, and then it starves.

**A unit put ashore off a fleet brings its days twice** - into the province it is leaving, which
is the sea, and again into the land it enters (`transport.md`, section 4).
**A unit dropped from the air brings `PARASUPPLYPOOL_DAYS`** (7) days of what it uses into the province it is dropped
in (`transport.md`, section 13.4).

## 15. Where supplies are made, and the sea

**They are made where the factories are.** `confirmed`, and **measured**. A day's supplies
(`production.md`, section 4) and a day's fuel (`ic.md`, section 4) are shared out among the
provinces the country owns, holds and has a core on in its capital's area (section 2):

    share = the province's IC x (1 + its LOCAL_IC) / the IC of all of them     cut to a thousandth
    part  = share x what was made

into each province's own pool. The capital's part, and what the cutting leaves over, is in the
stockpile at once; **the rest reaches it by the last step of the pass, a province a day**. What
was made away from the capital counts as made and as gone.

**It is the land joined to the capital that shares, and land cut off from it gets nothing.**
A province in another area than the capital's is not on the list: its industry still counts
towards its country's IC, and the supplies that IC pays for are made in the provinces that are
left. This is the other way about from resources, which reach the stockpile on their own from
the capital's area and lie where they are dug in land cut off from it (`resources.md`).

**Measured:** Canada made 29.923 supplies and 9.000 fuel on the day of the save, and every
province with industry holds 1.137 and 0.342 for each level - and 3.441 and 1.035 where it has
three, which is 0.115 of each and not three twenty-sixths. Germany made 283.840 and 110.000:
Rostock, two levels of industry and no unit, holds 4.257 and 1.650, which is 0.015 of each -
two of **133**, where Germany holds 139 levels. The six left out are Königsberg's, beyond the
Polish corridor; and Königsberg's pool has 12.100 energy lying in it, which no province joined
to Berlin has. A week on, 582 provinces with no industry hold supplies nothing was asked of:
parcels on their way in.

**The sea.** A depot that is no capital - Königsberg, Hamhung, every colony's port - is reached
by convoy: into the harbours of its block and not to the depot itself, several to a block, as
much as the harbours, the ships and the room there allow. What a harbour holds over its days
goes inland by the pass's third phase, and what such a depot holds spare goes home only as far
as the convoys that end at it carry (section 12). All of it is in `convoys.md`. At first
the sea was stood in for, with no ships and no limit.

## 16. A new game

`confirmed`, and **measured**. The original does three things before a game's first hour:

1. **a day**, on provinces that hold nothing: every unit outside a capital goes hungry, and
   the day's supplies and fuel are made at the factories;
2. **the filling**: the pass of section 12 run as many times as the furthest province is far
   from its depot - never counted as more than 500 - **and twice more**, every unit drawing
   after each, and **each time every stockpile that is its own depot is put back as it was**.
   So the provinces are filled for nothing. A unit all of that has left with nothing is then
   given its fifteen days out of its stockpile (section 14);
3. **another day**.

Two things follow from the order, and both show in a save:

- **What the first day made away from the capitals is lost.** It is on its way in while the
  stockpiles are being put back. **Measured:** Canada's provinces hold 689.310 fuel two days
  in - the 581.580 it began with, 96.930 the filling put in Halifax, two days' refining at
  9.000, less 7.200, which is one day's refining outside Ottawa.
- **A stockpile that draws on another's depot is not put back**, and is drained during the
  filling as on any day (section 12).

**The convoys are part of it.** The first are made at the end of the first day, and during the
filling a supply convoy sails on every pass; on the filling's second pass each country's
convoys are looked at again, it is given its free transports, and the ships are shared out
(`convoys.md`, sections 3 and 11). So the harbours across the sea are filled for nothing as
well.

*Ours:* **all three are done when a new game is made**, and in that order:
`CTick.RunFirstDays`, with a month's pass and an hour's after them as the original has
(`tick.md`, section 6). At first only the filling was, with the part of the two days that
bears on the sea done by hand around it. The filling takes about two seconds: 251 passes on
the first day of 1936, where the furthest province is 249 from its depot.

## 17. The pass, checked against a savegame

`OpenHOI3.SaveCheck supplypass <install> <start-date savegame>` makes the units as the save
has them, gives each country the save's laws, ministers and technology, the manpower and the
build queue a new game makes of those, the save's mud, and a share of IC that makes the
supplies the save says it made; then runs the game's own first days (`tick.md`, section 6) -
a day, the filling, a day and what follows them - and sets every province's supplies and fuel beside
the save's: what lies there, what was asked of it today and yesterday, what passed through it
today and yesterday.

| | |
| --- | --- |
| networks where every province agrees in every figure | **184 of 234** - Germany's 245 provinces, Nanjing's 285, Sweden's 210, Turkey's 195, Helsinki's 153, Italy's 144, Norway's 108, the Philippines' 85, Persia's 84. It was 124 before the convoys - 45 networks across the sea came right with them - and 171 before what leaders do to a unit's use (`leaders.md`, section 8) |
| Canada's | everything but what its guessed share of IC makes: a line of twenty provinces from Ottawa to Halifax, each asked 0.050 more than the one behind it and each holding one day's load in passing |
| provinces where the supplies lying there are something, here or in the save | 1303 of 3557 the same to the thousandth, 1780 within a fiftieth (712 and 1227 before the leaders) |
| the same for fuel | 568 of 694 |
| the convoys | all 261 of the save's, way for way and ship for ship (`convoys.md`, section 12) |
| Germany's stockpile, followed on | 8494 on the fifth day and 8774 on the eighth; the later saves have 8493 and 8758 |
| every country, as the days left it | `countries` after the save: `tick.md`, section 6 |

**What differs is what goes in and not the pass**: where a whole country's units, laws and
production are the save's, its whole network agrees. Two things are not the save's here, and a
third was at first.

- ~~**Leaders.** The original has given most units one, and a leader changes what a unit uses
  (`upkeep.md`, section 1).~~ Built: units have the same leaders here and the same use of
  them (`leaders.md`, section 8), and Germany's network, a few hundredths out everywhere
  before, agrees province for province. Moscow's does not. Its units' use was the Comintern's
  modifier, which now reaches its members (`factions.md`, section 1) and makes the
  capital's garrison the save's; the network still differs, for a reason not found.
- **Units on the move.** The original's AI has some: fuel is asked for in 144 provinces where
  nothing here burns any.
- **The share of IC the supplies were made with.** The AI moves it after the day is run, so
  it is guessed from what the save says was made, and for 25 of 101 countries no share makes
  exactly that.

Run it after touching `lib/OpenHOI3.Sim/Supply` or `lib/OpenHOI3.Sim/Convoys`.
`network=<depot's number>` after the save prints one network province by province,
`country=<tag>` one country's day, `days=<n>` with it follows the country on, and
`convoys=<tag>` lists every convoy of one country that is not the save's.

## 18. Days out of supply, and `on_encirclement`

Built (`Sim/Supply/COutOfSupplyDays`; `reversing/findings/FINDINGS-supplynetwork.md`, section 5;
`FINDINGS-eventfire.md`, section 1.6). **Each province counts the days in a row it has drawn on no depot**: wherever the
original gives a province its depot, the count goes up by one where it draws on none and to nought where it draws on
one. A province nobody owns draws on none, so the sea counts every day from the start. That happens [exe]:

- **in the province's own day**, after its revolt step and before the return of occupied land;
- **on a change of its controller** - here at the end of the hour the change came in, from the network the hour left,
  so that none is waiting between hours, where the original counts at the change (*ours*);
- **once for every province as a game is entered**, before a new game's days and after a load's reading - after a load
  every province, none of the save's depots being kept, so a loaded count is one more than the save's;
- **once a day on the one province farthest from its depot, where that is over 500** - in the day's supply pass,
  after the sort farthest first (section 11) and before the provinces' own days - and **not built, by decision**
  ("Don't build it, document it"). Read on the bytes: the farthest province's distance, held to
  500 as the pass's greatest, and over 500 the province given its depot again [exe].

  What it can do hangs on the original's piece-by-piece labels. A province's distance starts at 100,000 where it
  carries a depot's label and at nought where it carries none, so the province sorted first always carries one; given
  its depot again it draws on one and its count stays nought, which its own day gives it anyway. **The one case it
  shows is a label gone stale**: a group whose depot is nought leaves its provinces' labels as they were (the end of
  `PickDepot`, section 4), so on a pocket's first day one of its provinces can sort first, be given no depot and be
  counted, and then be counted again in its own day - two that day where its neighbours have one, and one ahead of
  them while it is cut off. Its `on_encirclement`, which wants exactly 1, is then not fired.

  *Ours*: the network here is made whole each time (section 2), so no label goes stale - a province with no depot is
  at nought and the first one sorted has a depot - and the call would do nothing at all. Building it would take the
  original's labels as state of their own. Nothing reads what it moves: no script of Their Finest Hour's or BlackICE's
  asks `out_of_supply_days`, Their Finest Hour's `on_encirclement` names no event and BlackICE's is empty, so the one
  difference is one province's count in a save.

**A new game's history counts one day for every change of controller it makes**, as the controller setter gives the
province a depot and none is there yet - the first controller it is given included, a line naming the controller it
has already not counting, and every pass of the replay alike (the loader's `TakeControl`): so as a game is made, land
the history gave one controller is counted twice and the sea once, before the two days - which gives the 1936 start
save's every figure, **3,547 provinces at 3 and 853 at 4** (`OpenHOI3.SaveCheck write ... new ...`, 2026-11-14;
*measured*, the history's call itself not read). Seven days on they are 9 and 10, as a save of the German week at 7 January
22:00 has them - a day adding one to each, whatever the game. **A later start shows it is a count of changes**: land out of supply stands at three and one for each
change the history made by the date - Norway's Karesuando, Norway's and then Germany's on 1941.6.22, at 5; Kovdor,
Finland's, the Soviet Union's and Finland's again by 1941.12.11, at 6; Gallabat, Britain's, Italy's, Britain's and
Italy's by 1941.6.22, at 7 - and a province named in two files counts the changes of both. The count is the save's in
every province of all seven later start saves since 2026-11-16, when the hour's handing over of land in no area
(`war.md`, section 11) gave Cyp and Wadi al Hamim at 1941.12.11, and the provinces like them at 1943 and 1944, the
saves' controllers. It differed in 6 provinces at 1939, 139 at 1941.6.22 and 152 at 1941.12.11 (2026-11-15).

**`on_encirclement`** [exe] fires in the province's day where the count is exactly 1 and the province's area has no
working port: one draw of the game's generator seeds a scope of the province and no country, so its owner answers,
the draw made whether or not the on_action has an event (`events.md`, section 8). So **land cut off by others' gains
fires it on its first day, and land taken into a pocket does not** - counted at its capture, it is past 1 by its day.
**In Their Finest Hour it fires nothing**: its 33 ids, 6501 and on, are no event of the install's
(`OpenHOI3.SaveCheck script` lists them), and the original passes them over; a mod that gives it events has them fire.

**An enhanced game has the same test under another name, each week and for the holder**, and one for a province surrounded,
port or no port: `events.md`, section 8.2.

**The condition `out_of_supply_days = N`** [exe] holds where the scope's province has been out of supply for strictly
more than N days; a scope with no province is false. A save writes the count where it is above nought, after the
weather and the last convoy attack (`savegame.md`).

## 19. The Arcade game mode

Built. `confirmed`, from `reversing/findings/FINDINGS-frontend.md`, D.2, which lists every place the original asks the
game mode in a running game - sixteen, in twelve routines, **all of them supply** - and
`reversing/findings/FINDINGS-unitdaily.md`, section 3, for the draw. **Measured** against the original: what its own
new game in Arcade holds is written down at the section's end (*Measured*), with how anybody finds it again and the
check that sets a game of ours beside it with no savegame.

**Where the mode comes from**: the lobby's Game Mode row, Normal or Arcade (`frontend.md`, section 4), or a save's
`gameplaysettings` (`savegame.md`); 0 Normal, 1 Arcade, and asked everywhere as "above nought" [exe]. It is the
game's, one for every country, and fixed from Play on. `CGamePlaySettings.IsArcade`. **Nothing in a mod's files reaches
any of what follows** - no define, no modifier, no script key: all of it is [exe].

**In Arcade every unit draws on its country's stockpile, and the network carries nothing.** What changes, place by
place:

| | a Normal game | Arcade [exe] |
| --- | --- | --- |
| **a unit's draw** (section 13) | on the province it stands in, its depot's holder a friend, a friend paid | on the stockpile of its country - its lender's where it is lent - wherever it is; nobody is paid and nobody's ground matters |
| **what was made** (section 15) | where the factories are, a province a day on its way in | all of it in the stockpile at once, supplies and fuel alike |
| **the day's pass** (sections 11, 12) | measured, ordered and carried | none: nothing is measured, no province's day is begun, nothing moves |
| **supply convoys** (`convoys.md`, section 7) | made and unmade by need | none made; every one four days old is taken away, its ships back with the country, whatever it serves |
| **the convoy dialog** (`convoywindows.md`) | `create_supply` where a port could take one | `create_supply` greyed |
| **a country's usage** of supplies and fuel | what the pass took out of its capital, and what units standing in it were given | what its units use, added up (below) |
| **a new game's filling** (section 16) | the pass as often as the furthest province is far, and twice more | one round with no pass, and no second round (below) |
| **the Supply map mode's button** (`minimap.md`, section 4) | pressed as any other | greyed, each frame |
| **the unit panel's "supplied from"** (`unitpanel.md`, section 4) | the depot its province draws on | its country's acting capital |
| **the land agent's attack** (`moving.md`, section 11) | a front province weighs by how near the depot it is | every front province weighs a flat 100 |

**The draw.** `payer` is the unit's lender, else its owner; the stockpile is `payer`'s (`stockpile.md`, section 1: the
pool of the province its government sits in, a government in exile's own).

    if the unit asks for supplies:
        taken = the lesser of what it asks and what the stockpile holds
        stockpile -= taken;  payer's units' demand += what it asked
        supplies received = taken x 1000 / asked
    if the unit is moving, or is a fleet out of its own port, and asks for fuel:
        the same for fuel

- **A unit that asks for nothing keeps the figure it had**, where the Normal draw writes a whole.
- **A unit that burns no fuel today is not asked and keeps its fuel figure** - so an army that ran dry on the march
  shows dry until it marches again, where a Normal game tells a standing unit what it would have had.
- **Nothing is booked as usage by the draw**, and nothing as traded: the units' demand is the one count it adds to. So
  the supply slider's need (`upkeep.md`, section 8) is what the units asked for - **and the carriage with it**: the hops
  times the loss of every held province with a unit in it are still added to the demand each day (section 11), the
  routine that adds them not asking the mode, though nothing is carried.
- **"The lesser" has no floor**: of a stockpile below nought the unit is given that - a figure below nought - and the
  stockpile is brought to nought by it. Built so.

`CSupplyDraw.DrawOnStockpile`.

**The usage.** In the original's daily rebuild of who stands where - at the head of the day, before any country's own,
and again wherever that rebuild runs for a country: a province changing hands, a loaded game entered (*ours*, below:
not at a load) - a country's usage is set to nothing, **all seven goods**, and for each of its units what it uses of supplies and of fuel is added,
where above nought: what it uses with its leaders counted, **not what it was given, and the fuel of a unit standing
still with the rest**. So in Arcade the top bar's daily balance of fuel counts every tank as driving. **A new game's
entering runs the rebuild once more after its two days**, so its first screen's usage is the units' use alone, the
second day's industry gone from it (`reversing/findings/FINDINGS-diplostate.md`, *Entering a game*). `CArcadeUsage`,
run in the day beside the war record, from `CNeighbourRebuild` and at the end of `CTick.RunFirstDays`.

**A new game.** The day before the filling and the day after are run as ever. The filling itself is one round: no
province is measured and no pass run; each country's convoys sail once; every unit draws on its stockpile; and **a
stockpile that is its own depot is put back as it was**, so the round costs such a country nothing. A unit that was
given nothing is then still handed its fifteen days out of the stockpile into the province it stands in (section 14).
**And the filling's second round never comes** - the one that looks at each country's convoys again, gives it its free
transports, one for every two of its base IC, and shares the ships out (`convoys.md`, sections 3 and 11). So **a new
game in Arcade starts with no free transports** but those its history gives it, its resource convoys manned for
nothing on the two days as in any new game - **measured**, below. `CSupplyStart.Fill`.

**What stays as it is**, the routine not asking the mode [exe]: the network itself - areas, groups, depots and
distances, made on the hour as they change, which the AI, the retreat and the days out of supply go on reading; the
days out of supply and `on_encirclement` (section 18); what a unit brings (section 14); resource convoys, trade and
lend-lease convoys; and everything a unit's supplies received do to it (`upkeep.md`).

### What looks wrong and is built so

- **What a unit brings is lost.** A unit moving still takes its days of supplies out of the province it leaves into the
  one it enters, and one landed or dropped still takes them out of the stockpile (section 14) - into a province's pool,
  which in Arcade no unit ever draws on and no pass carries home. A country that lands many units pays for each landing.
- **A supply convoy sails on where its country's automatic supply convoys are switched off** - a player's, in a save
  turned to Arcade in the lobby: only the automatic look takes one away, and what it carries out of the stockpile lies
  in the harbour for good.
- **A new game gives no free transports** (above).
- **The fuel usage counts units that burn none**, and a rebuild in the middle of a day loses what the day's industry had
  counted as used, until the next midnight (above).
- **The carriage is asked for though nothing is carried** (above).
- **A province's figures stand still**: what it asked for, drew and passed on keep the last Normal day's values in a
  game turned to Arcade in the lobby after a load, and the unit panel's two bars read them (`unitpanel.md`).

### Measured

**What the original's own Arcade game holds**, so that nothing here hangs on a file somebody has. The unmodded Their
Finest Hour, a new game of 1 January 1936 as Germany, the lobby's Game Mode set to Arcade, the difficulty Normal, every
area the player's, and **nothing ordered**. At its first screen, before the clock is started:

| | stockpile: supplies | fuel | usage: supplies | fuel | free transports | free escorts | convoys |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Germany | 8,824.316 | 6,034.810 | 90.863 | 63.292 | 0 | 1 | 1 |
| United Kingdom | 13,152.082 | 11,987.230 | 140.268 | 132.067 | 0 | 17 | 17 |
| France | 10,713.644 | 7,895.130 | 112.269 | 86.492 | 0 | 8 | 8 |
| Italy | 8,710.624 | 4,833.400 | 96.391 | 61.919 | 0 | 0 | 1 |
| Soviet Union | 10,367.720 | 7,059.360 | 103.777 | 65.563 | 0 | 0 | 0 |
| United States | 8,652.186 | 10,282.300 | 92.375 | 112.390 | 0 | 3 | 3 |
| Japan | 14,745.180 | 10,578.100 | 156.055 | 115.788 | 0 | 3 | 3 |
| China | 5,096.228 | 866.620 | 57.386 | 9.318 | 0 | 0 | 0 |

Every convoy is a resource convoy, none of supplies; the usage holds supplies and fuel and no other good; and **no
country has a free transport** - a Normal game's first screen gives Germany 72, the United Kingdom 80 and the Soviet
Union 80.

**Germany's stockpile on the days after**, the clock run and still nothing ordered: 9,518.960 supplies and 6,474.810
fuel four midnights on, 10,734.587 and 7,244.810 eleven on, 14,207.767 and 9,444.810 thirty-one on - **173.661 supplies
and 110.000 fuel a midnight**, to the thousandth, until late in January a destroyer flotilla's upgrade is done and
Germany uses 0.020 more supplies a day. It has no free transport on any of them.

**To find them again**: the game's save of any of those hours is plain text; a country's stockpile is the `pool` of
the province its `acting_capital` names, and its block holds `usage`, `convoys` (its free transports), `escorts` and a
`convoy` block for each convoy. **The figures do not hang on the game they were read off**: they were read off one
game of the original's and are met by a game made here with another seed.

**Set beside a game of ours with no savegame**: `OpenHOI3.SaveCheck startfigures <install> arcade` makes that game here -
Germany played, nothing ordered, the install's Lua for everybody else - and sets the table and Germany's three later
days beside it: **84 of 84 figures the original's**, Germany's stockpile on 1 February among them. Run it after touching
the draw, the making, the filling, the convoys' making or the usage.

**With saves of one's own**, made as above, more can be set beside each other than the table holds
(`docs/savecheck.md`): `firstdays <install> <a start save>` makes its game in the save's own mode and sets every
country's stockpile, usage and free transports beside it - every country's supplies and fuel the save's, 78 of 78, where
a Normal start's supplies are 61 to 63 of 78, the network's filling being the harder rule; `write <install> new <a
start save> keys=convoy,escorts,usage,pool` sets every convoy and every province's pool beside it, the provinces
differing in their weather alone; and `load <install> <a save> 24 <a later save of the game>` runs the one on to the
other and sets every stockpile beside it, the player's own being the later save's - but for what a load loses of an
upgrade under way, 0.010 of supplies over three weeks where the game played straight on has none.

**And one thing seen that is not built**: the rebuild in the middle of a day. A save of that game two hours into 5
January has the United Kingdom's usage with supplies and fuel alone, its day's metal, energy and rare materials gone,
where Germany's and the Soviet Union's hold all five - the rebuild having run for it since midnight, *inferred* at a
change of its relations, which that game's rolls decide and no check can ask for (*Ours*, below).

*Ours*: **a loaded game keeps the usage its save holds**, where the original counts it again on entering - a count of
that hour's units, whose strength has moved since midnight. The Lua's hourly trade reads a country's daily balance, the
usage in it, so a count at the load would have a loaded game part from the same game played on; the save's figure is
the one the game held (`CLAUDE.md`, *Always*: a whole game's replay survives a save and a load). The next midnight
counts it afresh either way. The mid-day rebuild is run here where a province changes hands in a battle
(`landcombat.md`, section 7) and not at the diplomatic changes the original also runs it at; the figure is shown and
read by the AI's fuel balance alone, and the next midnight makes it again.

## Not built

- ~~**The message a province's first day out of supply raises**, if any is more than `on_encirclement`'s event~~ -
  there is none: the original's day gives the depot and fires `on_encirclement` and raises no
  message, and no message type is about supply (`reversing/findings/FINDINGS-supplynetwork.md`, section 5); a unit
  out of supply is an alert's (`alerts.md`). ~~And the day's count on the farthest province~~ - left out by decision
  (section 18).
- ~~**Arcade mode**~~ - built (section 19). ~~A unit on loan~~ is billed to its lender since the expeditions were built
  (section 13; `expeditions.md`), ~~units carried by aircraft~~ bring their days (section 14;
  `transport.md`, section 13.4), and units carried by ships too (`transport.md`).
- ~~**Leaders**, which change what a unit uses.~~ Built (section 17; `leaders.md`, section 8).
- ~~**Suppression**~~ (built, section 8) ~~and **the faction leader's capital**~~ (built,
  section 4).
- ~~**A puppet made or freed during a game**, and an alliance likewise.~~ Both are seen at once, the network being
  made whole each time it is asked for (section 3); the history's dated entries are read at the start alone, as the
  original's (section 3).

## Not established

- ~~**Which province a group's depot is**, beyond where the supplies lie.~~ Three cases
  were watched in the original and the score gives all three (section 9). What that
  leaves unseen: the million for a free country's capital against a very large port, and the
  faction leader's ten million, which no group can show (section 4).
- **When the original groups its areas again.** After a release it does so before the new
  country is a puppet, and then not for some days; what calls for it then was not read.
- **The order of an area's provinces after the original has merged or split it**, which could
  settle a tie in the score differently from making the areas afresh.
- **What else makes the original group the areas again** besides a province changing hands:
  fifteen places call for it and one was read.
- ~~**How a depot across the sea is filled.**~~ Read: at peace every harbour of
  the block gets a convoy, and the last step of the pass carries what a harbour holds spare
  inward to the depot (`convoys.md`, sections 6 and 7).
- **Whether the fuel's different test in the pass is meant** (section 12). It is what the
  original does.
- **A second pool of the original's** that the pass and the unit's draw both add to, and
  nothing read explained.
- ~~**A second flag on a port** that one of the original's port tests skips a province for.~~
  Read: it is the port's blockade, and the one test that skips a port for it is
  the open port of the `blockaded` modifier's step 2 (`modifiers.md`, section 3) - nothing in
  supply.

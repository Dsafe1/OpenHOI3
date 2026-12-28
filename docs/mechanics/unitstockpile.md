# The stockpile of units: brigades, ships and wings taken out of service and deployed again

An enhanced game's own, asked for by the user. A player sends units he does not need to a depot: their men go home, they cost no
IC and no supplies, and they wear slowly until he deploys them again, in the same province.

**Nothing of it is the original's.** What is the original's here is how a building stands in a province (`ic.md`), what
reinforcement does (`upkeep.md`, section 4) and the script's commands (`effects.md`).

What a mod may change: the depots are buildings of its and stand where it says and refuse what it says [mod: `common/openhoi_buildings.txt`]; what the months take is two variables of the country (section 4); the windows are its `interface/openhoi` files [gui]
and every word its localisation [mod: `localisation/openhoi`]; the most brigades of a division is `BRIGADES_IN_DIVISION` and
the technologies' `division_size` [defines]. The floor of section 4 is the engine's (`CUnitStockpile`).

`CUnitStockpile`, `CUnitDepots`, `EStockpileRefusal`, `CStoreUnitsCommand` and `CTakeStoredUnitsCommand` in
`lib/OpenHOI3.Sim`; `CStockpileDesign`, `CStockpileText` and `CStockpileSendButton` in `lib/OpenHOI3.Interface/Screens`;
`CStockpileWindow` in `src/Screens`.

## 1. What it is

`CCountry.StoredUnits`: a list of units, each of **one brigade, ship or wing**, whose `Location` is the province of the depot it
is in. They are in none of the country's lists of units, so nothing shows, supplies, upgrades, reinforces, counts or orders
them. A brigade in it still counts towards the most of its type a country may have (`CUnitAvailability`): storing one makes no
room for another.

Every country may give the two commands. The AI gives neither.

## 2. The depots, and what may be stored

**A depot** is a building with `openhoi_stores = land`, `air` or `naval`: the service whose units it takes. A small mod declares
its own in `common/openhoi_buildings.txt`, read after `buildings.txt` and with the same keys, so that it needs no copy of a large
mod's file. A building that no technology activates cannot be built by anybody, and an effect with the building's name puts it
in a province.

**Where the depots stand from the first hour of a game** is `openhoi_stands` in the building's block: for each country, by its tag,
the numbers of provinces. Each is put there if the country owns and holds it. A saved game keeps the depots it has; a
country with none on record in it is given its own as the game is loaded. An effect that runs on the first day, tried
first, left the map and the window without depots until the clock had gone on for some hours.

`openhoi_raid_event` in a naval depot's block is the number of the event that tells of a port strike on it (section 7.1).

Without a building that stores there is no place to store in.

**A depot serves one country: the owner of its province when it came to stand there** (`CGameState.UnitDepots`). That country
may use it while it controls the province. Nobody else ever may, whoever holds or owns the province later. Damage to the building
does not matter. A depot that is there as a game starts, or as one is loaded, is its owner's then.

A unit may be stored where it stands if `CUnitStockpile.WhyNot` has nothing against it, the first that holds being the reason
the tooltip gives:

1. **its kind**: on loan, or without brigades;
2. **a theatre's headquarters**: its country would be given a new one in its place (`theatres.md`, section 10);
3. **a type the depots refuse** among its brigades, ships or wings: `openhoi_refuses` in the depot's block, the keys of unit types, a `*` at a
   key's start or end standing for anything. One is enough to keep the whole unit out; it can be split up first (`unitpanel.md`, section 7.2);
4. **fighting**: in a battle, bombing, or falling back;
5. **aboard**: carried by a ship or an aeroplane;
6. **carrying** land units, whatever its ships or aircraft are;
7. **an AI agent's**, at its own level or any above;
8. **its place**: its country may use no depot of its service in the province - and an air unit must be at its own air base there
   and on the ground;
9. **a carrier's air groups**: one is aboard any of its ships. They are based elsewhere, or stored themselves, first.

The attack delay - the red cross after a strategic redeployment - and a march under way are no obstacle, and neither is a depot
cut off from the capital.

## 3. Storing

`CStoreUnitsCommand` stores each of the units named that may go as it runs, and leaves the others.

- The men go to the pool: of each brigade its strength's share of what it cost in manpower, as of a disbanded unit.
- The unit is taken out of the game as a disbanded one is, its leader free.
- Each brigade becomes a stored unit of its own in the depot, in the order it stood, with a new number. **Its strength is from then on what is
  left of its equipment**; a brigade stored before section 6 was done with it keeps what equipment was still waiting for men.
- Its organisation is nought, and it is no longer the pride of the fleet. It keeps its name, its experience and its technologies.
- **The first brigade of a headquarters** - an army group's, an army's or a corps' - is stored as that headquarters, of its level and with its
  name; its other brigades are like any. What it commanded goes under the headquarters above it, as far as that has room, and otherwise
  has none above it.

## 4. The months

On the first of each month, after research has decayed, every stored brigade loses

- **2 of experience**, not below nought; and
- **4% of its full strength**, down to **50%** of it. One stored with less stays as it is.

The two figures are a country's variables `openhoi_stockpile_experience_loss` and `openhoi_stockpile_strength_loss`, the second
in per cent, which a script may set: nought takes nothing, and one never set is as above. So a mod offers its levels of
difficulty by an event's options. The 50% is fixed.

## 5. Taking out

`CTakeStoredUnitsCommand` puts stored units on the map **in the province of their depot, at once** - no other province can be
chosen - each alone or, land brigades, two or more and no more than the country may put in a division, as one division. **A headquarters** comes back of its level
and with its name; among those that come as one it leads, wherever it was chosen, and the others are its brigades. There may be one at most. What it commanded before does not come back to it. A division's name
is a new division's of the type that takes the most front, the first of several: BlackICE's lists begin with a headquarters,
whose type has no short name. The order is refused whole where

- one of them is no longer stored, or they are not all in one depot and of one service;
- the country may not use the depot; or
- there is no working air base for air units or naval base for ships in the province.

## 6. Men, as it is placed and after

A stored unit's strength becomes its `CSubUnit.Equipment` as it is taken out.

**It is manned as it is placed** (`CUnitStockpile.Man`): each brigade, ship or wing has the strength
it was stored with from the first hour, and the pool pays its men at once. Its organisation is nought, as of any unit placed.
Units placed at nought were tried first, as the first plan had it: the window's 95% was gone on the map for two months, and a
ship was sunk by the first raid on her port (`navalcombat.md`: any under a strength of 0.1 is).

Where the pool has too few men the brigades have them in their order, as far as they go, and the rest of the equipment waits.
Reinforcement brings that back at its usual speed, and of each day's gain

- **what the equipment covers costs its men and no IC**, is done with no IC left in the share, and does not water down the
  experience; the equipment shrinks by as much;
- what goes beyond it is the ordinary reinforcement, IC and all.

The original leaves a brigade alone whose day would take less than a thousandth of manpower, which a wing at a crowded base
comes under. **With equipment waiting it is refilled all the same**, for the men its strength before and after differ by, so that
the days add up to what a whole one costs. Without that a wing of a type that costs few men, placed with an empty pool, stayed at nought for good.

## 7. A depot lost

- **An enemy of its country takes the province: everything stored there is destroyed**, by a battle, a script or the console alike.
  A played country is told by the message `OPENHOI_STOCKPILE_LOST`, with `NUM` and `LOCATION`, whose type a mod declares in
  `interface/openhoi/messagetypes.txt` (`messages.md`, section 1).
- **It goes to somebody else without a war**, or the building is taken away: the units go to the country's first depot of their
  service it may use, by the province's number. With none they stay where they are and cannot be taken out until there is one or
  the province is back.
- The depot stands on in the province. Its country may use it again once it has the province back.
- A country annexed loses all it stored.

Units stored in a save made before there were depots are in none. They go to the first one the country is given.

### 7.1 Port strikes on a naval depot

A stored ship is still in its harbour, so that storing a fleet does not put it out of an enemy's reach (`CDepotRaids`).

- **A port strike on the depot's province has the ships stored there among its targets**, if their country is at war with the
  bombers'. The chance of each to be on a bomber's list, its damage and the air defence of its own that lessens it are a ship's in port
  (`bombing.md`). They come after everything else on the list, so that a province with none stored rolls as it did.
  No other mission reaches them, and neither does an atom bomb. Stored brigades and wings are never hit.
- **They fire at nobody**, are no part of the bombing's defenders, and give a bomber's leader no experience by themselves. The port's guns fire as ever.
- **The bombs may take a ship below half its strength**: that floor is the months' alone (section 4). Nothing repairs a stored
  ship. Taken out, it has the strength left (section 6). **Under 0.1 it is sunk for good**, as on the map, and counts among the
  ships lost and in the bombing's result.
- **The mission's choice of a port** counts the stored ships with those in harbour (`bombing.md`, section 4).
- **The AI has the depots with ships of its enemies as targets of port strikes, and as nothing else**
  (`CAgent.EnemyDepots`). Each goes to the agent an enemy's fleet there would go to; its naval bombers strike
  it as they do a fleet in port, after the ports with fleets, and only with no enemy fleet at sea handed to that agent (`moving.md`).
  They choose their airfield by it as by a fleet's place, or an enemy with all its ships stored would leave them far out of reach. Its own fleets
  and its wish for aircraft do not see the ships, which cannot sail. It knows of them unseen, as it does of a fleet in port.
- **The country is told once the bombing is over**, if a stored ship was hit: by the event the naval depot names in `openhoi_raid_event`, whose scope
  is the country and whose `FROM` is the first of the attackers. `$OPENHOI_STOCKPILE_RAID$` in its text lists the ships hit, each with its strength before the first hit and
  after the last: the sunk first, then the most damaged, twelve by name and the number of the rest. A
  second raid while the event is still unanswered opens it anew with both told as one.
- A raid going on is in the save and the hash. One that has been told of is not saved, as an open event is not.
- A depot taken by the enemy under a raid is told of as taken alone (section 7).

## 8. Scripts

BlackICE upgrades divisions by events that ask `brigade_exist`, take the old brigades with `remove_brigade` and load the new
unit with `load_oob`. Both look among the units first and then in the stockpile. So an event finds a stored brigade, takes it, and **its better successor stands on the map**. Tried on Germany's
1. Panzer-Division: seven brigades left the stockpile and the new division came. A script's count of units does not see it.

## 9. The save

`savegame.md`, section 35. The state's hash has the depots' countries, and the stored units of a country that stores any with
the depot of each.

## 10. The screens

All of it is windows a mod declares; without them there is no control of it.

- **`openhoi_stockpile_send`**, put into `sup_unit_status` of a single unit's panel, and **`openhoi_stockpile_send_all`**, put
  into `multi_unitpanel`: each with a button `send_to_stockpile`. It is greyed with nothing to send; its tooltip says what it
  does, and why not, or how many of the selected may go. Those that may not stay selected. There is no question before it.
- **`openhoi_stockpile_button`** with `open_stockpile`, on the screen where its file puts it.
- **`openhoi_stockpile_window`**: the tabs `tab_land`, `tab_air` and `tab_naval`, each with a mark (`tab_land_mark`); on the left
  `depot_list`, the service's depots with how many units each has, of which one is shown - the one pressed, or else the first with
  units; `monthly_loss`, what section 4 takes; under the depots `category_list`, the types stored with how many, a press narrowing the middle to one and a second press ending that; in the
  middle `unit_list`, a press adding a unit; on the right `chosen_list`, a press putting it back; `chosen_count`; `empty`, shown
  with nothing in the depot; `as_division` with `as_division_label`, for land alone; `deploy`; `closebutton`. The lines are
  `openhoi_stockpile_depot`, `openhoi_stockpile_category`, `openhoi_stockpile_unit` and `openhoi_stockpile_chosen`, each with `select`, `name`,
  `counter_type` and `counter_size`, the last two with `strength`, the category with `selected_mark`; the depot's has `select`, `name` and `selected_mark`. Each depot
  keeps its own units chosen, so that an order is never for two.
- **`openhoi_province_depots`**, put into `province_view`: the signs `depot_land`, `depot_air` and `depot_naval`, each shown where
  the one province selected has that depot, its tooltip saying whose it is and, to that country, how many units are in it. A depot
  has no row among the province's buildings: BlackICE's two columns are full to the window's foot, and a row more is out of sight.
- On the map a depot declared `onmap` has the picture `building_<name>`. `positions.txt` knows nothing of it, so the three
  stand side by side south of the province's label (`CMapBuildings`).
- An event's text may hold `$OPENHOI_STOCKPILE_DEPOTS$`, the country's depots by service, each with its units or who holds it, and
  `$OPENHOI_STOCKPILE_LOSS$`, what the months take. `$OPENHOI_STOCKPILE_RAID$` is the last raid's ships (section 7.1).
- The mouse over a unit shows its strength and experience, the figures of its card that are not nought, and the technologies it
  has.
- `deploy` leaves the window open for the next units. It is greyed where section 5 refuses, its tooltip saying why.

## 11. What to know

- With an empty pool a unit is placed at nought, and a raid on her port sinks a ship.
- Tested, and tried in BlackICE as the United Kingdom with two depots of each service: divisions, a carrier and wings stored and
  deployed again, corps and army headquarters stored and back with their name and level, a transport with troops aboard refused, the depots there at the first hour, London taken by Germany with eleven brigades in it, a month at 8%, and a save read back.

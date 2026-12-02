# The playthrough record

**Ours**: an enhanced game's record of what happened in it - every unit, brigade, battle, leader, war and country's
changes - kept in the save and read by a mod's pages, for a "wiki of the playthrough": a page for every unit, battle,
commander and war, as an encyclopaedia has for the real war. Proposed by this fork on 2026-12-01: collect all the data such pages
need and keep it in the save, so that the pages can be built and their shape found; make it smaller after. Nothing of the
original's is read here; nothing in the game reads it.

`lib/OpenHOI3.Sim/Playthrough/` (`CPlaythrough` the record, `CPlaythroughTable` a table, `CPlaythroughColumn` a column,
`CPlaythroughTexts` its texts, `CPlaythroughBlock` a year's block), `lib/OpenHOI3.Content/Saves/CSavePlaythrough.cs`,
the page functions in `lib/OpenHOI3.Lua/CLuaWindows.cs`, `tools/OpenHOI3.SaveCheck/CPlaythroughCheck.cs`.

## 1. What it is, and what it is not

- **An enhanced game's only** (`CPlaythrough.IsRecording`: `Rules.Enhanced`). A faithful game records nothing and its
  save stays the original's key for key.
- **Read by no rule and no AI**: only what shows it - The Wiki (`wiki.md`) and a mod's pages (section 6) - reads
  it. So it is in neither the state's hash nor the play checksum, and recording it changes nothing - checked by the
  state's hash, every midnight the same in an enhanced game with it and without it (section 8).
- **The same on every machine**: it records by reading the game and from the game's own passes, never in an AI step, so
  every machine of a game between machines, a replay and a following client each make the same record from the same game.
  It travels between machines in the save, as the statistics record does.
- **Not the battle record's or the statistics record's replacement**: those stay as they are (`combatreports.md`,
  `statisticsrecord.md`); this keeps more, of every country, for pages.

## 2. When it records

- **At the end of each hour** (`CTick.RunHour`, after the hour's removals - `CPlaythrough.RunHour`): every unit is set
  beside the hour before - made, moved, renamed, given to another owner, put under another headquarters, given another
  leader - and every brigade (made, moved to another unit); the battles being fought (a battle's start, with each side's
  strength, the first hour it is seen); the wars' sides (a war's start, a country joining or leaving, a war's end - one
  side empty); the ships sunk (`SunkShips`).
- **At a day's turn**: every leader (rank, skill, traits gained, leaving service) and every country (ministers, laws,
  technology levels, faction, overlord).
- **Encirclements, at a day's turn** (`CPlaythroughPockets`): the supply network's region groups - the land a country
  and those fighting beside it hold in one piece (`supply.md`, section 3.1) - make a holder's land home where its group
  holds that holder's own acting capital; an ally's land beside it is not, so a colony joined for a while to an ally's
  homeland is never cut out of a home of its own. A **pocket** is a group that is no home, borders an enemy, holds land divisions of its holders, and was
  cut out of a home - some of its land was home at the day before's look, which keeps colonies, islands and landings
  out. **It counts once it has lasted a week** (`LastsDays`): the front passing a division for a day or two is no pocket.
  Till then it is followed and nothing told; once it has lasted it is told from the hour it formed, with the divisions
  lost in it meanwhile, and one that never lasted leaves nothing. It keeps its number while it shares land with what it was (a pocket cut in two goes on as its larger part), and
  ends when nothing does: relieved where half its land is home again, destroyed where none of its units is left,
  broken out of where some of them stand on home land, overrun otherwise. The network read is the game's own where it
  is current, else one made beside it as a screen's look makes one (`CSupplyNetworks.Build`), which changes nothing.
- **At a month's turn**: every unit's strength, province, theatre and front; every theatre (`theatre_month`); every country's IC, manpower and stockpile;
  every theatre's fronts with the enemy each faces and their provinces; and the month's strength lost, by unit and cause.
- **Where the game tells it**, because reading once an hour cannot see it:
  - a unit taken out of the game, and **why** - every caller of `CCombatRetreat.RemoveFromGame` and
    `CPendingUnitRemovals` passes an `EUnitRemoval` (merged, disbanded, no retreat, shattered, sunk, passenger lost, cut
    off, landless, base lost, air unit lost away from base, annexed, exiled, rebels gone, script); a unit the record
    never saw - made and removed within one hour, a convoy's fleet for a raid - is passed over;
  - **strength lost and why** - `CStrengthTrace.Lost` where strength is taken off a brigade, ship or air wing: a battle's
    settling, a bombing's, a nuclear bomb's, passengers of a hit transport, the day's attrition and rotation, a shattered
    retreat (`ELossCause`); summed per unit, cause and month, as one row a loss would be some 12 million rows in 1936-1944;
    and where it is a battle's - each settling passes the battle it settles, a land unit in two battles losing in each
    what that battle's settling takes - summed per battle and unit too, so that a battle's losses are each country's
    own whatever its kind. A land battle's units' losses, a hundred men a point, are its sides' own counts;
  - a battle's **war**, found as it is first seen - the war its two leading countries are on opposite sides of, else
    the first any two of its countries are (`CWarSides.Between`) - and again at its end if none was;
  - **a unit leaving a battle** (`CCombatSide.Remove`), with its damage dealt and taken before it is forgotten, and **a
    battle's end** (`CCombats.Finish`), with every unit still on each side, its damage, every country of each side and
    each side's commander, before the units are let go - a convoy raid's fight passed over, being no battle of the
    game's list and never finished, and told as the raid;
  - **a convoy raid** (`CConvoyRaid.Resolve`), fought or found too strong - which is no battle of the game's list, and
    which the battle record keeps as a plain naval battle: the raider, the convoy's owner and route, its escorts and
    transports before and after, the raider's losses;
  - **a province changing hands** (`CProvinceHands.SetController`), every one, peaceful or not;
  - an annexation (`CAnnexation.Annex`), an event fired, a decision taken (`CGameState.RaiseEventFired`,
    `RaiseDecisionTaken`).
- **From where it starts**: the game as made (`CGameStateLoader.LoadStart`), as loaded (`CSaveLoader`), or as made
  enhanced by a tool (`CToolRules`), is set aside without telling anything; the record tells what happens after.
- **A country's month** (`country_month`) only while it holds land: an annexed country's figures stood still or grew
  unseen, and were written on (2026-12-02).

## 3. The tables

Each row is the hour it was recorded at, then 32-bit figures; a `$` column is a text (a number of the record's texts),
a `*` column is indexed. Strength and losses are in thousandths of a brigade's strength, as the game keeps them; a
stockpile's goods are whole units.

| Table | Columns | |
| --- | --- | --- |
| `unit_created` | `*unit *$owner kind province $type $name parent` | type: its first brigade's |
| `unit_removed` | `*unit *$owner province reason *leader` | reason: `EUnitRemoval`; the leader it had |
| `unit_renamed` | `*unit $name` | |
| `unit_owner` | `*unit *$from *$to` | |
| `unit_moved` | `*unit province` | each hour it is in another province |
| `unit_parent` | `*unit *from *to` | its headquarters |
| `unit_leader` | `*unit *from *to` | leaders by id |
| `brigade_created` | `*brigade *unit *$owner $type $name` | brigades, ships, air wings |
| `brigade_moved` | `*brigade *from *to` | merges, splits, transfers |
| `ship_sunk` | `*brigade *$owner $type *by *battle` | by: the brigade that sank it; battle: the one it lost strength in that hour, 0 for none |
| `losses` | `*unit *$owner cause strength` | a month's, cause: `ELossCause`; written at the month's turn, so a row is the month before's; the owner the unit's as it lost (2026-12-02: before, its owner at the turn - none for a unit destroyed in the month) |
| `unit_month` | `*unit *$owner strength *province theatre front` | front: its place in its theatre's, -1 for none |
| `battle_started` | `*battle kind *province attacker_strength defender_strength weather temperature frozen mud night season *attacker_theatre *defender_theatre` | battles are numbered as first seen; the province's weather then - its picture (`EWeatherPicture`, worked out as the map works it out), temperature in thousandths of a degree, frost and mud in thousandths, night 1 or 0, season (`CProvince.Climate`); the theatres of the province fought over and of the first attacker's |
| `battle_ended` | `*battle kind *province *attacker_leader *defender_leader winner attacker_losses defender_losses *war weather temperature night` | winner 1 attacker, 2 defender, 0 none; losses: each side's own count, which mixes men, ships and strength by kind; war: its number, 0 for none |
| `battle_country` | `*battle *$country side` | every country of each side, 1 attacker, 2 defender |
| `battle_unit` | `*battle *unit *$owner side *leader strength_dealt strength_taken organisation_dealt organisation_taken strength_lost` | dealt and taken: land battles only, as the game keeps them (`CBattleDamage`); strength_lost: what the unit lost in this battle, every kind, the record's own count |
| `convoy_raid` | `*unit *$raider *$convoy *province start end escorts_before escorts_after transports_before transports_after raider_losses beaten_off *war` | a convoy's escorts sunk are on `ship_sunk` too, with no battle |
| `province_controller` | `*province *$from *$to` | every change of hands (`CProvinceHands.SetController`), told before it is made |
| `theatre_month` | `*$country *theatre provinces *headquarters *province hot` | every theatre a month: its land, its HQ unit, its province of most victory points, whether it faces an enemy |
| `pocket_started` | `*pocket *$country *$encircler *war *province provinces divisions men by_sea formed` | an encirclement that has lasted a week, told then: its main holder, the holder of the enemy land beside it, its province of most victory points, its size as it formed, whether a port still supplies it, the hour it formed |
| `pocket_ended` | `*pocket outcome provinces divisions men` | outcome: `EPocketEnd` - relieved, broke out, destroyed, overrun, other |
| `pocket_unit` | `*pocket *unit *$owner reason lost` | a division lost in a pocket, why (`EUnitRemoval`) and the hour it was lost - those lost before the pocket had lasted told as it has |
| `leader_rank` | `*leader from to` | 0 to a rank: put in service |
| `leader_skill` | `*leader from to` | |
| `leader_trait` | `*leader $trait` | |
| `leader_left` | `*leader *$country` | out of service: `kill_leader` |
| `war_started` | `*war $name *$attacker *$defender` | a war's number: its place in `CGameState.Wars`, from 1 |
| `war_side` | `*war *$country attacking joined` | joined 1, left 0 |
| `war_ended` | `*war` | a side empty |
| `country_month` | `*$country ic manpower supplies fuel money crude_oil metal energy rare_materials` | |
| `minister` | `*$country $post *minister` | |
| `law` | `*$country $group $law` | |
| `technology` | `*$country $technology level` | |
| `faction` | `*$country $from $to` | |
| `overlord` | `*$country *$from *$to` | |
| `annexed` | `*$country *$by` | |
| `event` | `*$country event *province` | |
| `event_answer` | `*$country event option` | the option chosen, by its place in the event's list, as the answer is executed - a person's, the AI's, or one made when time ran out |
| `decision` | `*$country $decision` | |
| `front_month` | `*$country theatre front *$enemy hot provinces` | |
| `front_province` | `*$country theatre front *province` | |

## 4. In memory

A table is a column of 32-bit numbers a field (`CPlaythroughColumn`) - never an object a row - and, for each indexed
column, the rows of each value. The rows are recorded in time order, so the rows of some hours are a range found by
halving (`FirstAtOrAfter`), and "the rows of unit 1234 between 1941 and 1943" is a lookup in the unit column's index.
Nothing scans the record for a question that has an index. Section 8 has what a 1936-1945 game's takes.

## 5. In the save

`openhoi_playthrough`, a block of ours at the top (`savegame.md`, section 26), written in an enhanced game only:

```
openhoi_playthrough=
{
	next_battle=29745
	unit_created=
	{
		y={ 1936 600 <letters> }
		y={ 1937 ... }
	}
	...
	open_battles={ <battle> <kind> <province> ... }
	open_month_losses={ <unit> "<owner>" <cause> <strength> ... }   (an older save's open_losses={ <unit> <cause> <strength> } is still read)
	open_battle_losses={ b={ <battle> <war> <unit> "<owner>" <side> <lost> ... } ... }
	next_pocket=4
	open_pockets={ p={ <pocket> "<country>" <start hour> <men> <provinces> <province> ... <unit> ... } ... }
	home_yesterday=<letters: a bit a province>
	open_leaders={ <leader> <rank> <skill> <traits> <active> ... }
	open_facts={ "<country>" "<key>" "<kind>" "<was>" ... }
}
```

- A table with rows is a block of its name, a `y` for each year: the year, how many rows, and the rows packed
  (`CPlaythroughBlock`) as the battle record's years are (`combatreports.md`): a version byte, then deflated at the
  smallest size - the rows and columns, the block's own list of texts, then column by column the hours as differences
  and every figure as a zigzag varint - as a bare word of letters (`CSaveStatistics.Letters`).
- **The open part**: the next battle's number, the battles being fought - by number, kind and province, matched as the
  save is loaded to the game's own, one of a kind to a province at most - each of those battles' war and what its units
  have lost in it so far, the month's losses not yet written, and **the
  open day** (`OpenDay`): each leader and each country's fact - minister, law, technology, faction, overlord - as the
  last day's turn saw it, where the game now holds another, so that a minister changed or a faction joined in the
  morning of a day saved at noon is still told at its midnight after a load; and the encirclements being followed with
  the land that was home at the last look, so that a pocket keeps its number and a new one is still known as cut out
  of a home after a load. A fact's kind says how its value was
  held: `n` a number, `t` a text, `x` not known then. So a game saved and loaded records on as it would have, and **a
  record read and written again is the same, word for word** (`CPlaythroughCheck`, section 8).
- Read back by `CSaveTop` into the record, cleared as a save starts loading (`CSaveLoader.ClearUnread`); a table not
  known or a year not read is reported (`CSaveReport.Unread`) and left out.

## 6. What a page reads

`OpenHOI3.Playthrough`, in the pages' Lua (`CLuaWindows`), read as the page collects - while the game runs no hours, as
every read of the game (`modwindows.md`):

- `Recording()` - whether the game records.
- *(The engine's own pages, not the Lua:)* `CPlaythrough.OpenBattles(state)` - the engagements being fought, read from
  the game now: each one's number, war, countries by side and leaders, which the record writes only as it ends.
- `Tables()` - each table's columns; `Names()` - what the coded figures' numbers stand for: `reason`, `cause`, `kind`.
- **`Find(table, column, value, from, to, most)`** - the rows of a table whose column holds a value (a text column's by
  its text: `Find('unit_created', 'owner', 'GER')`), recorded from one hour up to another, at most so many: through the
  column's index where it has one.
- **`Between(table, from, to, most)`** - a table's rows of some hours.
- Each row is a table of its columns by name, with `hour`, `date` and `hour_of_day`.
- The pages' questions, made of `Find` in Lua so that a mod can make its own the same way: `Unit(id)` (made, removed,
  renamed, owners, headquarters, units under it, leaders, brigades, battles, months, losses, convoy raids),
  `UnitMoves(id, from, to, most)`, `Brigade(id)`, `Battle(n)`, `Leader(id)`, `War(n)`, `Country(tag, from, to)`,
  `Province(p, from, to)`, `Minister(id)`.

## 7. What it does not record, and why

- **Within an hour**: a unit made and removed, or a leader taken off and put back, within one hour; the provinces a unit
  crosses between two hours (a ship crossing several sea zones in one). What the game tells at once is exact.
- **Damage dealt** in naval and air battles, unit by unit, and organisation lost: the game keeps them for land battles
  alone (`CBattleDamage`) - and for a land unit in two battles at once keeps one battle's, starting again at a shot
  from the other. Strength lost is the record's own count, for every kind (section 2).
- **Retirement**: the leaders' histories hold dates of retirement (`rank = 0`), but the original applies a leader's first
  rank alone (`leaders.md`), and so here; a leader leaves service only by `kill_leader`.
- **Pacts** - alliances, guarantees, non-aggression - and what a peace gave: not yet.
- **How a war ended** - a peace, a capitulation, an annexation: `war_ended` says when one side was left empty, not
  by what; the `annexed` rows and the countries' `overlord` rows of that hour are the nearest. Not yet.
- **Losses ship by ship**: `losses` is summed by unit, so a fleet's month is one row a cause; a ship's page has its
  sinking (`ship_sunk`) but not its damage before.
- **Who an attrition or rotation loss was "against"**: losses are by cause, not by enemy; a war's battle losses are
  its battles' (`battle_ended.war`), its attrition its countries' over its dates.
- **Men** are a strength point's hundred, the game's own rule for every kind of brigade (`CCombatDamage.MenPerStrength`);
  an air wing's strength and a ship are not men. The manpower a country pays for a brigade is another figure.

## 8. Checked

- `tests/OpenHOI3.Tests/Sim/PlaythroughTests.cs`: a table's index and hours, a block packed and unpacked with its texts,
  a faithful game recording nothing, a unit made, moved and removed with its reason, losses a month by cause, the save
  written and read back - the open part with it - and written again the same, and a faction joined within a day, saved
  before its turn and loaded, told at the same midnight as without the load.
- `OpenHOI3.SaveCheck reload <install> 1936.3.1 72 enhanced`, 2026-12-01: the game saved on 1 March 1936, loaded, and
  both run 72 hours. Every row recorded before the save is the same in both, in all 35 tables, and the battles' numbers
  go on alike - battle 13, fought in the same province, is 13 in both. The two games themselves part in the first hour
  after the load, for reasons of their own (`docs/enhanced.md`, *A whole game's replay*), so what each records after
  differs with them: 26 of the 35 tables were still the same after 72 hours.
- `tests/OpenHOI3.Tests/Lua/LuaPagesTests.cs`: a page asking about a unit, and finding rows by a text.
- **Recording changes nothing**, 2026-12-01: `OpenHOI3.SaveCheck headless <install> 1938 enhanced hash`, and the same
  with `noplaythrough` (a tool's switch turning the record off) - 730 of 730 midnights the same, every part of the hash.
- **A 1936-1945 game**, 2026-12-01: Their Finest Hour as an enhanced game, nobody playing (`OpenHOI3.SaveCheck headless
  <install> 1945 enhanced hash saves=...`, then `OpenHOI3.SaveCheck playthrough <install> 1945.hoi3`):

  | | |
  | --- | --- |
  | the save of 1 January 1945 | 31.0 MB, of which the record 9.8 MB (31.6%) |
  | rows | 2,391,601 - half the block the units' moves, 1.23 million rows, 4.8 MB |
  | read back alone | 480 ms; 113 MB in memory by the layout, 144 MB by the heap |
  | the whole save loaded | 4.1 s |
  | written again after the load | the same, word for word |
  | a unit's page (14 lookups) | 0.022 ms on average, 3.2 ms the longest, over 300 units |
  | a unit's whole route | 0.005 ms, 166 moves on average |
  | a battle's, a leader's, a province's | 0.002, 0.005 and 0.005 ms |
  | a country's whole game (18 lookups, 25,500 rows) | 0.23 ms |
  | play, 1936-1944 | 1,247 s; 1,226 s in a run on an older main writing a replay recording instead - not a clean comparison |

- **Each country's losses in a battle**, 2026-12-01, the same game to 1 January 1940: in 913 of 913 land battles the
  units' strength lost, a hundred men a point, is each side's own count to the man - every loss found its unit and
  battle; 3,345 of 3,351 battles and 786 of 786 convoy raids found their war; every ship sunk by fire outside a battle
  was a convoy's escort sunk in a raid (231), and 6 more went with nobody firing. `tests/.../PlaythroughTests.cs` has
  a naval battle of two countries against one, a ship sunk in a battle, and a battle saved half fought.

  Before the convoy fights were passed over (section 2), the same game held some 3,900 battles started and never ended,
  and every save a list of them as open: found by writing the record again after a load.

## Not established

- Whether a lobby rule turns it off, as the statistics record's does.
- Which pages a mod will want, and so which tables to keep, drop or make smaller - the point of building the pages first.
- The moves' size: kept as each unit's path of neighbours, a measurement packed them 71% smaller; not done yet. They
  are half the record of a 1945 save.

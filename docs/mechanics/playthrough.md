# The playthrough record

**Ours**: an enhanced game's record of what happened in it - every unit, brigade, battle, leader, war and country's
changes - kept in the save and read by a mod's pages, for a "wiki of the playthrough": a page for every unit, battle,
commander and war, as an encyclopaedia has for the real war. Proposed by this fork on 2026-12-01: collect all the data such pages
need and keep it in the save, so that the pages can be built and their shape found; make it smaller after. Nothing of the
original's is read here; nothing in the game reads it.

`lib/OpenHOI3.Sim/Playthrough/` (`CPlaythrough` the record, `CPlaythroughTable` a table, `CPlaythroughColumn` a column,
`CPlaythroughTexts` its texts, `CPlaythroughBlock` a year's block, `ESettlement` how a war is left or land changes owner,
`CPlaythroughSettling` the game saying so), `lib/OpenHOI3.Content/Saves/CSavePlaythrough.cs`,
the page functions in `lib/OpenHOI3.Lua/Global/CLuaPlaythrough.cs`, `tools/OpenHOI3.SaveCheck/CPlaythroughCheck.cs`.

## 1. What it is, and what it is not

- **An enhanced game's only** (`CPlaythrough.IsRecording`: `Rules.Enhanced`). A faithful game records nothing and its
  save stays the original's key for key.
- **Behind the lobby's rule to collect statistics** (from 4 December 2026): `IsRecording` also asks
  `GamePlay.CollectStatistics`, the rule that already gated the daily statistics (`statisticsrecord.md`, section 6),
  which is unchanged - turning it off drops the playthrough record, and with it the Wiki (`wiki.md`, section 1), on top
  of what it already dropped. One rule, no second one: its control, its place in the lobby's `O` line, its save key
  (`collect=`) and a client's greyed copy were all there. With it off nothing is recorded, a save writes no block, and
  the player's notes (`openhoi_notes`) stay in the save untouched.
  - **It changes in the lobby alone, never in play**, as it always has. A save chosen in the lobby brings its own value
    into the panel, and the host may turn it before Play; `CPlaythrough.FollowRule`, called as Play makes the game (and
    as a recording or a playback loads a save again and sets the lobby's options over it), then makes the record follow
    it. **Off on a save that holds a record**: the record is dropped at Play (`Clear`) - the next save is small, the heap
    freed, the file loaded untouched. **On for a save with none**: the record begins at the load, with the game as
    loaded (`Start`), as a save from before the record began it; such a record is marked `BeganAtLoad`, kept in the
    save (`began_at_load`), and its pages call its first day the chronicle's start, not the game's (`wiki.md`, section
    4, *A chronicle begun at a load*). So the record is always continuous from its first hour to now.
  - **A save that holds a record is read with the rule on** (`CSavePlaythrough.Read`, after the statistics' block, which
    every save writes first): before the record followed the rule a game could say `collect=no` and still record, and
    such a save keeps its Wiki. The statistics then are kept again from the load; a country's days between hold its last
    day's figures, as a day it was not there does (`CStatistics.RunDaily`). A save written since never holds both.
  - **Between machines** the rule is the host's, and reaches every machine twice: in the lobby's `O` line and in the
    game sent (`collect=`, and the block or none). Neither the rule nor the record is in the state's hash or anything a
    client must match (`multiplayer.md`, section 15), and in-step machines still write the same bytes, both with a block
    or both without.
  - The tool's `nostatistics` turns the rule off for a headless game as a host does (section 8); `noplaythrough` turns
    off the record alone, the statistics kept.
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
  leader, and an air unit or a fleet given another order (its kind or its province; from 2026-12-03) - and every
  brigade (made, moved to another unit); the battles being fought (a battle's start, with each side's
  strength, the first hour it is seen); the wars' sides (a war's start, a country joining or leaving, a war's end - one
  side empty); the ships sunk (`SunkShips`); and **every pact between two countries** (`CPlaythroughPacts`, from 4
  December 2026; `EPact`): alliances, non-aggression pacts, guarantees, military access, embargoes, influence, alignment,
  trade (a pair of countries sending goods one way on one route or more), lend-lease, technology shared and leave to run
  a debt - each made or ended told at the hour it happened in, whatever made or ended it: an offer, a script's effect, a
  declaration of war, a call to arms, an annexation, a puppet made, an exile. Set beside the hour before rather than told
  by each of the seventy-odd places that change a pact, so that none is missed. A pact begun and ended within one hour is
  not seen. The rows of an hour are told in a fixed order - by kind, then the two tags - so that a load tells them alike.
  **The pacts standing as the record begins** - a new game's, or a save's recorded before pacts were kept, at its load -
  are told then, `made` 2, with their own start where the game keeps one (`since`): the history's guarantees and
  alliances dated as their files date them. The hour they began to be kept is the record's own, `pacts_kept` in the save
  (`CPlaythroughPacts.KeptFrom`), not read from the rows: a game with no pact standing as it began has an empty table and
  still keeps them, its pages saying none rather than "Not recorded", and a load does not tell its pacts standing again. A
  save written before the key reads it from its first pact told standing. A look reads seven of the state's lists, each country's lend-lease and
  shares and every country's status towards every other, and sets them beside the last by key: 0.24 ms an hour on the
  base game's 1938 save of 101 countries and 0.40 ms on BlackICE's of 1 January 1941, 107 countries - half a percent
  of the 77 ms an hour of BlackICE's 1940 (`OpenHOI3.SaveCheck playthrough`, *the pacts' look of an hour*; section 8).
  **Trade is kept** after measuring it first: two thirds of the rows - 6,929 of 10,088 on BlackICE to 1941 - but some
  46 kB of an 85 MB save; a page shows it as one sentence (`wiki.md`, section 4, *Country*).
  **An ordinary hour's look is read beside the AI's phase** (2026-12-13, `CTick.RecordBeside`,
  `CPlaythrough.MayReadHourBeside`): on a thread of its own while the production and tech ministers, the placing of
  finished units and the unit AI run, where the record has begun, the hour turns no day and nothing is queued for
  removal. Those steps post and write nothing of the game but what the AI keeps for itself - its agents, plans, where
  its units are bound - which the look does not read; no command runs meanwhile, so nothing else writes the record; and
  with nothing queued the removals after the AI do nothing, so the look reads the world as it would in its place. A day's
  turn, whose look reads the countries' figures, the leaders and the intelligence too, the record's first look and an
  hour with a removal queued are read in their place. **What the look reads, and what those steps write, have to keep to
  that** - and it is held to, in a debugging build (the tests') and where kept answers are checked (`checkkept`): while
  the look runs aside, every telling of the record from any thread but the look's - an event, a loss, a removal, the
  pacts' and the battle analysis' tellings - is thrown; and what the look reads (every unit's owner, place, superior,
  leader, name, order or heading and brigades with their strength, the battles' sides, the wars' sides, the ships
  sunk, the pacts) is printed as the phase begins and set beside the same at the look's own place, after the removals,
  a difference thrown (`CPlaythrough.BeginLookAside`, `EndLookAside`; `PlaythroughTests`). A step of the AI added later
  that breaks the rule fails the tests and `checkkept`, where it would only have given odd rows. The rows the same, the
  record's digest the same after three days of BlackICE's 1960 save (`performance.md`, section 25).
- **A land unit setting out** (`unit_set_out`, 2026-12-08), at the same look: where its **heading** - the first province
  of its path (`CUnit.Path`, the one it is marching into), 0 for none - is other than the hour before's **in an hour it
  is in the province it was in**, a row with the heading: set out, turned, or stopped (0). Where it is in another
  province, `unit_moved` tells the arrival and nothing here does: a march that goes straight on from an arrival sets out
  at that arrival. A unit made, or in service as the record begins, with a heading is told setting out then, as made, as
  `unit_mission` tells an order. An air unit's and a fleet's are not kept: their orders are `unit_mission`'s. So a map
  video draws a division's move between two provinces over the hours it marched - from its set-out, or from its last
  arrival - where `unit_moved` alone gives only the hour it arrived; a record from before has none, and the video
  estimates. A heading changed in the province it was already marching to keeps its progress (`CMovement`) and is no
  row: the heading is the same. The heading is a look of the game's, so a save keeps the last look's where a command
  changed it since (section 5).
- **At a day's turn**: every leader (rank, skill, traits gained, leaving service, his country - from 2026-12-04) and
  every country (ministers, laws, technology levels, faction, overlord, and its capital - from 2026-12-04). A capital is
  moved by the `capital` effect, by a country losing its own (`CActingCapital`, which declares another) and by a release
  (`CRelease`, its first capital given back); the day's look catches every one of them, the row dated by the turn after
  the move, as a law's or a minister's is - two moves in one day are one row, from the first capital to the last.
- **As the record begins** (`TellStart`): where `capital_moved` holds nothing - a new game's first hour, or the first
  load of a save from before it was kept - every country's capital as it stands, a row whose `from` and `to` are both it,
  so that a page knows from which hour the table speaks for every capital; and where the whole record is empty, every
  country's technology levels (`technology_start`), the head start already bought.
- **Encirclements, at a day's turn** (`CPlaythroughPockets`): the supply network's region groups - the land a country
  and those fighting beside it hold in one piece (`supply.md`, section 3.1) - make a holder's land home where its group
  holds that holder's own acting capital; an ally's land beside it is not, so a colony joined for a while to an ally's
  homeland is never cut out of a home of its own. Land that draws on a depot without a capital of its own - a port its
  convoys supply - is home to its holders too: no pocket, so Italy's East Africa fed by sea is not encircled, and cut from
  the sea (its port taken; a blockade, where a mod has them) it is a pocket cut out of that home; a pocket supplied by
  sea again ends relieved. Until 2026-12-02 such land was told as a pocket "supplied by sea" (`by_sea`), which no pocket
  recorded since has. A **pocket** is a group that is no home, borders an enemy, holds land divisions of its holders, and was
  cut out of a home - some of its land was home at the day before's look, which keeps colonies, islands and landings
  out. **Its divisions** are its holders' units of the kind `division` - a garrison or a mod's corps troops among them,
  never a headquarters, a rebel's or an encircler's - counted where they stand, or, **on the move out of a province an
  enemy now holds, where they are going** (`CPlaythroughPockets.Place`): a division falling back keeps the province it
  left till it arrives, and the enemy may take that behind it. A rising's divisions make no pocket: the rebels hold no
  home to be cut out of. Until 2 December a division was counted where it stood alone: a BlackICE game's Khartoum
  pocket of 1942 "ended overrun" on 7 December as its six last divisions fell back out of Khartoum, taken behind them,
  into Wad Medani, its last province, where all six were destroyed over the next nine days uncounted; and 756 of the
  game's 776 pockets were risings. A save recorded before keeps those rows, which the Wiki leaves out (`wiki.md`,
  section 4). **It counts once it has lasted a week** (`LastsDays`): the front passing a division for a day or two is no pocket.
  Till then it is followed and nothing told; once it has lasted it is told from the hour it formed, with the divisions
  lost in it meanwhile, and one that never lasted leaves nothing. **A division is lost in it** where it leaves the game
  having been among its divisions at the last look, or standing in its land and of the trapped side - its main holder's,
  or a country's not at war with it and no rising's (`CPlaythroughPockets.Trapped`): an encircler's division lost
  attacking into it was not in it, and from 2 December 2026 has no row (a save recorded before may keep one, which the
  Wiki's page leaves out by the war's sides) - one cut off as it falls back out of a
  province taken since stands in none of the pocket's land. It keeps its number while it shares land with what it was (a pocket cut in two goes on as its larger part), and
  ends when nothing does (`CPlaythroughPockets.Judge`): **relieved** where half its land is in one piece with a capital
  again and its holder holds some of that piece - an ally's capital as well as its own, so that Japan's armies in China
  joined to Manchukuo's land again are relieved; **joined** where half its land goes on in another pocket, two having
  met; destroyed where none of its units is left; broken out of where some of them stand on such land; overrun
  otherwise. Until 2026-12-02 only the holder's own home relieved, and pockets that met were overrun: a tester's game
  showed Japanese pockets of 121 divisions in China "overrun" again and again, each linked to Manchukuo's land once more.
  A save recorded before keeps those ends. **For its map** (`wiki.md`, section 4) a pocket keeps, while it is followed,
  its land on the day it formed and its land on the first day it held the most divisions, with that day's hour and
  count (`CPocket.Saw`); as a numbered one ends, `pocket_province` is written: its land at each stage - formed, largest,
  last - a row a province, each with the hour the stage stood so and the divisions it held then (`StageRows`); its last
  land is the last look's, a day before the look that found it gone, and dated so - until 2 December it was dated by
  the end, the day after the divisions it counts were seen. The
  rows are all written at the end's hour, as a table's rows are in time order; the stage's own hour is a column. A
  pocket read from a save made before these were kept has its land as it then stands for its land as it formed, and its
  first look after the load for its largest. The network read is the game's own where it
  is current, else one made beside it as a screen's look makes one (`CSupplyNetworks.Build`), which changes nothing.
- **At a month's turn**: every unit's strength, province, theatre and front; every theatre (`theatre_month`); every country's IC, manpower and stockpile,
  and its home front - national unity, dissent, war exhaustion, neutrality as it is and as threat leaves it, the threat
  it feels from the country it fears most (`MostThreatening`) and that country, the most threat any country feels from
  it, its officer ratio and its IC's six shares - and each party's popularity (`party_month`, a party of none no row);
  every theatre's fronts with the enemy each faces and their provinces; the month's strength lost, by unit and cause;
  the month's replacements, by country and kind of unit (`country_reinforced`, below).
- **Each day**, at the day's turn: what each land-owning country knows of every other land-owning one (`intel_change`),
  a row only where it changed since the pair's last.
- **Where the game tells it**, because reading once an hour cannot see it:
  - a unit taken out of the game, and **why** - every caller of `CCombatRetreat.RemoveFromGame` and
    `CPendingUnitRemovals` passes an `EUnitRemoval` (merged, disbanded, no retreat, shattered, sunk, passenger lost, cut
    off, landless, base lost, air unit lost away from base, annexed, exiled, rebels gone, script); a unit the record
    never saw - made and removed within one hour, a convoy's fleet for a raid - is passed over. **Its brigades go with
    it** (`brigade_removed`, from 2026-12-04), each with the unit's reason - a fleet's ships but, which the game puts on
    the list of the sunk and `ship_sunk` tells;
  - **a brigade taken out of a unit that stays** (`CPlaythrough.BrigadeRemoved`, from 2026-12-04): a script's
    `remove_brigade` (script - a ship so taken goes on the sunk list, as above), an upgrade order taking it out to be
    built again as another type (`CUpgradeRegimentCommand`; upgraded, a reason of `brigade_removed` alone), a passenger
    losing its first brigade at sea to an overloaded fleet (`CTransport.CheckOverload`; passenger lost). A brigade the
    last look saw, in no unit at the next and told nowhere, is told then as gone unexplained (reason 0), by its id - a
    ship sunk since but, `ship_sunk`'s. A brigade made and gone within one hour is passed over, as a unit is;
  - **a country's replacements** (`country_reinforced`, from 2026-12-04): the reinforcement pass, once a unit's
    brigades have been brought back for the day (`CReinforcement.Run` spending, never its count of the need - which a
    loaded game's entry runs, `CProduction.RunNeedsAtLoad`, setting the game's own figure of the day to nought), tells
    the strength they gained and the manpower it took - the game's `ReinforcementManpowerUsed`, unit by unit; and a
    production line delivering a unit (`CBuildQueue`, as `produced`) tells its brigades' strength, but not a line that
    builds a brigade again as another type, the brigade it replaces having left with nothing lost. Summed by the paying
    country and the kind of unit (`EUnitKind`) - a unit lent to another country is reinforced by its lender, and
    counted for it - until the month's turn, with `losses`;
  - **strength lost and why** - `CStrengthTrace.Lost` where strength is taken off a brigade, ship or air wing: a battle's
    settling, a bombing's, a nuclear bomb's, passengers of a hit transport, the day's attrition and rotation, a shattered
    retreat (`ELossCause`); summed per unit, cause and month, as one row a loss would be some 12 million rows in 1936-1944;
    and where it is a battle's - each settling passes the battle it settles, a land unit in two battles losing in each
    what that battle's settling takes - summed per battle and unit too, so that a battle's losses are each country's
    own whatever its kind. A land battle's units' losses, a hundred men a point, are its sides' own counts;
  - a battle's **war**, found as it is first seen - the war its two leading countries are on opposite sides of, else
    the first any two of its countries are (`CWarSides.Between`) - and again at its end if none was. Where two wars
    hold the pair on opposite sides at once, `Between` gives the one first in `CGameState.Wars`, so the lower-numbered
    war takes the battle. This is kept; the later war's page says where its battles were counted (`wiki.md`, section
    4). In BlackICE's 1952 game the War of Italian Aggression has none of its own: Italy joined the War of German
    Aggression on Germany's side the same hour it declared war on France;
  - **a unit leaving a battle** (`CCombatSide.Remove`), with its damage dealt and taken before it is forgotten, and **a
    battle's end** (`CCombats.Finish`), with every unit still on each side, its damage, every country of each side and
    each side's commander, before the units are let go - a convoy raid's fight passed over, being no battle of the
    game's list and never finished, and told as the raid;
  - **a convoy raid** (`CConvoyRaid.Resolve`), fought or found too strong - which is no battle of the game's list, and
    which the battle record keeps as a plain naval battle: the raider, the convoy's owner and route, its escorts and
    transports before and after, the raider's losses;
  - **damage dealt in every battle** (`CDamageTrace`; in the air, in a bombing and at sea from 2026-12-03, on land from
    2026-12-04): each shot of an air battle
    (`CAirFire`), a bomber's (`CBomberFire`), a ship's at sea (`CNavalFire`) and a unit's anti-aircraft guns' in a
    bombing (`CAntiAircraft`) that lands is told with what it put on its target's notes and who fired it; and as each
    brigade, ship or wing is settled in such a battle (`CAirBattle`, `CBombing`, `CNavalLosses`, a land unit bombed in
    `CCombatDamage.SettleUnit`), what its notes were and what settling really took off it. What was taken is the
    target's taken in the battle settling it, and is shared out to the shots of the hour on it, each by its part of the
    notes - over the notes, where some came from no shot told of (a province's guns) - each credited in the battle it
    was fired in, as `CBattleDamages` shares a land battle's (organisation as the target unit's average, over its
    brigades). **A land battle's** shot is asked of a unit, which spreads it over its brigades (`CLandFire`,
    `CCombatDamage.Take`): it is told as asked of the unit (`ShotAtUnit`), and the unit's settling in the battle
    (`CCombatDamage.SettleUnit`) as its brigades' notes, strength and organisation summed (`TakenUnit`) - so that what a
    unit dealt is told for every land battle it fights, two at once as well, where the game's own count
    (`CBattleDamage`, the battle window's tooltip, left as it is) keeps one battle a unit and starts again at a shot from
    another. Until 2026-12-04 the record wrote a land battle's damage from that count, losing what a division dealt in
    one battle up to a shot from the other. A convoy raid's fight is passed over.
    The shots are the record's for the hour alone, every one settled within it; **the sums per battle and unit are kept
    until written with the unit's `battle_unit` row**, and in the save while the battle is fought (section 5). Until
    2026-12-03 the record kept no damage dealt beyond land battles (section 7). Not `CBattleDamage` widened: it holds one
    battle a unit and is the land battle window's tooltip, so a division bombed while it fought would have lost its land
    battle's figures there and in the record;
  - **what bombs take off a province** (`CProvinceBombing.Bomb`): each wing's run, a building's level, goods lying there
    or the day's making of them, summed by unit and target over the bombing and written as the unit leaves it or it ends
    (`bombing`), kept in the save while it is fought;
  - **a land unit boarding a fleet or an air unit** (`CMovement` as it marches into the sea, `CLoadUnitCommand`,
    `CLoadOnPlaneCommand`) **and getting off** (`CTransport.GetOff`, `CAirTransport.Release`): where it boarded, where it
    came ashore - the land its way goes on to where it is put off at sea on its way ashore, the port its fleet is entering
    (`CTransport.Follow`) - and whether that was a landing on an enemy's ground - from the sea onto land an enemy of its
    owner holds (`CMovementRules.IsEnemyIn`, asked before it steps ashore), or dropped onto one (`WasParadropped`). Passengers handed
    to the fleet theirs is merged into (`CUnitMerge`) are not told: their getting off names the fleet they left in;
  - **a province changing hands** (`CProvinceHands.SetController`), every one, peaceful or not; and **changing owner**
    (`CProvinceHands.ChangeOwner`), with how (below);
  - **how a war is left and land changes owner** (`ESettlement`): what may end a war or move land says what it is doing
    for as long as it runs (`CPlaythrough.Settling`, read by nothing in the game) - a peace accepted (`CPeace.Apply`), a
    surrender with its `on_surrender` events and its capitulation (`CSurrender.RunDaily`, `CCapitulation.Capitulate`),
    an annexation (`CAnnexation.Annex`), a puppet made (`CPuppets.Make`), a release (`CRelease.Release`), a script's
    `end_war`, `leave_faction` or `secede_province` - with its two parties, and the innermost tells - a capitulation
    whose war goal annexes is an annexation - but a script's effect run inside another is that other's: an
    `on_surrender` event's `end_war` is the capitulation. **A country leaving a war** (`CWarSides.Leave`) is told as it
    leaves, how and to whom - the other party - and the war's end with it where its side is empty, so that the hour's
    look tells it no more; a war's end the record was told no leaving of is told by that look, how not known. A war
    begun and left within one hour is the look's, its sides as it finds them;
  - **a war found over, and the landless taken off at a load** (2026-12-07). The first look takes the wars' sides as its
    baseline and tells nothing, and the game never takes a war off `CGameState.Wars` (`war.md`, section 1), so a war
    already over as the record begins - a save from before the record, or made with it off, or the original's, and a
    new game's at a bookmark whose entry emptied a side - would stay open in the record for good. **Each war the record
    holds as over with no end of its own told** - a side empty as it begins, or as it goes on from a save that had not
    told its end - is written `war_ended` at that hour, how **`BeforeRecord`**, no country and no one by: when it ended
    is not known, and the hour is only when the record found it over. Once a war: a later load finds its end told.
    **Entering a loaded game takes each country owning no land and not in exile off its wars**
    (`CWarSides.RemoveLandless`, `war.md`, section 4) before the record goes on, which once left those leavings, and the
    war ends they made, untold for good. The loader now hands the record each war's sides just before
    (`CPlaythrough.KeepSidesAtEntry`); where the record goes on from the save's rows it takes those as its baseline, sets
    back the save's open hour over them, and then tells, at the load's own hour, each country the entry took off a side
    it had - in the entry's order, a country's every war before the next's, how and by whom not known, and a war's end
    where that leaving emptied its side, as `LeftWar` would have told them going on. Nothing is saved: a second load finds
    the sides as the first left them, and tells nothing. A new game's entry runs before the record begins, so its
    landless are not told leaving - they are on no side the record ever saw - and a war they emptied is `BeforeRecord`;
  - **a surrender** (`CSurrender.RunDaily`), before its capitulation: to whom, in which war, the share of its cores'
    victory points occupied and its national unity;
  - an annexation (`CAnnexation.Annex`), an event fired, a decision taken (`CGameState.RaiseEventFired`,
    `RaiseDecisionTaken`);
  - **what a war's end gave** (from 4 December 2026, `CPlaythroughPacts`): **each war goal enforced**
    (`CWarGoalEnforcement.Enforce`, at a capitulation - `war.md`, section 13): its war, actor, the country it was
    enforced on and its type, whether the capitulation made it up - a `conquer` of the victor's where none of the war's
    passed, a `puppet` for a vassal - which the record tells by its not being among the war's goals; whether its actor
    made peace by it; whether the country was annexed, went into exile or was made the actor's puppet by it; the changes
    of owner of the country's provinces while it was enforced, which are `province_owner`'s rows of that hour; and the
    region and third country it names. **Each peace accepted** (`CPeace.Apply`): its war, who offered it, who accepted
    and how many provinces changed owner by it - again `province_owner`'s rows of that hour, `how` Peace. **Each
    government going into exile or coming home** (`CExile.Enter`, `CExile.Leave`), whatever sent it: a goal, a script's
    `government_in_exile`, a liberation. A puppet made and an annexation are `overlord` and `annexed`, and each country's
    leaving `war_side`, as before: the new rows say what brought them, and link to them by hour and country rather than
    copy them.
- **Why a land battle went as it did** (`CPlaythroughBattleAnalysis`, told by `CBattleTrace`; 2026-12-04): from inside
  the battle's hour, read and never changed - nothing drawn, nothing set. As each front unit fires (`CLandFire.Fire`), the
  shots it brings against the target it drew and the list the hour made for it (`landcombat.md`, section 4): each thing on
  the list is multiplied in again, as `CCombatModifiers` did, and what each step changed of the unit's attack - weighted by
  the shots it brought - and of its defence - weighted by its defensiveness or toughness - is added to that thing's line;
  so the lines take what was brought to what was fired, exactly, in the game's order. As each shot is rolled for
  (`CLandFire.Hits`), whether the target met it with its defence, whether it landed, and its chance of landing as it stood
  before its rolls (`CLandFire.LandingChance`: the better chance while the defence's whole part lasts, the worse after,
  and between them for the shot the defence's fraction may still meet) - their sum is the dice's average, its
  expectation exact. The two chances are the ones `Hits` rolls against, read once for all of a unit's shots at its target
  (`CLandFire.ChanceToAvoidMet` and the define beyond it) and handed to both: until 4 December 2026 the record read the
  two defines by name and the owner's technology again for every shot, some 10% of a land battle's hour in a large war,
  and on BlackICE's 1944 save the combat step took 21 ms an hour where it now takes about 19 - every midnight's hash
  the same before and after, and with the record and without it. The roll that picks a unit's target and the damage dice are left out. At the top of the hour, each
  side's front, reserves, strength and organisation at the start of each day of fighting; after the tactics are picked,
  each side's (`landcombat.md`, section 11). Summed per battle, side and factor - never per unit or hour - kept in the save
  while it is fought (section 5) and written as `battle_fire`, `battle_factor`, `battle_tactic` and `battle_day` at its
  end. **A land battle a save from before had open has none**: its tally would start part way, so it is left out,
  as is every land battle open in a save without the record. A save made while such a battle is still
  fought lists it (`partial_analysis`), so that it stays without one over any number of saves and loads.
- **Each ship in a battle at sea** (`CPlaythroughShipDamage`, told by `CDamageTrace.Settled`; 2026-12-07): each round
  settles every ship of each side, hit or not (`CNavalLosses.Settle`, `navalcombat.md`, section 5), and the record reads
  what the settling took off it - so the first settling of a ship in a battle gives its strength and organisation before
  it, and each one after its strength and organisation now, the battle's fleet, owner and side, and adds what was taken.
  Read and never changed, as the rest of this section. Written as `battle_ship` rows, a ship a row by its id, as its fleet
  leaves the battle (`CCombatSide.Remove`: beaten, sailed off, or its last ship sunk) and for every ship still kept as the
  battle ends (`CCombats.Finish`, while its units stand on its sides), with its **fate**: sunk where its strength at its
  last settling was under what keeps a ship afloat (`CNavalLosses.LeastStrengthAfloat` - the rule `RemoveSunk` sinks it
  by, so exact); else gone from its fleet (`Gone`) where the fleet no longer holds it - sunk by aircraft over the same
  sea between rounds, or moved to a fleet outside the battle; else gone with its fleet before the end (`Left`), or there
  at the end (`Stayed`). A side that loses falls back as the battle is concluded, before it ends (`CNavalBattle.RetreatAll`),
  so its fleets' ships are `Left` in the hour it ended; a battle broken off ends with both sides' still there. What the
  settling took is this battle's fire alone: aircraft attacking the same fleet in a bombing of their own take strength off
  a ship between rounds too, so a ship's start less its end may be more than it took - on the base game's 1942 run of
  section 8, in 13 of 30 battles. A convoy raid's fight is no battle (above) and has none. **A battle at sea a save from
  before had open has none**, as a land battle has no analysis: its ships would start part way. A save made while it is
  still fought lists it (`partial_ships`), so that it stays without over any number of saves and loads.
- **From where it starts**: the game as made (`CGameStateLoader.LoadStart`), as loaded (`CSaveLoader`), or as made
  enhanced by a tool (`CToolRules`), is set aside without telling anything; the record tells what happens after.
- **A country's month** (`country_month`) only while it holds land: an annexed country's figures stood still or grew
  unseen, and were written on (2026-12-02).
- **A month's replacements** (`country_reinforced`, 2026-12-04): written at the month's turn as `losses` is, so a row is
  the month before's - the day's passes of the hour the month turns in among them, as that hour's losses are. Every
  country in the game's order, a row for each kind of unit it put anything into, and a row for its divisions, noughts
  where nothing, for every country holding land: a month recorded always has rows, and a country with none in it put
  nothing back. **A month the tally began part way through writes nothing**: a save with no record's block, or one
  written before the table was kept (no `reinforced=yes`), loaded within a month - the Wiki reads that month as not
  recorded rather than as a part of one. The tally and whether its month is whole are in the save (section 5).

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
| `unit_moved` | `*unit province` | each hour it is in another province: the hour it arrived; when a land unit set out is `unit_set_out`'s (below) |
| `unit_parent` | `*unit *from *to` | its headquarters |
| `unit_leader` | `*unit *from *to` | leaders by id |
| `brigade_created` | `*brigade *unit *$owner $type $name` | brigades, ships, air wings |
| `brigade_moved` | `*brigade *from *to` | merges, splits, transfers |
| `ship_sunk` | `*brigade *$owner $type *by *battle` | by: the brigade that sank it; battle: the one it lost strength in that hour, 0 for none |
| `losses` | `*unit *$owner cause strength` | a month's, cause: `ELossCause`; written at the month's turn, so a row is the month before's; the owner the unit's as it lost (2026-12-02: before, its owner at the turn - none for a unit destroyed in the month) |
| `unit_month` | `*unit *$owner strength *province theatre front organisation experience` | front: its place in its theatre's, -1 for none; organisation and experience its brigades' averages in thousandths of a point (`CUnitTotals.AverageOrganisation`, `AverageExperience`), from 2026-12-03 - an older save's months read nought in both |
| `battle_started` | `*battle kind *province attacker_strength defender_strength weather temperature frozen mud night season *attacker_theatre *defender_theatre` | battles are numbered as first seen; the province's weather then - its picture (`EWeatherPicture`, worked out as the map works it out), temperature in thousandths of a degree, frost and mud in thousandths, night 1 or 0, season (`CProvince.Climate`); the theatres of the province fought over and of the first attacker's |
| `battle_ended` | `*battle kind *province *attacker_leader *defender_leader winner attacker_losses defender_losses *war weather temperature night` | winner 1 attacker, 2 defender, 0 none; losses: each side's own count, which mixes men, ships and strength by kind; war: its number, 0 for none |
| `battle_country` | `*battle *$country side` | every country of each side, 1 attacker, 2 defender - the record's own list (`CPlaythrough.CountriesOf`, 2026-12-05): every country the game put on the side, in its order, and every owner a unit on it had at an hour's end, kept by a save (section 5). The game keeps a side's countries when their units leave, but the original's save does not, and a load makes them again from the units still on the side: until 2026-12-05 a country whose units had all left before a save was missing from its battle's rows after a load - Italy's fleet gone from a sea battle, saved, loaded and ended: GER 1, ENG 2, where the game played through wrote GER 1, ITA 1, ENG 2 (`PlaythroughTests`). The Wiki's battles still being fought read the same list (`OpenBattles`, section 6) |
| `battle_unit` | `*battle *unit *$owner side *leader strength_dealt strength_taken organisation_dealt organisation_taken strength_lost` | side: 1 the attackers', 2 the defenders' - the side's list the unit is on, or, for one on neither - that left the battle and had its fire or its losses of the hour settled after, a second row written at the end - the side its owner fought as (`CPlaythrough.SideOf`: the attackers' where the owner is among their countries and not the defenders' - the record's lists, as `battle_country`'s, so that a load leaves it the same). Until 2026-12-05 a unit on neither list was the defenders', so an attacker that left could have a second row on the wrong side; the Wiki reads a unit's side by its owner (`wiki.md`, section 4, *Battle*). Dealt and taken: the record's own (section 2) - in a land battle dealt a thousand times finer than taken (`CBattleDamage.Fine`), as the game's own count was kept there before 2026-12-04, so that an older save's land rows read the same; in an air battle, a bombing and a naval battle the record's own (section 2; from 2026-12-03, an older save's none), **in thousandths, as taken** - a fighter group's dealt over a long air war would pass a 32-bit column a thousand times finer; organisation dealt as its targets' units' averages, taken summed over its brigades, in either; strength_lost: what the unit lost in this battle, every kind, the record's own count; at the end, the units on each side in their order, then those that lost strength in it and are on neither side by their id - as a save keeps them, so that a load changes no order (2026-12-02: before, in the order they first lost) |
| `convoy_raid` | `*unit *$raider *$convoy *province start end escorts_before escorts_after transports_before transports_after raider_losses beaten_off *war` | a convoy's escorts sunk are on `ship_sunk` too, with no battle |
| `province_controller` | `*province *$from *$to` | every change of hands (`CProvinceHands.SetController`), told before it is made |
| `theatre_month` | `*$country *theatre provinces *headquarters *province hot` | every theatre a month: its land, its HQ unit, its province of most victory points, whether it faces an enemy |
| `pocket_started` | `*pocket *$country *$encircler *war *province provinces divisions men by_sea formed` | an encirclement that has lasted a week, told then: its main holder, the holder of the enemy land beside it, its province of most victory points, its size as it formed, whether a port still supplies it, the hour it formed |
| `pocket_ended` | `*pocket outcome provinces divisions men` | outcome: `EPocketEnd` - relieved, broke out, destroyed, overrun, joined (another pocket), other |
| `pocket_unit` | `*pocket *unit *$owner reason lost` | a division of the trapped side lost in a pocket, why (`EUnitRemoval`) and the hour it was lost - those lost before the pocket had lasted told as it has |
| `pocket_province` | `*pocket stage *province at divisions` | written as a numbered pocket ends, at the end's hour: its land at each stage - 0 as it formed, 1 on the first day it held the most divisions, 2 its last, at the look before the end's - a row a province, with the hour the stage stood so and the divisions it held then; what its map in the Wiki is drawn from |
| `leader_rank` | `*leader from to` | 0 to a rank: put in service |
| `leader_skill` | `*leader from to` | |
| `leader_trait` | `*leader $trait` | |
| `leader_left` | `*leader *$country` | out of service: `kill_leader` |
| `leader_country` | `*leader *$from *$to` | a commander's country changed, as the day turns. Nothing in the game moves one today - not an annexation, a release or an effect - so the table is empty; it keeps a page exact should anything come to. From 2026-12-04 |
| `war_started` | `*war *$attacker *$defender` | a war's number: its place in `CGameState.Wars`, from 1, which it never leaves. No name: the war keeps its own in the save, and a declared war's is a key, two adjectives and an order the simulation cannot write out in any one language - a page asks the war (`CWarText.Name`; `War(n).name`, section 6). Until 2 December 2026 a `$name` column stood second, the war's debug string; dropped before the record was merged (below) |
| `war_side` | `*war *$country attacking joined how *$by` | joined 1, left 0; how (`ESettlement`) and to whom it left, 0 for a joining and where not known |
| `war_ended` | `*war how *$country *$by` | a side empty: how, the country whose leaving emptied it, and to whom - who annexed it, the other party of a peace. How `BeforeRecord` (7, from 2026-12-07; section 2): found over as the record began or went on, no country and no one by, its hour when it was found so and not when it ended - a reader of an older build takes it as a way it does not know |
| `surrender` | `*$country *$to *war occupied unity` | a surrender, before its capitulation: the share of its cores' victory points occupied, in thousandths; its national unity |
| `province_owner` | `*province *$from *$to how` | every change of owner (`CProvinceHands.ChangeOwner`), told after it is made; how: `ESettlement` |
| `country_month` | `*$country ic manpower supplies fuel money crude_oil metal energy rare_materials unity dissent war_exhaustion neutrality effective_neutrality threat $feared threat_posed officers ic_lend_lease ic_consumer ic_production ic_supplies ic_reinforcement ic_upgrades` | the home front in thousandths of a point - threat the one felt from `feared`, threat_posed the most any country feels from it; officers the ratio, 1000 all; the IC's shares in thousandths of the whole |
| `party_month` | `*$country $party popularity` | each party's popularity a month, in thousandths of a point, by its ideology's name; none, no row |
| `minister` | `*$country $post *minister from` | from: the minister the post was taken from, 0 for none - so that who held it as the record began is known. From 4 December 2026: an older save's rows read 0, not known |
| `law` | `*$country $group $law $from` | from: the law it replaced, 0 for none. From 4 December 2026, an older save's 0 |
| `technology` | `*$country $technology level` | a level changed, as the day turns; a level only ever rises, and one raised two at once (a release raising a country to its oppressor's, an effect) is one row |
| `technology_start` | `*$country $technology level` | every level above nought each country holds as the record begins, written only where the whole record is empty then (`TellStart`): what the `technology` rows are counted from, so that a country's levels at any hour - a formed country's at its forming too - are this and its rows. An older save's record, begun before, has none. From 2026-12-04 |
| `faction` | `*$country $from $to` | |
| `overlord` | `*$country *$from *$to` | |
| `annexed` | `*$country *$by` | |
| `capital_moved` | `*$country *from *to` | a country's declared capital (`CCountry.Capital`, not the acting one) changed, as the day turns: the provinces, 0 for none. The first rows, written as the record begins to keep it (section 2), have `from` and `to` alike: each capital as it stood then. From 2026-12-04 |
| `event` | `*$country event *province` | |
| `event_answer` | `*$country event option by` | the option chosen, by its place in the event's list, as the answer is executed - a person's, the AI's, or one made when time ran out; by: who (`EEventAnswerer`) - 1 the AI (a country nobody plays, a headless game's stand-in, or a person's whose windows are not shown), 2 a person by the window, 3 time ran out; read from the game as the answer runs, before the event leaves the open ones: open for a person, his; open for a stand-in, the AI's; not open, for a country a person plays whose windows are shown, time ran out (the hourly pass takes it off as it answers); else the AI's. From 4 December 2026 - an older save's answers read 0, not known |
| `decision` | `*$country $decision by` | by: who took it (`EDecisionTaker`) - 1 the AI (a country nobody plays, or a headless game's stand-in), 2 a person (a country a person plays whose diplomacy he has not handed to the AI), 0 not known: a country a person plays whose diplomacy is handed over, its foreign minister and the person both able to take one. Read from the game as the order runs (`CExecuteDecisionCommand`), so every machine and a replay agree. From 5 December 2026 - an older save's decisions read 0 |
| `front_month` | `*$country theatre front *$enemy hot provinces` | |
| `front_province` | `*$country theatre front *province` | |
| `bombing` | `*unit *$owner *province *battle $target kind damage` | what a unit's bombs took off a bombing's province (`CProvinceBombing.Bomb`), summed over the bombing by target and written with its `battle_unit` row - as it leaves the bombing or it ends; kind: `EBombingDamage` - 0 a building's level (target: the building's key), 1 goods lying there, 2 the day's making of them (target: the goods' key, `supplies`, `metal`...); damage in thousandths of a level or of goods. From 2026-12-03 |
| `unit_mission` | `*unit order *province` | an air unit's or a fleet's order each time its kind or its province changes, at the hour's look: order `EUnitOrder`, 0 none - its end; the province it is for. A land unit's orders are its moves, which `unit_moved` keeps, and are not here (section 8). A unit made or in service as the record begins is told with its order where it has one. From 2026-12-03 |
| `unit_carried` | `*unit *carrier boarded *province landing` | a land unit boarding (1) or getting off (0) a fleet or an air unit (section 2): the province it boarded from or came ashore in; landing 1 where it got off onto an enemy's ground - from the sea, or dropped. From 2026-12-03 |
| `ship_hit` | `*battle *unit *ship` | an enemy ship a unit's fire took strength off in a battle beyond land (`CDamageTrace`), the ship by its brigade id: a row the first time it is hit in that battle - the record's battle, an engagement - however often after, told as the hit lands; the battle's pairs kept until it ends, and in the save while it is fought (section 5). What the Wiki counts ships hit from, each ship once over a battle or a unit's service: a ship's strength is its type's own pool - 100 in the base game, 110 to 200 by type in BlackICE - so no sum of points says how many ships. From 2026-12-04 |
| `battle_fire` | `*battle side unit_hours brought fired landing stand_brought stand_had stand_landing shots met beyond hits expected` | a land battle's side (1 attacker, 2 defender) summed over the battle (section 2, *why a land battle went as it did*): the hours of a unit on the front firing at a target; the shots they brought against the targets each drew, before the hour's factors; what they fired; what a landing's progress changed of it after the factors; the same three for the shots they could meet with their defence (defensiveness where defending, toughness - counted twice, the original's - where attacking); the shots rolled for, met by the target's defence, beyond it, and landed; the dice's average of those landed. Shot figures in hundredths of a shot, the average in hundredths of a hit. Written at the battle's end. From 2026-12-04 |
| `battle_factor` | `*battle side $factor unit_hours figure attack defence` | each thing the hour multiplied in on that side, by the original's name (`BM_TERRAIN`; the engine's own name for one it has none for): the unit-hours it was on a firing unit's list; its figure summed over them, in thousandths (−500 is half off); what it changed of the side's attack and of its defence, in hundredths of a shot - each unit's own step as the hour multiplied it in, in the game's order. So `brought` + every `attack` + `landing` = `fired`, each rounded on its own. From 2026-12-04 |
| `battle_tactic` | `*battle side $tactic at round first countered skill` | each side's tactic as picked, where both sides picked: at the start of each day of fighting, and where a pick in between gave a side another; at: the hour; round: the battle's rounds by then; first 1 where that side picked first (its leader the less skilled, the attacker of two alike); countered 1 where the other side's tactic counters it, so that it adds nothing; skill: its highest ranked leader's. From 2026-12-04 |
| `battle_day` | `*battle side at round front reserves strength organisation brigades` | each side at the start of each day of fighting (rounds 0, 24, 48...) and at the battle's end: its units on the front and in reserve, its brigades' strength and organisation summed in thousandths, its brigades. From 2026-12-04 |
| `produced` | `*$country $type *unit *brigade` | a brigade, ship or air group a production line delivered to its country's deployment queue (`CBuildQueue`, as it delivers a unit - `CPlaythrough.Produced`), a row each, by type: what a country built, told apart from what came into service by an event or stood at the start. From 2026-12-04 |
| `country_reinforced` | `*$country kind strength manpower delivered` | a month's replacements (section 2), by the paying country and the kind of unit (`EUnitKind`: 4 divisions, 5 fleets, 6 air units, 0-3 headquarters): strength brought back by reinforcement and the manpower it took, in thousandths (manpower's thousandths are men), and the strength of the units production delivered, a line building a brigade again as another type left out. Written at the month's turn, a row the month before's; a divisions' row of noughts for a country holding land that put nothing back. Strength in the unit `losses` is in, so that the two set beside each other say whether a country kept up. From 2026-12-04 |
| `brigade_removed` | `*brigade unit reason` | a brigade, ship or air wing leaving the game (section 2): the unit it was in, and why (`EUnitRemoval`: its unit's reason where it went with its unit; script, upgraded or passenger lost where it went alone; 0 told nowhere). A ship on the list of the sunk has none - `ship_sunk` tells it. From 2026-12-04 |
| `pact` | `*$country *$other pact made since` | a pact made (1) or ended (0) at the hour's look, or standing as the record began keeping pacts (2) (section 2); pact: `EPact` - 0 alliance, 1 non-aggression pact, 2 guarantee, 3 military access, 4 embargo, 5 influence, 6 alignment, 7 trade, 8 lend-lease, 9 technology shared, 10 leave to run a debt; country the one that holds it - the guarantor, the one whose units may enter the other's land, the embargoer, the influencer, the one aligning towards the other's faction, the sender of goods, the giver of lend-lease or technology, the one that may run a debt with the other - and an alliance's and a NAP's two in tag order; since: its own start as the game keeps it, an hour - an alliance's, a NAP's, a guarantee's, an embargo's, an influence's, an alignment's, the first trade route's of a pair - else 0. From 2026-12-04 |
| `war_goal` | `*war *$actor *$country $type unasked peace annexed exiled puppet provinces $region *$third` | a war goal enforced at a capitulation (section 2): unasked 1 where the capitulation made it up; peace 1 where its actor made peace by it; annexed, exiled, puppet 1 where it did so to the country; provinces the changes of owner of the country's provinces while it was enforced (`province_owner`, that hour). From 2026-12-04 |
| `peace` | `*war *$actor *$recipient provinces` | a peace accepted: who offered it, who accepted it, and the provinces that changed owner by it (`province_owner`, that hour, how Peace). From 2026-12-04 |
| `exile` | `*$country entered` | a government gone into exile (1) or come home (0). From 2026-12-04 |
| `battle_ship` | `*battle *ship *unit *$owner side fate strength_start strength_end organisation_start organisation_end strength_taken organisation_taken` | a ship in a battle at sea (section 2, *each ship in a battle at sea*): its fleet as last settled, its owner and side (1 attacker, 2 defender) as first settled; fate `EShipFate` - 0 there at the end, 1 gone with its fleet before the end, 2 sunk, 3 gone from its fleet afloat; its strength and organisation before its first settling and after its last, in thousandths; what the battle's settling took off it, summed. Written as its fleet leaves the battle, by ship, and at the battle's end for the rest, by ship. A ship whose fleet leaves and comes back has two rows. From 2026-12-07 - a battle at sea before, or open in a save from before, has none |
| `unit_set_out` | `*unit province` | a land unit's heading - its path's first province - changed in an hour it arrived nowhere, or as it is made (section 2): province 0 is a stop. An arrival is `unit_moved`'s alone, and a march going straight on from it no row here. From 2026-12-08 - a record from before has none |
| `intel_change` | `*$country *$target spies factor allied` | written at every day's turn for a pair of countries only where its state differs from its last row's (`CPlaythroughIntel`, 2026-12-12): `allied` 1 where they share their intelligence (`CProvinceIntel.SharesIntel`; then `spies` and `factor` 0, which the Wiki does not read); else, where the country holds at least one whole spy there (`spies >= 1000`, in thousandths) and `factor` - `CCountryIntel.Factor(state, country, target)` in thousandths - is above nought, the two; else none, `0 0 0` - a spy of factor nought or below gives the year's lag every reader has. A pair whose first country holds no land or has no stockpile, or whose second neither holds land nor is a government in exile, is none - a government in exile is known of, as the Wiki counts its spies and allies today (since the review of 12 December 2026; it was none with every country holding no land, and what spies there gave fell back once they were gone). So a row holds from its day to the day before the pair's next: spies placed and taken away within a month leave their two rows. The pairs' last rows are made again from the table as the record begins, so a game saved and loaded writes what it would have written. Every country's rows, not only a player's: a save may be played on as any country, and its Wiki reads that country's from the start. Read for the day the Wiki's reader knows a country to, which never goes back, and the day each revision was collected (`wiki.md`, section 10); excluded from the simulation hash and play checksum like every table here, and round-trips through `CSavePlaythrough`. It took the place on the same day of `intel_month`, a row a month for each pair the Wiki could read, written by a branch never released: a save's `intel_month` is passed over unread |

## 4. In memory

A table is a column of 32-bit numbers a field (`CPlaythroughColumn`) - never an object a row - and, for each indexed
column, the rows of each value. The rows are recorded in time order, so the rows of some hours are a range found by
halving (`FirstAtOrAfter`), and "the rows of unit 1234 between 1941 and 1943" is a lookup in the unit column's index.
Nothing scans the record for a question that has an index. Section 8 has what a 1936-1945 game's takes.

Until 4 December 2026 every column doubled and nothing was cut: on BlackICE's save of 1 January 1945, 15.5 million rows,
the record's columns and indexes took 709 MB, `battle_factor`'s 304,800 rows in columns of 524,288 and `unit_leader`'s
4.5 million rows 207 MB; cut to hold their rows exactly once a save was read (`CPlaythroughTable.TrimExcess`), 484 MB,
`unit_leader` 125, and the process after the load 1,652 MB where it was 1,874 (measured 4 December 2026). On 10 December
2026 the record of BlackICE's game of 1 January 1960 - 56 million rows in 65 tables - held 1,903 MB of the process's
3,349 MB after its load: its figures 1,026 MB, its indexes' lists 704 MB in 4.52 million objects and their dictionaries
164 MB; and reading it from the save took 8.1 s and allocated 15.7 GB. Three changes of that day, below, each of them
leaving every row, every answer and every save written the same (section 8, *The record's memory*).

### 4.1 Read from a save in one pass

`CSavePlaythrough.Read` counts each table's rows from its years' second words before reading any - each year's count
held to eight rows a letter of its block, more than any year packs to, so that a damaged count cannot ask for more - and
makes the table's room for them at once (`CPlaythroughTable.Reserve`). Each year's letters are decoded into a byte buffer
kept from one year to the next, with no string made of them, and inflated into a second (`CPlaythroughBlockBuffer`), and
the plain form is read from there straight into the columns (`CPlaythroughBlock.Unpack`): no row an array, no year's
figures held twice. A year found damaged as it is read - a count past its bytes, a figure past a column, an hour out of
order - is taken off the columns again (`Truncate`) and adds nothing, as before. Its texts, met before the damage, stay
among the record's texts, as they did: a save writes a block's texts from its rows alone.

### 4.2 The indexes, packed

An indexed column's index (`CPlaythroughIndex`) is four columns - its values sorted, where each value's rows begin, the
rows, each value's together in row order, and the slots a value is found by - where it was a dictionary of a list for
each value: the record of 1960 has 4.52 million values, a million of them in `unit_created` and `unit_removed` with a
single row each. A value is found by its slots - a power of two of them, at least twice the values, each nought or a
value's place plus one, a value in the first free slot from the one its bits give - in one look or two, where halving among
the sorted took twenty for a million: a million questions of the 1960 record 76 to 97 ms, by halving 150, by the lists'
dictionaries 150 (`performance.md`, section 11). **Its rows
are the same rows in the same order** as the lists gave (`Where`); where a question starts at an hour, its first row
there is found by halving, the rows being in time order, where the lists were walked from their first.

- **Packed from the column, in one pass of counting and one of laying down**: counted in an array over the values' range
  where that is no wider than four times the rows and a million - unit numbers, provinces, battles, leaders, texts -
  else in a dictionary, and sorted. The array is lent by the runtime's pool, as every index of the record is packed one
  after another as a save is read; the pool keeps it for the next a while.
- **The rows recorded since it was packed are kept beside it**, by value - a value's first row held in place, its others
  in an array - **until they pass an eighth of the packed** (and 65,536 at the fewest): then the whole is packed again
  from the column, on the thread recording. A game played on from a load packs `unit_leader`'s index again after some
  two and a half million rows, years of play; a new game's first indexes after 65,536 rows.
- **A save's rows are indexed in one go**, as the first question or row after them asks the index: the years are read
  into the columns alone, and the tables are packed as the read ends (`TrimExcess`).
- **The hour a question starts at** is asked of the rows' hours, in order: every table's rows are in time order, which the
  read holds them to (section 5) - checked on the 1960 save, no row of its 56 million before the one above it.
- **Narrower figures were looked at and not built.** Of the 1960 record's 348 columns, 175 hold only figures that fit 16
  bits, and would save 120 MB of its 1,026 MB of figures (measured 10 December 2026) - for a column that must be
  widened, and copied, the first time a larger figure comes, and an indexer that asks which width each column is.
  With the figures in the game's file (section 4.3) it would save disk, not memory.

### 4.3 In a file of the game's own

A column is a run of **chunks of 16,384 rows** (`CPlaythroughColumn.ChunkRows`, 64 KB): every chunk but the last whole, a
row found by its chunk - its number shifted down 14 - and its place in it. A chunk's address never moves while its column
holds it. Where the chunks are is the record's **store** (`CPlaythroughStore`), chosen as the record is made:

- **In memory** (`CPlaythroughMemoryStore`): each chunk an array on the pinned heap; a column's last chunk starts small
  and doubles up to a whole one, and is cut to its rows once a save is read. The tests' and the savegame tool's store,
  and the client's with `OPENHOI3_RECORD=memory` in its environment.
- **In a file** (`CPlaythroughFileStore`), **the client's**: a file of the game's own, mapped into the process in pieces
  of 64 MB (1,024 chunks), each mapped once and never moved, so that the file grows a piece at a time as rows are
  recorded and no chunk handed out moves; a chunk given back - an index packed again, a table cleared - is handed out
  again before the file grows. Every chunk is a whole one: the pages of one never written are neither read nor kept.
  The tool's with `OPENHOI3_RECORD=file`.
  - **A piece's room on the disk is taken as it is added** - on Linux by asking the system for it (`posix_fallocate`),
    on Windows by the file's growing - because a mapped file grown with holes fails only as a page is first written,
    and then by killing the process. **Where the file cannot be made or grown** - no room on the disk, no folder to be
    had - the record's chunks from there on are taken from memory, as the memory store's, and the game goes on
    (`CPlaythroughFileStore.Failure` says why). On macOS the file is grown with holes: not checked there.
- **The columns and the indexes alike** are in it. The rows recorded beside a packed index, the texts and the open part
  (section 5) stay in memory: they are small, and they change.

**Where the file is** (`CPlaythroughStoreFolder.Default`): `$XDG_CACHE_HOME/OpenHOI3/record` on Linux -
`~/.cache/OpenHOI3/record` where that is not set - `%LOCALAPPDATA%\OpenHOI3\record` on Windows and
`~/Library/Caches/OpenHOI3/record` on macOS. A cache folder, because the file is made again from the save and may be
deleted at any time, and a cache is neither synchronised nor backed up: Windows may keep Documents in OneDrive, which
would upload a file of a gigabyte rewritten as the game plays. Not the system's temporary folder, which many Linux
systems hold in memory - what the file is there to spare - and never beside the install, which is read only.

**Its life is its game's.**

- Made at the record's first chunk, so a game that records nothing - a faithful one, one with the rule off, a world made
  for the front end - makes none. Named `record-<process>-<random>.store`, so two games, of one process or two, never
  share one.
- **On Linux and macOS its name is removed as soon as it is made**: the file lives on, unnamed, while the game holds it
  open, and is gone with the process however that ends - a crash, a kill - so nothing is left behind there. **On
  Windows**, which cannot remove the name of a file held open, it is held unshared and opened to be deleted as it is
  closed, which the system does too should the process die.
- **Closed with its game**: when the session that played it ends - exit to the menu, another game loaded, the game quit
  (`CSession._ExitTree`, with the AI's Lua; a session that hands its game on to another closes nothing) - and when the
  recording of a replay reads the save again and lets go of the first game (`Main.BeginRecording`). **And with a
  world the lobby shows no more** - a save clicked there brings its whole record, and the world shown before it is let
  go as the next is shown, a bookmark's too (`CFrontEnd.LetGo`, by `LoadSave` and `MakeWorldAt`). A game let go
  otherwise - read for a look and dropped - closes its file when the collector takes it.
- **What a crash leaves behind, the next start deletes**: as the client starts, every `record-*.store` in the folder that
  can be opened unshared is no running game's, and is deleted (`CPlaythroughStoreFolder.Sweep`); a running game's, held,
  is passed by. Only a file the system could not delete - the power gone, on Windows - is ever there to find.
- The record let go clears every table first, so that a column asked after it says it has no rows where it would
  otherwise read memory no longer mapped. **A reader on a thread the game's leaving does not wait for** - a film's sweeps
  planned on a worker (`video.md`) - holds the record (`CPlaythrough.Lease`), and the record is let go only as the last
  such reader ends; every other reader runs in the hours' place, and the session's end waits for it.

**The rules hold as they were.** The record is written by the hours' worker - or the load - and read only while no hours
run (`wiki.md`, *Pages made beside the frame*; section 6): one thread at a time, so the store takes no lock, and a chunk
written is read by the next reader after the hand-over between them. Nothing in the game reads the record, so the
state's hash, replays and games between machines are untouched; every machine keeps a file of its own, as it kept its
own memory. **A save writes the record from the columns as before**, so it holds the whole of it and is read on any
machine; the file is never read by another game.

**What it costs and gives** - measured on the save of 1960, section 8, *The record's memory*. A file's pages are the
system's: those touched count in the process's resident set as file pages, and when memory is wanted the system writes
them to the file and takes them back, where the process's own memory could only go to swap.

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
	open_battle_countries={ <battle> <side> "<country>" ... }   (where there are any)
	land_dealt=yes
	began_at_load=yes   (where the record began at a load, section 1)
	legacy_land={ <battle> ... }   (where there are any)
	open_battle_dealt={ <battle> <unit> "<owner>" <side> <strength dealt> <organisation dealt> <strength taken> <organisation taken> ... }
	open_bombing={ <battle> <unit> "<owner>" <kind> "<target>" <damage> ... }
	open_ships_hit={ <battle> <unit> <ship> ... }
	battle_analysis=yes
	partial_analysis={ <battle> ... }   (where there are any)
	open_battle_analysis={ b={ battle=<battle> fire={ <12 figures a side, battle_fire's, in millionths of a shot and ten-thousandths of a hit> }
		factors={ <side> "<key>" <unit-hours> <figure> <attack> <defence> ... } tactics={ <side> "<tactic>" <at> <round> <first> <countered> <skill> ... }
		days={ <side> <at> <round> <front> <reserves> <strength> <organisation> <brigades> ... } } ... }
	ships_kept=yes
	partial_ships={ <battle> ... }   (where there are any)
	open_battle_ships={ <battle> <ship> <fleet> "<owner>" <side> <strength at start> <organisation at start> <strength> <organisation> <strength taken> <organisation taken> ... }   (where there are any)
	pacts_kept=<hour>   (from when pacts and wars' ends are kept; none in a save from before, read from its first pact told standing)
	reinforced=yes   (partial: the month being tallied began before the tally did; none in a save from before 2026-12-04)
	open_reinforced={ "<country>" <kind> <strength> <manpower> <delivered> ... }   (where there are any)
	next_pocket=4
	open_pockets={ p={ number=<pocket> country="<tag>" started=<hour> men=... encircler="<tag>" war=... named=<province>
		first_provinces=... first_divisions=... first_men=... by_sea=yes provinces={ ... } units={ ... }
		lost={ <hour> <unit> "<owner>" <reason> ... } formed_land={ ... } largest_land={ ... } largest_divisions=... largest_hour=... } ... }
	home_yesterday=<letters: a bit a province>
	open_leaders={ <leader> <rank> <skill> <traits> <active> ... }
	open_facts={ "<country>" "<key>" "<kind>" "<was>" ... }
	open_hour=
	{
		new_units={ <unit> ... }
		units={ <unit> "<owner>" <province> <higher unit> <leader> "<name>" ... }
		removed_told={ <unit> ... }
		new_brigades={ <brigade> ... }
		brigades={ <brigade> <unit> ... }
		wars=<wars known>
		war={ <war> <ended> <attackers> "<tag>" ... }
		sunk=<ships sunk unseen>
		missions={ <unit> <order> <province> ... }
		removed_brigades_told={ <brigade> ... }
		pacts={ <pact> "<country>" "<other>" <seen> <since> ... }
		headings={ <unit> <province> ... }
	}
}
```

- **Written only where the game records** (section 1): an enhanced game with the rule to collect statistics on. A save
  that holds the block is read with that rule on, whatever its `collect` says (section 1). `began_at_load` marks a
  record begun at a load of a save that had none; a save without it - every one from before 4 December 2026 - is read
  as a record begun with its game, which a record begun at such a load before then was not: its pages call its first
  day the game's start.
- A table with rows is a block of its name, a `y` for each year: the year, how many rows, and the rows packed
  (`CPlaythroughBlock`) as the battle record's years are (`combatreports.md`): a version byte, then deflated at the
  smallest size - the rows and columns, the block's own list of texts, then column by column the hours as differences
  and every figure as a zigzag varint - as a bare word of letters (`CSaveStatistics.Letters`). **A damaged block is a
  year left out**, never a load stopped: each count is held to what the bytes left can hold before anything is made for
  it - a row a byte at least for its hour and each column, a text and a letter a byte each - a figure to what a column
  holds and a text's place to the block's list, and the hours to their order - none before the row above it, a year's
  first none before the table's last row read, none past what a column holds - as the search by hour asks them sorted;
  one past is the year not read, and reported, as below.
- **A column is added at a table's end, and only there**: a block of fewer columns than its table is an older save's,
  its rows read with nought in the columns it lacks (`war_side`'s how, `war_ended`'s how, `country_month`'s home
  front, 2 December 2026); one of more is a newer engine's, not read and reported. So a page asks a figure of nought
  whether it was kept: a month whose national unity is nought - never below a point in the game - is one recorded
  before the home front was.
- **The one column taken out**: `war_started`'s `$name`, the second of four, dropped 2 December 2026 before the record
  reached a release (section 3). A save written before has four columns in that table's years, which the loader takes
  for a newer engine's block: not read, and reported (`CSaveReport.Unread`: "war_started, a year"). Its wars lose their start
  rows - the Wiki's war page then has no date it began, a year's page no "broke out", a war no year's category - and
  the rest of the record loads; the wars themselves, and their names, are the game's and are untouched. A war that
  starts after the load is recorded as ever.
- **The open part**: the next battle's number, the battles being fought - by number, kind and province, matched as the
  save is loaded to the game's own, one of a kind to a province at most - each of those battles' war and what its units
  have lost in it so far, its countries by side as the record keeps them (`OpenBattleCountries`; `open_battle_countries`,
  from 2026-12-05: battle, side, country, by battle, side and the order they came - set back as the record starts, and
  of the game's list, made again from the units on each side, only a country that joins after the load taken; a save
  without it reads the game's list, section 3, `battle_country`), what each unit has dealt and taken in it and what its bombs have taken off (`OpenDealt`;
  `open_battle_dealt`, `open_bombing`, from 2026-12-03 for battles of other kinds than land, and for land battles from
  2026-12-04, marked `land_dealt=yes` - a save from before has none: such a battle saved writes what was dealt after the
  load alone, but a land battle the game's own count, as before; section 7), and the ships each unit's fire has hit in
  each, told already in `ship_hit` (`OpenShipsHit`; `open_ships_hit`, from 2026-12-04), so that a ship hit before the
  save and again after is told no second time, each ship of each battle at sea being fought with its figures so far
  (`OpenShips`; `open_battle_ships`, from 2026-12-07, by battle and ship, marked `ships_kept=yes` - a save without the
  mark had its open battles at sea begun before, and they write no ship, section 2; `partial_ships` lists such a battle
  while it is fought), so that a battle saved half fought writes each ship whole at its end after a load, the month's losses not yet written, the month's replacements not yet
  written (`OpenReinforced`; `open_reinforced`, from 2026-12-04) with whether the month is tallied whole
  (`reinforced=yes`, or `partial` - section 2; a save without it reads as partial), so that a month saved half way
  writes the whole of it at its turn after a load, and **the
  open day** (`OpenDay`): each leader and each country's fact - minister, law, technology, faction, overlord, capital
  (from 2026-12-04, its key ` capital`) - as the last day's turn saw it, and each commander's country
  (`OpenLeaderCountries`; `open_leader_countries`, from 2026-12-04), where the game now holds another, so that a minister changed or a faction joined in the
  morning of a day saved at noon is still told at its midnight after a load; and the encirclements being followed with
  the land that was home at the last look, so that a pocket keeps its number and a new one is still known as cut out
  of a home after a load - each with its land as it formed and at its largest (section 2), which a save made before 2
  December 2026 lacks and reads empty. A fact's kind says how its value was
  held: `n` a number, `t` a text, `x` not known then.
- **The open hour** (`OpenHour`, `CPlaythroughOpenHour`): what the hour's look will set beside the game at the next
  hour, where it is other than the game now - what commands run between two hours changed, as the simulation runs a
  player's orders while it is idle or paused. The units the last look did not see; each unit as it saw it - owner,
  province, higher unit, leader, name - where it is other now or gone from the game, in the look's order; the units
  whose leaving was told as they left, not to be told again as gone unexplained; the brigades it did not see, and each
  brigade's unit where it is in another or gone; how many wars it knew, where some were begun since, and a known war's
  sides and end as it saw them where they are other; how many ships were sunk since; and each air unit's and fleet's
  order as it saw it, where it is other now (`missions`, from 2026-12-03); the brigades whose leaving was told as
  they left (`removed_brigades_told`, from 2026-12-04), not to be told again as gone unexplained; and each pact it saw
  that is gone now (seen 1) and each standing now it did not see (seen 0), with its own start (`pacts`, from
  2026-12-04), so that a pact an offer made or ended while paused is told at the next hour after a load; and each land
  unit's heading as it saw it, where it is other now (`headings`, from 2026-12-08), so that a division ordered to march,
  turned or stopped while paused is told setting out at the next hour after a load (`unit_set_out`). A list of its own,
  not a seventh word of each `units` entry: those are read six at a time, and an older engine reads the list as a key it
  does not know, reported. A save without it - every one from before - takes each loaded unit's own path as its heading,
  so a load tells no set-out the game did not make; one a command made between the last hour and such a save is lost.
  Set back over the baseline the
  loaded game makes as the record starts, so that a war declared, a unit renamed, deployed, moved, attached or given a
  leader, or a fleet disbanded while paused and saved is told at the next hour after the load as without it - by a
  client that joined from the host's save as by the host. Written only where there is any: a save made on the hour has
  no `open_hour`, and a save from before it was kept (2 December 2026) reads as one made on the hour. **Until then** the
  loaded game was the next hour's baseline, so what commands did between the last hour and a save was never told:
  `war_started`, `war_side`, `unit_created`, `unit_renamed`, `ship_sunk` and the rest lost to a load.
- **A text in the open part's lists** - a tag, a fact's key or value, a unit's name in the open hour - is quoted with
  its backslashes and quotes escaped, `\\` and `\"`, as the reader reads them back (2 December 2026): a name the
  player typed with a quote in it would otherwise end its word early and shift every entry after it. The tables'
  texts are packed and need none. The unit's own `name="..."` elsewhere in the save is written as the original writes
  it, unescaped.
- So a game saved and loaded records on as it would have, and **a record read and written again is the same, word for
  word** (`CPlaythroughCheck`, section 8) - a record this engine wrote. **A save from an older engine comes back row
  for row, not word for word**, the first time it is written again (10 December 2026, `PlaythroughRoundTripTests`):
  - its years of fewer columns are written of all the table's, nought in those they lacked - `decision`'s years from
    before its `by` (5 December 2026) are two columns read and three written. The rows are the same;
  - a key of the open part it lacked is written - `ships_kept`, `pacts_kept`, `reinforced` - as what reading its
    absence meant;
  - a table the record starts by filling, where it holds nothing, is filled at the load's hour - `capital_moved`'s
    capitals standing (section 2) and the pacts standing as `pacts_kept` begins, in a save from before either was kept;
  - and entering a loaded game takes the countries owning no land off its wars (`CWarSides.RemoveLandless`, the
    original's rule), which `war_side` tells at the load's hour (`TellLeftAtEntry`, section 2) - a game change, not a
    record's, and only at the first load after a country lost its last province: the save written then holds the sides
    as entering left them.

  Written again once, such a save then comes back word for word. **Who took an older save's decision is not repaired**:
  its `by` stays 0, not known. Nothing in the save says who ran a country at the hour of a decision - a person may have
  played any country for any part of the game, and `event_answer`'s `by`, kept a day longer, says who answered an event,
  which for a person's country whose windows are hidden is the AI too - so any figure put there would be a guess
  (`EDecisionTaker.Unknown` says so). `event_answer`'s years from before 4 December 2026 are read and written so too.
- Read back by `CSaveTop` into the record, cleared as a save starts loading (`CSaveLoader.ClearUnread`); a table not
  known or a year not read is reported (`CSaveReport.Unread`) and left out.
- **The record knows a unit by its number, and takes a number for one unit.** Until 10 December 2026 a `load_oob` file
  that writes one `unit_deployment` block over and over gave every copy the same number (`units.md`, "A file of units
  as a game runs") - BlackICE's `AI_CAG_buildup` files, twenty "2nd CAG"s a number - and each hour's look set every
  copy beside the one look the record keeps of the number, which the last copy met had left: every copy led, placed
  or standing otherwise than that one was told again, hour after hour, as given a leader, a superior and a province.
  In BlackICE's game to 1960, 14 numbers of up to 20 units each gave 22.6 million rows, four in ten of the record's:
  99.7% of `unit_leader`'s 19.9 million and 58% of `unit_parent`'s - and the Wiki's page at such a number showed one of
  the copies. **A save written before then is loaded as it is**: its game keeps the shared numbers, and its record its
  rows, since nothing tells which copy a row was of - so the copies go on being told so in that game. A new game, and
  a file loaded after the fix into an old one, give each copy a number of its own.

## 6. What a page reads

`OpenHOI3.Playthrough`, in the pages' Lua (`CLuaPlaythrough`), read as the page collects - while the game runs no hours, as
every read of the game (`modwindows.md`):

- `Recording()` - whether the game records.
- *(The engine's own pages, not the Lua:)* `CPlaythrough.OpenBattles(state)` - the engagements being fought, read from
  the game now: each one's number, war, countries by side - the record's own lists (section 3, `battle_country`) - and
  leaders, which the record writes only as it ends.
- `Tables()` - each table's columns; `Names()` - what the coded figures' numbers stand for: `reason`, `cause`, `kind`,
  `how`.
- **`Find(table, column, value, from, to, most)`** - the rows of a table whose column holds a value (a text column's by
  its text: `Find('unit_created', 'owner', 'GER')`), recorded from one hour up to another, at most so many: through the
  column's index where it has one.
- **`Between(table, from, to, most)`** - a table's rows of some hours.
- Each row is a table of its columns by name, with `hour`, `date` and `hour_of_day`.
- The pages' questions, made of `Find` in Lua so that a mod can make its own the same way: `Unit(id)` (made, removed,
  renamed, owners, headquarters, units under it, leaders, brigades, battles, months, losses, convoy raids),
  `UnitMoves(id, from, to, most)`, `Brigade(id)`, `Battle(n)`, `Leader(id)`, `War(n)` (with its surrenders, and its
  `name`, which the record does not keep: the engine answers it from the war itself, as the Wiki's war page names it -
  the history's name, or a declaration's written out in the localisation played; nil for no such war. Like every read
  here it is answered while the page collects, and nil as the page draws: a page that shows it keeps it from collecting),
  `Country(tag, from, to)` (with its parties' months, its surrenders, the provinces it gained and lost, and its
  months of replacements, `reinforced`); a brigade's end is `Brigade(id).removed`,
  `Province(p, from, to)` (with its owners), `Minister(id)`.

## 7. What it does not record, and why

- **Within an hour**: a unit made and removed, or a leader taken off and put back, within one hour; the provinces a unit
  crosses between two hours (a ship crossing several sea zones in one). What the game tells at once is exact.
- **Damage dealt before the record kept its own**: beyond land battles none before 2026-12-03; in land battles before
  2026-12-04 the game's count (`CBattleDamage`), which keeps one battle a unit and starts again at a shot from another,
  so that a division in two land battles at once lost what it had dealt in the first up to then - an older save's land
  rows keep that. A land battle a save from before had open (no `land_dealt` in its open part) writes the game's count
  at its end, as it would have: what was dealt in it before the save only the game kept. So does every land battle
  open in a save with no record's block at all. A save made while such a battle is still fought lists it
  (`legacy_land`, by number), so that a second save and load leaves it so. A save of a game whose record is turned off
  (the tool's `noplaythrough`, or the rule to collect statistics, section 1) writes no block (`CSavePlaythrough.Write`, 4 December 2026): before, it wrote one
  claiming `land_dealt` and the battles' tallies it never kept, and a recording game loaded from it wrote part of each
  open battle as if whole.
- **Troops carried by a fleet merged into another**: the passengers go with it unseen (section 2); and a passenger
  aboard as the record began has no boarding.
- **Tonnage**: not in the game; convoys are counted in ships.
- **Retirement**: the leaders' histories hold dates of retirement (`rank = 0`), but the original applies a leader's first
  rank alone (`leaders.md`), and so here; a leader leaves service only by `kill_leader`.
- **Pacts before 4 December 2026**: a save recorded before has no `pact` rows; loaded, its standing pacts are told at
  the load (section 2), and what was made and ended before is not known. Nor are the war goals enforced, the peaces'
  offers and the exiles before then. A pact made and ended within one hour is not seen.
- **A pact's terms**: a trade route's goods, an alignment's or an influence's faction, the categories of technology
  shared - the record keeps that two countries had the pact, not its terms; a pair's several trade routes are one pact.
- **Peace offers declined**, and calls to arms refused: an offer is kept only where it took effect.
- **What a peace gave beyond land and a goal's own rows**: a war goal's threat, its `on_completion`'s effects, a
  puppet's government - only what they changed that the record keeps otherwise (a law, a minister, an overlord). The
  land is `province_owner`.
- **The home front day by day**: a month's figures alone; the statistics record, where a lobby turns it on, has the
  neutrality, the IC's shares and the parties a day (`statisticsrecord.md`).
- **Losses ship by ship**: `losses` is summed by unit, so a fleet's month is one row a cause; a ship's page has its
  sinking (`ship_sunk`) but not its damage before. In a battle at sea each ship's damage is kept from 2026-12-07
  (`battle_ship`); outside one - a bombing's, attrition - it is its fleet's alone.
- **Who an attrition or rotation loss was "against"**: losses are by cause, not by enemy; a war's battle losses are
  its battles' (`battle_ended.war`). Attrition is kept by country, unit and month, not by war, so a war's page has
  none: a country in two wars at once would count the same men in both (`wiki.md`, section 4).
- **Men** are a strength point's hundred, the game's own rule for every kind of brigade (`CCombatDamage.MenPerStrength`);
  an air wing's strength and a ship are not men. The manpower a country pays for a brigade is another figure.
- **Replacements by unit, or by day**: `country_reinforced` sums a month's by country and kind of unit; a unit's own
  months are its `unit_month` strengths and its `losses`. A unit lent to another country is reinforced and counted by its
  lender, its losses by the country it serves. **The manpower paid to build a brigade** - taken as it is ordered,
  given back if the line is cancelled, taken again for an upgrade - is not kept: `delivered` is the strength a line
  delivered, the figure `losses` is in.
- **A brigade's end before 2026-12-04**: a save recorded before has no `brigade_removed` rows; a brigade gone with its
  unit then has only its unit's end, and one gone alone none. The Wiki says "not recorded" where it cannot tell
  (`wiki.md`, section 4, *Unit*).

## 8. Checked

- `tests/OpenHOI3.Tests/Sim/PlaythroughTests.cs`: a table's index and hours, a block packed and unpacked with its texts,
  a faithful game recording nothing, a unit made, moved and removed with its reason, losses a month by cause, the save
  written and read back - the open part with it - and written again the same, and a faction joined within a day, saved
  before its turn and loaded, told at the same midnight as without the load.
- `tests/OpenHOI3.Tests/Sim/PlaythroughOpenHourTests.cs`: a war started, a division renamed, a fleet disbanded, a
  division deployed and a brigade moved by commands between two hours, saved and loaded, told at the next hour and the
  one after row for row as without the load - the disbanding once, as it happened; a save made on the hour keeping no
  open hour; and the open hour written again the same after a load. And the war part and the rest of a unit's look,
  2026-12-02: a third country called into a known war, a fourth into another and that war ended by a peace - its sides
  as the last hour saw them kept with its end, the joiner still to be told - a division attached to a corps, the
  corps given a general and set down in another province, and a division lent to another country, by commands but the
  move: the open hour read back entry for entry as written, and the next two hours told row for row as without the
  load; and a unit named with quotes and backslashes at the last hour, renamed while paused, its old name read back
  whole and the entry after it in its place.
- `OpenHOI3.SaveCheck reload <install> 1936.3.1 72 enhanced`, 2026-12-01: the game saved on 1 March 1936, loaded, and
  both run 72 hours. Every row recorded before the save is the same in both, in all 35 tables, and the battles' numbers
  go on alike - battle 13, fought in the same province, is 13 in both. The two games themselves part in the first hour
  after the load, for reasons of their own (`docs/enhanced.md`, *A whole game's replay*), so what each records after
  differs with them: 26 of the 35 tables were still the same after 72 hours.
- **The open hour**, 2026-12-02: `reload <install> 1936.3.1 3 enhanced between`, which after the last hour before the
  save puts Germany at war with Poland, renames the first division and disbands the first fleet by commands. Its open
  hour - a war begun, five units and six brigades changed or gone, two units told gone as they went, five ships sunk
  unseen - was the same in the loaded game; after three hours `war_started`, `war_side`, `unit_renamed` and `ship_sunk`
  the same in both, 42 of 45 tables row for row, the other three parting with the games (`battle_started`,
  `unit_moved`, `unit_parent`). With the open hour not set back - as before it was kept - the loaded game's open hour was
  empty, and those four tables lacked the war's start, its two sides, the renaming and the five ships: 38 of 45. Later
  that day the open hour compared entry for entry, every figure of each, and Germany first called into Italy's war on
  Ethiopia, a war the record knew: the same, 16 entries, the war's sides among them, and `war_side` alike with the
  joining; with the war part not set back, Germany's joining war 1 was lost (`docs/savecheck.md`, `reload`).
- `tests/OpenHOI3.Tests/Lua/LuaPagesTests.cs`: a page asking about a unit, and finding rows by a text.
- **Recording changes nothing**, 2026-12-01: `OpenHOI3.SaveCheck headless <install> 1938 enhanced hash`, and the same
  with `noplaythrough` (a tool's switch turning the record off) - 730 of 730 midnights the same, every part of the hash.
- `tests/OpenHOI3.Tests/Sim/PlaythroughSettlementTests.cs`: a war ended by an annexation, a peace, a surrender and its
  capitulation, an `end_war` run inside a capitulation and alone, a leaving nothing said of - each country's leaving
  and the war's end told as they happen, how and to whom, and not again by the hour's look; a province's change of owner
  with how; a country's month of home front and its parties; an older block of fewer columns read with nought in them.
- **How wars end, and the home front**, 2026-12-02: the same game, `headless <install> 1940.7.1 enhanced hash
  saves=...`, recorded and with `noplaythrough` - 1,641 of 1,641 midnights the same, every part of the hash; on the
  branch's last build to 1939, 1,096 of 1,096, the same game as the first run's. Again once the Wiki's second round was
  merged whole - its six groups' work together, `headless <install> 1937 enhanced hash` with and without the record: 365
  of 365 midnights the same. The 1940
  save's record: 844 owner changes (Script 492 - `secede_province`, Iceland and the Faroes handed to the United Kingdom
  among them - Annexation 309, Capitulation 23, Release 20), six surrenders, 37 leavings of wars, four wars ended
  (Ethiopia made Italy's puppet; Republican Spain and Shanxi annexed; Nationalist China leaving by an event, its
  `end_war` answering the surrender it made that day - an event answered after the surrender's own call, so a script's,
  where an effect run inside the surrender would be the capitulation's). The home front and the parties: `country_month` 144.5 KB where its first ten columns alone are 81.5
  KB, `party_month` 90.9 KB, 36,467 rows; with the new tables some 158 KB of a record of 1.72 MB, 40 KB a year - so some
  0.4 MB on a 1936-1945 game's 9.8 MB. The 1942 save of an older record read as it was, its war pages telling the
  annexations it kept and its countries no home front. The 1940 save loaded whole and its record written again: the same,
  word for word, 541,287 rows read back in 123 ms (`OpenHOI3.SaveCheck playthrough`).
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

- **A unit's record beyond land battles**, 2026-12-03 (section 2; `bombing`, `unit_mission`, `unit_carried`, `unit_month`'s
  last two columns). `tests/OpenHOI3.Tests/Sim/PlaythroughUnitRecordTests.cs`: a ship's settling shared out to two
  fleets by what each asked, a part of no shot's left to nobody; a faithful game keeping none and a land battle's left
  the game's own; a battle at sea and a bombing each saved half fought, loaded and ended - the save written again the
  same, and every table row for row as without the load; bombs summed by unit and target and written as the unit leaves;
  orders told as they change, a land unit's not, and one given between hours told at the next after a load as without
  it; passengers boarding, getting off, landing from the sea and dropped; a month's organisation and experience.
  - **Recording changes nothing**: the base game, `headless <install> 1938 enhanced hash`, recorded and with
    `noplaythrough`, 730 of 730 midnights the same; BlackICE (`"mod=BlackICE GitHub"`) to 1938 on this build and on the
    build before it, recorded both, 730 of 730 - the fire's and the settlings' calls to the record changing nothing.
  - **Over a save**: `reload <install> 1937.9.1 3 enhanced between midbattle`, saved in a bombing over China: the open
    damage, two entries, the same after the load entry for entry, and the open hour's 16 with an air unit's order given
    between hours among them. As ever the two games part in the first hour (above), so what each tells after
    parts with them: there 42 of 48 tables the same, the bombing ended in that hour told with the hour's own damage each.
    The same on BlackICE at 1 June 1936, 18 entries of the open hour alike, 44 of 48 tables.
  - **Its size**, BlackICE to 1 January 1938, the same game: the save 42.13 MB on the build before and 42.59 MB on this
    (+1.1%), the record 2.81 MB and 3.27 MB, 776,777 rows and 834,768. Of the 0.46 MB: `unit_month`'s two columns 269 kB
    (312 to 581 kB: organisation moves every month), `unit_mission` 142 kB (56,844 rows: air units 44,084 of 494 units,
    fleets 12,760 of 980; 24,304 of them an order's end, 7,263 a change of province alone), `battle_unit` 44 kB, `bombing`
    2 kB (421 rows), `unit_carried` 4 kB (689). **Measured before choosing which units' orders to keep**, BlackICE's
    1936 with every unit's: 34,900 rows, 97 kB - air units 25,671, fleets 5,179, land units 4,050, a land unit's orders
    being its moves - and a carrier's air group's cover following its carrier, 641 rows in the base game's two years,
    before its province was left out. The base game to 1938: `unit_mission` 5,724 rows, 16 kB; record 0.93 MB of 13.18.
  - BlackICE's 1938 save: 4,420 rows of damage dealt in bombings of troops, 249 in air battles, 201 at sea, 104 raids on
    the ground and 48 on ships; 421 rows of bombs - industry 29.1 levels, naval bases, metal and energy made, supplies
    and fuel lying; 345 boardings and 344 gettings off, five of them landings on an enemy's ground. Written again the
    same, word for word. The 1938 save of the build before read on this one: every table read, `unit_month`'s months
    nought in the two new columns, and written again longer by them.
- **Ships hit** (`ship_hit`, 2026-12-04). The Wiki counts different ships from its rows, never a sum: a figure is
  exact for what it claims, or it is left out. `tests/OpenHOI3.Tests/Sim/PlaythroughShipsHitTests.cs`: a ship told once in a battle however often hit, aircraft not
  at all; a naval battle and a port strike each saved half fought - the ship hit before the save hit again after, and
  another - told as without the load, row for row, the save written again the same. BlackICE (`"mod=BlackICE GitHub"`)
  to 1 July 1937 with `hash`: 546 of 546 midnights the same as with `noplaythrough`, and as on the build of 3 December
  before any of this record's work. Its save of 1 January 1937 155 bytes longer than the same game's on the build
  before; of 1 July 1937, 40.30 MB, `ship_hit` 199 rows in 1 kB - 91 different ships - written again the same, word for
  word. There a Spanish destroyer fleet's 14 rows are eight different ships, a Spanish wing's 14 nine: a sum of its
  battles' would have said 14 for each.
- **A land battle's damage, the record's own** (2026-12-04). `tests/OpenHOI3.Tests/Sim/PlaythroughLandDealtTests.cs`: a
  division attacking out of its province while defending it, told what it dealt in each battle - the game's own count
  keeping one; a land battle saved half fought writing its whole damage at its end after a load, row for row as without
  it, the save written again the same; a save without `land_dealt` saved and loaded again, its open land battle still
  writing the game's count, row for row as with one load (and `PlaythroughBattleAnalysisTests`: still without a tally);
  a save with no record's block, the game's count; and a save without `land_dealt`, its open land battle writing the game's count as
  then. Recording changes nothing: the base game to 1938 with `hash`, recorded and with `noplaythrough`, 730 of 730
  midnights the same; BlackICE to 1 July 1937, 546 of 546 the same as the same game's with `noplaythrough`. Its saves of
  1 January and 1 July 1937 1,828 and 1,934 bytes longer than on the build before. The order of merit of 1 July 1937 set
  beside the same game's on the build before: 86 of 364 units' figures other, 80 higher and 6 lower - the six by 3 to
  12 men, notes on them no shot told of (a bomber's, settled in the same hour) no more credited to the land fire; all
  units together 770,897 men against 714,924, 7.8% more. The most: Italy's 27a Divisione Fanteria 'Sila', 3,318 men
  then and 9,679 now. Germany fought no land battle by then.
  - **Conserved**, the same saves (`OpenHOI3.SaveCheck playthrough`, which sets each ended engagement's dealt beside
    what the other side took): no engagement of any kind has more dealt in it than was taken in it - nothing counted
    twice. In land battles, BlackICE to 1 July 1937, 1,388 of 1,460 sides' dealt is what the other side took to a few
    thousandths, and in all 7,698.018 points dealt against 7,703.305 taken; the base game to 1938, 717 of 732, 788.879
    against 789.738. The rest, 5.3 and 0.9 points, is notes the game leaves on a unit that leaves a battle before its
    settling - retreating - and settles at its next battle, maybe weeks after, which the game counts as that battle's
    loss (`strength_lost`) and which no shot of that battle caused: credited to nobody, never to the wrong unit. Found
    by logging, in the same game's first six months, each land unit settled with notes no shot of the hour made - 16 -
    and following one: a Chinese division hit in the game's second battle, retreating before its settling with 31.5
    points of notes, carried them to its next battle 70 days after and lost 0.314 there. On the build before, with the game's count,
    1,053 of 1,460 and 7,143.948 against 7,944.680. The 'Sila': in two battles at once from 16 to 19 March 1936 (one
    attacking, one defending) and again on 15 May (a three-hour fight inside a battle of 23 April to 18 May), each shot of
    the other battle starting the game's count afresh: 0.240 of its 19.015 points dealt kept in the first, 2.851 of
    45.874 in the battle of April and May, where its side dealt 46.131 and the 17 units against it took 46.135. Air
    battles conserve to a few thousandths; a bombing's bombers take what a province's own guns fire, which is no unit's;
    a fleet may change sides within one engagement (a fleet changing hands), so a side's dealt and the other's taken part
    there though the engagement's whole does not. Organisation is not set so: dealt is kept as each target unit's
    average, taken summed over its brigades, and the record keeps no count of the brigades to set the two beside.
- **Why a land battle went as it did** (2026-12-04). `tests/OpenHOI3.Tests/Sim/PlaythroughBattleAnalysisTests.cs`: a
  battle fought to its end hour by hour in a game recording and in one not, every brigade's strength and organisation and
  the generator's draws the same each hour; brought, every factor's line and the landing's adding to what was fired to the
  millionth of a shot; a shot's chance to land at a defence of 2.5 (30, 30, 41 and 52 in a hundred); a battle saved half
  fought writing its rows after a load as without it, the save written again the same; and one open in a save from before
  writing none. Recording changes nothing: `headless <install> 1938 enhanced hash`, recorded and with `noplaythrough`,
  730 of 730 midnights the same; BlackICE master (`"mod=BlackICE GitHub"`) to 1937, 365 of 365. The reload check with
  `midland` (`savecheck.md`): the open tally the same after the load, entry for entry. **Its size**: the base game's 1938
  save (13.1 MB) holds 494 sides of land battles, 65 kB of the four tables and the open tallies - `battle_unit` 37 kB;
  BlackICE's 1937 save 160 kB (652 sides) and its 1938 save 362 kB of 42.0 MB (1,672 sides), 0.9% - its
  second year some 200 kB, `battle_factor` and `battle_day` the most of it, `battle_unit` 116 kB beside them.
- **Replacements and brigades' ends** (2026-12-04): `tests/.../PlaythroughReinforcedTests.cs` - a day's reinforcement
  tallied as the game counts its manpower (`ReinforcementManpowerUsed`) and its look ahead tallying nothing, written at
  the month's turn, a month of nothing still a divisions' row; units delivered counted by strength and an upgrade's
  brigade not; a month saved after ten days and loaded writing the same rows as the game unsaved, the open part
  written again word for word; a save without `reinforced` writing nothing for its month and every month after; a
  faithful game tallying nothing; a division's brigades told gone with its reason and a fleet's ships left to
  `ship_sunk`; a brigade taken by `remove_brigade` told as a script's and one taken untold found at the hour's look;
  an upgrade's brigade told upgraded; and one told gone between hours, saved and loaded, told once. The vanilla game to
  1938, 730 of 730 midnights the same recorded and not, and BlackICE's to October 1936, 273 of 273 (`savecheck.md`):
  `country_reinforced` some 4,100 rows a year in the base game and 4,000 in BlackICE (a row a kind of unit a country
  put anything into, and one for its divisions), `brigade_removed` 65 and some 640.
- **A battle's men lost against the units' strength** (2026-12-04), when BlackICE master's game to 1945 gave a German
  divisional commander, Förster of the 345. Infanterie-Division (mot), 636,974 men lost in his three battles of 1939 and
  single battles of half a million. Nothing is counted twice; the figures are the game's. `battle_unit` writes a row a
  stint - a unit's time in an engagement, from joining to leaving or the end - with what it lost in that stint alone
  (`tests/.../PlaythroughReturnTests.cs`: a division sent back in writes 60 and 45 points, not 60 and 105), and a land
  brigade is never reinforced while in a battle (`upkeep.md`, section 4). The playthrough check sets each division's
  stints and months beside its strength (`savecheck.md`): of BlackICE's 374,889 stints to 1945, 44 lost more than the
  division ever held at a month's turn - partisans and brigades made since the last turn, under their full strength
  then - and of 386,698 months 3 refilled by more than 1.2 times it; the base game's to 1940, 0 of 4,681 and 0 of 50,899.
  Every land battle's units add up to the side's own count, 26,647 of 26,647. What makes the scale is how BlackICE
  fights, played out by the AI: its infantry brigade of 90 points against Their Finest Hour's 30, its
  `LAND_COMBAT_ORG_DAMAGE_MODIFIER` 0.8 against 7.5 and `LAND_COMBAT_STR_DAMAGE_MODIFIER` 0.16 against 0.6 - organisation
  lasting some nine times as long for a quarter of the strength an hour, so a stint costs a larger share of the unit -
  and divisions sent in again once refitted. The Battle of Cattenom, 17 September 1939 - 10 January 1940, an engagement
  on the Maginot Line: 66 stints of 57 German, Hungarian and Italian units, 45 of them losing 40 points or more, the
  median 51 - the 32. Infanterie-Division (128.8 points at full strength) three times, 58, 66 and 57 points, refilled
  between at up to 61 points a month - 274,886 men, the side's own count to the man; the French fortress sector and
  divisions lost 414. Haguenau's engagement of 9 October 1939 - 22 February 1940: 487,407 men in 105 stints of 69 units,
  against 596. In the base game no stint of a division's lost a quarter of it, seven a tenth. Whether the original sends
  men at a fortress line at this rate, and loses them at this ratio, is a question for the combat and the AI, not the
  record.
- **Pacts, war goals, peaces and exiles** (2026-12-04). `tests/OpenHOI3.Tests/Sim/PlaythroughPactsTests.cs`: the pacts
  standing as the record begins told as standing - an alliance's and a NAP's two in tag order, a NAP with its own
  start - and nothing more while nothing changes; a NAP and military access made, then broken by a declaration of war,
  each at the hour it happened in; a pact made and one ended while paused, saved and loaded, the open hour read back
  and written again the same, and the next hour told row for row as without the load; a save with no pact rows - an
  older engine's - telling its standing pacts at the load, and one of this engine's without `pacts_kept` reading it from its rows; a record with no pact standing as it began keeping them from then over a save, a load telling none standing; a capitulation's made-up `conquer` annexing, told unasked with
  its province, and a war's own `puppet` told asked; a peace by who offered it and the province it gave; an exile and a
  homecoming, a second exile of one in exile not told; and a faithful game telling none. Recording changes nothing: the
  base game to 1938 with `hash`, recorded and with `noplaythrough`, 730 of 730 midnights the same. **Its size**: the
  base game's 1938 save 10 kB of `pact` (1,379 rows), BlackICE's of 1 January 1941 67 kB (10,088 rows) of a record of
  16.85 MB and a save of 85.28 MB, `war_goal` and `exile` under a kB each - `savecheck.md`, *After the record kept
  pacts*, has the counts by kind and the goals.
- **The record behind the rule to collect statistics** (4 December 2026, section 1): `PlaythroughRuleTests` - the rule
  off records and saves nothing and has no Wiki, a save's record dropped as the rule is turned off at Play and the notes
  kept, a save with `collect=no` beside its record read with its Wiki, the rule turned on for a save with none beginning
  the record at the load and its pages saying so, saved and loaded again. The base game to 1938 with `hash`, the rule on
  and with `nostatistics`, 730 of 730 midnights the same; its 1942 save played a quarter, 23.4 MB with the rule on and
  17.2 MB with it off and no block (`savecheck.md`, *`nostatistics`*).
- **Each ship in a battle at sea** (`battle_ship`, 2026-12-07; section 2). `tests/OpenHOI3.Tests/Sim/PlaythroughShipDamageTests.cs`:
  a battle of three rounds settled as the game settles them - a cruiser sunk over two, others hit or only rattled, a
  destroyer's fleet falling back before the end - each ship's row with its start, end, what it took and its fate; two
  ships gone from their fleet afloat between rounds told gone; none for a convoy raid's fight; a battle saved half
  fought told as without the load, row for row, the save written again the same; a battle a save from before had open
  none, over a second save and load (`partial_ships`), and one begun after the load its ships again. The base game's
  1942 save played on to 15 February with `hash`, the record on and with `noplaythrough`: 45 of 45 midnights the same.
  Played on to 1 April (`savecheck.md`, `wiki ... ships`): 454 rows in 6,084 bytes - 13.4 a row - of a 23.3 MB save,
  written again word for word; 30 battles at sea, 403 ships, 12 sunk. At that rate BlackICE's game to 1952, whose 1,597
  battles at sea held 25,725 ships, would keep some 350 kB of a 245 MB save. A whole game saved with a battle at sea
  open and its ships hit, and loaded (`savecheck.md`, `reload ... midsea`): the open ships alike entry for entry, the
  record's block written again the same, `battle_ship` row for row after the hours played on.
- **A land unit setting out** (`unit_set_out`, 2026-12-08). `tests/OpenHOI3.Tests/Sim/PlaythroughSetOutTests.cs`: a
  division ordered on, marching, arriving and going straight on (no row, `unit_moved`'s), turned round on the way,
  stopped (0), and arriving where it stops in one hour (no row); a fleet's path none; a unit made with a heading told
  as made; a heading changed between hours and saved told at the next hour after a load as without it, the save
  written again the same - and its control, the same save without `headings`: the row lost; a save whose open hour
  keeps no heading taking the loaded game's, no row told that the game did not make. **Recording changes nothing**: the
  base game from the bookmark of 1 September 1939 to 1 January 1940, `headless <install> 1940.1.1 from=1939.9.1
  enhanced hash`, recorded with `saves=` and with `noplaythrough`, 122 of 122 midnights the same. **Its size**, that
  1940 save: 4,615 rows in 22 kB (4.8 bytes a row) against `unit_moved`'s 56,509 in 208 kB, of a record of 0.68 MB and
  127,044 rows in a 12.66 MB save; written again word for word. **Over a save**: `reload <install> 1936.3.1 3 enhanced
  between`, `between` now also sending a division standing still to a province beside it: the open hour's 21 entries
  alike, the division's heading as the last hour saw it (0) among them, the block written by both the same word for
  word; in the first hour after the load the one row straight on is told by both, and the loaded game's 115 more are
  its own AI's - the two games part in the first hour, as every reload does (above), `unit_moved` and `unit_mission`
  with them.
- **Every table back row for row**, 2026-12-10 (section 5). `tests/OpenHOI3.Tests/Sim/PlaythroughRoundTripTests.cs`:
  three rows in two years of every table, texts and figures of both signs, written, read back row for row and written
  again word for word; and an older save's `decision` year of two columns read with its `by` 0, written of three, and
  word for word from then on. `OpenHOI3.SaveCheck playthrough` now tells the record table by table
  (`docs/savecheck.md`): the base game's 1942 save and BlackICE's 1952 one, whose `decision` was reported "written
  again: DIFFERENT", have every table's rows back - `decision`'s 48 and 119,050 rows the same, its years packed of two
  columns and written of three; the 1942 save `capital_moved`'s 100 rows and `pact`'s 530 told at the load's hour, and
  `ships_kept` (both), `pacts_kept` and `reinforced` (1942) gained. BlackICE's 1960 save, its `decision` word for word,
  six `war_side` leavings told at the load's hour, the landless countries entering took off its wars. Each written
  once by this engine and checked again: every table and key word for word.
- **The record's memory**, 2026-12-10 (section 4; *measured*, BlackICE's 1960 save, `performance.md`, section 11). Read
  alone, 9.7 s and 14.7 GB allocated before, 2.8 s and 1.7 GB in memory, 2.6 s and 177 MB in the file; the managed heap
  it holds 1,959 MB before, 1,617 MB in memory - its indexes 868 MB of lists and dictionaries before - and 98 MB with
  the file, whose 1,600 MB hold the rest. The whole load's peak RSS 7.2 GB to 4.2, live after it 3.2 GB to 1.4.
  **Nothing changes**, each of the three steps checked by itself and together, the file and memory alike: every
  table's every row the same - a checksum over the 56 million rows - and every indexed column's answers for the values
  of every 997th row, in all its rows and between two hours, the same, on the 1960 save and the base game's 1942 save;
  no row of the 1960 record before the row above it, so that a question's first hour is found by halving; the base
  game's 1942 save and BlackICE's 1952 one written again byte for byte as before (`savecheck.md`, `write`); the
  `playthrough` check of the 1942 and 1960 saves, with the file, every table back row for row as on the build before
  (52 and 60 word for word); `reload <install> 1936.3.1 3 enhanced between` with the file, the same 58 of 65 tables row
  for row and the same seven parting at the same rows; eight pages of the Wiki on the 1960 save, and six on the 1942,
  the same HTML; the state's hash at the end of `profile` the same, three days of the 1960 save and ten of the 1942.
  `tests/OpenHOI3.Tests/Sim/PlaythroughIndexTests.cs` sets the index beside a scan of the column, as rows come, are
  packed and packed again, in a table cut at an hour and after a save's years; `PlaythroughFileStoreTests.cs` a table
  in a file beside one in memory through chunks given back and taken again, a record let go leaving no file and its
  columns no rows, one held by a reader let go as the reader ends, and the sweep.

## Not established

- The hour within its day a capital moved, and a capital moved and moved back the same day: the day's look keeps the
  capital at each turn alone (`capital_moved`, section 2). A record begun before the table keeps capitals from its first
  load in a build that has it; before that hour no page knows a country's capital.
- When a war found over (`BeforeRecord`, section 2) ended, and how: the game keeps neither, and a save from before
  the record holds no row of it. The countries entering a new game took off a war's sides are not told at all.
- Which pages a mod will want, and so which tables to keep, drop or make smaller - the point of building the pages first.
- The moves' size: kept as each unit's path of neighbours, a measurement packed them 71% smaller; not done yet. They
  are half the record of a 1945 save.

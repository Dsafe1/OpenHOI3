# Savegames: the original's `.hoi3`, both ways

A game here is saved in the original's own format and the original's saves load here - chosen
over a format of our own and over a replay. Read out of the original
(`reversing/findings/FINDINGS-savegame.md`; the value writers `reversing/findings/FINDINGS-save.md`), and set against
45 saves the original wrote. `confirmed` unless marked.

**What the results below hang on, and what they do not.** Nearly every one is a reading of a save itself: a save
loaded and counted - "2,001 of 2,001 units" - or loaded and written straight back, "byte for byte". **Any save of the
original's shows it**: `OpenHOI3.SaveCheck load <install> <save>` and `write <install> <save>` on a save anybody makes
give every line as all of its count, the counts being that save's size and not the claim. So no result here hangs on a
file somebody has; what a result wants of a save is that the thing be in it - a battle of each kind, a carrier with
its air group, a lend-lease convoy, a cabinet after an election - and it says which game it found that in. **A save is
named as the original names it**, the played country and then the year, month, day and hour, and
`docs/savecheck.md`, *The games the checks were run on*, says how each of those games is made: the first screens and
the German week anybody makes again; the Irish watches, the German games later in 1936 and the Soviet July of 1941 are
one game's each, played on for months or years, and nobody makes those again - which matters for the few results below
that say what one game did (a defender's province, an interceptor's order, Italy's seats in March 1936) and for no
other.

**[exe]** marks a rule the original's executable holds, **[mod: ...]** what a file may change.

## 1. The stages

1. **The reading** - done: `FINDINGS-savegame.md`, and for the battles `FINDINGS-savedbattle.md`.
2. **The loader** - in increments, each set against the reference saves (sections 4 and 5). **The first is built**:
   the clock, the generator, the played country, every province and country's figures below, the factions. **So is the
   second**: the units, the leaders in service, the queue, what waits to be placed and the templates. **And the third**:
   the wars, the pacts, the trade routes, the convoys and mobilisation (section 6), and the battles, the finished
   battles and the sunk ships (section 7).
3. **The writer** - a save loaded and written straight back set beside the file, block by block. **Its first increment
   is built** (section 8): the layout, the top level's head, every province, each country's figures the loader's first
   increment reads, and the factions. **So is its second** (section 9): each country's military part - what the loader's
   second increment reads. **And its third** (section 10): what the loader's third reads - the pacts, the wars, the
   convoys and the pools, the battles, the finished battles and the sunk ships.
4. **The save dialog** (`ingamemenu.md`, section 6) and the autosave at the settings' interval - **both built**
   (section 11).
5. **The fourth increment**, loader and writer together, what neither held: **its first piece is built** (section 12),
   each country's politics and research queue, **its second** (section 13), its spies, **and its third** (section 14),
   the top level's counters, flags, victory conditions, fired events, fronts and faction progress, **and its fourth**
   (section 15), exile, the goods pools, battles fought, strategic warfare, alignment and lend-lease, **and its fifth**
   (section 16), the AI's strategy and theatres; the rest of section 4's list - the statistics, the gameplay settings,
   the figures section 16 lists as not held - is still to come.

## 2. What a load is

As the original's [exe], but where *Ours* says otherwise:

1. **The world** is built as for a new game - the map, every database, the defines, the leaders and ministers of the
   files, the events - and its history folded in (`CGameStateLoader.BuildWorld`); the original's objects are its
   startup's too, filled again in place.
2. **The save is read over it**, one key at a time. Every figure the save gives is set; **one it leaves out is set to
   what leaving it out means** - nought, none, the define's pressure - and not left as the history had it. **What is not
   loaded yet is cleared and reported**, never answered from the history (`CLAUDE.md`'s rule on what is not built);
   a new game's battles, finished battles and sunk ships are cleared before the save's are read.
3. **The played country** is the one asked for (`--country=`), else the one the save names. The original never takes
   it from the save - its lobby chooses, by default the save's own (*inferred*) - so the two come to the same.
4. **The generator** is seeded with the save's `seed`, where the original throws `seed` and `count` away
   (`docs/compatibility.md`, entry 15). The generator is then moved on by the save's `count`, so a game saved here goes on with the draws it would have made.
   **The AI's own generator is not saved**, as in the original: a load seeds it from the save's `seed` at its first draw,
   so the AI's rolls after a load are not the saved game's, and a save loaded twice still plays the same (`enhanced.md`).
   The original seeds it once, as its game state is made at start-up, with the whole seconds its process has run, and no
   save holds the `ai_seed` its loader would read [exe, `reversing/findings/FINDINGS-liveread.md`, section 106] - so its
   draws after a load hang on how long the player took to load; **ours** seeds it from the save's `seed`, which a load
   cannot change.
5. **What the original works out again**, before the first hour: the provinces' and countries' modifiers, the strategic
   resources, IC, manpower, leadership, the manpower each country has to spare once its brigades are refilled - which the
   production script's first day asks, built (`ministers.md`, section 7) - every country's effective
   neutrality, every country brought up to date with its
   wars - each pair at war stamping `last_war` the hour loaded, so a peace in the next hundred days leaves a truce
   (`war.md`, section 4; built, found by `OpenHOI3.SaveCheck reload`) - and **a fresh AI for every country** - the
   ministers' first hours, made as the original's load makes them: its list's placeholder country's five ministers first,
   then each country's foreign, production, intelligence, technology and politics minister in turn, one draw each on the
   AI's generator, the intelligence minister's of ten hours and the rest of three, a played country's only for an area
   handed over, and every foreign minister's first work skipped [exe, measured on the running game: all 505 of the load's
   draws of July 1941 in that order, `reversing/findings/FINDINGS-liveread.md`, section 106] (`CAutomation.MakeMinistersOfLoad`); the strategy a save gave is kept until its ten days are up, and one never made is made
   (section 16). With the
   units (section 5): each unit's leader put on, each brigade's figures made from its type and its levels, the queue's
   cost, the officer ratio, and what an intercept watches. Every province's season and night for the saved hour
   (`weather.md`, section 4), and, as any game is entered, each land battle's modifiers (section 20).
6. **None of a new game's two days**, the filling, the month or the first hour: a loaded game's first hour is the hour
   after its `date` [exe]. Nor are the laws moved, technology bought, the order-of-battle files read, history replayed or
   history revolts carried out.

**The supply network is made again once a save is read**, and each country's victory points counted. Reading the
theatres builds it while the pacts are yet to come, and nothing would make it again until a province changed hands, so a puppet
stood apart from its master for as long as no province did. Found setting a loaded game beside the running original
(`reversing/findings/FINDINGS-balancing.md`).

**A loaded game is past its AI's first pass.** A game the original has loaded and stands paused at its hour already has every
agent made and bound and its first pass marked done (read in the running game), and it balances from its first hour.
So a load clears each strategy's "theatres to remake" and marks the pass done and waiting over. **Entering a loaded game runs two AI passes
at the save's hour, before its first hour** [exe, counted in the running game, `reversing/findings/FINDINGS-liveread.md`, section 12]: every agent
is there when the first begins, each agent ticks in both and runs its land block once - **in the second**: the agents tick in the first with no
unit, that pass binds them, and they tick bound with their full pass pending in the second, whatever the hour (read live, `reversing/findings/FINDINGS-liveread.md`,
section 39). Here the agents are made unbound first (`CUnitAiPass.MakeAgentsOfLoad`), a pass runs and its orders are carried out, and a second pass the same (`CSimulation`). So a save the original writes straight after entering already holds those orders.
**Each of the two is a country's whole AI pass**, its ministers with its agents [exe, `reversing/findings/FINDINGS-liveread.md`, section 106]:
the first runs on the main thread, every country in the list's order, the second on the worker threads, and in both every minister counts
down and a foreign minister's skip is spent where it reaches its first work - so a minister drawn one or two hours at the load first works in the
first or second hour played, not the second or third - and one whose hour of the day is the save's works in entering: at 07:00 on
16 July 1941 Holland's foreign minister took its decisions and Greece's politics minister drew four through the Lua, in the second pass. Here
both passes are the hour's AI pass entire - the offers answered, the five ministers, the placing of finished units, the agents
(`CTick.RunLoadAiPass`), outside the replay's steps, a recording taking the AI's place from the first hour. Played back against two recorded
runs it takes every first-day difference of a foreign minister's away - Tanganyika's in July 1941, Nepal's, Switzerland's, New Zealand's,
Canada's and Italy's at the war's start.
Where the original makes the agents was not read. **Each theatre is refreshed as it enters** - the provinces its country holds that no theatre of its has placed, those it lost dropped, and its fronts made again: a save written straight after has the fronts in another order, and the positions of one score follow that order, and China's Beiping theatre of July 1941 grows from 124 provinces to 134, the one its headquarters stands in among them - its agents' and headquarters' upkeep left out (`CTheatreRefresh.FrontsOfLoad`; `reversing/findings/FINDINGS-liveread.md`, sections 18 and 44; which routine does it was not read). So a theatre headquarters is picked its own province by the theatre's chooser, and does not march.

## 3. How a save writes its values

[exe], from the original's writers (`FINDINGS-save.md`; `FINDINGS-savegame.md`, sections B and C): a figure is thousandths
written with three places (`55.000`); a share, a research progress and a leader's experience have fifteen binary places,
written with five (`0.32000`); a date has its hour (`1936.1.7.22`); an id is `{ id = N type = T }`, the serial first; a
flag is `yes` or `no`; a tag or a name is quoted. A building is a pair, **the level in working order first and the level
built second** - in a 1938 save 12,572 pairs are equal and the 32 that differ have the first lower. A relation is
written as a whole number, its thousandths cut. The top level is `date`, `player` and the rest in a fixed order, the
provinces by id and then the countries in `common/countries.txt`'s order between `fired_events` and `sunk_ships`
[mod: common/countries.txt].

## 4. What the first increment reads

| block | keys read |
| --- | --- |
| top | `date` (with the hour), `player`, `seed`, `faction` (each `country` a member) |
| province | `owner`, `controller`, every `core`, `manpower`, `leadership`, `revolt_risk`, `points`, `nationalism`, `strategic_resource`, `pool`, `current_producing`, `max_producing`, every building's pair, `weather` (each figure, the pressure its define where none), `flags`, every `modifier` an event gave (its name and the hour it lasts to) |
| country | `capital`, `acting_capital` (the capital where nought), every law group, every post (a minister of the country's by id), `ideology` (`noIdeology` none), `technology` (level and progress), every category's ability, `distribution` and `leadership` (the shares), `manpower`, `officers`, `diplo_influence`, `national_unity`, `dissent`, `neutrality`, `effective_neutrality`, `highest_threat` (the country it fears most; `---` none), `auto_assign_leaders`, `flags`, `variables`, every `modifier` an event gave, and every other country's block - `value` the relation, `threat`, `occupation_policy` (none written, `no_occupation`) |

A country's stockpile is its capital's `pool`, so it comes with the provinces.

**Checked**: `OpenHOI3.SaveCheck load <install> <save> [hours]` loads a save, lists every key not loaded yet by its block,
sets the owners, the laws and the technology levels beside the save's and runs the hours given. On 2026-11-04,
`Germany1936_01_07_22.hoi3`: loaded in 1.7 seconds, **owners 14,168 of 14,168, laws 707 of 707, technology levels
28,987 of 28,987**, and 24 hours run on. The list of what is left is the next increments' work:

- ~~**the units**~~ - the second increment, section 5;
- ~~**the wars** and **the pacts**~~ - the third increment, section 6; ~~**the battles** (`combat`) and `sunk_ships`~~ -
  section 7;
- ~~the four id counters and the `id` blocks, the weather's fronts, the victory conditions and the faction's
  `progress`, the game's flags~~ - section 14 - and its gameplay settings;
- ~~a country's own pools (`home`, `usage`, `to`, `back`, the traded ones)~~ - section 15 - ~~its politics (`organization`,
  `popularity`, `cabinet`, `election`, `last_election`, `duration`, `ministers`), its research queue (`research`)~~ -
  section 12 - ~~its spies and their missions~~ - section 13; its active missions, ~~alignment~~ - section 15 - war exhaustion, ~~AI (`ai`, `ai_hard_strategy`, `ai_event_strategy`)~~ - section 16 - statistics and the rest the
  report lists. A province's
  `out_of_supply_days` is read and written, and entering counts it once more (`supply.md`, section 18).
  **A province's `capital`** is written by the rule that makes it - its controller's capital or beside
  it (`supply.md`, section 7) - and taken on a load without being held. **A province's `history`** is held, read and
  written (`CProvinceHistory`): a dated block a change made in play, after the buildings - `controller`
  and `owner` as a change of hands sets them, the owner's after the controller's at the same hour; `add_core` and
  `remove_core` where an effect changed the list; `manpower` and `leadership` as an effect left them, the figure as it now
  is. *Measured*: a start save holds none, so nothing is logged while a game is being made; the 189 `add_core` of a
  BlackICE save of March 1936 are each a core the province had not; every history of that save and of Their Finest Hour's
  of 7 January is written back byte for byte. *Not established*: whether a release's core (`war.md`) is logged - here it
  is not - and whether anything else is.

## 5. What the second increment reads: the units

From `FINDINGS-savegame.md`, section C, [exe] but where marked.

**Ids.** A unit's, a brigade's and a line's id is a pair (section 3). What the history made is type 41, and its serials
are the numbers a new game here gives them - one count over units, brigades and lines - so they are kept as they are;
the save's top-level `unit` is the next of them. What the player minted in play is type 4713, numbered here from that
counter on in the order it was minted - serial 1 is the counter itself, so the history's numbers and the player's run on
with no gap - and a unit's place among its country's units, which reinforcement and the shares go by, is the original's
(*Ours*: the numbers themselves are this game's). Any other type - another peer's - goes after both. A leader's id is
his own (type 37), the number his file gives him. The counter is kept (`CGameState.HistoryUnitNext`), which is how the
writer gives each number back as its pair (section 9).

**The tree.** A country's top-level `theatre`, `armygroup`, `army`, `corps`, `division`, `navy` and `air` blocks, each
with everything under it:

| block | keys read |
| --- | --- |
| unit | `id`, `name`, `base`, `leader`, `previous`, `movement_progress`, `path`, `location`, `retreat`, `dig_in`, `attack_delay`, `combat_hours`, `is_prioritized`, `can_reinforce`, `can_upgrade`, `fuel` and `supplies` (what it was given), `start_date` and `end_date` (the order's two hours, `landorders.md` section 5), `disengage`, `possible_retreat`, `track` (shadowed by a patrol), `was_paradropped`, `is_reserve`, `plan`, `target` and `staging_province` (the AI's sealift and an airborne army's staging), `at_sea` (the hours before a fleet starts another battle), `country_intel` (what other countries were given to know of it, three numbers a grant - the country's place plus one, which is the original's id of it, the days left, the level, each stored as written; section 20), the order, every brigade, every unit under it |
| brigade (`regiment`, `ship`, `wing`) | `id`, `name`, `type`, `organisation`, `strength`, `highest`, `experience`, `is_reserve`, `pride`, `current_distance`, every `<technology>={level progress}`, and a carrier's `air` groups |
| order | `province`, `target`, `stance`, `start_date`, `death_date` (the end hour; `1.1.1` none), `return_to_base`, `time`, `priority`; a patrol's and an intercept's `provinces` and a join's `join_fleet` (the unit aimed at), an air order's `provinces` (its area), a sortie's `start` (its base's province as it was given), a `provinces` line a waypoint and `current` (`navalmissions.md`, section 6), a raid's `attack` (its hours to the next try at the convoys - *inferred* from the field it is written from), an escort's `convoy` and second `province`, a support attack's `combat`, an air supply's `supplies` and `fuel`, an invasion's `transport` (the sea the landing is made from, `FINDINGS-transport.md` B.1) |
| plan | `active`, `allow_hq_reorg`, the three stances, `our_power`, `their_power`, `embark`, `debark`, `path`, `path2`, `ops_area`, every `objective`, `min` |

- **A unit with no `location` is thrown away**, as the original deletes one - but the unit of a `unit_deployment`,
  which never has one.
- **A brigade goes in among its unit's by its type's `priority`**, as every brigade joining a unit does, and not
  simply after the last read (`units.md`, section 3, *The order of a unit's sub units*): the original's reading of a
  `regiment`, `ship` or `wing` adds it so. A save the original wrote is in that order already, so it is written back as
  it was - `write` on `Germany1936_01_07_22.hoi3` gives a file byte for byte the same before and after the rule was
  built; a save whose blocks are in another order is put in this one as it is loaded. `confirmed`
- **A carrier's air group is read inside its ship**, the only place it is written, and based where the fleet is.
- **A land unit aboard a fleet or an aeroplane is read inside its carrier**, and once every unit is read it is put back
  under its land superior by `parent` - at the end of its children - or at the top of its country's units where it has
  none, and aboard; a fleet's passenger is dug in nowhere and stages nowhere, as the original's fleet zeroes both.
- **An order goes on from where the save has it**: nothing in it is started again. A target is found once every unit is
  read, and a patrol's marks the fleet shadowed.
- **No brigade takes its historical model**: a save never writes one, so a brigade's figures are its type's and its
  levels' and nothing else, and the strength and organisation are as written. **What it is shown as needs none**: the
  original works it out from those levels wherever it shows it, its builder's models where `builder` names one
  (`units.md`, section 5), and so does this. A brigade's and a line's `builder` are read and written
  back, and given in play as the original gives them: a brigade's its owner at its first whole level
  of equipment, a line's its country where no licence names another (`units.md`, section 5).

**The rest of a country's military part:**

| block | read |
| --- | --- |
| `active_leaders` | each `<id>=` a leader of the files', in service in that order: `rank`, `skill` (only where not the file's), `current_experience`, `gainable_trait` (`duration`, `current`, each gainable trait's progress - kept by the definition, as the original's map is, so a trait two definitions give is written twice under its name, in the order they were begun, and read back each to the first definition of the name not yet taken: BlackICE's `night_flyer` for land combat and for land bombing, measured on its save of March 1936) and `trait` - one held already not added twice; then his skill and experience raised to their floors. A number of no file's leader is passed over |
| `military_construction`, `building_construction`, `convoy_construction` | in queue order, interleaved as written, each with `id`, `size`, `cost`, `duration`, `progress`, `status`, `location` - **never priced again**; a unit's line its `name`, `unit`, `manpower`, `is_reserve` and `factor`, `accumulated_experiance` and `accumulated_progress`, and each brigade's `id`, `name`, `experience` and `model`; a building line its `building`, counted from one in the file's order; a convoy line escorts where its second `status` is `yes` |
| `unit_deployment`, `building_deployment` | a finished unit with no location, with the deployment's own `id` (`CUnit.DeploymentId`), and a finished building, waiting to be placed |
| `auto_maintain_convoy`, `auto_supply_convoy`, `auto_resource_convoy` | the three switches |
| `saved_templates` | in place of the country file's and as the save has them, the empty `PW_TEMPLATE_` ones kept - they are the places a design may still be saved in (`builders.md`, section 5); nothing is added to a save's list [exe] |

**Checked** with `OpenHOI3.SaveCheck load <install> <save> [hours] [later save]`, which finds every unit, brigade,
leader in service and line of the save by its number and sets it beside the save - and, given a later save of the same
game, runs to its hour and does it again, counting what differs by country. On 2026-11-04:

- `Germany1936_01_07_22.hoi3` read: **2,001 of 2,001 units** - location, path, progress, leader and order - **4,072
  of 4,072 brigades** in strength, organisation and experience, **3,303 of 3,303 leaders in service** in order, rank and
  experience, and **179 of 179 lines** in number and progress. `Ireland1938_08_25_03.hoi3`, with carriers, passengers,
  deployments and two years of the player's units: 2,304, 5,127, 4,623 and 253, all of them, and 24 hours run on.
- From `_01_07_22` to `_01_08_02`, four hours over a midnight: locations 2,000 of 2,001, paths 1,980, orders 1,993,
  strength 3,945 of 4,072, **organisation 3,100 of 4,072 - Germany's every brigade the save's** - and the lines'
  progress 173 of 179. What differs is the AI and one thing not settled: Japan's 319 come from a theatre headquarters
  its fresh AI makes in the first hour (the save's theatres are in its `ai` block, not read), which raises the officers
  it needs; Britain's 219 are each a brigade reaching the ceiling the night's officers raise an hour after the save's
  does (*Not established*).
- **A brigade's `builder`** since 2026-11-14: read, 4,075 of 4,075 in `Ireland1936_02_06_02`; run on to `_03_11_04`,
  34 days in which the original's upgrade share names 390 brigades' owners, **3,819 of 3,819 where the hours left the brigade's
  levels the save's** and 3,885 of 4,075 in all - the rest a level the AI's other research or share brought a day or more
  apart. Before the upgrade share named anyone, 3,666 of 4,075.

The first run found one fault, mended: the officer ratio is made in the hour, so a loaded game's first hour held every
brigade to its type's own organisation until the ratio was made as the game is entered.

## 6. What the third increment reads: wars, pacts, trade and convoys

The first half of the third increment. Read off the saves and the history's own readers, whose blocks are the same
shape; nothing in it needed the executable read again.

| block | read |
| --- | --- |
| `active_war`, `previous_war` | the name, `limited`, every `attacker` and `defender` in order, `action` (the hour of its last action), and each `war_goal` - `casus_belli`, `actor`, `receiver`, `country`, `region` - filed under its actor, as the history's goals are; a finished war onto the list of finished wars. A war has no start date in a save |
| `diplomacy` | `guarantee` (its start; its end is twenty years on, `agreements.md` section 6), `alliance`, `vassal` (the second a puppet of the first), `nap`, `embargo`, `influence` (for its influencer's faction), `align` (for its leader's) and `warning` (kept and written back, nothing more, `agreements.md` section 12), each `first`, `second` and `start_date`; `trade` - `from`, `to`, `start_date`, `trade_from` and `trade_to` in the goods' order (`trade.md`, section 1), and its `convoy`, found among its owner's once every country is read |
| a country's `convoy` | its number (type 42 - its own count - whose serial is its number here, as a new game numbers convoys), `start`, `end`, `path`, `convoys` (its transports), `escorts`, `start_date`, `last_attack`, `daily`, `trade`, `ship` (a flag for each good it carries, in the goods' order), `lend_lease` and `lendlease_targets` (the giver it serves) |
| a country | `convoys` and `escorts` (its pool), `mobilize` (written only while mobilised), `slider_locks` (the production screen's slider locks, written for the played country alone and read from any block; `sliders.md`, section 3) |
| a province | `drawn`, `last_drawn`, `throughput`, `last_throughput` - what was asked of it and what passed, today and yesterday, which the day's carrying works from (`supply.md`, section 12) |
| top | `convoy`, the next convoy's number |

What a convoy would have and what its loading land yields are worked out by the day, as in a new game. The Allies'
copies of a guarantee (`factions.md`, section 5) come back as plain guarantees, which act the same.

**The reading found a fault in the Clausewitz reader**, mended: a block with no key - a save's list of finished battles
is a run of them - was skipped while its closing brace closed the block around it, so everything after it in a save
was read a level too high. Now it holds its own entries. Nothing a new game reads changed: the script check, the
technology levels and the AI's strategies are as they were.

**Checked** with `OpenHOI3.SaveCheck load`, which now also sets the wars by name and sides, the goals, every kind of
pact, the routes with their convoys, every convoy - harbours, transports, escorts, goods, way - and each country's pool
and mobilisation beside the save. On 2026-11-05: `Germany1936_01_07_22.hoi3` - 1 war and its goal, 22 guarantees, 9
alliances, 9 puppets, 1 influence, 43 routes, 241 convoys and 101 pools, all the save's; `Ireland1938_08_25_03.hoi3` -
4 wars, 21 guarantees, 10 alliances, 11 puppets, 2 NAPs, 3 influences, 4 alignments, 580 routes and 547 convoys, all
of them. Four hours on to `_01_08_02`: the pacts the same, one trade route the AI's own, and with Italy's mobilisation
read and yesterday's pools (*Ours*) **organisation 3,203 of 4,072 and strength 4,011** (3,100 and 3,945 in section 5).
Two of Britain's and Japan's supply convoys are dropped at the first midnight where the original keeps them
(*Not established*).

## 7. What the third increment reads: battles, finished battles and sunk ships

The second half of the third increment, read out of the original for it (`reversing/findings/FINDINGS-savedbattle.md`).

**`sunk_ships`** [exe] is every ship that has left the game this session - sunk at sea, finished by bombs, or gone with
its fleet when the fleet was disbanded or taken out of the game - in the order they went, each under its owner's tag,
which is all that says whose it was. Nothing is ever taken off it. It is written as a ship in a fleet is, with `sunk_by`
(its sinker's own id) where it was sunk. Here it is `CGameState.SunkShips` (`Sim/Units/CSunkShips`), kept in play from
now on: a ship sunk in a battle at sea or by bombs, and every ship still in a fleet `CCombatRetreat.RemoveFromGame`
takes out. It comes before `combat` in the file, so a battle's ships are found in it.

**`combat`** holds each battle being fought under its kind's key - `land_combat`, `naval_combat`, `air_combat`,
`ground_bombing`, `land_bombing`, `naval_bombing` - and `history`. A battle is made blank and put on the list of battles,
**a bombing at its front and any other at its back** [exe] - in play as on a load, so **a save's bombings come back in
the opposite order**, and a bombing's hour is run first. Then [exe]:

| key | read |
| --- | --- |
| `location` | the province (`CCombat.Province`) |
| `day` | the rounds fought, -1 before the first hour (`Hour`) |
| `duration` | the hours begun (`Duration`); the two are equal after any whole hour |
| `terrain` | checked against the terrains; the province's is what a battle here fights on |
| a side's `unit` | each taken on as a unit joining in play is (`CCombatSide.Add`, `CNavalBattle.Join`, `CAirBattle.Join`, `CBombing.Join`): its owner on the side, its brigades' targets forgotten, what it brings counted into `size`, and **a fleet's ships put at their distances again**, a hundred further out since the battle has had a round - the saved `current_distance`s do not survive. Nobody goes into reserve: the original loads a save before any game is on screen |
| `dice`, `losses` | as written |
| `sunk_ship` | the ships the side has lost, or a bomber's has finished, found in `sunk_ships` by their own ids |
| `size` | one figure for each unit type, in the original's database order [mod: units/*.txt] - its empty type first, then the `units` files in the byte order of their names, upper case first (`CSubUnitType.DatabaseIndex`) - overwriting what the joins counted. A side counts **a land brigade's strength a hundred times over** - men, at a constant hundred to a point [exe] - **and one for a ship or a wing**, whatever its strength, every time a unit joins, so one that joins twice counts twice; a bombing's sides count nothing (`CCombatSide.Size`) |
| `tactic` | the tactic's place in `common/combat_tactics.txt` from 1 [mod: common/combat_tactics.txt]; written only where the side has one, which is every land side |
| `front`, `reserves` | a land side's lists, in their order, as written |
| `positioning` | a naval side's, overwriting what the joins worked out without the roll; the roll is not saved and never made again |
| a bomber's `strength`, `building`, `pool`, `current_producing` | what its hits put on their targets, counted as they land (`StrengthDealt`); the levels it took off each building, the empty building first and then `common/buildings.txt`'s order [mod: common/buildings.txt]; what it took of the stockpile and of the day's production, in the goods' order |

As a battle's block ends [exe]: it has begun, so its first hour is an ordinary one - no start, no naval roll; each unit
holds it again; **a land battle sets up its attacker's front where it is not, asking twice, and never its defender's**,
and sums its tactics; a ground bombing's side with nobody on it is the province's holder's. A land side's front counts as
set up unless it has units and none of them on a list - a side saved before its battle's first hour, which no reference
save has, nor can a player's attack make one: ordered while paused and saved at once, the save holds the
march and not the battle, which the hour makes (`Soviet_Union1941_07_16_19` and `_20`, province 1985); such a defender would stand with an empty front and lose at the fourth hour without a shot, which
is the original's. Entering the game, every unit in a battle starts its count towards breaking off again from nought.

**`history`** is the battles finished in the past week: each entry's `location`, `attacker` and `defender` (`---`
none), `end_date`, `convoy` (written only for a raid on a convoy) and `type`, the kind from 1 - land, naval, air,
ground, land and naval bombing [exe]. They are put at the end of the list as written; a load prunes nothing, and the
first hour prunes to a week as every hour does.

**Checked** with `OpenHOI3.SaveCheck load`, which now sets every battle - kind, province, hours, both sides' units - each
side's dice, losses, tactic, lists, sunk ships, positioning, `size` and a bomber's tallies, the order of the list of
battles, whether each unit holds its battle, every finished battle and every sunk ship beside the save.
All of them in five saves: `Ireland1938_08_03_14.hoi3` - 4 land battles and 3 land bombings, 56 finished, 30 sunk;
`Ireland1937_11_02_21` - 2 land and a naval battle, 22 and 27; `Ireland1936_02_02_04` - a land and an air battle and a
land bombing; `Germany1936_09_02_21` - a land battle and a ground bombing, 22 finished; `Ireland1937_07_05_02` - a naval
battle, 18 sunk. A day runs on from each without fault.

## 8. The writer, its first increment

`CSaveWriter` writes a game as the original's file, `CSaveTextWriter` with the original's layout [exe]
(`FINDINGS-save.md`; `FINDINGS-savegame.md`, B.1 and B.2): lines end in CR LF; a key is indented a tab a level, the top
level at column 0; a block's brace stands on its own line at its key's indentation; the root opens no brace and still
closes one, so the file ends with one too many; a list of numbers stands at column 0, each followed by a space, its
brace closing on the same line; a building's pair puts a space before each figure; a country's shares are a list
indented at its block's depth, with five places; `faction={` is written with no line's end, so the first faction's
key follows it on the line. The text goes out byte for byte as it was read: the readers take Windows-1252 as Latin-1,
which keeps every byte. **A country's `variables`** are its tree walked in order - by name, the case folded down - and
**a variable at exactly nought is left out** [exe] (`reversing/findings/FINDINGS-negatives.md`, section 7): asking
`check_variable` for one a country does not have makes it, at nought, for the session alone. BlackICE's triggered
modifiers ask for dozens, and the save of 16 March 1936 holds none at nought and every block in that order, 106 of 106.

**What it writes**, in the original's order and each key where the original writes it:

| block | written |
| --- | --- |
| top | `date`, `player`, `convoy` (the next convoy's number), `seed`; every province by id; every country in `common/countries.txt`'s order; `faction`, each with its members |
| province | `flags`, `owner`, `controller`, every `core`, `manpower`, `leadership` and `revolt_risk` above nought, `strategic_resource`, every building built or working (its pair), `points`, `nationalism` where not nought, the seven pools each where any good is not nought - `pool`, `throughput`, `last_throughput`, `drawn`, `last_drawn`, `current_producing`, `max_producing`, a pool's goods supplies, money, crude oil, fuel, metal, energy, rare materials - `weather`, each figure not nought and the pressure where not the define's, and every `modifier` an event gave |
| country | `human` for a played country, `flags`, `variables`, `capital`, `acting_capital`, `technology` (every technology's level and progress), every category's ability, `diplo_influence`, `distribution`, `leadership`, `neutrality`, `officers`, every filled post, every law, `ideology`, every `modifier` an event gave, `manpower`, the four `auto_*`, its relation, threat and occupation policy with every country that owns land, itself among them, `mobilize` while mobilised, `dissent`, `national_unity`, `effective_neutrality`, `highest_threat` |

**What is not held is not written** - no stand-in for it, as nothing here answers from one. A technology's third figure,
the leadership put into it, is written nought, and `notech`, the database's empty first entry, not at all.

**Checked** with `OpenHOI3.SaveCheck write <install> <save> [written file]`, which loads a save, writes it, sets every
province block beside the save's byte for byte and every block key by key - what the save has that was not written,
what was written that it has not, values that differ and keys out of its order. On 2026-11-05, `Germany1936_01_07_22.hoi3`:
**9,372 of 14,167 province blocks byte for byte, every other differing only by `out_of_supply_days` (4,400), `capital`
(402) and one `history`**, which the game does not hold - since 2026-11-14 `out_of_supply_days` is held and the same
4,400 come out one higher than the save's, entering having counted them once more as the original's does (`supply.md`,
section 18), and the count is unchanged; every country's keys in the save's order, the written ones the
same but each technology's third figure; `Ireland1939_09_06_18.hoi3` the same, with 8,548 provinces byte for byte and 22
countries' effective neutrality a few hundredths off, the threat having moved within the day. **The check found a gap in
the loader**, mended: `highest_threat`, the country each fears most, was not read, so every loaded country had its whole
neutrality as its effective neutrality - 98 countries of the 1939 save, Britain 68 where the save has 0. **And a second**:
the modifiers events have given a country or a province, `modifier = { modifier = .. date = .. }` - 22 in the save of
16 July 1941 - were reported and not read; they are read and written now.

## 9. The writer, its second increment: the military part

What the loader's second increment reads (section 5), written as the original writes it [exe]
(`FINDINGS-savegame.md`, sections C.1 to C.8): `CSaveUnitWriter`, and a `Write` beside each reader - `CSaveOrders`,
`CSaveLeaders`, `CSaveLines`.

**The top level** gains `unit`, the history's counter, after `convoy`, and after `seed` the `id` block, the last serial
of type 4713. **Every number goes back as its pair** (section 5): below the counter the history's own serial of type
41, from it on type 4713 counted from one. The `id` block is the game's own count of what it has minted, where the
original gathers the highest serial of what it holds; after a load they are the save's, and the original numbers on from
it either way. **A new game counts as the history's everything it made before the game is entered**, its two days among
it: the original's start save holds nothing of type 4713, its `unit` counter is 5,608, and a new game here comes to the
same; its `id` of 106 counts what the original minted in those days and never writes, and here nothing is, so none is
written.

**A country's military part**, after `manpower` and in this order: the queue, each line under its kind's key; the
four `auto_*` switches; `active_leaders`; the units at the top of its tree; what waits to be placed; then the relation
blocks, and `saved_templates` after them.

| block | written |
| --- | --- |
| line | `id`, `size`, `cost`, `duration`, `progress`, `status`, `location` where one, `country`; a unit's `name` where of two letters or more, `unit`, `manpower`, `is_reserve` and `factor` for a reserve, each brigade under its type (`id`, `name` where one, `model` - an indented list - and `experience` above nought), `accumulated_experiance`, `accumulated_progress`; a building line's `building` counted from one; a convoy line's second `status`, whether it builds escorts |
| leader | `<id>=` at column 0, `rank`, `skill` where not his file's, `current_experience` with five places, `gainable_trait` - each trait's progress, `duration`, `current` - and `trait`, a list of words at column 0, where he has any |
| unit | `id`, `name`, `base` for a fleet or an air unit not on a carrier, `leader`, `previous` above nought, `movement_progress`, `path` (an indented list) where it has one, `location` where it has one, `retreat`, `dig_in`, `attack_delay` and `combat_hours` above nought, `is_prioritized`, `can_reinforce`, `can_upgrade`, `fuel`, `supplies`, the brigades, the units under it but those aboard, the order, `start_date`, `disengage` and `possible_retreat` while the count runs, `end_date`, `track`, `was_paradropped`, the `plan` of an active corps or above; a land unit's `target`, `staging_province` and, aboard, `parent`; a fleet's or an aeroplane's passengers, each under its level; a fleet's `at_sea`, last |
| brigade | `id`, `name`, `type`, `organisation`, `strength`, `highest`, `experience`, `is_reserve`, `pride`, `current_distance` while its unit is in a battle - not a bombing - `sunk_by`, a `<technology>={level progress}` line for each of its type's technologies, and a carrier's `air` groups |
| order | `province`, `target` for an intercept (the fleet its order names) or a join, `stance`, `start_date` and `death_date` (`1.1.1.0` none), `return_to_base`, `time`, `priority`, `stop`; an air order's `return_to_base` and `priority` again, a naval order's own - its `return_to_base` always `no` - and its `capital`, `sub_unit` and `other`, always nought; an air order's `provinces`, a line each, and a nought for each air type in the database's order; a patrol's fleet (the null pair for none) and an intercept's once its search has found one, each followed by an empty line; a join's `join_fleet`, or its second `target` and an empty line; a raid's `attack`, a sortie's `start`, `provinces` and `current`, an escort's `province` and `convoy`, an invasion's `transport`, an air supply's `supplies` and `fuel`, a support attack's `combat` once it has joined |
| plan | `active`, `allow_hq_reorg`, the three stances, `path` and `path2` where any, `our_power`, `their_power`, `embark`, `debark`, `ops_area` (a list at column 0), each `objective`, `min` |
| templates | each template its types at column 0, an empty one an empty block - the country's twelve as it holds them, the empty `PW_TEMPLATE_<n>` among them (`builders.md`, section 5) |

A unit's `disengage` comes between its two dates in every save - the fact base had the dates together, and is corrected.

**The order keys the game does not use**, read for the writer (`FINDINGS-savegame.md`, section C.11) [exe]:

- **`stop`, the halt figure**, is -1.000 from every order's constructor; an order given by a command takes the stance's
  `AGGRESSIVE_`, `DEFENSIVE_` or `PASSIVE_ORGANISATION_LIMIT` [mod: common/defines.lua], and one the engine makes itself
  - a null order, its own move order, and the carrier protection an air unit on a carrier is given unasked - keeps
  -1.000. Nothing in the original was found reading it but its writer, and nothing here reads it: it is kept on the
  order (`CMission.Stop`), set where `CUnitOrders.Give` gives an order and left at -1.000 by `CCarriers.GiveDuty`, so
  that a save says what the original's would.
- **A naval order's `capital`, `sub_unit` and `other` are nought for good**: the routine meant to count the fleet's
  capital ships, submarines and others into them counts into a copy and keeps nothing. Written nought; a save's other
  than nought is reported.
- **An air order's figure for each air type** is one of a list of noughts its constructor makes; written nought for
  each air type in the database's order, and a save's other than nought reported.
- **A naval order's two `return_to_base`** are the order's, set when it is told to return, and the naval order's own,
  which nothing in play sets; a load puts both into the naval order's own, so **being told to return is lost on a load,
  in the original as here** - which `Ireland1937_10_03_21` shows, an interceptor told to return going on with its
  intercept once loaded. Written the order's and then `no`; a save's naval order's own set is reported.

**An intercept's `target` and `provinces` are two things** [exe]: `target` is the fleet the order names, kept as
`CMission.OrderTarget` and read by nothing here; `provinces` is the fleet its search has found, `CMission.Target`,
written only once there is one - an intercept still waiting in port writes none, as in the saves of July and October
1937 and the first hour of May 1940's. The loader took both as the fleet it is after, which sent a loaded waiting
interceptor straight out to sea. The AI's intercept names the enemy fleet it is given on (`moving.md`, section 14), as
all six of the original's saved intercepts do; at first it named none, and so wrote no `target`.

**A deployment's number** is its unit's and one [exe]: a line's unit takes a number and **two are passed over**, the
first for the finished unit's deployment - the original's own lines do so, from a file and in play. A line ordered or
going on to the next of a series here passes them over too now, and a finished unit's deployment takes the first
(`buildqueue.md`, section 4); a deployment with no number could be found by nothing in the original, and never placed.

**A brigade's, ship's and wing's `home`** - the province it was raised in - is held, read and written
(`CSubUnit.Home`), after its `name`. *Measured* on Their Finest Hour's save of 7 January 1936 and BlackICE's of 16 March:
every brigade of a headquarters made in play has one, its province as it was made - the theatres' on entering (86 and
66), the agents' corps, armies and army groups (395, all) - and so does every rebel brigade, the province it rose in;
nothing an order of battle made at the start has one, and so here. Six ships and three wings of the BlackICE save
carry `home=0`, kept as read. *Not established*: whether a unit built and placed, one an event's `load_oob` makes in
play (three militia brigades of REB in that save have one), `add_brigade` or a release gives one - here none does.

**A fleet below its own passenger** [exe; `reversing/findings/FINDINGS-savegame.md`, C.3]: a land unit aboard a fleet is
written by the fleet, but where that fleet stands below one of the land unit's own children - a corps carried by a fleet
it commands - nothing else would ever reach the fleet, so the fleet is written **in the land unit's place**, under its
superior or at the top of the country's list, the land unit aboard it naming that superior as its `parent`, and its own
children written inside it with the fleet left out. A unit already written in the save is passed over wherever the tree
comes to it again, as the original's marks itself written as it starts. Only a fleet: a land unit aboard an air unit has
no such exception. A load reads it as any fleet in a land unit's block: the fleet under the unit whose block holds it, the
passenger aboard and back under its superior - so **the fleet comes back under the passenger's superior**, however far
below the passenger it stood, as the original's load does (*inferred* from its readers; not run). Checked with a theatre, a corps and its fleet read and written to the byte
(`SaveUnitWriterTests`).

**Not held, so not written**: a unit's `country_intel` and a lent unit's
`expeditionary_owner` and `expeditionary_date`. **A paradrop's `message` and a rebase to a carrier's `carrier_target`**
are held, read and written [exe; `reversing/findings/FINDINGS-savegame.md`]: the paradrop's mark that it
has dropped once (`CMission.Told`), `yes` or `no`, **before every other key of its block**, always; the rebase's fleet
(`CMission.Carrier`) as `{ id type }` after the air order's keys, always - the null pair for none, the fleet's own number
where it has left the game - with an empty line after it, the fleet found again once every unit is read. In no save;
checked by a group of each read and written to the byte (`SaveUnitWriterTests`).

**Checked** with `OpenHOI3.SaveCheck write`, its `keys=` listing every key of the military part, and each country's
military part set beside the save's line for line with the keys above taken out. On 2026-11-05, every country's in
`Germany1936_01_07_22`, `Ireland1936_02_02_04`, `Germany1936_09_02_21`, `Ireland1938_08_25_03` (carriers, passengers,
deployments), `Ireland1940_05_23_18` and `_19` and `Soviet_Union1941_07_16_19` - 191,822 lines in the first; and in
`Ireland1937_07_05_02` and `Ireland1937_10_03_21` every country's but what a load changes as the original's does: a sea
battle taken up again, its ships at their distances again and its fleet's count towards breaking off from nought
(section 7), and an interceptor's being told to return. `write <install> new <start save>` writes a new game beside the
start save: the counter is the save's and the layout the save's; the figures and the trees are meant to differ, the
original's AI having moved by then. **The check mended the loader five times**: an invasion's landing sea was reported
and not read; a deployment's own number was thrown away; the player's numbers left a gap at the counter, so a new
game's first unit would have been serial 0, which the original never gives; a waiting intercept was sent after the
fleet its order names; and a naval order kept its being told to return across a load, which the original's does not.

## 10. The writer, its third increment: pacts, wars, convoys and battles

What the loader's third increment reads (sections 6 and 7), written as the original writes it [exe]
(`FINDINGS-savegame.md`, B.2; `FINDINGS-savedbattle.md`, A.2, A.3, B.2 to B.4): a `Write` beside each reader -
`CSaveDiplomacy`, `CSaveWars`, `CSaveConvoys`, `CSaveCombats` - and `sunk_ships` in `CSaveWriter`.

**The top level** gains, after the countries, `sunk_ships` - written always, `sunk_ships={ }` with none - and after the
factions `diplomacy`, `combat`, every `active_war` and every `previous_war`. **A country** gains, after
`national_unity`, `escorts` and `convoys` (its pool) and each of its convoys.

| block | written |
| --- | --- |
| `diplomacy` | **every pact in the order it was made, whatever its kind** - the original keeps them on one list - each `first`, `second`, the `end_date` the history gave a guarantee, an alliance, a NAP or a puppet (`vassal`) where it gave one - a NAP's too, the German-Soviet pact's 1941.6.22 at the 1939.9.1 bookmark, and `start_date`; a trade's `to`, `from`, `trade_from` and `trade_to` in the goods' order (lists at column 0), its `convoy` where it has one, then `first` (its `from`), `second` (its `to`) and `start_date` |
| `active_war`, `previous_war` | `name` - a war made in play's written out, "2nd War of German Aggression", as the war list shows it - `limited`, every `attacker` and `defender` in order, `action` (`1.1.1.0` none), `original_attacker` and `original_defender`, `---` in every save, and each `war_goal`'s `casus_belli`, `actor` and `receiver` - and its `country` and `region` where it names them, in no save, so where they go is *inferred* |
| a country's `convoy` | `id` (type 42), `start`, `end`, `escorts`, `convoys`, `path` (an indented list) where it has one, `last_attack` (`1.1.1.0` never), `start_date`, `daily` - always, each good not nought in a pool's order - `trade`, `ship` (a 1 or 0 for each good, at column 0), `lend_lease`, and `lendlease_targets`, the giver, for a lend-lease convoy |
| `sunk_ships` | each ship under its owner's tag, as a ship in a fleet is written |
| a battle | under its kind's key, in the list's order: `location`, `day`, `duration`, each side, `terrain` (the province's) |
| a side | `dice`, every `unit` in the order it joined, every `sunk_ship`, `losses`, `size` - a figure for each type of the database, the empty type first, at column 0 - `tactic` where it holds one; a land side's `front` and `reserves`, a naval side's `positioning`, a bomber's `strength`, `building` (the empty building first), `pool` and `current_producing` |
| `history` | the finished battles' own `history` key, left out where there are none; each entry an empty key and its block - `location`, `attacker`, `defender` (`---` none), `end_date`, `convoy` where set, `type` - and a one-space token after each, so the first stands after a line of indentation and the closing brace after the last token |

**Each pact holds its number among the pacts** (`CGameState.NextPact`) - an alliance, a guarantee, a NAP, an embargo,
an influence, an alignment and a trade route its `Made`, a puppet its country's `PuppetMade` - given as it is made in
play, in the save's order as a save is read, and for a new game **by its start date and within a date in the order the
history's files are read** - the alliances, the guarantees, the NAPs and then the puppets, each file in its order - as
the original applies its history a day at a time: the start save's guarantee of 1935 stands before its alliances of
1936 (`CGameStateLoader.NumberHistoryPacts`; *measured* on the start save). An alliance and an embargo now hold their
start, and a guarantee, an alliance and a puppet the end the history or a save gave them, which only the writer reads.

**A war's name**: a war made in play is written under its name written out, so the writer is handed the localisation;
and **a save's name a declaration made is read back into its parts** - the key whose text it fits, its order and its
adjectives, each a country's - so that a war declared after the load is named against it, as the original's
`CGameState_IsWarNameTaken` compares names (`war.md`, section 7). At first a loaded war kept only its text,
and a German declaration after loading the 16 July 1941 save would have been "War of German Aggression" a second time.

**A history war's `action`** is the hour the history is folded to, not its first entry's: the start save's war of 3
October 1935 has `1936.1.1.0`, which a new game now gives it - measured, and then read: entering a new game sets every
active war's to the tick (`FINDINGS-savegame.md`, A.5).

**A new game's finished wars** [exe] (`reversing/findings/FINDINGS-war.md`, C.13.1): every file of `history/wars` is a
war, whatever it holds [mod: history/wars]; one with somebody on both sides on the start date is fought, one that is
not and began on or before it - its first dated entry, or none at all - is finished, a `previous_war`, and one that
begins later is neither. So the base game's two files with no war in them - `ContinuationWar.txt`, a comment alone,
and `SovietJapaneseWar.txt`, all commented out - are **the two nameless `previous_war`s every save of the original
holds**, and a new game here holds them too (`CWarReader.Read`); they had been missing.

**Not held, so not written**: a `casus_belli` pact (`type`,
`first`, `second`, `start_date`; two in the 16 July 1941 saves). ~~An `undeclared_war`; a sunk ship's `home`~~ - both
held, read and written: the undeclared war with the war's script (`war.md`, section 15), a sunk ship's `home` and
`builder` as a living one's, the ship keeping them as it sinks (section 9).

**Checked** with `OpenHOI3.SaveCheck write` and each block set beside the save's as text. On 2026-11-05, in
`Germany1936_01_07_22`, `_03_31_19` (lend-lease convoys) and `_09_02_21`, `Ireland1936_02_02_04`, `1937_07_05_02`,
`1937_10_03_21`, `1937_11_02_21`, `1938_08_03_14`, `1938_08_25_03`, `1940_05_23_15`, `_18`, `_19`, `1941_07_16_18` and
`Soviet_Union1941_07_16_19`: **every war and finished war, and every country's pool and convoys, the save's byte for
byte** - 14,666 lines of convoys in `Ireland1938_08_25_03`; **the pacts byte for byte** but for what is not held, in the
save's order - 12,715 lines in the same save; **every battle and every list of finished battles byte for byte** in the
five saves with battles - land, naval and air battles, a ground and land bombings, 454 lines of finished battles in
`Ireland1938_08_03_14` - the bombings coming after a load in the opposite order, as the original's load turns them
(section 7); and every sunk ship but for `home` and `builder`. `write <install> new <start save>` gives the start save's
283 lines of pacts byte for byte.

## 11. Saving in play: the save dialog and the autosave

**The save dialog** is the in-game menu's (`ingamemenu.md`, section 6): it lists the player's `save games` folder and
the install's, writes to the player's, offers the country's name and the hour, and asks before writing over a file.
A save is `CSaveWriter`'s text in the original's bytes, the file truncated where one stands (`CSaveFiles`) - or, where
the player's `compress_saves` is on, as it is by default in an enhanced game, that text in a zip archive of one
entry (section 30). **The dialog's save is made as an autosave is** (below): asked for, then made beside the frames
that follow from the game as it stood - no hour runs first - and written on a thread of its own; a name Windows would
refuse is refused as it is asked (`CInGameMenu.Save`, `CSession.WantSave`).

**The autosave** [exe] (`reversing/findings/FINDINGS-autosave.md`):

- **Decided as each day begins**, by the interface's daily update after the day's pass: what an earlier day decided
  and has not been written yet is dropped, then the frequency is asked of today. Never in a tutorial - there is none
  here.
- **The frequency** is `settings.txt`'s `autosave` [mod: settings.txt, the game options window]: `NEVER`; `WEEKLY`, a
  day whose number from the calendar's start, less one, is a whole number of weeks; `MONTHLY`, the 1st; `HALFYEAR`, the
  1st of January and of July; `YEARLY`, the 1st of January, the default; `FIVE_YEAR`, the 1st of January of a year
  five divides (`CAutosave.IsDue`).
- **Written a frame later** in the original: the frame that finds the decision only marks that it has waited, and the
  next writes, so what it holds hangs on the speed. **Here too it is written a frame later, and no
  hour of the game is started in between**, so it always holds the turn of the day (`CSession.DecideAutosave`,
  `HoldAutosave`; `docs/compatibility.md`, entry 16). The frame between is the notice's.
- **Made beside the frames, written on a thread of its own** - *ours*, since 2026-12-13: the original writes on the
  frame's thread, the window standing still while it does, which on BlackICE's 1960 save was 21 to 24 seconds. Here,
  once the notice's frame is drawn, the save's text is made on the hours' worker in the hours' place, as the Wiki makes
  a page (`tick.md`, section 2): the game held for it as for an hour - nothing reads it, no hour or order runs, every
  event but the camera's waits - while the frames are drawn and the map's camera moves; then the file is written from
  that text on a thread of its own while the game goes on (`CSession.BeginSaving`, `Content/Saves/CSavesWriting`). The
  same reading at the same hour as the frame's thread made, so the same file. Saves are written one after another in
  the order they were made, the three files shifted along before the next save's, and leaving the game or the program
  waits for the last (`CSession._ExitTree`). Hours a script or `--days` runs with no frame between make a held autosave
  at once on the frame's thread, and write it the same way. **No save asked for is dropped**:
  where the session goes - the program quit, the game left for the menu, another game loaded in its place
  or the session made again around the same game - every save wanted and not yet begun, the menu's and an autosave
  decided on, its notice shown or not, is made then on the frame's thread in the order asked, and written before the
  program may end (`CSession.MakeWantedSavesNow`, `Content/Saves/CSavesWanted`; `SaveArchiveTests`). A failure is
  logged as below by the frame after it - and **shown to the player**, in the original's `DefaultInfoDialog` titled
  `SM_ALERT` with the log line, where the original shows nothing (`docs/compatibility.md`, entry 52); a name the menu's
  save refuses is told the same way. **A file is written whole beside where it goes, then put in its place**
  (`CSaveArchive.WriteWhole`): under its name and `.writing`, which no list of saves
  shows - the original's neither, the name not ending in `hoi3` - closed, and moved over the file of its name; an
  autosave's three are shifted along only then. So a program ended during the seconds a large save takes leaves every
  file as it was, where written in place it left a part of one - after the oldest autosave was already deleted - and
  the in-game list showed a file still being written. A part left by such an end is written over by the next save of
  its name; the bytes of a save are as before (`SaveWrittenWholeTests`).
- **Three files** in the player's `save games` folder: `olderautosave.hoi3` is deleted, `oldautosave.hoi3` becomes
  it, `autosave.hoi3` becomes `oldautosave.hoi3`, and the game is written to `autosave.hoi3`. **They are the
  original's own files** - the player's folder is shared, as the settings are - so a game played here shifts the
  original's autosaves along, and the other way round.
- **`debug_saves`** other than nought [mod: settings.txt] makes the original ignore the frequency and save on the 1st of
  every Nth month, one file a save, under a name the reading left part unread. **Not built**: said once, and nothing
  autosaves.
- **The notice `AUTOSAVING`** stands in the middle of the screen until the file is written (`loadingscreen.md`,
  section 6; built - this line said until then that no message says a save was made, which was the
  message log's and not the screen's). A failure is logged, `Failed to write save file`, and here shown in a dialog too
  (above; `docs/compatibility.md`, entry 52).

**Checked** by `SaveFilesTests` - the six frequencies' days, the three files shifted along and the dialog's names - and
with `--click`: the dialog listing the reference save folder newest first, offering `Germany1936_01_01_00`, asking
`CONFIRMSAVETEXT` before writing over that save and leaving it untouched on Cancel, and as Italy writing
`Italy1936_01_01_00.hoi3`, which `OpenHOI3.SaveCheck load` read back. **The hour an autosave holds hangs on the speed
in the original**: three reference autosaves - `1941.5.1.1`, `1941.6.1.1` and `1941.7.1.1` - were made at speed
and hold the first hour of the day, and at a slow speed it holds the turn of the day, `.0` (an account of the original). Here
it always holds the turn of the day, by decision.

### 11.1 An enhanced game's two extra autosaves

**Ours, built** (`gameoptions.md`, section 5, where they are chosen; `CExtraAutosaves`). Beside the
original's autosave and never in its place, each with three rotating files of its own, shifted along as the
original's are, in the folder the game's saves go to - so no set pushes another out:

- **Before the month ends**, `autosave_premonth.hoi3`, `oldautosave_premonth.hoi3`, `olderautosave_premonth.hoi3`: on
  the day of the month that is its length less the days chosen plus one, on the calendar of no leap years - with 2,
  the 30th of a month of 31 days and the 27th of February; with 1, a month's last day. 1 to 27, which keeps the day
  inside February. A rollback point just before the month's own work.
- **On a timer**, `autosave_timed.hoi3` and its two: every so many minutes of **real time**, 1 to 240, whatever the
  speed.

**Both are decided where the original's is, once as a day begins**, so a paused game takes none and a timed save lands
on the first day to begin after its interval is up. In order: the pre-month save, where today is its day and none was
asked for on this calendar day; otherwise the timed one - a timer not running is started and nothing saved, so the
first interval is counted from a day of play; then nothing until the interval is up. **A save of either kind starts
the timer afresh**, and switching the timed save off stops it. What is remembered - the timer, the day last asked -
is the session's and no part of the game or of a save. Between several machines they are the host's alone, as the
autosave is.

The rule is BiceLib's (`docs/bicelib/features.md` of the mod's repository, *Custom Auto-Saves*), with two things
otherwise. **Where one of them and the original's own fall on one day, both are written**: BiceLib shares the
original's single request, so there the day has one save, under BiceLib's name, and the original's is lost. And a
save is written at once, so there is no request to be cancelled and taken back.

## 12. The fourth increment: politics and the research queue

Read and written both ways (`CSavePolitics`), each key where the original writes it in a country block [exe]
(`FINDINGS-savegame.md`, B.4; `reversing/findings/FINDINGS-government.md`, A.6, B.4, B.5 and B.7):

| key | what | read | written |
| --- | --- | --- | --- |
| `research` | one a technology in the queue, in its order | a name no technology has is left out and reported | after the categories |
| `last_election` | the day of the last election, at hour 0 | `1.1.1.0` is never | then these three |
| `last_surrender` | the hour it last surrendered | `1.1.1.0` is never | |
| `election` | read by nothing in the original, loaded inverted and saved again | not kept | always `yes` - nothing sets it, and every reference save has it |
| `duration` | the country's own term in months, 0 its government's | | |
| `spiescaught` | the spies caught at home this month | | after `diplo_influence` |
| `organization`, `popularity` | `{ data = { a figure a party } }`, one by each ideology's number, number 0 included | made at the ideologies' count, a number past the save's nought | after the shares, **each key at column 0** |
| `government` | the form of government | none written is none | after `officers`; left out where there is none - the rebels' in every save |
| `ministers` | the pool of ministers it may appoint, in its order, each by its number in the country's file | a number the file does not give is left out and reported | after the tags' blocks, on one line, `ministers={1 2 }`, `ministers={}` with none |
| `cabinet` | each party's seats, by its ideology's number | **allotted again from popularity**, and the save's list kept behind | after the spies' keys, a list at column 0 |

**A load does not run a new game's setting-up**, so until this increment a loaded game had no party figures, no seats
and an empty pool, and the month's drift, the elections and the filling of posts worked on nothing; they are the save's
now.

**The cabinet after a load** [exe, *inferred* in part]: the original's `AfterLoad` allots the seats again from
popularity, as a new game's setting-up and every drift do (`FINDINGS-government.md`, B.4) - so a load here does too
(`CCabinet.Allot`). And reading `cabinet` **appends** the save's list to a cabinet already made, so the seats the game
uses are the first, and the save's list stands behind them, read by nothing and written again after them
(`FINDINGS-government.md`, B.7, *inferred* from the reading and the saves). `Germany1936_04_20_03`, a game that
had been loaded, bears it out: every country's `cabinet` has 22 figures, the first eleven the seats its
popularity allots and the last eleven another set. So a country keeps the list a save gave (`CCountry.CabinetLoaded`)
and **a game loaded here writes the seats and then the save's list**, 22 figures for a save of 11, and 33 for that one -
as the original's would.

**`nocategory`**, the null category's ability, is held, read and written, first of the abilities
(`research.md`, section 4): 0.000 in every reference save but BlackICE's OMG, which its hidden technologies teach.
**`last_mission_cancel`** is written as the null date every reference save holds, `"1.1.1.0"`, after `saved_templates`
(section 13). `nukes` is held, read and written (`nukes.md`). `war_exhaustion` is held, read and written (`warexhaustion.md`, section
6).

**Checked** with `OpenHOI3.SaveCheck write` and each key's text set beside the save's. On 2026-11-06, in
`Germany1936_01_01_00`, `_01_07_22`, `_04_20_03` and `_09_02_21`, `Ireland1936_03_11_04`, `1937_07_05_02`,
`1938_08_03_14`, `1939_09_06_18`, `1940_05_23_15` and `1941_07_16_18`, and `Soviet_Union1941_07_16_21`: **every
country's research queue, dates, spies caught, party figures, government and pool the save's byte for byte**, and its
cabinet the save's seats followed by the save's list, **but for Italy in `Ireland1936_03_11_04`**, whose saved seats
are not what its saved popularity allots - two to one party where the popularity gives one, the only such of 1,111
country-saves, likely an event that moved popularity without an allotment after it, so a load here allots it otherwise
as the original's `AfterLoad` would. `write <install> new <start save>` gives every key the start save's but
popularity and the cabinet it allots, which a new game's draw on our generator moves (`politics.md`, section 10).

## 13. The fourth increment: spies

Both ways (`CSaveEspionage`), after a country's convoys and before its `cabinet` [exe]
(`reversing/findings/FINDINGS-espionage.md`, the record's table; `FINDINGS-savegame.md`, B.4): `spies`, the free
spies, in thousandths; then five lists, each at column 0 with **an entry for the original's null country `---`
first** - nought, its date the null date (`FINDINGS-savegame.md`, B.2, item 14) - and then one a country in `common/countries.txt`'s order
[mod: common/countries.txt], so a country's place is its number here plus one (`espionage.md`, section 1):

| key | each entry | read into |
| --- | --- | --- |
| `spy_priority` | a whole number | the presence's priority |
| `spy_allocation` | thousandths | its level |
| `spy_date` | a date with its hour, unquoted, `1.1.1.0` for never | the hour its missions last changed |
| `spy_mission` | nine whole numbers a country, the missions in their order | the weights, and the shares worked out from them, which are not saved |
| `covert_ops_points` | thousandths | its covert-ops points |

A list that ends early leaves the rest nought. **Not held**: `last_mission_cancel`, which belongs to the active missions
(`active_mission`, `last_mission`), not built - `1.1.1.0` in every reference save, and written so.

**Checked** with `OpenHOI3.SaveCheck write` in the eleven saves of section 12, on 2026-11-06: **every country's spies
the save's byte for byte**. `write <install> new <start save>` gives every key the start save's but `spy_allocation`,
72 of 101 countries, which is the spies the two days catch by another roll (`espionage.md`, section 14).

## 14. The fourth increment: the top level's counters, flags, victory conditions, fired events and fronts

Both ways (`CSaveTop`, and the factions' and the player's in `CSaveLoader` and `CSaveWriter`), each where the original
writes it [exe] (`FINDINGS-savegame.md`, B.2):

| key | what | read | written |
| --- | --- | --- | --- |
| `automate_trade` | the local player's switch | given to the country played, whoever that is | after `player`, where one is played |
| `rebel`, `theatre` | the next number of the rebels' counter and of the theatres' | the game's counters | `rebel` before `convoy`, `theatre` after it |
| `rebel_faction` | a block a faction, in the order they rose: its `id` on the rebels' counter (type 39), `type`, `name`, `country`, a `target` each, `independence` (`---` none), `government`, the `province` it rose in, an `army` pair each - the army's number on the same counter - and the `provinces` it has taken, indented | the factions; every type-39 pair a load meets, the armies and their brigades in the REB block too, keeps its number for the save | after `id`, before `fired_events` |
| `flags` | the game's own flags, each `yes` | each set | after `unit` |
| `victory_conditions` | a `faction` list a faction - each chosen condition's name and date, `0.1.0.0` none, then the faction's name - and `game_finished` | as the original's loader sets them (`reversing/findings/FINDINGS-factionplay.md`, C.5): each named chosen, with its date, and **met where it has one**; the faction's others not chosen; a name the faction has not is left out and reported | after `flags` |
| `fired_events` | an `id = { id = N type = 40 }` an event that fires once and has fired | found by its number, put on the list in the save's order | after `rebel_faction`, **as the original's table is walked** [exe]: 511 buckets in turn, an event in bucket `((40 << 16) + id) % 511`, and each bucket's chain from its head, the latest in first (`reversing/findings/FINDINGS-bicereadings.md`, section 1) - BlackICE's save of March 1936 with 22 the first to tell; at first by number. A save loaded and written again turns round two events of one bucket, as the original's own does |
| `weather` | each front, its `direction` and `rotation` in thousandths, `speed` - the hours to its next move - `home` and `provinces` | the fronts, in order | after `sunk_ships` |
| a faction's `progress` | the victory points its members hold | the game's figure, made again each hour | the first key of its block |
| a faction's `country` | each member | seated in the file's order, the first named leading (below) | after `progress`, in the faction's order, the leader first |

**Three things a load had lacked**: a new game's choice of victory conditions is not run on a load, so a loaded game
had none chosen and the faction box's tooltip read "0/0"; the theatre counter was the history's, so a theatre made
after a load could take a number a loaded one had; and a loaded game had no fronts, its first hour bearing new ones.

**A province is not marked as under a front** by a load: the original does not save it, and the first hour's weather
marks every front's provinces again before anything asks (`weather.md`, section 3). A zone's cooldown and heading are
not saved either, and start again at nought, as in the original.

**Not held, so not written**: the player's `ai` list and `automate_sliders` and `automate_tech_sliders`;
`gameplaysettings`. (The three statistics and `strategic_warfare` are held and written since section 15; `count`, the
draws made on the generator, after `seed`, **whole** - cut to 32 bits, a count past 2,147,483,647 came
back negative and a load moved the generator on by nothing; `performance.md`, section 9.)

**A faction's members in their order**: each faction's `country` keys are written in its order, the leader
first, and a load seats the members in the file's order (`CFactionMembership.Join`), the history's seats dropped - so
the first named leads, leadership being nothing but position (`factions.md`, section 1). After a load the seats are
counted 1, 2, 3 in the file's order across the factions, and a country put at the front later is seated before them
all, one joining after them all. At first the writer named the members in `common/countries.txt`'s order and the loader
seated none, so they stood in that order after a load, and a leader that had been moved was another after it: a member
put at the front as its faction's leader went into exile, a leader that left and came back, a joiner standing earlier in
the countries' list. In a BlackICE game of 2026-12-11 Germany capitulated to the Soviet Union on 22 May 1945 and went
into exile, Japan put at the head of the Axis; every save after names Germany first, so after a load Germany led again,
an exile leading its faction comes home at its day's end (`war.md`, section 14), and Germany surrendered at the second
midnight and was annexed - where the game played on kept it in exile to 1960. **This is the original's own** [exe],
read (`reversing/findings/FINDINGS-faction.md`, section 13): its writer walks a faction's member list in
its order, the leader first; the reset a load begins with empties every faction's list and leaves every country in no
faction; and each `country` key then seats its member at the end, with no history entry and no joining of wars. So a
save of the original's loads here with the leader it had, and one written here loads there with ours. Nothing of it
is a define's or a file's. **A save written before keeps the order it was written in**: its members stand in
the countries' order and are seated so - that game's saves from June 1945 on with Germany at the Axis's head. **That is
not always the leader the build before gave it**: that build left the history's seats standing through a load, so its
members stood by the history's seats, those the history seated none first in the countries' order, and where that differs a faction loaded here from
such a save may be led by another country than it was there - so a recording begun from such a save on the build
before can part from its replay here, from the first hour that asks the leader. Nothing mends old saves, which would be
a rule of ours.

**Checked** on 2026-11-06 with each top-level block's text set beside the save's: in the eleven saves of section 12 and
`olderautosave.hoi3` of July 1941, **every one of these the save's byte for byte**, and each faction's `progress`
in three of them. `write <install> new <start save>` gives all but the fronts the start save's - a new game's are drawn on
our generator - and the seed.

## 15. The fourth increment: exile, goods, battles fought, strategic warfare, alignment and lend-lease

Both ways, each where the original writes it in a country block [exe] (`FINDINGS-savegame.md`, B.4):

| key | what | read into | written |
| --- | --- | --- | --- |
| `government_in_exile` | `yes` while in exile | whether it is (`war.md`, section 14) | after `acting_capital`, only while in exile |
| `strategic_warfare` | `alliance`, `convoy` and `ground_bombing`, each entry `"hour"="value"` at column 0, an empty line after each list | the three lists; each impact their sum, **nothing pruned** - an entry over a week old stays until the day's prune, as the saves hold them | then |
| `pool` | an exile's own stockpile | it | then these ten, **each written whatever it holds** (`CSaveLedgers`) |
| `home`, `usage`, `to`, `back`, `convoyed_out` | the day's ledgers so far: made at home, used - by industry, and the supplies and fuel the network and the units took out of the capital (`supply.md`, section 11; one pool) - supplies and fuel sent out and come back, carried out by convoy | each | |
| `traded_for`, `traded_for_sans_allied`, `traded_away`, `traded_away_sans_allied` | paid and paid for, with and without allied supply | each | |
| `land_battles_fought`, `air_battles_fought`, `naval_battles_fought` | the battles it has fought | each | then, each only above nought |
| `historical_friends` | `{ TAG TAG }`, on one line, a tag given twice held twice | its historical friends (`aistrategy.md`, section 9.2) | straight before `mobilize`, only where it has any; no reference save holds one |
| `alignment` | `position = { x y }`, an empty line after it | where it stands on the triangle | after `mobilize` |
| `lendlease_targets`, `lendlease_distributions`, `lendlease_effectiveness` | whom it gives to, each one's weight and effectiveness | the giving, in order | after `cabinet`, only while it gives (`CSaveLendLease`) |
| `lend_lease_from`, `lend_lease_from_values` | whom it receives from and what each has sent not yet made IC | the receipts, in order | then, only while it has any |
| `lend_lease_from_yesterday`, `lend_lease_from_yesterday_values` | the same as its last day copied them, before making IC of them | yesterday's receipts | then, only while it has any |
| `lend_lease_income`, `lend_lease_income_yesterday` | the whole of what it has been sent and not made IC; the lend-lease IC its last day made | the income and yesterday's | then, each only where not nought (earlier the first was written at nought while it received) |

**A country in the lend-lease lists is its number among the countries plus one** - the null country `---` being
0, as in the spies' lists (section 13): Britain is 3 and the United States 5 in every save.

**Until this increment a loaded government in exile was no exile**: eight in the 16 July 1941 saves, each using its
host's stockpile where its own is the save's.

**`prov_vp`**, the victory points of the provinces the country controls, is written by that sum, after
`cabinet` - 107 of 107 in a BlackICE start save and in one of March 1936 - and **`offmap_vp`** after it as nought, its
figure in every reference save. Lend-lease's `lend_lease_from_yesterday`, `lend_lease_from_yesterday_values` and
`lend_lease_income_yesterday`, not held at first, are held, read and written since (`aid.md`, section 3): the
lend-lease keys of `Germany1936_03_31_19`, `Ireland1941_03_30_05`, `Ireland1941_07_16_07` and `oldautosave` written
back with none missing, none added and none differing.

**Checked** on 2026-11-06 with each key's text set beside the save's, in `Germany1936_01_01_00`, `_03_31_19` (the
lend-lease of March 1936), `_04_20_03` and `_09_02_21`, `Ireland1936_03_11_04`, `1937_07_05_02`, `1937_10_03_21`,
`1938_08_25_03`, `1939_09_06_18`, `1940_05_23_15` and `1941_07_16_18`, `Soviet_Union1941_07_16_21` and
`olderautosave.hoi3`: **every country's the save's byte for byte**.

## 16. The fourth increment: the AI's strategy and theatres

Both ways (`CSaveAiStrategy`), after the templates [exe] (`FINDINGS-savegame.md`, B.4;
`reversing/findings/FINDINGS-aistrategy.md`, A and B; `reversing/findings/FINDINGS-theatres.md`):

- **`ai_hard_strategy` and `ai_event_strategy`**, the strategies scripts give, are not built (`aistrategy.md`, section
  12): written empty - `initialized=no`, then `consolidate=no`, `static=no`, `personality=balanced`, `max_subunits=0`
  and the four shares at nought - as every reference save has them, and one that says anything, a scalar off
  its nought among it, is reported.
- **`ai`**: `initialized`, `consolidate`, `static`, the `personality` (`military`, `capital`, `diplomacy`, `balanced` - a
  strategy never made `balanced`), `max_subunits`, `land_perc`, `air_perc`, `naval_perc`, `armor_bias`, then the nine
  lists in the original's order - `conquer_prov`, `defend_prov`, `threat`, `antagonize`, `befriend`, `protect`, `rival`,
  `vassal`, `military_access` - each entry an `id` (a province's number or a quoted tag) and a `value`, in the list's
  order; **read back as they stand**, an entry the scaling left at nought among them, which the lists' own add would
  drop (`CStrategyList.Append`).
- **Each `area_theatre`**: its `id` (type 45); each `front` - its `provinces`, `local_enemy` where it faces anyone,
  `front` (hot) and `sea=no`, every front here being a land one; its own `provinces` and its `key` provinces, each left
  out where empty; its headquarters as `unit`, an id pair; `country`; `hot`. Read under its own number, its provinces
  stamped with it, its areas and ports worked out again from its provinces as they are not saved.

**What a load does with them** [exe] (FINDINGS-aistrategy.md, A; FINDINGS-liveread.md, section 22): a saved strategy is
kept until the game is **entered**, and entering makes every country's again, at the save's own hour, so its ten days
start there - measured on the running game, where an earlier reading had the first midnight do it. A load
here keeps the save's until the entering pass (`CTick.RunEntryPass`), so a save read and written back at once is unchanged. Every country's theatres start marked, as the original's constructor leaves them, so the first hour refreshes the
loaded ones (`theatres.md`, section 8) - their fronts made again, their headquarters kept. **Until this increment a load
made every strategy and every theatre again at once**, the theatres from nothing under new numbers - Japan gained a
headquarters at P'yongyang the save does not have, four hours on from `Germany1936_01_07_22`; it does not now.

**Kept as the save holds them, and acted on by nothing here** (at first a load passed over them
without a word and the writer left them out): `consolidate` and `static`, which the strategies scripts give would set;
`max_subunits`, `land_perc`, `air_perc`, `naval_perc` and `armor_bias`, which the original works out with the strategy and
which are not built (`FINDINGS-aistrategy.md`, C), so they stand as loaded - a new game's at nought - when a strategy
is made again here; and `military_access`, read in part (section I), which a making here empties with the other lists.
`war_with` and `building_prov` are in no reference save.

**Checked** on 2026-11-06 with each country's three blocks set beside the save's, the keys not held then taken out of the
save's: in the eleven saves of section 12 and `olderautosave.hoi3`, **every country's strategies, lists and theatres
the save's byte for byte**. Since 2026-11-14 with nothing taken out: no key of the three blocks is left out of the
writing in the six saves of section 19.

## 17. The player's automation and the game's difficulty

Both ways (`CSaveTop`), read (`reversing/findings/FINDINGS-frontend.md`, C.3 and D.3; `frontend.md`, section 4):

- **After `player`**: `ai = { ... }`, the seven flags - diplomacy, production, technology, politics, intelligence,
  Armies, deployment - each 0 or 1 but the sixth, which holds the Armies level, 7 Player Control down to 0 Theatres; then
  `automate_trade`, the played country's, `automate_sliders` and `automate_tech_sliders`, the Technology setting [exe].
  A flag other than 0 or 1 is refused on a load, as the original's setter refuses it [exe].
- **After the top level's `flags`**: `gameplaysettings = { setgameplayoptions = { difficulty mode } }`, the difficulty 0
  to 4 and the game mode 0 or 1 [exe]. A block without them leaves Normal and the normal mode.

- **Ours, in a game between machines**: another player's record stands in his country's block, after `human`, as one text -
  `openhoi_automation="0 1 0 0 0 7 0 0 0 0"`, the seven flags as `ai` has them, the sliders' level, the Technology setting
  and Automate Trade (`CSaveAutomation`; `multiplayer.md`, section 16). A scalar, and written in a faithful game too, the
  game sent to every machine being a save; only where that player has handed something over.

**What a load does with them**: the played country's ministers are made by them - an area handed over makes that area's
minister, one not handed over has none - and its modifiers take the difficulty's block. The lobby may change them before
Play (`frontend.md`, section 4).

**Checked** on 2026-11-06 with `write` and `keys=automate,gameplaysettings`: `Germany1936_01_07_22.hoi3`'s the save's.

## Ours

- A key nothing reads yet is reported, by its block and how often it was met, where the original drops an unknown key
  without a word (*Stricter* in `docs/compatibility.md`).
- ~~The AI's strategy is made again on a load, where the original keeps the one a save holds; the save's `ai` blocks are
  not read yet.~~ Kept, as the original keeps it (section 16).
- With no `--country=`, the save's own country is played; the original's lobby chooses.
- A unit's number here is not the save's pair: what the player minted is numbered from the history's counter on, and
  the writer turns it back (sections 5 and 9). Another peer's minting is not told apart and is written as the player's.
- The top level's `id` is the game's own count of what it minted, where the original gathers the highest of what it
  holds (section 9).
- ~~The save's empty `PW_TEMPLATE_` templates are left out, as a new game here has none.~~ Kept: a
  new game has its twelve as the original's (`builders.md`, section 5), and a save's are read as written.
- **What a province held when the supply pass last came to it is not saved, and a loaded game starts with nothing
  there, as the original's does**: the first midnight after a load hands nothing on from one province to the next, so a
  network's far end gets its first delivery a night late. Seen on a recording of the original loading the July
  1941 save (`reversing/findings/FINDINGS-liveread.md`, section 116): the Narvik network's northern provinces get
  nothing the first night and the second night's deliveries are the ones OpenHOI3 had made a night early, and with
  nothing there every one of its provinces is the original's on both nights. At first what a province holds
  stood in for it. That was the better guess against two saves of one game played on without a load - organisation
  four hours on from `Germany1936_01_07_22` to `_01_08_02` gives 3,490 brigades with it against 3,442 without (section
  6) - because there the original had the real figures; a load here is the original's load.
- **A side's `retreat` list is not held.** The original has one and saves it, but nothing in it puts a unit there but
  the loader (`reversing/findings/FINDINGS-savedbattle.md`, A.11): a unit falling back, by hand or beaten, leaves its
  side at once and marches with its own `retreat`, as here, so the list is empty in every game and no save holds one.
  One a save did hold would be reported. A `tactic` of no number known is
  reported and leaves the side with none, so it picks one at its next hour, where the original holds an empty tactic
  that counts as one until the next change of tactics. Neither is in any save.
- The original keeps a battle on its province as well as its units; here a province's battles are found on the list.
- **The `save games` folder is made where it is missing** as a save is written; the original's write would fail
  (*inferred*, `FINDINGS-ingamemenu.md`, C.2).
- **Saves of one second are listed by name** in the save dialog, where the original's sort leaves them in no fixed order.

## Not established

- Whether a loaded game starts paused in the original.
- Lua on the original's load path.
- **Which hour first sees the officers the day adds.** Here the day's officers come after the hour's ratio, so a brigade
  sees them an hour later than in Britain's saves; making the ratio again after the day's leadership puts Britain right
  and two dozen countries wrong, so it is neither, and needs reading (section 5).
- ~~The country a unit's `country_intel` triple names: its first number is a country's, by a numbering not matched to the
  save's order of countries, so the grants are reported and not read.~~ It is the country's place plus one, as
  lend-lease numbers its countries - the original's id of the country, stored so and written and read unchanged (read,
  section 20); read and written.
- ~~The exception the original makes where a carrying fleet is in its passenger's own subtree, the fleet written in the
  passenger's place: in none of the reference saves, and not handled.~~ Handled, both ways (section 9,
  *A fleet below its own passenger*); still in no reference save.
- A naval order's `capital`, `sub_unit` and `other`, the halt figure `stop` and an air order's figure for each air type:
  nothing here holds them, so they are reported.
- **The first midnight after a load drops two supply convoys the original keeps** - Britain's to Dar es Salaam and
  Japan's 103: nothing is asked of the far depot, where the original asks 1.49. The same network agrees province for
  province on a new game (`OpenHOI3.SaveCheck supplypass ... network=10130`), so it is what the pass has on its first
  day after a load; not followed further.
- An alliance's and a
  puppet's `end_date` are kept for the writer (section 10); whether the original ends an alliance or a puppet on its date
  in play was not read.
- A side emptied in play is decided once, by a flag the save does not keep, so the original decides it again at the
  fourth hour after a load; whether its message and its last-battle figures come again was not traced
  (`FINDINGS-savedbattle.md`, A.8); a side with no units loads here as it is written, and was not followed further.
- **Expeditionary forces** - a unit one country has lent another, saved in the receiver's tree with
  `expeditionary_owner` (the lender) and `expeditionary_date` - were not built when this was written; they are since, and
  the two keys are read (`expeditions.md`; the sweep of section 19 found neither reported). ~~How the original counts a
  lent unit's officers needs reading~~ - **read**: the lender counts it where the two share a faction, nobody
  where they do not, and the host never (`organisation.md`, section 1; `reversing/findings/FINDINGS-liveread.md`, section
  107). In the Ireland game's saves Japan has lent divisions to Manchukuo and Mengjiang, the United States one to the
  Philippines, Britain two to France and Germany some to Slovakia; the host counting them within a faction, as built until
  then, held Japan at 1.237 where the save's is 1.024, and one hour on from each save the brigades' organisation agreed
  4,877 of 5,607 (6 September 1939), 4,142 of 6,024 (23 May 1940) and 2,027 of 2,932 (16 July 1941); with the lender
  counting them, 5,533, 5,986 and 2,757.
- ~~**Italy's ceiling of organisation in July 1941 is the officer ratio's times 1.05.**~~ It is the triggered modifier
  `veteran_army`, 250 land battles and more being +5% land organisation, the save giving Italy 251 (read in the running game,
  `reversing/findings/FINDINGS-liveread.md`, section 5). Ours gives Italy that modifier on a load.
- ~~**The order the original writes a faction's members in, and whether its load keeps it.**~~ Read
  (`reversing/findings/FINDINGS-faction.md`, section 13) [exe]: the faction's own order, the leader first, and a load
  seats the members in the file's order into lists its reset has emptied - what section 14 does here now.
  The reading is of the writer, the reset and the loader, with the original's saves of 2026-10-06 as its control (one
  of them names Japan before Germany in the Axis); a load was not watched in the running game, and whether anything
  after the parse seats a member again was not searched beyond the one routine that adds a member. Before the reading the
  members were written here in the countries' order and seated in none, the order of joining lost on every load.
- What the sunk ships answer: `total_of_ours_sunk` and `total_sunk_by_us` are counts over `sunk_ships`, but their
  bodies were not read, so they stay unanswered.
- A ship's, a brigade's and a wing's `home` is reported throughout the unit tree and among the sunk ships; its
  `builder`, and a line's, are read (`units.md`, section 5).
- **How the original numbers the brigades of a line ordered in play**: three numbers apart in the saves (4944, 4947,
  4950), where a line here gives them one each after the two passed over. Not read; the numbers are this game's
  (*Ours*), and only their order matters to the rules.
- **The order of `fired_events`**: the original walks its table of events that fire once bucket by bucket; written
  here by number, which the two saves holding any agree with (section 14).
- **Why Italy's seats in `Ireland1936_03_11_04` are not what its popularity allots** (section 12): an event's change
  of popularity, which no allotment follows, is the likely reason; not traced.
- **Whether anything reads an order's `stop`**: three searches found nothing but the writer; an unrecorded function
  reaching it another way is not ruled out (`FINDINGS-savegame.md`, C.11).

## 18. The strategic warfare manager's records

The last block of the file, `strategic_warfare`, is read and written whole (`CSaveWarfare`; `strategicwarfare.md`, section 6): byte for byte on `Germany1936_03_31_19`, whose 8 enemies carry whole rings. A game saved before its first day writes the played country as its `player`, as the original, which sets it as a game is entered.

## 19. The sweep: what two countries hold, the offers waiting, the casus belli and the rest

Found by setting six saves of 1936 to 1941 beside both the loader's own report and a save read and written straight back
(`OpenHOI3.SaveCheck load` and `write ... keys=`), every key left over then looked up in the original's loaders
(`reversing/findings/FINDINGS-savegame.md`, B.4): **the original reads every key the saves hold**, and throws away only a
technology's third figure, the leadership put into it, which its loader sets to nought (`docs/enhanced.md` lists it).
Each of these was dropped here, most with no report, and is read and written both ways since:

- **A pair block** (`CSaveStatus`), in the original's order: `value`, `threat`, `military_access`, then
  `last_send_diplomat` - **the last hour of the diplomat's way, the offer's hour and 168**, which is what the original
  stores - `next_wargoal_date` and `last_war`, each only where it is a date; `occupation_policy`; `debtaction_action`,
  debts allowed; `debt` and `dailyrepay`, each only where it is not nought. A key the loader names nothing for is reported
  under `pair`. Every pair at war is stamped `last_war` at the hour of the load as a game is entered (`war.md`, section 4), so a
  save written at once has that hour for them; the pairs at peace keep theirs, and with it the truce after a peace.
- **The offers on a country's list** (`CSaveOffers`) - a proposal on its recipient's, an answer on its actor's - each a key
  of the country block after the pair blocks and before `ministers`, named for its kind as the original's action classes
  are (`FINDINGS-diploaction.md`, section 3): `allianceaction`, `nap`, `guaranteeaction`, `milaccess`, `offermilaccess`,
  `embargo_action`, `influence`, `influence_leaders`, `trade_action`, `debtaction_action`, `share_technology`,
  `request_lendlease`, `offer_lendlease`, `licence_technology`, `send_expedition`, `declarewar`, `callaction`,
  `add_war_goal`, `peace_action`, `faction_action`. Each holds `type` (0 proposed, 1 declined, 2 accepted), `actor`,
  `recipient`, `date`, `value` and `last_command_date`, the hour it was put on the list that the 96 hours count from;
  then what its kind carries - a trade's route as `trade`, its `start_date` that of the route a cancellation copies and
  the null date for a new one; a call's `versus`; a declaration's `war_goal`; a licence's `definition`, `serial`,
  `parallel` and `money`; an expedition's `action` (0 a lender taking it back, else 1) and `unit`; a shared theory's
  `technology`. Only `trade_action` and `influence` are in any of the 45 saves, the AI answering its list each hour; the
  other kinds' keys are their loaders', and where each writes them is inferred. **`add_war_goal` is written and not read
  back**, as the original's country loader does not name it (`docs/enhanced.md`).
- **A casus belli** in `diplomacy`: `type` - the null type as `nocasusbelli`, the original's first type's key - `first`,
  `second`, `end_date` where it has one and `start_date`, among the pacts in the order it was given, as the original keeps
  it on the one list of relations. One given in play is dated the hour (`CCasusBellis.Give`). One run out by the save's
  hour is left out, the original filing it on no record. Two in `Ireland1941_07_16_07`.
- **A province's underground** - `underground_owner` after the controller, and `underground_action` where it is not 2,
  build up strength, whether or not an underground stands - and **`last_convoy_attack`** after the weather, where it is a
  date.
- **The AI strategy's scalars and its `military_access`** (section 16).
- **The null technology's level**, `notech`, first in the technology block (`research.md`, section 9). Any other name the
  install has no technology for is reported, where it was passed over.

A country's `human` is read since: it says that the headquarters the save has on the AI are its player's doing
(`multiplayer.md`, section 6).

**Still read by nothing here, each reported**: a country's `prov_vp`, `offmap_vp` (worked out again as a game is
entered - the writer makes the first two again, section 15), `last_mission_cancel` (the null date in every save, written
so). The original reads all of them. A province's `capital` and `history`,
`nocategory` and a brigade's, ship's and wing's `home` were on this list at first (sections 4, 5 and 12), and
the three `lend_lease_*_yesterday` too (section 15).
`out_of_supply_days` and the top level's three graph statistics were on this list until later on the day of the sweep
(`supply.md`, section 18; `statistics.md`, section 5), and a unit's `country_intel` until the next section.

**Checked** on 2026-11-14 on `Germany1936_01_01_00`, `Germany1936_09_02_21`, `Ireland1938_08_03_14`,
`Ireland1940_05_23_15`, `Ireland1941_07_16_07` and `autosave_prewar`: nothing the save holds of the above is left out of
the writing, and the only figure written otherwise is `last_war` for the pairs at war, by the stamp above.

## 20. What a load gives back: the reload check, path by path

`OpenHOI3.SaveCheck reload <install> <date> 24` (`docs/savecheck.md`; the rule it checks is `CLAUDE.md`, *Always*) runs a new game to the date, saves it, loads the
save as a second game and sets the two beside each other field by field. Every path it told at 5 January
and 1 March 1936, as loaded and as entered, was put in one of four classes: under an entry of `docs/enhanced.md`'s *A
whole game's replay*; noise in the check itself; the loader's own gap, where the original's save keeps a thing or its
load makes it again and ours did not; or lost in the original too and not yet listed - each of the last added there.
**The loader's gaps, mended**:

- **`country_intel`** (section 5): the grants on a unit, three numbers each. The first is **the country's place plus
  one**, as lend-lease numbers its countries - **read**: the original stores the granted country's id, its countries
  being numbered from a null country before the first of the save's blocks, and its writer and loader copy the three
  numbers unchanged (`reversing/findings/FINDINGS-savegame.md`, C.2). It had been *measured* first: read so,
  `Germany1936_01_07_22`'s 22 grants name no country granted its own units and no country that does not yet exist. Its
  loader also appends a second key's grants to the first's, as this does since; with a count not a multiple of three the
  original reads past what it parsed, where this reports it and passes over the rest. Without the grants a loaded game's
  knowledge of 102 provinces differed after entering, the grants being what puts a country's knowledge of a unit's
  province up.
- **Every province's season and night** are made for the saved hour as a loaded game is entered, as the original's
  entering does (`weather.md`, section 4); the season had waited to be asked for.
- **Every battle's modifiers** are made again as any game is entered, of every kind - land, sea, air and the
  bombings - the attacker's side and then the defender's, as the original's entering does and as each kind's own hour
  does (`reversing/findings/FINDINGS-savegame.md`, A.5.1; `CCombats.ApplyModifiers`): the AI's odds read them before the
  battle's next hour. At first only a land battle's were; the rest waited for their hour. **Only two draw on
  the generator, and only while a battle has not fought a round past its first**: a battle at sea, one draw for each of
  the attacker's fleets with a submarine - one for each attacking submarine under an enhanced game's choice
  `sub_surprise_per_ship`, a win as the game is entered kept through the round's own roll
  (`navalcombat.md`, section 3) - and a bombing of ships, one draw for the bombers - their chance of a surprise.
  A saved battle has fought a round past its first unless it was saved before its first round, so only such a battle
  draws as a game is entered, and it draws again in that first round. In a new game the original's entering comes
  before the two days and finds no battle; here the pass after them finds the first hour's, past their first round, and
  draws nothing. **Checked** with `OpenHOI3.SaveCheck load` and the hour run, the holders noting any modifier as entered
  set beside those before the change: `Ireland1936_02_02_04` - land 2 of 2 and 2, air 5 of 5 where 0, a bombing of land
  4 of 4 where 0; `Ireland1937_07_05_02` sea 4 of 4 where 0; `Ireland1937_11_02_21` land 7 of 7 and 7, sea 6 of 6 where
  0; `Ireland1938_08_03_14` land 13 of 13 and 13, a bombing of land 16 of 16 where 0. No reference save holds
  a battle saved before its first round, so none draws. **A surprise is lost on a load**, in the original too: it is
  carried from round to round on the side, which the save does not keep (`docs/enhanced.md`).
- **`load_oob`** did nothing in a loaded game: the reader of order-of-battle files was given to a new game alone.
- **An acting capital of nought** - a country that has none - follows its capital again, as one does in a running game,
  where the load had fixed it at nought.
- **The strategic warfare manager's `player="---"`**, which the writer gives a game nobody plays, was read as a country
  of that tag.
- **A building or convoy line counted progress towards the experience it never gathers**: the two figures are a unit
  line's alone, as the original keeps them on its military line and writes them for no other (`FINDINGS-savegame.md`,
  C.8). Nothing read them; a load gave them back as nought.

**Noise in the check, left out by it since** (`CReloadCheck.Skipped`, `docs/enhanced.md`): the numbers a unit's file or
save names its leader by, and a unit line's `is_reserve`, read only as a game is made or loaded; whether a game was
loaded; caches made again on demand; the count of changes of hands since a game began and the stamps that watch it; and
a battle hour's figures, which stay on a unit after its battle. An array grown only as far as its last entry above
nought counts its missing tail as nought. **A faction member's seat** and the two counters seats are drawn from:
figures that only order a faction's members, which a load counts again from one in the save's order - the
check sets each faction's members in their order beside the other game's instead (`faction[...].members`), the leader
first, which is what was lost on every load at first (section 14).

**Still differing and ours**, not the save's: a loaded game's `cabinet` list, kept behind the seats as the original
appends it (section 12). The order of a country's ministers among the sources of its modifier, which the tooltips list,
was on this line - the history had put them in its file's order and a load in the posts' order - until the rebuild
walked the posts in `government_positions.txt`'s order, as the original walks its cabinet's fixed slots
(`modifiers.md`, section 4).

**Sorted again**, the game saved on 1 March 1936, after that day's first frame's AI pass and a new
game's ministers drawn as a load's (`ministers.md`, section 1): **218 paths as loaded and 380 as
entered**, each read against the classes above. Of the 218, the AI's own - agents, the unit pass, the strategy and its
theatres, the ministers, the generator - and the listed state the save leaves out make nearly all; the 162 more on
entering are all the AI's agents, positions, plans and the orders its two passes give. **Three were under no entry
and are listed since** (`docs/enhanced.md`): a theatre's priority, nought until its upkeep runs; the order of a
country's triggered modifiers; and a carrier's air group that a merge or a moved ship had left under another fleet,
which a load puts under its ship's. **The loader's gap, mended**: the countries the save's wars mobilised as they
were read stayed in the set a new game's set-up alone reads. **Noise, left out by the check since**: a modifier's
kinds are set beside each other by key, the order they were added in being read by nothing - which took a country's
technology modifier, 194 figures a country, off the list - and the two counts of how often the supply network and the
units' positions were made. Left on the list and no loss: `FactionProgress` holds an entry for no faction until the
first hour makes it again, and five provinces' distances to their depot differ by three, the network following the
order a country took its provinces in (*inferred*; the entry on that order).

**The counts**, `groups=5000`: at 1 March, **215 paths as loaded to 154, 410 as entered to 297**; at 5 January, **243 to
197 and 524 to 460** (at 1 March as loaded, 314 before the sweep of section 19 and 228 after it; the same day's later
work brought it to the 215 this began from). The two games still part in
the first hour after the load, in the generator, the relations and the units, as `docs/enhanced.md` says they must.

## 21. An enhanced save's keys in a country: its own conversions and its candidate events

**Ours** (`CSaveConversions`; `ic.md`, section 4.1). An enhanced game writes, in a country's block after its
variables, a key for each conversion the country has ever set:

    openhoi_energy_conversion = { 1 5000 20000 0 }
    openhoi_crude_oil_conversion = { 0 0 0 0 }

Four whole numbers: whether it is the country's own, 1 or 0; then a day's amount, what is kept and the level to stop
at, in thousandths. A setting never touched writes no key, and a faithful game writes neither, so its save stays the
original's key for key. Read back, a key with fewer than four numbers is as one never set.
The prefix is the rule for everything of this engine's in a file the original also reads (`docs/blackice.md`).

**Its candidate events** (`CSaveEventCandidates`; `events.md`, section 1), after them, for a country that has any and
while the game has the fix `saved_event_candidates`:

    openhoi_event_candidates = { 2001 2002 4505 }

The events' numbers in the list's order, which is the order the day's pass asks them in. Read back wherever a save
has the key: a number is the first country event of that number in the order the files were read, as a fired
event's is found; one that is no event's is reported and left out, and a save without the key leaves a loaded
game's lists empty until its month, as the original's are. **Two events of one number are one to a save**, here as
in `fired_events`. On BlackICE's 1936 start, 914 candidates in 80 countries, every country's list the same after a
load (`OpenHOI3.SaveCheck enhancedstart`, 2026-11-26).

**Its manpower record** (`CSaveManpowerRecord`; `topbar.md`, section 14), after that, for a country that has one:

    openhoi_manpower_record = { 12000 300 45 222 0 0 1 4100 2 0 800 0 120 }

The need for reinforcement by land, air and sea in thousandths; then, a thousand times finer, what rotation,
attrition and trickleback have gathered today; whether a day has been closed, 1 or 0, and that day's rotation; how
many days are kept, thirty at most; and so many days of attrition and so many of trickleback, the oldest first. A
list cut short is no record. Display only: nothing in the game reads it, and it is not in the state's hash.

**And at the save's top, the damage of the units in the land battles being fought** (`CSaveBattleDamage`;
`combatview.md`, section 12), where there is any:

    openhoi_battle_damage = { 5012 17544 1500000 250 12300000 9000 100000 0 0 600 ... }

Ten whole numbers a unit: its number; the game's hour its last-hour figures are of; then the battle's four and the
hour's four, each strength dealt, strength taken, organisation dealt, organisation taken - what is dealt a
thousand times finer than thousandths, the organisation taken summed over the unit's brigades. Read once the
units and the battles are, each unit given its figures for the land battle it is in; a unit that is gone or in no
land battle is passed over. **The `combat` block stays the original's but for a side's size, below.** Only units in a battle have figures, so
the list is as long as the battles are large: some twenty kilobytes for a 1941 save's twenty battles. Display only,
and not in the state's hash.

**And at the save's top, the air reserves still on their way to another airfield** under the choice `air_reserve_rebase`
(`CSaveReserveRebase`; `fleetsandair.md`, section 5.1), where there are any:

    openhoi_reserve_rebase = { 5012 6230 }

The units' numbers, each an air reserve whose arrival still halves its wings' organisation. Read once the units and
their orders are; a number that is no unit on an air reserve is passed over. Play hangs on it - a save that lost it
would land those wings with all their organisation - so it is written whenever there is one.

**And at the save's top, the AI's front sectors** under the choice `front_sectors` (`CSaveSectors`; `sectors.md`, section 7):

    openhoi_sectors = { sector = { 5012 706230 1439 1440 } given = { 6230 706228 } }

For each command its number, the day its sector was last cut and its positions; and each division given to another theatre, with the
day. Later moves hang on both. A number that is no unit is passed over.

**And a battle fought on in peace** (`war.md`, section 5) has `openhoi_goes_on=yes` after its terrain, so that a load neither
ends it nor rolls for it again; no other battle has the key (`CSaveCombats.GoesOnKey`).

**And a ship of `sunk_ships` lost afloat with its whole fleet** has `openhoi_lost_with_fleet=yes` after its `sunk_by`
(`statistics.md`, section 4; `CSaveUnitWriter.LostWithFleetKey`).

**And a battle's side's `size` by the types it has** (`CSaveCombats.SizeByTypeKey`), in the place of the original's
list:

    openhoi_size=
    {
        Alpini_brigade=300.000
        infantry_brigade=29985.000
    }

The original writes a figure for every unit type of the database, nearly all nought (section 7): 58 in Their
Finest Hour and some 1,650 under BlackICE, where a side's list is about ten kilobytes. `size` is read by nothing
but the battle's end message and the record of finished battles, which add it up - asked and answered so,
"Yes, build that for the enhanced save". So an enhanced save names **the types the side has any
of**, in the database's order, each figure as it was: nothing is added up, and the message's count is the same to
the man. A side with none writes the block empty. Read back it stands as the whole list does - what the joins
counted of a type it does not name is nought - and a name that is no unit type's is reported and left out. A
save with the original's `size` is read as before. **The first of the original's keys an enhanced save does not
write**; a faithful game's save has the whole list, as the original reads it by position. **Measured** on BlackICE saved on 10 February 1936 with four land battles being fought (`OpenHOI3.SaveCheck reload`): the eight sides' blocks come to 1,388 bytes where the original's lists would be about 79,000, and no figure of a side differs after the load.

## 22. An enhanced save's record of finished battles

**Ours** (`CSaveCombatReports`; `combatreports.md`). An enhanced game writes, at the top after `openhoi_engine`, one
block with a `y` for each year a battle ended in, the years in order:

    openhoi_combat_reports={
        y={ 1936 1684 <letters> }
        y={ 1937 212 <letters> }
    }

The year - the battle's hour over the 8,760 of a year - how many reports the block holds, and the block as a bare
word, base64 with `-` and `_` and no `=`, as the statistics' blocks are (`statisticsrecord.md`, section 5). **A
block** (`CCombatReportBlock`) is the format's number, 1; how many reports; the countries the year names, each
once; then the reports column by column in the order they ended - the hours as their differences, the kind, the
province, the attacker's losses and men, the defender's, the winner, and each side's country by its place among
those named, nought for none - every number seven bits to a byte with its sign folded into its lowest bit; and the
whole deflated at the smallest size. **Every figure is exact.** Every year is packed at each save, which a hundred
thousand battles make a matter of milliseconds.

**At first a battle was a key of its own**, and a save written so is still read:

    openhoi_combat_report={ 17002212 0 1861 GER POL 21900 26700 40500 9000 1 }

Ten words: the hour it ended; its kind's number - 0 land, 1 naval, 2 air, 3 ground bombing, 4 land bombing, 5 naval
bombing; its province; the attacker's and the defender's tag, `---` for a side with none; the attacker's losses in
thousandths and its men; the defender's the same; and who won - 0 nobody, 1 the attacker, 2 the defender. A
faithful game writes none. A load takes the save's record whole, and none where the save has none; a key with
fewer than ten words, a number that is none or a kind there is none of is reported and left out, and so is a year
whose letters are no block.

## 23. A save's place in its recording

**Ours** (`CSaveTop.ReplayKey`; `docs/replay.md`, section 10). An enhanced game that is recorded writes, at the top after
`openhoi_engine`:

    openhoi_replay="3e67d13d39bb4145bdb6e510303a6e0f:2"

the recording's name, a colon, and the number of this save's mark in it - or, in a save written from a game being
played back, the last mark passed and after another colon how many of the recording's entries had been played
(`replay.md`, section 13). A game not recorded writes none. Read into
`CGameState.ReplayLink`, which nothing in play reads: it is what the lobby shows the rule by, and what a recording
begun from the save names as its parent. A text that is no such place is reported and left out.

## 24. An enhanced save's key in a country: the decisions out of its alert

Built (`CSaveQuietDecisions`). In a country's block, after the keys of section 21:

    openhoi_quiet_decisions={ road_network trade_zinc }

the names of the decisions the country has taken out of its "decisions available" alert (`events.md`, section
12), in the names' order. A country with none writes no key, and a faithful game never writes it. On a load the
save's list replaces whatever the country held; a name the game has no decision for - a mod's newer version
having dropped it - is left out and said in the log. Nothing of the simulation hangs on it, so a game saved and
loaded plays on as it would have; what the key keeps is the player's own arrangement of an alert.

## 25. The allied objectives

Built (`CSaveAlliedObjectives`; `provinceview.md`, section 6). At the top, after `inflation_statistics`
and before `selectionGroups` and `strategic_warfare`, the original's place
(`reversing/findings/FINDINGS-savegame.md`, section B):

    allied_objectives=
    {
    2 3 1 1 3 2 }

three whole numbers to an asking - the province, who asked and the asked country, a country by its number among
the countries plus one - out of the asked countries' records alone: country by country in the countries' order,
record by record, asker by asker. No asking, no key. Read back by asking each in turn, as the original's load
does, so each asker's own list is made again in the save's order and not the order it asked in, and a record
emptied by the original's slip in taking back is gone - which `docs/enhanced.md`, *A whole game's replay*, lists.
A triple naming no country or province known is left out and reported. Checked 2026-11-29 by tests and by `write`
on `Germany1936_01_07_22`, whose top level came back 29 of 29 blocks the same; none of the reference saves holds
an asking.

## 26. An enhanced save's playthrough record

**Ours** (`CSavePlaythrough`; `playthrough.md`, section 5). An enhanced game writes, at the top after
`openhoi_statistics`, one block: the next battle's number, then for each table with rows a block of its name with a `y`
for each year - the year, how many rows and the rows packed as a bare word of letters, as section 22's - then the
battles being fought, the month's losses not yet written, and the leaders and countries' facts as the last day's turn
saw them where they have changed since:

    openhoi_playthrough=
    {
        next_battle=50
        unit_created={ y={ 1936 600 <letters> } }
        ...
        open_battles={ 49 0 2613 }
        open_month_losses={ 1201 "GER" 4 350 }
        open_leaders={ 1001 2 3 1 1 }
        open_facts={ "GER" " faction" "t" "" }
    }

Read back as the save is read; the record starts telling again only once the whole save is loaded, the open battles
matched then to the game's own by kind and province. A faithful game writes none. A table not known or a year not read
is reported and left out. Checked by tests and by `OpenHOI3.SaveCheck playthrough`, which writes a loaded save's record
again and sets it beside the block it was read from - the same, word for word, on 2026-12-01 (`savecheck.md`).

The block is written only where the game's rule to collect statistics is on (`openhoi_statistics`'
`collect=yes`, `statisticsrecord.md`, section 5; `playthrough.md`, section 1), and **a save that holds it is read with that rule on**, whatever its
`collect` says - an older save may hold `collect=no` beside its record. `began_at_load=yes` in it marks a record
begun at a load of a save that had none.

The block keeps each open battle's countries by side as the record holds them,
`open_battle_countries={ 49 1 "GER" 49 1 "ITA" 49 2 "ENG" }` - battle, side (1 the attackers, 2 the defenders),
country. The original's save keeps no side's countries, and a load makes them again from the units still on each side
(`CSaveCombats`), so a country whose units had all left a battle before the save
would be missing from the battle's `battle_country` rows at its end. Read back, the list is set again and only a
country that joins the side after the load is added to it; a save without the key reads the countries as the load
makes them (`playthrough.md`, sections 3 and 5).

The block keeps each ship of each battle at sea being fought (`CSaveShipDamage`; `playthrough.md`,
`battle_ship`): `ships_kept=yes`, then `open_battle_ships={ 49 301 12 "ENG" 2 100000 30000 76600 18000 23400 12000 }`
where there are any - battle, ship, its fleet, owner, side, its strength and organisation as first settled, now, and
what the battle took, eleven words a ship - and `partial_ships={ 48 }`, the battles at sea that keep none. A save
without `ships_kept` - every older one - had its open battles at sea begun before the ships were kept: they write
no ship at their end, and a save made after lists them in `partial_ships`, so that a second load keeps them so. An
older engine reading such a save reports the `battle_ship` table and the three keys as it reports any it does not know
(`CSaveReport.Unread`) and loads the rest of the record.

## 27. An enhanced save's notes of the player's

**Ours** (`CSaveNotes`; `wiki.md`, section 8). An enhanced game whose player has written notes in the Wiki writes, at
the top after `openhoi_playthrough`, one block, a line a note:

    openhoi_notes=
    {
    n={ 708098 1 0 td2lraTovL2JhdHRsZS8yMjA2 tRmlyc3QgQmF0dGxlIG9mIFBpbmVyb2xv tVGhl... }
    }

the game's day it was last written (`CDate.DayNumber`), its place in the order written, `1` for an article of the
player's and `0` for the talk of a page, then the page it is kept under (`wiki://battle/2206`, `wiki://note/Alpine
plan`), its title and its text, each a `t` and its UTF-8 as a bare word of letters (`CSaveStatistics.Letters`), so that
whatever was typed - quotes, braces, line breaks, any alphabet - goes through the save's Latin-1 as it was. A game with
no notes and a faithful game write none. A line that is no note is reported (`CSaveReport.Unread`) and left out. Not
game state: the game sent between machines is written without it (`multiplayer.md`; `wiki.md`, section 8). Read and
written again, the block is the same, word for word (`SaveNotesTests`).

**Revisions** (`wiki.md`, section 8.1): after each note's line, a line for each of its earlier
revisions kept, the oldest first, `r={ 3 708090 td2lraTovL25vdGUvUGxhbg tPT0gT25l... }` - its number, the game's day it
was saved, the page it is of and its text, each a `t` and its letters. The note's own text is its latest revision, whose
number is the last of these and one, 1 where there are none; a note of a save written before revisions is its own
first revision, saved on the day it was last written. A build without revisions reports the `r` lines unread and loads
the notes; a line that is no revision is reported and left out.

**A note kept under a page made no more is moved as it is read** (`CSaveNotes.Read`,
`CPlayerNotes.Move`; `wiki.md`, section 3, *A kind made no more*): a Talk note kept under `wiki://siege/N`, a page
since removed, goes to `wiki://pocket/N` with its day, place and revisions. Where the pocket already had notes, the
siege's text follows the pocket's after a blank line as a new revision, and the siege's own earlier revisions go. An
article of the player's is never moved. The moved note keeps its stored title ("Siege of X") until it is written
again; the save written next holds it under the pocket (`SaveNotesTests`, the move and the merge).

## 28. A Chinese game's save

**Nothing of a save knows of Chinese**. A game whose text is Chinese holds its texts as their bytes, as
any game does (`localisation.md`, section 4), so a unit named from a translated pattern - `DIVISION_NAME` as
`第$NUM$$TYPE$师` - is written into a save as those bytes and read back as them: the original's format, byte for byte
what the original holding the same game would write, with no mark and no conversion. Only the drawing reads two
bytes as a character (`interface.md`, section 6, *Text of another character set*). The same goes for the game sent
between machines, a recording's start and the playthrough record, which were never touched.

This section twice said otherwise, while a table's texts were made characters as they were read: such a
save was first written whole as UTF-8 behind a mark, then its names were put back into GBK's bytes as it was
written and read out of them as it was loaded. Neither is built (`docs/compatibility.md`, entry 48, struck).

*Checked* (2026-12-05, on the Chinese translation of BlackICE 12, 71,000 texts):

- Over BlackICE 12.0.3, `replayload <install> 1936.1.6 1936.1.12 1936.1.18 "mod=BlackICE 12.0.3|BlackICE CN"`:
  **17 of 17 days the same across 2 loads**, 2 of 2 saves written at a crossing the start the next recording keeps,
  12 of 12 and 6 of 6 from the later recordings' starts. Over the base game, `replayload <install> 1936.1.10
  1936.1.20 1936.2.1 "mod=BlackICE CN"`: 31 of 31, 2 of 2, 22 of 22 and 12 of 12.
- `reload <install> 1936.2.1 3 "mod=BlackICE CN" between`, a division renamed before the save among its orders, and
  the same without the mod: **the same 260 paths as loaded and 451 as entered in both**, row for row but the count of
  one list of names that both have - nothing differs after a load in a Chinese game that does not in the base game.
- A save's bytes: it begins `date="19`, as every save; 1,465 of BlackICE 12's 69,855 quoted texts are Chinese names
  in GBK's bytes - `第 1 党卫军旅` is `B5 DA 20 31 20 B5 B3 CE C0 BE FC C2 C3` - and its Western names the bytes they
  were (`8. Zerstörergeschwader` with `F6`).
- Three days of BlackICE 12.0.3 with the translation set beside three without it: each midnight's hash the same in
  every part but the units', whose names are the only difference.
- In the client: a save of the tool's loaded as Germany, a corps selected by its name's bytes, its panel showing
  `第 1 军` under `第 4 集团军`, and an X typed at the name's end standing after it with the caret.

## 29. ~~An enhanced save's Wiki tabs~~ - taken out

**Ours**, written and read for a day and taken out on the maintainer's word: an enhanced save kept
the Wiki window's open tabs in a block of its own, `openhoi_wiki_tabs`. The tabs are now kept nowhere - they last while
the game is open, as before (`wiki.md`, section 5, *Tabs*). No save with the block was released; one that holds it
loads, the block reported unread at the top (`CSaveReport.Unread`) and the rest read as ever.

## 30. Compressed saves

**Ours**, built (`docs/compatibility.md`, entry 49): a save may be written as a **zip archive holding one
entry, the save's text** byte for byte, deflated. The extension stays `.hoi3`. Whether it is, is the player's
`compress_saves` in `openhoi_settings.txt` (`gameoptions.md`, sections 3 and 5), in any game. **With no key the game
says** (`CEnhancedSettings.Compresses`; the user's word, where it was built on in any game): **an enhanced
game's saves are compressed** - they have a folder of their own and keys the original does not know - **and a faithful
game's are the text**, written as they are into the original's own folder of saves, where a file has to be one the
original opens.

- **Written** (`CSaveArchive.Write`, by `CSaveFiles.Write` and `CAutosave.Write`): the save dialog's save, the
  autosave and the enhanced game's extra autosaves, `--save=` and the save made as a host is lost - each reading the
  setting from the file as it writes (`CEnhancedSettingsFile.CompressSaves`), so an Apply counts from the next save. The
  entry is named as the file is, so an archive opened by hand gives back a save of that name. The text is encoded and
  deflated as it goes, with no second copy of it in bytes. **What is not a save stays text**: the game sent between
  machines (`NetGameBytes`), a recording's start (`CReplayStore.WriteStart` - a compressed save loaded and recorded on
  from is kept as its text), the detailed log the console writes, and every file the savegame tool writes.
- **Read** (`CSaveArchive`): a file whose first four bytes are a zip's local header, `PK 03 04`, is read through its
  one entry; **any other file is read as text, as ever**, so the original's saves and this engine's plain ones load as
  they did. An archive of none or of several entries is no save: it is refused with `InvalidDataException`, as a file
  that is no zip at all past its signature is. Every reader goes through it - the load (`CSaveLoader.Load`, which the
  lobby, `--load=`, the in-game load, a game the host sends and a recording's crossing all use), the lobby's list and a
  row's date and shield (`CSaveHeader.Read`), a save's place in its recording (`CReplayClearing.PlaceOf`,
  `CReplayArchive.Export`, `--replay=` with a save), the start a recording keeps of the save it went on from, and every
  command of the savegame tool that reads a save. A host's lobby sends a chosen save's file as it is, compressed or not,
  and the machines that take it load it as any save. A replay's archive takes a compressed save in without deflating it
  again.
- **The level is `CompressionLevel.Optimal`**, *measured* with the tool's `compress` on 2026-12-09 (`savecheck.md`,
  `compress`; one core, the tool's debug build, the files in the page cache). **The runtime decides it**: the client
  runs on .NET 9, whose zlib-ng makes `Fastest` a much weaker level than .NET 8's zlib does - the tool runs on .NET 8
  unless `DOTNET_ROLL_FORWARD=LatestMajor` puts it on 9, as the first rows were measured. The client's own save of the
  1942 game, `Fastest` then, was 44% of its text, as the .NET 9 row says.

  | save, runtime | text | Fastest | Optimal | SmallestSize |
  | --- | --- | --- | --- | --- |
  | BlackICE's 1960, .NET 9 | 343,710,666 bytes, writer 17.6 s, file 0.17 s | 228,012,709 (66.3%), 1.4 s | 168,053,560 (48.9%), 3.0 s | 171,909,111 (50.0%), 5.0 s |
  | the base game's 1942, .NET 9 | 22,314,236 bytes, writer 1.8 s, file 0.01 s | 9,805,868 (43.9%), 0.07 s | 7,024,456 (31.5%), 0.16 s | 7,112,781 (31.9%), 0.29 s |
  | BlackICE's 1960, .NET 8 | 346,657,664 bytes, writer 33.8 s, file 0.17 s | 179,994,865 (51.9%), 4.5 s | 171,355,262 (49.4%), 5.7 s | 170,763,979 (49.3%), 7.3 s |
  | the base game's 1942, .NET 8 | 22,321,075 bytes, writer 2.2 s, file 0.01 s | 7,746,878 (34.7%), 0.19 s | 7,079,744 (31.7%), 0.28 s | 6,993,843 (31.3%), 0.66 s |

  A save's time is the writer's, which compression leaves as it was, and the file's: on .NET 9 `Optimal` adds 2.8
  seconds to the 17.8 the largest save takes plain, 16%, for under half the file, where `Fastest` adds 1.3 and keeps
  two thirds, and `SmallestSize` is slower and larger. Read back, the entry takes under half a second of the 1960 save,
  and **a load takes as long either way**: 47.4 seconds plain and 47.6 compressed for the 1960 save on .NET 9, 51.7
  and 49.7 on .NET 8; 2.2 and 2.1 for the 1942. *Not established*: why one save's text, loaded and written again,
  differs between the two runtimes - 343,710,666 bytes on 9, 346,657,664 on 8 - which is no matter of compression.
- **Checked**: the archive's entry is the plain file to the byte at each level, in both saves; and the plain save and
  the compressed one, each loaded and written again, give the same text (BlackICE's 1960 save under `"mod=BlackICE
  GitHub"`, and the base game's 1942). `SaveArchiveTests`:
  a plain and a compressed save of one game read back the same by every reader, the signature, an archive of two
  entries refused, a recording's place read from both, the setting not chosen by default - no key read and none
  written - and its round trip through the file, and a save of folders with and without the enhanced mode's file
  compressed by the game until the player's file says.

## 31. An enhanced save's rule of the Wiki's

**Ours** (`CSaveTop.WikiIntelKey`; `wiki.md`, section 10). An enhanced game writes, at the top after
`openhoi_engine` and any `openhoi_replay`, its Wiki's fog of war **both ways**:

    openhoi_wiki_intel=yes
    openhoi_wiki_intel=no

`yes` on, `no` off; a faithful game writes none. Read into `CGamePlaySettings.WikiIntel`. Both ways since a new game's
fog is on (the lobby's Wiki behaviour Normal, decided with it): the first build wrote `yes` alone, a new
game's fog then being off. **A save without the key is read as off** - `CSaveTop.BeforeRead`, which the loader calls
before the top is read, sets it off and the key, where there is one, says otherwise - so a save made before the rule,
and one of that first build with the fog off, loads as it was played, not suddenly hidden. Another word is reported
unread and read as off - `fow` and `discovery` among them, which the rule wrote for a day on the unreleased branch it
was made on, when it had three modes. Nothing of the simulation reads the rule: it is the Wiki's alone, and outside
the state's hash. The rule to keep the record, the Wiki behaviour's other half, is `openhoi_statistics`' `collect`
(`statisticsrecord.md`, section 5). Checked by `OpenHOI3.SaveCheck write` on the vanilla 1942 save, which has no
key: written back with `openhoi_wiki_intel=no`.

## 32. The selection groups

Built (`CSaveSelectionGroups`; `selection.md`, section 7), from `reversing/findings/FINDINGS-savegame.md`,
section B.6. All [exe]. At the top, after `allied_objectives` and before `strategic_warfare`, **one block for each
country that has a unit in any of its ten groups**, in the countries' order:

    selectionGroups=
    {
    	tag="ITA"
    	0=
    	{

    		{
    			id=12
    			type=41
    		}
    	}
    	3=
    	{

    		{
    			id=7
    			type=41
    		}

    		{
    			id=2
    			type=4713
    		}
    	}
    }

the country's `tag`, then each group that holds units under its number, nought to nine, a unit an id pair in a block
**with no key**, the serial first as everywhere (section 5), an empty line before each - the original's block opener
begins with a line's end, which after a key ends the key's line and with no key leaves a line empty. A group with no
unit writes no key and a country with none no block. A unit that is gone is still in its group, and is written: a
recall passes over it.

**Read back, a block is the whole of its country's ten**: a group it does not name is emptied, and a second block
for one country replaces the first, the original reading a block into ten lists of its own and copying all ten over
the country's. A group's key is a whole number written as itself - `3`, not `03`. Read once every unit has its
number, so a pair answers the number its unit was given.

*Stricter*: a block whose tag no country has is reported and left out, where the original gives it to its null
country; and a key that is no number of a group - `10`, `03`, a word - is reported and left out, where the original
reports only one that is no whole number and writes a number past nine **beyond its ten lists**, into its own
loader's memory.

Nothing of the simulation reads a group, so a game saved and loaded plays on as it would have; what the block keeps
is each player's own arrangement. Checked by tests and by `OpenHOI3.SaveCheck write` on a copy of
`Germany1936_01_07_22` with three groups of the save's own units written into it by hand in the layout above:
the two blocks came back byte for byte, the top level 31 of 31 blocks the same, and the save as it is gave 29 of 29
with no block written. **No save of the original's that holds the key has been seen**: the layout is the writer's as
read, not set beside a file.

## 33. An enhanced save's days of a province cut off

**Ours** (`CSaveWriter`, `CSaveLoader`; `events.md`, section 8.2). In a province's block, after `out_of_supply_days`, each
where it is above nought:

    openhoi_days_encircled=24
    openhoi_days_sieged=24

A faithful game writes neither. Read back as written and not counted again on entering, so a game saved and loaded fires
on the days it would have.

## 34. An enhanced save's keys for the script's own effects

*Ours*. Each is written only where there is something to say, so a game that uses none of them has none of the keys.

**At the top, after the fired events**, the events ordered for a later day (`events.md`, section 14;
`CSaveDelayedEvents`), in the order they were ordered:

    openhoi_delayed_events=
    {
    	event=
    	{
    		id=7
    		due="1936.2.6.0"
    		country="GER"
    		province=1
    		from="POL"
    		from_province=1
    		seed=4000000001
    	}
    }

`province`, `from` and `from_province` are left out where there is none. `seed` is the state of chance its scope goes on
from.

**In a leader in service**, `openhoi_traits_taken = { old_guard }`: the traits an effect took from him. A load gives him
his file's traits first, so without it he would have them back.

**In a country, after `active_leaders`**, `openhoi_inactive_leaders`: the leaders not in service whom an effect changed, each
written as one in service is. The original's save says nothing of a leader not in service, whose state is his file's until his
day comes. A load gives him this state and leaves him out of service.

**In a unit's or a building's line of the queue**, `openhoi_fixed_build_cost` and `openhoi_fixed_build_time`, what its file fixed
(`buildqueue.md`, section 2.1). `cost` and `duration` are written as ever and hold the same figures.

**At the top, after the events ordered**, `openhoi_units_to_go`: each unit queued to go at the hour's end
by its number and why it goes, `40=BaseLost` (`CSaveUnitsToGo`), those of `remove_unit` and of a last brigade's `remove_brigade`
with `Script`. The reason is what tells `on_unit_lost` a loss from a unit a script took (`events.md`, section 8.1); a number
alone, as a save once held it, is read as a script's. The queue is empty after every hour, so
the key is met only in a game saved between a player's answer to an event and the end of that hour, where without it the unit
would still be there after the load. The original saves no such queue, and a faithful game's save has no such key.

**And after those**, `openhoi_hour_events`: what was lost and taken since the last hour ended and is not told yet (`events.md`,
section 8.1; `CSaveHourEvents`), in the order it happened, met in the same saves alone:

    openhoi_hour_events=
    {
    	captured=
    	{
    		province=1861
    		by="GER"
    		from="POL"
    	}
    	lost=
    	{
    		name="Bismarck (BB)"
    		owner="GER"
    		province=2047
    	}
    }

`from` is left out where nobody held the province.

## 35. An enhanced save's observer game

*Ours*. A game watched and played by nobody (`observer.md`) is marked at the top of its save, with the country the AI
plays in a person's place and the options its events are answered with, by event id (`CSaveObserver`):

    openhoi_observer=
    {
    	standin="BOL"
    	answers=
    	{
    		50163="Normal Soviets"
    	}
    }

`standin` and `answers` are left out where there are none; the block itself marks the game. A load by a country chosen to
play drops all of it.

## 36. An enhanced save's open events

*Ours*. The events waiting for a person's answer (`events.md`, section 7; `CSaveOpenEvents`), at the top after the events
ordered for later, in the order they were opened, while the game has the fix `saved_open_events` and any is open:

    openhoi_open_events=
    {
    	event=
    	{
    		id=7
    		answers="GER"
    		opened="1936.1.7.0"
    		deadline="1936.5.7.0"
    		country="GER"
    		from="POL"
    		from_province=1
    		seed=4000000001
    	}
    }

`answers` is the country whose player is asked, which a province event's scope does not name. `country`, `province`,
`from` and `from_province` are left out where there is none, as is `rebels`, the number of the rebel faction a siege's
event was fired with. An event whose number the files no longer have is reported and left out.

## 37. An enhanced save's own division names

*Ours*. The names a player gives the divisions of his designs (`builders.md`, section 14; `CSaveDivisionNames`), in a
country's block after the key of section 24, for a country that has any:

    openhoi_division_names=
    {
        template=
        {
            place=3
            names="#. Sturm-Division"
        }
        counter=
        {
            names="#. Sturm-Division"
            next=4
        }
    }

`place` is the template's place in `saved_templates`, counted from nought; `next` the number the count goes on with. An entry
for a place the country has no template at is reported and left out. A line of the build queue ordered with such a text has
it after its `name`, `openhoi_name_scheme="#. Sturm-Division"`. A faithful game writes none of it.

## 38. The name a script gave a province

The original's loader takes a `name` in a province's block and renames the province by it, but its writer writes no such
key [exe], so a province `change_province_name` renamed (`effects.md`, section 5) has the localisation's name again after
a load (`reversing/findings/FINDINGS-effectrun.md`).

**An enhanced save keeps it** (the fix `saved_province_names`; `CSaveProvinceName`), under that same key, after the
province's `flags`:

    1141=
    {
        flags=
        {
        }
        name="Pytalovo"
        owner="SOV"

Written for a province a script has renamed alone: every other's name is the localisation's, in the language the save is
loaded in. A quotation mark or a backslash in it stands behind a backslash. The key is read in any save, as the original
reads it. A save written before the fix has lost the name already, and the event that gave it does not fire again.

## 39. An enhanced save's own convoys, marked seas and danger known

**Ours** (`CSaveConvoys`, `CSaveSeaMarks`; `ownconvoys.md`, section 6). In an own convoy's block, after everything of the
original's:

    openhoi_own="1"

1 where a player made it own, 0 where the AI did; the line alone says that it is own. In a
country's block, after the key of section 37:

    openhoi_sea_avoid="10534 10535"
    openhoi_sea_never="10536"
    openhoi_sea_by_hand="10535"
    openhoi_convoy_danger="10534 212 10535 96"
    openhoi_last_war_change="1939.9.1.5"

the provinces its convoys avoid and never enter; those of them a player marked, which the AI leaves alone; a province and its danger in thousandths, by turns; and the hour a pair at
war with it in it was last made or ended, **only while that is no more than a day ago**, after which nothing reads it.

**Each is one quoted text, no block, and no text holds more than sixteen numbers**: a longer list is several lines of the
same key, read as one. How long a text the original takes was not read, nor whether it steps over an unknown line in a
convoy's block. What there is none of is not written, and a faithful game writes none of it; an enhanced one whose
choices were switched off keeps what it has. A province that is no sea on this map, a list that is not one and a number
out of its range are left out and reported.

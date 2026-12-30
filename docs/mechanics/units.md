# Units: what they are made of, and what an order of battle starts them with

What the original makes of the files under `units/` and `history/units`, written as rules
this project can implement. No addresses and no offsets. Each rule says how sure it is -
`confirmed`, `likely`, `inferred` in the fact base's vocabulary - or **measured**, meaning
checked on 2026-10-08 against a savegame the original wrote two days into an unmodded game
started on 1 January 1936. Where this project chooses its own behaviour the paragraph is
marked **Ours**.

Sources: `reversing/findings/FINDINGS-unitstart.md` (what a brigade starts with),
`reversing/findings/FINDINGS-oob.md` (the keys an order of battle accepts, and where
numbers come from), `reversing/findings/FINDINGS-unitdef.md` (what a unit's figures are
made of).

This is the first of the specs on units and covers the first hour only: what there is, and
what it holds before anything has happened. What units draw each day is `upkeep.md`; how
they are built, moved and fought with is `buildqueue.md`, `movement.md` and `landcombat.md`
with the specs beside them.

All arithmetic is in thousandths and every division truncates; see `numbers.md`.

## 1. Unit types

The original has two words. A **unit** is a thing on the map with a place in the chain of
command: a division, a corps, a fleet, an air group, a headquarters. A **sub unit** is what
a unit is made of: a brigade, a ship or a wing. Only sub units have strength, organisation
and experience, and only sub units have a type.

A type is one block of one file directly under `units/` - `infantry_brigade = { ... }`.
The folder below, `units/models`, is not types (section 5). `confirmed`

- `type` says which service it belongs to: `land`, `naval` or `air`.
- A line whose key is one of the loader's 47 statistics is a number: `max_strength`,
  `default_organisation`, `officers`, `supply_consumption`, `soft_attack` and the rest. **Every digit after the point is
  read as one number of thousandths** [exe] - padded with zeros where there are fewer than three, never cut where there
  are more: `0.5` is 0.500, but `0.3375` is 3.375 and `1.0001` 1.001 (`reversing/findings/FINDINGS-bicereadings.md`,
  section 2; all 44 numeric stores of the unit loader). The same reading is a technology's block for a unit type, read
  through the unit files' lookup (`likely`). Only BlackICE writes such a figure, three `build_cost_ic = ±0.3375` of its
  division-size technologies; the modifier loader cuts to three places, as ours always did. A fault of the original's,
  kept (`docs/enhanced.md`) - and cut to three places by an enhanced game's fix `unit_figure_decimals`,
  asked of the folders' rules as the files are read.
- A line whose key is one of twelve flags is a yes or a no: `active`, `capital`,
  `is_armor`, `is_mobile`, `can_paradrop` and the rest.
- `sprite`, `unit_group` and `on_completion` are names.
- A block named for a terrain, or `river`, `fort`, `night` or `amphibious`, is what that
  circumstance does to the type: any of `attack`, `defence`, `movement`, `attrition`.
- `usable_by` lists the countries that may build it.

What `active`, `is_buildable`, `usable_by`, `unit_group`, `minimum_of_type` and
`max_percentage_of_type` decide - which types a country may order, and how many - is
`builders.md`, section 2; `unit_group` is the combined arms group, section 4 there.

**Ours**: a key that is none of those is reported, where the original drops it.
`available_trigger` is script, and is read with the rest of script onto each type
(`CUnitAvailableTriggerReader`; `builders.md`, section 2).
`extra_amphibious_defence` is a block of kinds of brigade, each with a number - `assault_ship`'s gives
the four armoured kinds and mechanised 0.25 - kept on the type (`CSubUnitType.ExtraAmphibiousDefence`)
and asked as the original asks it, which comes to nothing (`transport.md`, section 9). The original keeps
the names as written and looks them up later; **ours**: a name that is no unit type is reported, and what
the original does with one was not read (`reversing/findings/FINDINGS-modifierkinds.md`, section 4).

A type with no `type` line of the three is left out and reported. **Ours** - what the
original does with one was not read.

## 2. A brigade's figures

A technology's file may hold a block named after a unit type:

    smallarms_technology = {
        infantry_brigade = { soft_attack = 0.5 }
        ...
    }

That block is what **one level** of the technology adds to that type, written the way a
type's own figures are, terrain blocks included. `confirmed`

**A brigade keeps a level of its own in every technology that has a block for its type**,
apart from its country's level. Its figures are worked out from them and never adjusted:
`confirmed`

    figures = the type's
    for each technology of the type, in the order they were declared:
        add (that technology's block for the type) x (the brigade's level of it)

Three things about the adding, each of which looks like a slip in the original and is
reproduced: `confirmed`

- **`toughness` is added twice.** A level of a technology worth 0.4 toughness is worth 0.8.
- **`repair_cost_multiplier` is never added.** A technology cannot change it - but in an enhanced game, by the fix
  `tech_repair_cost`, asked of the folders' rules as the technologies are read.
- After each technology is added, `build_cost_ic` and `build_cost_manpower` are raised to
  0.1 if they are under it, and `build_time` to 1. That is what stops technologies
  discounting a unit to nothing. It is done once per technology, at whatever level -
  nought included - so a type no technology touches is never held to those floors.

Two flags on a technology matter here:

- **`change = no`** marks a technology that needs no new equipment - the doctrines. Its
  level reaches a brigade without the brigade being upgraded (section 4, and measured in
  section 8).
- A technology with no `additional_offset` has one level (`research.md`, section 1).

## 3. The order of battle

A country's history names one file under `history/units` with `oob = "GER_1936.txt"`.
Where the history has several, the one in force on the start date is the one read.
**It is not read while the history is.** It is read as a game starts, country by country
in the order `countries.txt` declares them, by a country that already has its laws, its
technology levels and its modifiers and already knows whether it is at war. `confirmed`

**Only a country that owns a province, or the rebels, has its file read** (`CCountry::LoadOobFile`;
`reversing/findings/FINDINGS-bookmarks.md`, section 2.4). At a later start a country the history has left with no land
keeps the file its history named and gets no unit, and gives no number to one: at 1939 Austria, Czechoslovakia and the
Spanish Republic, whose files would have made 315 numbers more - with them left out the next unit number is the original's
at all three later bookmarks, 7201, 7875 and 8098 (**measured**: the `unit` figure at the head of a save of the
first screen of 1 September 1939, 22 June 1941 and 11 December 1941, which anybody's new game there gives).

The history's `officers_ratio` is kept for section 7.

### The shape

Seven keywords declare a unit, and a unit may hold units: `theatre`, `armygroup`, `army`,
`corps`, `division`, `navy`, `air`. Three declare what a unit is made of: `regiment`,
`ship`, `wing`. `confirmed`

    corps = {
        name = "I. Armeekorps"
        location = 1527
        regiment = { type = hq_brigade name = "I. Armeekorps HQ" historical_model = 0 }
        division = {
            name = "1. Infanterie-Division"
            location = 1527
            is_reserve = yes
            regiment = { type = infantry_brigade experience = 45 name = "Infanterie-Regiment 1" historical_model = 1 }
        }
    }

- A unit takes `name`, `location`, `base` (where a fleet or an air group is based),
  `leader` and `is_reserve`. Some thirty more keys are legal - they are what a savegame
  keeps for a unit in the field - and are read without comment and not kept.
- A sub unit takes `type`, `name`, `historical_model`, `experience`, `strength`,
  `organisation`, `highest`, `is_reserve`, `pride` and `builder` - who built it, whose model files it is named by,
  its levels being its owner's model's all the same [exe] (read; the base game's
  `destroyers_for_bases.txt`, the Undeclared War's, gives Britain five destroyers `builder = USA`, and 2,025 of
  BlackICE's brigades carry one); and a block named after a technology
  of its type, `{ level progress }`, which is how a savegame writes a brigade's levels.
- A `ship` may hold `air` blocks: the air groups aboard a carrier. They are units of the
  country like any other, commanded by no unit.
- A unit at the top of the file with no `location` is read in full and thrown away.
  `confirmed` A `location` that is no province puts the unit in province 1. `confirmed`
- A sub unit whose `type` nobody declares is logged by the original and kept with no
  type. **Ours**: it is left out, and reported.

**Ours**: a key outside those lists is reported. The original does worse than drop it:
its reader takes one word for the value, so an unknown key with a block is followed by the
block's contents being read as keys of the unit around it.

**A unit written without its `=` is read as though it had one** - `army {`: the reader takes the key and the token after
it, throws that token away for not being `=`, and the unit's loader reads the block's contents to its closing brace
whatever the value was (`reversing/findings/FINDINGS-effectgrammar.md`, section 1). Their Finest Hour's
`SWE_DayOfInfamy.txt` opens its army so and `JAP_DayOfInfamy.txt` two theatres, 232 numbers between them, which the
Day of Infamy's first screen has, anybody's (**measured**); our parser makes the word and the block two
entries, and the reader puts them back together (`COrderOfBattleReader.Entries`).

**A block under another country's tag is what the country holds of that one.** The original reads an order of battle
through the country's own save loader (`CCountry::LoadKey`), whose last resort for a key is a country's tag: the block
then goes, key by key, to the country's record towards that one - the pair block of a save (`savegame.md`, section 19):
the relation held to +-200, the threat, `military_access`, the three dates, an occupation policy found by name, debts
allowed, the debt and its repayment - and leaves what it does not name as it was (`reversing/findings/FINDINGS-laterstart.md`).
Their Finest Hour's German files of 1941 and after (`GER_1941.txt`, `GER_DayOfInfamy.txt`, `GER_TheTideHasTurned.txt`,
`GER_1944.txt`) open with `SWE = { military_access = yes }`, so **Germany may pass through Sweden** from the 1941
bookmarks on, which the first screens of both 1941 bookmarks hold, anybody's, and no diplomacy history gives (**measured**;
`COrderOfBattleReader.ReadPairBlock`, `CSaveStatus.Apply`). A key the pair block does not
know is reported. *Mod-able*: the files; *exe-hardcoded*: that a tag reads so. The other keys of a country's own the
loader would take from such a file - a technology's level, a law, anything a saved country holds - are reported and
left, **by decision ("Document only")**: none of the base game's, Their Finest Hour's or BlackICE's 1,173
files has one (`docs/compatibility.md`, entry 36).

**A unit's `expeditionary_owner` line makes it lent by that country**, the unit loader (`CUnit::LoadKey`) taking the
line from a history file as from a save: its figures and what it draws are its lender's, and it is on the lender's
list (`expeditions.md`, section 4). Read now, the line having been passed over at first. Their Finest
Hour's files of 1940 and after lend Germany, Britain, Finland and others 20 units by 1941.6.22 and 69 by the Day of
Infamy - each start save's count of `expeditionary_owner` lines (**measured**) - and the lenders now pay for what they draw on their hosts' depots
(`supply.md`, section 13). *Mod-able*: the files.

`military_construction` at the top of the file is a unit being built when the game starts:
a line of its country's build queue. It takes `country`, `cost`, `progress`, `duration`,
`size`, `status`, `is_reserve`, `manpower`, `factor`, `name`, and a block named after a
unit type for each brigade, with `name`, `historical_model`, `experience` and - as a
savegame writes it - `model`. What a new game makes of one is `buildqueue.md`, section 5:
its `duration` is the days it still has to go, and its `cost` and `progress` are not used. *Ours, an enhanced game's*:
`fixed_build_cost` and `fixed_build_time` in it, or in a `building_construction`, fix what it costs a day and how long it
takes (`buildqueue.md`, section 2.1).

### The order of a unit's sub units

**A unit's brigades, ships or wings are kept in order of their type's `priority`, highest first**, whatever order the
file lists them in. Every one is put in the same way, by the one routine every join goes through: walking back from the
unit's last, it goes in after the first whose `priority` is no lower than its own, and first where every one is lower.
So **equals keep the order they came in**, and a new one of the highest priority goes in front of all. `confirmed`
(`reversing/findings/FINDINGS-subunitorder.md`, section 1)

- `priority` is read as a whole number with the C library's `atoi`: `2.9` is 2, `-1.5` is -1, and a type without the
  key is 0. It is the brigade's own figure that is compared, its technologies in it - which is its type's, since no
  technology of the base game or of BlackICE gives one.
- **Every way a sub unit joins a unit sorts it so** (the findings, section 2): an order of battle and a save read, a
  finished line of the build queue, a unit placed from the deploy menu into another, a merge, the reorganise window and
  the split, the exchange of ships a reserve fleet makes, a convoy raid's throwaway fleet, the rebels' armies, a released
  country's divisions, a new headquarters and `add_subunit`/`add_division`. Nothing reorders a unit afterwards.
- So **its first sub unit is one of its highest priority**, and everything that asks for a unit's first sub unit gets
  that one: the counter's picture (`mapunits.md`), the unit panel's `counter_type` and its list of brigades, a
  headquarters' brigade (`reorganise.md`, section 4), the name of a unit the reorganise window makes. Combat,
  reinforcement, upgrades and the save walk a unit's sub units in this order too, and need nothing of their own.
- **The base game's start save bears it out unit for unit** (**measured**, 2026-11-18): Their Finest Hour's
  `ENG_1936.txt` lists the 5th Indian Infantry as two `infantry_brigade` (7) and then a `gurkha_brigade` (9), and
  the original's first screen of 1936, anybody's, has the Gurkhas first; the Home Fleet's `carrier` (10) leads its six battleships (9).
  Across 50 saves of the base game that the original wrote, and 19 of BlackICE - every game of `docs/savecheck.md`, *The
  games the checks were run on*, a rule any save of the original's should show - not
  one unit of more than one priority is out of this order (in BlackICE's, leaving aside four types older saves hold
  that today's files no longer declare). Three saves beside them had units out of it exactly as the history files
  list them, and were this project's own, written before the rule was built - one of them eight hours after a first
  screen of the original's that is in order. **BlackICE** gives its `division_hq_standard` priority 1 and its `infantry_brigade` 83, and its files
  list the headquarters first: in its start save the infantry leads, and so does the counter.
- A new game here is the start save's in this since 2026-11-18, every one of the base game's 1,665 units and of
  BlackICE's 2,813 in the save's order; 39 and 1,133 were not before, 35 and 781 of them with another sub unit first.

*Mod-able*: `priority` in `units/*.txt`. *Hardcoded*: the order and the tie rule.

### Reserves

`is_reserve = yes` on a unit is copied onto each `regiment` **read after it**. Nothing goes
back over the ones before, and a `wing` does not take it. A regiment's own `is_reserve`
counts too, and the unit's yes outweighs the regiment's no. `confirmed` Every such line in
the base game's starting files comes before its regiments.

### Names

A regiment with no name is named for its place in its unit and the unit's name, as that
name stands when the regiment is read: `3. 1st Division`. `confirmed`, and measured: 790
of the 2912 regiments the base game starts with are named that way, and all agree.

**A ship or a wing with no name is named as its block closes**, while the file is read: its type's
list in the country's file first - for a ship or a wing only, once round from where the list left
off - then `SUBUNIT_NAME` with the first number whose name the country does not use, `$TYPE$` the
type's `_short` text: `1st CAG`. Every name is the country's as it is read, so only a name earlier
in the file can take a number from it. **A unit with no name is named once every file has been
read**, as the new game is entered, in the order it joined the country's list - a carrier's air
group as its block closes, a unit at the top of the file as it is added: its level's pattern with
the first free number, `$TYPE$` its first brigade's - `AIR_NAME`, `1st Air wing` - and never a
list. So a name anywhere in the file can take a group's number, and the two numbers are two
searches over two texts, agreeing while each group holds one wing. Only a new game names a unit;
a save and `load_oob` leave a unit as it is, so an unnamed group `load_oob` brings stays unnamed.
**A ship or a wing is named all the same in `load_oob`**: the effect reads its file through the
country's own loader and so through `CUnit::LoadKey`, whose `ship` and `wing` cases do the naming
(`reversing/findings/FINDINGS-oob.md`, "An OOB file is a piece of a country's save block"). BlackICE's
`GER_Hessen.txt` gives its torpedo boat no name, and in the original it takes the next free one of
Germany's list - seen in play; here it was left with none before that.
`confirmed` (`reversing/findings/FINDINGS-unitstart.md`, section 6a), and measured: the 24 air
groups aboard carriers and their wings are the save's, 24 of 24 - BlackICE's `AIR_NAME` gives
`1st CAG Air wing`. The ordinal is the one of `builders.md`, section 8, `111st` and all.

### Numbers

Every unit and every sub unit has a number, unique across both. One count runs over every
country in turn, and **each block takes the next number as it closes** - so a unit's
brigades are numbered before it, and a division before the corps it is in. A file need
not give numbers, and none of the base game's do. `confirmed`

**A unit under construction takes five**: one for the line of the queue, one for the unit
it will make, two that are passed over, and one for each of its brigades - which is one,
in all thirty of the base game's. `confirmed`, and (measured) every line, unit and brigade
has the save's number. Of the two passed over, the first is what the finished unit's place
among those waiting to be put on the map is numbered with (`buildqueue.md`, section 6).

A sub unit left out for its type is numbered all the same, and so is a unit thrown away
for having no location. `inferred` from where the number is given.

## 4. What a brigade becomes once its line is read

A brigade is made with **100 strength, 100 organisation** - more than any type has, so
"all there is" - **an experience of -1**, which stands for "not given", and no historical
model. Its line sets what it sets. Then: `confirmed`

    if the line gave a historical_model, and the country has a model of that number:
        for each technology the model lists:
            the brigade's level = the model's                        (section 5)
        for each technology of the type whose change is no:
            if the brigade's level is 0, it becomes the country's level
    work out the brigade's figures                                   (section 2)
    if the line gave a historical_model:
        strength     = the lesser of its strength and the most it may have
        organisation = the lesser of its organisation and its default_organisation
        highest      = strength

- **The model's level is taken whatever the country has reached.** A brigade can start
  with equipment its country has not researched.
- **The most strength it may have** is its `max_strength`, and for a reserve

      max_strength x (1 + reserves_penalty_size)

  unless the country has mobilised. `reserves_penalty_size` is the conscription law's
  modifier and is below nothing: -0.75 for a volunteer army, which leaves a quarter.
- **A country at war as the game starts has mobilised**, and its reserves start whole.
  `inferred` for the rule, and **measured**: it is what makes every reserve in the save
  come out right, sixty of them at full strength.
- **Organisation is held to the type's figure and nothing else**, because no game is
  running yet. Once one is, the ceiling has four more parts: what the army headquarters
  above adds for its leader's skill, the same reserve share, the country's officer ratio,
  and its land, naval or air organisation modifier. `confirmed` They are
  `organisation.md`, section 2, and all are built - the leader's too
  (`leaders.md`, section 8).
- **A brigade whose line names no historical model gets none of this**: every level stays
  at nothing and it keeps its 100 and 100. `confirmed` Every line in the base game names one.

## 5. Historical models

A model is a list of technology levels for one unit type. Every country has a numbered
set of them for every type.

**The defaults.** `HISTORICAL_MODEL_MAX` of them - a define, 10 in Their Finest Hour -
numbered from 0. Model `n` lists every technology of the type: `confirmed`

    at 0   a technology with one level whose allow block holds any condition
    at n   every other

So a default model 2 is "two levels of everything that has levels". `measured`: on the
brigades whose model is a default above 0, 1,650 levels of 1,650 are `n` and 1,322 of
1,322 one-level technologies are 0.

**The files.** Each file under `units/models` belongs to the country whose tag its name
begins with, in either case; a name that begins with no country's tag is skipped. Its
blocks are named `<unit type>.<number>`: `confirmed`

    armor_brigade.3 = {
        tank_gun = 3
        tank_engine = 4
    }

- The block **replaces** that model's list. A technology it does not mention is not at
  the default level; it is not in the model, and the brigade keeps nought of it.
- A number past the models the country has must be exactly the next one, which adds a
  model. Any other is refused.
- A technology with nothing for that type is refused.
- **Ours**: each refusal is reported, as the original logs it.

`measured`: where a country's file has the model, all 3,215 levels on its brigades are
the file's.

**What a brigade is shown as** (read in `reversing/findings/FINDINGS-unitpaneltooltips.md`, section 13).
`historical_model` gives a brigade its levels and is never asked again: the original keeps it, never writes it to a
save, and no screen reads it. Everywhere a brigade's model shows, it is **the model nearest the levels the brigade
itself carries**: `confirmed`

    score of a model = sum, over the technologies the model lists that change a unit (`change`),
                       of |the brigade's level - the model's| x 1000
    the least wins, from 999,999,000, the first of equals; none for a type with no model

The same score picks the model a builder window shows for a type, from the country's own levels. **A level the model
has too many counts as one it has too few**, so a country at 3 is shown a model at 4 before one at 0 - a model it has
not researched [exe]. *An enhanced game's* (the fix `historical_model_choice`, after BiceLib's
`historicalModelLogicFix`): a technology the model asks **more** of than is held counts a flat 1,048,576, whatever
the gap, and one it asks the same or less of counts as before. So a model that needs anything unresearched loses to
every model that does not, and of models that all do, the one with the fewest such technologies wins. Display only:
a unit is built with the country's levels, whichever model is shown.

and it is marked `+*` where **the first model the brigade's levels match exactly** is not that one - none matching, or
an earlier one alike: a model matches where it lists every technology the brigade carries, each that changes a unit at
the brigade's level and the rest at any. So a model out of a file that leaves a technology out is never matched
exactly, and is marked wherever it is shown. Whose models: `confirmed`

| where | whose models | the brigade's |
| --- | --- | --- |
| the unit panel's numeral, the reorganise window's | its owner's | Roman numeral of the number plus one, I for none |
| its summary, its card's label, a sunk ship's row | its builder's, else its owner's | name and `+*`; the type's name for none (the summary leaves the line out) |
| its card's picture | its builder's, else its owner's | `<TAG>_<type>_<n>.tga`, `<type>_<n>.tga`, `<type>_0.tga` |

**A builder** is given a brigade at two moments, and a save keeps it (read in
`reversing/findings/FINDINGS-unitdaily.md`, section 5, and `reversing/findings/FINDINGS-unitpaneltooltips.md`,
section 13): `confirmed`

    a finished line delivers the brigade:   builder = the line's builder, only where that is not the line's country
    the upgrade share brings it a whole level of a technology that changes a unit (change, not a doctrine):
                                            builder = its owner, unless its unit is one the country lent out

**A line's builder** is a licence's seller (`buildqueue.md`, section 4), else the ordering country itself - on every
line ordered in play and every line that changes a brigade's type (`upgrades.md`); a line out of the history files has
none. So a new brigade of the country's own line has none, and **its first whole level of equipment names its owner** -
which is where nearly every `builder` in a save comes from: none in the start save; 1,262 brigades by 20 April 1936, each
of which had a level of equipment rise since 1 January and none that had not; 3,732 of 5,457 in a save of July 1941,
3,519 of them naming the owner. The rest name another because a licence built them and no level has been added since
(Manchukuo's from Japan, Slovakia's from Germany), or because the brigade changed hands after its last upgrade (China's
from Guangxi, which it annexed): its owner is set again when it changes hands, its builder never. A doctrine, which
moves a level a day and costs nothing, names nobody. A lent unit is upgraded by its lender, at its lender's levels, and
keeps its builder: its brigades' owner is its host. (measured: in six stretches of two games, from 1 January to 20
April 1936 and in the Ireland game to July 1941, every brigade that gained `builder` had a level of a technology with
`change` rise, but for a few the matching by number paired with another brigade; and every one whose level of equipment
rose without gaining it stood in a lent unit - 17 from May 1940 to July 1941, Manchukuo's and Mengkukuo's from Japan and
Slovakia's from Germany, and 5 from August 1938 to September 1939, the Philippines' among them - but for the same few.)

**A model's name**: the country's text `GER_infantry_brigade_1` - the set's own country, the builder's or the owner's;
for a member of a faction that does not lead it, the faction leader's - Hungary in the Axis taking
`GER_infantry_brigade_1`; the game's
`infantry_brigade_1`; else the type's name and ` (` the number plus one in Roman numerals `)`. `confirmed` for the
order; the leader is the faction's first member.

So **a save loaded is shown as it was**, its levels being in it: in a save of a German game of the original's at 20 April 1936, one game's, 2,413 brigades show as
I, 1,415 as II, 247 as III and 8 as IV, 321 of them marked, where all had shown as I. And a new game's brigades show,
by their levels, as the model their order of battle names: 3,685 of 3,706 on 1 January 1936 (`OpenHOI3.SaveCheck` on the
start save); the 21 others are models whose levels an earlier model has too - Britain's file has no `battleship.0` and
its `battleship.1` lists every technology at nought, as the default model 0 does - and show as the earlier, as the
original's first of equals does.

## 6. Experience

Still as the game starts, once the units exist. For each brigade whose experience is
below nothing - the "not given" it was made with: `confirmed`

    experience = unit_start_experience                                a regular
    experience = unit_start_experience x (1 + reserves_penalty_size)   a reserve
    never more than 100

`unit_start_experience` is the training law's modifier: nothing for `minimal_training`,
10, 15 and 25 for the three above it.

- **Mobilising does not spare a reserve's experience**: this rule has no test for it.
- **An experience the line gives is kept as it is**, reserve or not.

### 6.1 Each service's own, in an enhanced game

Ours, asked for by the user for BlackICE's three training laws (`enhanced.md`). The original has one kind for it,
and every new brigade takes it, land, naval and air alike. An enhanced game's files may name three more, from a law,
a triggered modifier or anything else a modifier comes from `[mod]`:

    land_starting_experience     a brigade whose unit type is `type = land`
    naval_starting_experience    `type = naval`
    air_starting_experience      `type = air`

and wherever the original asks a country for `unit_start_experience` for a brigade, the brigade's service's kind is
added to it (`CBranchExperience`):

- a new game's brigades given none, above, before a reserve's share and the cap of 100;
- a line in the production queue, which gathers the figure as it is built, and the rest of it on the day it is
  delivered (`buildqueue.md`), by the service of the line's first brigade;
- the men reinforcement adds, who water a brigade's experience down towards the figure (`upkeep.md`);
- a theatre's new headquarters, at a fifth (`theatres.md`), by its `hq_brigade`'s service.

The original logs and drops the three as it does any key it does not know, and a faithful game's loaders drop them
too, so there each is nought and the rules above are the original's. Nothing new is kept: each is a modifier, made
again from the laws and modifiers a save holds. A law that carries one of them does not stop a new game's walk of its
group, as one with `unit_start_experience` does (`politics.md`, section 13): that walk is the original's and asks only
its kind.

## 7. The officers a country starts with

Straight after its order of battle is read: `confirmed`

    for each of the country's units, at every level:
        n = the officers its own brigades call for
        if the history gave an officers_ratio:  n = n x officers_ratio
        officers += n

**A history may also set the pool itself**: `officers = N` in a country's file, dated or not, sets the country's
officers outright - no floor, no cap - and the sum above is then added on top
(`reversing/findings/FINDINGS-officers.md`, section 2; that the sum comes after is *inferred*). No file of Their
Finest Hour or BlackICE has the key. It is read.

The ratio is applied unit by unit, each rounded down. "The officers its own brigades call
for" is the unit's own figure, which is a sum over its brigades - except that on land a
brigade that holds no frontage (`combat_width` of nothing: a headquarters, engineers)
stops counting once it has under 0.1 strength or under 1 organisation. Ships and wings
always count. (`reversing/findings/FINDINGS-unitdef.md`.)

**That `officers_ratio` is the history key is measured, not read**: the key's place in
the loader was not found. What the save shows is in the next section.

## 8. Against the savegame

`tools/OpenHOI3.SaveCheck` builds the units of all 78 orders of battle and sets them
beside the save's, matched by number:

| | agree |
| --- | --- |
| a brigade of that number, in the unit of that number, of that type | 3706 of 3706 |
| its name, where the file or section 3 gives one | 3706 of 3706 |
| whether it is a reserve | 3706 of 3706 |
| the strength it started with (the save's `highest`) | 3706 of 3706 |
| its experience | 3706 of 3706 |
| the level of every technology that takes new equipment | 26648 of 26648 |
| the level of every doctrine, or its country's where that is higher | 10235 of 10235 |
| its strength is no more than it started with | 3706 of 3706 |
| a unit of that number, name and kind | 1579 of 1579 (1555 until the carriers' air groups were named, 2026-11-13) |
| where it is | 1578 of 1579 |
| where a fleet or an air group is based | 244 of 244 |
| which unit commands it, where the file nests it | 994 of 1028 |
| the officers each country started with | 95 of 100 |

What does not agree, and why:

- **The one unit in a different province** is an air group aboard a carrier: the file puts it
  where its fleet is not.
- **The 34 commanders** are units the file nests and the save has under a theatre of the
  original's own making, below.
- **The five countries' officers** were Britain, the United States, France, the Netherlands
  and Poland: right in the whole number and out by a fraction. They are the five whose
  leadership a triggered modifier changes (`leadership.md`), so it was their two days of
  training that was out, not what they started with - and since triggered modifiers were
  built they agree.

What the save has and the files do not:

- **86 theatres, each with one headquarters brigade** at a fifth of its strength, numbered
  after everything the files made. The original's AI makes them as a game starts, and
  moves every unit the files leave at the top under one. That is stage 5, built:
  the start save's 108 theatres all agree, and its 86 new headquarters brigades
  (`theatres.md`, section 13; `agents.md`, section 2).

Three things the comparison had to allow for, each of which says something:

- **A doctrine reaches a brigade within two days.** Section 4 leaves a doctrine at the
  model's level where the model gives one; the save has those brigades at their country's
  higher level. So the doctrine comparison takes the higher of the two.
- **The laws.** A reserve's strength and experience depend on its country's conscription
  and training laws, and by the save the original's AI has changed laws. Each country is
  tried with the save's law and with its history's, for each of the two, and judged with
  the pair its brigades fit best. **Every country fits the conscription law the save
  shows, and 43 fit their history's training law instead of the save's.** So something
  changes conscription before the units are made - for the player's country too: Germany's
  history says `volunteer_army` and its reserves are at the half a `two_year_draft` leaves -
  and training afterwards.

  **This was checked in the running game**: a fresh 1936 game as
  Germany shows `two_year_draft` on the first screen with nothing touched. The reading
  taken then is that it is a bug - the AI should not have touched the country the player plays. It has
  the shape of the AI script's own rule, "the next law up, if it is allowed", applied
  twice to conscription and twice to the economy; it is not Germany's history file,
  though that file does hold the same law in a block dated 1944. How the script comes to
  run before the first hour, and why training did not move with conscription, is not
  established. ~~**Ours, decided the same day: the player's country keeps
  its history's laws**, and its units are made under them - `docs/compatibility.md`, entry
  6. So Germany's reserves starting at a quarter here is meant.~~ Reversed, and
  both answered: the engine's own new-game pass moves every country's laws, the player's
  too, before its order of battle is read, and leaves a group whose last law gives starting
  experience alone - which is why training does not move (`politics.md`, section 13;
  `docs/compatibility.md`, entry 6, struck through).
- **Organisation is not where section 4 put it two days in**: 958 brigades are, 2745 are
  below and 3 above. All three groups are accounted for in `organisation.md`, section 7 -
  a change of law held the 2745 to the running game's ceiling, and the 3 had an hour to
  gain in.

## 9. A unit taken out of the game

[exe; `reversing/findings/FINDINGS-effectrun.md`, sections 3.11 and 3.12.] One routine takes a unit out, and its
callers differ in two things: whether the country keeps the unit's officers, and whether what it carries goes with it.

- **What it commanded is left at the top of the order of battle**, with nobody above it - what a theatre's
  headquarters commanded marked orphans, which the next new headquarters adopts (`theatres.md`). Nothing hands it to
  the unit above, with one exception: **a shattered unit with nowhere to go** leaves its commander and has each
  unit under it put under that commander first.
- **The officers lost**: the brigades' `officers` together, times their strength over their most, times the country's
  officer ratio, off the country's officers and never below nought - the lender's for a unit on loan. A unit with no
  brigade costs nothing.

| what takes the unit out | officers |
| --- | --- |
| a disband, by anyone: the player's, the hourly rule for an empty unit, the AI's for a headquarters it has no use for | kept; the manpower comes back |
| a convoy's throwaway fleet after a raid | kept |
| a beaten unit with nowhere to fall back to, or no way there | lost |
| a unit falling back onto an enemy with no supplies, or caught between enemies | lost |
| annexation, a country that owns nothing, going into exile on foreign ground | lost |
| a headquarters of a theatre the AI's rebuild leaves over | lost |
| a rebel army disbanded, a shattered unit with nowhere to go, `remove_brigade`'s last brigade | lost |
| a fleet or an air unit with no base left, or whose base fell with none other to go to | lost |
| a merge's emptied unit, a passenger that lost its last brigade | nothing to lose |

So the same headquarters keeps its country's officers where the AI disbands it and loses them where the AI's rebuild
of theatres drops it - the original's, kept (`docs/enhanced.md`).

**A fleet whose last ship is sunk is not taken out where it is emptied** in the original: it stands empty, still on
its side of the battle, until its side loses with nowhere to run, or its next hour disbands it. Read
(`reversing/findings/FINDINGS-effectrun.md`, section 3.13): an empty fleet weighs nothing in either of the figures
that say a side has lost, and a side with no ship at all has lost at the next asking, which is from a battle's fourth
hour; the fleet's own next hour posts its disband, which runs before the hour after - so a fleet emptied in one hour
stands through the whole of the next, that hour's round of its battle with it, and its going ends a battle it was
alone on its side of. *Ours*: it goes at once (`navalcombat.md`), ending such a battle then - an hour or so early, by
the unit leaving and not by a side having lost, and at no cost in officers either way (`docs/enhanced.md` is not
where this belongs: it is ours to mend, listed in the worklist). **An air unit's wings are never taken out by a battle**; away from its base with no
strength left it goes in its next hour, and at its base it stands and reinforces.

**What a removed unit carries goes with it**, each passenger charged its officers as the unit is - but for a country
going into exile, whose removal alone lets them go where the unit stands: off its list and no longer aboard, a
fleet's passenger with its dig-in gone, nothing brought and no battle looked for. **None is ever let go at sea**: going
into exile asks only units in a province somebody holds, so the carrier is in a port or at an airfield, on ground no
friend holds. A passenger of the exile's own is in the same walk and goes in its own turn, charged its officers once;
one lent to the exile is sent home with the rest that were lent (`expeditions.md`, section 5); another country's is
left standing there. Built.

*Ours, and no rule*: the table of who stands where (`CGameState.Positions`) is kept through a removal - the unit and
what it carries come off it where they stand, and what it commanded, handed to the top, stands where it stood - where
it was once thrown away and made again after each, some seven hundred times in a surrender's midnight on BlackICE's
1960 save. Made again from itself, it comes out itself, so nothing the game does changes (`docs/performance.md`,
section 26).

## 10. The types the original knows by name

The original's list of unit types keeps thirty-three of them aside as it reads the unit files, **each under a key its
code spells out**, and every rule that asks what a brigade, a ship or a wing *is* - beyond what its file's figures and
flags say - asks whether its type is one of those (`reversing/findings/FINDINGS-definitions.md`;
`reversing/findings/FINDINGS-forceneeds.md`, section 3.2):

| | keys |
| --- | --- |
| land | `infantry_brigade`, `militia_brigade`, `garrison_brigade`, `police_brigade`, `bergsjaeger_brigade`, `marine_brigade`, `paratrooper_brigade`, `cavalry_brigade`, `motorized_brigade`, `mechanized_brigade`, `armor_brigade`, `light_armor_brigade`, `heavy_armor_brigade`, `anti_tank_brigade`, `hq_brigade` |
| air | `interceptor`, `multi_role`, `cas`, `cag`, `tactical_bomber`, `strategic_bomber`, `naval_bomber`, `transport_plane` |
| sea | `destroyer`, `light_cruiser`, `heavy_cruiser`, `battlecruiser`, `battleship`, `carrier`, `submarine`, `nuclear_submarine`, `transport_ship`, `assault_ship` |

[exe: the thirty-three keys and everything asked of them below; mod: a type's own figures and flags, and whether a
file defines a key at all.] Nothing found here or in the original asks `anti_tank_brigade` anything.

**What is asked of them**, each in its own spec:

- **What a unit is**: an army's role - a headquarters, a garrison (police, garrison, militia), mountain, marines,
  airborne (`ministers.md`, section 6; `moving.md`); the group a type counts in for a plan's wants and for a type's
  ration (`agents.md`, section 7; `builders.md`, section 2); a garrison division; an air group's mix and its mission
  (`agents.md`, section 5.3; `moving.md`, section 17); a division reserved for a drop (`moving.md`, section 2).
- **A weight by type**: the garrison rating and the fitness to land (`moving.md`, sections 11.3 and 15); the
  commitment to an attack, the garrison to drop or to pick, the headquarters on a beach counted a third, the mountain
  and the mobile divisions between theatres, the aircraft between theatres, the escorts of a sealift and the placing
  of a new ship (`moving.md`; `agents.md`, section 10; `ministers.md`, section 6); a heavy cruiser sighted
  (`agents.md`, section 9).
- **What to ask for**: the wants of a plan, each written on the first of a fixed chain of types the country may use
  (`agents.md`, sections 7, 9 and 9.1; `theatresscreen.md`, section 6).
- **One type as a measure**: the infantry brigade's weight aboard and the transport ship's and the transport plane's
  capacity, in the lift an invasion wants (`moving.md`, section 16); the headquarters brigade's manpower.
- **A unit the engine makes itself**: a new headquarters' brigade (`theatres.md`, section 10), a raided convoy's
  ships (`navalmissions.md`, section 8), a released country's armies (`rebels.md`, section 12), and the assault ship
  that opens the Allies' brake (`moving.md`, section 16).
- **Script**: `amount_of_divisions` and the brigades given by an effect leave the headquarters brigade out.

**Here no rule spells a key out.** A type knows which named type it is (`CSubUnitType.Named`, an `ENamedType`, set
from its key as the game's list of types finds a key: without case), `CNamedTypes` holds the thirty-three keys and
finds the type the game has under one, and `CNamedCounts` counts a unit's parts by them, any other type in the whole
alone. Built so with nothing a game does changed by it; before that 118 keys stood written in 23 files.

**A fault of the original for a mod, kept in a faithful game**: a mod's own types are none of these, so each rule's
"any other" is all they ever get - BlackICE defines 1,650 types, one a file (1,439 of the land, 118 ships, 93
wings; counted 2026-12-01), and 32 of the keys. In an enhanced game a unit's file says what it is, below.

### 10.1 What a unit's file says of it, in an enhanced game

Ours, decided with the user (`enhanced.md`, *Asked for*). Keys of a type's own block under `units/`,
read where a layer has `common/openhoi_enhanced.txt` and reported and left alone where none has. **Each is one line,
`key = value`, never a block**: the original steps over a key it does not know in a unit's file where it has one
value, and reads a block's contents as the unit's own keys (`reversing/findings/FINDINGS-unknownkeys.md`, section 3) -
so a file with these stays the original's too.

| key | says | where none |
| --- | --- | --- |
| `openhoi_counts_as = marine_brigade` | the named type the type is, in every rule of section 10 that asks what a unit is: one of the thirty-three keys, and of the type's own arm - a wing may not count as a ship | the named type its own key is, or none |
| `openhoi_garrison_rating = 75` | what a brigade of it adds to a unit's garrison score, a whole number (`moving.md`, section 11.3) | the original's for what it counts as: police and garrison 100, militia 90, paratroops and marines 75, infantry 20, mountain troops 10, any other 1 |
| `openhoi_invasion_rating = 100` | what a brigade of it adds to a unit's rating for an invasion (`moving.md`, section 15) | the original's for what it counts as: marines 100, infantry 50, police, garrison, militia and a headquarters 1; for any other the figure worked from its transport weight and its amphibious attack |
| `openhoi_standard = yes` | that it is the one type standing for the named type it counts as | below |
| `openhoi_attachment = yes` | that a brigade of it rides along in a unit and is no part of what the unit is - a division's staff, a commander | every brigade counts, as in the original |
| `openhoi_ai_<want> = 100` | section 10.2 | section 10.2 |

**An attachment is passed over where the AI sizes a unit up** (`CAttachments`; asked for, for
BlackICE's division staffs: about 820 of its types ride along in divisions, one or two a division). Left out of
what is taken over a unit's brigades as a mean, and of the count those means divide by: the **garrison rating**
(`moving.md`, section 11.3), whose score is the brigades' mean and which loses 20 a brigade past two; the **rating
for an invasion** (section 15), a mean times a quarter of the brigades; and the three figures the **role** is read
from (section 10) - softness, speed and how many are narrow. So a staff of speed 9 does not make two infantry
brigades a fast division, nor a commander of softness 0.15 one of armour. **What a brigade is by name counts whatever
it is** - a unit with a headquarters brigade is a headquarters - and a unit of attachments and nothing else is sized
up by them all. Nothing else passes them over: they fight, are supplied, are counted by a script and take a place in
a division as any brigade does.

**A type that says nothing is what the original takes it for**, so a mod's files change only what they name. The
smaller figures of section 10 - militia and mountain troops in an attack, militia and police in the garrison dropped,
the heavy cruiser sighted, the mobile and the mountain divisions between theatres - have no key and follow what the
type counts as.

**What a type counts as is the AI's alone** (`CSubUnitType.Named`). Every rule that is not the AI's goes by the type's
**own key** (`OwnNamed`), so that a mod's script and its players get what the original gives them whatever its unit
files declare: a script's count of brigades and divisions, which leaves the headquarters brigade out; where an
effect puts a brigade it gives, a headquarters brigade always in a unit of its own; the builders' ration of a type by
its group (`builders.md`, section 2); whether a unit may be split, a headquarters not; and the province tooltip's
headquarters. Put right a day after the keys: before that those five followed what a type counts as
too, which no file yet in use touched.

**The type that stands for a named type** (`CNamedTypes.Find`, the user's choice between this and
"the best the country can build"): where the engine makes a unit of a named type or takes one type's figure as a
measure - a new headquarters' brigade and its manpower, a raided convoy's destroyers and transports, a released
country's infantry, the infantry brigade's weight in the lift an invasion wants, the assault ship that opens the
Allies' brake, the type a group of types is counted under - several types may now count as that named type and one
has to be meant. It is **the type marked `openhoi_standard = yes`** among those that count as it - the first in the
database's order where two are marked, the second reported - **else the type whose own key is the named type's**,
where that still counts as it; else none, and the rule does what it does where the original's key is missing: no
headquarters is made, the convoy is not fought. The same type for every country and every year.

What is wrong is reported at its file and line and does nothing: a named type that is none of the thirty-three or of
another arm, a rating or a preference that is no number, a block, a mark on a type that counts as nothing.

### 10.2 The chains a plan's wants are written by

A plan asks for units as **wants**, each a count worked by a rule of its own and written on one type
(`agents.md`, sections 7, 9 and 9.1; `theatresscreen.md`, section 6). The original writes each on the first of a
fixed list of its named types the country may use, and those lists are these, the wants' names ours:

| want | the original's chain |
| --- | --- |
| `armour` | `armor_brigade`, `light_armor_brigade`, `mechanized_brigade`, `motorized_brigade`, `infantry_brigade` |
| `fast` (a plan's own wants) | `mechanized_brigade`, `motorized_brigade`, `cavalry_brigade`, `infantry_brigade` |
| `mechanised` (the played country's) | `mechanized_brigade`, `motorized_brigade`, `infantry_brigade` |
| `mountain` | `bergsjaeger_brigade`, `infantry_brigade` |
| `garrison` | `garrison_brigade`, `infantry_brigade` |
| `tactical_bomber` | `tactical_bomber`, `cas` |
| `submarine` | `nuclear_submarine`, `submarine` |
| `cruiser` | `heavy_cruiser`, `light_cruiser` |
| `capital_ship` | `battleship`, `heavy_cruiser`, `light_cruiser` |
| `infantry`, `paratroops`, `marines`, `transport_plane`, `strategic_bomber`, `interceptor`, `multi_role`, `naval_bomber`, `transport_ship`, `destroyer`, `light_cruiser`, `carrier` | the one named type of that kind |

[exe: which wants there are, each one's count, and - in a faithful game - these lists; mod, in an enhanced game:
which types fill a want and in what order.]

**A type's preference for a want** (`CAiWants`) is the figure its file gives, `openhoi_ai_armour = 100`, a whole
number; else the original's by the type's **own key** - 100 for the first of the want's list, 80, 60, 40 and 20 down
it - and nought for a type in none. **A want's chain is every type with a preference above nought, the highest
first**, equals in the database's order. So with nothing said the chains are the original's; a type of a mod's joins
one by naming it; `= 0` takes a type out of one; and a type one country alone may build (`usable_by`) with the
highest figure is that country's and nobody else's. A want of another arm than the type's is reported and ignored.
What a type counts as (10.1) gives it no preference: a type is asked for only where its own key or its file puts it
in a chain.

**Which of a chain is taken** is each rule's own, as the original's: the first the country has the use of, and the
want not written at all where it has none (the aircraft, the paratroops and marines); or the first it has the use of
and else the chain's last, the want written all the same (the land brigades, the ships). The two aircraft wants of a
plan's own reckoning (`theatresscreen.md`, section 6) are written, with no test, on the types that stand for
`tactical_bomber` and `interceptor` (10.1). **Ours**: where the last of a chain is no type the game has, the last
there is takes its place - the original keeps whatever it found under that key and reads it unasked.

**The wants reach the scripts** by `CAI:GetTheatreSubUnitNeedCounts()` (`ministers.md`, section 4), the original's
own call. Until a script reads it - Their Finest Hour's and BlackICE's have the line commented out - the chains
decide the theatres screen's rows and which theatre an air unit is moved to, and no country's building.

**What reads a want, in all**: the theatres screen and its areas' rows; the scripts' call; and one decision of the
AI's, the aircraft moved between theatres (`agents.md`, section 10.3), which asks only for the tactical, strategic
and naval bombers, the transport planes and the paratroops. That rule finds each of the five under **every type that
counts as it**, their groups' shortfalls added - one type, the original's, where no file says otherwise - so a want
an enhanced game's chain writes on a mod's own bomber is seen. The wants of the land and the sea decide nothing the
AI does; a country the AI runs has none, its plans asking for aircraft alone.

## What is not built

- ~~**Most of what a unit does**: it does not move and is not on the map.~~ Built: the
  counters on the map (`mapunits.md`), the march (`movement.md`), the battles
  (`landcombat.md`, `navalcombat.md`, `aircombat.md`). What it draws each day - supplies and
  fuel, rotation, reinforcement and upgrades - is built, and is `upkeep.md`.
- ~~**Leaders.**~~ Built: `leaders.md`. ~~What a leader does to a unit is not.~~
  Built too: how far a command reaches and what a leader does in a battle
  (`leaders.md`, sections 8 to 11).
- ~~**Units under construction.**~~ Built: `buildqueue.md`.
- ~~**The AI's theatres**, and its choice of laws before the units are made - for the
  countries it runs.~~ Built: the theatres (`theatres.md`), the laws
  brought forward before the order of battle is read, for every country,
  the player's too (`politics.md`, section 13; section 8 above).
- ~~**Names for wings and air groups.**~~ Built: a ship or a wing with no name takes its
  type's list or `SUBUNIT_NAME`, a unit with none its level's pattern, the carriers' air
  groups too (section 3, *Names*).

The ceiling on organisation once a game is running, the officer ratio it needs and the
hourly return of organisation were on this list at first. They are built, and are
`organisation.md`.

## What is not established, in one place

- where the history's `officers_ratio` is read. (Where the ratio the game shows is capped
  was on this line and is answered: the define `MAX_OFFICERS`, 1.4, which is why Germany's
  reserves behave as though its history's 1.5 were that. `organisation.md`, section 1.)
- ~~what gives a wing, a ship or an air group its name;~~ read: section 3, *Names*;
- ~~what the three numbers a construction takes and no savegame shows are spent on, and what
  a construction of several brigades takes;~~ read: section 3;
- whether a ship takes its fleet's `is_reserve`: the regiment's rule was read and the
  wing's, not the ship's;
- the least strength a brigade may be held to: the original floors the most it may have
  at a figure that is not in the file;
- what a type with no `type` line becomes;
- ~~what changes conscription laws before the units are made.~~ The engine's new-game pass, read
  (`politics.md`, section 13).

## A file of units as a game runs

`load_oob` reads a file under `history/units` into the scope's country [exe]: nothing where the name is empty, or where the country owns no land and is not the rebels. Its units are on the map at once at the file's `location`, and one with no location is left out. Numbers follow the game's last. A ship or a wing with no name takes one as in a new game, and every name read is the country's from then on (section 3, *Names*); a unit with no name keeps none. Each brigade takes what the file gives, held to its ceiling as it stands now; **experience the file does not give is not filled in**, and a unit with no `leader` line has no leader, where a new game fills both [exe]. `reversing/findings/FINDINGS-scriptgaps.md`, section 6.

**A land unit inside a fleet's block is aboard it** [exe, the same `CCountry::LoadKey`] - built: such a file
is read as a save's country block is, so it is a passenger as a save's is (`savegame.md`, section 5; `transport.md`,
section 14) - put at the top of the country's units after the file's own, in the order the blocks closed, since a file
names no superior, and on its fleet's list of passengers, staging nowhere. Under a land unit a fleet stays that unit's
own and carries what is written in it. **A unit's `path`, `movement_progress` and `previous` are kept**, as a save's are.
Together they are how a file lands an invasion: BlackICE's 25 files of one - Weserübung's `GER_landing_norway.txt`,
Japan's five `jap_phi_invasion_option` files, America's twelve of D-Day, Dragoon, Husky and others - put each division
aboard at sea with the coast for its path and `movement_progress = 300`, past the 24 of a landing, so it comes ashore at
the first hour as any landing does (`transport.md`, section 8), and a cut-off fleet's passengers wait aboard. Before that was built
the passengers were the fleet's children in the order of battle, never aboard, and their way was dropped: Weserübung's
divisions stood on the sea between Norway and Denmark with no fleet to the end of the game, the fleets having sailed
without them, and the AI took them into its armies there. **13 more of BlackICE's files write their divisions in a sea
aboard nothing** - Seelöwe's three waves, Torch, Husky, the Italian campaign's two, the Dutch East Indies' two and
Britain's four of D-Day - with the same way and progress; a land unit needs no fleet to come ashore (`transport.md`,
section 5), so they land too, where before that they stood on the water. None of the base game's or BlackICE's start
files puts a unit aboard or gives one a way. *Mod-able*: all of it, in the file.

**A `military_construction` in such a file** - built, read in `FINDINGS-scriptgaps.md`, section 6, and
`FINDINGS-buildqueue.md`, sections 1 and 10 - goes **on the end of the country's build queue as the file gives it** [exe]:
its `cost`, `duration` and `progress` are kept as written, since the pricing a new game gives its lines
(`buildqueue.md`, section 5) is the entering's and a game under way does not run it again; a line of reserves keeps a
factor of 1 unless the file gives one, as a new game's does; it builds one unit whatever its `size`; it takes its numbers
in the file's order among the units - one for the line, one for its unit, two passed over, one a brigade; and **a
brigade's `historical_model` is turned into its model as it is read**, the same list a new game makes of it, a technology
the model leaves out taking no place. Neither of the base game's two files has one; **834 of BlackICE's 4,396 order of
battle files** do, the Soviet tank brigades of `Tank_Corps_1_1943_Feb_build.txt` among them.

**A line's `country` is who it is for** [exe], in a new game's reading and a game's alike: the line starts as the
country's whose queue it goes on, and the key names another - so **its brigades read after the key take that country's
models**, a brigade before it the queue's (`FINDINGS-buildqueue.md`, section 10), and the line is **priced at that
country's levels and delivered to it** - the unit among its units to place, the practical its - while the queue's
country pays for it, as the original's test of a line and its delivery read the line's own country (`buildqueue.md`, section 1).
A tag no country of the game has is reported and the line stays the queue's. **A line's `builder`** [exe] is kept too:
where it is not the line's country, each brigade the line delivers takes it, and is named from that
country's model files until its owner first pays for a whole level of its equipment - a licence's way. Every line of the base game's, Their
Finest Hour's and BlackICE's files has the key; Their Finest Hour's `USA_TheTideHasTurned.txt` names Britain on five,
the carriers' air groups of "1. Intrepid" and the rest, which America then builds for Britain. Before that was built
the line was the queue's in everything.

**A `building_construction` and a `convoy_construction` in such a file** - built - go on the end of the queue
the same way [exe]: the original reads the file through its country's own save keys (`CCountry::LoadKey`,
`reversing/findings/FINDINGS-effecttext.md`, "What load_oob actually does"), so a building's and a convoy's line are as
good there as a unit's, read as a save's are (`savegame.md`, section 5). A building's line names its building by its
place in `common/buildings.txt` counted from one, and is built at its `location`; a convoy's second `status`, `yes`,
makes it escorts. Cost, duration and progress are the file's. **85 of BlackICE's order of battle files** have one,
every one loaded by an event, none a start file: event 95584's `GER_Peenemuende.txt` puts Peenemünde's
`rocket_test` (building 24) in Wolgast. Before that was built both were passed over without a word, and the event's option queued
nothing. *Ours*: each takes one number; how many the original's line takes was not read. *Mod-able*: every figure, in
the file.

**A `unit_deployment` in such a file** - built - is a finished unit put on the country's list of units
waiting to be placed, the deploy menu's [exe, the same `CCountry::LoadKey`]. 13 of BlackICE's files have 179 of them -
the `AI_CAG_buildup` air groups among them, each loaded by an event - written in a save's own form: `{ id type }`
numbers and a wing's technologies as `technology = { level progress }`. So they are read by the save's unit reader
(`savegame.md`, section 5): a technology the brigade's type has not got is listed in the validation log, as 2,834 of
BlackICE's are. *Ours*: their numbers are the next after the game's last, in the order the reader meets them, the same
pair the same number through the whole file, where the original keeps the file's pairs, which may be a live unit's own
(`docs/compatibility.md`, entry 50). **11 of the 13 files write one block over and over
with the same pairs**: the seven `AI_CAG_buildup` files twenty times each (nineteen for 1940's), which Britain's,
America's and Japan's events load one a year from 1939; three of the Republic's `SPR_reinforcements` six times; and the
Nationalists' `SPA_reinforcements_4` eight. **With the pairs numbered once for the whole file** a
file's twenty air groups are twenty units under one number, with one wing number among them, as in the original they
are under the file's own: a command naming one -
attach, merge, split, rename - finds the first of them, and the playthrough record and the Wiki take the twenty for one
unit - in BlackICE's game to 1960, 14 numbers of "2nd CAG"s, up to 20 units each, and 22.6 million of the record's rows,
four in ten. **An enhanced game's fix `oob_block_numbers` gives each block numbers of its own** - the same pair met
again in a later block is a new unit's (`CSaveIds.NextBlock`; built for every game at first, and made the enhanced
mode's on the user's word, before it landed: `docs/enhanced.md`, *What is built*). A save written
without it is loaded as it is, the shared numbers with it, and so is its record, whose rows
of those numbers cannot be shared out among the units again (`playthrough.md`, section 5).

A block such a file holds that nothing reads is listed in the validation log with the file's name (`logs.md`, section 4),
where the original drops it.

### load_oob_openhoi

**An enhanced game's own effect, by the user's word: `load_oob` with a say in where the units stand.** BlackICE's events
form Soviet divisions in Moscow by the date, a Moscow surrounded by the enemy too, which then holds for good. The effect
that loads the file says where its units go instead [mod]:

```
load_oob_openhoi = {
	file = SOV/Artillery_Divisions_2-13_1942_Dec.txt
	relocate = {
		from = any
		trigger = { OR = { openhoi_days_sieged = 1 openhoi_days_encircled = 1 controller = { not = { tag = this } } } }
		to = 6708
		to = { province = 8211 trigger = { controller = { faction = comintern } } }
	}
}
```

`file` is `load_oob`'s. `relocate` may be left out, and then the effect does what `load_oob` does, or be given several
times (`COobPlaces`):

- **`from`** is a province's number, or `any`, every province the file puts units in; several may be given. Either takes a
  province whoever holds it.
- **`trigger`** is asked of the province, so `controller = { ... }` asks its holder; THIS and FROM are the effect's own, so
  `controller = { not = { tag = this } }` is a province somebody else holds. A file that means to put units in an enemy's
  province leaves that line out. Without a trigger the block always holds.
- **The first block that takes a province settles it**, whether or not one of its places can be used.
- **`to`** is where the units go, the first that can be used in the order written. As a number it has to be the
  country's own to hold, and neither sieged nor encircled (`events.md`, section 8.2). As a block with a `trigger`, that
  trigger is asked of it in place of this. An air unit needs an air base there either way. **With none to be used the units
  stand where the file puts them.**

A province is asked once a file, for land units and for air units apart, so that units of one province stay together;
a headquarters and the units under it are each asked for the province they stand in. **Not moved**: a fleet, a unit aboard
one or aboard aeroplanes, those aeroplanes, a unit with a `path` - an invasion on its way ashore - and the lines a file adds
to the build queue. The effect's tooltip names the provinces the units would come to stand in at that moment
(`scripttext.md`). A block without its `file`, `from` or `to`, a file that is not there and a province that does not exist are
each reported in the validation log. Outside the enhanced mode the effect does nothing.

**The original misreads a file that holds it**: it does not step over a block it does not know, so a mod that uses the
effect in its events is for this engine alone.


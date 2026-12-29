# What an effect does

How the original runs the effects of its events and decisions: in what order, in which scope, how a
block picks its members, and what each keyword and name changes. `script.md` is how effects are
read and `triggers.md` how a condition is answered, the scope with it; **this is what an effect
does**. When an event fires and a decision is taken is the next piece.

Sources: `reversing/findings/FINDINGS-effectrun.md` (every effect's run),
`reversing/findings/FINDINGS-effects.md` (the slot map, the context, the flags, the scales, the
first few effects) and `reversing/findings/FINDINGS-effectgrammar.md` (the value forms). Nothing here
was tried in a running game.

**The rule for what the simulation does not hold** is the one conditions follow (`triggers.md`, the
top): an effect that changes something nothing here keeps does nothing and is **reported as
unbuilt**, and nothing stands in for the system that will own it. Section 8 lists them.

## 1. A block of effects

An option's, an `immediate` block's or a decision's effects run **in the order written**, each in
the scope the block was given. An effect's second argument in the original - nought or an option's
number - is read by nothing, so it is not kept.

- **A scope** (`GER = { }`, `owner = { }`, a province's number and the rest of `triggers.md`'s
  section 2) runs its effects in a copy of the scope it names. **One that cannot be made does
  nothing, and the effects after it run** - where the same block as a condition would be false.
- **A key that is no scope**, `limit` the plainest, is a block whose effects never run; **the
  effects beside it run unconditionally** (`script.md`, section 6).
- **Values**: a whole number is cut at reading and kept in thousandths - `money = 2.5` is 2; a number
  is kept to three places. **`this` and `from` are read by almost nothing** (section 7): written as
  the value of any other effect, they are nought.

## 2. Blocks that pick their members

Each takes a `limit`, every one written joined into one `and`; no `limit` is every member. It is
asked in the member's scope - the province or country put in, the rest kept.

| keyword | members, in order | puts in | `limit` | empty |
| --- | --- | --- | --- | --- |
| `any_owned` | the provinces the country owns | the province; the country kept | each, before its effects | nothing |
| `any_controlled` | the provinces it controls | the province | each | nothing |
| `any_country` | **every country declared, those that own nothing included**, but itself | the country; **the province kept** | each - its own country's asked too, then skipped | - |
| `any_neighbor_country` | its neighbours (`triggers.md`, section 6) | the country; the province kept | each | nothing |
| `any_neighbor_province` | the province's neighbours **that have an owner**, in the order of its edges | the province | each | nothing |
| a region's name | the region's provinces in its file's order, **anyone's** | the province | each | nothing |
| `any_nearby_province` | the provinces **controlled by the province's controller** within `distance` - the province itself among them | the province | each, after the distance | nothing |
| `random_country` | every **other country that owns a province** | the country; the province kept | all, before the draw | **no draw** |
| `random_owned` | the provinces the country owns | the province | all, before the draw | no draw |
| `random_neighbor_province` | the neighbours with an owner | the province | all, before the draw | no draw |
| `random_empty_neighbor_province` | the neighbours that are land and have no owner | the province | all, before the draw | no draw |

**`distance`** is in the game's kilometres, four to a map pixel: a province is near where
`16 x (dx^2 + dy^2) <= distance^2`, `dx` and `dy` between the two provinces' centres in pixels, `dx`
taken the short way round the world.

**The draw** of the `random_*` forms is `triggers.md`'s, section 2: two steps of the scope's state,
the product of their outputs, the remainder over the count of those the `limit` let through.

**`random = { chance = N }`** draws the same way, `% 100`, and runs its effects where the roll is
under the whole number N - **advancing the state whether it runs or not**. **`random_list = { 10 = {
} 30 = { } }`** draws over the sum of the weights and runs the first entry whose running sum the
roll does not exceed: the first entry has one chance more than its weight and the last one fewer, and
a first entry weighing nothing still runs on a roll of nought. A sum of nought or less runs nothing.

**Which state a block advances**, which decides what every later roll is:

- `any_owned` and `any_controlled` give **each member a fresh copy of the scope**: a `random`
  inside rolls the same number in every province, and nothing comes back.
- `any_country`, `any_neighbor_country`, `any_neighbor_province`, a region and `any_nearby_province`
  make one copy for all their members: a draw inside one member carries on into the next, and the
  scope outside is not moved.
- the `random_*` forms move the scope outside by their one draw, when there is something to draw
  from; what their effects draw stays in the member's copy.
- a scope block runs its effects in a copy - but naming `ally` or `local_enemy` draws on the scope
  outside (`triggers.md`, section 2).
- `random` and `random_list` draw on the scope they are in.

**A member taken away by its own effects** - `secede_province` inside `any_owned` - does not stop
the walk: the members are fixed before the first runs. *Ours*: the original reads each next member
before running the current one, and a member added at the end during the walk would be visited; here
the set is taken whole at the start.

## 3. Flags and variables

**A flag** is a name a country, a province or the game holds, set or cleared. `set_country_flag`,
`set_province_flag` and `set_global_flag` set it, making it where it is missing; the `clr_` three
clear it and **do nothing for a flag that is not there**. A cleared flag is kept, unset, so
`has_country_flag` answers only for one that is set. **Names are matched without case.** A province
flag in a country's scope is province 0's.

**A variable** is a number a country holds by name, in thousandths, names matched without case.
`set_variable = { which = X value = N }` sets it, `change_variable` adds to it - each making it at
nought where missing - and **neither does anything in a scope with no country**.
`check_variable = { which = X value = N }` holds where X is **at least** N; asking for a variable that
is not there **makes it, at nought**, and answers whether nought is at least N. A mod's Lua reads the same variables with
`country:GetVariables():GetVariable(name)` and sets them with the command `CSetVariableCommand` (`lua.md`, section 4.4).

*Ours*: **asked by the AI's scripts running side by side** - the foreign minister's decisions, `IsPotential` and
`IsAllowed` (`foreignminister.md`), on the eight workers (`CAiWorkers`) - a missing variable reads nought as ever but is
made only once every run is over, run by run in the runs' order (`CGameState.VariablesAsked`): the runs may only read
the game. So what is made is the same, and in the same order on every machine. At first the workers made it as
they asked, and two of them making one country's variables at once - a decision of one country asking another's, as
BlackICE's do - broke that country's table: a BlackICE game loaded and run on threw on its next reading of it. Found
from revolt risk that stopped moving after a load, BlackICE's being its countries' triggered modifiers, which ask those
variables every day. `SideBySideVariablesTests`, its control the old making, which throws as the game did.

### 3.1 Ours: the enhanced mode's gate

**`has_global_flag = openhoi_enhanced` holds in an enhanced game** whatever the game's flags are (`CEnhancedGate`,
the user's choice of a global flag). It is the gate a mod's script puts beside a condition the original
does not know: the original drops such a condition, a dropped condition is an absent one and an `AND` of it alone
holds, so

    AND = { has_global_flag = openhoi_enhanced  new_condition = yes }

is false on the original - its `has_global_flag` holds only for a flag there and set
(`reversing/findings/FINDINGS-triggerleaves.md`), and nothing there sets this one - and asks the new condition here.

- **Nothing is stored.** The flag is not among the game's, so a save, the hash and the Global Flags page are as
  before, and a `clr_global_flag` of it does not shut the gate.
- **A faithful game answers by its flags**, as the original does: a mod that sets the flag itself makes it hold there,
  and on the original - which is why a mod must never set it.
- **The name is matched without case**, as every flag's.
- A decision's or an event's requirement lists it as any global flag, "Have the global flag 'openhoi_enhanced'".

## 4. A country's figures and goods

| effect | changes | how |
| --- | --- | --- |
| `dissent` | its dissent | += v, never below nought, no upper bound |
| `national_unity` | its national unity | += v x (1 + its `national_unity_effect`), held between 1 and 100. A value of nought does nothing |
| `manpower` | **the country's** manpower | += v, never below nought |
| `officer_pool` | its officers | += v where v is not nought, never below nought |
| `capital` | **its declared and its acting capital**, both, to province v | no test of who owns it; a province past the map's last is nought. Nothing moves the stockpile: it is the new capital's pool from now |
| `money`, `supplies`, `fuel` | **in a province's scope, that province's pool**; otherwise the country's stockpile | += v, no bound |
| `crude_oil`, `metal`, `energy`, `rare_materials` | **in a province's scope, what the province can yield** (`max_producing`) - not goods; otherwise the stockpile | += v, no bound |
| `<technology> = N` | **one step of research** on it, as though N leadership had been given - at most one level, its effects applied when one is reached | the progress carried as research's own is |
| `practical = { technology_group = G value = N }` | its ability in G, practical or theory | its own = **the higher of its own and the level of the country sharing G with it**, where one does (`aid.md`, section 2), + N, held between nought and `MAX_TECH_ABILITY` - so a sharer's level is taken over and added to (`reversing/findings/FINDINGS-script.md`, "What Execute does"); **its effects inside are never run** |
| `<position> = id` | puts the minister of that id in the post, where he was declared for it and the post's holder has another id | no test of whether the post may be changed or whether he holds another |
| `kill_leader = id` | takes the leader of that id out of service where he is the country's, and off the unit he commands, if any | no cost in organisation; he stays among the country's leaders |
| `leave_alliance = X` | ends the alliance between it and X | a faction is not touched |
| `guarantee = X` | it guarantees X, from now; nothing where it already does, and one X gives it is ended - the original leaves it with nothing pointing at it | **none of these six costs influence, moves relation or threat, or raises a message** (`reversing/findings/FINDINGS-effectrun.md`, section 2.2; `agreements.md` for the offers that do) |
| `end_guarantee = X` | ends its guarantee of X | only where it is the guarantor |
| `non_aggression_pact = X` | a pact between it and X, from now, where there is none | |
| `end_non_aggression_pact = X` | ends the pact between them | either side may |
| `military_access = X` | **it may pass through X's land** - one way | the direction *inferred* in the fact base; it is the byte the access offer sets for the asker |
| `end_military_access = X` | it may no longer | |
| `end_war = X` | **X - not the country - and every country X is overlord of leave the war the two are in** | the country stays in; nothing is settled |

**The stockpile** is the pool of the capital (`stockpile.md`, section 1). Every value is whole but
`dissent`, `manpower`, `officer_pool` and `practical`'s.

*Ours*: a war whose one side is left empty by `end_war` stays in the list with nobody on that side;
what the original's removal does then was not read.

## 5. A province's things

| effect | changes | how |
| --- | --- | --- |
| `change_manpower` | **the province's** manpower | += v, never below nought |
| `leadership` | **the province's** leadership | += v, never below nought |
| `<building> = N` | the level built | += N, and **all of it working** - a bombed building is repaired. No cap at the building's most, no floor: twenty off three levels is seventeen below nought, built and working, held and saved so (*seen*: the original's saves hold a `land_fort` at `-2.000 -2.000` and BlackICE's a `weather_fort` at `-6.000 -6.000`). Nothing happens where nothing is built and N is nought or less. **An enhanced game's fix `building_effect_floor`**: what comes out below nought is nought (`docs/enhanced.md`). A naval base where the province has no port is refused |
| `strategic_resource = R` | the province's resource | `none` takes it away |
| `change_province_name = "X"` | the province's name, written exactly | **Gone after a load** [exe]: the original's loader takes a province's `name` and its save writes none, so the localisation's is back. **An enhanced game's fix `saved_province_names`**: the save keeps it (`savegame.md`, section 38) |
| `add_core = X` | a core | **a number: that province becomes a core of the scope's country**; a tag or `this` (by owner): the scope's province becomes a core of that country; `from`: **FROM's province** becomes a core of the scope's country. Nothing for a country that is none or a core already there; added at the end of the province's list |
| `remove_core = X` | the same, taken away | nothing where the core is not there |
| `change_controller = X` | X controls the province | nothing where X already does, or **where the province has no owner** |
| `secede_province = X` | X owns and controls the province | where the scope's country controls it and X owns it, it goes back to X; then, where the scope's country owns it, it goes to X. Anything else: nothing |
| `revolt_risk = N` | the province's revolt risk | += N, never below nought (`revolt.md`, section 5) |
| `<rebel type> = N`, `create_revolt = N` | a rising | of the province's manpower times N brigades; the second of the type it chooses, in a real area only (`rebels.md`, section 8) |

`REB` in `add_core`, `remove_core` and `secede_province` - and in `is_core` - is the country the scope's rebel faction
would free, none for a type that defects; only a rebels' siege has a faction in its scope, and elsewhere `REB` is the
rebels' tag itself (`rebels.md`, section 10).

None but the building asks whether there is a province: in a country's scope the others change
province 0, the map's empty entry, as the original does - which has no owner, so a change of owner or
controller there does nothing.

**When a province changes owner** the new owner controls it too; **every modifier an event gave it
is taken away**; the old owner, owning nothing now, leaves its faction; and its nationalism is set
(`occupation.md`, section 5). **When it changes controller** it does what the original's controller setter does
besides, as a battle's capture does (`war.md`, section 11; `CProvinceHands.SetController` with its consequences) -
damage to buildings an enemy takes, plunder of a capital, the province's radar, aircraft and ships an enemy based there
sent elsewhere, and the occupation policy.

## 6. Modifiers an event gives

`add_country_modifier = { name = M duration = D }` gives the country `M` for D days - **unless it
already has M, when nothing happens: no second copy, no longer time**. `add_province_modifier` is the
same on the province. `remove_country_modifier = M` and `remove_province_modifier = M` take every
copy away. M is a block of `common/event_modifiers.txt` or `common/static_modifiers.txt`; a name in
neither does nothing. **M is matched case and all**, as the database the effect looks it up in matches a
name on its bytes - its length and each byte, after a hash of them (`reversing/findings/FINDINGS-effects.md`,
`add_country_modifier`; the lookup's record, by the trait database's name, `reversing/findings/FINDINGS-leadertooltips.md`,
section 5). *Inferred* that the static modifiers' database is the same lookup, from the effects reading naming it so and
from BlackICE: its difficulty events give `VERY_EASY_PLAYER`, `EASY_AI` and the rest from its event modifiers, where its
static modifiers have the game's own `very_easy_player` and `easy_ai` - two modifiers each. At first a name was
matched here without case, and the static modifier, first in the table, was given in the event's place.

**A modifier lasts to now plus 24 x D hours. A negative D lasts for ever**: the original keeps the
day of the year and makes it year 1, which the rebuild never takes away. A country's are added at
step 13 of its modifier (`modifiers.md`, section 4), a province's at step 12, and **neither shows until
that modifier is rebuilt**: the country's daily, a province's when it is given one. One whose time
has passed is dropped at the rebuild and nowhere else - read whole
(`reversing/findings/FINDINGS-occupation.md` A.7, step 12) - so **a province's outlives its end until the
province is next made again**, at the month at the latest (`modifiers.md`, section 3).
`has_country_modifier` and `has_province_modifier` answer whether it is held, its time not looked at.

## 7. `this` and `from`

Of the effects built, **only `add_core` and `remove_core`** read `this` and `from`, and
`leave_alliance`, `end_war`, `change_controller` and `secede_province` name a country with them -
THIS the root's country or, where it has none, the owner of its province; FROM the root's FROM
country or the owner of its FROM province (`secede_province`'s FROM: the scope's FROM country,
nothing else). **Everywhere else `this` and `from` are nought**: `capital = this` makes province 0 the
capital, `manpower = from` adds nothing.

## 8. What does nothing and is reported

The government, the parties and the ministers - `government`, `coup_by`, `do_election`, `remove_minister`,
`organisation`, `popularity`, an ideology's block - run, and `national_unity` changes it as the day
does: `politics.md`, section 8. `modify_spies` runs and adds nothing: the original adds a count it
never reads from the file (`espionage.md`, section 13).

**Unbuilt - what the simulation does not hold yet:**

| waits for | effects |
| --- | --- |
| the event pass | nothing: `country_event` is built (section 9) and `province_event` too (`nukes.md`, section 5) |
| diplomacy | the war and pact effects run (`war.md`, `agreements.md`), `release` (`rebels.md`, section 8), `split_troops` (section 9) |
| the fog of war's switch | `remove_fow` |
| the AI | `add_ai_strategy`, `fixed_ai_strategy` |
| units an event gives or takes | `add_division` - nothing in Their Finest Hour or BlackICE uses it, and the strength its brigade starts at is not read through (`reversing/findings/FINDINGS-effectrun.md`, section 3.11). `remove_brigade` is built (section 9), `load_oob` is `units.md`'s - its `military_construction` lines too - and a unit type's name is built (section 9) |

`create_alliance`, `release_vassal`, `surrender_inherit` and `undeclared_war` are built (`reversing/findings/FINDINGS-scriptgaps.md`), `surrender_inherit`'s surrender mode and `release_vassal = REB` too (`war.md`, section 13; `rebels.md`, section 12).

*Ours*: where the original faults - `strategic_resource` with a name no resource has, `organisation`
on a country with no ruling party - nothing happens, and the first is reported when read.

## 9. Another event, troops handed over, a brigade given

Built after the headless run found the event chains they break (`headless.md`, section 4); read in
`FINDINGS-effectrun.md`, sections 1.8, 1.12 and 3.6.

**`country_event = N`** fires event N at once for the scope's country, **where N's own trigger holds** - one whose
trigger is false, or an id no event has, does nothing. It is fired in a fresh scope: the scope's country, **FROM the
root's country** (THIS) - or, where the root has none, the root's province as FROM's - and a state of chance seeded
with two steps of the scope's own, their product's thirty low bits, which the scope keeps having taken. The firing is
the daily pass's own (`events.md`, section 6): a country nobody plays has its answer posted for the next turn of the
queue, a person's event is opened. Nothing delays it: there is no `days`.

**`split_troops = F`** - THIS hands units and manpower to the scope's country:

    the share      F, in thousandths; the roll's bound is F x 100, whole
    the budget     F of THIS's brigades, counted over all its units, in thousandths of one
    for each of THIS's units, in its list's order, every level:
        skipped    aboard a fleet or a plane; a fleet with units under it; a fleet or an air unit carrying anything;
                   in a battle; a theatre
        the budget spent              -> no more go, whatever the roll
        a roll of the scope's chance under F of a hundred -> it goes:
            the units under it leave it; its brigades' officers go with it, each brigade's `officers` times THIS's
            officer ratio; its leader stays behind; it leaves its place and joins the scope's country's list; the
            budget loses its brigades
            a land unit then steps into the first province beside it, in the map's order, that either side holds and
            where no unit of another country stands - with none, it stays; the step takes nothing
            where anyone is left in the province it stepped out of, it is sent straight back there: a march, posted
    after:         F of THIS's manpower goes over, neither side below nought

So a share is a share of chances, not of units: each unit goes on its roll until the brigades' budget runs out. The
original keeps a second budget for land units alone, charged only by them; it never runs out first, so it is not kept
here. The march back is posted where "this machine may post commands" - the original's session flag, set in single
player and on a multiplayer host - which a game here always may. So a unit is seen in a neighbouring province only
where nobody was left behind: the "random adjacent province, under unknown circumstances" the BlackICE docs record.
*Ours*: THIS's officers are floored at nought, as a country's officers always are; how the original moves them
is not read.

**A unit type's name** - `infantry_brigade = 1234`, `= this`, `= from` or `= current` - gives the scope's country a
brigade of that type in that province (THIS's province, THIS's FROM province, or the scope's own - **given then to
whoever holds it**):

    a headquarters brigade                   -> a unit of its own
    otherwise: the country's unit in the province of the type's arm with fewer than four brigades, whose first is no
               headquarters - the emptiest, the first of equals; none -> a unit of its own
    the brigade: named as a new one is, at half its strength and half its organisation, every technology at nought

A unit of its own is a division, a fleet or an air unit by the arm, named as a new one is, based in the province where
it is a fleet or an air unit. Then a battle is looked for where it stands. That the brigade has **no technology** is
an account of the original: "The original spawns it with 0 techs."

**The Spanish Civil War, and what the AI does for it.** Event 2001 declares the war before it splits the troops, so
the giver's units standing in the land just given take it at the declaration (`war.md`, section 5, step 13). In the
original that does not end the war, by an account of it from play: **its AI has moved the Republic's
units to the border with Portugal by then, so the Nationalists' victory points stand empty**, and the Nationalists get
units of their own in their capital. With no AI the divisions stood where the history put them, the Nationalists
held none of their victory points, and they capitulated the next midnight (`headless.md`, section 4). Nothing to mend
in the effects: since the military AI's third piece the war goes on here too once it fires (`headless.md`,
sections 4 and 6).

**`remove_brigade = "name"`** - built (`reversing/findings/FINDINGS-effectrun.md`, sections 3.6 and 3.11;
`FINDINGS-effects.md`, section 5; `FINDINGS-negatives.md`, section 8) - takes a brigade, ship or wing out of the scope's
country by its **name**, never its type:

    the walk      the country's units in the order the original keeps them (CCountry.UnitsInOrder), every level, and
                  each unit's brigades in theirs; the first whose name is the text, case and all, and no further
    others in its unit  it is taken out at once and disposed of: a ship goes on the list of the sunk (so it counts
                  for total_of_ours_sunk) with its air groups let go to the nearest air base of theirs; a brigade or
                  a wing is gone
    its unit's only one  it stays, and the unit's number is queued; at the very end of the hour, after the AI's
                  pass, every queued unit still in the game is taken out of it, in the order queued
    taking a unit out   the original's RemoveUnit with its flags 0 and 1: its country - the lender's for a unit on
                  loan - loses officers = its brigades' officers x (their strength x 1000 / their most, cut to whole
                  thousandths) / 1000 x the officer ratio, never below nought, and the same for whatever it carries,
                  which goes with it; what it commanded is left at the top of the order of battle with nobody above
                  it - a theatre's marked orphans for the next headquarters - and not handed to its superior

`brigade_exist` walks the same way, so the last brigade of a unit still answers yes for the rest of the hour, and a
second line of the same name the same hour finds it again and queues its unit twice - the end of the hour passes over
a number whose unit is gone. Nothing gives back the men or the officers of a brigade taken from a unit of several
(*confirmed*: the arm holds no such call). **The queue is not saved**, as the original's is not: a unit queued by a
command run between two hours - a player's answer to an event - is still in the game after a load
(`docs/enhanced.md`, *A whole game's replay*). *Ours*: an enhanced game's save keeps it (`savegame.md`, section 34).

*Measured* on BlackICE (`OpenHOI3.SaveCheck modsurvey`), 6,919 uses before, none unbuilt after. **Fifteen of its
lines can never match**, differing from a declared name by case alone - fourteen `Kampfgruppe ...` in
`events/KampfGruppen.txt` for `KampfGruppe ...`, and `Thomas Mcguire` in `events/battlecommanders.txt` - and 963
names match no declared brigade at all, most in `events/SpanishCivilWar.txt` (`FINDINGS-negatives.md`, section 8).
They do nothing in the original too, and nothing here; they are the mod's.

## 10. An enhanced game's own effects

*Ours*, all of it (`COwnEffectKeywords` reads them, `docs/enhanced.md`, *Script*): the files of an enhanced game may use
these beside the original's 91, and in any other game each is an unknown key and reported as one. The original
does not step over a block it does not know there, so **a file that uses them is for this engine alone**. Every figure is
*mod-able*, being the effect's own; what each rule below says of limits and rounding is the engine's.

A key an effect does nothing without is asked for as the files are read, and so is a name - a building, a unit type, a
technology, a law, a trait, a good - that is none. What each says of itself in a tooltip is the mod's to word
(`scripttext.md`, section 4).

### 10.1 The flow of a script

    if = { limit = { conditions } effects else = { effects } }
    country_event = { id = N days = D }       province_event the same

`if` asks its `limit` in the scope it stands in and runs its effects there, or its `else`'s. The limit is asked as the
effect is reached, so it sees what the effects before it did. It draws nothing of its own. An `else` stands inside its
`if`; an `if` inside an `else` is the way to a third case. An `if` with no `limit` always does its effects, and is
reported.

An event with `days` comes that many days on, to the hour: `events.md`, section 14. Without them the block is the
plain `country_event = N`.

### 10.2 Variables

Wherever a figure is marked **v** it may be the name of a variable of the scope's country instead of a number, read as the
effect runs; one never set is nought. A name that no effect in any file sets is reported, though the mod's Lua may set it.

**`FROM.name` is that variable of FROM's country, `THIS.name` of the country the script started in**, `from.` and `this.`
too: `set_variable = { which = bought_from value = FROM.country_number }`. Of no country it is nought. Neither is reported
where no effect sets it, since it may be the mod's Lua that does.

    set_variable       = { which = X value = v }      the original's, its value a variable too
    change_variable    = { which = X value = v }      the same: X and v added
    multiply_variable  = { which = X value = v }
    cap_variable       = { which = X min = v max = v }     either or both; the least first, then the most
    count_buildings    = { which = X building = B limit = { conditions } }

`count_buildings` sets X to the whole levels **built** of B, damaged or not, in the provinces the country controls that the
limit lets through, each asked with that province in scope. Products are cut to the thousandth as everywhere
(`numbers.md`).

### 10.3 Damage

    damage_building  = { building = B or all  damage = N or share = S }       a province's scope
    damage_units     = { strength = S organisation = S }                      a province's scope
    damage_stockpile = { resource = R or all  share = S }                     a country's scope

A **building** loses working levels and stays built, so the day's repair brings it back (`bombing.md`, section 11). `damage`
is levels and `share` a share of what is *built*; it stops at nought. `all` is every building that is repaired; one whose
file says `repair = no` is hit only by name, and nothing brings it back. The province's modifier is made again at once.

**Units**: everything standing in the province, whoever's it is, loses a share of its *full* strength and of its full
organisation, settled as a nuclear bomb's damage is (`nukes.md`): a land unit worn too thin shatters, a ship with next to
nothing left sinks, men and officers are lost by the rules of any loss. An air unit is hit only at its own base - one over
the province flying from elsewhere is not. A battle goes on with what is left.

**Stockpile**: a share of one good or all seven off the country's own pool, wherever its capital keeps it; one at nothing
is left alone. `supplies`, `fuel`, `money`, `crude_oil`, `metal`, `energy`, `rare_materials`. In an event of
`on_nuke_dropped` THIS is the bomber's country and FROM the target's controller, so the country hit is `from = { damage_stockpile = { ... } }`.

### 10.4 Units and brigades, by name

    remove_unit     = "name"
    convert_brigade = { name = "name" type = T new_name = "name" strength = S organisation = S }
    upgrade_brigade = { name = "name" type = T new_name = "name" progress = S }

A name is matched whole, case and all, the first of it in the order `remove_brigade` walks (section 9). **A unit or brigade
a player has renamed is not found, and one moved to another unit goes with the unit it is in now**: a known gap, decided so.

`remove_unit` takes the unit out at the hour's end, by the queue of section 9, with its brigades and whatever it carries.
What it commanded is left with nobody above it.

`convert_brigade` makes the brigade another type where it stands, at once and for nothing: the same brigade, in the same
unit, with its experience. Of the new type's technologies it keeps the level it had of each the old type has too, and takes
its country's level of the rest. Its strength and organisation are the same shares of the new most as they were of the old.
**`strength` gives it another share of its full strength**, 0 to 1, instead of the one it had; a reserve's full strength is what
its law leaves it. No men are taken from the pool or given back. **`organisation` likewise**, of the most it
may have as it stands, with its country's officers and modifiers and its commander counted (`organisation.md`, section 2). One
already of the type takes both too.
Its place in the unit follows the new type's `priority`. A ship converted to a type with no room for its air groups lets
them go to the nearest base. Nothing is asked about whether the type is unlocked.

`upgrade_brigade` begins the change a player orders (`upgrades.md`, section 2) - at its price, with its men - and **asks none
of its questions**: not whether the old type may become the new one, whether the unit is fighting, or where it is. So a
brigade can leave the line in the middle of a battle; a unit it was the last of is out of the battle. `progress` is the
share of the work already done, 0 to 1. The new brigade comes back **at full strength and with no organisation**, whatever the
old one had (`upgrades.md`, section 4).

Both keep the brigade to its arm: one of land stays of land, a ship a ship, a wing a wing; any other type does nothing.
`new_name` may be left out.

### 10.5 Leaders

    add_leader_trait    = { leader = number/all trait = T }
    remove_leader_trait = { leader = number/all trait = T }
    change_leader_skill = { leader = number/all value = N }

The leader is named by his number, as `kill_leader` names one, and has to be **in the scope country's service**: one not yet
come into it is not found, and nothing happens. **With `include_inactive = yes`** in the block any leader of the country's is
found, in service or not - one whose day has not come has the change when it does, and is not put in service by it; one
`kill_leader` took is changed too, and stays gone. Another country's leader is never found.

**`leader = all`** is every leader of the scope country's in service, and with `include_inactive = yes` every one it has. A
trait given to all goes only to the kinds of leader its `allowed_leader` in `common/traits.txt` names, so an admiral does not
become a panzer leader; one named by his number is given it whatever he is, as a file or the original's script gives it.

A trait he has is not given twice. Skill stays between 0 and 12, and his
experience is put at the new skill's floor where it was below it, or where he lost skill - else the next battle would give the
old skill back. A trait taken, and whatever was
changed of a leader not in service, stay so over a load (`savegame.md`, section 34).

### 10.6 Technologies, laws, bombs and convoys

    set_technology = { name = T level = v }
    change_law     = L
    add_nukes      = N
    add_convoys    = { transports = N escorts = N }

`set_technology` puts the level where it says, up or down, between nought and the technology's highest, and asks nothing of
its year or its requirements. Work done on the next level is lost, and it leaves the research queue where none is left. A
brigade in the field takes the level as it takes any its country has reached, and never goes back with it.

`change_law` puts the law in force in its group with nothing paid and nothing told; its `allow` is not asked. **A law
the country may not have can be taken back by the diplomacy step that takes back a war's laws** (`politics.md`).

`add_nukes` and `add_convoys` may take away too, and stop at nought.

## Not established

- What the original's war does when `end_war` leaves a side empty.
- Where a province's modifiers expire.

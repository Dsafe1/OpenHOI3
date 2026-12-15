# A land battle

What starts a battle between land units, who stands on its front, what an hour of it does,
what ends it, and what it leaves behind. It was built in pieces: first **a battle exists** -
units meet, wear each other down, one side gives way, and the ground changes hands - and
then **what an hour's circumstances make of a unit's attack and defence**: the ground, a
river, a fort, the night, the weather, experience, being dug in, crowding (section 4). The
third piece put the battle **on screen** - its marker on the map and its window, which are in
`combatview.md` - and with it came **the two sides' tactics** (section 11), which the window
shows and which nothing picked before. **Leaders came into it on 2026-10-11**: a unit's leader's
bonus and every trait in the hour's figures, the theatre commander in crowding, a defender's
leader in the order of its front, a corps commander in the reserves, a leader in shattering
and a side's leader in its tactic (`reversing/findings/FINDINGS-battleleaders.md`; who commands
what, and how far, is `leaders.md`).

Everything is from `reversing/findings/FINDINGS-landbattle.md`, which joins three earlier
readings: `reversing/findings/FINDINGS-combat.md` for a shot and its damage,
`reversing/findings/FINDINGS-shatter.md` for shattering and falling back, and
`reversing/findings/FINDINGS-unitdef.md` for what a unit's brigades add up to. **It was read
out of the original and nothing of it was watched**: no savegame at hand had a battle in it - several have since
2026-11-05 (`savegame.md`, section 7) - and a save does not hold the generator's state, so the original's rolls cannot
be made again from one (section 8). Each rule says how sure it is.

In the code: `lib/OpenHOI3.Sim/Combat`, with the unit's summed figures in
`lib/OpenHOI3.Sim/Units/CUnitTotals.cs` and the generator in `lib/OpenHOI3.Sim/CRandom.cs`.

## In one paragraph

A land unit with somewhere to go looks, every hour, at the province it is walking to. With
an enemy standing there it starts a battle for that province **without entering it**: it
fights from where it stands, and its walk goes on underneath at a third of its speed, held at
the far end until the battle is over. The first hour, each side's units are put on the
**front** - the best first, until the battle's width is used up - and the rest are
**reserves**. Each hour both sides shoot, front against front, and then the damage is taken
off. A front unit with no organisation left falls back on its own. From the fourth hour a
side with nobody on its front has lost; its units fall back, the battle is gone, and the
winner, if it was the attacker, walks in the next hour and takes the province.

## 1. What starts a battle

`confirmed` (read; `FINDINGS-landbattle.md`, section 1) unless marked.

**The look ahead.** Each hour, before it moves, a land unit with a path looks at the first
province of it:

    an enemy land unit stands there that is not falling back
    and the unit has no battle for that province
    and it was given some of its supplies:
        not falling back:   an attack delay is running and it has not taken a step -> nothing
                            otherwise -> look at the province (below)
        falling back:       an enemy stands where the unit is too:
                                the province ahead is its own country's and a friend's land
                                unit holds it -> nothing;  otherwise the unit is lost
                            no enemy where it is -> it stops falling back, and looks

**The look where it stands.** Each hour, after it has moved, a land unit with no path, not
falling back and in no battle looks at the province it is in.

**Looking at a province** is, in order:

1. the unit has no battle there and one is being fought: the unit is **offered** to it;
2. it still has none: it **starts** one, if it finds an enemy;
3. the unit is in no battle at all, is not falling back, the province is land with an owner
   and **the unit stands in it**, and no enemy land unit stands there that is not falling
   back: **the province is taken** (section 7).

**Starting one.** The first unit in the province, in the order they came, that the unit may
fight is the defender; the unit is the attacker; and every other unit in the province is
offered. Nothing is started where the province already has a battle. Two units may fight when
they are two units of two countries at war, both land units, neither falling back.

*Ours:* the order of a province's units at the start of an hour is country by country, and
the original's is the order they arrived in, which no file gives.

*Ours, and changing nothing* (`performance.md`, section 22.2): step 3 looks for an enemy standing in the province only
where its holder is an enemy of the country the unit would take it for - the capture's own first test, which refuses
any other with nothing done; and a start remembers, through one walk of the province's units, whether the last
country met is an enemy there.

**Being offered.** A unit joins the side whose enemies are all its own:

    every defender would fight it, and not every attacker   -> it joins the attackers
    every attacker would fight it, and not every defender   -> it joins the defenders
    otherwise                                               -> neither

A side with nobody on it would fight nobody. So a third country at war with both sides joins
neither, and one unit of a country on a side is enough for its countrymen to follow.

A unit that joins a side whose front has been set up waits in **reserve**.

Built since: a unit loaded on a transport and going nowhere, or aboard an aircraft, is left alone by all of this
(`transport.md`, sections 5 and 13.3); the rebels are the enemy of everybody, with no war between them (`rebels.md`,
section 13); and an undeclared war counts where it covers the province (since 2026-11-09, `war.md`, section 15).

## 2. What a unit fights with

`confirmed` (`FINDINGS-unitdef.md`). A unit has one set of figures made from its brigades':

| | |
| --- | --- |
| added up | `soft_attack`, `hard_attack`, `defensiveness`, `toughness`, `officers`, `max_strength`, `combat_width`, `build_cost_manpower` |
| averaged, over all its brigades | `softness`, organisation |
| the best brigade's | `armor_value`, `ap_attack` |

**`toughness` is added in twice.** It is the original's, and looks like a slip; a unit's
toughness is double the sum of its brigades'.

A brigade that holds no frontage - a headquarters, engineers, anti-air - stops counting
towards the sums once it has under 0.1 strength or under 1 organisation (`units.md`); it
still counts in the averages.

**A unit can fight** while its brigades that hold frontage average at least 0.1 strength and
at least 1 organisation. A unit with no such brigade cannot: a headquarters never stands on
a front.

## 3. The front

`confirmed` (`FINDINGS-landbattle.md`, section 2) unless marked.

**How wide the battle is.** One figure for both sides:

    width = what the two tactics add                        (section 11)
          + BASE_COMBAT_WIDTH for the first province the attackers come from
          + ADDITIONAL_COMBAT_WIDTH for each further one

10 and 5 in the base game. An attacker's province is the one it is in - or, for one already
standing in the battle's own province, the one it was in before. Every attacker dropped from the air after the first
counts for nothing, so all of them are one direction (`transport.md`, section 13.4).

**How much of it a unit takes.** Its brigades' `combat_width` added up, times one plus its
country's `combat_width` modifier, and never less than 1.

**The first hour** the battle is fought, before anyone shoots, each side's front is set up:

    a unit that cannot fight                 -> reserve
    the rest, ordered, the largest first:
        while width - the front's widths >= 0:    onto the front
        whoever is left                           -> reserve

**The test is made before a unit is added**, so the front may end one unit over: with a
width of 10, three divisions of four brigades all stand.

The order is by

    attacker:  (soft_attack + hard_attack + toughness     + 1) x average organisation x strength
    defender:  (soft_attack + hard_attack + defensiveness + its leader's skill + 1) x average organisation x strength

and of two units with the same figure the one that joined first is first. The defender's
leader's skill counts whole, whatever his rank. `confirmed`: the defender's was read off the
decompiler alone until 2026-10-11, and off the instructions then
(`reversing/findings/FINDINGS-battleleaders.md`, section 7).

**Every hour**, as the first thing a side does before it shoots - so the attacker's front is
seen to before anyone has shot, and the defender's after the attacker has:

1. **a front unit that can no longer fight falls back** out of the battle (section 7);
2. with the front over the width, and still over it **without its last unit**, that unit goes
   back to the reserves - one an hour;
3. otherwise, while there is room and there are reserves, **one comes up** if any may.

**Which reserve comes up.** Every reserve that can fight rolls once, in a battle past its
first hour - **nobody comes up in the first**:

    chance  = (0.010 + the country's reinforce_chance technology
                     + its attack_ or defend_reinforce_chance modifier)
              x average organisation / 100                          in thousandths, cut
    it may come if  roll(100) <= chance x 100, cut to a whole number

and of those that may, the best scored comes:

    score = (soft_attack + hard_attack + defensiveness + toughness)
            x (average organisation / 100) x (strength / 100)
    a thousandth of that for a unit from a province its side already fills the base width from

So with nothing but the base, an infantry division's chance is one in a hundred an hour; the
technology (0.05 a level in the base game) and a minister (0.1) are what make reserves
arrive. The province a unit "is from" is taken differently here from the width: the one it
was in before, for a unit **outside** the battle's own province. As read; it looks odd.

**A corps commander near by** adds to the base: where the unit is a corps, or a division under
one, and the corps stands in the unit's province or one it has an edge to, its commander's
skill x 10, times how much of the corps' command reaches the unit (`leaders.md`, section 8).
So a skill of 3 makes an infantry division's chance four in a hundred. `confirmed`

**An account of it agrees**, 2026-10-09, from playing the original: all units
that attack at the same time get into the combat until the width is exhausted, and the rest go
into reserve; a unit that joins later is put into reserve and has a chance to join each tick
(or day), probably the "combat reinforcement chance"; so the order in which units join from the
reserve follows that chance. Each of those is a rule above: the front is filled once, in the first hour; a
unit that joins a battle already begun waits in reserve; and it comes up by a roll against
its chance - every hour, as read, not every day. What the account does not speak to is the order the
first hour puts units on the front in, and the score that picks between two reserves whose
rolls both let them; those rest on the reading alone.

## 4. The hour

`confirmed` (`FINDINGS-landbattle.md`, section 3). The battles are fought **last in the
hour**, after every unit has moved and every unit's organisation has been seen to, each battle
in the order they began. A battle seen for the first time has its fronts set up, and then, in
this order, attacker before defender at every step. **First of all, the war between each country standing on the
attacking side and each standing on the defending has its date of last action set to the hour** (`CCombatWarStamp`):
the first thing the hour of every kind of battle does - at sea, in the air, in a bombing and in a raid's five rounds
too (`CCombat::StampWars`, `confirmed`). Nothing but the save reads it (`war.md`, section 1). Then:

0. **the tactics are picked** where they are due (section 11): four rolls;
1. the count of rounds goes up;
2. the first round only: one roll of ten for each side;
3. **one roll of ten for each side**, every round. They are rolled and kept; what the
   original does with them was not found, and nothing here reads them;
4. **what the hour's circumstances make of every unit** (below), and each starts the round
   with no defence spent;
5. **the attacker shoots, then the defender** (section 5);
6. the damage is settled, the attacker's units and then the defender's (section 6);
7. **from the fourth round**: if the attacker has lost, the battle is decided against it and
   its units fall back; otherwise the same for the defender. Either way the battle is over;
8. otherwise the battle's hour counter goes up.

**The attacker is asked first**, so where both fronts give way in the same hour the attack
has failed. A battle is never decided before its fourth round, whatever the sides.

Each country on a side gains `LAND_DOCTRINE_INCREASE` of a practical each round, built since 2026-11-18
(`CCombatPractical`; `research.md`, section 10). The war's date of last action is set first in the hour, above, built
since 2026-11-28.

### What the hour makes of a unit

`confirmed` (`reversing/findings/FINDINGS-combatmods.md`, section 5;
`FINDINGS-landbattle.md`, section 8) unless marked. Every round each unit's list of what is
for and against it is emptied and made again, and each thing on it is **multiplied in**:

    attack  = attack  x the greater of (1 + its attack figure)  and 0.01      cut
    defence = defence x the greater of (1 + its defence figure) and 0.01      cut

A unit's **attack** multiplies how many shots it fires, and its **defence** how many shots it
can meet (section 5). No single thing leaves a unit under a hundredth of what it had. On land a
thing's two figures are the same but for the weather and the night. In the original's order,
which is what the last thousandth depends on:

| | who | how much |
| --- | --- | --- |
| **a river** | an attacker whose way into the province crosses one | `RIVER_CROSSING_PENALTY` + the unit's `river` attack figure + `river_attack`, where that is below nothing |
| **a paradrop** | an attacker dropped from the air (`transport.md`, section 13.4) | `PARADROP_PENALTY` + `paradrop_mission`, where below nothing; and then no landing |
| **a landing** | an attacker standing in the sea (not the rebels'), or whose way is a strait | `AMPHIBIOUS_LANDING_PENALTY` + the unit's `amphibious` attack figure + `amph_attack`, where below nothing - cut by its fleet's invasion defence where it is going ashore from aboard one, and a hundredth worse with none (`transport.md`, section 9) - and no worse than -0.99 |
| **forts** | an attacker | the province's `fort_level` - its `coastal_fort_level` for a landing - in **whole levels** x `BASE_FORT_PENALTY`, + `fort_attack` + the unit's `fort` attack figure; never in the attacker's favour |
| **shore bombardment** | every unit of a side, either side, with enemy units still in the seas beside the province | below |
| **several battles** | a defender in more than one | -`MULTIPLE_COMBATS_PENALTY`, once however many |
| **experience** | every unit | a hundredth for each point of its brigades' average experience (a pride of the fleet counting for `PRIDE_BONUS_EXP` more), x (1 + `experience_bonus`) |
| **combined arms** | a unit whose mix of brigades counts - every brigade's group, a broken support brigade's too (`reversing/findings/FINDINGS-liveread.md`, section 28) | what the mix is worth (`builders.md`, section 6) + `combined_arms_bonus` |
| **dissent** | every unit | -`COMBAT_DISSENT_IMPACT` x its country's dissent / 100, x (1 + `dissent_impact`) |
| **lack of supplies** | a unit given less than all its supplies, but not one dropped from the air | -`COMBAT_SUPPLY_LACK_IMPACT` x the share it went without, x (1 + `out_of_supply_modifier`) |
| **dug in** | a defender | its levels x `DIG_IN_FACTOR`, x (1 + `digin_bonus`) |
| **crowding** | every unit of a crowded side | below |
| **the ground** | every unit | the terrain's `attack` for an attacker and its `defence` for a defender, + the unit's own figure for that terrain - its brigades' figures over all its brigades, a support brigade under 0.1 strength or 1 organisation adding nothing and still dividing (`reversing/findings/FINDINGS-unitdef.md`; seen in the running game, `FINDINGS-liveread.md` section 29). So for the river, landing, fort and night figures, and the terrain's movement |
| **the weather** | every unit's **attack** | below |
| **the night** | every unit's **attack** | `BASE_NIGHT_PENALTY` + the unit's `night` attack figure + `night_attack`, where below nothing |
| **its leader** | a unit whose leader has the rank for it and some skill | below |
| **envelopment** | a defender attacked from more than two provinces, on anything but land with no land beside it | -`ENVELOPMENT_PENALTY` for each direction past the second, x (1 + `envelopment_bonus`), never in its favour |
| **its own ground** | a unit fighting in a province that is its country's core | the country's `territorial_pride` |

- **A unit's own figure** for a terrain, a river, a fort, a landing or the night is the
  average of its brigades' (`units.md`).
- **The weather and the night are against the attack only**: a unit shoots worse and stands as
  well. Read out of the original again for this, which corrected the fact base; and
  `reversing/findings/FINDINGS-combat.md` had watched the night do it.
- **Crowding.** The directions of a battle are the provinces **the attackers stand in**, for
  both sides:

      n = the side's front + its reserves that can fight - 3 x directions
      what is left = (1 + BASE_STACKING_PENALTY) multiplied in once for each unit of n after the first, 99 times at most
      the penalty  = 1 - what is left

  So three units are free for each direction of the attack - to the defender as well - and in
  the base game each one more takes a tenth of what was left. **The unit's country's
  `unit_cooperation` comes off it** - a technology's figure, 0.05 from the base game's land
  doctrines, the country being the lender's for a lent unit (*built 2026-11-12*, from
  `reversing/findings/FINDINGS-combatmods.md`, BM_DIVISION_PENALTY; the AI's estimate takes it off the same way and
  was set beside the running game, `moving.md`, section 11.4) - and **the commander of the theatre a
  unit is under takes a hundredth off it for each point of his skill**, wherever he is - no
  reach, no rank - and what is left, where above nothing, is the unit's penalty.
- **A trait**, named in the table by its key, is what that kind of effect comes to for the
  unit: its own leader's, half its commander's, a quarter of his, and so on, each step by how
  much of the command reaches (`leaders.md`, section 8).
- **Its leader.** Where the unit's own leader has the rank for it (`leaders.md`, section 4) and
  a skill above nothing:

      attacker:  skill x COMBAT_LEADER_IMPACT + offence_modifier + terrain_attack for the ground fought on
      defender: (skill x COMBAT_LEADER_IMPACT + defence_modifier + terrain_defence for the ground)
                 x (1 + its country's leader_defence)

  on attack and defence alike - 0.05 a point of skill in the base game. A trait for the
  ground is one written for that terrain by name. **Without such a leader there is none of
  it** - not even the offence and defence traits that come down from its commanders.
- **The weather** (`reversing/findings/FINDINGS-weather.md`), of the province fought over:

      rain = precipitation x (wind speed + 5) x LANDRAINIMPACTMODIFIER, at most LANDRAINIMPACTCAP
      cold, below LANDLOWTEMPERATURETHRESHOLD:
             -(the threshold + the temperature) / 20 x LANDLOWTEMPERATUREIMPACT
             x (1 - the country's winter_effects)
      heat, above LANDHIGHTEMPERATURETHRESHOLD:
             LANDHIGHTEMPERATUREIMPACT, x (1 - the country's jungle_effects) on ground
             with any humidity

  The cold's arithmetic is the original's own and jumps at the threshold. Every province has
  its weather since 2026-10-15 (`weather.md`).

  *What looks wrong and is built so.* The cold adds the threshold where it should take the
  temperature from it. Below nought the penalty starts with a step at the threshold, twice
  the threshold's twentieth: Their Finest Hour's -1 and 0.75 give 7.5% just below -1 degree,
  and 3.75% for each degree colder. **A threshold above nought is a bonus to the attack** from
  the threshold turned about up to the threshold, largest just below it: with 5 and 1.3, 3
  degrees takes 0.52 off, a 52% better attack, and the penalty starts only below -5. The heat
  is the define whole, at one degree above its threshold as at twenty. A friend's BlackICE
  tests found both (2026-12-07).

  **An enhanced game's fixes** (`enhanced.md`), each a name a mod may go without:

      land_cold_from_threshold, cold below the threshold:
             (the threshold - the temperature) / 20 x LANDLOWTEMPERATUREIMPACT
             x (1 - the country's winter_effects)
      land_heat_by_degrees, heat above the threshold:
             (the temperature - the threshold) / 20 x LANDHIGHTEMPERATUREIMPACT,
             x (1 - the country's jungle_effects) on ground with any humidity

  Each is nought at its threshold and grows by a twentieth of the define for each degree, so a
  threshold above nought or below works alike. Thousandths, cut after the twentieth and after
  each product, as the original's cold is (`CWeatherEffects.LandCombat`). The AI's estimate of
  a battle reads the same figure, and so follows the fixes. Movement is not changed: below the
  threshold it is slowed by `COLDMOVEMENTMODIFIER` whole, whichever side of nought the
  threshold is (`movement.md`, section 5).
- **Night** is by the province's own clock (`reversing/findings/FINDINGS-weather.md`;
  `reversing/findings/FINDINGS-temperature.md`):

      its hour = (its point's x x 24 / the map's width + 12 + the game's hour) mod 24
      how far north = the middle of its bounding box above the map's middle, over half the
                      map's height; nought anywhere south of the middle
      longer = how far north x the month's figure / 2, in whole hours
               (-6 -3 0 3 6 12 6 3 0 -3 -6 -12, January first; south of the middle, six months on)
      day from 6 - longer to 18 + longer, both hours counted; night otherwise

  So the game's clock is the clock of the map's middle; the equator and everything south of it
  has twelve hours of day all year; and at the far north June has no night and December one
  hour of day.
- **Digging in.** A land unit of a country at war with no path and in no battle gains a level
  a day while it has fewer than `UNIT_DIGIN_CAP` and its country's technologies' `dig_in_cap` - the
  file's figure, a level for each whole one, which no file of Their Finest Hour declares [mod: the
  define and the effect] (read 2026-11-14, `reversing/findings/FINDINGS-unitpaneltooltips.md`,
  section 5; the daily pass had left the technology out until then); each hour a unit with a path, or
  of a country at peace, has none.

**Two traits do nothing in a land battle**, as the original is written, and are built so:
`fort_defence`, whose arm of the fort's figure is reached only for an attacker, and
`surprise_chance`, which the original reads and throws away
(`reversing/findings/FINDINGS-battleleaders.md`, sections 4 and 6).

The difficulty is built since 2026-11-06 (`frontend.md`, section 4.3): `BM_DIFFICULTY` on every unit of a played
country, attacking and defending.

**Encirclement** is built since 2026-11-10: a defender in a province whose area (`supply.md`, section 2) is of that
province alone, which is not land with only sea beside it, and beside which no area is held by a friend of the unit's
country - the original's friend test, military access counted - has `ENCIRCLED_PENALTY` x (1 + `encirclement_bonus`)
against it, never in its favour, put on after envelopment. `confirmed` on the running game, where it was what the
original's battle had and ours lacked (`reversing/findings/FINDINGS-liveread.md`, section 31;
`reversing/findings/FINDINGS-aihelpers.md` for the test). The AI's odds weigh it too (`moving.md`, 11.4).

**Shore bombardment** is worked out once for each side, each hour, and put on every unit of it, attack and defence
alike: `confirmed` (`reversing/findings/FINDINGS-combatmods.md`, BM_SHORE_BOMBARD, as `FINDINGS-transport.md` corrects
it; the side's test, `reversing/findings/FINDINGS-definesuse.md`, section 5)

    for each province the battle's province has an edge to that is a sea:
        for each unit there that is going nowhere - no province left on its path -
            whose owner is not the owner of the side's first unit, and is at war with it,
            or either of the two is the rebels:
                shore += its brigades' shore_bombardment x SHORE_BOMBARDMENT_MOD, truncated
    shore = the larger of shore and SHORE_BOMBARDMENT_CAP

with `SHORE_BOMBARDMENT_MOD` -0.01 and `SHORE_BOMBARDMENT_CAP` -0.25 in Their Finest Hour, so the cap holds the penalty
at a quarter. A side with no units has none.

- **It is the side's first unit whose owner is asked**, so a side of two countries is bombarded by the first one's
  enemies alone.
- **Nothing asks whether the side has fleets of its own** offshore, or whether the bombarding units are fleets: any
  unit standing in the sea counts by its brigades' figure, which only ships have.
- **A fleet under way bombards nothing**, and one standing still does - escorts waiting off a beach bombard its
  defenders, the landing's attackers being on the other side.
- **The cap is a floor taken as it stands**: a mod whose cap is above nothing puts that much on every unit of every
  land battle, bombarded or not. Kept as the original's; `docs/enhanced.md`.

Built 2026-11-18 (`CCombatModifiers.ShoreBombardment`). The icon and its text are the install's (`CMOD_BM_SHORE_BOMBARD`,
`BM_SHORE_BOMBARD`).

**Mission efficiency** (built 2026-11-21; `CMissionEfficiency`, `navalmissions.md`, section 10) is put on a unit's attack
and defence alike, between experience and combined arms: its country's efficiency at the mission of the unit's order -
each technology's `efficiency` for it times the level, and the country modifier of the mission - for any order,
**a plain move counted** as it is not at sea or in the air; no order gives nothing. `confirmed`
(`reversing/findings/FINDINGS-combatmods.md`, BM_MISSION_EFFICIENCY). No technology or modifier of Their Finest Hour or
BlackICE gives a land mission a figure, so it shows only in a mod's game. *Not established*: whether the original's land
march holds a `move_order`; here a march carries no order - its way is its march - so a mod's `move_order` efficiency
reaches a land unit only under an order.

~~*Not built:* the landing craft that ease a landing; and three technology figures - one off the crowding, one on the
chance to avoid a hit, one on the dig-in cap.~~ The landing craft are the fleet's invasion defence (`transport.md`,
section 9), `unit_cooperation` comes off the crowding (above), `dig_in_cap` holds the digging in (above), and the chance
to avoid a hit is section 5's.

## 5. The shooting

`confirmed` (`FINDINGS-combat.md`; `FINDINGS-landbattle.md`, section 3).

A side's hour takes **one draw of the game's generator**, which starts that side's own rolls
(section 8). Then each unit on its front, in order:

    target = one of the enemy's front units, by a roll over how many there are
    hard = hard_attack x (1 + the country's hard_attack modifier)
    soft = soft_attack x (1 + the country's soft_attack modifier)
    hard = hard x (1 - the target's softness)        soft = soft x the target's softness
    shots = (hard + soft) x what the hour makes of its attack
                                                     whole shots, and the rest a chance of one more

So **what a unit's attack is worth depends on who it drew**, and it fires all its shots of the
hour at that one unit. For each shot, while the target has a brigade left standing on the
hour's notes:

    defence = the target's defensiveness, where the shooter's side is attacking
              the target's toughness,     where it is defending
              x what the hour makes of the target's defence
    does it land:  the whole part of the defence is how many shots the target can meet this
                   hour, and the rest a chance of one more;
                   a shot it can meet  -> avoided at BASE_CHANCE_TO_AVOID_HIT, and one is spent
                   every shot after    -> avoided at CHANCE_TO_AVOID_HIT_AT_NO_DEF
                   (no chance above 99;  it lands if  chance <= roll(100))
    if it lands:
        organisation = roll(LAND_COMBAT_ORG_DICE_SIZE) + 1
        strength     = roll(LAND_COMBAT_STR_DICE_SIZE) + 1
            - the two ARMOR_ON_SOFT dice instead where the target's best ap_attack is under
              the shooter's best armor_value
        both x (1 + the shooter's side's tactic + its own strength)
        both x the two ARMOR_DEFLECTION_FACTORs where the shooter's best ap_attack is under
              the target's best armor_value
        organisation x LAND_COMBAT_ORG_DAMAGE_MODIFIER,  strength x LAND_COMBAT_STR_DAMAGE_MODIFIER

**The defence runs out.** 70 per cent of the shots a unit can meet are avoided and 48 per
cent of the rest, in the base game - so being outnumbered compounds: the second attacker's
shots find the defences already spent.

**A unit's own strength** adds a tenth to its damage for each tenth of full strength it has,
cut, and never less than one tenth: a unit at full strength hits **twice** as hard as the
roll, one at half strength one and a half times.

A unit meets two draws of the game's generator for every shot fired at it - the fraction of
its defence, then the chance - and the dice are the side's own.

**A land target's owner's technologies add their `ground_defence_effiency`** - the original's spelling - to the better
chance alone, before the cap of 99 (built 2026-11-21; `confirmed` on the listing, `reversing/findings/FINDINGS-combat.md`,
`RollToHit`). No technology of Their Finest Hour or BlackICE has the key.

## 6. The damage

`confirmed` (`FINDINGS-combat.md`; `FINDINGS-landbattle.md`, section 3;
`FINDINGS-shatter.md`).

**A hit is spread over the target's brigades and only noted**: the strength by each
brigade's share of the unit's full strength, the organisation evenly, one part each.

**At the end of the round** each brigade's notes are taken off it:

    strength     -= the lesser of  notes / 100  and what it has
    organisation -= the lesser of  notes / 100  and what it has

**A brigade loses a hundredth of what its hits came to.** So one hit by a full-strength unit
with no tactic takes, in the base game, between 0.15 and 0.60 organisation off a unit, shared
out, and between 0.012 and 0.024 strength - which is what makes a battle a matter of days.

Then, for each unit, with `men` the strength it lost times a hundred:

- **manpower comes back**: `men x build_cost_manpower / max_strength x the country's
  casualty_trickleback / 100`, the unit's sums;
- **officers are lost**: `men x (the unit's officers / its brigades / 100) x
  OFFICER_COMBAT_LOSS`, off its country's pool and not below nothing;
- **it shatters** where it lost anything and what it has left, over the most its brigades
  have ever had, is under its threshold:

      threshold = the lesser of  1 - officer ratio / 2  and  0.5
                - average experience x 0.003

  A country with officers to spare has units that hold together longer; one short of them
  shatters at a half, like everyone else.

**A shattered unit** leaves every battle it is in and is re-formed at its **home with a tenth of each brigade's
strength** [exe; `reversing/findings/FINDINGS-effectrun.md`, section 3.12], its place in the order of battle as it
was, and its player is told (`SHATTERED`: the unit, where it stood, its new home). Home is the country's acting
capital - but for a theatre's headquarters the depot its province draws on, where no enemy holds that and it stands
elsewhere, and for any other unit the province of the theatre's headquarters at the top of its chain, where that
stands elsewhere. **With no home, or standing there already, it is lost**: it leaves its commander, what it commanded
is put under that commander - the one removal that does so (`units.md`, section 9) - and it goes with its officers,
nobody told. Built so since 2026-11-21; until then every shattered unit stood at the capital at the strength it had
and was put under its theatre.

**The unit's own leader takes a hundredth off the threshold for each point of his skill**,
whatever his rank. `confirmed`

**The trickleback is the country modifier and the technologies' `casualty_trickleback` together**, held at nought (built
2026-11-21; `confirmed` on the listing, `reversing/findings/FINDINGS-manpower.md`): the base game's industry technology
gives 0.01 a level, which until then came back to nobody.

## 7. The end

`confirmed` (`FINDINGS-landbattle.md`, section 4; `FINDINGS-shatter.md`).

**A side has lost** when its units have next to no strength left in all, or **nobody is on
its front**, or its front's units average an organisation of one or less. Because a front
unit that cannot fight has already fallen back, the usual end is the empty front: the last
unit on it gave way and no reserve came up. **Reserves do not save a side by being there.**

**Falling back.** A unit leaves the battle, and:

- **an attacker stops where it stands.** It was fighting from the province next door; it
  loses its path and its order, and it is not marked as falling back;
- **a defender** goes to the province next to it that is worth most:

      a province it may stand in, by a way that is not closed, whose enemy land units add up
      to less than one whole point of strength (summed in thousandths, cut to whole points),
      and - where an enemy holds it, a war nobody declared counting where it covers the
      province - only for a unit with an organisation of one or more
      worth = 1000 for each of its neighbours held by the unit's country or a friend
            +  500 for each held by a country that is neither friend nor enemy
            halved if any neighbour is held by an enemy
      it has to be worth more than 10; of two worth the same the first found is kept

  It is given the way there, set off as far along as the best of the defenders had already
  walked times `RETREAT_PROGRESS`, and marked as falling back.
- **with nowhere to go, or no way there, the unit is removed from the game.**

A unit falling back is nobody's enemy: it starts no battle, is not offered to one, holds no
ground, walks a tenth faster and is not slowed for want of fuel, and **stops falling back
where it arrives**. Its ordeal is in section 1: with enemies both where it is and where it is
going, it is lost. **And every hour, after its organisation, a unit falling back with no way
left stops falling back** - any unit, wherever it stands (`confirmed`, the original's
`CUnit::UpdateHourly`, `reversing/findings/FINDINGS-liveread.md`, section 157). That is what
ends the fall-back of a unit whose way was emptied before it got anywhere: the AI orders a
headquarters out of a losing defence and, in the same pass, pulls it in to where it already
stands, so its move and then a halt reach it in one drain - marked falling back by the first,
its way emptied by the second. Until 2026-12-03 nothing here ended such a fall-back, and the
unit stood for good, skipped by the AI and nobody's enemy: an observer game of BlackICE
held 18 to 89 of them in every save from 1940, 31 Soviet units deep in German-held land by
January 1942; on the fix the 22 of that save and the 14 of October 1941's stop falling back
within the hour, and none sticks in the thirty days after.

**After the last hour** the battle is gone, and every unit standing in its province looks at
the province again (section 1). A winning attacker is not standing there: its walk was held
at the far end, so **it arrives in its next hour**, and looking at the province it now stands
in, takes it.

**Taking a province.** A land unit stands in a province with no battle and no enemy of the country it takes it for
beside it - its owner's, or for a rebel army the country its faction hands land to (`rebels.md`, section 10):

    whoever holds the province is no enemy of that country   -> nothing changes
    to = the country
    while to is a puppet, and its master is not the holder
          and is at war with the holder                      -> to = its master
    to is a government in exile, its faction has two or more
          members, it is not the first, and the first is an
          enemy of the province's owner                      -> to = the first
    the owner is no enemy of the country and not in exile    -> to = the owner
    otherwise, where to is still the country and not the owner:
          the country holds none of the province's neighbours,
          and the last of them, in the order of the province's
          ways out, whose holder is no puppet and on whose
          ground the country may operate (`supply.md`) has a
          holder who is an enemy of the province's holder      -> to = that holder

**A puppet's conquest goes to its master, ground taken back goes to the friend who owns it, and
ground taken alone in the middle of a friend's goes to the friend.** Every way out counts in that
last walk, the sea's included, whose holder is nobody. Then, where `to` is not the holder already,
the province changes hands **with consequences** (`war.md`, section 11): its buildings may be
damaged, its day's money and resources are lost, and a capital taken is looted of a quarter and its
government moves at once. **Then both countries' neighbours are made again on the spot**, the old holder's
first - the original's `CCountry::RebuildNeighbours` and `CCountry_AfterDiplomacyChange` for each, read on the bytes
2026-11-28 - and the province's modifier. Of what they make, what is held here as a count is made again for the two at
once (`CNeighbourRebuild`): the war record and `lost_IC`, the cores' victory points the surrender goes by,
`lost_national` and the cores' building levels, the most-threatening country, and the balance of each country's pacts
as first party on the day's terms (`agreements.md`, section 6); the neighbours themselves, allies, puppets and provinces
in revolt are worked out when asked. Built 2026-11-28; until then the day's passes found it. The AI strategy's rebuild
that `AfterDiplomacyChange` also brings forward can only come within a day's first hour, so a capture never moves it.
**Where the province was the player's**, he is told `PROVINCELOST`
"Province Lost!" - "We lost $PROV$ to $COUNTRY$.", COUNTRY the new holder, or the rebel faction holding it.

**Leaving by order.** A unit in a battle that is given somewhere to go leaves every battle it
is in, and where it was **holding ground** - in a battle whose other side still has somebody -
it is falling back from then on. A unit halted in the middle of an attack breaks the attack
off. The last unit of a side to leave decides the battle against that side, and the battle's
own hour ends it - not before its fourth. And each hour a unit leaves any battle for a
province that is neither where it stands nor next to it.

**Each defending front unit that falls back for want of the strength to fight - at the front's
hourly look (section 3) - may damage the province's buildings**, as a change of hands with
consequences does: each building the province was built with any of, in turn, a draw each - under
`COMBAT_PUSHBACK_CHANCE_FOR_DAMAGE` per cent (50 in Their Finest Hour) it loses
`COMBAT_PUSHBACK_DAMAGE` (one level) of what works, to no less than nought, and the day's repair
brings it back (`bombing.md`). An attacker falling back, a defender's reserve, and a side sent
back whole when it has lost do nothing to them. A battle decided improves the winners' relations with the province's owner by 5
(`diplomacy.md`) and fires `on_battle_won` and `on_battle_lost` (`events.md`, section 8). *Not
built:* the messages.

## 8. Chance

`confirmed` for the two generators (`reversing/findings/FINDINGS-revolt.md`, section 1.2;
`FINDINGS-landbattle.md`, section 3), *ours* for how they are started.

**The game has its generator**, and everything that rolls draws from it in turn: a Mersenne
Twister with two things about it that are the original's own - its shifts to the right keep
the sign, and its twist leaves alone a word that is both odd and negative. A draw is never
negative, so a roll is a plain remainder. **The AI has a second of the same kind**, as the
original keeps one in its game state beside the static one battles draw on: the AI's trading roll,
its answer to an offer, its ministers' countdowns and decision scopes, the Lua's `GetAIRand` and
`CAIIntel`, the invasion planner, the convoy raid and the patrol draw on it, so nothing the AI
decides moves a battle's or an event's rolls (built 2026-11-12, `reversing/findings/FINDINGS-liveread.md`,
section 59; until then they shared one, and a change to the AI moved, for one, the day the Spanish
Civil War broke out). *Ours:* it is seeded with the game's seed, and a load seeds it afresh - a save
keeps the game's generator's count alone.

**A side's shooting has its own**: `x = x * 214013 + 2531011`, two steps a draw, the upper
fifteen bits of each multiplied together. One draw of the game's generator starts it each
hour, so a side's shooting costs the game one draw however many shots it fires - and the
rolls for whether a shot lands, which are the game's, cost two each.

**The original seeds its generator once and it runs on**: over 36 hours of a new game it was not seeded again and its count
of draws ran from 7,771 to 25,530 (read in the running game, `reversing/findings/FINDINGS-liveread.md`, section 1). This corrects a
reading that had every hour start afresh.

*Ours:* the game holds a seed, the generator is seeded with it once and runs on, and a load moves it on by the save's count.
How the original turns a figure into its generator's first state is read since 2026-11-07 -
the usual recurrence, its shift keeping the sign (`reversing/findings/FINDINGS-espionage.md`,
the record's `MT19937Seed`), which `CRandom` follows. **An hour of the original can be rolled again here given the generator's whole
state at its start**, dumped from the running game, a save holding only its seed and count; that is the next step of *Next up* in
`docs/worklist.md`.

**Set beside the running game, 2026-11-10** (`reversing/findings/FINDINGS-liveread.md`, section 7): the first hour of `Ireland1938_08_03_14.hoi3`, the
original's generator put in before each battle (`OpenHOI3.SaveCheck load ... generator=FOLDER battles=FILE`). Every battle both had going gives the same
fronts, the same side's stream, the same draws and every brigade the same strength and organisation to the thousandth, but for one brigade whose
organisation and strength went a few hundredths otherwise: its country's experience for that hour, rolled before the battles, had come out otherwise.

## 9. The attack delay

`confirmed` (`FINDINGS-landbattle.md`, section 6). A land unit has a delay, in hours, and a
count of the hours it has been attacking. Each hour, before it moves:

    attacking = it is in a battle, has a path, and has taken at least a step

    attacking:
        the count goes up
        no delay yet:   delay = UNIT_ATTACK_DELAY + roll(UNIT_ATTACK_DELAY_MODIFY) hours
                              + (1 - officer ratio) x 72 hours
                              - the country's attack_delay technology, in whole hours
                        and at least 12 hours
        delay above 1:  delay -= 0.25 + (1 + the country's combat_movement_speed)
                                        x 2 x the tactics' movement speed
                        and not under 1
    not attacking:
        delay -= 1, not below nothing
        in no battle, with a delay and a count:
            count <= UNIT_ATTACK_DELAY_PERIOD:   delay = delay x count / that period
            delay at least 1;  the count is cleared

So in the base game an attack starts a delay of **168 to 177 hours** - 24 less for each level
of the doctrine that shortens it - of which each hour of fighting takes a quarter of an hour;
and **an attack of twelve hours or fewer has its delay cut to that share** once it is over.
After that it runs down an hour an hour.

**What the delay does** (`movement.md`, section 4): a unit with a delay running that has not
taken a step does not start a battle and does not set off at all; a unit that arrives with one
running starts its next leg from nothing; a unit already walking keeps walking.

**Settled on 2026-10-09**, asked whether a delay really stops all movement: "Yes,
however it does not stop the movement into the province which was attacked. So the unit may
arrive with the cooldown still active." That is what the rule above comes to: the attacker
has walked while it fought, so it is under way when the battle ends, arrives, and stands
there until the delay has run out.

**And a delay holds a unit falling back too.** A beaten defender sets off at `RETREAT_PROGRESS` times the
share of its way the furthest of its side had walked - nothing, where none of them was walking - and
nothing about falling back clears the delay, so one still running keeps it standing in the province it lost
until the delay is out. Read in the bytes on 2026-11-02, and **tried in the original the
same day**: "A unit with cooldown doesnt get movement progress during retreat, retreating does not clear it
in any way. Only after it ran out does it begin gaining progress." The same holds for a defender the AI
orders out of a battle, which falls back from where it stands (`movement.md`, section 4).

**The leaders' `combat_move_speed`**, down the chain, is added beside the country's
`combat_movement_speed` (`reversing/findings/FINDINGS-battleleaders.md`, section 8). `confirmed`

A unit dropped from the air starts its delay from `PARATROOP_MISSION_DELAY` (`transport.md`, section 13.4).

The technologies' `attack_movement_speed` (the land doctrines' 0.02 a level) makes the tactics' speed count for more too,
added beside `combat_movement_speed` here and in an attacker's walk in a battle (`movement.md`, section 5), since
2026-11-14 - its key read off the fact base's field map, where this said a technology figure was not built.

## 10. Trying it, and what is not here

**A war.** A war is declared through diplomacy since 2026-10-13 (`war.md`). For a trial
`CStartWarCommand` still puts two countries at war and does nothing else - it is not a declaration: nothing is asked
and nobody is called in. The client takes it as `--war=GER:POL`. On the start date Italy and Ethiopia are at war, and nobody else.

**A trial.** `OpenHOI3.SaveCheck battle <install> [attacker] [defender] [seed] [name]` finds the
first division of the one country that stands next to a division of the other, sends it, and
says how the battle went, with what the hour makes of the two by day and by night. It is not a
check - there is nothing to set it against. On the start date, with a seed of 1:

    Italy at Ethiopia, Belet Uen at Gurbo:   across a river, one division against three: it
                                             attacks at 0.345 by day and 0.172 by night, and
                                             fails after 159 hours, 329 men lost against 22
    Japan at China, Tangshan at Tianjin:     into a town, at 0.78 by day against a defence of
                                             1.39: the defence breaks after 288 hours, the
                                             beaten division falls back, and Tianjin is held
                                             by Japan the next hour
    Germany at France, Karlsruhe at          across the Rhine into ten levels of fort, at 0.05
    Wissembourg:                             by day: it fails after 196 hours, 480 men lost
                                             against 7

(The figures are of 2026-10-11, once the leaders and the experience of an hour in battle were
built: each unit's hour in a battle rolls a die for its experience, so every battle's rolls
moved. The trial ends by giving each side's leaders' experience and how far they are towards a
trait - over Gurbo, which is desert, both divisions' leaders are 22.3% of the way to
`desert_fox`.)

It prints the two tactics whenever a pick changes either: mostly the plain attack against the
plain defence, with an assault or a shock for a day now and then. A sixth argument is a part
of the attacking unit's name, for a trial with a division other than the first found.

Two infantry divisions alike in everything, with nothing for or against either, fight for
about a week and lose a twentieth of their strength each. Judged on 2026-10-09: "yep,
that seems right".

**On the map.** Ground one country owns and another holds is **striped**, as the original's
is (`map.md`, section 10). The battle's marker, its window and its row in a unit's panel are
`combatview.md`. *Ours:* the readout of a selected province with a battle in it says who is attacking
whom, for how long, and how many stand on each front; it is scaffolding.

### Not built

What this listed is built: what the hour makes of a unit, the whole of section 4's table; the weather itself, since
2026-10-15 (`weather.md`); leaders on 2026-10-11, and the aggressiveness a side's leader picks a tactic with since
2026-11-09 (section 11); experience and traits from a battle on 2026-10-11 (`leaders.md`, section 11), and its
practical knowledge on 2026-11-18 (`research.md`, section 10); fleets at sea and the battle in the air and bombing on
2026-10-10 (`navalcombat.md`, `aircombat.md`, `bombing.md`), and fleets bombarding a land battle since 2026-11-18
(section 4); supply, a unit drawing on the province it stands in, on 2026-10-10 (`supply.md`, section 13); and the AI's
moves and attacks on 2026-10-19 (`moving.md`).

### Not established

- **Nothing here was watched.** The order of a front and who comes up from reserve decide who
  is shot at, and so the course of a battle. The account of how the original
  plays (section 3) agrees with how the front is filled and that reserves come up by chance;
  the order of the first hour's front and the score between two reserves are still the
  reading's alone.
- What the two rolls of ten a side makes every hour are for.

## 11. Tactics

Each side of a land battle fights by a tactic, which the battle's window names
(`combatview.md`, section 4). From `reversing/findings/FINDINGS-combatview.md`, section 11,
and `reversing/findings/FINDINGS-landbattle.md`, section 5. `confirmed` unless marked.

**What a tactic is.** A block of `common/combat_tactics.txt`, read in `CCombatTacticReader`:

| key | |
| --- | --- |
| the block's name | `tactic_assault`: the key of its name in the player's language, and what a technology adds to its weight under |
| `base` | its weight before anything is added |
| `aggressiveness` | how aggressive a leader it suits, from -1 to 1 |
| `countered_by` | the name of the tactic that counters it; it may be declared later in the file |
| `picture` | the file under `gfx/pictures/tactics` it is shown with |
| `trigger` | what must hold of a side for it to pick this |
| `combat_width` | what it adds to the battle's width (section 3) |
| `attacker`, `defender` | what it adds to the damage of that side's hits (section 5) - of either side's tactic: an attacker's assault may add to the defender's too |
| `movement_speed` | what it adds to the attackers' pace and to how fast their delay runs down (section 9) |

The tactics are numbered from 1 in the order of the file. A key that is none of these is
reported, as the original logs it. *Ours:* a tactic declared twice keeps its first
declaration; what the original does with the second was not read.

**When.** At the top of a battle's hour, before the round is counted: where either side has
no tactic, and again whenever the rounds fought so far are a whole number of
`TACTIC_SWAP_FREQUENCEY` hours - 24 in the base game. So both sides pick in the first hour
and afresh every day of the battle. Only where both sides still have a country **in the fight** - a
side's list made again from its units as one leaves, not the countries it ever fought as - and the
tactics' effects are summed on the same terms, so a battle whose defenders have all gone gives the
attacker no tactic and only the plain combat pace. `confirmed` on the listing and in the original's
saves (`reversing/findings/FINDINGS-liveread.md`, section 88); ours had asked the kept list, so a
division walking into a province its defender had left took a tactic, walked at its speed and ran its
delay down seven times as fast as the saves have it.

**Who picks first.** Each side's highest ranked leader has a skill. The side with the
**lower** skill picks first, favouring nothing; the other then picks **favouring the tactic
that counters the first's**, by the difference in skill. With equal skill the attacker picks
first and the defender second, favouring nothing.

**One aggressiveness serves the pick, and only the attacker picks with it.** It is the
defender's leader's unit's where the defender has a leader, else the attacker's leader's
unit's, else nothing; the attacker picks with it and the defender always with nothing.
`confirmed` on the instructions and in the running game
(`reversing/findings/FINDINGS-liveread.md`, section 28). The original's, and it looks like a
slip - one local written twice and one side's call given nought - kept so
(`docs/enhanced.md`). **An enhanced game's fix `tactic_aggressiveness`** (2026-11-27): each side picks with
its own leader's unit's, and with nothing where it has no leader; the rolls are the same.

**A pick**, for each tactic whose `trigger` holds of the side:

    weight = base + what the technologies of the side's first country add to this tactic
    the one favoured:   weight x (1 + INITIATIVE_PICK_COUNTER_ADVANTAGE_FACTOR x skill difference)
    every one:          weight x (1 - AGGRESSIVNESS_SELECTION_IMPACT x d)
                        d = how far the tactic's aggressiveness is from the leader's, at most 1

and then one roll picks among the tactics that weigh anything, each as likely as its weight:
with the weights in the file's order, the first whose running total is above the roll's
remainder by the whole. A side for which nothing weighs anything has no tactic.

- **A pick makes two rolls**, so both sides' make four: one before the weights, which the
  original takes for judging the conditions, and the pick itself.
- **What a technology adds**: a technology names a tactic at its own top level,
  `tactic_assault = 3`, among its other effects, and a country's tactics weigh that much more
  for each level it has. `confirmed` on the running game: the weights the original stored for
  the war-start battle at 2213 were ours to the thousandth, every tactic of both sides
  (`reversing/findings/FINDINGS-liveread.md`, section 96).
- **Ours, an enhanced game's choice `trait_surprise_chance`** (2026-11-26, the user's rule): the side that picks second -
  the defender, where the skills are equal - first rolls a thousand against what its leader's unit has of
  `surprise_chance`, the trait the original reads and throws away. Under it, and where the tactic that counters the
  other side's weighs anything for it, it takes that tactic outright; otherwise it picks as above. A side with no
  chance makes no roll, so a game without the trait rolls as the original does.
- **A side's leader** is the one of highest rank among its units' leaders - the first of
  equals, and none of rank 0; with none, its skill is nothing. `confirmed`
- **The leader's aggressiveness** comes from the stance of an active plan on a headquarters
  above his unit, or from an aggression his unit is given (`unitpanel.md`, section 9) - and
  reaches only the attacker's pick, as above.

**The conditions** a `trigger` is made of, each judged on the side that is picking, with
`AND`, `OR` and `NOT` around them:

| key | holds when |
| --- | --- |
| `is_attacker = yes` | the side attacks |
| `frontage_full = yes` | the side's front takes **more** than the battle's width - a front that fills it exactly is not full |
| `reserves = yes` | the side has a unit in reserve |
| `has_armour_unit = yes` | a unit **on the side's front** has a brigade whose type says `is_armor`; one in reserve does not count |
| `skill_advantage = 2` | the side's leader has that much more skill than the other's, or more |
| `skill = 3` | the side's leader has that much skill, or more |
| `trait = panzer_leader` | the side's leader has the trait himself, by its name - not one his commanders bring |

Each of the first four may be written with `no`, and is then the other way about. *Ours:* a
condition that is none of these is reported and **never holds**, so that a tactic is not
handed out on the strength of a test nothing made.

**What two tactics do.** One tactic **counters** another when it is the one the other names
in `countered_by`. Whenever tactics are picked, four figures of the battle are made again
from nothing: each side's tactic adds its `combat_width`, `attacker`, `defender` and
`movement_speed` - **unless the other side's tactic counters it**, in which case it adds
nothing at all. Two tactics may counter each other, and then neither does anything.

In the base game, on the start date, that comes to this: an attacker fights by the plain
attack (a weight of 15, and a twentieth more damage) with the odd day of an assault or a
shock (1 each, more with the doctrines), and a defender by the plain defence; the tactics
that turn a battle - a breakthrough, an ambush, a counterattack - all ask for a leader.


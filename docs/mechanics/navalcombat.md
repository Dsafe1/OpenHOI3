# A battle at sea

What brings two fleets to battle, where their ships stand in it, what an hour of it does, and
how it ends. This is the first piece of what stage 3 has left: **fleet against fleet**. A
fleet's missions - patrol, intercept, the hunt for convoys - are `navalmissions.md`; the
landing, the battle in the air and bombing are pieces of their own, built since (`transport.md`, `aircombat.md`,
`bombing.md`).

Everything is from `reversing/findings/FINDINGS-seabattle.md`, which joins
`reversing/findings/FINDINGS-navaldetection.md` (the sighting, positioning, breaking off) and
`reversing/findings/FINDINGS-combatmods.md` (what the hour makes of a ship) to a reading of the
rest. **It was read out of the original and never watched** - one hour of one battle was set beside the running
game (the end): no savegame at hand had
a battle at sea in it then, and the original's rolls cannot be made again (`landcombat.md`,
section 8). Each rule says how sure it is; what this project does of its own is marked *Ours*.

In the code: `lib/OpenHOI3.Sim/Combat`, the classes whose names begin `CNaval`, with the hour's
frame in `CCombats`.

## In one paragraph

Every hour a fleet of a country at war that is going nowhere, and every fleet that sails into
a sea province, looks at the first enemy fleet there and rolls to see it. A sighting starts a
battle: the fleet that saw is the attacker, the fleet it saw the defender, and every other
fleet there joins the side whose enemies are its own. Each ship is put at a **distance** of its
own. Each hour every ship that can shoot picks a target - by its side's **positioning**, a ship
in reach, or nothing, or now and then a friend - fires, and then closes the distance or opens
it. A ship whose damage passes its strength is sunk. The battle is over when a side's ships are
out of organisation, when a side has gone, or when both sides break off, which a roll decides
that gets likelier by the hour and much likelier at night.

## 1. What starts one

`confirmed` (read; `FINDINGS-seabattle.md`, section 1) unless marked.

**When a fleet looks.** On entering a sea province, and each hour that it has no path, is not
falling back and is in no battle, for the province it is in. A fleet in port looks at nothing
and is not found: battles between fleets are fought at sea.

**Looking at a sea province**:

1. a battle between fleets is being fought there: the fleet is **offered** to it and joins the
   side whose enemies are all its own (`landcombat.md`, section 1) - **with no sighting**;
2. still in none: it looks for one to **start**.

**Starting one.** The first unit in the province, in the order they came, that is a fleet of a
country at war with the fleet's own and is not falling back, is the one it tries - **and only
that one**: a failed sighting of it ends the look, whoever else is there. Then, in order:

    the other fleet has no ship                                         -> no
    the fleet's wait after its last battle is still running (section 6) -> no
    its country is played by no person, and its order is none, a
        change of base, a transport or an invasion                      -> no
    it has submarines, and the other has more screens than a third
        of them, cut to a whole number                                  -> no
        (an enhanced game's: the choice subs_ignore_screens asks
        nothing of it, OPENHOI_SUB_ATTACK_SUBS_PER_SCREEN for the 3)
    its country knows the sea province at level 9                       -> a battle
    the other fleet is in a battle already                              -> a battle
    the other fleet is under bombs (bombing.md)                         -> a battle
    otherwise a roll for each pair of ships, theirs outside and its
    own inside, the first that passes -> a battle:
        seen    = its ship's surface_detection
                  - against a submarine half its sub_detection, unless the
                    looker is an air unit, whose wing looks with its
                    surface_detection at anything
        figure  = seen x the greater of 1 and the other ship's visibility
                  / 2,  or / 3 where the other fleet is under way
                  x 1.25 for knowing the province at level 2 or more, and twice
                    over again for each of the levels 6, 7 and 8
                  x (1 - rain x SPOTTINGRAINMODIFIER - cloud x SPOTTINGCLOUDMODIFIER)
                  and never under 1
        passes if  roll(10000) < the whole part of the figure
                   - roll(1000) where the looker is an air unit

**An air unit looks ten times as readily** (a bomber after ships, `bombing.md`): the roll is out of 1,000 and not 10,000,
and its detection is never halved against a submarine [exe, `ShouldStartNavalCombat`'s two places that ask `IsAir`;
`reversing/findings/FINDINGS-liveread.md`, section 109]. At first this rolled out of 10,000 for every looker, so a
bomber looking for ships drew on through its pairs where the original's had seen them: set beside the original's own run
draw for draw, every hour's draws before its first battle were the original's but for these, 7 to 29 too many an hour,
and with it rolled out of 1,000 eleven of twelve hours agree to the draw and every battle's dice are the original's.

**A fleet under bombs is seen without a roll**: the test that answers "in a battle" asks two things of the other fleet,
its battles and the bombing it is in, which is kept apart from them [exe; `reversing/findings/FINDINGS-liveread.md`,
section 125]. Ours had asked its battles alone, so a carrier's air group looking at its own fleet under an Italian naval
strike in July 1941 rolled once a ship where the original's rolled nothing.

- **An idle fleet of a country nobody plays never starts a battle.** It waits to be found; an
  idle fleet of a player's looks every hour. That is the original's, and it means an AI's fleet
  starts a fight only under the mission its AI gives it (`moving.md`, section 14).
- **A ship is one of**: a capital ship (`capital = yes`), a transport (`transport = yes`), a
  submarine (`is_sub = yes`), a carrier (a `carrier_size` above nothing) - asked in that order,
  so a carrier that is a capital ship counts as one - or else a screen.
- **A fleet under way is harder to see**, and each pair's figure is cut to a whole number
  before the roll: with nothing in its favour a pair has one chance in ten thousand.
- **How well a country knows a sea province** is `intelligence.md`'s - made again daily and raised
  at the end of every hour where a unit came or went. It was first built once a day: 2 where it had a unit
  there at the day's turn, 9 where that unit was a patrol shadowing somebody - a sighting with
  no roll - and nothing for water a fleet has only just sailed into. `navalmissions.md`,
  section 9, has it, and what radar would add.
- **A fleet's mission bears on all of this**: a raider starts no battle, a patrol that is not
  aggressive leaves alone a fleet with many more heavy ships, an escort and a patrol find a
  raider by their efficiency against its own, a shadowed fleet is twice as easily seen, and
  water a convoy was attacked in is watched the harder. And **the first enemy fleet** above is
  the first the looking fleet's own order lets it go for: a patrol by its stance, and a raider
  or a transport none - the found fleet's order asks nothing, so a raider found is fought
  [exe; `reversing/findings/FINDINGS-liveread.md`, section 126]. At first ours asked
  the found fleet's order, which no fleet ever took a raider into a battle by. All of it is
  `navalmissions.md`, sections 3, 4 and 9.

**Ours, an enhanced game's choice and define for the submarines' rule** (2026-12-15, the user's ask, a mod's choice and
no fix): the choice `subs_ignore_screens`, named under `with`, lets a fleet with submarines start a battle whatever
screens the other has - a define, `OPENHOI_SUB_ATTACK_SCREENS_RULE = 0`, for its first hours, made a choice by the
rule of choices (`enhanced.md`, *The shape*) and reported where a mod still gives it; `OPENHOI_SUB_ATTACK_SUBS_PER_SCREEN` is how many submarines it takes for each screen, the original's 3
where it is not given - fractions allowed, nought or less no rule. A faithful game reads neither
(`CNavalSpotting.SubmarinesHeldOff`). Asked for because under the original's a pack of nine could start a battle only
with a fleet of three screens or fewer, so it was nearly always the one found and never had the surprise (section 3).

**The looking fleet's leaders' `spotting_chance`** multiplies each pair's figure, as one and
the trait, down the fleet's chain of command (`leaders.md`, section 10).

**A fleet carrying units that are fighting or under way is seen at once**, without a roll - built
with carrying (`transport.md`, section 5; `CNavalSpotting`).

## 2. Where the ships stand

`confirmed` (`FINDINGS-seabattle.md`, section 2).

**Every ship has a distance of its own**, in the units of its file's `distance` times a
hundred: a battleship's 0.32 is a reach of 32. Two ships are in reach of one another when their
two distances together are no more than the shooter's reach (section 4).

When a fleet joins a side, each of its ships, in order:

    half = half its reach
    x    = s x half x (5 - k) x (1 - the ship's positioning), and 2 at least
    d    = half + roll(whole part of x)

    s    = 0.3 less the `spread_out` the fleet's leaders bring, and 0.1 at least
    k    = the skill of the fleet's own admiral, whatever his rank; 5 - k not under nothing
    a capital ship:   the first of the fleet's sets the fleet's line at its d
    any other:        d, or -d at even odds, added to the line
    its distance is d, and never under 1

A fleet that joins a battle already begun starts **a hundred further out**, its line taken from
the first capital ship of its side that has a distance.

**An admiral of skill 5 or more draws his ships up at half their reach or one further** - the
floor of 2 is all that is left of the spread. The fact base had "exactly half", which misses the
floor (`FINDINGS-seaairleaders.md`, section 2).

**Positioning** is one figure for each side, rolled when the battle begins and then crept up:

    base         = 0.4 + a tenth for each point of the skill of the side's highest ranked leader
    at the start:  roll(20) / 100 + base - the side's stacking penalty, not under nothing
    each hour:     where it is under the greater of base - the penalty and 0.1, 0.02 more

    stacking penalty = (the hulls of all the side's ships added up - NAVAL_STACK_POS_HULL_LIMIT)
                       x NAVAL_STACK_POS_PENALTY_HULL_MULT
                       between nothing and NAVAL_STACK_POS_PENALTY_MAX

In the base game sixteen hull are free and each one more costs 0.04, to 0.8 at most: a fleet of
eleven battleships fights without a penalty and one of thirty with 0.8. The side's leader is
the one of highest rank among its fleets' admirals, the first of equals, and one of rank 0 never
is (`landcombat.md`, section 11): an admiral of skill 4 puts his side at 0.8 before the roll.

## 3. The hour

`confirmed` (`FINDINGS-seabattle.md`, section 3; `FINDINGS-landbattle.md`, section 3). A battle
at sea is fought in the same place in the hour as one on land and by the same frame, the
attacker first at every step:

1. the count of rounds goes up; the first round's two dice and every round's two;
2. **what the hour makes of every ship** (below);
3. **the attacker's ships shoot and move, then the defender's** (sections 4 and 5);
4. the damage is settled and the sunk ships taken out (section 5);
5. from the fourth round: has the attacker lost, and if not has the defender (section 6);
6. the round's count; and then **the roll to break off** (section 6).

### What the hour makes of a ship

`confirmed` (`FINDINGS-combatmods.md`, section 6; `FINDINGS-seabattle.md`, section 3). Each
thing is put on the **ship**, not the fleet, and multiplied in as on land (`landcombat.md`,
section 4). **Only a ship's attack is ever read**: its defence is worked out, shown, and does
nothing. In the original's order:

| | which ships | attack | defence |
| --- | --- | --- | --- |
| **poor screens** | the capital ships of a fleet with fewer screens than capital ships | - | -(1 - screens / capital ships) / 3 |
| **surprise** | an attacking fleet's submarines | `NAVAL_COMBAT_SUB_SURPRISE_BONUS` | - |
| **experience** | every ship | a hundredth for each point of its own experience, a pride's counting for `PRIDE_BONUS_EXP` more | the same |
| **mission efficiency** | the ships of a fleet whose order is more than a plain move | its country's efficiency at that mission (`navalmissions.md`, section 10) | the same |
| **dissent** | every ship | -`COMBAT_DISSENT_IMPACT` x its country's dissent / 100 | the same |
| **lack of supplies** | the ships of a fleet given less than all its supplies | -`COMBAT_SUPPLY_LACK_IMPACT` x the share it went without | the same |
| **the weather** | every ship | -(wind speed x `NAVALWINDSPEEDMODIFIER` + rain x `NAVALRAINMODIFIER`) | - |
| **the night** | every ship | `BASE_NIGHT_PENALTY` + the ship's own `night` figure - its attack figure on the attacking side, its defence figure on the defending - where that is below nothing | - |

- A screen is a ship that is neither a capital ship, a submarine nor a transport.
- **The submarines' surprise is rolled in the first round only**: each attacking fleet with a
  submarine rolls `roll(100) < NAVAL_COMBAT_SUB_SURPRISE_CHANCE` until one succeeds, and from
  then every submarine of that fleet and of the fleets after it has the bonus for the first
  `NAVAL_COMBAT_SUB_SURPRISE_ROUNDS` rounds - five times its attack on top, in the base game,
  at three chances in ten, for three hours.
- **Ours, an enhanced game's choice `sub_surprise_per_ship`** (the
  user's ask: "rolled for each submarine separately so only few subs would get that bonus out of
  entire fleet"), `[mod: common/openhoi_enhanced.txt]`, named under `with` - a mod's choice and no
  fix, and at first the define `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP`, which nothing
  reads now (`enhanced.md`, *What is built*): with it
  the fleets' roll is not made, and in the first round **each attacking submarine rolls
  `roll(100) < NAVAL_COMBAT_SUB_SURPRISE_CHANCE` for itself**, in the order of its fleet and of the
  fleet on the side; one that wins has the bonus for the first `NAVAL_COMBAT_SUB_SURPRISE_ROUNDS`
  rounds, as the side has it in the original's rule, and one that loses has none in that battle. So
  a side draws once for each of its submarines where it drew once for each fleet until one won.
  **A submarine that joins the battle after its first round rolls nothing and has no surprise**,
  where under the original's rule it shares the side's for the rounds that are left: that the roll
  is made in the first round alone is the engine's, `[exe]`, and only whose roll it is the
  choice's. What a ship won is held on the side
  (`CCombatSide.SurprisedShips`) and, like the side's own surprise, not in the save: a surprise
  still within its rounds is gone after a load (`enhanced.md`, *A whole game's replay*). **A battle
  saved before its first round** rolls each attacking submarine as the game is entered and again
  in that round, and a win of either stands - the two chances the side's own roll has there
  (`savegame.md`, section 20), and the generator a draw ahead for each submarine. Without the name,
  or in a faithful game, the original's rule. BlackICE had it on for a day, as the define, and
  does not name it since.
- **Ours, an enhanced game's three defines for a pack's size** (the user's ask: "surprise chance drops
  with the amount of subs in the battle", "minus points per sub above 3 subs"), `[defines]`, section `military`, a
  mod's choice and no fix. Where `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SUB` is given, the chance every roll of the
  side is made at - the fleets' or each submarine's - is

      NAVAL_COMBAT_SUB_SURPRISE_CHANCE - _PER_SUB x (the side's submarines - _FREE_SUBS, never under nought)
      never under OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_MIN, nor raised to it from below

  the submarines counted over every fleet of the side as it rolls, `_FREE_SUBS` and `_MIN` nought where not given.
  Without `_PER_SUB`, or in a faithful game, the chance is the define's (`CNavalModifiers.SurpriseChanceFor`).
- ~~**There is no weather yet**, so its row comes to nothing.~~ Weather is made (`weather.md`).
- **The sea itself is asked by nothing, and it is built so.** `confirmed`
  (`reversing/findings/FINDINGS-combatmods.md`, section 11): the terrain is asked for in a land
  battle alone, so the `attack` and `defence` of a sea terrain - in `map/terrain.txt`, in a
  ship's unit file (`arctic_sea = { attack = -0.25 defence = -0.1 }`) or in a technology's
  block for a ship type - do nothing in a fight, whatever a mod writes. The block's `movement`
  does reach a fleet's speed (`movement.md`). **An enhanced game's choice `sea_terrain_combat`**
  asks it: for each ship, the terrain's own figures and the ship's own for that
  terrain, its technologies in them - the two `attack`s on the ship's attack and the two
  `defence`s on its defence, **whichever side of the battle the ship is on** (the user's word:
  "The modifiers should not depend on who is attacking and who is defending"; a land battle
  takes one or the other by the side, `landcombat.md`, section 4) - noted as the terrain's
  where either is not nothing, after the lack of supplies and before the weather, which is
  where the land has it. *Ours*, the original having no rule. A ship's defence is read by
  nothing in the original's fight, so **the `defence` half counts only with the choice
  `sea_defence_counts`** (section 5), as does every other thing the table puts on a ship's
  defence - the poor screens first.

**The leaders** (`leaders.md`, section 10), in the original's places in that order:

- **experience** is made more or less by the fleet's leaders' `experience_bonus`, as one and the
  trait, and **lack of supplies** by their `out_of_supply_modifier`; their `night_attack` is
  added to the night's figure before it is asked whether it is below nothing. All three come
  down the fleet's chain of command. **Dissent has no trait at sea**, where on land it has one.
- **the leader's bonus** comes last, on attack and defence alike: `COMBAT_LEADER_IMPACT` for each
  point of the fleet's own admiral's skill, where he has the rank for the fleet - the number of
  ships his rank's `NAVAL_RANK_*` define commands is at least the fleet's - and some skill. **No
  trait comes into it**, nor the country's `leader_defence`, which a land battle's has.

The difficulty setting is built (`frontend.md`, section 4.3).

### 3.1 Tactics - an enhanced game's

*Ours*, the user's ask of 2026-12-20: "add tactics to naval combat - similar to land combat". The original's battles
at sea have no tactics; nothing here is read from it, and a faithful game has none of this.

**Where they come from.** `common/openhoi_naval_tactics.txt`, `[mod]`, read in an enhanced game alone
(`CCombatTacticReader.ReadNaval`) - a file of ours, which the original never opens. Without it, or in a faithful game,
a battle at sea has no tactics and makes no roll for them. Its blocks are a land tactic's (`landcombat.md`, section 11),
numbered from 1 in the file's order apart from the land's: `base`, `aggressiveness`, `countered_by`, `picture`,
`trigger`, `attacker` and `defender`. A battle at sea has no width and no pace, so `combat_width` and `movement_speed`
are reported as keys not understood, and so are the conditions that ask of a front, reserves or brigades -
`frontage_full`, `reserves`, `has_armour_unit` and `has_combined_arms` - which never hold. The rest of the land's
conditions are asked as on land: `is_attacker`, `is_convoy`, `skill`, `skill_advantage`, `trait`, `terrain` (the
sea's), `province_temperature`, `has_combat_modifier`. A technology adds to a tactic's weight under its name, as on
land.

Four conditions are a tactic at sea's alone, `[mod]`, the user's ask of 2026-12-21 (a torpedo attack, a smoke screen
that radar sees through, star shells for a night without radar). In a land battle's file each is reported and never
holds.

| condition | holds where |
| --- | --- |
| `is_night = yes` / `no` | it is night in the battle's sea zone, by the hour and the light, as a ship's night penalty asks (section 3) |
| `has_torpedoes = yes` / `no` | a surface ship of the side carries torpedoes - an `openhoi_torpedo_attack` above nought - whether or not it may fire them |
| `only_submarines = yes` / `no` | the side has ships and every one of them is a submarine - a wolfpack, which a mod gives a tactic of its own |
| `enemy_only_submarines = yes` / `no` | the same of the other side - a hunt for submarines, which a mod gives tactics of its own |
| `has_ship_type = <type>` | a ship of the side is of the unit type by its key, matched without case - an unknown key is never matched |
| `openhoi_has_capital = yes` / `no` | a fleet of the side has a capital ship that is not a carrier; the same for a gainable trait |
| `openhoi_has_carrier = yes` / `no` | a fleet of the side has a carrier; also a condition of a gainable trait, where it asks the leader's own fleet (`leaders.md`, section 11) |
| `technology = { <name> = <level> ... }` | a country whose ships fight on the side - a lender's for a fleet lent - holds any one of the technologies at its level or higher |
| `enemy_technology = { ... }` | the same of the other side |

A level is a whole number of one or more; any other is reported and that line never holds.

**`openhoi_torpedoes = yes`**, a key of a tactic at sea's, `[mod]`, frees the torpedoes. In a game with tactics at sea
**a surface ship fires torpedoes only while its side fights by a tactic that has it**; under any other it holds them
and fights as a ship with none - it looks no further than its guns, does not close for them and counts no round of
them (section 5.1). **A submarine fires its torpedoes under any tactic** (the user's word). A game with no tactics at
sea frees every ship's, as before (`CNavalWeapons.HasTorpedoes`).

**`openhoi_cancelled_by = { ... }`**, a condition block of a tactic at sea's, `[mod]`, the user's ask of 2026-12-21 (a
smoke screen a poor admiral may still lay against radar, which then does nothing): where it holds for the side that
holds the tactic, the tactic adds nothing, as a countered one adds nothing. It takes the conditions a `trigger` takes
and is asked when the tactics are picked, on load, and again at the top of every hour that picks none - so a cancel
that hangs on the night or a technology turns with it. It changes nothing of the pick.

**When and how.** Exactly as on land, by the same code: at the top of the hour, before the round is counted, where a
side has none and again whenever the rounds fought are a whole number of `OPENHOI_NAVAL_TACTIC_SWAP_FREQUENCY` hours,
`[defines]` section `military` - `TACTIC_SWAP_FREQUENCEY` where a mod gives none. The side whose highest ranked leader
has less skill picks first and the other favours the tactic that counters it; the aggressiveness of the fleet's plan
or its own; the fix `tactic_aggressiveness` and the choice `trait_surprise_chance` as on land; four rolls, or one more
with a surprise. Both sides must still have a country in the fight.

**What they do.** The two tactics are summed as on land - a tactic the other side's counters adds nothing - into what
the attacker's hits and the defender's hits do more by. **Every hit of a ship, its guns' and its torpedoes', has its
strength and organisation damage as rolled made `1 +` that much** - the attacking side's by the sum of the `attacker`
figures, the defending side's by the `defender` ones - after the critical hit and before the hull, the armour and the
convoy's divisor (`CNavalFire.ByTactics`). *Ours:* never below nought, where a land battle's damage can be driven
below it. Nothing else of the battle is touched but the torpedoes, above: the positioning, the targets, the distance
and breaking off are as without tactics.

**Shown** in the battle window where the mod declares a window of ours for it (`combatview.md`, section 10).

**A save** keeps a side's tactic at sea under `openhoi_tactic`, its number in the file, a scalar the original passes
over; the land's `tactic` key is a number among the land's. What the two tactics make of the battle is summed again on
load, so a game saved and loaded fights on as it would have. A side at sea that a save gives the land's `tactic` key -
a save the original wrote, loaded into a game with tactics at sea - is given no tactic from it, and picks one at the
next hour: held, a land tactic would be shown in the window and weigh on the side's hits until the next swap.

## 4. Who a ship shoots at

`confirmed` (`FINDINGS-seabattle.md`, section 4). A ship with a `sea_attack` and any
organisation picks a target each hour:

    p = (the ship's positioning + its side's) x 100 x (1 + its country's targeting_chance),
        a whole number;  half that at night for the roll marked *

    it has a target from the hour before that is still there:
        roll(50) > p + 10                 -> it loses it
        at night: roll(100) > 80          -> it loses it      (rolled only at night)
        still held:
            another country's ship: its fleet is still on the other side -> keep it
            one of its own country's:  roll(100) < 75                    -> let it go

    with none:
        roll(80) > p *:                   the ship has lost the enemy
            roll(100) < 7 - the skill of its side's highest ranked leader:
                                          it takes one of its own side for the enemy (below)
            otherwise                     -> no target
        otherwise, of the enemy ships it can reach:
            none                          -> no target
            roll(100) <= t / 10           -> the best of them
            otherwise                     -> any one, by a roll

    t = 10 for each point of the skill of the fleet's own admiral, whatever his rank,
        + its country's targeting_choice in thousandths

- **Which it can reach**: an enemy ship whose distance and its own together are no more than
  its reach (its `distance`, x `1 + rain x FIRINGRANGEMODIFIER`), that this hour's notes have
  not already sunk; a submarine only where the ship has a `sub_attack`, and - unless the
  submarine is itself shooting at something - only on `roll(100) <= 5 x sub_detection`.
- **The best** is the one with the largest `priority x (0.25 + a hundredth of the strength it
  has lost)`: the most valuable by the unit file's `priority`, and of two alike the more
  damaged; the first of equals.
- **A ship keeps its target from hour to hour**, and with a positioning of 0.4 or more never
  loses it by day.
- **The two technology figures** are `targeting_chance` and `targeting_choice`, 0.05 a level of
  the naval doctrines `fire_control_system_training` and `commander_decision_making` in Their
  Finest Hour (`FINDINGS-seaairleaders.md`, section 4). With
  an admiral of skill 3 and a level of `targeting_choice` at 0.05, a ship takes the best target
  on a roll of 8 or less - one in a hundred with neither.
- **Friendly fire is the original's.** A ship whose side's positioning fails it has seven
  chances in a hundred, one fewer for each point of its side's leader's skill, of shooting at
  its own side. The original's walk to pick which ship does
  not stop where its roll points: it ends on **the last ship of the side's last fleet** (the
  shooter left out), unless the roll pointed past every ship, and then there is no target. It
  is built so. Such a target is kept a quarter of the time each hour. **An enhanced game's fix
  `friendly_fire_target`**: the walk stops at the ship the roll points to, so the shots are
  spread over the side; the roll is the same one, and one past every ship is still no target.

## 5. The shot, the damage, and the distance

`confirmed` (`FINDINGS-seabattle.md`, section 3). **Every roll here is the game's own
generator**; a side has no stream of its own at sea.

    attack = sea_attack;  against a submarine, sub_attack x (1 + the fleet's leaders' submarine_attack)
    shots  = attack x what the hour makes of the ship's attack
             whole shots, and the rest a chance of one more
    for each shot, while this hour's notes have not sunk the target:
        organisation die = NAVAL_COMBAT_ORG_DICE_SIZE + 5 x the ENEMY side's stacking penalty
        strength die     = NAVAL_COMBAT_STR_DICE_SIZE + 3 x it
                           each a whole number, the rest a chance of one more
        one roll that nothing reads
        roll(100) < CHANCE_TO_AVOID_HIT_AT_NO_DEF, 99 at most   -> a miss
        organisation = roll(organisation die) + 1
        strength     = roll(strength die) + 1
        roll(100) < NAVAL_COMBAT_CRITICAL_HIT_DAMAGE_CHANCE:
            strength x NAVAL_COMBAT_CRITICAL_HIT_DAMAGE_MUL
        both / the target's hull
        strength x NAVAL_COMBAT_STR_DAMAGE_MODIFIER,  organisation x NAVAL_COMBAT_ORG_DAMAGE_MODIFIER
        both are noted on the target
        the target's notes now pass its strength: this ship has sunk it

**A ship has no defence.** `sea_defence` and `surface_defence` are read by nothing in the
original's fight (`reversing/findings/FINDINGS-airdefence.md`); `hull` is what protects a ship,
as a plain divisor, and every shot is avoided at the one flat chance. A crowded fleet is hit
harder: its penalty widens both of the dice thrown against it.

**An enhanced game's choice `sea_defence_counts`** (the user's choice of four ways to
make a sea terrain's `defence` protect a ship: "4 would be the best since it also activates
the sea_defence stat"). A ship meets shots with its defence as a unit does on land and, under
`air_defence_counts`, a wing in the air (`aircombat.md`, section 8):

    defence = sea_defence x what the hour makes of the ship's defence
              whole shots an hour, and the rest a chance in a hundred of one more
    a shot the target can still meet:  roll(100) < OPENHOI_SEA_CHANCE_TO_AVOID_HIT, 99 at most  -> a miss
    any other shot:                    the flat chance, as above

- The shots a ship has met are counted over one side's hour of shooting, whoever fired them,
  and begin again at the next: a ship shot at by many is met only by its first shots.
- `OPENHOI_SEA_CHANCE_TO_AVOID_HIT` is a define of ours in the section `military`; where a mod
  gives none it is the land's `BASE_CHANCE_TO_AVOID_HIT` (70 in Their Finest Hour against the
  flat 48; 88 against 70 in BlackICE).
- **It draws nothing more**: the chance of one more shot met is judged by the roll the
  original makes for each shot and reads nowhere, and the avoiding is the one roll there was.
  A shot avoided draws less than one that lands, its dice not thrown, so the rolls after it
  fall otherwise than without the fix.
- What the hour makes of a ship's defence is everything section 3 puts on it - the poor
  screens, experience, mission efficiency, dissent, lack of supplies, the leader, the
  difficulty, and under `sea_terrain_combat` the sea's `defence` - none of which the original
  reads. A ship with no `sea_defence` is shot at as before.
- A raid's battle with a convoy is fought by the same shots, so a convoy's transports and
  escorts meet the raider's with theirs.
- `surface_defence` stays read by nothing: it is a wing's figure.

In the base game a hit takes `1 / hull` organisation and between 0.12 and 1.2 over the hull in
strength - ten times that one time in ten - of a ship with a hundred strength and thirty-odd
organisation: a battleship gives way long before it sinks.

**Then the ship moves**, whether or not it shot:

    its fleet is not breaking away and it has organisation left:
        a fleet with a carrier in it                       -> it stays where it is
        it has a target:  further out than half its reach  -> closer by a quarter of its speed
                          otherwise                        -> it stays
        it has none:                                       -> closer by its whole speed
        and closer again by what the enemy's ships are faster than its own side's, on average
    otherwise:  further out by half its speed over its own hull
    never nearer than 1

The speed is the ship's `maximum_speed`; the averages are over the ships of the fleets on each
side that are not breaking away. A ship with no `sea_attack` never has a target, so **a
transport runs in at its whole speed** until it is at 1; that is the original's.

**At the end of the round**, each side:

- a ship whose notes pass its strength is counted as lost - strictly more, so one taken to nothing exactly, or left
  under 0.1 and sunk below, is not: a whole one on the side's `losses`, which a decided battle's figures read
  (`triggers.md`, section 5.2; `reversing/findings/FINDINGS-triggerleaves.md`, section 4.3);
- every ship's notes are taken off it **whole** - a brigade's are divided by a hundred, a
  ship's are not - and neither more than it has;
- **every ship under 0.1 strength is sunk**: out of its fleet, and onto its side's list.

*Ours:* a fleet whose last ship is sunk is removed from the game at once; what the original
does with the empty fleet was not followed.

Built since, each in its own place: a pride of the fleet that is sunk gives the ship that sank it 5 experience, to
at most 100, and fires `on_enemy_pride_sunk` and `on_our_pride_sunk` (`events.md`, section 8;
`COnActions.PrideSunk`); a round gives each country `NAVAL_DOCTRINE_INCREASE` of a practical
(`research.md`, section 10; `CCombatPractical`); a transport's damage is shared out over the land units it carries,
and what a fleet can no longer carry goes overboard (`transport.md`, section 6); and a carrier's
aircraft, which the original sends into the battle from here (`transport.md`, section 13.2).

### 5.1 Torpedoes and armour - an enhanced game's

*Ours*, 2026-12-14, the user's list: "Torpedo attack to naval units including subs ... Torpedo defence ...
Torpedo range ... armor piercing value for ships ... armor value for ships", each "edited via defines.lua and at
the same time be a subject to change by techs", every figure nought for now. The original has none of it: in a
faithful game nothing here is asked and no draw is made. Every figure of a ship below is its type's with what its
technologies add for that type, as `sea_attack` is (`[mod]` the unit file and a technology's block for the type);
every define is in the section `military` (`[defines]`), and a define not given counts as nought.

| figure | key | |
| --- | --- | --- |
| torpedo attack | `openhoi_torpedo_attack` | the torpedo shots of an hour, as `sea_attack` is the guns' |
| torpedo defence | `openhoi_torpedo_defence` | the torpedo shots of an hour it meets at the better chance |
| torpedo range | `openhoi_torpedo_distance` | worked out as the guns' reach is (section 4): a hundred times over, x `1 + rain x FIRINGRANGEMODIFIER`, whatever the ship's own `distance` (`CNavalTargets.InWeather`; until 2026-12-14 it was the guns' reach scaled by the two figures, nothing for a ship with no gun range) |
| armour piercing | `naval_ap_attack` | the user's name, kept apart from the land's `ap_attack` |
| armour | `naval_armor_value` | the same, apart from the land's `armor_value` |
| gun accuracy | `openhoi_gun_hit_chance` | percentage points off the chance its target avoids a gun hit, added to its fleet's commander's trait of the same key, never below nought (`CNavalWeapons.ShipFigure`) |
| torpedo accuracy | `openhoi_torpedo_hit_chance` | percentage points off both chances its target avoids a torpedo, added to its country's `torpedo_hit_chance` and its commander's trait of the same key |

The two accuracies are a ship's own, so a technology raises them for the types it names and no others (the user's word: a fire control technology for small ships affecting only those ships).

The three torpedo keys carry the prefix of this engine's keys and the two of armour the prefix `naval_` (the user's word,
2026-12-14); the original passes over a key it does not know written as one scalar line.

**The torpedoes**, after a ship's guns have fired at the target it picked (section 4), where it has a torpedo
attack, its target is no submarine, its distance and its target's together are no more than its torpedo range, and
it has fired torpedoes in fewer rounds of this battle than `OPENHOI_TORPEDO_ROUNDS` - nought being no limit:

    shots = openhoi_torpedo_attack x what the hour makes of the ship's attack     - the surprise among it
            whole shots, and the rest a chance of one more
    for each, while this hour's notes have not sunk the target:
        the two dice, as a gun's, but OPENHOI_TORPEDO_STR_DICE_SIZE and OPENHOI_TORPEDO_ORG_DICE_SIZE for
            NAVAL_COMBAT_STR_DICE_SIZE and NAVAL_COMBAT_ORG_DICE_SIZE where they are not nought
        the shot the target can still meet with its openhoi_torpedo_defence (as sea_defence is met, section 5,
            counted apart from it):  avoided at OPENHOI_TORPEDO_BASE_CHANCE_TO_AVOID_HIT,
                                     BASE_CHANCE_TO_AVOID_HIT where the mod does not give it
        any other:                   avoided at OPENHOI_TORPEDO_CHANCE_TO_AVOID_HIT_AT_NO_DEF,
                                     CHANCE_TO_AVOID_HIT_AT_NO_DEF where the mod does not give it
        (a define given as nought is nought: every such torpedo lands; each capped at 99 as the guns' are)
        each less the firing country's torpedo_hit_chance, never below nought
        strength x OPENHOI_TORPEDO_CRITICAL_HIT_DAMAGE_MUL on roll(100) < OPENHOI_TORPEDO_CRITICAL_HIT_DAMAGE_CHANCE,
            the firing country's torpedo_critical_damage added to the first and torpedo_critical_chance to the second
        both / (hull x (1 - OPENHOI_TORPEDO_HULL_IGNORED)), then the two DAMAGE_MODIFIERs as a gun's
        no armour is asked

The round counts once for each ship that fired a torpedo in it. **A ship with torpedoes left closes on its target**:
where it has one and is out of its torpedo range, it comes in by a quarter of its speed even inside half its reach,
where a gun alone would hold. A ship with a torpedo attack and no `sea_attack` picks a target as one with guns does.
**A ship with torpedoes left looks as far as they reach** (the user's word, 2026-12-15): where it picks a fresh target
(section 4) it takes in a ship that is no submarine and is within the longer of its guns' reach and its torpedo range,
and **its guns hold their fire at a target beyond their reach** - a ship with no torpedo attack fires at whatever it
picked, as the original's does at a target kept from the hour before. Its rounds spent, it looks as far as its guns
again. Until then a ship picked only within its guns' reach, so a submarine whose torpedoes reach 35 and guns 5 found
nothing to fire at.
The rounds a ship has fired are held on the side and are not in the save, as the surprise is not (`enhanced.md`,
*A whole game's replay*).

**How a distance is written.** The original writes a ship's `distance` a hundredfold and whole in the build lists,
and as it stands, cut to one place with "km" after it, on the brigade and unit cards and in a technology's tooltip `[exe]`;
the torpedoes' range is written the same way in each. With the enhanced fix `distance_in_km` the cards, the tooltip and
the lists write it a hundredfold to one place, so a destroyer's 0.065 is 6.5 everywhere, where the original's cards say 0.0 (`CShipDistanceText`).

**A country's torpedoes may be made harder to avoid** (the user's ask): the modifier `torpedo_hit_chance`, `[mod]`
from a technology's line or anything else a modifier comes from, is percentage points the firing ship's country -
its lender's where it is lent - takes off both of a target's chances of avoiding its torpedoes, met by the torpedo
defence or not, each left at nought where it would go below. **And their critical hits made likelier and worse**
(the user's ask): `torpedo_critical_chance`, `[mod]`, is percentage points added to
`OPENHOI_TORPEDO_CRITICAL_HIT_DAMAGE_CHANCE`, and `torpedo_critical_damage`, `[mod]`, is added to
`OPENHOI_TORPEDO_CRITICAL_HIT_DAMAGE_MUL`, each the firing country's in the same way. **What a country's torpedoes
put its own ships at** (the user's ask: oxygen torpedoes that go off aboard): `gun_critical_risk`, `[mod]`, is
percentage points added to the guns' `NAVAL_COMBAT_CRITICAL_HIT_DAMAGE_CHANCE` on a shot at a ship of the country's -
its lender's where it is lent - that carries torpedoes, an `openhoi_torpedo_attack` above nought; and `air_critical_risk`, `[mod]`, is points added
to a bomb's critical chance on such a ship, the ten in a hundred compiled into the original's bombing, `[exe]`
(`bombing.md`). Any other of its ships is critically hit as before. A mod that gives the chance a
figure should give the multiplier one too: with neither the define nor the modifier, a critical hit's multiplier is
nought. Their names in a modifier's list are the mod's `OPENHOI_MODIFIER_TORPEDO_HIT_CHANCE`,
`OPENHOI_MODIFIER_TORPEDO_CRITICAL_CHANCE`, `OPENHOI_MODIFIER_TORPEDO_CRITICAL_DAMAGE`, `OPENHOI_MODIFIER_GUN_CRITICAL_RISK` and `OPENHOI_MODIFIER_AIR_CRITICAL_RISK`, and in a technology's
tooltip the same with `_TECH` for `MODIFIER_`'s place: `OPENHOI_TORPEDO_HIT_CHANCE_TECH`,
`OPENHOI_TORPEDO_CRITICAL_CHANCE_TECH`, `OPENHOI_TORPEDO_CRITICAL_DAMAGE_TECH`, `OPENHOI_GUN_CRITICAL_RISK_TECH` and `OPENHOI_AIR_CRITICAL_RISK_TECH` (the last two red, more being worse), written at the top of the
tooltip, before the unit types' figures (the user's word). Read in an enhanced game alone;
the original drops the keys as it does any it does not know.

**The armour**, on a gun's shot that lands: where the shooter's `naval_ap_attack` is below the target's `naval_armor_value`,
its strength damage is cut by `OPENHOI_SEA_ARMOR_DEFLECTION_STR` and its organisation damage by
`OPENHOI_SEA_ARMOR_DEFLECTION_ORG`, each a share of it - the land's two `ARMOR_DEFLECTION_FACTOR`s are what is
kept, and these what is taken away, so that nought takes nothing. Ships with neither figure, every ship today, are
never deflected.

### 5.2 Manoeuvre - an enhanced game's

*Ours*, on the user's word, each rule a mod's choice in `common/openhoi_enhanced.txt`; every figure a define of
`military` in `common/defines.lua` `[defines]`, with the figure in brackets where the mod gives none. The original's
battle has none of it (sections 2 and 5). `CNavalManoeuvre`.

| choice | what it does |
| --- | --- |
| `carriers_keep_distance` | a fleet with a carrier, not breaking away and its ship with organisation, moves each hour where the original's stands: each ship by its own speed - a quarter of what it is faster than the enemy's average speed further out, to its own reach at most, and a screen (no capital ship, transport or submarine) no further out than the fleet's nearest carrier, so that it stays between the enemy and the carrier - or a quarter of what it is slower nearer, the enemy catching it. Against a side of submarines alone a carrier's fleet neither keeps its distance nor stands, as the original's does: nothing on the surface shows it what to stand off from, so it sails on as any fleet does - closing at its speed while it has no target - into the submarines waiting in its path |
| `speed_positioning` | the side whose surface ships - no submarine on either side - are faster on average adds `OPENHOI_NAVAL_SPEED_POSITIONING_PER_KNOT` (0.01) a knot to its positioning where a ship picks and keeps a target (section 4), to `OPENHOI_NAVAL_SPEED_POSITIONING_MAX` (0.1) at most; worked out as the side fires each hour |
| `naval_roles` | a surface ship that is no capital ship, with a torpedo attack, whose torpedoes are spent (`OPENHOI_TORPEDO_ROUNDS` above nought, every round fired) pulls back by a quarter of its speed to `OPENHOI_NAVAL_SCREEN_WITHDRAW_SHARE` (0.75) of its reach and holds there; a capital ship that is no carrier closes only to `OPENHOI_NAVAL_CAPITAL_HOLD_SHARE` (0.5, the original's half) of its reach. What a fleet's screens give its capital ships is the original's poor screens, which counts where `sea_defence_counts` reads a ship's defence |
| `damage_slows_ships` | a ship's speed, wherever this section and section 5 move it, is its `maximum_speed` less `OPENHOI_NAVAL_DAMAGE_SLOWDOWN` (0.5) of it for each share of its strength lost: at half its strength, three quarters |
| `sighting_sets_distance` | a fleet joining a battle draws up its ships at a share of their half reach (section 2): `OPENHOI_NAVAL_NIGHT_START_DISTANCE` (0.5) at night, unless one of its ships has a `surface_detection` of `OPENHOI_NAVAL_RADAR_START_DETECTION` or more where that define is above nought; times 1 + the province's rain x `OPENHOI_NAVAL_RAIN_START_DISTANCE` (0), as `FIRINGRANGEMODIFIER` works on a reach; between `OPENHOI_NAVAL_LEAST_START_DISTANCE` (0.25) and the whole |
| `sub_ambush` | a submarine that won its surprise - its own under `sub_surprise_per_ship`, its side's otherwise - and while the surprise holds (`NAVAL_COMBAT_SUB_SURPRISE_ROUNDS`) counts only its own distance for its torpedoes, so it reaches any ship within their range of itself. The surprise over, the target's distance counts again |

**Submarines are slow already**: a mod's `maximum_speed` gives them their speed, and nothing of the battle reads a
speed under water apart from it.

**Save and load.** A ship's distance is in the save, so a carrier's fleet that has moved is where it was. The speed
bonus is worked out again each hour. The ambush rides on the surprise, which the save does not keep: a submarine in its
ambush has neither after a load, as the surprise is lost now (section 3).

## 6. The end

`confirmed` (`FINDINGS-seabattle.md`, section 5).

**A side has lost**, asked from the fourth round, the attacker first: it has under 0.01
strength in all, or **its ships average under one organisation**. Its fleets fall back and the
battle is over.

**Falling back.** A beaten fleet goes to the province next to it that is worth most, among
those it may stand in by a way that is not closed to it:

    the port its sea province belongs to, where it may fall back there      10000
    a sea province                                                          1000, and 2000 for
        each province beside THAT one that is land with a naval base of a level or more that
        the fleet may stand in
    the first found is kept, and replaced only by one worth more

It is given the way there and is falling back until it arrives - nobody's enemy, starting
nothing (`landcombat.md`, section 7). **It keeps its order.** A fleet with nowhere to go, or no
way there, is removed from the game.

**Breaking off.** After the round, from the third:

    roll(1000) < rounds fought + 11, or + 21 at night
                 + wind speed x NAVALWINDSPEEDMODIFIER + rain x NAVALRAINMODIFIER:
        every fleet, the attacker's first: its count goes to 1, or up by one
        the first fleet whose count has reached 5 -> the battle is over

A fleet's count also goes up by one every hour once it is above nothing, as the last thing its
side does when it shoots. So **the first roll that passes sets every fleet counting and their
ships opening the distance, and the battle ends at the next roll that passes four hours or more
later** - with nobody beaten and nobody falling back. In the base game the first roll passes
after a day or so of daylight, and about twice as soon by night.

**Leaving by order.** A fleet in a battle that is told to go somewhere is not given the way: the
province is kept, and its count is started. When the count reaches 5 - four hours on - it sets
off, leaves the battle, and is falling back where the other side still has somebody. **And no
fleet leaves a battle at sea in its first four rounds**: until then nothing gives it a path.

**The wait.** A fleet let out of a battle - at its end, or by leaving - starts no battle for
`8 + roll(8)` hours. Entering another sea province ends the wait; being found does not need
it. A fleet that fell back out of a lost battle has none: it is falling back instead.

**The 5 is the fleet's leaders' `disengage_timer` too**: a fleet has counted long enough at 5 x (1
+ the trait), cut to a whole number - so a trait of -0.2 lets it go at 4, and one of -0.1 still
at 4, since 4.5 is cut. The same count is what ends the battle above and what lets a fleet leave
by order.

A battle decided raises its "decided" message (`messages.md`, section 9.1) and fires the on_actions
(`events.md`, section 8), and every battle that ends goes on the list of finished battles (`airmap.md`, section 2;
`CCombatHistory`) - all through `CCombats`, as on land (`landcombat.md`, section 7).

## 7. Trying it, and what is not here

**A trial.** `OpenHOI3.SaveCheck seabattle <install> [attacker] [defender] [seed]` takes the
strongest fleet of each of two countries, puts them at war and in one sea province, has the
first played by a person, and says how it went: the hour of the sighting, where the ships
stood, each day's hits and what was left, and the end. It is not a check - there is nothing to
set it against. With no tags it is Germany against the United Kingdom. On the start date,
with a seed of 1 unless one is given:

    Germany at the United Kingdom,     two heavy and six light cruisers and a destroyer against
    Helgoland Bight:                   the 26 ships of the Mediterranean Fleet, six battleships
                                       and two carriers among them: sighted in the first hour;
                                       positioning 0.85 against 0.18, the German admiral's skill
                                       of 4 adding 0.4 and the British paying 0.8 for their
                                       crowd; the Germans are out of organisation after 14 hours
                                       and fall back to Wilhelmshaven with two fifths of their
                                       strength; a German light cruiser and a British heavy
                                       cruiser sunk
    the United Kingdom at Germany,     the same two with the sides changed: both break off after
    seed 2:                            24 hours; a British destroyer and a German heavy cruiser
                                       sunk
    Japan at the USA:                  five ships against six, sighted after three hours: the
                                       Japanese give way after 18 hours; a Japanese heavy cruiser
                                       and an American destroyer sunk
    Italy at France, seed 3:           eighteen ships against nine: the French give way after 15
                                       hours with four ships left of nine, two battleships among
                                       the five sunk

(Run again once the leaders and the experience of an hour in battle were built;
every figure moved. The trial ends with each side's leaders' experience: the German admiral of
the first goes from 8000 to 11993 in those fourteen hours, a hair short of skill 5.) The crowded fleet is
worth a second look when somebody can watch the original: a side at a low positioning finds few
targets, and what it does shoot at is often its own last ship (section 4).

**In the client** the AI's fleets sail under their own missions (`moving.md`, section 14);
`--sail=ENG:10531` still sends the strongest fleet of a country that can reach that sea province there, and with
`--war=GER:ENG` the player's own fleet has something to find.

**On screen** a battle at sea has the land battle's row in a fleet's panel and the same window
with halves of its own - a list of each side's ships, each ship's picture standing along its
row by its distance: `combatview.md`, section 10. **It has no marker on the map**: the
original's is a land battle's alone, and the one this had at first came from a
sentence of the fact base that was wrong (`combatview.md`, section 8). *Ours:* the readout of a
selected sea province with a battle in it says who fights whom, with how many ships, and how
many each has had sunk.

### Not built

Everything this listed is built: the missions (`navalmissions.md`) - reserve, patrol, intercept,
sortie, the raid on convoys and their escort, with the battle a raid fights, in which the attacker shoots with
`convoy_attack` and nobody is asked whether they have lost - and transport and invasion with carrying
(`transport.md`, sections 7 and 10); aircraft and every kind of bombing (`aircombat.md`, `bombing.md`), and a
carrier's own, sent into its fleet's battle (`transport.md`, section 13.2); what a country knows of a
province, read whole (`intelligence.md`); what a battle gives a leader, with the
experience of every ship (`leaders.md`, section 11); the weather (`weather.md`); and the AI's fleets
(`moving.md`, section 14).

### Not established

- **Nothing here was watched in play.** The order ships are drawn up in and who is shot at decide the
  course of a battle; one hour of them is the original's (below), the rest rests on the reading.
- ~~What the byte the original keeps on a battle and reads in five places is set by.~~ By the
  raid on a convoy, and by nothing else: `navalmissions.md`, section 8.
- What keeps a unit out of a battle for the count the original runs down an hour at a time
  beside the fleet's own wait.

**Set beside the running game** (`reversing/findings/FINDINGS-liveread.md`, section 11): one hour of a battle of six ships against one in November 1937,
from the original's generator at its start, with what a load does not carry put in by hand - each ship's target and its distance, which a load draws up afresh in the
original as here (`reversing/findings/FINDINGS-savedbattle.md`, A.6) - and its experience. Each ship's products, position and distance, both sides' positioning, every
draw and every ship's strength and organisation after the hour are the original's. Breaking off and a battle's first hour were not shown.

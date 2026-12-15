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
game on 2026-11-10 (the end): no savegame at hand had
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
`reversing/findings/FINDINGS-liveread.md`, section 109]. Until 2026-11-16 this rolled out of 10,000 for every looker, so a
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
- **How well a country knows a sea province** is `intelligence.md`'s since 2026-10-14 - made again daily and raised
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
  [exe; `reversing/findings/FINDINGS-liveread.md`, section 126]. Until 2026-11-18 ours asked
  the found fleet's order, which no fleet ever took a raider into a battle by. All of it is
  `navalmissions.md`, sections 3, 4 and 9.

**The looking fleet's leaders' `spotting_chance`** multiplies each pair's figure, as one and
the trait, down the fleet's chain of command (`leaders.md`, section 10).

**A fleet carrying units that are fighting or under way is seen at once**, without a roll - built since 2026-10-15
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
- **Ours, an enhanced game's choice `sub_surprise_per_ship`** (2026-12-13, the
  user's ask: "rolled for each submarine separately so only few subs would get that bonus out of
  entire fleet"), `[mod: common/openhoi_enhanced.txt]`, named under `with` - a mod's choice and no
  fix, and until 2026-12-14 the define `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP`, which nothing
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
  does not name it since 2026-12-14.
- ~~**There is no weather yet**, so its row comes to nothing.~~ Weather is made since 2026-10-15 (`weather.md`).
- **The sea itself is asked by nothing, and it is built so.** `confirmed`
  (`reversing/findings/FINDINGS-combatmods.md`, section 11): the terrain is asked for in a land
  battle alone, so the `attack` and `defence` of a sea terrain - in `map/terrain.txt`, in a
  ship's unit file (`arctic_sea = { attack = -0.25 defence = -0.1 }`) or in a technology's
  block for a ship type - do nothing in a fight, whatever a mod writes. The block's `movement`
  does reach a fleet's speed (`movement.md`). **An enhanced game's choice `sea_terrain_combat`**
  (2026-12-05) asks it: for each ship, the terrain's own figures and the ship's own for that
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

The difficulty setting is built since 2026-11-06 (`frontend.md`, section 4.3).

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
  `friendly_fire_target`** (2026-11-27): the walk stops at the ship the roll points to, so the shots are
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

**An enhanced game's choice `sea_defence_counts`** (2026-12-05, the user's choice of four ways to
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
  (`triggers.md`, section 5.2; counted since 2026-11-16, `reversing/findings/FINDINGS-triggerleaves.md`, section 4.3);
- every ship's notes are taken off it **whole** - a brigade's are divided by a hundred, a
  ship's are not - and neither more than it has;
- **every ship under 0.1 strength is sunk**: out of its fleet, and onto its side's list.

*Ours:* a fleet whose last ship is sunk is removed from the game at once; what the original
does with the empty fleet was not followed.

Built since, each in its own place: a pride of the fleet that is sunk gives the ship that sank it 5 experience, to
at most 100, and fires `on_enemy_pride_sunk` and `on_our_pride_sunk` (2026-10-12; `events.md`, section 8;
`COnActions.PrideSunk`); a round gives each country `NAVAL_DOCTRINE_INCREASE` of a practical (2026-11-18;
`research.md`, section 10; `CCombatPractical`); a transport's damage is shared out over the land units it carries,
and what a fleet can no longer carry goes overboard (2026-10-15; `transport.md`, section 6); and a carrier's
aircraft, which the original sends into the battle from here (2026-10-16; `transport.md`, section 13.2).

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

A battle decided raises its "decided" message (2026-11-22; `messages.md`, section 9.1) and fires the on_actions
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

(Run again on 2026-10-11 once the leaders and the experience of an hour in battle were built;
every figure moved. The trial ends with each side's leaders' experience: the German admiral of
the first goes from 8000 to 11993 in those fourteen hours, a hair short of skill 5.) The crowded fleet is
worth a second look when somebody can watch the original: a side at a low positioning finds few
targets, and what it does shoot at is often its own last ship (section 4).

**In the client** the AI's fleets sail under their own missions since 2026-10-19 (`moving.md`, section 14);
`--sail=ENG:10531` still sends the strongest fleet of a country that can reach that sea province there, and with
`--war=GER:ENG` the player's own fleet has something to find.

**On screen** a battle at sea has the land battle's row in a fleet's panel and the same window
with halves of its own - a list of each side's ships, each ship's picture standing along its
row by its distance: `combatview.md`, section 10. **It has no marker on the map**: the
original's is a land battle's alone, and the one this had until 2026-10-10 came from a
sentence of the fact base that was wrong (`combatview.md`, section 8). *Ours:* the readout of a
selected sea province with a battle in it says who fights whom, with how many ships, and how
many each has had sunk.

### Not built

Everything this listed is built: the missions on 2026-10-10 (`navalmissions.md`) - reserve, patrol, intercept,
sortie, the raid on convoys and their escort, with the battle a raid fights, in which the attacker shoots with
`convoy_attack` and nobody is asked whether they have lost - and transport and invasion with carrying on 2026-10-15
(`transport.md`, sections 7 and 10); aircraft and every kind of bombing (`aircombat.md`, `bombing.md`), and a
carrier's own, sent into its fleet's battle, on 2026-10-16 (`transport.md`, section 13.2); what a country knows of a
province, read whole on 2026-10-14 (`intelligence.md`); what a battle gives a leader on 2026-10-11, with the
experience of every ship (`leaders.md`, section 11); the weather on 2026-10-15 (`weather.md`); and the AI's fleets on
2026-10-19 (`moving.md`, section 14).

### Not established

- **Nothing here was watched in play.** The order ships are drawn up in and who is shot at decide the
  course of a battle; one hour of them is the original's (below), the rest rests on the reading.
- ~~What the byte the original keeps on a battle and reads in five places is set by.~~ By the
  raid on a convoy, and by nothing else: `navalmissions.md`, section 8.
- What keeps a unit out of a battle for the count the original runs down an hour at a time
  beside the fleet's own wait.

**Set beside the running game, 2026-11-10** (`reversing/findings/FINDINGS-liveread.md`, section 11): one hour of a battle of six ships against one in November 1937,
from the original's generator at its start, with what a load does not carry put in by hand - each ship's target and its distance, which a load draws up afresh in the
original as here (`reversing/findings/FINDINGS-savedbattle.md`, A.6) - and its experience. Each ship's products, position and distance, both sides' positioning, every
draw and every ship's strength and organisation after the hour are the original's. Breaking off and a battle's first hour were not shown.

# Sectors: the AI's commands kept together

**Section 6, the sticky corps, is built** (`CStickyCorps`); the sectors, sections 3 to 5, 7 and 8, are not. **All of it is ours**: the original
has nothing like it. It is a **choice** of an enhanced game,
`front_sectors`, off unless the mod names it under `with`; without it, and in a faithful game, the AI places its
divisions as `moving.md` and `agents.md` have it.

With it, each army group, army and corps under a theatre is given a stretch of the theatre's line, its **sector**, and
its divisions fill the places there before any others. **How many divisions a province wants does not change**, nor how
that is worked out: only which division goes.

Decided by the user:

- What a province needs is worked out as before.
- A division is brought to its corps rather than put under a nearer one. **A corps is sticky and not locked**: past a
  threshold a division may change it (section 6). At first corps were to be kept intact whatever came.
- A gap may fill a little more slowly than without the choice, but **in a breakthrough the nearest division goes**,
  whoever commands it.
- It holds in peace and in war, and for a headquarters a player hands to the AI.

## 1. What it mends

Two faults, both measured with `SaveCheck cohesion` (`savecheck.md`) on a BlackICE game nobody played:

1. **Placing.** From January to April 1936 Germany put none of its 22 divisions under another corps, and still the share
   of a division's nearest that are of its own corps fell from 91% to 20%, where dealing them at random gives 17%. The line
   (`moving.md`, section 7.3) never asks who commands a division. **At peace it does not ask how far away a position is
   either**: step 6 goes by how full the position is and by terrain, so a division is sent across the whole theatre.
2. **Commands taken apart.** In a war divisions do change corps: 282 of the Soviet Union's 625 from April to July 1942, 87
   of them with their theatre. **The balancing between theatres** (`agents.md`, 10.2) does nearly all of it: 3313
   of the 3641 times a division was taken from its corps in those three months, over the whole world. The sort after a theatre is made or
   dropped (2.1) did 233, the filling of commands (4.2) 94, and coming ashore 1.

Sections 2 to 5 are for the first, section 6 for the second. Neither is enough alone: a sector is of no use to a corps
whose divisions are given away.

## 2. Terms

- **The agent** is a theatre's, or that of a headquarters a player handed to the AI. Its unit is the top of what follows.
- **The positions** are the line's, with each one's **want** after every step that sets it: the scores, the rest given out,
  a prepared front's least and the supply cut (`moving.md`, 7.3, steps 1 to 5; 11.8).
- **A command** is a corps, an army or an army group under the agent's unit with a strength of one or more.
- **A command's strength** is the number of divisions below it, at any depth, committed and held back alike, so that a worn
  division held back does not move a boundary. Left out: those led by a garrison brigade, airborne ones while the agent has air
  transports, those the sealift or a drop has claimed, and those that cannot walk to the command's sector.
- **The parts of a command** are the commands directly under it. A corps may stand directly under the theatre, beside an army group:
  both are parts of the theatre, each by its strength.
- **A free division** has no corps, or cannot walk to its corps' sector. It belongs to the lowest command above it whose sector
  it can walk to, or else to the agent's unit, whose sector is the whole line.

## 3. Cutting the line

From the top down: the whole line among the parts of the agent's unit, then each part's sector among its own parts, down
to the corps. Every position has one owner at each level that has parts. A position that wants nobody is owned too, and
weighs nothing.

### 3.1 Pieces

The positions fall into **pieces**: two are of one piece where an edge that is not impassable joins them. With several pieces,
the parts are shared out first: strongest first, equals by unit number, each goes to the nearest piece it can walk to whose
want not yet covered is at least half its strength; with none such, to the one with the most want uncovered. A piece no part was given
belongs to the part standing nearest.

### 3.2 One piece among several parts

By halving, until one part is left, which has it all:

1. **The two ends**: the position the most steps from the piece's lowest-numbered one, and then the position the most steps from
   that; equals by the lower number. Steps go over the piece's own positions.
2. **The positions in order** along the line: by steps from the first end less steps from the second; then by
   steps from the first; then by number.
3. **The parts in order**: by the map distance from the middle of a part's divisions to the first end, less that to the second; then by unit
   number. So each is given the stretch nearest where it already stands.
4. **The parts are cut in two** where the strengths of the two halves are nearest equal, the earlier cut of equals, each half
   holding at least one.
5. **The positions are cut in two** where the first half's share of the wants is nearest the first parts' share of the strength, the
   earlier cut of equals, each half holding at least one position while there are two.
6. Each half is cut again from step 1, with ends of its own; one that fell apart is shared by 3.1.

New ends at every cut are what lets this work on a front that is no line: a ring is cut into two arcs, and each arc is
then a line. Where a piece has fewer positions than parts, the parts left over share the last position.

An example, of one piece of six positions in a row wanting 2, 1, 2, 1, 2 and 2, and two corps of five divisions: the
strengths are equal, so the cut is where the wants before it come to five of ten, after the third. The first three are
the corps' that stands nearer the first end.

## 4. Keeping the sectors

**A sector lasts.** Cut afresh every day, the boundaries would move with every want and the divisions with them.

- **Every pass of the line**, the sectors follow the positions. One no longer in the line is dropped. A new one goes to
  the corps that owns the most positions beside it; equals, to the one with the least want for its strength, then by
  number. One with no owned position beside it goes to the corps standing nearest. So an advance widens the sector of the
  corps that made it.
- **On the full pass**, once a day, each command with parts is asked, the top first, whether its sector is to be **cut
  again**, by its parts alone:
  - at once where it has never been cut, or a part has strength and no position while there are positions enough;
  - where its **misfit** is over `OPENHOI_SECTOR_MISFIT` (0.25) and its last cut is `OPENHOI_SECTOR_RECUT_DAYS` (7) days
    old or more.

  The misfit is half the sum, over the parts, of the difference between a part's share of the wants and its share of the strength.
  Two equal corps with 70% and 30% of the wants have a misfit of 0.2.
- A command cut again has everything below it cut again. One that is not leaves the others alone: two corps out of
  balance in one army move nobody in the next army.
- A corps that is gone leaves its positions to the parts beside it, as new ones.

Both defines are `[defines]`, read where the choice is on. The rules are hardcoded.

## 5. Who goes where

**The step** between a division and a position is 0 in its own corps' sector, 1 in its army's, 2 in its army group's and 3
anywhere else. For a free division it is 0 in the sector of the command it belongs to and 3 elsewhere. A level that is missing
is passed over: a corps directly under the theatre has 0 and 3.

**Every test of `moving.md`, 7.3 still holds**: the cap, reach by land, may it leave, the allied-soil budget, a battle, the
hostile routes, the sealift's. The step only orders those that pass.

### 5.1 An emergency

A position is an **emergency** where the frontier is at war, it wants a division, nobody stands in it, and an enemy land
unit stands beside it across an edge that is not impassable. For it the step counts as 0 for every division, so the
original's keys alone decide and the nearest goes. A position is asked as the pass counts it, and is no emergency once a division
is bound for it that will be there within a day.

### 5.2 Sending each division (step 6)

A division that has to go somewhere takes, of the positions it may go to:

1. first one still short of its want, by the lowest step, then by the original's key;
2. with none short, one with room under its cap, in the same order.

**At peace the distance is part of the key**, as at war: the distance times (have / want + 0.1). The original's order
among a corps' own few positions would otherwise still be blind to it. A position where the division already
stands is taken at once only if its step is 0 or nothing short has a lower one. A position it can reach only by sea keeps the step 3.

### 5.3 Filling a short position (step 7)

The candidates are ordered by the **change** each would make, its step at the position less its step where it is bound,
the lowest first, then by the original's key. One bound for no position counts as 3 there. So a position calls first for the
divisions that are away from home and belong here, then for those no better off where they are, and takes one out of its own
sector last. The rule that a position pulls only from a fuller one stands.

### 5.4 Relief: two divisions change places

Steps 6 and 7 leave a division alone where it is wanted, whoever's sector it is, so they would never mend what is already mixed.
**A new step 8, on the full pass only**, after them: two divisions bound for different positions change places where the sum of
their steps comes out lower. Each position keeps the number it had.

- Both are at rest, committed, no garrisons, at half their organisation or more, may leave strictly, and can reach the
  other's place by land; neither has been relieved in this pass.
- The pair with the greatest gain first, then the least distance between the two places, then by unit number.
- **At peace** at most half of the divisions standing in a position leave it in one pass, and at least one may.
- **With the frontier at war**, only between places at most `OPENHOI_SECTOR_RELIEF_DISTANCE` (400) of the game's kilometres apart
  `[defines]`, with no land battle in or beside either; at most one leaves a position, and while one relieved is on its way to
  or from it no other does; and a position with an enemy land unit beside it must have two or more standing.

Every exchange lowers the sum of the steps, so the relief by itself comes to an end. Three divisions each in the next one's
sector are sorted too, two at a time.

**What it cannot mend**: a line at war with one division in each province and the enemy beside all of them. There nobody is
relieved, and a corps comes together only as gaps are filled.

## 6. Sticky corps

A division stays with its corps unless staying has plainly failed, or a theatre is in real need. It holds for every corps,
one made in play as much as the history's, which the game does not tell apart.

### 6.1 Filling commands (`agents.md`, 4.2)

A division whose commander is a corps stays under it, out of radio reach or not and however many the corps has, but where
**all** of this holds, asked once a week, at the hour commands are filled:

- it stands further than `OPENHOI_CORPS_STICKY_DISTANCE` (400) of the game's kilometres from the middle of the corps' other
  divisions, by where each is bound;
- another corps of the agent with room has the middle of its divisions at most `OPENHOI_CORPS_STICKY_SHARE` (0.25 with the sectors) of that distance away;
- it is at rest and in no battle - and, once there are sectors, stands outside its corps' sector.

Once a week is a day of the year divisible by 7, so it needs nothing in the save. The nearest such corps takes it. So a division 600 km from its corps goes to one within 150 km, and one 300 km away goes to nobody:
the sectors bring it home. A corps under an army and an army under an army group are kept by the same test, with the middles of
their own divisions. A unit with no such commander looks for one as before, and making commands (4.1) is unchanged.

**Until the sectors are built the share is nought where a mod gives none, so nobody leaves.** With 0.25 and no sectors, the three
months from 1 April 1942 took 1078 divisions from corps that were scattered to begin with, where the original's rule took 94.

Asked weekly, and only of a division the relief has not brought home, so the sectors have had their chance first. A higher distance or a
lower share makes corps stickier; a share of 0 locks them.

### 6.2 The balance of the theatres (10.2)

1. **Whole corps first.** A corps' score is the mean of its divisions', it may go only where every one of them may, and it
   counts as many as it has. The best one no larger than what is still to be given is taken, again and again; then
   divisions with no corps, one at a time.
2. **Then a corps may be split, only for a theatre in real need**: while the taker has less than `OPENHOI_CORPS_SPLIT_NEED` (0.5) of
   the divisions it needs, those taken so far counted. Single divisions go, the one furthest from the rest of its corps
   first, so the corps that loses it is the one that had it least; equals by the original's score.
3. What is still left over is not given.

So a small theatre that needs two divisions and has none gets one, and with it stands at half its need; the second waits for a corps
or a division without one.

**The mobile grab** (step 4) takes a corps where at least half of its divisions are mobile, and no mobile division out of
any other.

### 6.3 The sort (2.1)

A corps is placed by the theatre most of its divisions stand in, equals by where its headquarters does, and no division is listed
whose corps has a theatre. An army or an army group is still parted from a corps in another theatre.

The player's own rearranging of a headquarters he handed over is never undone.

The three defines are `[defines]`, read where the choice is on; the tests are hardcoded.

### 6.4 What it gives

*Measured*, BlackICE with nobody at it from 1936, the quarter from 1 April 1942 played once without the choice and once with
it (`savecheck.md`, `headless` with `attaches=`, and `cohesion`):

| | without | with |
| --- | --- | --- |
| divisions taken from their corps, the whole world | 3,641 | 12 |
| - by the balance of the theatres | 3,313 | 9 |
| - by the sort | 233 | 0 |
| - by filling commands | 94 | 0 |
| - on coming ashore | 1 | 3 |
| Germany's divisions under another corps after it | 124 of 375 | 0 of 372 |
| the Soviet Union's | 305 of 628 | 24 of 632, 22 of them of a corps that is gone |
| Japan's | 34 of 218 | 14 of 217, 12 of a corps that is gone |
| Italy's | 33 of 205 | 1 of 204 |

So it was the balance that took corps apart, and hardly the radio's reach. No theatre of the great powers had less than half its need at the
end, in either game. **On the map nothing is closer together yet** - Germany's share of nearest units that are
sisters 4% without and 2% with - which is what the sectors are for.

## 7. What is kept, and saved

The sectors decide later moves and cannot be made again from the state, since a cut depends on where the divisions stood that day. So
they are **in the save**: for each corps its positions, and for each command with parts the day of its last cut, under a key of
ours that begins with `openhoi_`. The steps, strengths and misfits are worked out as they are asked. A division on its way in a relief needs no mark:
its position's have and standing differ while it marches.

A game saved without the choice and played on with it has no sectors, and its first pass cuts them. All of it is
worked out inside the AI's marked steps and changes the game by the commands the line and the ladder post already (`replay.md`,
section 3).

## 8. Seeing it

The AI debugger (`aidebug.md`) gets the sectors on the map, a colour to each corps and a heavier edge between armies, and in the journal
the step of each division sent or pulled, each relief, and each cut with the misfit that caused it.

## 9. Not in this piece

- **The reserve** (`moving.md`, sections 2 and 7.5): held back one by one and placed on the nearest ground behind the line. Next: each
  army's behind its own sector.
- **The attack** (section 11) picks single divisions beside the target. After that: those of one corps
  first, and mobile corps on the plan's axis.
- **Garrisons**, the **sealift** and **invasions** are left as they are. A division shipped away keeps its corps and is free
  where it lands.

## 10. In which order it is built, and when it is right

1. **Section 6**, with a count in the journal of what puts a division under another corps, before and after.
2. **Sections 3, 4 and 7**, with the debugger's map, moving nobody yet.
3. **Sections 5.1 to 5.3**, then **5.4**.

Tests: the cut on a row, a ring, a blob, two pieces, and with more parts than positions; the same sectors whatever order the units
are walked in; a new position's owner; a want moved by one cutting nothing; an emergency taking the nearest; no relief
that empties a position.

On whole games, the choice on beside off from one start:

- **`cohesion`**: Germany's divisions of a corps at 45% or more by July 1939, against 7% without; at most one
  division in twenty under another corps in a quarter, in war too, against 45% of the Soviet Union's in 1942. The 45% is a first aim and not worked out: sorting by exchanges between corps, which the choice
  does only past its threshold, gives 63%.
- **The marches**: divisions on the move on an ordinary day of peace not above today's once the first month is over. More than that
  and the sectors do not hold still.
- **The front**: its coverage (`agents.md`, 8.4) and how long an emergency stands empty, not noticeably worse; the course of the war beside a run
  without, several of each, since two games part by chance alone.
- **Supply**: provinces short of it, as corps standing close may crowd one road.
- `reload` with the game going on the same after a load, the replay, and the speed by `profile` on a late, large war.

## 11. Not settled

- **Whether half of its need is enough for a small theatre** (6.2), or it should be let split corps for more.
- **The balance passes the same units to and fro between the Soviet Union's theatres**, as the original's rule does too: in the quarter of 6.4,
  without the choice 398 units changed theatre 10.8 times each on average, one of them 50 times; with it 71 units 11.6 times,
  now whole corps at a time. A corps that changes theatre changes sector, so this would undo the sectors and wants damping before they come -
  a corps staying some days in a theatre it was given to, or a theatre giving only what it has beyond its need by a margin.
- The figures of all the defines are guesses until the runs have been made.

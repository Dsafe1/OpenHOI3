# Sectors: the AI's commands kept together

Built: the sectors (`CFrontSectors`, `CSectorCut`, `CGarrisonPosts`, `CSectorHomes`, `CSectorRelief`, `CSectorTakeover`, `CCommandPosts`), the open front (`CUnitMayLeave.LeavesOpen`), the corps of what sails (`CSealiftCommands`), the sticky corps (`CStickyCorps`) and who stands in another's sector (`CSectorAdoption`).
**All of it is ours**: the original has nothing like it. It is a **choice** of an enhanced game,
`front_sectors`, off unless the mod names it under `with`; without it, and in a faithful game, the AI places its
divisions as `moving.md` and `agents.md` have it.

With it, each army group, army and corps under a theatre is given a stretch of the theatre's line, its **sector**, and
which division goes to a place hangs on how far the place is from its sector. **How many divisions a province wants does not change**, nor how
that is worked out: only which division goes.

Decided by the user:

- What a province needs is worked out as before.
- A division is brought to its corps rather than put under a nearer one. **A corps is sticky and not locked**: past a
  threshold a division may change it (section 6). At first corps were to be kept intact whatever came.
- A gap may fill a little more slowly than without the choice, but **in a breakthrough the nearest division goes**,
  whoever commands it.
- It holds in peace and in war, and for a headquarters a player hands to the AI.
- **No two corps share a place while there are places enough**; several stack only where everybody on the block has a single one.
- **A division leaves a front at war only once another has come**: no stretch is left open for a garrison or a front at peace.
- **A division shipped elsewhere changes to a corps that is there or goes there**, before it sails.
- **Headquarters stand as near the front as their level allows**: a corps' one or two provinces behind it, an army's three or four, and so on.
  **One with no stretch of the front, or on guard alone, stands in the middle of its divisions.**
- **A corps moves into its own sector although others hold it**, and those are freed once it has come.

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
  a prepared front's least and the supply cut (`moving.md`, 7.3, steps 1 to 5; 11.8). **The garrison posts are positions with them**: each province the agent wants a garrison in,
  with the divisions it wants less those led by a garrison brigade that hold it. Where only the line was shared out, a mountain corps on garrison
  duty in the Alps had its sector on a front none of its divisions stood at.
- **A command** is a corps, an army or an army group under the agent's unit with a strength of one or more.
- **A command's strength** is the number of divisions below it, at any depth, committed and held back alike, so that a worn
  division held back does not move a boundary. Left out: those led by a garrison brigade, airborne ones while the agent has air
  transports, and those the sealift or a drop has claimed.
- **The parts of a command** are the commands directly under it. A corps may stand directly under the theatre, beside an army group:
  both are parts of the theatre, each by its strength.
- **A holder** is a command with no parts. Only holders keep positions; the sector of a command above is theirs together.
- **A division's distance from home** at a place, in the game's kilometres, is from the place to the nearest position of its
  commander's sector, nought in the sector. **It is nought everywhere** for a division directly under the agent's unit, and where the commander has
  no position, as in a theatre with no front. Gathered about the middle of its own divisions, which every move shifts, such a corps never settled: at home in the
  United States a fifth of the divisions were on the march for good.

## 3. Cutting the line

From the top down: the whole line among the parts of the agent's unit, then each part's sector among its own parts, down
to the holders. A position that wants nobody is owned too, and weighs nothing.

Whole numbers only, and the same whatever order the units and positions are walked in.

### 3.1 Blocks of land

The positions are of one **block** where one can walk between them. With several blocks **the holders are shared out first, each to the block more
than half of its divisions stand on** - with none, that of its sector, or with no sector that of the most of them - however little that block wants:
its divisions could never walk to another. One on a block with no position goes, the strongest first, equals by unit number, to the block with the
most uncovered. A block nobody was given belongs to the holder nearest to it. Then each block is cut from the top down among the commands with a
holder on it, each with the strength it has there; so an army may have a stretch in East Prussia and one on the Oder.

### 3.2 One block among several parts

**The places in their order along the front** first, one order for the whole block that every cut in it uses: the shortest way through all the
line's positions from one end to the other, wherever the ends come to lie, by the straight distances on the map. It is made of a
round trip - each time the position furthest from it let in where it costs least - opened, and shortened by turning stretches of it round and by moving one to three places
elsewhere until neither helps, thirty times over at the most. The garrison posts are let into it afterwards, each where it lengthens the way
least, the line's own order left alone. The end with the lower number comes first.

A stretch of that order holds together on the ground, whatever way the front bends. Two ways that did not: ordering the places by how much nearer
they are to one end than to the other, which mixes the two sides of a salient; and a round trip left as one, whose way back picks up every other place.

Then the parts, each standing where the middle one of its places in that order was - with none on this block, at the place nearest to the middle of its divisions - and equals by unit
number, are given stretches by halving, until one part is left, which has it all:

1. **The parts are cut in two** where the strengths of the two halves are nearest equal, the earlier cut of equals, each half
   holding at least one.
2. **The places are cut in two** where the first half's share of the wants is nearest the first parts' share of the strength, the
   earlier cut of equals. **Each half holds as many places as there are holders in it**, while there are as many as holders in all; with fewer,
   no half holds more places than it has holders. Where none wants anybody each counts as one. **The cut is moved
   to a gap near it**: where another cut off that share by no more than a fifth of the wants has its two sides more than 200 kilometres apart, and
   further than this one, the widest such - so that nobody holds the end of a far-off stretch with his own.

So nobody shares a place while there are places enough, and where there are not, nobody has two.

A part stands where its **sector** was and not where its divisions are, so a new cut moves the boundaries and leaves the
order. By the divisions, scattered as they are, each cut dealt the front out afresh.

An example, of one block of six positions in a row wanting 2, 1, 2, 1, 2 and 2, and two corps of five divisions: the
strengths are equal, so the cut is where the wants before it come to five of ten, after the third. The first three are
the corps' that stands nearer the first end.

### 3.3 In one piece

Whether a stretch holds together is asked of the map and not of the order of 3.2. That order is one way out of many through places spread over the land, and it comes out
another way round when a garrison post is added or dropped. **Two places of a block are next to each other where no third lies inside the circle drawn on the straight way
between them.** That joins the whole block, a line or not. A command's places fall into **pieces**: two are of one piece where one comes from one to the other over places of the command's.

The **scatter** of a block counts every piece more than one: four for a corps', two for an army's, one for an army group's. The agent's own unit holds it all and is not asked.

## 4. Keeping the sectors

**A sector lasts.** Cut afresh every day, the boundaries would move with every want and the divisions with them.

- **Who lost all he held to the front's moving on has first call on the new places**: the pair of command and place with the least way first, from the middle of
  what was lost and from the middle of the divisions together, at most 600 kilometres for the two. Without it whoever kept a place beside the new ones took all of a front that had leapt.
- **Every pass of the line**, the sectors follow the positions. One no longer in the line is dropped. A new one goes to
  the holder that owns the most positions beside it; equals, to the one with the least want for its strength, then by
  number. One with no owned position beside it goes to the holder whose divisions are nearest. So an advance widens the sector of the
  corps that made it.
- A command that has never been cut is cut at any pass, and so is the whole line where none of it is held any more. **Once a day**, at the hour of the country's full pass, each command with parts is asked, the top first,
  whether it is to be cut **again**, where its last cut is `OPENHOI_SECTOR_RECUT_DAYS` (7) days old or more and
  - a part has no position while there are as many as parts, or
  - a holder stands on another block than its sector's, and the command has positions there, or
  - a part's stretch is **in pieces**: of its places on a block more than a quarter lie outside the largest piece (3.3), and a new cut would leave half the scatter at the most, or
  - its **misfit** is over `OPENHOI_SECTOR_MISFIT` (0.25), and a new cut would bring it back within that, or down by a quarter.

  **What a new cut cannot mend is no cause for one**, or it is cut again every week for ever. *Measured* in a game played from 1936: six cuts of the whole German line one week after another in March
  and April 1939, each scattering what the last had joined; none with this rule and the exchanges judged by the map. Up to 7 September 1939 the whole line was cut 21 times without and 9 with them.

  The misfit is half the sum, over the parts, of the difference between a part's share of the wants and its share of the strength.
  Two equal corps with 70% and 30% of the wants have a misfit of 0.2. It is worked out block by block, and the largest counts.
- **After a cut**, what it leaves in pieces is mended the same day, by the rule below.
- **With the agent's frontier at war** a cut costs marches in the midst of the fighting, and it is asked for less: the misfit has to be over twice the define, and a stretch in
  pieces is no cause by itself, since a pocket falls to pieces by itself. It has the rules of 4.1 besides.
- **A holder come from elsewhere, with none of the line, is let in between two others** in the order of 3.2, at any pass, and nothing is cut again. Where: beside one of its own army
  if the block has any, else between two armies and not within one; then the same for the army group. Among those places, and whoever on the block has two places or more
  and so can make room, the pair with the highest figure: what is wanted of each division of the one that makes room, divided by 100 and the kilometres from the newcomer's divisions to the
  place, and by 4 and the number of holders between the two. **Beside it**, the newcomer takes that end of its stretch, as much of the wants as its share of the two's divisions, each
  keeping a place at least. **Further off**, the one that makes room gives one place and each between them passes one on. So the armies stay whole and nobody moves by more than a place.
  Where nobody has two, it shares the nearest place, of its own army's if that has any. **Once a day** the same is asked for one whose every
  place is shared, or whose stretch is all on another block than it stands on.
- **Once a day the corps, the armies and the army groups are brought together**, block by block, while anything makes the scatter of 3.3 less. The first of these that does, each time the one
  that takes away the most, the nearer of equals:
  1. **a place is passed on** to a holder next to it, by one that keeps others;
  2. **two holders of different armies exchange their stretches**, at most 200 kilometres apart;
  3. **two whole armies change over**, at most 400 kilometres apart: all the two hold is cut afresh between them, one or the other first along the front, each one's corps in the order they had. That no
     sooner than `OPENHOI_SECTOR_RECUT_DAYS` after the last cut or the last such change, and with the frontier at war only while none of the agent's divisions is in a battle.

  Nobody with a division in a battle or a shared place takes part. The distances are between the middle places. Each change leaves less scatter, so it comes to an end and nothing goes to and fro. Two armies
  exchanged daily in a moving campaign had the divisions turn back three times as often, *measured* in April 1940.
- **Once a day the neighbours even out**, along the order of 3.2: where two stretches meet, the place at the end of the one with more wanted of each of its
  divisions goes to the other, if the harder pressed of the two is pressed a fifth less for it. Again and again until none does; nobody gives his last place,
  a shared one stays, and so does one whose going would leave more scatter. So a crowded stretch narrows from corps to corps as more arrive. In these rules a place counts ten times what it wants and one more.
- A command cut again has everything below it cut again. One that is not leaves the others alone: two corps out of
  balance in one army move nobody in the next army.
- A corps that is gone, or has no divisions left, leaves its positions to those beside it, as new ones. One that comes to have
  commands below it hands them its positions.

Both defines are `[defines]`, read where the choice is on. The rules are hardcoded.

### 4.1 In a campaign

A front that advances every day runs from under the divisions, and the order the sectors had soon says little of who is where. So with the agent's frontier at war the
sectors are also held against the divisions. The **burden** is the distance of each command's divisions from its stretch, middle to middle, in kilometres and
summed over the divisions, and 1500 for each piece the scatter of 3.3 counts.

- **Two commands exchange their stretches**, once a day and however far apart, where that brings the divisions nearer by 25 kilometres each and lessens the burden by as much. The greatest gain first.
- **The whole line is cut again** three days after the last cut or later, where each command put in the order its divisions stand in would leave the burden a fifth less. Any other cut made at war takes that order
  too where it leaves the smaller burden.
- **A change that brings an army or an army group together** (the three above) is made only where it does not cost more in distance than the pieces count for.
- **A command without a place takes the nearest** one, up to 300 kilometres off, of a command that has others, and nobody moves on for it. By the rule of peace one was handed on along the line,
  through as many as 57 corps at once.

*Measured* before these rules: Germany 15 weeks into a war with the Soviet Union, 14 of 323 divisions in their corps' sector and 110 more than 300 kilometres from it, one army with two corps at Leningrad and two in the Ukraine.
The figures are hardcoded.

## 5. Who goes where

**Every test of `moving.md`, 7.3 still holds**: the cap, reach by land, may it leave, the allied-soil budget, a battle, the
hostile routes, the sealift's. The sectors only order those that pass.

### 5.1 An emergency

A position is an **emergency** where the frontier is at war, it wants a division, nobody stands in it or is bound for it, and an enemy land
unit stands beside it across an edge that is not impassable. For it no distance from home counts, so the
original's keys alone decide and the nearest goes.

**Any other position short of its want** (step 7) takes a division from another that wants it only where that one stays as well filled without it as this
one gets with it, have over want each. The original asks with the share this one had before it took anybody, so where there are too few for all, short places
strip each other every three hours.

### 5.2 Sending each division (step 6)

A division that has to go somewhere takes a position still short of its want before one that only has room under its
cap; then the lowest key. **In the key, the original's distance has twice the distance from home there added**: a
kilometre away from the sector weighs as two on the march. At peace, where the original asks no distance at all, the key has it as at war:
distance times (have / want + 0.1). A position the division already stands in is taken at once only in its own sector.

**A division no position has room for** goes to the second ring in the original, to a province drawn by its number, the same each time. Here it goes
where the sum is least of its distance from home twice, the way there a quarter, and 25 kilometres for each committed division there or bound there. It
stays where it is bound while that is within 100 kilometres of the best, by the same measure. One whose corps holds garrison posts alone goes to one of those. By the
original's rule the division went back to its province three hours after every relief, and did so each day. *Measured* on Germany in the west,
five days from 1 November 1939: 76 reliefs with the original's rule, 14 with this one. The figures are hardcoded.

### 5.3 Filling a short position (step 7)

The candidates are ordered by the way there, plus twice what it takes them further from home than where they are bound - less twice what
it brings them nearer; then by the original's key. The rule that a position pulls only from a fuller one stands.

### 5.4 Relief: two divisions change places

Steps 6 and 7 leave a division alone where it is wanted, whoever's sector it is, so they never mend what is already mixed.
**Once a day, after the line, the garrisons and the reserve are placed**, two divisions change places where both together end up nearer home, by
`OPENHOI_SECTOR_RELIEF_GAIN` (100) kilometres or more. **They change duties with the places**: one that was a garrison, or
held back, hands that over. So the line, the garrisons and the reserve keep their numbers, and so does every province.

- **Who**: any division of the agent's led by no garrison brigade - on the line, a garrison or held back, at rest or already marching - with half
  its organisation, in no battle and not retreating, not the sealift's or a drop's. Of one marching, the place is where it is bound. Most of an army
  in the field is on the march on any day, so a relief of resting divisions alone did next to nothing at war.
- **Which two**: of different commanders, on one block of land. With different duties, both mobile or neither, no militia or police
  division, and where one is held back both at 75% strength and 90% organisation.
- **One of the two at least ends within `OPENHOI_SECTOR_RELIEF_DISTANCE` (400) kilometres of its sector.** Else a landing at one port, all the front
  a continent has, sent the garrisons of the whole United States past each other.
- **The march**: four times the kilometres nearer home at least what both march more than they would have. The greatest gain first, then the least
  marching, then by unit number.
- **At peace** at most half of the divisions standing in a position leave it in one pass, and at least one may.
- **With the country at war** neither marches more than `OPENHOI_SECTOR_RELIEF_DISTANCE` kilometres further.
- **With the agent's frontier at war** one that stands in its place leaves it only
  where there is no land battle in or beside it and, with land an enemy holds beside it, two or more stand there; and
  one a day leaves a province.

Every exchange lowers the sum of the distances from home, so the relief by itself comes to an end.

**What it cannot mend**: a line at war with the enemy beside it in numbers, since one that stands there may leave only where more divisions
rest than enemy units face them. 5.8 does.

### 5.5 The reserve

A division held back is placed on the ring behind the line (`moving.md`, section 7.5) with twice its distance from home there added to its key.

### 5.6 The headquarters

In place of the original's rule - in the middle of its subordinates, and moved only once out of reach (`agents.md`, 6.4) - a headquarters stands
**behind its command's stretch of the line**, wherever the original would ask where it is to be:

| | provinces behind the line |
| --- | --- |
| a corps | 1 to 2 |
| an army | 3 to 4 |
| an army group | 5 to 6 |

- The provinces are counted over friendly land from the nearest position of the agent's line, whoever's.
- In that band it takes the place with the least mean distance to the positions of its command, all below it counted. One beside foreign land
  counts 1000 kilometres further, one with the poor roads the original shuns too is taken only where there is no other. On the block it stands on, and only
  where it can walk.
- **Where the band has no ground**, as on an island, the next province nearer the line, then those further back.
- It stays where it is unless another place is nearer by more than 50 kilometres.
- **A command with no place of the line, or more garrison posts than places of it**, stands in the middle of its divisions by where each is
  bound, all below it counted that are on the land it stands on: the friendly province nearest that point, not beside foreign land nor with poor roads
  where there is another. It too stays unless another is nearer by more than 50 kilometres. At first it stood among its posts, and one with no
  sector was left to the original's rule, which moves a headquarters only once a subordinate is out of its reach.
- One with no division under it stands where the command it is of would. **The theatre's own headquarters is placed as in the original**, and
  so is one with none of its divisions on the land it stands on.

The figures are hardcoded.

### 5.7 No open front

**The last division at rest beside land an enemy at war holds does not leave it**, whatever pass would send it - to the line, a garrison, the reserve, a relief or the
sealift - and is not picked as a garrison. Beside is across any edge that is not impassable. One on its way out, or passing through, holds
nothing, so of two only one may go, and a division of a friendly country at rest there will do. So a front at war is given up only as each replacement arrives.

- **Not kept by it**: an attack, a retreat and a fall-back, which leave a province for other reasons.
- **One sent to an emergency (5.1) may go** where no enemy land unit stands beside its own place: the enemy can walk into the other today.

The original asks how many stand beside the enemy only of a front's own agent and not of a theatre's (`agents.md`, 7.2), so there the line's last one left for a garrison
post. The rule is hardcoded.

### 5.8 A corps takes over its sector

On a front an enemy faces in numbers the relief (5.4) moves nobody, and the line keeps a division wherever it is wanted (`moving.md`, 7.3). So
the corps whose sector it was waited behind it or stood guard elsewhere, and other corps' divisions held its places for good. **With the
agent's frontier at war, once a day after the relief**, for each place of the line that wants a division and has no land battle in or beside it:

1. **One of the sector's own corps marches in**, although the place is full: the nearest of its divisions that is outside its sector, not
   more than `OPENHOI_SECTOR_RELIEF_DISTANCE` (400) kilometres away, on any duty - waiting, held back or a garrison. One that holds a place of the line
   elsewhere goes only where enough rest there without it. One to a place at a time.
2. **It changes duties at once** with the division at rest there that is furthest from its own sector. As in 5.4: one from the reserve has to be fit,
   no militia or police division comes from a garrison, and no mobile division is left on guard for one that is not.
3. **Once it stands there the others may leave**, one by one, while more rest there than the place wants. Each goes to its own sector, first to a
   place short of its want, else behind it (5.2). One of the sector's own stays, however full the place is, while others are there to go.

**No step sends a division where another would send it away again**, or it turns round every day and arrives nowhere:

- Another corps' division goes neither by the line fill nor by an exchange to a place that would let it go at once: one where the sector's own has come and as many
  rest as are wanted. Those at rest are counted as the line counts them, without the ones held back.
- One called up from the reserve is the line's from then on, also where the one it replaces was held back too; and by an exchange (5.4) none that
  is to be held back goes to a place of the line. The reserve would call it back.
- One on its way into its own corps' stretch is not picked for the reserve on the march, nor one outside the theatre's largest area, whose mark the original's
  commitment clears at the next pass.
- One whose attack has ended stays where it attacked from while its delay lasts, to regroup, also in another corps' sector.
- A headquarters with no division under it, straight under the theatre, goes on to where it is bound; so does one in an attack, and one whose divisions stand on
  a friend's land it would be called home from (`moving.md`, section 13).

*Measured*, the same game played on 65 days, orders to Germany's units back to a place they had been turned from within ten days: 188 before, none with it. 40 days
from 1 September 1939: 162 before, 136 with it, 122 without the choice - battles and a front that moves turn units round too. Japan in China, 40 days from
19 January 1940: 294 before, 164 with it, 88 without the choice.

**Behind a front whose places a mod limits** (`moving.md`, 11.7) the division marked for the reserve is the one furthest from its own sector, and the most
worn only of equals. By the most worn alone it could be the one just come.

*Measured*, BlackICE, Germany in the west facing the Maginot Line, a game played from 1 September 1939 to 19 January 1940 and on from there: of the 19 divisions in
the nine places 3 were of the corps whose sector it is. 27 days later without this rule 2 of 16 or so and nobody of theirs on the way; with it 13 of 17, no place ever with fewer than one at rest. Winter
marches take one to two weeks. The figures and rules are hardcoded but for the define.

## 6. Sticky corps

A division stays with its corps unless staying has plainly failed, or a theatre is in real need. It holds for every corps,
one made in play as much as the history's, which the game does not tell apart.

### 6.1 Filling commands (`agents.md`, 4.2)

A division whose commander is a corps stays under it, out of radio reach or not and however many the corps has, but where
**all** of this holds, asked once a week, at the hour commands are filled:

- it stands further than `OPENHOI_CORPS_STICKY_DISTANCE` (400) of the game's kilometres from the middle of the corps' other
  divisions, by where each is bound;
- another corps of the agent with room has the middle of its divisions at most `OPENHOI_CORPS_STICKY_SHARE` (0.25) of that distance away;
- it is at rest, in no battle, and outside its corps' sector.

Once a week is a day of the year divisible by 7, so it needs nothing in the save. The nearest such corps takes it. So a division 600 km from its corps goes to one within 150 km, and one 300 km away goes to nobody:
the sectors bring it home. A corps under an army and an army under an army group are kept by the same test, with the middles of
their own divisions. A unit with no such commander looks for one as before, and making commands (4.1) is unchanged.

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

**A division given to a theatre stays there** for `OPENHOI_THEATRE_STAY_DAYS` (30) days, out of reach of the balance and the
mobile grab alike, unless the theatre that would take it has less than `OPENHOI_CORPS_SPLIT_NEED` of its need. The original's balance passes the same units to and fro, and
giving whole corps does not stop it: between the Soviet Union's theatres, in the quarter of 6.6, 398 units changed theatre
10.8 times each without the choice, one of them 50 times, and 71 units 11.6 times with whole corps alone. A corps that changes theatre changes
sector.

### 6.3 The sort (2.1)

A corps is placed by the theatre most of its divisions stand in, equals by where its headquarters does, and no division is listed
whose corps has a theatre. An army or an army group is still parted from a corps in another theatre.

The player's own rearranging of a headquarters he handed over is never undone.

The defines are `[defines]`, read where the choice is on; the tests are hardcoded.

### 6.4 What sails

A division the sealift means for another block of land than it is on or bound for, whose corps does not have more than half of its divisions there or bound for there, is
given another corps, once a day as commands are filled and before it sails:

- to the corps of the agent's more than half of whose divisions are on that block or bound for it, with fewer than five; of several, the nearest to where it is to land;
- **where there is none and two or more are bound there, a corps is made** over the first of them, at the usual cost of a headquarters, and the others join it the next day;
- a single one stays with its corps until it has company.

One already aboard, a garrison and one waiting for a drop are left. The original leaves every division with a target alone until it is ashore. *Measured*, BlackICE, nine days from 1 April 1942
of a game played without the choice until then: 49 divisions joined a corps that sails or is there and 10 corps were made, in the whole world. Hardcoded.

### 6.5 Who stands in another corps' sector

A division at rest in the sector of another corps under the same theatre comes under that corps, where the corps has fewer divisions than its
sector wants and room for one more (five, as the ladder of commands has it), and either

1. **it cannot walk to its own corps' sector**, which is all on other land, and no more than half of its corps' divisions are on the land it
   stands on - in peace and at war, and also where its own corps is short, since it is of no use to it there; or
2. **its own corps has enough without it**, as many divisions as its sector wants - only where the theatre's frontier is at peace. In a campaign the
   sectors move daily, and corps would be broken up for what has passed the next day.

- **Once a week**, on the days of 6.1, at the country's daily pass, after the line and the relief (5.4), which so has the first chance to bring it home. Not
  with the filling of commands: what the places want is not in a save and is made afresh by the line's pass, so a loaded game would find nothing wanted.
- Counted are the divisions a sector is cut for (section 2) that are on the sector's land; what a place wants, garrison posts with it, is shared evenly among the corps that share the place.
- The first case goes before the second, then a corps of the same army, then the division furthest from its own sector, then by unit number. **Each change
  counts for the next**, so no corps gives or takes one too many, and none gives its last division.
- Left alone: one on the march, in a battle or with an order, one the sealift or a drop has claimed, one led by a garrison brigade, and the divisions of a headquarters a player handed over
  without leave to rearrange it.

**Why**: 6.4 gives a division another corps before it sails, and the sealift may drop it again. In BlackICE from the start in 1936, Germany's 18. Infanterie-Division
went on 29 January from the VIII. A.K. to the SS-VT Inspektorat in East Prussia, its passage was dropped by 1 February, and it stood in Silesia under a corps it could not reach for more than a year:
the relief exchanges only on one block of land, and 6.1 asks for more than 400 kilometres. The second case is of corps with more divisions than their sector wants beside one with
fewer, where nobody wants to change places.

*Measured*, BlackICE: that game played on from 22 August 1936, five of Germany's 46 to 56 divisions changed corps up to the end of October, the 18. to the VIII. A.K. on 27 August. From 1 September 1939 to
9 October, 40 divisions of Germany, the Soviet Union, France, Italy and Japan; from 1 July 1941 to 23 July five of Germany, the Soviet Union and Italy. None in any of them changed
twice. The rule is hardcoded.

### 6.6 What it gives

*Measured* with this section alone, before the sectors, the stay and with a share of nought, BlackICE with nobody at it from 1936, the quarter from 1 April 1942 played once without the choice and once with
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
end, in either game. On the map nothing was closer together by it - Germany's share of nearest units that are
sisters 4% without and 2% with - which is what the sectors are for; section 10 has theirs.

## 7. What is kept, and saved

The sectors decide later moves and cannot be made again from the state, since a cut depends on where the divisions stood that day. So
they are **in the save**, in a block of ours at the top (`CSaveSectors`):

    openhoi_sectors = {
        sector = { <command> <day of its last cut> <position> <position> ... }
        given  = { <division> <day> <division> <day> ... }
    }

`given` is the day the balance gave each division to its theatre (6.2). Distances, strengths and misfits are worked out as they are asked. A
division on its way in a relief needs no mark: where it is bound says it.

A game saved without the choice and played on with it has no sectors, and its first pass cuts them. All of it is
worked out inside the AI's marked steps and changes the game by the commands the line posts already; the sectors and the days are the
AI's own, as its marks for garrisons and the reserve are, and are not in the hash (`replay.md`, section 3).

**A game played back, and a machine that follows another's, is given them** though it runs none of the AI: a recording keeps, with the
step that changed any, the units whose sector or day moved (`CSectorWatch`, `CSetSectorsCommand`). Without them a save written there lacked
the block, and the game played on from it cut its sectors anew and went another way.

**The day's look goes by the clock** and not by the original's full pass, which a load asks for at once: a loaded game would
have cut its sectors on another day.

## 8. Seeing it

The AI debugger (`aidebug.md`) draws the sectors on the map - a ring in a colour of its own at each position of a corps, its name and its army's, and a thin
line home from each of its divisions outside, a square at a garrison post - and, asked to, only those of the units selected on the map; and has in its journal each cut, with the misfit that caused it, and each relief.

## 9. Not in this piece

- **The attack** (`moving.md`, section 11) picks single divisions beside the target. After that: those of one corps
  first, and mobile corps on the plan's axis.
- **Where the garrisons and the reserve are wanted**, the **sealift** and **invasions** are left as they are. Which corps a division shipped away is under is 6.4.

## 10. What it gives, and when it is right

*Measured*, BlackICE with nobody at it, one run of each, so a small difference may be chance (`savecheck.md`, `cohesion` and
`headless` with `attaches=`). The median distance of a division to the others of its corps, in kilometres:

| the quarter from 1 April 1942, front divisions | at the start | without, 1 July | with, 1 July |
| --- | --- | --- | --- |
| Germany | 358 | 418 | 70 |
| the Soviet Union | 217 | 259 | 49 |
| Italy | 243 | 258 | 47 |
| Japan | 255 | 231 | 55 |

Of all divisions, garrisons and reserve among them, Germany's came to 177 against 425 and the Soviet Union's to 93 against 337. **In peace**, from the start in 1936 to 1 January 1938,
all divisions: Germany 116 against 233, the Soviet Union 152 against 322, France 105 against 210, Italy 183 against 302, Japan 118 against 238 - measured before the last two rules of
the relief, that one of two ends near its sector and that ways are short with the country at war, which leave peace much as it was.

- **The front** was no worse held. Positions beside an enemy with nobody in them, at the midnights of June 1942: Germany 2.3% with and 6.9% without, the Soviet Union
  6.4% and 14.2%, Japan 25.6% and 29.4%, Britain 31.2% and 33.5%. No theatre of the great powers had less than half its need.
- **The marches**: at war about as many divisions on the move as without. In peace the Soviet Union's were fewer; Germany's more in 1937, some 10 to 20% on
  an ordinary day against 3 to 10%. **The United States' at war are more**, 15 to 33% against 3 to 8%: section 11.
- **Corps**: 101 of Germany's 374 divisions and 120 of the Soviet Union's 633 came under another corps in the war quarter, nearly all by 6.1 and out of corps the save
  had scattered; without the choice 124 and 305. In half a year of peace, 3 of 68 and 3 of 249. With `OPENHOI_CORPS_STICKY_SHARE` at nought it was none of Germany's and 24 of the Soviet Union's in the war quarter,
  and the front as close together.
- **The garrison posts, the blocks and the headquarters** came later, and the figures above are from before them. *Measured* on a game played from 1936 with the choice, its
  January and February 1939 played again without them and with them, 1 March 1939: divisions standing in their corps' sector Germany 67 of 137 against 18, the Soviet Union 161 of 443 against 65,
  France 62 of 102 against 53, Italy 47 of 118 against 40, Japan 18 of 138 against 15, Poland 35 of 50 against 34. Corps headquarters at most two
  provinces from their sector Germany 35 of 37 against 2, the Soviet Union 76 of 107 against 23, France 30 of 35 against 15, Italy 25 of 27
  against 11, Japan 17 of 34 against none, Poland 12 of 16 against 5.
  *Measured* too on the whole game from 1936, played once without them and once with them, 31 August 1939: the median distance to the others of the corps Germany 85 against 135, the
  Soviet Union 60 against 144, Italy 113 against 170, Japan 162 against 288, France 117 against 113, Poland 57 against 48.
- **The order along the front, and where a spare division waits** (3.2 and 5.2), came last. *Measured* on Germany in the west after 7 September 1939, of two games from 1936, one without them and one with them:
  divisions in their corps' sector 27 of 167 against 94 of 165 on 1 November, 30 of 165 against 96 of 168 on 1 December. On the Polish
  border on 1 September every army has one stretch on each block, where before two of them had two.
- **No shared places, letting in, the exchange, the evening out and the open front** (3.2, 4 and 5.7). *Measured* on Germany in two games from 1936, one without them and one with
  them: places of more than one corps 6, 6 and 7 on 10 October, 1 November and 1 December 1939, and none on any day looked at; divisions in their corps' sector 15, 52 and 53 of 155 to 160 against 6, 77 and 72 of 162.
  Of the places in the west's sectors the two nearest are of the same army for 70% on 1 December without and 58% with them: **the armies there are a little more mixed for it**, each corps having mostly a single
  place. The week from 1 November played twice from one save: of the places beside an enemy's land with a division the day before and none now, those left for anything but an attack or a retreat 3 without,
  all Japan's, and none with - before the letting in and the exchange, which leave that rule as it was.
- **In one piece** (3.3 and 4). *Measured* on Germany, the sectors without the rule and with it, played on from one save: in the west from 13 December 1939, two of eight army groups and four of twenty armies in pieces
  too many, and a month later still, against none of either from the next day on. From 31 August 1939, pieces too many on 7, 20 and 27 September: army groups 5, 10 and 8 against 0, 0 and 1, armies 6, 9 and 6 against
  1, 0 and 1. The places beside an enemy with no division at rest were about as many, and so were the orders turned back to a goal left less than ten days before: 162 against 146 over four stretches of play, more
  in April 1940 (41 against 25) and fewer in September 1939 (102 against 136).
- **In a campaign** (4.1). *Measured* on Germany against the Soviet Union, BlackICE, each stretch played from one save without the rules and with them. Fifty days from 22 June 1941: orders to march or halt 5602 against 4346,
  those back to a goal left less than ten days before 338 against 250; divisions over 300 kilometres from their corps' sector, on five days looked at, 57, 51, 44, 32 and 33% against 47, 41, 30, 14 and 33%. Thirty days from
  9 October 1941: orders 3038 against 2587, back 109 against 85; of some 75 places, those apart from the rest of their army group, on four days, 36, 29, 4 and 10 against 8, 9, 3 and 8.
  Places beside an enemy with no division at rest were about as many. In peace and in the west in the winter of 1939 it is as before, in Poland and in April 1940 fewer orders turn back.
- **What a balance moved** between the Soviet Union's theatres it moved 1.9 times each, against 10.8.

The share of a division's nearest that are of its corps stays low where fronts are thick - 16% on Germany's front, 1% without - since
divisions of several corps stand in one province. The distance is the fairer measure.

**Holds when**: with the choice left out every hash is that of the build before; the countries' passes side by side and in turn give the same with it; `reload` gives every sector back;
and `performance.md`, section 45, has the speed. The tests are `SectorCutTests`, `FrontSectorsTests` and `StickyCorpsTests`.

## 11. Not settled

- **Whether half of its need is enough for a small theatre** (6.2), or it should be let split corps for more.
- **A front that comes and goes**, as the United States' at home does with every raid on a port, is shared out afresh each time, and the divisions within reach of it change
  places again. The ways are short, but it is marching for nothing.
- **Corps that a mod's start scatters** need months to gather, and lose a division in four at war by 6.1. A game begun with the choice does not get there.
- **A corps of more divisions than it has places**, as the Soviet Union's border guards in Asia: its few posts may lie far from where most of it stands, and at war the relief
  brings nobody further than 400 kilometres. After the two months above 81 of 443 Soviet divisions still stand over 300 kilometres from their corps' sector, before it 205.
- **When a front is gone at a stroke**, as Poland's, half an army marches across the country to new sectors, headquarters with it; it took Germany's about a month.
- **The first days of a war** still move some corps far: those that the balance (6.2) gives to another theatre go to a new army's stretch. *Measured* on Germany, two plays of 4 to 8 September 1939: seven and
  four times a corps' sector moved more than 200 kilometres from one midnight to the next.
- The figures of all the defines are first ones that gave the results of section 10; none has been tried against others.

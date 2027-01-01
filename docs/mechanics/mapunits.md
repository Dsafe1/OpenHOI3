# Units on the map: counters, and putting a finished unit there

What the original shows of a unit on its map and how a finished one gets there, written
as rules this project can implement. No addresses and no offsets. Each rule says how sure
it is, in the fact base's vocabulary - `confirmed`, `likely`, `inferred` - or **measured**,
meaning counted here against the files of a Their Finest Hour install on 2026-10-09.

Sources: `reversing/findings/FINDINGS-counters.md`,
`reversing/findings/FINDINGS-deploymenu.md`, for the command a finished unit is placed
by `reversing/findings/FINDINGS-buildqueue.md`, and for the buildings on the map
`reversing/findings/FINDINGS-seaair.md`. It was reviewed in play,
with a screenshot of one of the original's counters, which section 2 is measured
against; the last section says what a further look would settle.

Where this project deliberately does something else, or had nothing to go by, the
paragraph is marked **Ours**.

## 1. Where a province's units stand

A province has one point that stands for it - `map.md`, section 4: the centre of its
bounding box unless `positions.txt` gives it a `unit` point, or for a sea zone a
`text_position`. That file is read now, by a reader of its own, since it is
six megabytes of which those two keys are a small part.

**A unit stands at its province's `unit` point.** Settled: "The unit
position is part of the positions.txt." The file has that one point for a province and no
other for units (measured: 2754 `unit` blocks, and beside them only the text's and one
`city`).

The original keeps **five points to a province**, one for each stack of section 3, and
stands a counter at its stack's: the first for a land unit or a fleet with no path, the
second for one with a path, the last for an air unit, and the two between for the sides of
a battle. `confirmed` (`reversing/findings/FINDINGS-movement.md`, section 9). With one
point in the file the other four are worked out from it - read after a
screenshot showed the original's bombers lying over the stack they bomb: `confirmed`

| stack | where it stands, from the province's point |
| --- | --- |
| standing | on it |
| on the move | 2.5 east and 1.0 along the map's y |
| the two sides of a battle | on it; **at sea only**, the attackers 2.4 west and 2.4 south of it, the defenders 2.4 east and 2.4 north |
| **air units** | **on it**, as the standing stack - and drawn after it, so over it |

On the original's screenshot the bombers' counter lies a quarter of a counter south and east
of the defenders' top counter: that top counter is the stack's point moved 0.3 west and north
for each of the four counters under it, and the bombers' is on the point itself.
**Here at first the stack of aircraft stood a counter's width east and north of the
standing one** - a guess, and review in play showed it was wrong. **The battle stacks are built**
(section 3): before that a unit in a battle stood in the standing or the
moving stack, an attacker with a path among the moving, and a sea battle's two fleets in one
stack. The stacks are drawn in the original's order of the five - standing, moving, attacking,
defending, air - so on land a battle's sides lie over the standing stack on the same point.
**The stack of units on the move is drawn 2.5 map units east and 1.0 north of the standing
one**, the reading's figure, and over it - by the user's decision: "Use the
originals, that is the correct one." Until then it was drawn 2.6 east and 1.5 north, as
measured below, the measure kept until the two had been chosen between. On a
screenshot of the original, a division setting off lies
3.7 map units east and 0.5 north of the top counter of the stack it leaves; that counter
is itself 0.3 west and north for each of the four under it. The count of the stack is
read off its edges, so the figure is good to a few tenths. Before the screenshot it was a
guess, first of a whole counter's width - "Its way too big now" - and then
of three tenths of one.

**The default point was a pixel out at first** for a province whose bounding box
is an even number of pixels across or high: the centre is rounded up (`map.md`, section
4).

**One map unit is one pixel of the province bitmap.** `inferred`: nothing read says so,
but the offsets between the counters of a stack and a counter's own height only come out
at a sensible size that way, and the original subtracts pixel positions to aim a unit's
figure.

## 2. What a counter is made of

A counter is declared, not built in: `interface/mapitems.gfx` has an `objectTypes` block
with two `CounterType`s, **`unit_counter`** for a far view and **`unit_counter_close`**
for a near one. Each unit has one of both.

| key | |
| --- | --- |
| `textureFile` | the plate |
| `textureFile2` | the mask: red where the owner's colour goes; blue and green for a selected counter's ring |
| `textureFile3` | a strip of `noOfFrames` size marks, `X` to `XXXXXX` |
| `scale` | half a counter's height, in map units |
| `level_scale` | how much a counter grows for each step of size |
| `font`, `size` | the font of the two figures, and their height |
| `shieldtype` | that the counter carries its owner's flag, and the flag's width and height in `scale`s |
| `offset`, `offset2`, `offset3` | where the flag, the two figures and the name go |
| `color1`, `color2` | two of the colours a selected counter's ring may be |
| `textureFile4`, `effectFile`, `effect`, `delayAfterAttackColor` | read, and not used here |

`confirmed` for which key is which texture and for the colours; `likely` for the lengths.
A key that is none of these is reported, where the original drops it.

**The picture is put together by a shader that ships as plain text**,
`gfx/FX/counter.fx`, so what it does is not a reading of the executable:

    the plate's colour times the owner's colour, where the mask is red
    the unit type's picture over that, as solid as the picture is
    the size mark over that, as solid as the mark is
    the whole as solid as the plate

and for a selected counter the mask's green, in the selection's colour and pulsing, laid
over through the mask's blue; and where the counter has a mark, its owner's colour in the
corner beyond u + v = 1.6 is the mark's, with a black edge between 1.57 and 1.6.

**A counter is drawn through `counter.fx` itself**, translated for the
canvas, as the original hands it its parameters (`reversing/findings/FINDINGS-counters.md`,
section 10.4): `confirmed`

| parameter | value |
| --- | --- |
| `BackgroundTex`, `MaskTex`, `SizeTex` | the type's three pictures |
| `CounterTex` | the unit type's picture, below |
| `SizeFrame` | the counter's size, 0 to 5 |
| `SizeOffset` | the share of its texture the size strip fills, over its frames |
| `CountryColor` | the owner's colour |
| `vOtherColor` | the mark's colour, below; alpha nought where there is none |
| `SelectionColor`, `Selected` | white on a selected unit's counter, the type's `color2` on one under it, and 1; else 0 |
| `SelectionIntensity` | 0.5 + 0.5 \|sin 2t\|, t the clock's seconds |

**The three marks** colour a counter's corner, on the player's own units alone, the first
that holds: `confirmed`

| mark | colour | where |
| --- | --- | --- |
| short | red (1, 0, 0) | given under a twentieth of its supplies or of its fuel - a constant of the executable's, which no define moves |
| upgrading | orange (1, 0.5, 0) | a brigade of it being changed into another type |
| attack delay | yellow (1, 1, 0) | an attack delay left, in no battle and not falling back |

The orange one is a unit's line of brigade upgrades (`upgrades.md`), which shows after red and before yellow.
`delayAfterAttackColor` is read by nothing in the original: the yellow is its own.
*Ours:* the original's texture is a picture padded to a power of two, so its strip of 384 is
0.75 of its texture and `SizeOffset` an eighth; a texture here is the picture alone and
`SizeOffset` a sixth - the same frame either way. The effect's vertex shader and the lift a
tilted camera gives a counter are not used: the canvas places the counter where the 2D view
has it - the map drawn flat, every picture's raise too (`docs/compatibility.md`, entry 38).

- **The unit type's picture** is the sprite `GFX_small_counter_<key>` on the far counter
  and `GFX_map_counter_<key>` on the near one, `<key>` being **the type of the unit's first
  brigade, ship or wing**. `confirmed` A unit's sub units are kept in order of their types' `priority`, highest
  first and equals as they came, however the file lists them (`units.md`, section 3, *The order of a unit's sub
  units*) - so the picture is of a brigade of the highest priority: BlackICE's infantry (83) and not the division
  headquarters (1) its files list first. That was missing here at first, when the counter showed the
  headquarters. `confirmed`
- **The size mark** is the frame of the strip for the unit's rank: `confirmed`

  | unit | mark |
  | --- | --- |
  | a theatre | `XXXXXX` |
  | an army group | `XXXXX` |
  | an army | `XXXX` |
  | a corps | `XXX` |
  | a division of more than one brigade | `XX` |
  | a division of one brigade | `X` |
  | a fleet | `XX` |
  | an air unit | `X` |

- **A counter's own scale** is `(size - 1) * level_scale * counter_scale + 1`, `size` counting
  from 0 for `X`: with the far counter's `level_scale` of 0.2 and `counter_scale` at its 1, a
  lone brigade is drawn at 0.8, a division at 1 and a theatre at 1.8; at 2, a theatre at 2.6;
  at 0, every far counter a division's size. The near counter gives no `level_scale`, so every
  near counter is the same size. `confirmed` (`reversing/findings/FINDINGS-counters.md`,
  section 10.3). `counter_scale` is the player's settings.txt [mod: settings], 0 to 2 by the
  game options' slider - "Counter hierarchy scale" - and an account of the original's
  is the same: each level up the chain is bigger. It is applied as it is read and from Apply
  on, the original's every counter being drawn and hit-tested through it.
- **A counter is `2 * scale * its own scale` high** and as wide as its plate's picture
  makes that. `likely`: it is how the original tests a click against one.
- **`offset`, `offset2` and `offset3` are in tenths of `scale`**, times the counter's own
  scale, and so are the sizes of the two texts. Their three numbers are east, up off the
  map, and north. `likely` for the tenths; north is **measured** (below).
- **The flag** is on the near counter only, which is the one with a `shieldtype`: its
  middle at `offset`, `shieldtype`'s two numbers wide and high in `scale`s.
- **The two figures** start at `offset2`, at the size `size`.
- **A name** starts at `offset3` on the near counter, at the size 3.5, by the player's
  `show_unit_names` [mod: the player's settings.txt, the game options' box]: **off - a new
  install's default - the unit's leader's, and nothing for a unit with none; on, the unit's
  own**; cut to its first eight letters either way, and `???` where the player knows the unit
  under 5 whatever the setting (section 3). **The eight count a colour escape's two characters**, and
  the name is drawn through the counter's font, which obeys the escape as every text does
  (`interface.md`, section 6): BlackICE's `§Y7th Cavalry Brigade (Mechanized)§W` is a yellow `7th Ca`.
  At first the counter drew its name plain, the section sign and the letter with it. `confirmed` for the rule
  (`reversing/findings/FINDINGS-counters.md`, section 4; `CUnit_RefreshCounterName`), `likely`
  for the size. **It is written again the moment it changes**: a rename and a change of leader
  write that counter's (`reversing/findings/FINDINGS-unitrename.md`, section 4;
  `reversing/findings/FINDINGS-leaderassign.md`, section 9), and Apply with the box changed every
  counter's the next frame (`reversing/findings/FINDINGS-settingswindow.md`). Built
  (`CCounterText.Name`, `CUnitCounters.ShowUnitNames`): read at the start and taken from Apply at
  once, and a change of leader is looked for each frame while the setting is off. `--unitnames=no`
  or `=yes` gives the counters the other setting for a run, the file left alone.
- **Only the top counter of a stack carries a flag, figures and a name.** `confirmed`

**Measured on a screenshot of the original's near counter** -
an armoured division, `2 - 2`, named `1. Panze`. Its unit picture gives the
scale, 31 pixels to a map unit, and against that:

| | read | measured |
| --- | --- | --- |
| the flag's middle | 0.625 east, 1.25 south | 0.66 east, 1.29 south |
| the flag, inside its frame | 1.125 by 0.75 | 1.15 by 0.76 |
| the figures' left end | 1.75 west | 1.75 west |
| the foot of the figures' digits | 1.6 south | 1.59 south |
| the name's first letter | 1.45 east, 1.375 north | 1.56 east, 1.35 north |

So north is the way it was taken to be, and three things the reading did not give:

- **A text is anchored by the start of the line its letters stand on.** The figures'
  left end and the foot of their digits are on `offset2`.
- **The name is written turned a quarter**, running south down the counter's right edge
  from `offset3`, the tops of its letters to the east.
- **A line of text is nine tenths of the size its type gives.** The font is 18 units to
  the line with digits of 11; the digits come out 0.615 map units high, where a line of
  1.125 would make them 0.69, and the name's capitals 0.48 where 0.53. That is a line of
  20 for a size of 18 - what the original divides by was not read, and one font is all
  there is to go by.
- **The flag has a dark frame**, about a fortieth of `scale` wide.

~~*Ours:* **the name is the unit's own**, as with
`show_unit_names` on - which is how the reference game is set, and there are no
leaders to name and no settings to choose by. Decided: it can stay
that way until the settings are implemented (`docs/compatibility.md`, entry 7).~~ The setting
is followed, as above. **Checked with `--click`**, near Berlin: with
the reference settings' `show_unit_names=yes` the counters say `12. Infa`, `23. Infa` and `Ob.kdo.`;
with `--unitnames=no` `Böhme`, `Busch`, `Guderian` and `von Böhm` - the selected division's
`Busch` the unit panel's leader, the positive control. A unit type
with no counter sprite of its
own is shown by the `unknown` one of the same family.

### The pointer of a unit on the move

Noted, with a screenshot: "In the original a moving unit also has a
small green pointer at all times." It is the `counter_arrow` `billboardType` of
`interface/mapitems.gfx`, which every counter has one of:
`reversing/findings/FINDINGS-counters.md`, section 9.

- **Every unit with a path shows it**, selected or not - as the path is given. `confirmed`
- Its picture is a strip of `noOfFrames` frames; the first, green, is the one a marching
  unit shows. `confirmed`.
- **What the pointer shows is the last of these to have happened to the unit** (read in
  `reversing/findings/FINDINGS-counters.md`, section 9): a path given - shown, green; **joining a battle**, on either
  side, as it is made or later - **hidden**, but for a unit on a **support attack** in a battle a unit of the player's
  is in, on either side, which shows it in the **second frame, red**; arriving - hidden. So a unit that fought on its
  way marches on with no pointer until it is given a way again, and a support attacker by the player's battle shows a
  red one beside its battle's counters. A game entered gives each unit in a battle the battle's rule and each unit on
  the move the green. `confirmed`. *Ours:* worked out each time the counters are, from what changed - a new destination
  counting as a new path; that the battle's countries are its units' owners is inferred.
- It is drawn in a square `2 * scale` across - 2 map units in the base game - **whatever
  the counter's own scale**: the original hands the pointer that scale through a setter
  its draw never reads, so the pointer is always drawn at one. `confirmed`, corrected
  (`reversing/findings/FINDINGS-billboardfx.md`, section 2) - this said "times
  the counter's own scale", which made a far counter's pointer up to 1.8 times as large.
- **It stands `offset` from the middle of the counter, in the direction the unit is
  going, and points that way** - 4.5 map units in the base game, not scaled either. The
  direction is from the unit point of the province the unit is in to that of
  the next province of its path, the short way round the map. `confirmed`, and the
  screenshot agrees to the degree: the pointer lies on the line it points along. It is
  about a seventh further from the counter there than 4.5, which is not explained.

*Ours:* the pointers of a stack are drawn with their counters, so one under the top
counter's can be hidden by it.

## 3. Which units have a counter, and how they stack

**A fleet in port and an air unit at its own base have no counter.** The original shows
those by the province's port and airfield: section 9. Nor has an air group aboard a carrier,
nor a land unit aboard a fleet in port; **a land unit aboard a fleet at sea has its own**, among
the moving counters while the fleet has a path (`transport.md`, section 12), and one aboard an air unit among the
air units' (`transport.md`, section 13.6). Every other unit
that is somewhere has one. `confirmed`

A province sorts its counters into **five stacks**, by what the unit is doing: `confirmed`
for the order of the tests.

| stack | |
| --- | --- |
| air | an air unit, or a land unit carried by one |
| attacking, defending | a unit in a combat, by its side |
| moving | a unit with provinces left to move through, or a land unit aboard a fleet that has |
| standing | every other |

**Which battle stack** (`reversing/findings/FINDINGS-mapstacks.md`, section 1, `confirmed`): the
original asks one battle - the first of the province's kind, a land battle on land and a sea battle
at sea, fought in the province the unit stands in, or where there is none the unit's own first
battle - whether the unit's owner is among its attackers still in the fight. Yes, the attackers'
stack; no, the defenders'. So an attacker on land, standing in its own province where there is
usually no battle, goes by the battle it is in; and **an attacker standing in a province that is
itself attacked stands with the defenders**. Built (`CMapCounters.StackOf`,
`IsAttackerHere`), and seen on a reference save of 2 November 1937: a Japanese fleet south-west
of the Western Ryukyu Sea's point and the Chinese fleet it attacks north-east, where both had stood
in one stack.

**A stack shows its top counter, or its top six** each drawn 0.3 map units west and 0.3
north of the one under it. `confirmed`. Which it is depends on how well the player knows
the units: **how well the player knows a unit** is 9 for its own units and its friends' - a
country of the same real faction, or one allied with it - and otherwise what it knows of the
province the unit stands in (`intelligence.md`) [exe]. A stack goes by its top counter's: **under
2 it is not drawn and cannot be clicked, under 3 it shows one counter**, not fanned. Each counter
goes by its own unit's: under 3 the unknown picture (`GFX_map_counter_unknown`, the small one far
[mod: interface/counters.gfx]), under 5 the name `???`, under 7 the figures `?` (section 4).
`confirmed` (`reversing/findings/FINDINGS-counters.md`, sections 5 and 6). *Ours:* the original
takes the level of the first counter of its stack's list, here the top one; and it copies a unit's
level as the unit enters a province, where here it is worked out as the counters are made again -
when units move, and each day after the day's intelligence. Built: before that there
was no fog of war, and every stack showed up to six.

*Ours, 2026-12-10: where the counters are worked out* (`CMapUnitsRead`, `CSimulation.AfterHoursBeside`;
`docs/performance.md`, section 18). Every hour runs a command, so after every hour the stacks, the map's buildings and
the capitals' markers are made again - 15 to 20 ms of the frame's thread on BlackICE's 1960 save, a frame of 40 to 55
ms twice a second at the top speed. They are read now on the hours' own thread, once the hours beside the frame are
done and before they are collected, while the game is still the worker's and nothing else reads it, and handed to the
frame as plain lists; the frame takes them only where no command has run since and they were read for the same player
and the same `show_unit_names` (`CMapUnitsRead.Fits`), and otherwise works them out itself as before - a paused order,
hours a script runs in line, a mode or a player changed. What is read is what the frame would have read at the same
point of the game, by the same code, so the counters are the same; the reading only reads, and runs alone after the
last hour, so nothing of the game moves. The frame that turns a day makes them once, where it made them twice.

**Within a stack the higher rank is on top.** Confirmed: "Correct." - and
read since (`reversing/findings/FINDINGS-mapstacks.md`, sections 2 and 3,
`confirmed`). A province keeps its units with a counter in one list, sorted as each comes in:
**the player's own first**; then an air unit before a land unit it carries; then in a land
province everything else before a fleet, and at sea a fleet first; then **the higher rank
first** - a theatre, an army group, an army, a corps, a division (a lone brigade among them),
a fleet, an air unit. Of two it does not part, the one that came into the province first
stands first. **The first of the list is on top of its stack**, and the rest under it in the
list's order - **until a unit of the province is selected: then its place starts the list**,
so it is on top, the units after it under it and those before it at the bottom. The click that
steps through a stack takes the unit after the selected one in the same list, which is then on
top in its turn. Built so (`CProvinceUnitOrder`, `CMapCounters.TopDown`), and
seen in a new game: Berlin's stack with the theatre's command on top, and Heeresgruppe A on top
after the second click. *Ours:* this game keeps no record of when a unit came into a province,
so of two the list does not part the one made first stands first; the original's list is one
for the province, and here each stack is ordered by it; and with several selected the cursor is
the place of the last selected in the province, as the original sets it at each selection.
Before that was built, the player's own units were not put first, of two of a rank the one made later
was on top, and a selected unit was brought to the top with the others left as they were.

**Only the counter on top of a stack takes a click.** `confirmed`: the original asks a
near counter whether the mouse is on it only where it is the top one of a stack. An
account of the original of what follows from it: "You click the top unit only, if you hit
the lower ones the click goes through to the province. Then if you keep clicking the unit
it cycles through the units in the province." So a click on the top counter selects its
unit, and each further click the next unit of the stack: the next in the province's list
(above), round to the first again - read since (`selection.md`, section 2.1). *Ours:* the
original steps through the province's units of the selected one's owner, here the stack's. **The stack is stepped through only
from the one selected unit's own counter**; with several selected a click takes the top unit,
only the player's own units are selected at all, and Shift adds the next one instead
(`selection.md`, section 2.1).

## 4. The two figures

A counter's two figures are its unit's attack and defence, written `1 - 2`. Each is a
sum over the unit's brigades, divided, and held to 9: `confirmed`

| | attack | defence |
| --- | --- | --- |
| land | `(soft_attack + hard_attack) / 6` | `(defensiveness + toughness) / 16` |
| naval | `sea_attack / 25` | `sea_defence / 25` |
| air | `air_attack / 10` | `air_defence / 10` |

- The sum is over the brigades that still count towards their unit (`units.md`), and **a
  brigade's `toughness` goes into it twice** - a slip of the original's own, in how it
  adds a brigade's figures into its unit's.
- **The division is of whole thousandths, cutting; the result is then rounded to a whole
  number, a half going to the even one.**
- A figure the player does not know - an intel level under 7 - is written `?` (section 3).

They are for the eye. Nothing fights by them.

## 5. The alert

The original has sixteen alerts, each an icon in a row under the top bar. The one for
units waiting to be placed is `alert_deployable_units`, the second of the sixteen.

- An alert that comes up gets an `alerticon_window` of `interface/alerts.gui`, whose
  `alerticon` shows **the frame one more than the alert's number**, frames counting from
  one and alerts from nought - the second frame for this one. `likely`
- The first alert up stands at the `positionType` `alerticon_startposition`, and each
  later one `alerticon_offset` further along: alerts stand in the order they came up.
  `likely`
- **A click on this alert's icon opens the deploy menu**, closing any other side menu
  first. `confirmed`

All sixteen are built: `alerts.md`.

## 6. The deploy menu

The window `sidebar_deploy` of `interface/sidebar.gui`: a title, the list
`deployment_queue`, and `close`. `confirmed` throughout, but where marked.

**The menu, the order of battle browser and the unit panel stand side by side**: the menu at the screen's left, 256 wide by
its file, the browser at its right edge and the panel at the browser's - each pushed aside by those before it, and back to
the edge when the menu closes. The original's screenshots show the three up at once; at
first the panel gave way to the menu here, which left the browser shut and the drag below impossible. *Ours:* the
arithmetic, from the screenshots and not read.

**Its list is the country's units waiting to be placed**, in the order they were finished,
each a `deployment_entry` - and the buildings waiting after them, a line each with the building's name
and no pictures, placed by a click where the map shows green (`buildinglines.md`, section 6):

| element | |
| --- | --- |
| `name` | the unit's name |
| `counter_type` | the sprite `GFX_counter_<type of its first brigade>`, where there is one |
| `counter_size` | the frame of the mark for its rank (section 2), counted from one |
| `select` | chooses it |

The title is the text of `DEPLOY_UNITS`. **When the list is empty the menu closes itself.**

**Choosing a unit** makes it the one being placed and turns the list into **the units in
the field it may join**, under the title `DEPLOY_SEL_TARGET`. Each is a
`deployment_target_entry`: the same, for that unit, with `location` the name of the
province it is in. They are listed by rank from the theatres down, then the fleets, then
the air units, and within one kind in the order they were made. A unit in the field is
listed where the new one could be placed in the province it stands in, and:

| the new unit | may join |
| --- | --- |
| land, of one brigade | a land unit with fewer brigades than the country may put in a division |
| land, of more | a unit of a higher rank; and unless that is a theatre, one with fewer than five land units under it |
| a ship | a fleet |
| a wing | an air unit - but a wing of ordinary aircraft not a carrier's air group |

A headquarters is a land unit of one brigade, so a lone brigade may join one. **When
nothing may be joined the plain list is shown again**, and the unit is still the one
being placed.

**Picking a line of that list** joins the unit to it (section 7 of `buildqueue.md`). **A
click on a province the unit may be placed in** puts it there by itself. Either way the
list goes back to the units waiting.

*Ours:* **what has been ordered placed is left out of the list at once**, a unit dropped into the browser and a building
too (`CSentDeployments`). The order runs only after the frame, beside the next ones - behind an hour that is running, and
on a client of a game between machines once it has come back from the host - and until then the country still holds the
unit as waiting. Listed so long, it took the next quick click for itself, which was lost as the unit went. When the order
has been asked the unit is forgotten here, so that a refused one is listed again. The list is made again as the order is posted
and not in the next frame, because the clicks held while an hour runs are given out together: the one after the placing
would fall on the list of targets still standing. The menu closes by what the country holds, not by its list. Tried with `--click`; how long the original's list keeps such a line is not established.

**While a unit is being placed the map is in the deploy menu's own mode, 14**, painted as for a building: every province
grey, 0.5, and those the unit may be placed in green, (0.5, 0.9, 0.5), in style 11 (`minimap.md`, section 4;
`buildinglines.md`, section 6). `confirmed` (`reversing/findings/FINDINGS-buildingqueue.md`, B: the one routine paints a
unit's deployment through its own test). Built; before that ours tinted the places green over whatever mode was
up. While
a unit is being placed a click on the map is for the province and not for a counter on it.
**A unit's line may be dragged into the order of battle browser** - never onto the map, which this said at first
(`reversing/findings/FINDINGS-deploymenu.md`, section 6, `confirmed`). The left button going down on a unit's
line marks it - a building's line, or one of the target list, marks nothing - and while the menu is up, each frame, a marked
line is forgotten with the browser closed, and with it open is handed to it once the pointer is inside the browser's window,
no button asked: a unit of one brigade, ship or wing as that one, any other as the unit. The browser's own drag rules then
hold (`oobbrowser.md`, section 6), the rows lit by their test with the province left out. **The drop** on a row its test
allows: for a unit, `CDeployUnitCommand` with the row's unit its target and then the browser's own `CAttachUnitCommand`; for
a lone brigade, ship or wing, only where it may be placed in the row unit's province, the deploy command and then the
browser's `CTransferSubUnitCommand`. The deploy command so posted puts the unit where the original's join puts it - the row
unit's province, or the nearest province of the home area where it may go - and asks nothing more of the target, as the
original's asks nothing; the second command then finds the work done. A drop on no row posts nothing, and the line stays.
Built and tested, and tried on screen with `--click`: a division ordered, finished by the
console's `inc`, dragged from the menu onto a corps' row, which it joined, the player told. *Not
established*, so not built: what the original does where the join finds no province at all - the attach would hang the
waiting unit under the row by the reading, not traced - and whether the player is told `TRANSFEREDSUBUNIT` twice. Its
rule about a carrier's air group and the room aboard was not read through, and is not
asked.

**What is being placed, and the way back** (*ours*). Once a line is chosen the original's list says no more what is being
placed, and there is no way back to it but to close the menu. A mod may declare in its `interface/openhoi/` files a window
`openhoi_deploy_placing` with a text `placing_name` and a button `back`; the menu then has it as a part: the unit's or the building's
name, and a press puts nothing on the map and shows all that wait again. A building's row has the fact `sign`, the sprite of
its key in the province view, for a declared row to show.

**All the units of a kind at once** (*ours*, asked for by the user, 2026-12-31). A mod may declare in its `interface/openhoi/` files a
window `openhoi_deploy_all` with the buttons `land`, `air` and `sea` and a text `stayed`; the menu then has it as a part. A press chooses all
the units waiting of that kind, the map shows green where at least one of them may go (`CDeployment.Places`), and a click there posts
`CDeployUnitCommand` for each that may, one after another in the order they wait - no command of its own, and nothing the game holds.

- **A unit's kind is its own**: a fleet, an air unit, or any other, a land unit - for a finished line the `type` of its first brigade's
  unit file, `land`, `naval` or `air` [mod], and a type whose file says none of the three is not read at all. So the three keys cover every
  unit that can wait, a submod's too, and a lone brigade is a land unit of one brigade. **A building waiting is no unit** and is placed
  by its own line, one at a time, for each kind of building has its own places (`buildinglines.md`, section 6).
- **Where they may go is one rule for all of a kind** (`buildqueue.md`, section 7): the home area, with a naval base for a fleet, an air base
  for an air unit, a carrier's air group too. The size of the base sets no limit to how many are placed there [exe], only what the crowding
  does to them afterwards. So all of a kind go wherever one does, but where the game changes between the click and the order. One that may not
  go stays in the list, and `stayed` says how many and why (`EDeployRefusal`), as does an order refused; it is cleared as the next is chosen,
  as is `back`, and with the menu.
- **The first of the units meant is brought into view** where the list does not show it, gliding as the wheel sends it, a moment after the
  press (`CUiScrollHold.Reveal`); the player scrolls on from there as he likes.
- **A key is off** where none of its kind waits, or no province takes one, and its tooltip says which.
- The menu's fact `placing` is then `all`, each line of the kind marked and `placing_name` their number; the window's own fact `stayed` is
  `yes` while there is something to say. The words are the mod's: `OPENHOI_DEP_ALL_`, `_ALL_TIP_`, `_NONE_` and `_NOWHERE_` with `LAND`, `AIR`
  or `SEA`, and `OPENHOI_DEP_STAYED_NO_PORT`, `_NO_AIRFIELD` and `_NOT_HOME`, with `$COUNT$` (`CDeployAllText`).

## 7. Ours

- **`OpenHOI3.Interface.Map`** has what can be checked with no engine: which units have a
  counter and how they stack (`CMapCounters`), what one says (`CCounterText`), where its
  parts go (`CCounterLayout`) and what it hands `counter.fx` (`CCounterShading`).
  `OpenHOI3.Sim.Units.CUnitFigures` has the two figures, and
  `OpenHOI3.Sim.Construction.CDeployment` who may join whom.
- **`src/Map/CUnitCounters`** draws them, over the map and in its coordinates; a click on
  the top counter of a stack selects a unit (section 3), which then wears the ring.
- **What is on the map goes by how high the original's camera would be.** Read
  (`reversing/findings/FINDINGS-camera.md`), after an account of play that
  the original has "2 modes, the close and far", and that "in the far only the map shows,
  no counters or buildings":

  | the camera's height | |
  | --- | --- |
  | under `counter_distance`, 100 in a new install and the player's own in `settings.txt` | the near view: figures, or with `always_counters` the near counter |
  | from there to 500 | the far counter |
  | **from 500 up** | **the far view: the map and nothing on it** - no counter, no building, no line of a hierarchy |

  The camera goes from 40 to 1000 and starts at 330. It hangs straight over the map - with
  counters only it looks straight down - and sees 0.785 radians from the top of the screen
  to the bottom, so from a height `h` it sees `0.828 h` map units, and **a map unit is
  `screen height / (0.828 h)` pixels**: on a screen 1080 high, 2.6 at a height of 500, 13 at
  100, and 32.6 at 40. `confirmed` for the camera and for 500 and `counter_distance` as
  what stops a click on a counter or a building and what draws the hierarchy; that the
  far view *draws* none of them is that account's, the compare that hides them not
  having been found. The screenshot of a near counter (section 2) is 14.6 pixels to a map
  unit, a height of 89.

  *Ours:* the map here is drawn at a zoom, so each rule is asked of the height that zoom
  would be. The zoom goes as close as the original's lowest height; the other way it goes
  on past the original's highest, until the whole map is on screen. **A game opens over the
  player's capital at the starting height, 330**, a new game and a loaded one alike - by the
  user's decision, where it had opened on the whole map; where the original
  puts its camera on a load was not read. The console's `tag` and the screens made again keep
  the camera where it was.
- **The zoom eases, as the original's does** (`reversing/findings/FINDINGS-camerazoom.md`; `CMapZoom`), built
  on a report from testing that ours was not smooth - it had been ×1.25 a notch at once. A wheel notch
  sets a **target height** of the current height less `0.2 × zoom_speed / 100` of it towards the map, or more
  `0.4 × zoom_speed / 100` away [exe the figures; mod: settings.txt `zoom_speed`, 50 by default - a tenth in, a fifth
  out], held to the limits, at most one notch a frame; and, unless the target landed on a limit or the pointer is within
  six pixels of an edge, it **pulls the look target** `(4/15) × zoom_speed / 100` of the way - 0.133 by default -
  towards the point under the pointer, **in or out**. Then **every frame** the height and the look point each close
  **0.197 of the gap** [exe] - a frame and not a second, as the original's: about half the way in three frames and nine
  tenths in ten (`docs/enhanced.md`). A drag or the keys carry the target along; a jump - a province centred, the
  minimap pressed - ends the position's ease, and with a height given the height's. `use_legacy_camera` [mod:
  settings.txt] takes the height at once and pulls nothing. *Ours* as before: the highest height for the wheel is where
  the whole map is on screen, past the original's 1000; the lobby's map does not zoom, as the original's front end's
  does not.
- **The near view is always counters.** The original's is counters or 3D figures by a
  setting. There are no figures here.
- **The counters are worked out again** once a day, whenever a unit of the player's is
  placed or ordered, and each hour that a unit is on the march or has just come off it -
  the hour it arrives is the one its counter has to change province in - not every frame.
  **And in the frame after any command has run, paused or not** (`CSimulation.Executed`): a unit renamed,
  reorganised, merged or split shows on its counter at once, as in the original - decided
  when ours waited for the next hour.

## 8. The hierarchy of a selected unit

Read out of the original after an account of play that it "has hierarchy
lines and highlight" and that "they can be toggled with h":
`reversing/findings/FINDINGS-hierarchy.md`. `confirmed` unless marked.

- **While a land unit is selected, lines join it to its command**: one from the unit to the
  unit that commands it, and one from every unit under it, at any depth, to its own
  commander. A line runs between the two provinces' unit points, the short way round the
  map.
- **No line** for a unit in its commander's own province, for a fleet or an air unit, or
  for a unit aboard a ship or aeroplanes.
- **The colour says how far under the selected unit a line's unit is:**

  | the line of | colour |
  | --- | --- |
  | the selected unit itself, up to its commander | green, 0 120 0 |
  | a unit directly under it | blue, 20 50 200 |
  | a unit under one of those | a paler blue, 100 100 210 |
  | anything further down | grey, 200 200 200 |
  | a unit out of its commander's radio range, wherever it stands | dark red, 128 0 0 |

- **The width is the unit's rank**: half of it is 0.2 of a map pixel for each step of the
  size mark its counter carries (section 2) - 0.8 wide for a division of several brigades,
  1.2 for a corps, 1.6 for an army, 2.0 for an army group.
- **The picture** is `gfx/mapitems/hierarchy_line.tga`, 64 by 64: arrowheads in a band in
  its left half, a broken line in its right. A line in reach is the left half, tinted, a
  fifth of the picture to each stretch as long as the line is wide, **and it runs**: the
  arrowheads go from the commander's end to the unit's. A line out of reach is the right
  half, still. What the shader does is in `gfx/FX/hierarchy.fx`, which ships as text - and **the lines
  are drawn through it**, translated, on the map's surface (`mapdraw.md`, section 4), the 2D drawing kept for a map
  drawn flat. **Across the seam** whichever end lies further east is moved a map's width west, and the original draws
  the lines where they are and a map's width east, never west (`reversing/findings/FINDINGS-hierarchy.md`, section 7);
  the end moved was the commander's, east, at first.
- **How fast it runs**: the original moves the picture 0.006 of its length a frame,
  whatever the frame rate. *Ours:* 0.36 of its length a second, which is that at sixty
  frames.
- **The H key switches the lines off and on.** It flips the setting `render_hierarchy`,
  which the original keeps in the player's settings file and also offers in its settings
  menu as "Show hierarchy on map". *Ours:* on when a game starts and kept nowhere - there
  are no settings yet.
- The original draws the lines only where counters are drawn - with the camera further
  than `counter_distance`, or with `alwaysCounters` on - and never from higher than 500.
  *Ours:* whenever a unit is selected; the near view here is always counters (section 7).
- **The lines are made again** when a unit of the hierarchy is in another province, or the
  selection or the order of battle changes. *Ours:* from the units as they are, again where a
  command has run since - every change to a unit, its place or its leader's reach is one, an hour
  among them - or the unit, the setting, whether the layer is seen or the surface changed; at first
  each frame, which for a theatre's headquarters was a walk of hundreds of units a frame
  (`docs/performance.md`, section 19).
- *Ours:* **a switch of the debug menu (Shift and 4), "Hide the lines of garrisons"**, leaves out the line of every unit
  under the selected one whose first brigade is a garrison brigade. The AI puts those straight under the theatre, and
  their lines covered the rest of its hierarchy. A garrison selected itself keeps its own line; off when a game starts,
  and kept nowhere.

**The rings.** Apart from the lines, and whether or not they are switched on: `confirmed`

| counter | ring |
| --- | --- |
| the selected unit | white |
| the selected unit, where an AI commands it or a unit above it | the counter type's `color1`: green |
| **every unit under the selected one, at any depth** | the counter type's `color2`: a pale blue-green, `0.28 0.8 0.82` |

- Every counter of a stack that is one of those wears it, not only the top one, and each
  pulses as the selected one's does (section 2).
- A unit under the selected one that is selected itself keeps its own ring.
- The first reading missed the ring of the units under it; an account of the original and a
  screenshot put it right. On that screenshot the selected headquarters wears
  green - an AI commands it there - and the three counters under it the blue-green.
- The original gives the rings out when a unit is selected and takes them back when it no
  longer is, so a unit attached under it in between has none until then. *Ours:* they
  follow the order of battle as it is.
- **The ring is all there is under a selected counter.** The original has a mark for a
  selected unit, `selection_projection` of `interface/mapitems.gfx` - a picture laid on the
  map under the unit's stack that grows, turns and stays until the unit is deselected,
  following it as it marches - but **it makes it only where `alwaysCounters` is off**, for
  the units' figures [exe] (`reversing/findings/FINDINGS-movement.md`, section 13.8).
  With counters, which is the install's setting and the only one here
  (`docs/compatibility.md`, entry 12), it makes none, so none is drawn here
  (`movement.md`, section 7).

A unit out of radio range is any link up its chain of command letting less than all of its
command through (`leaders.md`, section 8); its line is dark red and drawn from the broken half
of the picture, standing still. Built and checked with `--click`: the Soviet 42nd
Corps and its two divisions, out in Karelia, have such lines. The green ring is built:
a selected unit with an AI agent on it or on any unit above it - or a plan switched on, which a
player's hand-over sets at once where the agent comes with the AI's next pass. Looked at with `--click`.

## 9. Buildings on the map, the port and the airfield

Read out of the original for the port and the airfield, which are how a fleet
in port and an air unit at its base are seen and picked:
`reversing/findings/FINDINGS-seaair.md`, section 6, and for the capital marker
`reversing/findings/FINDINGS-citypoint.md`. `confirmed` unless marked.

**Every plain `billboardType` is drawn through the install's own `billboard.fx`**,
translated for the canvas (`reversing/findings/FINDINGS-billboardfx.md`): the
buildings here, the moving unit's pointer (section 2), the battle markers (`combatview.md`)
and the air map mode's large pictures and icons (`airmap.md`). Every plain type shares the
one effect kept under the key `Billboard`, the file `gfx/FX/billboard.fx` unless a type
names another, technique `standard` by name; an unselected picture is drawn at a
`vMultiplier` of one - a selected one at 1.5, which nothing selects - and the quad is always
a square. *Ours:* a picture's frame is chosen by the part of its texture drawn rather than
by `vXOffset`, which stays nought, so one material serves a layer; and a battle marker's
number is written over its badge in an item of its own, the effect not being for text. The
pictures the original moves after hanging them - the large air and naval base and
anti-aircraft pictures, the battle and convoy icons, and a building's `building_nudge` - do
reach the place they are moved to, which the reading had left open: two
screenshots of the original's air map mode have the air battle icon east of a
province and the bombing icon south-west of it in one and north-west in the other - 3 east,
3 south and 3 north, as read. Here they stand there too.

- **A province shows a picture for every building it has any of that `buildings.txt`
  declares `onmap`**: its air base, its naval base, its forts, its anti-aircraft guns, its
  radar and the rest. The picture is the `billboardType` named `building_` and the
  building's name, of `interface/mapitems.gfx`. **Only where the player knows the province at
  all, or the building is declared `visibility`** [mod: common/buildings.txt]; a port or an
  airfield shows itself in use - its second frame - only where the player knows the province
  at 2 or more [exe] (`reversing/findings/FINDINGS-seaair.md`, section 6).
- **It stands where `positions.txt` puts that building** in the province -
  `building_position = { air_base = { x y } }` - and is a square of twice the type's `scale`
  a side, 5 map units for all of them in the base game. The original translates the picture by
  the building's point less the label point, each half in single precision, and hangs it on the
  province's anchor at the label point [exe], which comes to the point itself: **a world point**,
  a pixel's middle on whole figures, as the capital marker's city point is - so the 2D map draws
  it half a pixel east and south of the file's figures (`mapdraw.md`, section 3). So do the large
  base pictures, the rings of range and the resource icons, which stand on the same points.
  *Corrected*: a placed building had been drawn at the file's figures as they are, half
  a pixel west and south of the original's and of everything else on the map, and a click on its
  picture asked of the same wrong place.
- **A naval base's and an air base's pictures have two frames.** The second shows for a port
  **with a fleet lying in it**, and for an airfield **with an air unit at home** - one whose
  base it is and which is there. The first is the dim badge of an empty base.
- **A click on a port's or an airfield's picture picks the next of the player's units in
  it**, one each click, round and round: of a port the fleets lying in it, of an airfield
  the air units based there, wherever they are. The original keeps a list for each, turns it
  by one at each click - the first unit goes to the end, and every unit that is not the
  player's after it - and selects the one that is then first; so the first click picks the
  second of several. A click on any other building's picture goes on to the province under
  it, which opens the province view (`provinceview.md`).
- **A counter over a building's picture takes the click** [exe]: the original scores every picture under the pointer and
  takes the highest, a building's picture 1.0 and a counter `(its place in its stack + 1) × 0.1 + 1`, so a counter always
  wins (`reversing/findings/FINDINGS-seaair.md`, section 6, read off the bytes). Here counters are asked
  before buildings, which comes to the same.
- **While a docked fleet or a based air unit is the one unit selected, a click still goes where it is aimed** - *ours*, by
  the user's decision: the original then offers no building's picture and no unit elsewhere, so that every
  second click on a port is lost, as seen in the running game (`docs/compatibility.md`, entry 26).
- The original has a second picture for three of them - `large_air_base`,
  `large_naval_base`, `large_anti_air` - which a province keeps beside the first and asks
  about a click at any height.

**The capital marker** (`reversing/findings/FINDINGS-citypoint.md`, section 3), read and built:

- **It stands on the province that is the acting capital of the province's owner** [exe] - the owner and not the
  controller, so an occupied capital keeps its owner's marker, and a government in exile sitting in a host's province
  shows none there, the province being the host's. A province with no owner or no controller shows none. **No test of
  what the player knows**: every country's capital shows, the buildings' intelligence test is theirs alone.
- **It stands at the province's city point** (`map.md`, section 4) - `positions.txt`'s `city`, or the centre of the
  bounding box - as a building's picture stands at its building's place: the original works it out as the city less the
  label point in double precision, narrows it to single and adds the label point back, which comes to the city point.
  So Portugal's stands 0.86 east and 3 south of Lisbon's centre and every other capital's on its centre, in Their Finest
  Hour [mod: the files].
- **It is the `billboardType` named `capital`** of `interface/mapitems.gfx` [mod; the name exe], drawn as a building's
  picture is - through `billboard.fx`, a square of twice its `scale` a side (5 map units in the base game, 3 in BlackICE),
  frame 0 - in the buildings' group, so **in the close view alone** like them (section 7). The original makes one for
  every province and shows or hides it every fifteenth frame by the rule above, so it follows a moved capital at once;
  here the pictures are worked out again whenever the counters are (section 7), which is every day and every move.
- **A click goes through it** [exe]: the original's hit test of a province's pictures never asks the marker.

*Inferred*: the order the original draws one group's pictures in was not read; a province's marker is made before its
buildings' pictures in the one call, and here every marker is drawn before every building, so a building on the same
point lies over it.

**A building `positions.txt` gives no place stands in the middle of its province** - its label point, the centre of its
box, which nothing in the file moves (`CMap.LabelPositions`) - and so do the fleets in its port and the air units at its
base where a drag box asks for them. Observed in the original, of the resource icons that share a building's
point (`mapmodes.md`, section 5); before that it stood at the province's unit point, ours, the original's not read.

*Ours:*

- the units of a port or an airfield are gone through in the order of their numbers, where
  the original goes by the order they came in. Decided: "Its fine the
  way it is";
- every building's picture is drawn all through the close view and none in the far view
  (section 7) - **and none in the air map mode or the naval, nor a capital marker**, which is the
  original's and not ours [exe]: those two modes take the whole group off the map and none of it
  can be clicked there (`airmap.md`, section 5). Of the three larger pictures, `large_air_base` and `large_anti_air` are the
  air map mode's, sized there by the level built (`airmap.md`, section 5, read since);
  `large_naval_base` is the naval mode's (`mapmodes.md`, section 11);
- a click has to fall on the round badge, two thirds of the square across - measured on the
  two bases' art;
- a selected fleet in port, or air unit at its base, has no counter and so no ring.

**A coastal fort's picture is never turned, nor any other's**: `orientation = yes` in
`buildings.txt` [mod], which only the coastal fort declares, sets a flip on the building's picture where it stands
past the naval base on the positions' third co-ordinate - and the flip never reaches the screen, the billboard effect
neither turning the quad by it nor reading it (`reversing/findings/FINDINGS-seaair.md`, section 6;
`FINDINGS-billboardfx.md`, section 2). That is the "flag on a port building's picture" this listed as not read: the
fort's `orientation`, not its `port`. So every building's picture here stands as drawn, as the original's do; a mod
that declares `orientation` gets nothing from it in either. `confirmed`.

Not read: the order two pictures that overlap are asked in - `buildings.txt` says in a comment that it is the order of
that file, "so leave bases on top".

## 10. The deploy menu's tooltips

Read in `reversing/findings/FINDINGS-orderstooltips.md`; built in
`CDeployMenuTooltips` (`lib/OpenHOI3.Interface/Tooltips`) and tried with `--click`. **Only the
menu's lines speak**, each anywhere on it, its name over its button too: a line for each of the
unit's brigades, `£` and its type's key - which draws its counter - a space, its name and a line
break, as the unit panel's counters say (`unitpanel.md`, section 10.1).

- **A finished unit's line** says so only for a land unit. **A fleet's or an air unit's says
  nothing** - the original asks whether the unit is a land unit first. Kept as read.
- **A line of a unit the new one may join** says it whatever the unit is: a fleet lists its ships.

Nothing else in the menu says anything; its own close button would say `CLOSE`, as every
`closebutton` nothing else claims does, and the menu has none.

## 11. The front line of a headquarters under an AI

Read in `reversing/findings/FINDINGS-frontline.md`; built in `CFrontLines` and drawn through the install's `front.fx` with its `front_arrow` picture. Hardcoded but that effect and that picture [mod]; it has not been reviewed in play.

A selected headquarters of the player's under an AI, its own or one above, has a line for **its own plan's area**. It comes when it is the single unit selected or its area changes, and goes when it is no longer selected or no AI is over it; an area gone empty leaves the line as it was. It is not drawn again on the hour, and it has no map mode, height or setting that hides it.

Each province of the area in the plan's order is walked for its neighbours on **foreign land**: land held by someone not the unit's owner, not allied with it, not fighting beside it and with no puppet's tie either way; a friend at peace counts. Each step's point is **half way between two provinces' centres**, so the line does not follow the borders' pixels. What a walk cannot reach starts a new chain, and chains that meet are joined by the original's eight tests. A chain's points are eased twice (all but the two at each end) and their corners cut once, then made a strip six wide - a corner goes along the two segments' average normal, not lengthened - the distance so far along it and 0 or 1 across. It is flat on the map at height 1, not depth tested, drawn once and not again a map's width over. All of what makes it black and dashed is the picture, two dashes every 6.67 map pixels.

## 12. A plan's objectives and arrows

Read in `reversing/findings/FINDINGS-frontline.md`, section 7; `CPlanMarkers`, `CPlanMarkerLayer`. Hardcoded but the pictures and types in `items.gfx`, `core.gfx` and `arrows.gfx` [mod]; they have not been reviewed in play.

While a headquarters of the player's under an AI is the single unit selected, **every** plan of the player's under an AI shows: a marker on each objective - `icon_objective_strip` and the province's name in white, the frame and the grey of `MapObjectiveOther` for a plan not the selected one's - and, for a land unit with an axis, an arrow along it, `AutomationArrow` or `OtherAutomationArrow`, from province centre to centre and a quarter of the last leg further, drawn fully walked and twice, as the original makes two. No point is added beyond the ends, as a unit's own arrow has: the curve's first and last points only bend it, so the band runs from the path's second centre to its last, and the quarter-leg point is never drawn. A path of two provinces is three points, too few for the curve, and shows no arrow (at first the unit arrow's leads were added and the band ran from the first centre to the quarter-leg point).

**A right click on a province**, with a land headquarters selected that holds an agent itself, is the plan's: plain, it makes the province an objective or takes it off (priority 400, to be held, and the agent's area worked out again); with Shift it draws the axis there from where the unit stands. A unit under an agent above it takes no order at all.

**A headquarters handed over runs as a country the AI runs does**: its divisions are committed, marched and sent to attack, its fleets and air units managed, with what its own plan says. Its objectives narrow its area: an objective on land the country does not own makes the fronts beside that objective's area the only ones taken, hot fronts and war candidates apart, and the area is worked out again at once (`reversing/findings/FINDINGS-setarea.md`, passes A to D). An objective in an area none of the theatre's fronts face changes nothing, the fronts being the theatre's own, as confirmed of the original; `OpenHOI3.SaveCheck automate` is the trial. ~~The plan starts at Prepare with its air and naval stances lowest, as a theatre's adoption gives it.~~ **The plan starts
defensive, ground, air and naval**, by decision (`compatibility.md`, entry 32); the original's theatre
adoption gives Prepare and the air and naval stances lowest.

**What the axis does**: it is no order to march. At Attack or Blitz a province of the enemy's scores more as a place to attack where it is on the axis, and a little more beside it, in `CLandAttack`; at other stances it does nothing. The AI's own axis is only ever drawn for countries it runs.

**The path leaves out the province the unit stands in and ends on the goal**, in the original by both ways it is made, as `CRouteFinder`'s does here (read in `reversing/findings/FINDINGS-frontline.md`, section 7). So the band begins at the second step's centre, and an axis whose goal is one or two steps away draws no arrow.

**Ours**: the route is `CRouteFinder`'s, where the original searches differently - read, not built. The click's search is the movement search with a planned finder that keeps only the step's own tests (edge kind, the coast, where the unit may stand) and drops the supply, fuel and relation tests, and asks nothing of the goal, so an axis into a neutral country's land finds no way here where the original's does. The AI's own axis (`CPlanAxis`) is a land route of its own in the original: a neighbour is stepped to only where the country may walk on it, no step is taken out of a sea province, and the estimate is the movement search's. The name's size on the map is a reading of the type's scale. A headquarters' `army_role` is not tested, there being none here.

## 13. The counters on their way

*Ours*, at the user's asking ("rn units just snap ... It should be a fast thing, sure, but it should also feel
good"), where a mod's map look asks - `openhoi_counter_motion` in `interface/openhoi/maplook.txt`, in an enhanced game alone;
without it, and with the player's box off (`unit_motion`, `gameoptions.md` section 3), a counter is where its unit is at once,
as the original's.

    openhoi_counter_motion = {
        move = 0.30     # the seconds a counter takes to its new place, at the most
        turn = 0.24     # a pointer's turning, coming out and going in
        fade = 0.18     # a counter appearing or going, its flag and figures too
        appear = 0.30   # a counter new to the map fading in, by the wall's clock at every speed; without it, fade
        touch = 0.22    # a counter answering as it is selected
        way = 160       # over a longer way than so many map pixels nothing travels
    }

**What moves.** The counter goes from where it is drawn to where it comes to stand: to the next province, to the moving stack's
place as an order is given and back as it is cancelled, to a battle's side, and by the step of a fan as a stack makes room. The
pointer turns about its counter the shorter way round to a new direction, comes out as a way is given and goes in as it
ends. A counter fades in where its unit is new to the map and out where it has gone; the player's and his friends' fleets come
out of the port they leave and go into the one they reach, their aircraft the same with their base - of another's nothing is
shown but what the original shows. The flag, the figures and the name of the counter on top fade as another comes on top, and are drawn from the first though nothing of them shows yet (a counter come on top in a game standing still had
none until the camera moved).
A counter selected grows by a fourteenth and brightens, for a fifth of a second.

**The rules** (`CGlide`, `CCounterGlide`, `CCounterPace`, `CCounterMotion`, tested in `CounterMotionTests`):

- **A way is run by one curve**: what is left of it is `(1 - s)^3 (1 + 3s)` of the whole at the share `s` of its time, so it
  answers within a frame or two, is quickest a third of the way and stops softly. Begun again on the way - an order changed, the
  next province reached - it goes on **from where the counter is drawn, with the speed it has**, held to what does not carry it
  past its end.
- **A short way takes three quarters of the time**, a province's the whole.
- **The game's speed cuts the times**: up to six hours a second not at all - the four slower speeds run at most two - and
  beyond by the root of it, to 0.45 at the least; and a unit's way to another province takes no more than 0.6 of the time since
  its last, so that **no counter is on its way to a province its unit has left**. Under a thirtieth of a second it is not made.
- **But a counter new to the map fades in over `appear`, which no speed cuts** (the user: "when you view units that appear
  (were not rendered) they should fade in ... playing the game kinda breaks it and makes it instant. Like due to high speed"):
  cut, the 0.18 seconds were 0.08 at the top speed, three to five frames of which the last two are all but whole. New is a unit that
  had no counter as the counters were last *drawn*: seen through the fog, deployed, split off, out of port or off an airfield.
  One that moves, is selected, takes another place in its stack or has other figures is not, nor is one the camera comes upon,
  one the zoom shows again or any of a game just loaded: those are there at once. One gone that is back while it still fades
  out comes up from as much of it as there is. Without the key it is `fade`, cut as the rest. Going stays `fade`.
- **A jump is not travelled**: over a longer way than `way` the counter fades out here and in there, and where the game itself
  jumped - backwards, or more than 48 hours between two looks - everything is where it is.
- **Only counters in view have a motion**, one on its way out of the view among them; one the camera comes upon is simply
  there. Six hundred move at once at the most.

**How it is drawn** (`src/Map/CUnitCountersMotion.cs`). The counters are drawn at the places they come to stand, as ever; one
that moves has its canvas items moved, turned and faded over that each frame, in the map's own space - so it neither swims nor
shakes as the camera moves or leans - and **nothing is drawn again and nothing of the game asked**: the motion goes on while the
hours run beside the frame. While nothing moves it costs a test of a count.

**What follows a counter.** The arrow of a selected unit's way starts at the counter where it is drawn; out of another province
it runs through the place the counter comes to, that leg walked, until it is there. The ends of a hierarchy's lines travel as
their units do (`CPointGlides`), a line growing as a unit leaves its commander's province. A battle's marker glides where its
sides' first units change.

**The pointer finds a counter where it is drawn** - a click, the tooltip, the box - on its way too. A click given while the hours
run beside the frame waits for them, and is for the counter that was under it then (`CMapView.UnderClick`), wherever it has gone
since.

**The arrows on the leant ground** are laid again as the leant camera moves, from what was last read (`LayWaysLeant`), those in
the view: they had been laid once an order or an hour and slid over the ground as the camera moved between.

Only what is drawn: no command, no save, no hash knows of it. Of `--click=`, `units:/folder/name.csv` writes down where each
counter that moves is drawn, a line a frame, and `counter:Name` clicks that unit's counter where it is drawn in that frame
(`scounter:` with Shift): so a click on one in the middle of its way was checked, leant and not.

## 14. A unit's arrow filling between the hours

*Ours*, at the user's asking ("For now the arrow fills tick by tick but it isn't smooth"), with the counters' motion
(section 13) and switched by the same: the mod's `openhoi_counter_motion` and the player's box. Without either the arrow is
filled as the original's, cut by cut, once an hour (`movement.md`, section 7).

**What is filled.** The original counts the unit's progress over the distances of its whole way, while each leg has twenty cuts
however long it is: on a way of a long leg and short ones the filling ends elsewhere than where the unit is, and starts again from
nothing in each province. Here it ends **on the leg the unit is on, as far as it has walked that leg** - where all legs are of a
length, the same - so that it is at the next province as the unit comes into it, and what follows goes on from there.

**How it flows** (`CHourFlow`, `CWayFill`, tested in `WayFillTests`):

- **At the four slower speeds it goes on to where the next hour will find it**, evenly, and is there as the hour is: what the next
  hour adds is worked out as the hour itself does (`CMapArrows.NextHourOfLeg`) - nothing for an attack's delay, an hour given to
  start at, a support attack, a unit cut off before an enemy's ground - and the time is the clock's, with that the last hours took
  to be worked out. So it is ahead of the game by a part of one hour and never by more. An
  hour that takes the unit past the next province - an aircraft's takes it over several - takes the filling on over the legs after it,
  but not out of an enemy's, nor of a battle.
- **At the top speed, and in a game followed from another machine whose hours come as often**, it follows the game a quarter of a
  second behind, closer the faster the unit is, and never passes it. The hours come there some four to six at a time, unevenly, and the
  one a day turns in takes three times as long: it slows for that and does not stand.
- **It never goes back while its unit goes on**: slowed, by a battle or by mud, what was shown too soon waits until it is true. A unit
  that is to wait is put right within a tenth of a second.
- **The game standing, it stands**, where it is.
- **Another way is shown as it is at once**: a new order, a way begun anew, a retreat. One added to at its end goes on.
- **Into the next province with the counter**: the arrow then begins at the counter where it is drawn (section 13), with the leg
  behind it filled; the bend goes over from the province's point, through which the arrow ran, to where the counter comes to stand,
  and the leg behind bends no wider than it is long (`CArrowBand.Build`, `shortFirst`), where the spline threw it out in a loop as it shrank.
  Several provinces walked at once are one such leg, as the counter travels over them in one.
- **Where the game jumped** - a save, a playback gone back - every arrow is as if new.

**What is drawn.** The end of the filling lies anywhere between two cuts, soft over half a map pixel, by a parameter of the arrows'
effect: **`OpenhoiFill`** in the mod's `gfx/FX/arrow.fx`, nought in the file and set by the engine for these arrows alone. An effect
without it - the base game's - is filled up to a whole cut, as ever, by the same flowing figure. Between two hours only
`CurrentProgress` of each arrow in view is set, by the frame, from what was read as the arrows were laid; **nothing of the game is asked while
its hours run**, and an arrow whose way is as it was is not laid again as an hour passes, as each was before. The game standing and every arrow
showing what it is to, nothing is looked at.

An arrow of a strategic redeployment, a retreat, an attack, a landing, a fleet and an aircraft is the same arrow. The convoys' and the plans' are
drawn whole and fill nothing. The battle markers' bar and the hierarchy's lines show no progress of a march and are left.

Only what is drawn: no command, no save, no hash knows of it. Of `--click=`, `ways:/folder/name.csv` writes down how far each selected unit's
arrow is filled, a line a frame, and `ways:end` ends it.

## 15. Which counter is drawn over which

**The original's order**, and ours without a mod's word: a counter's picture faces the camera with every other at one height over the
map, and each is drawn over those queued before it (`reversing/findings/FINDINGS-counters.md`, sections 10.1 and 10.3, `confirmed`).
Within a province that is the order of its stacks - standing, moving, attacking, defending, air. From one province to another it is
the order the map's objects come in, by nothing of where they stand; which that is was not read, and here every standing stack is
drawn before every moving one, and so on. So a unit given an order went over the counters of the province south of it, its lower edge
over their upper.

*Ours*, at the user's report ("counters that should be behind others are rendered on top"), where a mod's map look declares
the counters' motion (section 13), the player's box on or off: **what stands farther south is drawn over what stands north of it.** A game
without it keeps the original's order.

- **A counter's row is its foot's**, the lowest edge drawn of its stack: of one size, in the near view, the stack's own place; far, where a
  higher rank's is larger, the largest's edge, longer on the ground by as much as the camera leans.
- **The stacks of one province stay together** in the original's order, on the province's row with the lowest edge of them all, and each stack
  in its own (section 3): a selected unit is on top of its stack and of no other's. A sea battle's two sides, which stand apart, each go by their own.
- **Level ones** go by the province's number, so nothing flickers; and rows are the map's, not the screen's, so a camera moved, leaning or
  swaying changes nothing.
- **A counter on its way** is one of the stack it goes to while it is over it, else one of the stack it left while over that, and between the two
  goes by its own foot: it changes places with a stack of its own only where they no longer touch. One whose unit is gone fades where it stood.
- **What a click finds is what is drawn on top.**

- **The pointer of a stack's top counter lies over every counter** where it stands beside its own, so that a stack on that side does not hide where the
  unit is going; the others' go with their counters. The original draws every pointer under every counter (`FINDINGS-billboardfx.md`).

The flag and the figures go with their counter; the lines, the arrows, the battles' markers and the weather are layers of their own, as they were.

`CCounterDepth` and `CCounterOrder` say it, tested in `CounterOrderTests`; `src/Map/CUnitCountersOrder.cs` draws by it. The stacks in the view are
put in order as they are drawn, and drawn in it; between two drawings nothing is looked at unless a counter travels, and then the canvas
items are told a place only where it is another than before. The cost: `docs/performance.md`, section 54.

## What is not built

- ~~**A leader's name on a counter**, and the orange corner of a unit with a brigade being
  changed into another type.~~ Built: the orange corner with the brigade upgrades (section 2,
  `CCounterShading`; `upgrades.md`), and the leader's name, by `show_unit_names` (section 2,
  `CCounterText.Name`).
- **The red frame of a moving unit's pointer.** Its picture has a green one and a red
  one; when the original shows the red was not read.
- ~~**Dragging a unit's line onto the map.**~~ The original has no such drag; the line goes into the order of battle
  browser (section 6).

## What is not established, in one place

For the reverse engineering:

- ~~how a province's **five stack points** are made from its one `unit` point~~ - read (section 1);
- ~~what a counter's **place in its stack** is taken from~~ - read (section 3); what else
  the original's frame does with a province's units in a battle, showing or hiding them, was not;
- what a **text's size** is divided by;
- who tells a unit's picture it is **seen from far away**, and what hides a counter and a
  building's picture in the far view - the heights are read (section 7), the routines
  that act on them for the drawing are not;
- how the map shows **where a unit may be placed**, and the click that places it;
- **when the alert comes up**;
- the **carrier air group** rule among the units a wing may join.

And what a look beside the running game would still settle: whether a counter is the
size it is there at the same zoom, the far counter's texts - only the near one has been
measured - and which way a stack fans.

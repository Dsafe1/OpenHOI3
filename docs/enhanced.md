# Candidates for the enhanced engine

The normal engine does what the original does, its faults included. An **enhanced** mode changes or fixes some of them (*The shape* and *What is built*, below). This file is the list of what it changes and of what it might: an entry not marked as built is a candidate, and nothing about it is decided.

**To look up what an enhanced game has, read [`enhanced-features.md`](enhanced-features.md)**: everything built, by subject, with how a player reaches it and what a mod supplies. This file is the candidates, the decisions and the history of each; whatever is marked built here has its row there, in the same session.

**The marks.** ✅ built - in the enhanced mode, or in every game where the entry says so. 🟡 built in part, the entry saying what is left. ❌ not built, which includes what was decided to be kept as the original's. *The shape* is what was decided of the mode itself and carries none.

Add to it whenever a spec records something of the original's that looks like a mistake. Say what it does, why it is a candidate, and where it is written down. When the enhanced engine takes one up, mark it done here and leave the normal engine as it is.

**Kinds:** *bug* (the code does not do what it plainly means to), *oversight* (a case nobody thought about), *display* (what the screen says is wrong or misleading), *dead* (a rule, figure or control that does nothing), *unfinished* (a feature left half made).

**Risk** says what a change would disturb. *None* means only what the player sees. Anything that moves a figure can also part the game from the savegame checks of `docs/savecheck.md`, which is why these belong in a separate mode.

**How this list was made.** A survey of `docs/mechanics` by the phrases its specs use for such things ("kept as read", "looks wrong", "does nothing" and so on), with each hit read in context. Of 102 keyword-searched files, about 75 had flagged passages read in context, and 26, mostly tooltip, map and format specs, were searched only, so an oddity described in other words may be missing. Nearly all of this comes from reading the original's code, not from watching it; only the entries that say so have been confirmed. Section numbers are from the spec named.

## Asked for

- 🟡 **Everything BiceLib adds to the original.** BiceLib, the DLL the BlackICE mod injects into the game, adds tooltips, hooks and patches; all of them should be considered for the enhanced engine. They are not listed here: they are written up as behaviour, with no address in it, in the mod's own `docs/bicelib/features.md`, which is what this project reads of BiceLib and all it reads (*The shape*, below). Its offsets are no part of this project. **The normal engine gives none of them** - decided: making compatibility patches for a DLL made for another binary is not prudent; the normal engine is finished first, and BlackICE tests the original's own modding API (it runs without the DLL, but for the max infrastructure fix, `docs/compatibility.md`, entry 29). The enhanced engine takes BiceLib's patches and mechanics in outright, with **an API for mod-defined native interface elements** in place of BiceLib's overlay. A first attempt at giving them to the normal engine as a Lua shim, `OpenHOI3.BiceLib`, was taken back off main and discarded; the enhanced engine starts afresh, natively.
- ✅ **Shipped inside its mod.** Decided: a mod written for the enhanced engine ships the version of it the mod was made for, in the mod's own folder under `tfh/mod/`, laid over `tfh/` and the install as the normal engine lays a mod, and names it in its descriptor; the launcher runs that version. Its saves record the engine they were made with, and whatever players check between them checks it too, the file checksum not covering it. `launcher.md`.
- ✅ **The production queue says how a line's cost and time were worked out.** Asked for: the tooltip of
  a line in the queue said only whether it was going at full speed. Built the same day: in an enhanced game whose
  localisation has the texts, a unit's line adds, under its speed, a table of the type's own figures, every term of
  the cost and time, what they multiply to, the build speed, the least and the reserves' share, the result for each
  brigade and the unit, the IC one of the unit comes to in all, and where the line was priced on figures that have
  changed since, what it still holds (`mechanics/productionscreen.md`, section 8; `CProductionCostText`). Words by the
  keys `OPENHOI_PRODUCTION_COST_...`, the heading's switching it on. A building's, a convoy's and a brigade's change of
  type's lines the same day, each by its own price, by the user's word. *Display.* Risk: none.
- ✅ **The research queue says how a level's cost and days were worked out.** Asked for, like the
  production queue's. Built the same day: in an enhanced game whose localisation has the texts, a line of the research
  queue adds, under the original's tooltip, a table of the difficulty's cost, each theory's and practical's share of the
  bonus with the country's level and the weight, nuclear research, the cap, the cost in leadership-days, then the research
  efficiency, the penalty for researching ahead of time, the leadership the line is given a day, what is left of it and
  the days - the line's own (`mechanics/technologyscreen.md`, section 9; `CResearchCostText`). Words by the keys
  `OPENHOI_RESEARCH_COST_...`, the heading's switching it on. *Display.* Risk: none.
- ✅ **The consumer goods slider says how its need was worked out.** Asked for, like the two queues'.
  Built the same day: in an enhanced game whose localisation has the texts, the slider's tooltip adds a table of the
  peace or war figure, the standing army's term, the least or most the demand may be, the dissent modifier and the
  need, each as a share of IC and in IC, then the setting and what a day does to dissent at it - the slider's need and
  the top bar's change (`mechanics/sliders.md`, section 6; `CConsumerGoodsCostText`). Words by the keys
  `OPENHOI_GOODS_COST_...`, the heading's switching it on. *Display.* Risk: none.
- ✅ **A search in the leader window.** Asked for, with a place for the button under the window's close
  button and for the search over the trait filters, the game's own checkbox for its ticks: names, traits or both, and a
  box to type in. Built the same day, as two windows a mod declares (`mechanics/leaders.md`, section 12;
  `CLeaderSearch`; BlackICE's `interface/openhoi/leadersearch.gui`). And, asked the same day, a tick for deployed
  leaders: the leaders commanding another unit listed too, with that unit and where it is under the name, and one
  chosen moved off it - which the original's window never offers. Risk: none with the tick off; with it, a click moves a
  leader from one unit to another, as the command allows.
- ✅ **The Strategic Effects window shows the event modifiers too.** Asked for: the heading made two tabs,
  the triggered modifiers and the event (timed) ones, each looking chosen or not, and in the second view each row's
  expiry under the name, from the bottom up, the date orange within a month and red within a week. Built the same day,
  as two windows a mod declares (`mechanics/strategiceffects.md`, section 7; `CEventEffectsText`; BlackICE's
  `interface/openhoi/modifiertabs.gui`). And, asked the same day, in both views: a row's values in a list of their own
  with a scrollbar where they run past the row, and a name with no space broken where it is too wide - BlackICE's
  `AI Zitadelle` ran out of the window and an unlocalised key past its column (section 8; `CModifierCardText`,
  `CLongWordBreak`). *Display.* Risk: none.
- ✅ **A search in the Strategic Effects window.** Asked for: a box right of the event tab that narrows the list,
  looking in a modifier's name and in its effects. Built as a window a mod declares, in both views, the text kept
  while the window is shut and the keyboard given back at a press elsewhere (`mechanics/strategiceffects.md`,
  section 9; `CModifierSearch`; BlackICE's `interface/openhoi/modifiertabs.gui`). *Display.* Risk: none.
- ✅ **Several units dealt out again as units of one template.** Asked for: with more than two units
  selected in one province the reorganise button live again, and a window with what the units hold on the left - sorted
  and coloured as the brigade builder's list, the brigades that switch combined arms on taken together where the
  player has it so, a headquarters' own first brigade left out - a template put together from it in the middle, and on
  the right how many units of it to form and the button; for land, air and naval units. Built the same day, as a
  window a mod declares and one order (`mechanics/restructure.md`; `CRestructure`, `CRestructureCommand`; BlackICE's
  `interface/openhoi/restructure.gui`). Decided with it by the user: a line for each combined arms base group, not one
  for all of them; the selected units that hold most of the template become it, with their names and leaders, and
  units are made only where there are too few; what is left over stays where it is, or goes to a selected unit with
  room. Asked after, the same day: "an option to select a neighbour province to which the reorganised units
  automatically walk after", above the button - built as a province the order names, to which the template's units
  are sent as a click sends them. Nothing like it is in the original or in BiceLib. *Not built*: groups for ships and wings, the designer's
  templates, the AI's use of it. Risk: none to a game that does not give the order; it changes units as the
  original's own reorganising does, many at once.
- ❌ **The brigade builder's technology list can overflow.** The list of what a brigade's technologies are runs out of its box when there are many. A scrollable window is suggested. `builders.md`, 7. *Display.* Risk: none.
- ✅ **A unit's file says what the unit is to the AI.** Built (`mechanics/units.md`, sections 10.1 and
  10.2). Asked for: the original knows thirty-three unit
  types by the keys its code spells out and asks every other type nothing, so a mod's own types are "any other" in every
  rule that sorts, weighs or asks for units (`mechanics/units.md`, section 10). Decided the same day, by the user:
  1. **The declarations are keys inside each unit's own file**, not a file of mappings.
  2. **The figures a rule gives a type become declarations too**, not only what the type counts as - the garrison
     rating, the fitness to land and the like.
  3. **The chains a plan's wants are written by become the mod's**: a type says which wants it may fill and how
     preferred it is there with one figure for each (`openhoi_ai_armour = 100`); a want's chain is the types that name
     it by falling preference, the first the country may use taken, the least preferred where it may use none. Which
     wants there are stays the engine's, each being a formula of its own.
  4. **A type that declares nothing keeps the original's rule by its key.**
  5. **The plans' wants are to reach the scripts**: the original's `CAI:GetTheatreSubUnitNeedCounts()`, which Their
     Finest Hour's and BlackICE's production scripts have commented out and this engine does not yet give - without a
     script reading it the chains decide only the theatre screen's rows and the air units' theatres.

  **Every such key is one line, `key = value`**: in a unit's file the original steps over a key it does not know where
  it is given a single value and logs it where no log shows, but reads a block's contents as the unit's own keys and
  ends the unit at the block's brace (`reversing/findings/FINDINGS-unknownkeys.md`, section 3) - so a block would break
  the file for a mod made for both engines.

  **The keys, named with the user**: `openhoi_counts_as = <one of the thirty-three keys>`, the named
  type the AI takes the type for in every test of what a unit is; `openhoi_garrison_rating` and
  `openhoi_invasion_rating`, the two figures a brigade of the type adds to a unit's ratings (the second so named, and
  not a "landing weight", which would read as a transport figure); `openhoi_ai_<want>`, the preference of decision 3.
  The smaller figures - militia and mountain troops in an attack, militia and police in the garrison dropped, the
  heavy cruiser sighted - get no key of their own for now and follow what the type counts as. **Which type stands
  for a named one** where several count as it and the engine makes a unit or takes a measure, the user's choice of the
  same day between two: one fixed type - the one marked `openhoi_standard = yes`, else the one under the named type's
  own key - and not "the best the country can build", which would be kinder to a late-war country and harder to
  foresee and to test; that one is kept in mind for the measures. **And two things settled as BlackICE's own types
  were gone through**, the same day: **what a type counts as is the AI's alone** - a script's count, an effect's
  brigade, the builders' ration, the split and the tooltip go by the type's own key, so a mod's script sees what the
  original shows it; and **a sixth key, `openhoi_attachment = yes`**, asked for by the user for the division staffs
  and commanders that ride along in BlackICE's divisions: the AI passes such a brigade over where it rates a unit as
  a garrison or for an invasion and where it reads the unit's role.

  *Built*: the one place every rule asks (`CSubUnitType.Named`, `CNamedTypes`); the six keys, read for an
  enhanced game alone and reported in any other; the chains (`CAiWants`); and the scripts' call. Both games play hash
  for hash as before with nothing declared, BlackICE's as an enhanced game (`savecheck.md`, `headless`). *Not built*:
  a production script that reads the needs; BlackICE's own declarations are the mod's, begun the day this was built.
  *Oversight*, for a mod. Risk: the AI's whole use of a mod's units once a mod declares them.
- ✅ **A battle plan's text being placed stays on the map when the window is closed**, where the mouse was, until the
  window is opened again: hiding the window does not let the preview go. Mended in an enhanced game, on the user's word (the fix
  `placed_text_let_go`). `battleplans.md`, 13. *Oversight.* Risk: none.
- ❌ **A building's line in an order of battle could name its building by key.** Asked for: a
  `building_construction` (and a `building_deployment`) names its building by its place in `common/buildings.txt` counted
  from one - BlackICE's Peenemünde file says `building = 24` for `rocket_test` - so a mod that adds, removes or reorders a
  building silently turns every such file onto another one. Accepting the key, `building = rocket_test`, beside the
  number would make the files readable and robust; a number would still be read as today. `units.md`, "A file of units as
  a game runs"; `savegame.md`, 5. *Oversight.* Risk: none - a file written with a key is not valid in the original, which
  only matters to a mod made for both.
- ❌ **A headquarters' supply tooltip could show its subordinates' use.** The unit panel's supply and fuel tooltips give only the unit's own use. For a headquarters it should show its own consumption and, separately, that of all the units under it. `unitpanel.md`, 10. *Unfinished.* Risk: none.
- ❌ **A mission that strikes a building of the player's choice.** Asked for in place of widening the
  installation strike (*Air*, below): a ninth bombing mission whose order carries a building by its key in
  `common/buildings.txt`, bombing that building's working level and the guns. Proposed with it: a building is on the
  mission's list where its entry says `openhoi_air_target = yes`, none unless a mod says so; the mission is given for
  land an enemy holds with a level of it built and flies at the highest working level over the guns; a row more in
  the air orders window with a short list to choose from; an order of ours in the enhanced save. The AI would not fly
  it until its air pass is taught to. `bombing.md`, 1. *Unfinished.* Risk: moderate - whatever a mod opens is bombed.
- ❌ **A file of the rules a leader is chosen by.** Asked for in place of mending the two faults of the
  choosing one by one (*Leaders*, below): the table of what each trait effect is worth to which unit, which is the
  executable's, read from a file of the mod's. Proposed with it: `common/openhoi_leader_choice.txt`, an entry a trait
  effect with its `worth` and a `unit` block of a small set of tests of ours - the slowest brigade's speed, the
  combined arms worth, an adjuster's attack, one figure against another, the first ship's type, a flag or a type
  every brigade or any has; an effect not named keeps the original's line, and with no file the table is the
  original's whole. `leaders.md`, 5. *Unfinished.* Risk: small - who the choosing gives which unit.
- ❌ **Rivers of more than one kind.** Asked for: wide rivers that are almost impassable and narrow ones
  that are easier to cross. Looked into that day and the next; nothing is built.

  *The original has one kind.* A way between two provinces is a river where the walk between their unit points
  meets any pixel of `rivers.bmp` under 254, or where a row of `adjacencies.csv` says `river` (`mechanics/movement.md`,
  section 2). An attacker across one has `RIVER_CROSSING_PENALTY` + its own `river` attack figure + its leader's
  `river_attack`, where that is below nothing (`mechanics/landcombat.md`, section 4), and a unit moving across one has
  its speed times 1 + its own `river` movement figure (`movement.md`, section 5). **The bitmap already holds a width**:
  its palette indices 2 to 11 are ten shades from light cyan to dark blue, the darker the wider, and the original
  reads them to draw the river and for nothing else (`mechanics/mapdraw.md`, section 4;
  `reversing/findings/FINDINGS-mapdraw.md`, C.6).

  *Measured* on 2026-12-04, by running the libraries' own walk over every way between two land provinces - a
  throwaway run, no command of `savecheck.md`:
  - Their Finest Hour: 11,748 of 56,858 ways are rivers, each direction counted; BlackICE's map 11,856.
  - 96.5% of them meet one shade only, so "the widest shade met" is a clean rule.
  - By the widest shade met: 2 to 5, 4.6%; 6 to 8, 32.8%; 9, 27.3%; 10 and 11, 34.3%.
  - **The shades as painted do not follow what a river was worth in the war**: on BlackICE's map the Volga at
    Stalingrad, the Danube at Budapest and the Seine at Paris are all 11, the Vistula at Warszawa 9, the Rhine at
    Mainz 7 and at Arnhem and Nijmegen 6 to 8.
  - 452 of 6,100 river borders are a river one way only, and 739 more differ in the widest shade met each way.
  - With BlackICE's figures - the define -0.8, an infantry brigade -0.1 - infantry crosses any river at a tenth of its
    attack and defence already and armour at the floor of a hundredth: the room is in milder small rivers, in the
    speed, and in what engineers are worth.

  **Decided by the user:**
  1. **The enhanced mode only.** Nothing is made for the original, BiceLib included.
  2. **A border's kind comes from both**: the shade the river is painted in - a mod repainting its great rivers -
     and a row of `adjacencies.csv`, which is where a border is set by hand, not a list in a file of ours.
  3. **A border has one kind, the same both ways**, which also makes the borders that are a river one way a river both.
  4. **A row can make a border plain land, whatever the bitmap says.** The original cannot: a row whose `Type` it does
     not know writes "plain", and the walk, which comes after the file, makes a plain way a river again where it meets
     a river pixel (`reversing/findings/FINDINGS-movement.md`, sections 6 and 7). That order shows in the original's
     own cache, the ways only the file adds having measured distances there; no row of the base game's lies on a river
     pixel, so the overriding itself is read and was not seen.
  5. **A better test of whether a border is a river is a fix of its own** - the next entry.

  *Proposed with it, the names and figures not decided.* The kinds are declared in `map/openhoi_rivers.txt`, which the
  original never opens:

      stream      = { widths = { 2 3 4 5 6 }  crossing_penalty = -0.3 }
      river       = { widths = { 7 8 9 } }
      major_river = { widths = { 10 11 }      crossing_penalty = -1.1  movement = -0.4 }

  `widths` the bitmap's indices that make the kind; `crossing_penalty` in place of the define for that kind, the rest
  of the formula as it is; `movement` added to the unit's own river figure, with a floor so that no speed is nought; a
  figure left out the original's rule. **And `adjacencies.csv`'s `Type` takes a kind's name or `land`**:

      2432;2431;major_river;;Mainz-Wiesbaden
      3164;3097;land;;Budapest-Salgotarjan

  a kind's name a river of that kind whatever the bitmap says, `land` a plain border whatever it says, `river` a river
  whose kind is the bitmap's - the kind that names no figure where the bitmap has none - and `sea`, `impassable` and
  `canal` as today. With no row, the widest shade met over both walks picks the kind. **The original reads both new
  rows as plain and lets its bitmap decide**, so a file made for both engines plays there as it does without them.
  Further:
  - A way stays a river in everything that asks what kind of way it is, and carries its river's kind beside that. The
    kind is read where the attacker's penalty is made, in the AI's own reckoning of it, and in the two terms of the
    speed. The AI's other weights for a river - holding, falling back, placing reserves - are left alike for every
    kind at first.
  - The kind's name makes the keys a mod may give: a sprite for the province view's row, a text for its tooltip and
    one for the battle's line; with none given the original's stand. `has_combat_modifier = BM_RIVER_PENALTY` holds
    for every kind.
  - A shade two kinds list, an index outside 2 to 11 and a key not known are reported. With no file there is one kind
    and a game plays as before. A faithful game reports the file and the new rows and plays as the original.
  - The ways are made again from the map's files at every start, so nothing goes in a save; the new file is to be in
    the play checksum (`mechanics/checksum.md`).

  *Not decided*: whether "almost impassable" stays a penalty and a slow crossing or becomes a gate on what a unit is -
  a far larger piece, the route finder and the AI's plans having to know it - and whether a unit's file gets figures
  of its own for a kind, which would be keys of one value. `movement.md`, sections 2 and 5; `landcombat.md`, section 4.
  *Unfinished.* Risk: none with no file; every river crossing and battle across one once a mod declares kinds.
- ❌ **A river is where the river runs between the two provinces.** Asked for as a fix of its own, apart
  from the kinds above. The original calls a way a river where the walk from one unit point to the other meets a river
  pixel, so the answer hangs on where the two points are and is made for each direction alone
  (`movement.md`, section 2). On BlackICE's map Budapest's unit point stands on a pixel of the Danube: all six of its
  ways out are river crossings, wherever the neighbour lies, and two of them are none on the way back; over the base
  game's map 452 of 6,100 river borders are a river one way only (measured 2026-12-04, as above). One uniform penalty
  hides that; a kind that is almost impassable would wall such a province in. The fix would ask whether the river's
  pixels run along the border the two provinces share. How that is tested is not worked out, and until it is a `land`
  row mends a border by hand. `movement.md`, section 2. *Oversight.* Risk: which borders are rivers, over the whole
  map.
- ❌ **A save could hold the AI's generator.** The original keeps two generators, the game's and the AI's, and a save holds where the game's stands (`seed`, `count`) and nothing of the AI's, which a load seeds afresh. Here a load restores the game's (`compatibility.md`, entry 15) and seeds the AI's from the save's `seed` at its first draw, so a save loaded twice plays the same, but the AI's rolls after a load are not those the saved game would have made. Writing its draws beside `count` would mend that; the decision is to keep the save's keys the original's. `savegame.md`, 4; `landcombat.md`, 8. *Oversight.* Risk: none to a check; one key more in every save.
- 🟡 **A replay of a whole game, for the player to enjoy** - **built**, recording, watching and sharing (`replay.md`, sections 10 to 17), another way than this entry foresaw: the playback makes each load the player made, so nothing has to be added to the save; the list below is still what a load loses, and each entry mended makes a crossing's step smaller. *Still open*: moving to a date without playing everything before it, clearing recordings no save leads to, and a recording that outlives its engine. Wished for: a game recorded from its start to its end and played back to watch, through every save and load the player made on the way. The replay built today (`replay.md`) is **for development only**: it records from one starting point - a new game, or one save loaded - and plays back from that same point, so it never has to cross a load. A whole game's recording does, and that is the headache: **after a load the game must go on exactly as it would have without one**, or the recording's next command finds a different game. Today it does not: a save in the original's keys does not hold everything later play depends on, and entering a loaded game works some of it out again. The next section lists what. So this needs a save of the enhanced engine's own, holding all of it, and a load that does not enter the game afresh - or a recording that carries what a load loses. Every addition is to be checked against it (`CLAUDE.md`, *Always*; `OpenHOI3.SaveCheck reload`), and what it finds is listed there. *Unfinished.* Risk: none to the normal engine; the enhanced save's keys differ from the original's.
- ❌ **A depot for a pocket.** Asked for. In the original a block of land with no port and no capital, beside no
  friend's land, draws on nothing (`supply.md`, section 5), and the day's pass moves goods only between provinces that
  draw on one depot, out to the farther and back to the nearer (section 12): so in such a pocket nothing moves at all.
  What lies in each province stays there, and a unit eats what the province it stands in holds and nothing of the
  next one's. All that changes province is the fifteen days a unit carries with it (section 14) and what an air supply
  brings (`transport.md`, section 13.5); and a country with no overlord pays up to a quarter over for what its units
  draw there, into nowhere (*Economy and production*, below). Seen in a BlackICE game of this engine's: the Soviet
  Caucasus cut off around Baku, 23 provinces eleven days out of supply, 142 supplies in Kizlyar and 131 in Baku beside
  ten provinces holding none; and two provinces of Java with no unit in them, 345 days out of supply, holding about
  5,000 supplies and 15,000 fuel each.

  The candidate: such a block is given a depot of its own, its provinces draw on it, and the pass carries what lies in
  the pocket to where its units stand - the pocket's stock shared out, nothing coming in from outside.

  *Proposed with it, nothing decided*: the depot is the province the group's score takes (section 4), which with no
  port and no capital goes by the infrastructure there and around it; the pocket is still counted as out of supply,
  `out_of_supply_days` and `on_encirclement` (section 18) asking today whether a province has a depot; and its units
  draw as on their own side's depot, which ends the payment into nowhere there. *Not decided*: whether it is a fix or
  a choice; whether what the pocket's own factories would make stays in it, where land cut off from the capital makes
  nothing today (section 15); whether the depot gathers what is spare, as a stockpile does, or leaves it in the
  provinces; what the supply map and its tooltip say of such a depot; and whether the AI is to know its pocket can
  feed itself for a while. `supply.md`, sections 5 and 12. *Oversight*, likely. Risk: none while it is off; with it on,
  the supply of every cut-off block, and a loaded game has to make the same depot again from the save.

## The shape

Worked out while the normal engine still lacked multiplayer, which came first. **The skeleton is built,
and one fix behind it** (*What is built*, below); the rest is not. How it reaches BlackICE and its players
is `blackice.md`.

- **A mode, not a branch.** The enhanced engine is switches in this one codebase, so the faithful rules stay under the
  savegame checks. Should the faithful engine one day be retired, it is that one that becomes the branch.
- **A game carries its rules.** They are an object on the game state, asked at the place a rule differs - never a static,
  as nothing under `lib/` is - and part of what a game is: in the enhanced save, in the state's hash and in whatever
  players check between them. A switch is added when a candidate of this file is taken up, with a test for each arm.
- **A mod's data turns the mode on**, by a file of ours in its layer; with none a game is the faithful one, so Their
  Finest Hour and every mod written for the original are untouched. **Every fix is on unless the mod names it** as one
  it does not want: a mod moving to a newer engine gets that engine's fixes, which is acceptable because it names the
  engine it ships (`launcher.md`).
- **BiceLib's features come in by their kind, not as its functions.** A fix of the original is how the enhanced mode
  behaves. A rule that is a mod's choice becomes a define or a key in the file that already holds its subject -
  **by the user's word, a figure alone**: a mod's choice that is a yes or a no is a **choice**, a name
  under `with` in `common/openhoi_enhanced.txt`, held on the game's rules beside the fixes and **off unless the mod
  names it**, the other way round from a fix. Four were defines given as 0 or 1 before that - a misspelt one was
  nothing and said nothing, three were on at not nought and one at one or more, two were turned on by a 1 and two by
  a 0, and a game's rules stood in two files, one of them the original's. A text
  becomes variables the localisation may ask for. The overlay and what mods build on - windows, map modes, a day's
  call into Lua, a mod's own commands - become an interface at the simulation's edge, a command's body an effect
  block, so that every change stays a command. Not a `BiceLib` table in Lua, and not compiled code shipped by a mod.
- **Where their description comes from.** `docs/bicelib/features.md` in the mod's repository, written on BiceLib's
  side as behaviour - formulas, order, caps, edge cases, what a mod gives each - and the fact base's findings for what
  the original does at each place. Never BiceLib's source or headers.
- **BlackICE stayed playable in the original through version 16, and is made for this engine alone since.** Until
  then one tree served both engines, a third switch in the mod's Lua beside the two it had, and what a rule needed
  declared twice for that time - once for the DLL, once here - was declared twice.
- **What a file meant for both engines may hold**, by the reading
  (`reversing/findings/FINDINGS-unknownkeys.md`): the original passes over a key it does not know written as
  `key = value`, in every kind of file read for it, and does **not** step over one written as a block - the block's
  contents are read as the enclosing object's and its `}` closes that object early. So a new key in a file the original
  reads is a scalar, always. `common/defines.lua` takes new entries and new sections, being fetched by name through
  Lua, and a new file under `common/` is never parsed. No new key goes in a country's or a province's history, where
  an unknown key is taken for a name and acted on. A new key may not be the name of anything a mod declares, the
  original trying a key as a building, a technology, a unit type, a terrain and more before it gives up on it. And a
  condition the original drops is a condition absent - an `and` of it alone holds - so script that leans on a new
  condition needs a gate the original answers false.

### What is built

In the order built; [`enhanced-features.md`](enhanced-features.md) has the same by subject.

- ✅ **The file is `common/openhoi_enhanced.txt`** (`CRulesReader`), in any layer; its being there makes every game made
  from those folders an enhanced one. The name carries the prefix everything of this engine's in a mod carries, or
  stands in a subfolder of its own (`blackice.md`). It may be empty. What it may say:

      without = { minister_tech_decay }
      with = { sub_surprise_per_ship }
      lua_encoding = "game"

  `without`, the fixes the mod does not want, by name. **Each layer may have the file**, and `without` is taken from
  the frontmost one that says it (the user's choice): a submod's file without the key - one that says only
  its encoding - leaves its parent's fixes as they were, where it had replaced the parent's file whole and turned on
  every fix BlackICE goes without; one with the key sets the fixes for both, as before. No file but the frontmost
  was read before that, and no mod had one without the key in front of one with it, so no game's rules changed.
  **`with`, the mod's choices the mod wants, by name** (the user's word; `CChoices`): a rule that is a
  mod's choice and no fix, the original's unless named - `ai_lends_no_units` (`mechanics/agents.md`, section 10.5),
  `lone_brigade_takes_no_place` (`mechanics/attaching.md`, section 8), `no_exhaustion_to_neutrality`
  (`mechanics/warexhaustion.md`, section 2) and `sub_surprise_per_ship` (`mechanics/navalcombat.md`, section 3) -
  and the eighteen that were fixes at first (below, *the eighteen made choices*) and
  `stranded_land_blocks`, a choice from the day it landed (`mechanics/war.md`, section 11).
  It is taken from the frontmost file that says `with`, as `without` is from the frontmost that says `without`, each
  key for itself ("The layer should behave like the without"): a submod's file that says only one of the two leaves
  its parent's other as it was. A fix named under `with`, and a choice under `without`, is reported in its own words.
  **The four were defines before that** - `OPENHOI_AI_LENDS_UNITS`, `OPENHOI_LONE_BRIGADE_TAKES_NO_PLACE`,
  `OPENHOI_WAR_EXHAUSTION_TO_NEUTRALITY`, `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP` - which nothing reads now: an
  enhanced game made from files that still give one is told the choice that took its place and whether the mod's file
  names it (`CGameStateLoader`). **A save written before that holds no choice**, its rules line having had no
  place for one, so it plays on without the four whatever its mod's file says now - a game carries its rules.
  `lua_encoding`, each mod's for its own files alone: its Lua under `script/openhoi/` is UTF-8, made the game's
  character set as it is read, unless it says `"game"`, when its files are run as their bytes (`CModLuaSource`;
  `mechanics/interface.md`, section 6); `"utf-8"` says the rule. Any other key, and a name that is no fix, no choice
  or an encoding that is neither, is reported.
- ✅ **The rules are `CRules`, on `CGameState.Rules`**: whether the game is enhanced, which fixes it goes without and
  which choices it is played with. A rule that differs asks `state.Rules.Has(EFix.X)` where it differs, a choice
  `state.Rules.Chooses(EChoice.X)`. A fix is one value of `EFix` and one name in
  `CFixes` - lower case with underscores, and kept once given out, a mod's file and every enhanced save holding it.
- ✅ **One line says them** (`CRules.Text`): empty for the faithful game, `enhanced`, `enhanced without a b`, or with
  choices `enhanced without a b with c d`, either part left out where it names nothing. That
  line is hashed into the play checksum (`mechanics/checksum.md`, section 8) and is the last part of the state's hash,
  `rules` (`replay.md`).
- ✅ **A decision is taken out of the "decisions available" alert by a tick beside it** (asked for).
  Per country, by an order, in the save; with Ctrl every decision the list shows. The tick is a window
  of the mod's `interface/openhoi` folder, so the original's row is untouched (`mechanics/events.md`, section 12;
  `savegame.md`, section 24). Nothing like it is in the original or in BiceLib.
- ✅ **The decision list is folded into groups a mod declares** (a contribution on the project's issue
  13; amended in its review). A decision names its category in its own block, `openhoi_category = id` -
  one value, which the original steps over - and a header of the mod's `interface/openhoi` folder,
  `openhoi_decision_group`, stands above each group: it folds the group, counts what may be taken in it, lights where
  one may that the alert counts, and ticks the whole group in or out of the alert by the tick's own order. The mod's
  `interface/openhoi/decision_categories.txt` orders the groups and says which start folded. With no header declared
  the list is the flat one. It is interface alone: what is folded is the machine's and kept nowhere, and nothing of
  it is in a game, a save or a checksum but the key in the decisions' own files (`mechanics/events.md`, section 12).
  Nothing like it is in the original.
- ✅ **A fix is switched in a running game by an order** (`CSetFixCommand`, asked for: a page
  "in which we can enable/disable each patch individually"). The game's rules change, and with them the save's
  line and the hash's last part. **It is the host's alone** between machines - "Host only." - an `IHostOrder`,
  which `COrderCheck` refuses from anybody else (`multiplayer.md`, section 4.1), and it runs on every machine and
  goes into a recording as every order does. Refused in a faithful game, for a name that is no fix, and for a fix
  that acts only as the files are read - `unit_figure_decimals` and `tech_repair_cost`
  (`CFixes.IsReadWithTheFiles`), which are in the unit types and technologies a game is made from. A rule asked
  from then on answers by the new state, also while the game is paused; a figure made once a day or once a month
  follows at its next making, and **`OpenHOI3.Fixes` in the mod's scripts is told the change at their next call**
  (at first it stayed what the folders said). A page reads the rules with `OpenHOI3.Rules()` and
  gives the order with `OpenHOI3.SetFix` (`mechanics/modwindows.md`, section 6.6); BlackICE's is Engine Fixes,
  under its Debug tab. It is for trying a fix against the game without it: `common/openhoi_enhanced.txt` stays
  what a new game starts with. **A mod's choice is switched the same way** (`CSetChoiceCommand`,
  asked for: "Please add the page for it in the utility"): the host's alone, run on every machine and
  recorded, refused in a faithful game and for a name that is no choice; every choice can be switched, none acting
  as the files are read. A battle at sea past its first round keeps the surprise it rolled. A page reads them as
  `choices` of `OpenHOI3.Rules()` and gives the order with `OpenHOI3.SetChoice`; BlackICE's is Rule Choices, beside
  Engine Fixes.
- ✅ **An enhanced save holds two keys of ours** at its top, after `gameplaysettings`: `openhoi_rules`, that line, and
  `openhoi_engine`, the version of the engine that wrote it (`launcher.md`, section 8). A faithful game writes
  neither, so its save stays the original's key for key. **A loaded save's rules stand**, whatever the folders it is
  loaded under say; a fix it names that this engine does not know is reported and left out. A save with no such key
  takes the folders'. **A third, `openhoi_rules_form = 2`, written before the line**: the form the
  line is in. A save without it was written before eighteen fixes became choices, and its line is read the old way -
  each of those it did not list among the fixes gone without chosen (*the eighteen made choices*, below).
- ✅ **An enhanced game's saves are in `save games/openhoi`** under the player's folder, written there and listed from
  there (`CSaveFiles.FolderFor`): kept apart from the original's, nobody loads one in the original.
- ✅ **A mod's Lua is told**: `OpenHOI3.Enhanced` is true or false, and `OpenHOI3.Fixes` holds `true` under the name of
  each fix that is on (`CLuaRules`) - so a script made for both engines asks `OpenHOI3 ~= nil and OpenHOI3.Enhanced`.
  **They are the game's rules**: the folders' as the scripts load, before there is a game, and from the
  first call that hands the scripts a game on, that game's - a loaded save's, whatever the folders now say, and a fix
  switched in the running game at the next call (`CAiScripts.Bind`). At first they stayed the folders', so a
  save whose rules differed had the engine and the mod's script each leave a fix to the other, or both make it. A
  script asks them where it decides, not once as it loads: a value kept from the loading is the folders'.
- ✅ **A mod's script is given a gate**: `has_global_flag = openhoi_enhanced` holds in an enhanced game without the
  flag being set, and the original answers it false, so a condition the original does not know may stand beside it
  (`mechanics/effects.md`, section 3.1).
- ✅ **The first fix, as proof: `minister_tech_decay`** (*Economy and production*, below).
- ✅ **The second, to be seen: `simplified_terrain_sea`** (the user's choice for trying the mode: "much more
  visible than the minister one"). The Simplified Terrain map mode sets the air mode's map style in place of its own, so
  the water is drawn from the provinces' colours, and gives each sea province its terrain's colour as it gives the land
  (`mechanics/mapmodes.md`, section 6). Display only.
- ✅ **BlackICE's working copy holds the file**. It goes without three fixes that
  move the balance, until the mod's figures have been looked at: `air_defence_counts`, `southern_seasons` and
  `amphibious_defence`; and without `sea_defence_counts` too, for the same reason. By now the
  four are choices and the mod leaves them unnamed, naming under `with` the fourteen other former fixes it played
  (*What is built*, the eighteen made choices).
- ✅ **The statistics record** (`mechanics/statisticsrecord.md`): every country's 72 figures kept each
  day in the game and its save, a packed block a country's year - about half a MiB a game year of BlackICE - with
  the collection a rule of the lobby, `OpenHOI3.Statistics` for a page and the record written out as files when
  asked. Display only.
- ✅ **The playthrough record** (`mechanics/playthrough.md`): what happened in the game - every unit made,
  moved and removed and why, every battle with its sides, units, commanders and losses, convoy raids, leaders, wars, a
  country's ministers, laws, technology and month - kept as tables in the game and its save, a packed block a table's
  year, and `OpenHOI3.Playthrough` for a mod's pages: a unit's, a battle's, a leader's, a war's, a country's. Read by
  nothing in the game. Proposed for a mod's wiki of the playthrough; what to keep is the project's to decide once
  pages are built on it.
- ✅ **The Wiki** (`mechanics/wiki.md`): the playthrough record as an in-game encyclopedia - wars,
  battles (merged and named: Siege, Defence, Fall, Liberation), commanders, units and countries, prose first with a
  chapter of statistics, campaigns and encirclements, `wiki://` addresses to share; a top-bar button, and an Alt and a
  click on what a page is wanted of (F9 as well at first). Proposed by this fork, its departures
  `compatibility.md` 40 to 44. Display only.
- ✅ **Native pages** (`mechanics/nativepages.md`): a mod's Lua fills a window of the game's own interface -
  `OpenHOI3.Gui`, a page that names a `window`, a `host` screen and an `opener` - the user's choice over moving a
  mod's logic into the engine. BlackICE's two slider AI pages are the first, behind buttons on the production and
  technology screens.
- ✅ **The weather's figures as custom map modes** (`mechanics/custommapmodes.md`, section 9): temperature, mud,
  frost, precipitation, cloud, humidity, wind and pressure on the Weather button's list, shaded over the terrain or, by the
  legend's button, in full colours as the others.
- ✅ **The factions as a custom map mode** (`mechanics/custommapmodes.md`, section 10): on the Political button's list,
  each province in its controller's faction's colour, striped with its owner's faction's, with a legend.
- ✅ **Custom map modes** (`mechanics/custommapmodes.md`): a right click on the Infrastructure, Resources
  or Supply map mode button lists what else the mode can shade the land by - a building's level, a resource's
  amount, one of eleven supply figures - in ten shades of one of two palettes, with a legend. Display only. With it
  the Resources mode's tooltip says a province's manpower and leadership.
- ✅ **Built-in interface elements** (`mechanics/builtin.md`): `built_in = { style = .. size = .. color = .. }`
  on an icon or a button of `interface/openhoi/` in place of a sprite, painted by the engine in a style of a small
  library a mod's `interface/openhoi/builtin_styles.txt` may change. What the engine's own new screens are laid out
  with, and a mod's.
- ✅ **Game options of the engine's own** (`mechanics/gameoptions.md`, section 5): two more rotating
  autosaves - one some days before each month's end, one by time played (`mechanics/savegame.md`, section 11.1) -
  scrolling at the screen's edge, and where an event's window comes up; kept in `openhoi_settings.txt`.
- ✅ **A country's own conversions** (`mechanics/ic.md`, section 4.1): energy into crude oil and crude oil
  into fuel set by the player - how much a day, how much of the source to keep, the level to stop at - by a command,
  in the save and the hash. Changes play, for the country that sets it.
- ✅ **A mod's windows** (`mechanics/modwindows.md`): pages a mod's Lua draws with Dear ImGui, reading the
  game through `OpenHOI3` and ordering through commands - BlackICE's utility, its Trade AI and statistics pages
  among them. Display, but for the orders a page gives.
- ✅ **The brigade card for a whole unit** (`mechanics/brigadecard.md`, section 7): the ribbon over a
  unit's brigades opens it with the unit's summed figures - the DLL's unit inspector. Display only.
- ✅ **The record of finished battles** (`mechanics/combatreports.md`): a report a
  battle - both sides, their losses and men, who won - kept for the whole game and in the save, a packed block a
  year with every figure exact: 853 KiB for the 72,621 battles of a BlackICE game to 1943, where a line a battle
  came to 4.75 MiB. Read by a page; nothing in play reads it.
- ✅ **The host's rule on other files** (`multiplayer.md`, section 15): a machine whose play checksum is
  not the host's is let in where its engine, rules and the original's checksum are, and is told which files
  differ. The lobby's choice, between machines only.
- ✅ **The replay** (`replay.md`, sections 10 to 17): a game recorded beside its saves by the lobby's
  rule, each save naming its place; played back from its start through every save and load the player made, the
  playback making each load itself, so the save needed nothing added; watched from the lobby through any country,
  changed on a bar while it runs; a save written from a playback taking the game over at that hour; a host's game
  between machines recorded too; and a replay exported as one file with its save and imported. Nothing of it
  changes play - but a recorded new game is saved and loaded once as it begins.
- 🟡 **The Wiki's fog of war** (`mechanics/wiki.md`, section 10): the lobby's choice, on or off, of what the
  Wiki shows a player of other countries. Off, every page live as before; on, the reader's side live - its own, its
  allies, its faction, its puppets and its overlord - and every other country's pages as they were a year back,
  shortened by the reader's spies there down to a fortnight. (For a day it had three modes, a flat year apart from the
  spies among them; it was always meant as one rule.) A foreign page is the Wiki's own revision of that page on that day, whole and exact for it - nothing
  estimated or hidden figure by figure - and newer revisions are released as the game goes on; a page of several
  countries is seen at the day its best-known one is known to, one the reader's side fought live. **On in a new game**
  (decided), off for a save made before the rule. Chosen by the lobby's Wiki behaviour, a mod's button
  of three values - Normal (the record, the fog on), No fog of war, Disabled (no record, no Wiki) - or its older ticks
  (`wiki_behavior`, `statistics`, `wiki_intel` in `interface/openhoi/lobbyrules.gui`; BlackICE's in a patch for its
  maintainer), `--wiki-intel=on` or `off` the developer's; a map video stops a year before the game's day. Nothing of it
  changes play. Left: BlackICE taking the patch in (`blackice.md`, *Open*), trying the button in the window, and what
  section 10 leaves *Not established*.
- ✅ **Five fixes of the interface**, chosen by the user from the list below - "1, 2, 6 and 7" of seven
  put to him - each a name a mod may go without:
  - ✅ `fresh_screens`: the province view and the technology panel written again each hour of the game, a diplomacy
    row's threat, name and flag too, the list of trades made again when its routes are others, and a fleet's list
    of what it carries when that changes. Display only.
  - ✅ `menu_resumes`: closing the in-game menu starts the clock again where the menu stopped it, whichever of its
    windows was opened meanwhile.
  - ✅ `tooltips_on_screen`: a tooltip is kept off the left and the top of the screen too. Display only.
  - ✅ `popups_on_screen`: a message's popup that would cross the screen's edge is moved back by what
    it crosses, and one with more text than the screen is high shows the lines that fit and says how many it
    leaves out. Display only.
  - ✅ `shown_figures`: ~~a circumstance's attrition times a hundred as its other three figures are, on the brigade card
    and the designer's terrain summary~~ (**taken back**: attrition is a percentage as it stands, so
    the hundredfold showed it a hundred times too large - the entry under *Interface*, below); a fleet's positioning
    penalty in the reorganise window with its
    hundredfold; a production, reinforcement or upgrade share with nothing needed written as covering 100%; and a
    fleet's hourly regain of organisation at sea without the roads. Display only.
  - ✅ `unit_ordinals`: a new unit's number takes the ending of its last two digits, 111th and not 111st. Changes the
    names of units made, and so what a save holds.
  **Kept as the original's, by the same word**: a port or an airfield under a counter cannot be clicked, and the
  zoom, the wheel and the timed texts go by the frame. **And `air_orders_for_all`**, by the user's choice between the
  missions every unit can fly and those any can - "only the missions every selected unit can do": with several air
  units selected the orders window greys a mission any of them may not fly, as it has always done for several
  fleets. The original does most of this itself, which was read only later: it greys a row out of any unit's range or
  that any may not take, in every game here, and the fix is left with the row another unit's own list does not have. The click itself still brings the
  window up, as for one unit.
- ✅ **Three fixes of how data is read and used**, the first batch of three put to the user - "Yes, start
  with batch 1" - each a name a mod may go without:
  - ✅ `key_without_equals`: in a province's history and a unit file, a key with no `=` takes the word after it -
    `manpower 0.66` is manpower 0.66. Read when the files are, so by the folders' rules and not a loaded save's.
  - ✅ `unit_figure_decimals`: a unit figure of more than three decimals is cut to three, in a unit's file and a
    technology's block for a unit type - `0.3375` is 0.337. By the folders' rules too.
  - ✅ `yield_modifiers`: a province's yield of fuel is scaled by its holder's `global_fuel` and of money by its
    `global_money`. Changes the simulation where a province yields either.
  **And for every game**, a minister's second, different type for a post is reported; the first still stands.
  Each fix's arm is tested; BlackICE's files hold none of the faulty lines today, so the mod plays the same with
  them.
- ✅ **Six fixes that give a dead value its meaning**, the second batch, each put to the user first and each
  a name a mod may go without. What a value was meant to do is nowhere in the original, so each rule is ours:
  - ✅ `tech_repair_cost`: a technology's `repair_cost_multiplier` for a unit type is added with its other figures.
    Set as the technologies are read, so by the folders' rules and not a loaded save's.
  - ✅ `trait_dissent_impact`: a leader's `dissent_impact` scales what dissent costs his unit at sea, in the air and
    under bombs, as it does on land.
  - ✅ `raid_trait_hours`: a raid on a convoy, by sea or from the air, counts the hours its raider's leader banked in
    it, so `seawolf` can be earned by raiding.
  - ✅ `trait_fort_defence`: a defender behind a whole level of fort - the coastal fort where an attacker comes from
    the sea - has its leaders' `fort_defence` on its attack and defence, shown as the fort's modifier.
  - ✅ `radar_efficiency`: a radar station's reach is longer by its country's `radar_efficiency` - "radar reach sounds
    good".
  - ✅ `trait_surprise_chance`: the side that picks its tactic second rolls its highest ranked leader's
    `surprise_chance` and under it takes the tactic that counters the other's outright, where it may pick that
    tactic at all - the user's rule, "a small % chance that the leader picks the counter-tactic". One roll more,
    and only for a side with a chance.
  **Kept dead, by the same word**: `call_ally` in a `war` effect - "a leftover from EU3" - and the casus belli the
  two effects make, which neither the base game nor BlackICE uses. Each fix's arm is tested but the raid's, the
  fort's and the dissent's, which were only run; a game of 45 days on BlackICE went through.
- ✅ **A country's own names for the units the game names by counting** (`mechanics/builders.md`, section 13), on the
  user's word: a pattern for each kind of unit and country, and names for single numbers, in the mod's
  `localisation/openhoi/`. Switched on by the texts being there, so neither a fix nor a choice; the save holds plain names.
- ✅ **How many units a command holds** (`mechanics/attaching.md`, section 8), the first of BiceLib's
  rules taken in - "Start with the command limits". A mod's choice written as data, and no fix: a base for a
  corps, an army and an army group in `defines.lua` (`OPENHOI_CORPS_UNIT_LIMIT` and its like, five with none),
  three kinds of modifier that raise or lower it for a country - `corps_unit_limit`, `army_unit_limit`,
  `army_group_unit_limit`, from a technology's levels or any source of a modifier - and a define that lets a
  division of one brigade take no place (now the choice `lone_brigade_takes_no_place`, and no define). BlackICE's steps are at set levels of a technology, which a figure a level
  cannot say, so they are twelve triggered modifiers, **in `common/triggered_modifiers.txt` with the mod's others
  and in no file of the engine's own** - a second file read after it was built first and taken out the same day,
  "please dont make it a new modifier file". The original reads them too: it logs the kind as unknown and drops
  it, so there each is a row of the Strategic Effects window with a name and no effect, BiceLib's Lua setting the
  same figures. Nothing is kept for it: the limit is worked out from
  the defines and the country's modifier each time it is asked. Changes play, for the player; **the AI's ladder of
  commands is left counting five**, as BiceLib leaves it (*Not decided*, in the entry below).
- ✅ **Six fixes and two defines after BiceLib's** - "Ok do 1 to 8", the rest of what the mod has
  switched on that changes play. The fixes, each a name a mod may go without:
  - ✅ `historical_model_choice`: a model that asks for a level above the one held loses to every model that does
    not (`mechanics/units.md`, section 5). Display only.
  - ✅ `queued_historical_model`: a queued brigade's `historical_model` gives nought for a technology it does not
    name, so no level lands on the technology before it (`mechanics/buildqueue.md`, section 5).
  - ✅ `place_unresearched_building`: a finished building may be placed without its technology, the placing's other
    tests standing and an order still asking for it (`mechanics/buildinglines.md`, section 6).
  - ✅ `oob_leader_ranks` and `history_leader_ranks`: a land leader a file of units puts on a land unit of his own
    country takes that unit's rank and is put in service; one who comes into service on his history's day takes
    the rank its line names (`mechanics/leaders.md`, section 5).
  - ✅ `saved_event_candidates`: the save keeps each country's candidate events and a load puts them back, where
    BiceLib makes them again after a load - so a loaded game plays on as the saved one would have
    (`mechanics/events.md`, section 1; `mechanics/savegame.md`, section 21).
  The defines, a mod's choice and no fix, the original's rule where one is not given - **each a choice under `with`
  now, and no define** (*the file*, above): `OPENHOI_WAR_EXHAUSTION_TO_NEUTRALITY = 0`, now
  `no_exhaustion_to_neutrality` - no hand-over to neutrality at peace, the figure back to nought all
  the same (`mechanics/warexhaustion.md`, section 2) - and `OPENHOI_AI_LENDS_UNITS = 0`, now `ai_lends_no_units` - the
  AI lends no unit, and still gives a loaned one back (`mechanics/agents.md`, section 10.5). Each arm is tested, the AI's lending through
  its expeditions pass with a unit on a friend's land and one on loan; `OpenHOI3.SaveCheck enhancedstart` looks at a
  new game under them, and forty days of BlackICE went through. Not reviewed in play. **A third**:
  `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP = 1`, now the choice `sub_surprise_per_ship` - each attacking submarine rolls the surprise
  for itself in a battle's first round, and only those that win have the bonus (`mechanics/navalcombat.md`, section
  3; *Sea* below). Each arm is tested, and a battle entered before its first round; seen in play on BlackICE, its
  balance not tuned.
- ✅ **The display lines after BiceLib's** - "Go ahead and build it", each put to the user first. What
  BiceLib writes in hard-coded English is written here **in the mod's words**: a line is on where the
  localisation has its key (`localisation/openhoi/`), so these are no fixes and need no switch -
  - ✅ a leader's skill with his max skill, in the leader window (`mechanics/leaders.md`, section 12);
  - ✅ `kill_leader`'s unit, place and bracket, for a text that asks (`mechanics/scripttext.md`);
  - ✅ what a `load_oob` file would do, counted off the engine's own reading of it (`mechanics/scripttext.md`);
  - ✅ the manpower tooltip's need by branch, rotation, attrition and trickleback (`mechanics/topbar.md`, section
    14);
  - ✅ a land unit's summed figures and its damage in a battle's tooltip, as tables the tooltip box draws
    (`mechanics/combatview.md`, section 12; `mechanics/builtin.md`, section 8);
  - ✅ the division designer's paradrop line and a combined arms group's bonus (`mechanics/builders.md`, section
    11).
  Two are behaviour and have names of their own: `ctrl_unassign_selected`, Ctrl on "remove all leaders"
  taking the selected units' leaders alone - a choice, which a mod names to have - and
  `tooltip_scroll`, a fix a mod may go without, a tooltip taller than the screen moved through
  with Alt and the wheel or the arrow keys (`mechanics/tooltips.md`, section 8). **Two records are kept for
  them, display only, in an enhanced save and not in the hash** - by the user's word on both: a country's
  manpower record, thirty days of it, and the damage of the units in the land battles being fought
  (`mechanics/savegame.md`, section 21). Other than BiceLib's: any tooltip scrolls and says what is left below;
  a battle's damage is what was really taken off a unit, strength as organisation; the rotation's and the
  attrition's cost is kept a thousand times finer than a thousandth of manpower, which a brigade's day of it
  does not come to. Each has its tests; `OpenHOI3.SaveCheck scripttext` and `enhancedstart` look at BlackICE
  under them, and forty-five days of it went through. Not reviewed in play.

- ✅ **`unbuildable_ships_transfer`**, by the user's word: a ship whose type is not buildable may be moved between fleets, by the
  AI and by a player, and the AI makes no new fleet for a ship of a fleet on loan (*AI*, below; `mechanics/agents.md`,
  section 11). Land and air types that are not buildable stay where they are: headquarters, partisans, and brigades a
  mod's events give. On in every enhanced game, a saved one too. Tested both ways.

- ✅ **`air_regroup_agrees`**: the AI joins a small air group to another only where no wing of the two
  together breaks the mix its own split goes by (*AI*, below; `mechanics/agents.md`, section 5.3). Found profiling a
  BlackICE save of July 1939 the user sent for its speed, where the engine's profiler had the transfers of wings at
  the top of the orders: 180 a day, eleven countries' light bombers and flying boats going round. A fix and no rule of
  the mod's: on in every enhanced game, a saved one too - a save names the fixes it goes without, and no save
  written before a fix names it. Tested both ways; on that save 5 transfers a day.

- ✅ **Fixes from the worklist**, the points the user chose from this file's list (`worklist-enhanced.md` as it then was), each a
  name a mod may go without and each arm tested:
  - ✅ `debt_repaid`: each payment on a debt comes off it, the last being what is left, and the day's figure is at
    least a thousandth, so a debt is gone after `YEARS_TO_REPAY_DEBT` years of peace with money in hand
    (`mechanics/aid.md`, section 1).
  - ✅ `debt_revoke_cost`: revoking a country's leave to run a debt charges the creditor who revokes, and `DEBTREVOKE`
    names the creditor to the debtor it is told to (`mechanics/aid.md`, section 1).
  - ✅ `lend_lease_partial`: a lend-lease receiver whose share of the day is more than the giver's stockpile pays for
    is given what it does pay for, and the giver charged that much (`mechanics/aid.md`, section 3).
  - ✅ `tactic_aggressiveness`: each side of a land battle picks its tactic with its own leader's aggressiveness, and
    with none where it has no leader (`mechanics/landcombat.md`, section 11).
  - ✅ `friendly_fire_target`: a ship that takes one of its own side for the enemy shoots at the ship its roll points
    to, so friendly fire is spread over the side (`mechanics/navalcombat.md`, section 4).
  - ✅ `combined_arms_condition`: the condition `has_combined_arms` asks what was written after it, so `= no` holds
    where no unit of the side has combined arms. Neither the base game nor BlackICE writes `= no` today
    (`mechanics/leaders.md`, oddity 17).
  - ✅ `redeploy_delay_once`: a strategic redeployment holds its unit's attack delay at the one with no roll in it on
    the way, drawing nothing, so that one cut short still leaves a delay, and draws it once, as the unit arrives - the
    same whole delay on arrival for one draw, where the original draws every hour of the way
    (`mechanics/landorders.md`, section 8). Fewer draws, so every later roll of the game falls otherwise.
  - ✅ `shown_figures`: added to it - the ledger tooltip's tribute sent to a master is written red and below nought, as
    the loss it is (`mechanics/topbar.md`, section 14). Display only.
  - ✅ `shown_figures`: added to it - a leader at the last skill of the table shows no share towards the next, in his
    tooltip and on the browser's dragged row, where the original reads the word after the table
    (`mechanics/unitpanel.md`, section 10.5). Display only.
  - ✅ `shown_figures`: added to it - the division designer's terrain summary counts the ground's own attrition in
    its line, as its attack and defence are; **and taken out of it** - the hundredfold on attrition it had,
    attrition being a percentage as it stands (`mechanics/builders.md`, section 11). Display only.
  - ✅ `shown_figures`: added to it, by the user's word ("Please add the fix now") - the Statistics' pies
    of all units write the air units' supplies, fuel and need under Air and the fleets' under Naval, each in its own
    colour, where the original has the two under each other's names in three of the page's four pies
    (`mechanics/statistics.md`, section 4). Display only; both arms tested.
  - ✅ `shown_figures`: added to it, on the user's report - a consumer goods need below nought, the
    `dissent` modifier taking it under the demand, counts as nought in the share's spare IC, where the original takes
    it off as it stands and shows the share's whole need as wasted on top of what it was given: the top bar's wasted
    figure, its tooltip, the wasted IC alert and the intelligence screen's estimate. The slider still shows the need
    below nought, "that way you can judge your policies better" (`mechanics/alerts.md`, section 5). Display only;
    both arms tested.
  - ✅ `fresh_screens`: added to it - the air map's green and red are made again each midnight and when one of the
    player's intercept or air superiority units changes its base, and a count of battles stops at 127, where 128 hid
    the icon (`mechanics/airmap.md`, oddities 1 and 2). Display only.
  - ✅ `fresh_screens`: added to it - the diplomacy screen's decision list is made again each hour of the game, and
    two seconds after the last decision taken or another order, in a paused game too, where the decisions offered are others or one may now be taken
    that might not; the original's rows only ever grey until the screen is opened again (`mechanics/events.md`, section 12). Display only.
  - ✅ `interdiction_target`: interdiction flies at the province of its list where the most of the enemy is on the
    move, and with no enemy in any of them at one of them by a draw of the game's generator - the user's rule, "fly
    to a random province" (`mechanics/bombing.md`, section 2).
  - ✅ `air_raid_waits`: a unit raiding convoys from the air waits at its base until its hours to the next try are no
    more than the flight out takes, so every sortie arrives to a try (`mechanics/navalmissions.md`, section 8.1).
  - ✅ `minister_intel`: the two modifiers the original reads nowhere add to how well a country knows another -
    `offmap_political_intel` towards every country, `peace_offmap_intel` towards one it is not at war with - each
    worth that much of a spy's share, for the AI's intelligence and the intelligence screen alike. The rule is ours
    (`mechanics/intelligence.md`, section 1).
  - ✅ `weighted_songs`: the next song is drawn among those that may play, each as likely as its chance, so a factor of
    3 is three times as likely and not always first (`mechanics/music.md`, section 2.2). Nothing of the game hangs
    on it.
  - ✅ `occupation_policy_checked`: the command that sets an occupation policy asks the policy's `allow` as the button
    does, and at a change of a country's wars the policy it holds towards a country it is not at war with goes back
    to none (`mechanics/occupation.md`, *What looks wrong*). Left as it was: a policy applying to land held from an
    owner with no war between the two.
  - ✅ `amphibious_defence`: a ship type's `extra_amphibious_defence` counts, the fleet's table being its ships' own
    added up, and a landing with no invasion defence has the define's penalty exactly (`mechanics/transport.md`,
    section 9). Their Finest Hour's `assault_ship` and BlackICE's `landing_craft` begin to help the brigades they
    name.
  - ✅ `southern_seasons`: a province's latitude is its distance from the map's middle either way, so the south takes
    the season table's own southern column, the cold of its high latitudes and days that lengthen and shorten
    (`mechanics/weather.md`, section 1). Large for the southern theatres; BlackICE starts with it under `without`.
  - ✅ `smooth_seasons`, and a mod's own climates in `map/openhoi_climates.txt` (the user's word): the seasons turn
    along a curve, coldest on 15 January and warmest on 15 July, instead of the original's five steps; a climate the
    file names has its own summer and winter, by day and by night, so the swing a season and a night give is the place's own and not the fixed 9 to 15
    degrees the original's terms allow - which in Russia or Canada is under half the real one
    (`mechanics/weather.md`, section 1a). BlackICE takes both, its climates grouped from real January and July means.
  - ✅ `air_defence_counts`: a wing meets as many of an hour's shots as its `air_defence`, by what the hour makes of
    it, is whole, each avoided at `OPENHOI_AIR_CHANCE_TO_AVOID_HIT` - the land's `BASE_CHANCE_TO_AVOID_HIT` where a
    mod gives none - and no draw is added (`mechanics/aircombat.md`, section 8). Changes every air battle; BlackICE
    starts with it under `without`.
  - ✅ `map_text_by_time`: a message's text on the map lives by the second, as long on every machine as the original's
    at sixty frames a second - 3.3 seconds at the slowest speed, 0.67 at the fastest (`mechanics/messages.md`,
    section 6). Display only.
  - ✅ `theatre_alignment_distance`: A country in no faction measures how far a neighbour's alignment is from its own
    by the x and the y difference (`CFrontWorthy.AlignmentDistance`, `theatres.md`, section 4.4); the check of the
    start save's 108 theatres is a faithful game's and untouched.
  - ✅ `ai_air_local_sunset`: The hours left to the AI's sunset are counted from the base province's own hour
    (`CDaylight.HoursToAiSunset`, `moving.md`, section 17.4), so its daylight missions fly by day in the Far East
    and the Americas too.
  - ✅ `ai_terrain_neighbour`: A unit's terrain figure beside a country it may fight adds its attack and movement on
    that neighbour's ground, the best of several (`CUnitRatings.Terrain`, `moving.md`, section 11.3).
  - ✅ `garrison_rating`: The garrison rating is the brigades' score alone, without the factor of two less the mean
    strength share (`CUnitRatings.Garrison` and `GarrisonExact`, `moving.md`, section 11.3); the pick of which
    division goes to garrison keeps its own term of 1.5 less the strength share, and the sealift's choice reads the
    same rating.
  - ✅ `plane_passenger_march`: A land unit aboard an air unit that is given a way - a move or an order that routes it
    - gets off first where it may get off, and is given none while its air unit is in the air
    (`CAirTransport.LeaveForMarch`, `CMovementRules.MayMoveTo`; `moving.md`, section 9.1). The AI's paradrop planner
    then finds the army at its staging base not aboard and boards it there by its third step.
  - ✅ `ai_odds_fresh_defence`: The odds count the toughness of a unit no battle is working out by the defence product
    the battle weighed would give it - every term a battle's hour gives, multiplied as there, over the target and
    with the crowd as the AI counts it (`CCombatModifiers.DefenceProduct`, `CAiCombatModel.Setting`; `moving.md`,
    section 11.4). A unit in a battle keeps the battle's. The battle's own pass was made to work out a unit's terms
    without touching it for this, a faithful game playing the same hash for hash before and after.

- ✅ **`ai_odds_as_battle`**, by the user's word: the AI's odds of an attack count hits by the battle's two chances to avoid
  one, and by its terms multiplied, each a hundredth at the least, where the original adds them up (`CAttackOdds`, `mechanics/moving.md`, section 11.4). The first piece of a
  "Phony War" for BlackICE, whose AI stormed the Maginot Line and the Westwall on odds of 50 to 1 that the formula made of
  figures past a hundred. A name a mod may go without; both arms tested.

- ✅ **Quiet fronts**, by the user's word: the second piece of it. A mod names provinces the AI does not attack into while a
  condition holds, in a file of its own, `common/openhoi_quiet_fronts.txt` (`mechanics/moving.md`, section 11.7;
  `CQuietFronts`). A file and not a choice, since where and until when is the mod's. BlackICE's: the Allies keep out of
  the Westwall until Germany goes for the Low Countries, Germany out of the Maginot Line until Verdun or Paris falls,
  neither past 1 September 1940. And the third piece, `max_divisions`: both sides line up so many divisions a province there and
  no more, and keep the rest behind the line as a reserve.

- ✅ **Two on_actions for a province cut off**, by the user's word: with `ai_odds_as_battle` the AI no longer storms a fort
  at hopeless odds, and could surround one and never attack it. `openhoi_on_province_encircled` mirrors
  `on_encirclement` under a clearer name, `openhoi_on_province_sieged` asks for the land around alone, ports and
  capitals with it; both fire on the first day and weekly, with the days as conditions (`mechanics/events.md`, section
  8.2; `CCutOffProvinces`). What a siege does is the mod's to script.

- ✅ **The effect `load_oob_openhoi`**, by the user's word: `load_oob` that can put the units in another province than the
  file names. BlackICE's events formed some forty Soviet divisions inside a surrounded Moscow in the winter of 1942, which
  kept it from ever falling. Everything is said in the effect itself, and nothing in a file beside it; units meant for a
  province the enemy holds stay possible (`mechanics/units.md`, *load_oob_openhoi*; `COobPlaces`). It is a block, which the
  original cannot step over: the user gave up BlackICE's place on the original for it.

- ✅ **Prepared fronts**, by the user's word: BlackICE's Germany stood with almost nothing on the Danish and the Low
  Countries' borders when the decisions for them came, and France with its army on the Italian one. A mod says in
  `common/openhoi_prepared_fronts.txt` how many divisions a border has at least or at most, and for how long
  (`mechanics/moving.md`, section 11.8; `CPreparedFronts`).

- ✅ **Released armies**, by the user's word: a country released starts with a division of three infantry brigades in every
  province with industry, which fits none of BlackICE's divisions. A mod says in `common/openhoi_released_armies.txt`
  which divisions, how many, how strong, with what officers and technology (`mechanics/rebels.md`, section 12.1; `CReleasedArmies`).

- ✅ **`allied_access_attacks`**, by the user's word: a land unit attacks out of the land of a friend that is not in the
  war whether or not it has military access there, where the original refuses the step for the access alone
  (`mechanics/movement.md`, section 3; `CMovementRules.MayLandUnitStep`). BlackICE works round it for the original by
  ending the access between members of a faction (the decision `end_intra_faction_military_access`), and may keep that.
  A name a mod may go without; both arms tested.

- ✅ **`allied_objective_withdraw`**, by the user's word: taking back an allied objective strikes the asked
  country's record once no one is left in it, as the asker's own side does, where the original strikes it while
  others are still in it and keeps it, empty, once none are (`mechanics/provinceview.md`, section 6;
  `CAlliedObjectives.Set`). A name a mod may go without; both arms tested.

- ✅ **`tags_spelled_like_words`**, by the user's word: a country's tag spelled like one of the original's own
  words - `PHI` and `PAN`, which it reads as `phi` and `pan` - is the country where a script names a scope, so
  `PHI = { ... }` runs as an effect and holds as a trigger (`mechanics/script.md`, section 7; `CTriggerReader`). BlackICE
  writes it in four files - its Philippines invasion and the USA's events, OOBs and a liberation decision - each a block
  that does nothing in the original. Asked of the folders as the script is read, so a save's rules do not move it. A
  name a mod may go without; both arms tested.

- ✅ **`building_contributions`**, by the user's word, on a crude oil figure of 2.5 whose tooltip's lines came
  to -36.8% from a base of 2: the province view's resource and revolt risk tooltips list the province's buildings beside
  its other contributors - "Oil Well (2): +60.0%" - and the resource figure's ends with what its four modifiers come to,
  under the mod's `OPENHOI_MODIFIERS_TOTAL` (`mechanics/provinceview.md`, section 7; `CBuildingContributions`). Display
  only. A name a mod may go without; both arms tested.

- ✅ **`air_reserve_rebase`**, by the user's word: "air reserve mission should take away org like rebase
  when the wing needs to move to another base". An air reserve that makes another airfield its unit's base halves
  every wing's organisation the first hour the unit is there, as a change of base does; one at the unit's own base
  costs nothing (`mechanics/fleetsandair.md`, section 5.1; `CAirReserve`). What is owed rides on the order and is kept
  by an enhanced save (`openhoi_reserve_rebase`). A name a mod may go without; both arms tested.
- ✅ **`multi_role_intercepts`**, by the user's word, deciding what BlackICE's twin-engined fighter counts
  as: "multi role + lets fix that mission bug". The AI's sorting of its air groups by what they hold has no place for
  a group of multi-role wings and nothing else, which flies nothing; under the fix it is sent to intercept, as a group
  of interceptors is (*AI*, below; `mechanics/moving.md`, section 17.4). A name a mod may go without; both arms
  tested, beside a control. Not seen in play.
- ✅ **`sealift_line_need`**, by the user's word, on seeing East Prussia short in the AI debugger and the
  same in the original with BlackICE: "build option 1" - the line ships what it cannot walk. Where the line's best
  position for a division, or the division a short position would pull, lies in an area of the theatre it cannot
  reach by land but may be shipped to, the division is given the area's sealift target and the sealift
  carries it; the line counts it on its way and leaves it to the sealift until it is ashore; and each area's sealift
  need is at least what its positions want, so the sealift does not release what the line sent. Only where the country
  can carry a unit by sea (*AI*, below; `mechanics/moving.md`, sections 7.3 and 15; `CLineFill`, `CSealift`). One way, from the theatre's largest
  area into its others, only to a position short of its want, and with the target the sealift itself gives for the area, so
  that one embark and debark carries them all; the sealift passes over the divisions the line counted on their way when it
  releases surplus (all mended the same day on the user's saves). And only as many as the area can be fed: to an area cut off by
  land from its holder's capital, while a division's day of supplies and of fuel fits in what the area's harbours land in a
  day less what its units already ask (the user's word). A name a mod may go without; the need's raising tested, both
  arms run headless, and the user's save run on.
- ~~**`delegated_own_units`**~~ - **withdrawn: not a fault of the original.** Made on a
  friend's BlackICE save, where a headquarters handed to the AI round a revolt sent divisions of two theatres the player
  held to its garrison targets, after a reading that had the original's garrison fill take every division the player
  commands as a candidate. Asked by the user to check it in the original: the listing read again and the running
  original agree that those divisions are only counted, never sent (`reversing/findings/FINDINGS-liveread.md`, section
  156) - so it was this engine's mistake, mended in the faithful engine the same day (`mechanics/moving.md`, 7.4), and
  the fix had nothing left to do. Its name is gone; a save that names it under `without` finds no fix of that name.
- ✅ **`stranded_at_sea`**, by the user's word ("a check in the daily tick which removes them"), on the
  user's BlackICE observer game: a land unit standing at sea aboard no fleet and no plane, with no way to go and in no
  battle, is taken out of the game in the day's pass, after the fleets' (`CStranded`; `mechanics/transport.md`,
  section 5). The original leaves it standing on the water for good, out of supply: BlackICE's Dutch East Indies landing
  (event 48817, `dutch-invasion_one.txt` and `_two.txt`) fires on a war with Britain and puts thirteen Japanese divisions
  at sea in front of Dutch coasts, which a Netherlands still at peace keeps shut, so they halt where they were put - the
  event's trigger is the mod's to mend, and left so on the user's word. A unit landing from the sea with no fleet, as
  that file and Seelöwe's write them, keeps its way ashore and is not stranded until the way is shut. Told in the
  playthrough's record as its own reason, "lost stranded at sea". A name a mod may go without; on the user's save of 1
  January 1941, thirty hours on, the German and Japanese units standing at sea with no fleet were gone after the first
  day's pass and the fleets and their passengers left.
- ✅ **`balance_any_distance`**, by the user's word ("build the cap fix", and "the balance_any_distance fix
  should stay"), on the same Ireland game: France's Indochina, a division short against the rising, asked the other
  theatres every day and was given nothing, the original's distance to its fronts stopping at 1000 and the farthest
  candidate scoring nought (*AI*, below; `mechanics/agents.md`, section 10.2). Under the fix the distance has no cap and
  the farthest scores a half, and a division that cannot walk to the taker's headquarters is given only where it weighs
  no more than all the country's transports carry - the first trial gave a Corsican fortress division, which BlackICE's
  garrison detachment (transport weight 9020 against a ship's 120) makes impossible to ship. From the user's game played
  back to 1 October 1936, 120 days: the Mediterranean theatre gives Indochina the 24ème Division d'Infanterie on the
  first day, where without the fix it gives nothing. Without `sealift_liftable` it never reaches Indochina: the
  Mediterranean theatre lists that fortress division for the sea to Corsica every day, and a theatre shipping troops of
  its own lends its transports only to one landing against an enemy (`mechanics/agents.md`, section 10.4), so Indochina
  takes no fleet in the 120 days. With it, the 24ème lands at Hanoi on 1 November (below). A name a mod may go without;
  both arms tested.
- ✅ **`sealift_liftable`**, by the user's word ("build the sealift fix"), on the same game: the AI's sealift
  ships a unit standing on land only where all the country's transports together can lift it (`CSealift.IsLiftable`;
  `mechanics/moving.md`, section 15, step 3). The original lists any unit with a target for the sea, so BlackICE's
  garrison divisions, its garrison detachment weighing 9020 against a transport ship's 120, are listed for good and never
  shipped; and a theatre with troops of its own listed lends its transports only to one landing against an enemy - so
  France's Mediterranean theatre, listing its Corsican fortress division every day, kept seven of France's ten
  transports from every other theatre. From the user's game played back to 1 October 1936, 120 days, with
  `balance_any_distance`: Indochina takes the Flotte générale de Transport the first day, it carries the 24ème Division
  d'Infanterie from Marseille on 10 October to Hanoi on 1 November, and goes on to lift Indochina's own garrisons to
  its islands; without it no transport is taken. With all three of the fixes run over those 120 days the rebels lose Xuan Loi by about 18
  October. A name a mod may go without; both arms tested.
- ✅ **`no_rebel_independence`**, by the user's word: the "Rebel to real country" feature "really makes no
  sense in this WW2 context". A rebel faction's month never grants independence (`CRebelFactionMonth`;
  `mechanics/rebels.md`, section 12): the original, once the land the faction wants has been held its `defect_delay`
  - twelve months for BlackICE's nationalist rebels - frees the country fifteen times in a hundred each month, hands it
  the faction's armies and declares a revolutionary war on each owner, as BlackICE's Indochina was freed from France on
  1 July 1937 in the user's game. Under the fix a rising stands until it is beaten and draws nothing in its month. A
  mod's `release_vassal = REB` still frees a faction's country - the mod's script asking - and land a rebel army takes
  still goes to an independence country that already exists (`rebels.md`, section 10). From the user's game played
  back to 1 June 1937, with `rebels_answered_daily` off as in that game: without the fix the month rolls for the
  Indochinese Nationalists each month (69 and 62 the first two); with it, no roll. Six months of each freed nobody - the
  control's rolls all missed. A name a mod may go without; both arms tested.
- ✅ **`rebels_answered_daily`**, by the user's word ("Do 1"), on the user's BlackICE game as Ireland, where a
  rising in French Indochina stood long enough to free Indochina, and the same in the original: "Of 3 rebels it only
  takes out one". The original answers a rising only at the moment it takes a province (`mechanics/moving.md`, section
  7.7), so France's two mobile divisions there, sent to one rising after another, retook four provinces and then stood
  idle for seven months a few provinces from Xuan Loi and Thai Binh, which the rebels held from May and June 1936 until
  Indochina was freed on 1 July 1937. Under the fix, once a day every province a country the AI runs owns and the
  rebels hold is answered again, an empty one wanting a brigade and a unit already bound for enemy land left on its way
  (`CProvinceLost.AnswerRebelHeld`). A province of one level of infrastructure is still never answered - no land unit
  may enter it - so the rebels keep Cao Bang. From the user's game played back to 1 October 1936, 120 days: Thai Binh
  retaken about 7 October and Xuan Loi about 7 November, Brigade d'Annam-Laos sent to the one and Saigon's two
  garrisons to the other, Forces d'Hanoi then walking down to Saigon in their place; without the fix both stay the
  rebels' and nothing moves. A name a mod may go without; both arms tested.
- ✅ **`sea_terrain_combat`**, by the user's word, after the original was read for it ("If we
  also dont make use of the attack/defence modifier, please add an enhanced patch for that"). The original asks the
  terrain in a land battle alone (`reversing/findings/FINDINGS-combatmods.md`, section 11), so a sea terrain's `attack`
  and `defence` do nothing in a fight - BlackICE writes them in each of its 107 ship files and in its naval
  technologies. Under the fix each ship of a battle at sea has the sea's own figures and its own for that sea, its
  technologies in them: the `attack`s on its attack and the `defence`s on its defence, **whichever side it is on** -
  the user's word, where the land takes one or the other by the side - before the weather
  (`CNavalModifiers.SeaTerrain`; `mechanics/navalcombat.md`, section 3). The `defence` half is on a ship's defence,
  which only the next fix reads. Their Finest Hour writes no such figure, so its battles are the same either way.
  **It moves BlackICE's balance at sea**; a name a mod may go without, and BlackICE does not yet. Both arms tested.
- ✅ **`sea_defence_counts`**, the user's choice of four ways to make that `defence` protect a ship ("4
  would be the best since it also activates the sea_defence stat"). A ship meets as many of an hour's shots as its
  `sea_defence`, by what the hour makes of its defence, is whole - the rest a chance of one more - each avoided at
  `OPENHOI_SEA_CHANCE_TO_AVOID_HIT`, the land's `BASE_CHANCE_TO_AVOID_HIT` where a mod gives none, as a unit's
  defence does on land and a wing's under `air_defence_counts` (`CNavalFire.Meets`, `CDefendedShots`;
  `mechanics/navalcombat.md`, section 5). It draws nothing more. With it everything the original puts on a ship's
  defence and never reads counts too: the poor screens, experience, mission efficiency, dissent, the lack of
  supplies, the leader and the difficulty. A raid's battle with a convoy is fought by the same shots. **It moves the
  balance of every battle at sea**, in any enhanced game: the small ships, whose `sea_defence` is the highest, are
  hit far less. Tried on BlackICE's working copy with the savegame tool's `seabattle`, Germany's 15 ships against 49
  British destroyers in the White Sea, the mean of five seeds (`savecheck.md` has the table): with neither fix Germany
  loses 83% of its strength and 9.4 ships and the United Kingdom 44% and 14.2; with both, 31% and 0.2 against 17% and
  1.2 - a destroyer's `sea_defence` of 110 meets nearly every shot, which is then missed 88 times in a hundred. A name
  a mod may go without, and BlackICE does not yet. Both arms tested.
- ✅ **`hostile_threat`**, on the user's word ("I want to have the fix") after a friend's BlackICE game of
  June 1941 showed Britain's Home Command with fifty divisions on the Irish border, the AI debugger's want 10 at each
  of five positions. A theatre with no other front takes, as its second chance, every front whose threat is above 100,
  and a province's forts count where a neighbour threatens; the original reads the **neighbour's** strategy for both -
  its fear of the country - so a small neighbour that fears a great power hands it a whole front, with no test that
  anything there is hostile. Under the fix the threat is the country's **own** of the neighbour, its antagonism added
  where the original adds it, and nought unless the neighbour **antagonises the country back** and is **no friend** of
  it (`CHostileThreat`; `mechanics/agents.md`, sections 7.6 and 8.2). The hostility is asked because our own threat
  alone, tried first in the same game, only turned the case round: Canada lined the whole United States border at war,
  Burma Yunnan's and Siam's, Norway Sweden's. Measured in a BlackICE game to 1 January 1940 with the fix and with
  `without=hostile_threat`: **18 theatres** took a front by the second chance where **44** did, every one between
  countries that antagonise each other - South America, the Balkans, Central America, Japan against the Soviet Union -
  and none of Britain's, France's, the United States', the Netherlands', Sweden's or Canada's; the Lua without an
  error in either, nothing below nought. Germany's area comes by its fronts either way; the fix reaches it only through
  the forts of provinces beside a neighbour that fears it (Lithuania beside East Prussia, Switzerland, Czechoslovakia
  before a war is prepared on it). **Not mended by it**, but by the next: divisions already standing behind water - the friend's save,
  loaded, keeps 35 in Northern Ireland, whose garrisons want 5, while Great Britain's lack 43, since a region group
  takes garrisons only from its own ground (the AI faults below). A name a mod may go without; BlackICE does not.
  Both arms tested.
- ✅ **`garrisons_by_sea`**, on the user's word ("start on the stranded garrisons"), for what
  `hostile_threat` left behind. A block of land short of garrisons takes them only from its own ground, and the drop
  never lets a garrison-brigade division go, so what a vanished front leaves on an island stays for good. Under the fix
  a block still short once its own ground is spent takes, by the original's own best pick, a spare division of another
  block - with none left, an over-full block's surplus garrison, a garrison brigade's too, by the drop's score - that
  the sealift may ship, marks it and gives it the block's sealift target; those on their way count
  for the block they are bound for until they are ashore - aboard and waiting for a transport too, when the commitment
  leaves them out - and a marked garrison bound by sea the sealift neither releases as surplus nor lets go at sea, as
  at war it lets go every unit standing in no area (`CGarrisonsBySea`; `mechanics/moving.md`, section 7.2). Measured on the friend's save with
  the savegame tool's `load` and `without=garrisons_by_sea`, six weeks: without, Northern Ireland's block keeps 35
  against 5 throughout; with it, 41 divisions shipped, Northern Ireland 5 against its 5 and Great Britain's block 108
  against 108 from 22 July, no division lost, Britain's theatres holding 413 committed where 377 are without. The first
  build counted neither those aboard nor those waiting, and gave 96 divisions a target for a shortfall of 43 - each
  left out of the count once it waited for a transport. **It takes five weeks there**: the sealift loads only what its
  transports carry, and its port for Great Britain, near the objectives, is Sunderland - round Scotland from Belfast.
  A BlackICE game from 1936 to July 1937, headless, with the fix and without: the Lua without an error and nothing below
  nought in either, Britain's army 138 divisions on 1 July in both. A name a mod may go without; BlackICE does not.
  Both arms tested. **Corrected**, a tester's BlackICE game having shown a division with nine crossings of
  the Pacific in sixteen months. As first built the fix and the original's sealift undid each other: the split counts
  a block's garrison targets, the sealift each area's need in divisions, and the sealift looks at its areas the hour a
  unit lands - so a garrison shipped to a block wanting two, its area needing one, was given a target back to the
  largest area the hour it came ashore, and the split shipped the next. And the agent's set of those it had shipped
  lost a division for good whenever it was out of the agent's land units at one count - the invasion planner takes
  marine divisions for a day or three and lets them go - after which the sealift's daily pass released it as surplus
  and the split gave the target back three hours later; a load emptied it. **Now nothing is remembered**: a shipped
  garrison is a marked garrison bound by sea for another block, the mark kept for it where the original clears it -
  going aboard, coming ashore, standing where the country holds no land - and never dropped while it is aboard; the
  sealift fills no area with a marked garrison; a division at sea counts for its target's block and is given no
  other target; and the first split after a load marks those on their way again. Measured with the savegame tool's
  `load` and `voyages=` on three BlackICE saves (`savecheck.md`): the United States' 500 days from 1 April 1936 -
  without the fix 2 divisions come ashore once each, as first built 15 come ashore 41 times, the 1st Marine Division
  8 times, as corrected 11 once each; the user's game of 11 November 1941, a hundred days - 39 marked by sea and 54
  targets released as surplus as first built, 20 and 42 as corrected, 47 released without the fix; and the friend's
  save, six weeks - Northern Ireland 5 against its 5 and Great Britain's block whole on 12 July, where the first
  build's is whole on the 22nd. The hashes: a faithful game's ten days and an enhanced game's without the fix, every
  midnight main's; with the fix the same two runs over, side by side and in turn, and a recording and its replay.
  **Found beside it and mended for every game, the same day**: each crossing of BlackICE's North Pacific cost a
  division most of its men - the mod's `north_pacific` terrain has attrition 500, and troops aboard here took the
  sea's figure, which the original spares them (`mechanics/upkeep.md`, section 3a); with that mended the 1936 game
  gives 2 ashore once each without the fix, 14 ashore 53 times on main's build and 11 once each as corrected, landing
  whole. **And narrowed on the user's word the same day** ("B, build it", of three ways put to him): a block's
  surplus went to the theatre's largest block whatever it was put there for - the split gives that block every
  garrison beyond the targets, which with no front is every division beyond the hold provinces - so in his game of
  November 1941 Hawaii's spare divisions sailed for Alaska, the Pacific theatre's largest block, twelve days after
  Pearl Harbor. Now that shortfall is brought by sea only at home, where the theatre holds the province the country
  is governed from and the block is that province's; any other block takes by sea up to its own targets and the rest
  stay where they stand (`CGarrisonsBySea.BringsTheRestBySea`). Measured on the same three saves with the attrition
  mended: the friend's save as before, Northern Ireland 5 against 5 and Great Britain's block whole on 12 July; the
  1936 game as before, 11 ashore once each; his game of November 1941 - the 25th Infantry Division at Honolulu and
  the 166th, which the save holds bound for Alaska from the earlier build, let go in the hour of the load, Hawaii
  3 against its 3 to the end, and the 14 divisions that still land in Alaska the marine divisions the original's
  own sealift brings from Britain, the same 14 without the fix. The hashes as before, and a faithful game's and an
  enhanced game's without the fix the same with the narrowing and before it. **And mended the same evening, on his word** ("fix the
  invasion planner thing too"): a division the invasion planner holds was counted for no block meanwhile, nor for
  some hours after it was let go, so its block marked another by sea and dropped it when the first was counted
  back - in that 1941 run the 10th Marine Division marked for Honolulu's neighbour five times in January and let go
  each next noon, never aboard. Now a marked garrison under the agent's headquarters that the count leaves out for
  a while and that has not gone - the planner's, one just let go, one waiting for a transport on its own ground -
  counts for its block where the fix asks whether to ship one in (`CGarrisonsBySea.Away`). That run gives no mark
  by sea at all where it gave 31, every one of them for a garrison that had not gone, and the same 17 landings;
  the friend's save and the 1936 game as before, the hashes as before.
- ✅ **`recall_spares_shipped`**, on the user's word ("build the enhanced fix with the
  trespasser clause"), for a stack seen in a BlackICE game watched as Ireland: fourteen American marine divisions at
  Stoke, from 1 September 1941 at the least to 11 November, changing their way twice a day. The daily recall of land
  units left in a friend's land asks nothing about what else the AI has a unit doing, so it and the sealift's march
  to the embark port - or an invasion's gathering - give one unit two ways turn about, each order throwing away what
  the other's march had walked: Liverpool by the recall at 22:00, Sunderland by the sealift at 12:00, the first legs
  57 and 107 hours. Under the fix the recall passes over a unit that is no trespasser and that the AI is moving by
  sea: one holding a sealift target, where the country's units can carry a whole unit of troops - which is when the
  sealift runs, and so keeps or releases every target each day - and one in the land force of an invasion not yet
  over (`CStrandedRecall.IsMovedBySea`; `mechanics/moving.md`, section 13). Measured on that save with the savegame
  tool's `load`, thirty days, with the fix and with `without=recall_spares_shipped`: without, the fourteen change
  their way 60 times and stand at Stoke on 11 December, the recall's 420 orders to the United States' units all
  theirs; with it they are at Sunderland on 28 November, aboard on the 30th and at sea, 22 units passed over and none
  sent anywhere by the recall. Run without the install's Lua, the same save has an invasion gather the marine
  divisions waiting at Liverpool at Newcastle from 1 December, the recall halting them each evening where they stand;
  with the fix they are at Skipton on the 6th. Played on to 2 January 1942, headless, with the fix and without: the Lua
  without an error and nothing below nought in either; on 1 January Stoke holds the fourteen without the fix and no
  American with it, thirteen of them at sea off Lower California and one in the Windward Passage, on their way round
  to Alaska, and the four at Liverpool wait in both. The hashes: the base game's first ten days, normal and enhanced,
  every midnight the build before's; the save's ten days with `without=` the build before's in every part but the
  rules', and with the fix the same run by run in turn and side by side, and a recording of six days and its replay.
  **Built with it, for every game**: the recall's rule for a trespasser holding a sealift target, read and until then
  not built - sent only where the place found is a friend's, its target taken away, and otherwise left where it
  stands (`moving.md`, section 13). **Not mended by it**: the sealift's embark port for troops inland is the first
  in the area's own order, so Stoke's divisions bound for Alaska march seventeen days to Sunderland; and a theatre
  whose share of the transports rounds to none waits on the one that has them. A name a mod may go without; BlackICE
  does not. Both arms tested.
- ✅ **`land_cold_from_threshold` and `land_heat_by_degrees`**, on the user's word ("I want it to work
  with positive temps aswell", "LANDHIGHTEMPERATURETHRESHOLD should be worked to be a scale too", "both should be
  enhanced fixes"), after a friend's BlackICE tests. The original's cold in a land battle is `-(threshold +
  temperature) / 20` by `LANDLOWTEMPERATUREIMPACT`: below nought a step at the threshold, and above nought a bonus to
  the attack from the threshold turned about up to it - 52% at 3 degrees with a threshold of 5 and 1.3. Its heat is
  `LANDHIGHTEMPERATUREIMPACT` whole at any temperature above its threshold. Under the first fix the cold is a
  twentieth of how far below the threshold the temperature is, by the define; under the second the heat is a
  twentieth of how far above its threshold, by its define; `winter_effects` and `jungle_effects` take their share
  as before (`CWeatherEffects.LandCombat`; `mechanics/landcombat.md`, section 4). The AI's estimate of a battle reads
  the same figure. Two names, each a mod may go without. **BlackICE does not, and its defines are tuned to the
  original's arithmetic** (`worklist.md`, *Loose ends*). Their Finest Hour's January 1936, headless, enhanced, with
  `hash`: without the two, every one of thirty midnights main's in every part but the rules'; with them the game
  parts from 17 January, in the units and the generator; the Lua without an error in each. Both arms tested.
- ✅ **`oob_block_numbers`**, on the user's word that the change go "behind an
  enhanced fix". A
  `load_oob` file may write one `unit_deployment` block many times over with the same `{ id type }` pairs - BlackICE's
  seven `AI_CAG_buildup` files twenty times each, four of Spain's six or eight. The original keeps the file's pairs,
  so every copy holds one number; the normal game numbers a pair once for the whole file, so every copy holds the
  first's. Under the fix each block's pairs take numbers of their own, and a command naming one unit, the
  playthrough record and the Wiki tell the twenty apart (`COrderOfBattleReader.ReadWaiting`, `CSaveIds.NextBlock`;
  `mechanics/units.md`, "A file of units as a game runs"). It was built for every game and moved here
  before it landed, since it changes what a normal game holds (`compatibility.md`, entry 50). A name a mod may go
  without; BlackICE does not. A week from BlackICE's save of 1 January 1943, headless with `hash`, whose event of
  that day loads `AI_CAG_buildup_43`: with `without=oob_block_numbers` every one of seven midnights main's in every
  part but the rules'; with the fix the game parts from 3 January, in the countries, the units and the theatres.
  Both arms tested.
- ✅ **`bombers_settle`**, on the user's word ("build it but put it in the fix category"),
  for French planes seen changing bases every day while rebels held land in France - which the user sees the
  original do as well. The daily distribution of air units takes a unit holding a tactical bomber to a theatre facing
  a war candidate from one that is not, and gives it back the next day by the plans' wants where the candidate's
  theatre wants none; a change of theatre is a change of base. Under the fix the war-candidate move is passed over
  where the next pass's gain would give the unit straight back: the current theatre's want of the listed types the
  unit holds, less what the pass has moved to it, more than 1 above the candidate's (`CAirDistribution.GivenBack`;
  `mechanics/agents.md`, section 10.3). The test looks at the one unit with what the pass has moved so far, not at
  what it moves later, so it can hold a move back a day: the Irish watch's save of 16 July 1941 07:00 (`savecheck.md`, *The games the checks were run on*), enhanced, thirty-six hours -
  without the fix Germany's 18:00 moves are the original's of that hour (`reversing/findings/FINDINGS-liveread.md`,
  section 136), the 21st Air wing among them going to Berlin HQ by the gain and back to Ob.kdo. des Heeres by the
  war candidate the next evening; with it Luftflotte III goes as before, the 26th Air wing is held back on the 16th
  and goes on the 17th, and the 21st stays where it is. Measured with the savegame tool's `rebels` trial, France at peace
  in 1936, twenty days, enhanced, with the fix and with `without=bombers_settle`: a rising in Guadeloupe sends two
  bomber groups between France and Dakar 19 times each without it, and with it one goes to Dakar on the 2nd and
  stays and the other goes and comes back once; a rising at Limoges, with `balance_any_distance` off too - with it
  on, the theatres' wants come out so that nothing turns about - has the 4e Groupe de Bombardement change theatre
  12 times and the 3rd Air wing 11 without, and the 4e twice with, there and back on the 2nd and 3rd, a plan's want
  changing overnight past what the test foresees. BlackICE from 1936, headless, forty days: the AI's air units change
  theatre 2101 times without the fix - Italy's 8°, 31°, 37° and 46° Stormo every day, Comando Supremo d'Africa
  facing Ethiopia - and 577 times with it, the fix holding back 787 moves of Italy's, Japan's and France's. The
  hashes: the base game's forty days every midnight main's, and BlackICE's forty with `without=bombers_settle` main's
  in every part but the rules'; with the fix BlackICE parts on 2 January, in the countries, the provinces and the
  units. Both arms tested. **Left as the original's**: a transport group turns about the same way between the capital's
  pull and the gain - Germany's KGr.zbV 1 and Britain's, the Soviet Union's and the United States' transport groups
  change theatre every day of the forty, with the fix and without (*AI*, below).
- ✅ **The eighteen made choices**, on the user's word ("some of the fixes fit better in the choices
  category"; the list his, two kept as fixes and five added on a proposal he took): rules where nothing of the
  original's is wrong - a figure the original reads nowhere given a meaning of ours, a balance the mods were built
  without, an AI doing more than the original's, a control or a look of our own - are a mod's choice, off unless named,
  where a fix mends a fault and is on unless gone without. Moved: `radar_efficiency`, `trait_surprise_chance`,
  `place_unresearched_building`, `minister_intel`, `weighted_songs`, `ctrl_unassign_selected`, `sealift_line_need`,
  `sea_terrain_combat`, `sea_defence_counts`, `garrisons_by_sea`, `land_cold_from_threshold`, `land_heat_by_degrees`,
  `air_defence_counts`, `amphibious_defence`, `southern_seasons`, `no_rebel_independence`, `air_reserve_rebase` and
  `simplified_terrain_sea`. **Kept as fixes**, on the proposal: `recall_spares_shipped`, of a kind with
  `bombers_settle` - two of the original's rules undoing each other, which nobody would choose - and `tooltip_scroll`,
  of a kind with `tooltips_on_screen` and `popups_on_screen`. Each keeps its name, so a mod's file and a save still
  hold the word; a name now a choice under `without`, or a fix under `with`, is reported in its own words
  (`CRulesReader`). **A save from before** has no `openhoi_rules_form` and its line is read the old way: each moved
  rule it did not list among the fixes gone without is chosen, so a game saved before plays on as it did
  (`CChoices.FormerFixes`, `CRules.Parse`, `CSaveTop.RulesFormOf`); a save written since holds the key at 2.
  **BlackICE plays as before**: its `with` names the fourteen it played, and the four it went without - `air_defence_counts`,
  `southern_seasons`, `amphibious_defence`, `sea_defence_counts` - are left unnamed; its texts for the Rule Choices
  page renamed `OPENHOI_FIX_` to `OPENHOI_CHOICE_`, and the seven of the eighteen that never had one written the same
  day (the user's word). Checked: BlackICE's checkout
  headless to 10 February 1936 with `hash`, on main's build under a layer holding the old two lines and on this one
  with the new file - every midnight the same in every part but the rules'; the base game's forty midnights main's in
  every part; and a BlackICE save of 25 November whose line was `enhanced`, played on ten days on both builds, every
  midnight the same but the rules' - and a copy of it given `openhoi_rules_form=2`, the eighteen then read off, parting
  at every midnight, the control.
- ✅ **The choice `stranded_land_blocks`**, a contributor's, after a BlackICE game of the AI's from 1936 to 1960 in which the Italian
  Social Republic kept Ghat (5579), in the Libyan desert, from 1943 to 1956 and on, and so never capitulated: one level
  of infrastructure, every neighbour of one level and held by Britain or France, both its enemies. Land in no supply
  area changes hands only by the original's hourly rule, no land unit being able to stand in it, and that rule keeps it
  for good between two enemies or beside a friend's land in no area (*Diplomacy and war*, below). With the choice the
  original's rule still runs every hour as it is, and at the original's own weekly hour - hour 1 of a day of the year
  divisible by 7, at which the AI agents' areas are set again - land it keeps is looked at again as a **block** of its
  side's land in no area: kept where its side's own ground in an area is beside it, and otherwise handed over whole to
  an enemy around it whose land is anchored to that enemy's side's areas, between two or more the one holding the
  most (`CStrandedLand.Stranded`; `mechanics/war.md`, section 11). Nothing of its own is kept: of the date, the map, the
  holders and the wars alone. Built on its branch for every game and then as a fix, and **made a
  choice on the user's word, before it landed**: a rule of ours, which no fault of the list below is
  mended by - the two cases it hands over are not the two that entry tells - and which hands over a holder's own
  hinterland too, once the front cuts it off: nine Soviet provinces by the White Sea to Finland in that game's 1944
  save. So it is off unless a mod names it under `with`, and no game in play gains it by the engine alone; BlackICE's
  file does not name it yet. What it leaves where it is, and what looks wrong in it, are in `mechanics/war.md`,
  section 11. Both arms tested; a game that is not enhanced, or does not name it, never reaches the blocks. **Run as
  the fix it then was**, by its contributor: the base game's eight starts hashed as main's, and BlackICE's 1956 save
  of that game saw Ghat handed over and the Republic capitulate with it, and neither without it (`savecheck.md`).
- ✅ **The choice `strength_lists_all`**, asked for by a colleague of the user's: a fleet's or an air
  unit's strength tooltip - the figure in the unit panel's header and in each row of a list of selected units - lists
  every ship or wing with its strength, those at their most too, where the original lists only those short of it
  under `UW_FOLLOWING_HURT` and says `UW_ALL_FIT` where none is. The heading is the mod's `OPENHOI_UW_FOLLOWING_UNITS`,
  none where it has no such text, since the original's says the units are damaged; the colours are the original's, so
  a ship at its most is green (`mechanics/unitpanel.md`, section 10.1). A choice, nothing of the original's being
  wrong. Display only. Both arms tested.
- ✅ **The choice `outliner_hierarchy`**, on the user's word: the outliner's fleets and air units stand in the order of
  battle as its land units do, each section showing the top-level units that have one somewhere under them and no
  others, where the original lists every fleet and air unit by itself. A headquarters counts the ships or wings under it
  (`mechanics/outliner.md`, section 2.1). Display only. Both arms tested.
- ✅ **The choice `battle_sound_stops`**, on the user's word: the sound of a battle stops as its window is closed, where
  the original plays the one begun to its end (`mechanics/sound.md`, section 8). A choice, nothing of the original's being
  wrong: its own sounds are over in seconds, and BlackICE's run to 48. Heard only.
- ✅ **A player's own division names**, on the user's word: the next division's name shown in the designer, and a text
  kept with the template by which the divisions ordered are counted, the first number set by hand (`mechanics/builders.md`, section 14;
  `mechanics/savegame.md`, section 37). There where the mod declares the windows.
- ✅ **The choice `quick_mission_dates`**, on the user's word: the dates of the orders windows move by 5, 10 or 100 with Alt,
  Ctrl or Shift held and take the mouse wheel, and in the air window moving one clears "continuous", where the original
  switches the arrows off while it is ticked (`mechanics/fleetsandair.md`, section 4). A choice, nothing of the original's
  being wrong. It changes how a date is chosen and nothing an order does with it.
- ✅ **The choice `refinery_capacity`**, on the user's word: a country refines as much crude oil a day as its refineries
  can, by a modifier of that name, where the original gives it half its IC (`mechanics/ic.md`, section 4.2). A choice,
  nothing of the original's being wrong.
- ✅ **The choice `coloured_plan_texts`**, on the user's word: a battle plan's text sign takes the colour chosen in the
  window, where the original has every text in its font's ink, black (`mechanics/battleplans.md`, section 12). A choice,
  nothing of the original's being wrong. Display only.
- ✅ **The choices `own_convoys`, `convoy_sea_marks` and `convoy_ai`**, on the user's word: convoys of a country's own beside the
  automatic ones, seas its convoys avoid or never enter, and the AI's use of both (`mechanics/ownconvoys.md`). The first two
  stand alone, the third uses whichever of them is on. Choices, nothing of the original's being wrong - but for one thing that
  `own_convoys` changes for the automatic convoys too: the original's with more transports than it wants loads more than lies in its harbour,
  for a day at most; an own one can be kept so, and would make goods out of nothing, so that with the choice no supply or
  resource convoy does.
- ✅ **A volume for each sound effect**, asked for by a player: set on a page of the mod's windows by `OpenHOI3.Sounds` and
  kept with the player's settings (`mechanics/sound.md`, section 9; `mechanics/modwindows.md`, section 6.12).

- ✅ **`building_effect_floor`**, on the user's word ("cap the provinces at 0"), after BlackICE's
  atomic bomb events, which take twenty levels off every building of the province hit: a script's
  `<building> = N` adds N to what is built with no floor, so a province of ten levels of infrastructure is left ten
  below nought, built and working, and a save holds it so. A level below nought counts as it stands wherever levels
  are added up, and infrastructure of one level or none puts the province in no supply area - Tokyo, Japan's acting
  capital, in a BlackICE game of the AI's, after which no agent was handed Japan's war industry
  (`mechanics/moving.md`, section 12, step 4a). Under the fix what an effect leaves below nought is nought
  (`CNamedEffects.Build`; `mechanics/effects.md`, section 5). **The effect alone**: a level a save already holds below
  nought stays until an effect next touches that building, and is then at nought or above; nothing lifts it at a
  load. And nought is still not above one level: an effect that takes a province's infrastructure to nought leaves it
  in no area, as before - BlackICE's events no longer touch `infra` and `extra_infra`. Nothing of
  its own is kept. Both arms tested, a faithful game's and one without the fix among them (`EffectTests`); the base
  game's first fortnight hashes as main's, faithful and enhanced (`savecheck.md`).

- ✅ **`queue_prices_current`**, on the user's word ("a recalculation every once in a while should be done", the
  performance to be checked): the original prices a line of the build queue again only when it is queued, on a day
  something of the queue is finished, for a series' next unit, at a new game and on a change of law, so a small queue
  that finishes nothing for months keeps a price months old - a practical's decay, a technology, a minister's
  industrial efficiency reaching it late or never. Under the fix every line is priced again at the end of every day's
  share, the need counted at the new prices in the same step (`CBuildQueue.RunDaily`; `mechanics/buildqueue.md`,
  section 2). **Daily, because it is cheap**: some 20 ms a day for every queue of BlackICE's January 1943, under 1% of
  a day - measured with `profile`, two runs each way (the spec has the figures). Nothing of its own is kept; a save and
  a load leave every line's price and the need as played straight on (`reload ... enhanced`). A running game may
  switch it. Both arms tested (`BuildQueueTests`), a faithful game's and one without the fix among them.

- ✅ **`sliders_after_trade`**: with the slider automation on, a country that sells many supplies ran
  out of them. The original weighs a country's six shares at the end of its own turn (`mechanics/ministers.md`, section
  5), and the countries after it buy of it only then. Under the fix the sliders **a player's slider automation** sets are
  weighed once every country has traded (`CProductionAi.WeighedAfterTrade`, `CTick.RunEconomy`) - asked once as before,
  only later, as the same called step for a recording. *Measured* on a BlackICE save, Italy in July 1939, over 14 days: the
  script asked at 44.6 IC where the need ended at 55.7, and 54.6 given; with the fix asked at 55.7 and 66.8 given, the
  player's own rule being a fifth over the need, which the production share then goes without. **A country that buys
  supplies of later countries is given less**: Britain 28.9 IC for 35.9. **The AI's countries have the same gap and keep
  it**: in 52 of 1,022 country days one whose need rose after its turn was left under it. Nothing of its own is kept, a save and a load
  play on the same, and a running game may switch it.

- ✅ **`air_area_toggle`**, on a player's report: shift and a right click on a province an air mission's point or region
  has already take it off, where the original only ever adds (`mechanics/aircombat.md`, section 2). In the window alone:
  what reaches the game is the list.
- ✅ **`ledger_only_sunk`**, on a player's report: the ledger's ships sunk without those that left the game afloat - a mod's
  refit by `remove_brigade`, a fleet disbanded or annexed - which the original lists with no sinker
  (`mechanics/statistics.md`, section 4). *Measured* on a BlackICE save of January 1940: 76 of its 125 entries.
  A fleet beaten with nowhere to retreat or left with no port is kept on the page, by the user's word. Display only.
- ✅ **`OPENHOI_PEACE_BATTLES_GO_ON`**, the user's own wish beside the mend that a peace ends the battles between those who
  made it, which every game has now: the share of them fought on to a decision (`mechanics/war.md`, section 5).
  A figure, so a define; nought with none.

**Built for every game, and so no part of the mode**: the notice `AUTOSAVING` and the two picture keys, F11 and F12,
which are the original's (`mechanics/loadingscreen.md`, section 6; `mechanics/screenshots.md`).

## BiceLib's features, each one's place

By `docs/bicelib/features.md` of the mod's repository, which has each feature's rule in full. **Proposed
and not objected to; the three marked *decided* were asked and answered then.** Each line says what of it is built; the
names of keys and defines not built yet are proposals.

**Fixes - how the enhanced mode behaves, on unless the mod names one**

- ✅ A minister's technology decay counts (*Economy and production*, above). **Built**, `minister_tech_decay`.
- ✅ A historical model that needs a technology the country has not researched loses to every model that does not.
  **Built**, `historical_model_choice`.
- ✅ A queued brigade's `historical_model` gets a level for every technology of its type, so none lands on another.
  **Built**, `queued_historical_model`.
- ✅ A country-level `ic` modifier counts, as off-map IC: a country's IC is its provinces' sum and that figure.
  **Built**, `offmap_ic` (`mechanics/ic.md`, section 3).
- ✅ A leader an order of battle puts on a land unit gets the rank of that unit's level and is put in service; a leader
  whose history dates his first rank after the start comes into service at the rank the line names (*Leaders*, above).
  **Built**, `oob_leader_ranks` and `history_leader_ranks`.
- ✅ A finished building may be placed without its technology, every other test of the placing standing.
  **Built**, `place_unresearched_building`.
- ✅ A loaded game has its event candidates (*Script, events and weather*, above) - the enhanced save keeps them.
  **Built**, `saved_event_candidates`.
- ✅ The Simplified Terrain map mode colours the sea. **Built**, `simplified_terrain_sea`.
- ✅ The cold in a land battle counts from its threshold, and the heat grows by degrees (*Land combat*, above). **Built**,
  `land_cold_from_threshold` and `land_heat_by_degrees` - here first; BiceLib was given the same two the
  same day, and BlackICE switches them on.
- ✅ Already the normal engine's: a province's most infrastructure (`compatibility.md`, entry 29) and the requirement
  tooltip's indentation (entry 10).

**Rules - a mod's choice, written as data**

- 🟡 **How many units a command holds**: three modifier kinds - `corps_unit_limit`, `army_unit_limit`,
  `army_group_unit_limit` - added to a base in `defines.lua`, so a technology, a triggered modifier, a minister or a law
  may raise it and no script has to set figures day by day. A leader's trait raises or lowers it by a trait effect,
  `command_limit`. A division of one brigade takes no place. The country asked is the commander's.
  **Built** (`mechanics/attaching.md`, section 8), with two things other than proposed here: the
  defines carry the prefix, `OPENHOI_CORPS_UNIT_LIMIT`, `OPENHOI_ARMY_UNIT_LIMIT`, `OPENHOI_ARMY_GROUP_UNIT_LIMIT`,
  in the section `military`; and the one-brigade division's allowance is a define of its own,
  `OPENHOI_LONE_BRIGADE_TAKES_NO_PLACE`, so that a mod that gives no define plays the original's rule - **the choice
  `lone_brigade_takes_no_place` now**, a yes or no being no define any more. BlackICE's
  twelve steps are triggered modifiers in `common/triggered_modifiers.txt`. **Not built**: the trait effect `command_limit` - BiceLib's `addCommandLimitTrait`,
  which the mod leaves off. **Not decided**: whether the AI's own ladder of commands (`mechanics/agents.md`,
  section 4) follows the limit. It counts five to a command on both engines today, BiceLib not changing it, so an
  AI's corps holds five where the player's holds four; following the limit would change how many headquarters
  the AI makes.
- ❌ **Screens and capital ships**: two defines, the flat penalty and the screens wanted for each capital ship.
- ❌ **A trait that counts only at some ranks**: `min_rank` and `max_rank` on the trait; no pair of traits to exchange,
  and nothing left out of a save. Off in the mod today, so it may come last.
- ✅ **War exhaustion** - *decided*: no payback into neutrality at peace, and nothing else. War exhaustion gathers and
  weighs as the original's; a define turns the hand-over off. BiceLib's patch does more - it sets the figure to nought
  every month - and that is not wanted here. **Built**: `OPENHOI_WAR_EXHAUSTION_TO_NEUTRALITY` in the
  section `diplomacy`, nought turning the hand-over off; the figure still goes back to nought at peace. **Now
  the choice `no_exhaustion_to_neutrality`**, named under `with`, and the define read by nothing.
- ✅ **The AI's lending of units** - *decided*: a define stops the AI lending a unit to another country; a unit on loan
  is still given back, which BiceLib's patch stops too. **Built**: `OPENHOI_AI_LENDS_UNITS` in the
  section `military`, nought stopping the lending. **Now the choice `ai_lends_no_units`**, named under
  `with`, and the define read by nothing.
- ✅ **A country's own conversion of energy into crude oil and of crude oil into fuel** - *decided*: a native setting,
  not country variables. **Built** (`mechanics/ic.md`, section 4.1), in one thing otherwise than proposed.
  - **What is built**: for each country and each of the two conversions, whether it is the player's own, how much a
    day, how much of the source to keep and the level of the product to stop at. It is changed by a command of its
    own, kept in the enhanced save and in the hash, and set from a page of the mod's
    (`mechanics/modwindows.md`, section 6.1). A country nobody plays converts as the original. The caps the original
    has - its capacity by IC, the energy industry needs that day, the rate by technology - stand.
  - **What is otherwise**: the proposal had the setting set by a script effect too. That was left out by the user's
    word - not wanted for now, the page being the way to set it. So BlackICE's events that set the
    conversion on the original do nothing here; they stay in the mod for the release that plays on both engines and
    are marked there for removal.

**Texts - built in, their wording from the localisation**

- ✅ Variables filled where a text asks for them: the unit, place and manner of a `kill_leader`; the manpower tooltip's
  reinforcement need by land, air and navy with its four further figures. **Built.**
- ✅ Lines of the engine's own under new keys: a leader's skill with his max skill, what a `load_oob` file would do, a
  unit's summed figures and damage in a battle's tooltip, whether a design may be dropped by parachute and which
  brigades stop it, what a combined-arms group gives, and manpower and leadership in the resources map mode's tooltip.
  **Built**, the keys `OPENHOI_LEADER_SKILL`, `OPENHOI_LOAD_OOB_...`, `OPENHOI_BATTLE_STATS_...`,
  `OPENHOI_BATTLE_DAMAGE_...` and `OPENHOI_DESIGNER_...`; the map mode's two lines earlier, with the custom map modes.
- ✅ A tooltip taller than the screen scrolls - any tooltip, not the requirement's alone (*Interface*, above).
  **Built**, `tooltip_scroll`.

**Interface**

- ✅ Ctrl on the "unassign all leaders" confirmation unassigns the selected units' leaders alone, as commands that each
  name their unit. **Built**, `ctrl_unassign_selected`.
- ✅ Game options of the engine's own: two more rotating autosaves, scrolling at the screen's edge, where an event's
  window comes up, where a message's popup comes up. **Built**, as five rows on the game options' Game tab kept in `openhoi_settings.txt`
  (`mechanics/gameoptions.md`, section 5; `mechanics/savegame.md`, section 11.1).
- ❌ A map mode a mod declares in data: the figure a province is coloured by, its bands and colours.
- 🟡 Windows of the engine's own for what the engine holds: a country's flags, variables and timed modifiers, the order of
  battle as a tree and counted, a selected unit's figures, where a building stands, the record of battles. **Built otherwise**: a unit's figures on the brigade card and a building's place in the custom map modes are the engine's own; the rest are pages of the mod's that read the engine (`mechanics/modwindows.md`), and no window of the engine's.
- ✅ Windows a mod defines, through the interface for mod-defined elements: laid out in `.gui` files and fed by the mod's
  Lua - BlackICE's country, game-information, set-up, help and statistics pages. **Built as far as a
  page that reads** (`mechanics/modwindows.md`), and otherwise than this line proposed: drawn with Dear ImGui by the
  page's own Lua and not laid out in `.gui` files, by the user's decision. The menu, a page a file, and
  the first page, Active Flags.
- ✅ **After the port, some of those pages are to move closer into the engine** - the user's, once the
  utility stands here as it stands on the original: "There are some pages which we could incorporate more closely
  with the new engine, after we have the current utility state ported." Two were named, as examples and not as the
  whole list:
  - ✅ **The custom sliders and the trade AI as part of the game's own interface** - "the custome slider and trade ai
    could be incorporated as a native game GUI": what the Prod. Sliders AI, LS Sliders AI and Trade AI pages set
    belongs beside the production, technology and trade screens it steers, and not in a utility window. **Built**
    as native pages (`mechanics/nativepages.md`): windows of the game's own interface the mod's Lua
    fills, behind buttons on the production and technology screens; their settings stay the country's variables
    the mod's AI Lua reads.
  - ✅ **Statistics from a source of the engine's own** - "the stat collection should then also be made use a built-in
    data source, not the CSV-via-LUA approach": the mod's collection writes a text file a statistic a country a
    day from the ministers' Lua, its folders made by the shell, and **it does not work on this engine** (the
    user's; set aside by his word). The engine already keeps series for its own Statistics screen
    and strategic warfare charts; the collection is to be a record the engine keeps and a page reads, and no
    file written by a script. **Built** (`mechanics/statisticsrecord.md`): 72 figures a country a
    day, for the whole game, in the save, the collection a rule of the lobby.
- 🟡 **The Inspector's last three, each given its place by the user**, the first two not as pages of the
  utility at all:
  - ✅ **The unit inspector in the game's own interface** - "this one we should do in the native GUI directly, so skip
    the Utility implementation. To make it readable we will probably need some new engine-GUI elements." What it
    shows on the original: for whatever is selected, some forty figures of the unit as it stands - the sums over
    its regiments with their technology in them - and its modifier on every terrain. **Built** as the
    user set it out: the ribbon over a unit's brigades opens the brigade card's window for the whole
    unit (`mechanics/brigadecard.md`, section 7). No new kind of element was needed for it.
  - 🟡 **The custom map mode in the engine** - "done directly in the engine, skipping the utility step. For this I
    think we could just make the Map-Mode buttons right click-able to open a small list (like the unit upgrade
    selection)." A right click on a map mode's button by the minimap opens a short list to choose from, as a
    brigade's upgrade list opens; what a mod declares for it is the line above this list, *A map mode a mod
    declares in data*. **Built** for three buttons - Infrastructure, Resources and Supply - with what
    the engine offers for each (`mechanics/custommapmodes.md`); *not built*: a mode a mod declares.
  - ✅ **Combat reports stay in the utility**, as a page - "This one should stay in the utility, but as you said needs
    the engine to keep records": the engine keeps a record of every finished battle and a page reads it.
    **Built** (`mechanics/combatreports.md`): a report a battle, with both sides named, their losses and
    men and who won; kept for the whole game, in the game's state and in an enhanced save, so that a save loaded has
    its own record - in the place of the DLL's files, campaigns and sessions. Not in the hash: nothing reads it but
    a page. **Packed**, every figure exact (*Save bloat*, below).

**What mods build on**

- ❌ A command a mod defines: a name, its arguments, and an effect block for its body, so that it does the same on every
  machine. BiceLib has the frame for one and no command of its own in use.
- ❌ A call into the mod's Lua once a game day on every machine, which may post commands and change nothing itself. With
  the modifier kinds above BlackICE's one use of it goes.
- 🟡 Reads for Lua under the global `OpenHOI3`: a message popup with the caller's text, a country's flags, variables,
  timed modifiers and modifier totals, a province's figures, a leader's state, what the player has selected. **Built, but for the message popup and what the player has selected** (`mechanics/modwindows.md`, section 6).
- ✅ The record of finished battles kept in the enhanced save, not in files and a country's variables.

**Not taken**: BiceLib's reverse-engineering tools, console, crash report and crash save, memory watch, warm-up and
debug pages, the mover of unit animation files, and the loss of skill on promotion, which its maker abandoned.

## A whole game's replay: what a save does not give back

What the enhanced engine's own save would have to hold, and what its load would have to leave alone, for a game to go on after a load as it would have without one. Found by `OpenHOI3.SaveCheck reload` - a new game run to 5 January and to 1 March 1936, saved, loaded, and every field of the two games set beside each other - and by reading what each field is. **Each is the original's too**: the save keeps the original's keys, and where the original works a thing out again on a load this does the same (`savegame.md`, 5; `war.md`, 4). Caches that are made again on demand to the same figures are left out. The two games part in the first hour after the load.

**Sorted again on 2026-11-21** (`savegame.md`, section 20), a game saved on 1 March 1936: 218 paths as loaded and 380 as entered, every one under an entry here but for the three added that day - a theatre's priority, the order of the triggered modifiers and a carrier's air group under another fleet - and what the check left out as its own noise.

**Checked path by path** (`savegame.md`, section 20): every path the check told at 5 January and 1 March 1936, as loaded and as entered, is under an entry here, or was the loader's own gap and is mended, or is noise in the check itself, which **the check now leaves out**, saying so in `CReloadCheck.Skipped`: the numbers a unit's file or save names its leader by and a unit line's `is_reserve`, read only as a game is made or loaded; whether a game was loaded; caches made again on demand to the same figures (the distances by sea, the route finder's arrays, the land within two edges, the air bases each country holds); the count of changes of hands since a game began and the stamps of the caches that watch it, which count events and not state; and a unit's and a brigade's figures of a battle's hour, made again each battle hour before they are read and left on a unit after its battle - all but a unit's defence product, which the AI's odds read after the battle too (below). An array grown only as far as its last entry above nought, a province's building levels, counts its missing tail as nought. The table of every path, its class and its entry is the session's (`savegame.md`, section 20, says what it found).

**The AI**
- ❌ **Its generator**: the entry above.
- ❌ **Every agent and what it holds** - its committed, held-back, garrison and reserve divisions, its positions, the subordinates promised, its plan's ports and priority, the transports and divisions the played country's invasions were short (nought after a load until its next even hour's planning; `moving.md`, 16), and the invasions themselves - and each country's unit pass: made afresh on entering, which runs two passes and gives their orders again, so divisions move in the first hour where the saved game's would not (`savegame.md`, 2 and 5). The choice `sealift_line_need` reads the positions' wants as the line does, and adds nothing to it: a division's sealift target is in the save. The choice `garrisons_by_sea` reads a division's sealift target, which is in the save, and its garrison mark, which is not - the original's own, lost by every load (at first it kept a set of the shipped, empty after a load): the first split after a load, which comes before the sealift's first pass, marks those on their way again, block by block while there is room, so one aboard or waiting counts for its block and is kept as before the load; one bound for a block with no room left is the sealift's to release, and a garrison come ashore since the last count, its mark gone with the load, may be taken by the sealift's first pass where the game played on would keep it. The fix `recall_spares_shipped` reads a division's sealift target, which is in the save, and the invasions, which are not: after a load a unit that was gathering for one is recalled again like any other, until the planner takes it for an invasion anew.
  So a unit left at the top of the order of battle by an order run between two hours - a theatre dropped with its headquarters as a war begins, an army disbanded - is attached by entering's passes before the first hour after a load, where the game played on attaches it by its first hour's pass, carried out in the second: `reload ... between` had Poland's 3rd Army Group, its Lwów theatre dropped by the war, under the Warszawa headquarters an hour sooner after the load, and France's four corps of an army disbanded the same (`savecheck.md`, `reload`).
- ❌ **A unit's mark as an orphan**: what a removed theatre-level unit commanded is marked for the country's next new headquarters to take, and no key of a unit's the original writes holds the mark, so a loaded game has none - its next new headquarters takes nothing, where the game played on would take every unit marked since, even one the AI's pass has attached elsewhere meanwhile (`theatres.md`, section 10; whether the original's attaching clears the mark was not read). *Inferred* the original's too, from the keys of its unit writer.
- ❌ **The AI strategy**: the save's lists are kept only until entering makes every country's again (`savegame.md`, 16).
- ❌ **A theatre's priority**: its share of its country's attention, made in the hour's upkeep of the theatres, is nought after a load until that upkeep next runs (`theatres.md`, section 9; that the original's save holds none is *inferred* from ours writing the original's keys).
- ❌ **An inactive plan's `min`**: the original writes a plan's `min` only while it is active, so a played country's theatre - whose powers and wants are made again each midnight and when its area, forces or stance are set - loads with its powers and no `min` until the next midnight. Nothing here reads an inactive plan's `min` (`agents.md`, 7.3; `reversing/findings/FINDINGS-liveread.md`, section 76).
- ❌ **The five ministers' countdowns**, the foreign minister's skipped first work and the production minister's desperation: started again.
- ❌ **The Lua's memory**: Their Finest Hour's scripts keep none between calls, a mod's may (`replay.md`, 7).

**The game's own state that the save leaves out**
- ✅ **The event candidates**: a load leaves every country with none until its month turns, as the original's does (`events.md`, section 1; below, *Script, events and weather*), so no event with a mean time to happen fires where the saved game's would have. **Kept in an enhanced save** (the fix `saved_event_candidates`; `savegame.md`, section 21); a faithful game's are still lost.
- ✅ **The open events**: an event a player has not answered is gone after a load, as the original's is (`events.md`, section 7). **Kept in an enhanced save** (the fix `saved_open_events`; `savegame.md`, section 36); a faithful game's are still lost.
- ✅ **A province's new name**: one `change_province_name` renamed has its old name again after a load, as the original's has (`effects.md`, section 5). **Kept in an enhanced save**, on the user's word (the fix `saved_province_names`; `savegame.md`, section 38); a faithful game's is still lost.
- ❌ **A relation's fraction**: `value` is written as a whole number.
- ❌ **The allied objectives' askers' lists**: the save keeps the asked countries' records alone, so a load makes each
  asker's list again in the asked countries' order and not the order it asked in - the order the AI's priority
  provinces take - and drops a record the original's slip in taking back left empty, with its outliner row, alert
  line and map marker (`provinceview.md`, section 6; `savegame.md`, section 25). The empty record does not arise
  under the fix `allied_objective_withdraw`; the order does in every game.
- ❌ **A lend-lease convoy's own efficiency**: the original neither writes nor reads it, and a convoy read from a save is
  made whole again, so a route a raid has cut delivers in full from the load where the saved game's would have
  regained a hundredth a day (`aid.md`, section 3; `reversing/findings/FINDINGS-definesuse.md`, section 10).
- ❌ **A war's history**: a loaded war has no start, so the Lua's `GetCurrentRunningTimeInMonths` answers 0 (`reversing/findings/FINDINGS-war.md`, C.13).
- ❌ **`last_war`** is stamped the hour of the load for every pair at war, so a peace in the next hundred days leaves a truce the saved game's would not (`war.md`, 4).
- ❌ **The pacts' numbers and the order of their lists**, made again in the save's order - the order the hour's work goes through them in.
- ❌ **The order of each country's units**: the save's tree walked children first, units made in play after (`savegame.md`, 5), and the order of a unit's subordinates.
- ❌ **The order of each country's list of the provinces it controls**: the order it took them in (`supply.md`, section 2), which its areas, its theatres and its strategy's `defend_prov` follow - written nowhere, so a loaded game's lists are in the order of the provinces' numbers. *Inferred* the original's too, its save writing each province's controller and nothing of the list.
- ❌ **A doctrine level at every load**: the original's entry runs every country's shares with nothing to share out, a loaded game's too, so a brigade behind its country in a doctrine is a level nearer after each load (`upkeep.md`, section 5). Not built here for a load.
- ❌ **The order of a country's triggered modifiers**: a running game lists them in the order they came on, and a load tests them again in the file's order - so the list of sources a tooltip writes out is in another order, and nothing else (`modifiers.md`).
- ❌ **A carrier's air group under another fleet than its ship's**: a merge leaves a group aboard with nobody above it, and a ship moved out of its fleet leaves its group under the old one (*Sea*, below); a save writes a group inside its ship and nowhere else, so after a load it is under its ship's fleet - with that fleet's place in the order of battle, and its agent's lists of fleets and air units (`savegame.md`, section 5; where the original's load puts it was not read).
- ❌ **The names**: where each unit type's list of names had got to, and the names of units lost, which stay in use in a running game - so a new unit after a load can be named otherwise (`builders.md`).
- 🟡 ~~**A diplomat on his way** after an offer, and **the offers waiting for an answer**: lost.~~ Kept (`savegame.md`, section 19), as the original keeps them - but for **an added war goal waiting for its answer**, which the original writes as `add_war_goal` and its country loader does not name, so it is lost on a load in the original and here. *Oversight.* Risk: none; a mod's save is unaffected.
- ❌ **The alignment drift's next step**: taken at once after a load (`alignment.md`).
- ❌ **The spies' cursor** in each priority band (`espionage.md`, 4).
- ❌ **The weather's zones**: their cooldowns and headings (`weather.md`); and **each province's front marker**, so the first hour's new fronts are not held back by a front over their home, and **the picture each province shows**, chosen at the first hour - which the AI's choice of leaders reads for a winter trait (`reversing/findings/FINDINGS-weathersim.md`, A.6).
- ❌ **A trade route's inactive state** and the hour it was last found so, which its sticky days count from.
- 🟡 ~~**What each unit has been given to know of it** by spies (`espionage.md`, 7)~~ - kept, the save's `country_intel` read and written as the original's (`savegame.md`, section 5); and **a patrol's place on its round and its hours to its next try at a convoy**, and a raider's place on its round - a raider's hours are its `attack`, kept - and **an air unit's hours to its next try at raiding convoys**, which the original's air order neither writes nor reads, so a load starts them at nought and it tries the convoys the first hour it is in its province (`navalmissions.md`, 8.1).
- ❌ **The units queued for removal at the hour's end** - a unit whose last brigade `remove_brigade` named: the queue is not saved, in the original too, so a unit queued by a command run between two hours - a player's answer to an event - is still in the game, brigade and all, after a load (`effects.md`, section 9). An enhanced game's save keeps the queue, with the effect `remove_unit` (`savegame.md`, section 34).
- ❌ **A country's level of each strategic resource**, which only ever rises in play: a load works it out again from the provinces as they stand, so a resource lost before the save is gone after it (`modifiers.md`, 6).
- ❌ **Each port's blockade and each country's share of home ports cut off**: neither is saved, the share is worked out again on entering, and every port comes back unblockaded until its controller is next set - in the original too (`modifiers.md`, 3, step 8).
- ❌ **Each country's radar provinces and each province's last radar level applied**: neither is saved, and entering puts every owned province with radar on its controller's list - so a radar left with an old holder by a plain change of hands moves to the holder of the hour, and one taken off by a fall below a whole level comes back on (`modifiers.md`, 3, step 13; `intelligence.md`, 4). The original's too.
- ❌ **What a province's units ask of its supplies**, nought until the day's pass, which a unit's draw and the AI's line fill read within the day.
- ❌ **What a province held when the supply pass last came to it**: not saved, so a loaded game starts with nothing there, as
  the original's does, and the first midnight after a load carries nothing along a network (`savegame.md`, *Ours*;
  `reversing/findings/FINDINGS-liveread.md`, section 116). A game saved and loaded loses a night of carrying.
- ❌ **Each province's days out of supply** come back one more than saved: entering gives every province its depot again, none being saved, and counts the day once more, so `on_encirclement` and `out_of_supply_days` see a day the saved game's had not (`supply.md`, section 18).
- ❌ **A province's suppression**, made in its own day: nought until the next midnight, which the revolt risk read, an underground's finding read and the first supply pass's loss on ground held from an enemy read in between (`revolt.md`, section 2; `supply.md`, section 8). *Inferred* the original's too: nothing its load does makes it (`reversing/findings/FINDINGS-savegame.md`, A.5).
- ❌ **A country's original capital**, the first capital it declared in play - by losing its declared one or by the `capital` effect - where its government goes back to once it holds it again: the original keeps it in the country's own record of its changes, which no save of its writes, so a load falls back to the declared capital (`war.md`, section 14). The original's too: no reference save holds a country's `history`.
- ❌ **A join_air's target**: a load restores the join's own partner and not the order's, so the AI's air triage finds a loaded join dead and calls it off (`agents.md`; confirmed in the running game).
- 🟡 **A unit's last defence product**: what its last battle hour made of its defence, kept when the battle is over and read by the AI's odds of an attack as the toughness it counts, is not in the save, and after a load the unit counts none until a battle works it out again - as the original's, whose constructor zeroes the product (`moving.md`, section 11.4; `reversing/findings/FINDINGS-attackodds.md`, section 7). So an attack the saved game would have made on stale toughness may want another division or fall to the cancel bar after a load. **Mended in part by the fix `ai_odds_fresh_defence`**: a unit in no battle no longer reads the product at all, so nothing is lost for it. *Still open*: a unit in a battle as the game is saved has its battle's product read until the load, and after it one made for the battle weighed, until its own battle's next hour makes its again - the product would have to be in the save.
- ❌ **The order of a country's cores**: the original's country keeps its core provinces in the order the cores were added, and a load makes the list again in the save's order of provinces, so a core added in play is last before a save and in its number's place after it - and a script walking `GetCoreProvinces`, BlackICE's `GER.lua`, walks them otherwise after a load (`mechanics/lua.md`, section 4.8; `reversing/findings/FINDINGS-luaapi.md`, section 12). The original's too: no key of its save holds the order.
- ❌ **The IC of a country owning no province**: its new-game set-up worked it out under its history's ministers and nothing works it out again, but the save keeps no IC, so a load works it out without its ministers - Estonia's 8 from 1941 is 7 after a load, and with it the supplies and money it makes and the resources it uses (`ic.md`, section 3). *Ours* on the load's side, for want of anything to read; what the original's load gives such a country was not read.
- ❌ **A battle's surprise**: a battle at sea's submarines and a bombing of ships carry their surprise from round to round on the side, which the original's save does not write, so a surprise still within its rounds is gone after a load - and so are the submarines that won it each for itself under the choice `sub_surprise_per_ship` (`navalcombat.md`, section 3) (`reversing/findings/FINDINGS-savegame.md`, A.5.1; `savegame.md`, section 20).
- ❌ **The world's last-battle losses**: the six figures the `last_*_losses` conditions and the event text's `$LAND_LOSER_LOSSES$` and its fellows read, set as each land, air and sea battle is decided, are written nowhere. A load starts them at nought; the original's load does not touch them, so they hold whatever the session's last battle left - a game's played before it in the same run included - and before any battle whatever its memory held (`triggers.md`, section 5.2; `reversing/findings/FINDINGS-triggerleaves.md`, section 3.1). An event asking `last_battle_loser_losses` before the next battle answers otherwise after a load.

**Figures made again at the hour of the load**, where a running game keeps those of the last midnight or month until the next: every province's modifier (monthly), the triggered modifiers tested again, each country's war record and `lost_IC` - its battles offensive and defensive, its fleets fighting and its air units bombing, which no save keeps (`triggers.md`, section 5.1) - each country's modifier, IC and most manpower (what it made at home is the save's, entering writing nothing to it, `resources.md`, section 3), the officer ratio - which the hour's return of organisation reads - the spare manpower the production minister reads, as the original's entering makes it (`ministers.md`, section 7) - the reinforcement and upgrade shares' needs - which the Lua's spare IC reads - and the men reinforcement needs, counted again by entering's run of the shares with nothing to spend, and the men it used at nought (`upkeep.md`, section 8), and the day's ledgers, at nought until the next day: conversions, what convoys brought, tribute, what units asked - with it the supply slider's need on the screen (`upkeep.md`, section 8; what they drew out of a capital is the usage, which the save keeps), a convoy's transports and escorts wanted and what the land it loads in yields, and each country's transports at the day's sharing, which the production script reads. **A battle's modifiers**: entering makes every battle's again for both sides, of every kind, as the original's does (`reversing/findings/FINDINGS-savegame.md`, A.5.1; `savegame.md`, section 20) - and a battle at sea or a bombing of ships saved before its first round **draws for its surprise** as it is entered and again in that round, so it has two chances where the saved game's had one, and the generator is a draw or more ahead - under the choice `sub_surprise_per_ship` each attacking submarine has the two chances for itself, and the generator is a draw ahead for each (`navalcombat.md`, section 3).

**Only shown**, until the next day or month: each party's last change and tallies, the leadership each technology was given, and **a brigade's model**, which a save does not name - shown as the first after a load (whether the original shows it so was not read).
- ❌ **A returning unit's subordinates stay behind.** An expeditionary unit sent home by its date goes home alone, and everything under it is detached and stays with the host, still on loan, each a unit of its own (an annexation and an exile send those home too, one by one; the AI's own command carries the tree). This is wanted changed. `expeditions.md`, 3. *Oversight.* Risk: small; saves hold ownership.

## Script

- ✅ **Effects of the mode's own**: `if` with an `else`, events ordered for a later day, arithmetic on variables and a count of
  buildings, damage to buildings, stockpiles and units, a unit removed, a brigade converted or upgraded with a new name,
  technologies, laws, leaders' traits and skill, nuclear bombs and convoys; a fixed price for a line of the build queue in an
  order of battle file; and how fast one province or a country repairs. *Asked for by the user*, on a branch of its own until
  told otherwise. The original cannot read them, so a file that uses them works here alone. **Built**: `effects.md`, 10;
  `events.md`, 14; `buildqueue.md`, 2.1; `bombing.md`, 11. **A known gap, decided so**: a unit or a brigade a player has renamed
  is not found by its name.
- ✅ **`PHI` and `PAN` are never scopes.** **Mended by the fix `tags_spelled_like_words`.** The two tags are spelled like the original's own words `phi` and `pan`, which it takes no tag from, so `PHI = { ... }` as an effect never runs and as a trigger is dropped. `script.md`, 7. *Bug.* Risk: small - BlackICE's Philippines events then do what they say.
- ✅ **A building effect takes a level below nought.** **Mended by the fix `building_effect_floor`.** `<building> = N` adds N to what is built with no floor: twenty off three levels is seventeen below nought, built and working, and saved so. The original's own events hardly reach it - a save of the base game holds one `land_fort` at -2 - but BlackICE's atomic bomb takes twenty off every building. `effects.md`, 5. *Oversight.* Risk: small - a province's figures where a mod's event overshoots.
- ❌ **`create_alliance` checks nothing.** A second one makes a second alliance on the list. `agreements.md`. *Oversight.* Risk: small.
- ❌ **Tribute landing in a harbour is counted nowhere.** The overlord's ledgers leave it out. `stockpile.md`, 7. *Display.* Risk: none.
- ❌ **A unit loaded by `load_oob` keeps experience the file does not give at "none",** and gets no leader. `units.md`. *Oversight.* Risk: small.
- ✅ **The copies of a block a `load_oob` file writes many times over share one number.** **Mended by the fix `oob_block_numbers`.** A file's `unit_deployment` pairs are kept as written, so BlackICE's twenty "2nd CAG"s of one `AI_CAG_buildup` file are twenty units under one number, which a command naming one cannot tell apart. `units.md`, "A file of units as a game runs". *Oversight.* Risk: small - unit numbers from the first such file on differ, and a game goes its own way from there.
- ✅ **A key with no `=` takes the value before it.** **Mended by the fix `key_without_equals` in province histories and unit files; every other file is read as the original reads it.** `manpower 0.66` in a block of pairs is read as `manpower` with the value the pair before it read, and 0.66 is lost: BlackICE's Kiskunhalas gets manpower 5 from the `infra = 5` above it, and Their Finest Hour's Soviet HQ brigades of 1938 and 1939 are named `hq_brigade`. Reading the word after the key as its value would give the line what it plainly says. `clausewitz.md`, 2. *Bug.* Risk: small - eight BlackICE provinces' manpower and four brigades' names change.

## The nuclear bomb

- ❌ **A bomb barely touches land units or air units on the ground.** The drop goes through a settlement that divides brigades' and wings' strength damage by a hundred, so a brigade loses under 1% where a ship is usually sunk. `nukes.md`. *Oversight.* Risk: war balance.
- ❌ **A province keeps its industry until something makes its modifier again.** Every building is flattened and the modifier is not rebuilt. `nukes.md`. *Oversight.* Risk: small.
- ❌ **A greyed row can be the ticked one,** and the window's two dates do nothing on this order. `nukes.md`. *Display.* Risk: none.
- ❌ **One bomb sends the AI's whole strategic force on nuke missions.** The AI asks the stock group by group, but it moves only as an order starts, so every strategic group of a theatre is given a nuke mission and all but the first fly nothing and end at their next hour - a pass of bombing lost. `nukes.md`, section 3; `moving.md`, section 17.4. *Oversight.* Risk: the AI's air war.

## Alerts

- ❌ **A pact's second party cannot break it when the first has nothing on the border.** The balance is nought, and turned round for the second party it is -1 rather than very large, so in the three windows it reads as too few troops. `agreements.md`, 6. *Bug.* Risk: small; AI wars.
- ❌ **The partisans alert is never shown.** Alert 3 is complete, list and all, and nothing puts it up. `alerts.md`. *Dead.* Risk: none.
- ✅ **The invitation alert names puppets.** **Mended by the fix `invite_alert_puppets`**, on the user's report. The alert asks what the invitation asks but whether the country is a puppet, so it stays up for one whose row is greyed. `alerts.md`. *Oversight.* Risk: none.
- ~~❌ **"More efficient laws" means only earlier in the file.** Any law before the current one whose `allow` holds is offered, better or not. `alerts.md`. *Oversight.* Risk: none.~~ Not a fault: a misreading of the flag in the original's walk, since corrected - it offers the last allowed law later in the file (`alerts.md`, section 2).
- ❌ **A pact is listed before it can be broken.** The alert comes up three months before the pact may be broken at all and says so as "may be broken on". `alerts.md`. *Display.* Risk: none.
- ❌ **Icons have no blink or banner.** The banner sits off the screen in the file and its 30-second timer is written and read by nothing. `alerts.md`. *Dead.* Risk: none.

## Land combat

- ❌ **Toughness counted twice.** A technology's toughness is added twice, and a unit's is double the sum of its brigades'. `units.md`, 2; `landcombat.md`, 2; `mapunits.md`, 4. *Bug.* Risk: large; mods are tuned to it.
- ✅ **Technology cannot change repair cost.** **Mended by the fix `tech_repair_cost`.** `repair_cost_multiplier` is never added when technologies are summed. `units.md`, 2. *Dead.* Risk: only files that set it.
- ✅ **Two traits do nothing in a land battle.** **Given a meaning by the fixes `trait_fort_defence` and `trait_surprise_chance`.** `fort_defence` is reached only for an attacker, and `surprise_chance` is read and thrown away. `landcombat.md`; `leaders.md`, oddity 12. *Dead.* Risk: moderate.
- ❌ ~~**Support attack counts its hours twice,** in its own hour as well as the battle's.~~ **Withdrawn: not so.** The unit's own hourly count asks for progress along its way, which a support attack never has, so the order's hour is its only count - found when this was to be mended, and nothing is to mend. `landorders.md`, 10.
- ❌ **AI support attack dropped.** The way into a province with no battle goes with the order, so a support attack where nobody fights yet is lost. `landorders.md`, 10. *Oversight.* Risk: AI attacks.
- ✅ **Strategic redeployment restarts its attack delay** every hour on the way, drawing on the generator each time. **Mended by the fix `redeploy_delay_once`.** `landorders.md`, 10. *Oversight.* Risk: small; rolls move.
- ❌ **A redeployed brigade never loses organisation in its hour.** `STRAT_REDEP_ORG_LOSS` is taken off the hour's gain and what is left held at nothing, so a division on a strategic redeployment with no supplies keeps all it has where every other unit loses it. `organisation.md`, 3. *Bug.* Risk: small; unsupplied redeployments.
- ❌ **Redeployment offered where impossible.** The row asks nothing about distance or a way, so it is open for a province it cannot reach and the order drops the hour it is given. Confirmed. `landorders.md`, 10. *Display.* Risk: none.
- ✅ **Amphibious defence dead, landing penalty a hundredth off.** **Mended by the choice `amphibious_defence`.** `extra_amphibious_defence` is asked of a fleet's summed table, which never holds a ship's, and with no landing craft the penalty is -70.70%. `transport.md`, section 9 and "What looks wrong", 6. The tables are kept on each type and `CLanding.FleetExtraDefence` is the one place to sum the ships' instead. *Dead.* Risk: moderate.
- ❌ **A route is not always the cheapest.** A province is settled the first time a step reaches it, and a cheaper way found later does not replace that. `movement.md`, 3. *Oversight.* Risk: marches and AI paths.
- ❌ **The click and the route ask "at war" two ways.** The click's test of a too-weak or unsupplied unit counts a war nobody declared where it covers the province, the route's does not, and the route asks the supply of a unit aboard a fleet where the click does not - so an order the click lets through can find no way, and the unit keeps its old one without a word. `movement.md`, 1 and 3. *Oversight.* Risk: small.
- ❌ **A sea in no region is the Black Sea where the map lacks one.** Closed waters are asked by each sea's first region against the regions named `black_sea_region`, `baltic_sea_region` and `mediterranean_region`; a sea in no region and a name the map does not have both come out as nothing, so with a mod's `region.txt` missing one of the three, every sea in no region is taken for that sea. And a fleet in a battle may be sent only beside it, by the land unit's test of falling back, which asks for land strength and knows nothing of the enemy's ships. `fleetsandair.md`, 1; `movement.md`, 1. *Oversight.* Risk: none in Their Finest Hour, whose map has all three.
- ❌ **"Arrived" where it was halted.** A unit halted on arrival because it may no longer stand in the province ahead - its holder changed under it - is told it has safely arrived, in the province it never left; and a land unit boarding a fleet whose way ran on and back to the same sea is told twice, the first time naming the shore. `movement.md`, 6. *Display.* Risk: none.
- ❌ **Rebels have no organisation.** Their country has no officers, so a brigade's ceiling is nought after its first hour; experience starts at -1.0. Confirmed. `rebels.md`, 13. *Oversight.* Risk: rebels far stronger.
- ❌ **Shore bombardment asks only the side's first unit's owner, and its cap is a floor taken as it stands.** A side of
  several countries is bombarded by the first one's enemies alone, and a mod whose `SHORE_BOMBARDMENT_CAP` is above
  nothing puts that much on every unit of every land battle, with no fleet anywhere. `landcombat.md`, 4. *Oversight.*
  Risk: none in Their Finest Hour, whose cap is negative.
- ✅ **The attacker picks its tactic with the defender's aggressiveness,** and the defender always with none. **Mended by the fix `tactic_aggressiveness`.** One value is written from each side's leader in turn and only the attacker's pick is given it. `landcombat.md`, 11. *Bug.* Risk: small; which tactics come up.
- ✅ **The cold in a battle adds its threshold where it should take the temperature from it.** **Mended by the choice `land_cold_from_threshold`.** The penalty is `-(threshold + temperature) / 20`, so a threshold below nought starts with a step and one above nought is a bonus from the threshold turned about up to it. `landcombat.md`, 4. *Bug.* Risk: moderate; mods are tuned to the step.
- ✅ **The heat in a battle is flat.** **Made to grow by degrees by the choice `land_heat_by_degrees`.** `LANDHIGHTEMPERATUREIMPACT` is taken whole at any temperature above the threshold. `landcombat.md`, 4. *Design.* Risk: moderate; a mod's define now counts per twenty degrees.

## Sea

- ✅ **An area's harbours keep their order after a bombing.** The original sorts an area's ports by the naval base's working level only when the area's provinces change or a province gets its first naval base level, so a port bombed since - or repaired - keeps its old place, and which harbour a convoy starts from or a tie goes to follows a stale order. The normal engine sorts by the working level whenever the areas are made (ours, `supply.md`, 9). `bombing.md`, 7. *Oversight.* Risk: small.
- ✅ **A technology's `radar_efficiency` does nothing.** **Made to lengthen a radar's reach by the choice `radar_efficiency`.** It is loaded, summed for the country and shown in the technology's tooltip, and nothing in the simulation reads it: the radar takes the station's level and `radio_strength`, not this (`reversing/findings/FINDINGS-fleetbasehour.md`, section 4, a static search with a positive control). Their Finest Hour gives it once, BlackICE five times. Making it scale a radar's reach would make the effect mean what it says. `intelligence.md`, 4. *Dead.* Risk: small - what countries with it see.
- ❌ **A puppet's troops aboard a fleet suffer the sea's attrition, and nobody else's do.** The attrition routine asks a province's owner whether the brigade's country is a friend; a sea's owner is the null country, a friend of every country with no overlord - both numbers nought - and of no puppet. So a passenger of a free country takes nothing at sea, and a puppet's takes the sea's whole figure: its terrain's attrition, and 0.990 for the infrastructure a sea has none of. Slight in Their Finest Hour, whose seas have no attrition of their own; in BlackICE's North Pacific (`north_pacific`, `attrition = 500`) a sixth of each brigade's full strength a day. Read, not watched (`inferred`). `upkeep.md`, 3a; `reversing/findings/FINDINGS-manpower.md`, Attrition, *At sea*. *Bug.* Risk: small; a puppet's sea crossings.
- ❌ **An interceptor goes out once,** then lies in port under its order. On the "may be bugs" list. `navalmissions.md`, 5 and 12. *Bug.* Risk: moderate.
- ❌ **A sortie from away from base stalls,** given a path that does not begin where the fleet is. `navalmissions.md`, 6 and 12. *Bug.* Risk: small.
- ❌ **A sortie of several waypoints stops at its first:** the next becomes its goal and nothing plots the way there. Only a save gives one more than one. `navalmissions.md`, 6 and 12. *Unfinished.* Risk: none - nothing in play makes one.
- ✅ **Friendly fire always ends on the last ship.** **Mended by the fix `friendly_fire_target`.** The walk that picks a friend does not stop at its roll; a raider's fleet of nine lost about a tenth of its strength in a month. `navalcombat.md`, 4; `navalmissions.md`, 12. *Bug.* Risk: moderate.
- ❌ **Reserve ignores priority 4,** and treats an aggressive fleet as a defensive one. `navalmissions.md`, 2 and 12. *Oversight.* Risk: small.
- ❌ **A patrol sinks convoys** every twelve hours, like a raider. **Kept: not a bug, by the user's word.** It was on the "may be bugs" list. `navalmissions.md`, 3 and 12. *Oversight.* Risk: moderate.
- ❌ **An escort hesitates an hour** at the first end of its beat, the first time. `navalmissions.md`, 7 and 12. *Oversight.* Risk: negligible.
- ❌ **A convoy's ship sunk outright in a raid costs the convoy nothing.** The count walks the convoy's throwaway fleet as the rounds leave it, and a ship that went under a tenth of a point of strength has left it - so the harder a raid hits, the less it can sink. Rare from a fleet, common enough from the air, where a hit's tenfold strength roll can finish a transport ship. `navalmissions.md`, 8 and 8.1. *Bug.* Risk: moderate; raids from the air sink more.
- ❌ **Every country's convoys know of every raid.** Water where a raid fought a convoy is five times as dear to the search for a way for five days, whoever's convoy it was, so a country steers round raids nobody told it of. `convoys.md`, 4; `navalmissions.md`, 8. *Oversight.* Risk: small; the choice `convoy_sea_marks` keeps a danger of each country's own beside it.
- ❌ **An empty supply convoy counts as a full one.** What a block of land needs is less by what each convoy's harbour lands, manned or not, so one without ships keeps the block from getting another. `convoys.md`, 7. *Oversight.* Risk: small; an own convoy is counted by its ships (`ownconvoys.md`, 2).
- ❌ **A raider fought at sea is worth nothing to the strategic warfare.** `STRAT_RAIDER_FOUGHT_IMPACT` is given only in a raid's own battle whose defender raids or patrols, and that defender is always the convoy's fleet under no order. Its sibling for a raider fought in the air, `STRAT_AIR_RAIDER_FOUGHT_IMPACT`, works. `navalmissions.md`, 8.3. *Dead.* Risk: small.
- ✅ **An air raider flies out twice for every try.** **Mended by the fix `air_raid_waits`.** It tries the convoys only every twelve hours but leaves its province the hour it arrives - for another of its list, or home where the list has no other - and flies out again at once, so with a base near its water every other sortie finds its hours not yet run and does nothing. `navalmissions.md`, 8.1. *Oversight.* Risk: small.
- ❌ **A patrol tells of the same fleet over and over.** `PATROLTRACK` is news against the fleet held as the hour began, and a patrol lets go of its fleet every hour and must sight it again - so one hour's failed roll makes the next hour's sighting news again, and a patrol beside a fleet it can barely see fills the log with it. And the log line "`$OUR_FLEET$ found $OTHERS$ fleet`" puts the fleet's own name where a country's adjective reads ("found 46th Navy fleet") - the text's, and a mod may mend that alone. `navalmissions.md`, 3.1. *Oversight.* Risk: none.
- ✅ **Ships have no defence.** **Given a meaning by the choice `sea_defence_counts`.** `sea_defence` is read by nothing in the fight, nor is what the hour makes of a ship's defence - the poor screens' penalty among it; only `hull` protects. (`surface_defence`, named here at first, is a wing's figure and no ship's.) `navalcombat.md`, 5. *Dead.* Risk: large.
- ✅ **A sea terrain's `attack` and `defence` do nothing in a battle at sea.** **Given a meaning by the choice `sea_terrain_combat`,** its `defence` with `sea_defence_counts`. The terrain is asked in a land battle alone, so the figures of a sea in `map/terrain.txt`, in a ship's unit file and in a technology's block for a ship type are loaded, shown and read by nothing in the fight; the block's `movement` does count. `navalcombat.md`, 3; `reversing/findings/FINDINGS-combatmods.md`, section 11. *Dead.* Risk: none in Their Finest Hour, which writes none; large for BlackICE, whose every ship has them.
- ✅ **A submarine's surprise is the whole side's.** **Made each submarine's own by the choice `sub_surprise_per_ship`** (a define, `OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP`, for its first day), the user's ask and a mod's choice, no fix: one roll a fleet, until one wins, gives every attacking submarine of the side `NAVAL_COMBAT_SUB_SURPRISE_BONUS`; with the choice each rolls for itself and only the winners have it. `navalcombat.md`, 3. *Design.* Risk: moderate; a wolf pack's first rounds hit less often all at once.
- ❌ **`reduction_modifier` does nothing.** Read once, as a fleet leaves a battle, and thrown away. `navalmissions.md`, 10. *Dead.* Risk: only if brought to life.
- ❌ **The pride gains experience per reinforcement,** before the watering down. `upkeep.md`, 4. *Bug.* Risk: small.
- ❌ **Pride-sunk dissent define unused.** The dialog's 2 is a literal, and `PRIDE_SUNK_DISSENT_IMPACT` is read by nothing. `brigadecard.md`, 6. *Dead.* Risk: none.
- ❌ **A carrier's room counts wings twice** in the reorganise window. `reorganise.md`, 7. *Bug.* Risk: small.
- ❌ **Carried supplies lost in landing.** A unit's days of supplies go into the sea it leaves; a paratrooper's seven days come from the province it last walked out of. `transport.md`, "What looks wrong", 4 and 14. *Bug.* Risk: small.
- ❌ **The invasion mission mixes units and brigades,** and sends every passenger to the flanks while under them. `transport.md`, "What looks wrong", 8. *Bug.* Risk: landings.
- ❌ **One passenger ends the invasion,** by being refused or having nowhere left. `transport.md`, "What looks wrong", 9. *Oversight.* Risk: small.
- ❌ **A sealift sailing for an enemy's coast adds debark to its invasion targets only where it is there already**, as a
  second entry, and not where it is missing - the test the wrong way round. The air body's support over the beach and
  the air bases' choice weigh that list. `moving.md`, 15, *The sailing*. *Bug.* Risk: small; air cover for sealift
  landings.
- ❌ **Boarding is not checked.** The command puts a unit aboard wherever the two are; only the panel limits it. `transport.md`, "What looks wrong", 1 and 13. *Oversight.* Risk: none in normal play.
- ❌ **Loading several units tests the last alone,** and unloading asks nothing of where the fleets are. `transport.md`, "What looks wrong", 11. *Oversight.* Risk: none.

## Air

- ✅ **An air reserve moves its unit to another airfield for nothing.** **Mended by the choice `air_reserve_rebase`.** The reserve makes its province's airfield the unit's base at once and flies it there, and takes nothing off its organisation on arrival, where a change of base to the same airfield halves it - so a reserve is a free change of base. `fleetsandair.md`, 5.1. *Oversight.* Risk: small; a reserve's wings arrive at half their organisation and swap in that way until they recover.
- ✅ **A unit once joined is never reinforced by a reserve again.** A unit another is ordered to join is marked so that a reserve's exchange passes over it, and the order's end sets the mark again where it was meant to clear it; a join-fleet order's end marks its fleet too. Nothing saves the mark, so a load clears it. Here the air reserve passes over a unit only while a join towards it stands. `fleetsandair.md`, 5.1. *Bug.* Risk: small.
- ❌ **An air reserve's top-up never runs, and its message has no type.** Besides swapping wings one for one, the reserve was meant to send wings off as a new unit to join a unit short of them; the two counts by type it needs are each made into a copy that is thrown away, so both are always nought and the step is never reached - the same slip leaves every air order's count by type nought in every save. And the day's exchange posts `REINFORCE_AIR`, which `interface/messagetypes.txt` does not declare, so the player is told through no message type. `fleetsandair.md`, 5.1. *Bug.* Risk: small.
- ✅ **A wing's defence does nothing.** **Mended by the choice `air_defence_counts`.** Neither its defence nor `air_defence` counts. Confirmed: "Yes thats a bug in the original." `aircombat.md`, 8 and 9. *Bug.* Risk: large.
- ❌ **Nothing defends a bombing target.** No air defence, fort or screen protects it. `bombing.md`, 12. *Bug.* Risk: large.
- ❌ **A worn air superiority unit shuttles,** an hour out and an hour home, and can be fought while out. `aircombat.md`, 3 and 9. *Bug.* Risk: small.
- ❌ **A beaten air unit flies out to sea,** to the water with the most ports around it, not to its base. Whether it is so is not known from play. `aircombat.md`, 8 and 9. *Bug.* Risk: small.
- ❌ **A worn unit at its base cannot be attacked.** `aircombat.md`, 7 and 9. *Oversight.* Risk: moderate.
- ❌ **The intercept scores without a war test.** `aircombat.md`, 5 and 9. *Oversight.* Risk: small.
- ❌ **A leaderless bomber almost never picks ships,** so naval and port strikes wear the port and hardly touch the fleet. `bombing.md`, 12. *Oversight.* Risk: moderate.
- ❌ **A fleet in port fires its air attack three times.** `bombing.md`, 12. *Bug.* Risk: moderate.
- ❌ **At sea, bombers are fired at by their own side.** Nobody holds a sea zone, and the friend test then passes every country that is nobody's puppet, so the bombers' own air attack and their friends' ships count towards the fire at them. `bombing.md`, 8. *Bug.* Risk: moderate; bombing at sea gets dearer.
- ❌ **Two units cannot bomb one province's ground.** The second finds nobody to be against and turns home. `bombing.md`, 12. *Oversight.* Risk: moderate.
- ❌ **A wing with no strategic attack still bombs,** one run an hour. `bombing.md`, 12. *Oversight.* Risk: small.
- ❌ **Installation strike bombs radar only.** `bombing.md`, 12. *Unfinished.* Risk: moderate if widened. **Not to be widened: a mission of its own for a building of the player's choice is asked for in its place** (*Asked for*, above).
- ✅ **Interdiction takes the last province of its list** **Mended by the fix `interdiction_target`.** its country sees into, whether anybody is there or not. `bombing.md`, 12. *Oversight.* Risk: small.
- ❌ **An air unit in a battle is sent by a right click with nothing asked** - not its range, not the clouds, not the click's test of the province - while one out of a battle may go only where the orders window allows. So a unit in an air battle can be sent beyond its range. `fleetsandair.md`, 4. *Oversight.* Risk: small; only the player's click.
- ❌ **The air orders' priority is never sent,** though the window shows, steps and remembers it. `fleetsandair.md`, "The air window". *Dead.* Risk: only if honoured.
- ❌ **Transport planes wrecked by a drop,** left at a hundredth of their organisation, on an enemy or not. `transport.md`, "What looks wrong", 15. *Oversight.* Risk: small.
- ❌ **Air supply's accounting.** It counts its load before capping by what lies there, picks the last short province and not the neediest, and delivers whether the target is still a friend's or not. `transport.md`, "What looks wrong", 18. *Oversight.* Risk: small.
- ❌ **A sunk carrier's air groups stay under its fleet** in the order of battle, based on an airfield, and **a fleet merged away leaves its carriers' groups aboard with nobody above them** - the carriers having gone to the other fleet, the groups not. `transport.md`, "What looks wrong", 22. *Oversight.* Risk: small; the panel and the browser show them where they are not.

## Leaders

- ❌ **Later history is ignored.** Nothing after a leader's first rank applies, and a dated `skill` does nothing. `leaders.md`, 1, oddities 2 and 8. *Dead.* Risk: historical data would suddenly apply.
- 🟡 **An order of battle's leader goes on anybody,** another country's or the wrong rank included. `leaders.md`, oddity 1. *Oversight.* Risk: small. **Mended in part**, `oob_leader_ranks`: his own country's land leader takes the unit's rank; another country's still goes on.
- ❌ **One-brigade divisions are given no leader** by the choosing. `leaders.md`, oddity 3. *Oversight.* Risk: small.
- ❌ **`paradrop_mission` never counts** in the choice of a general. `leaders.md`, oddity 4. *Bug.* Risk: negligible. **To be mended by a mod's own file of the choosing's rules, asked for** (*Asked for*, above).
- ❌ **`defence_modifier` suits only units slower than 3,** so militia at exactly 3 miss out. `leaders.md`, oddity 5. *Oversight.* Risk: small. **By the same file, asked for** (*Asked for*, above).
- ❌ **Command reach falls off a cliff,** from half to nothing at exactly twice the radius. `leaders.md`, 8 and oddity 9. *Bug.* Risk: moderate.
- ❌ **An under-ranked leader loses his chain's bonus,** offence, defence and ground traits, while other traits still reach the unit. `leaders.md`, oddity 11. *Oversight.* Risk: moderate. **Narrowed**: with the fix `oob_leader_ranks` a file's leader of the unit's own country has the unit's rank, the choosing asks the exact rank and the leader window offers only whom the unit may take, so the rank is short only for another country's leader a file puts on a unit. What stands is the other half of the same gate: a unit with no leader, or one of no skill, gets none of its chain's offence, defence and ground traits - every division of one brigade, the choosing giving those no leader. The candidate is that the chain's traits reach a unit whatever its own leader.
- ❌ **A tactic's `trait` condition ignores the chain.** `leaders.md`, oddity 13. *Oversight.* Risk: small.
- ✅ **`dissent_impact` works on land only.** **Mended by the fix `trait_dissent_impact`.** `leaders.md`, 10 and oddity 15. *Dead.* Risk: small.
- ✅ **`seawolf` cannot be earned by raiding** (*inferred*). **Mended by the fix `raid_trait_hours`.** `leaders.md`, 11 and oddity 16. *Bug.* Risk: small.
- ✅ **`has_combined_arms = no` holds where `= yes` does.** **Mended by the fix `combined_arms_condition`.** `leaders.md`, oddity 17. *Bug.* Risk: conditions change.
- ❌ **`is_winner` holds for both sides** of a battle broken off. `leaders.md`, oddity 18. *Oversight.* Risk: small.
- ❌ **The portrait bypasses the greyed button** (*inferred*), so a leader can be changed in a battle by clicking his picture. `leaders.md`, 12 and oddity 20. *Bug.* Risk: none.
- ❌ **Other countries' leaders can be changed** from their units' panels. `leaders.md`, 12 and oddity 21. *Oversight.* Risk: none.
- ❌ **Promoting or demoting takes the general off his unit,** and the window's buttons go on acting on him. `leaders.md`, 12 and oddity 23. *Oversight.* Risk: small.
- ❌ **The starting stockpile ignores leaders,** being reckoned before they are chosen. `leaders.md`, 5 and oddity 10. *Oversight.* Risk: start-save checks.
- ✅ **Skill 11's progress bar reads past its table.** **Mended by the fix `shown_figures`.** `unitpanel.md`, 10.5. *Bug.* Risk: none.
- ❌ **"Remove all" closes the window before it is answered.** `leaders.md`, oddity 25. *Oversight.* Risk: none.
- ✅ **A lent unit's leader button is enabled again** by the routine that disables it. The normal engine already greys it, by choice. `compatibility.md`, entry 23. *Bug.* Risk: none.

## Diplomacy and war

- ❌ **Land in no area is handed over unevenly.** An owned province of one level of infrastructure or none goes to the enemy around it every hour with no unit near: beside an area to the last enemy neighbour, a neutral beside it passed over; with no area beside it, a neutral holding the first neighbour keeps it where it is. And what that rule keeps where no area is beside it, it keeps for good, no army being able to take it: two enemies around it, or a friend's land in no area beside it. **Not mended.** A mod's choice, `stranded_land_blocks` (*What is built*), hands those two over once a week, as blocks, and is a rule of ours for it and no fix: the neutral passed over and the neutral holding the first neighbour stand with it as without. `war.md`, 11 and oddity 29. *Oversight.* Risk: small; fronts in the desert, the Arctic and on islands.
- ✅ **The rebels keep land in no area for good.** **Mended by the fix `rebels_leave_stranded_land`**, on the user's word. The hourly rule hands them a province of one level of infrastructure or none beside a rising, and takes it from nobody where its holder is the rebels, so it stays theirs after the rising is beaten; no unit can enter it. `war.md`, 11 and oddity 29. *Oversight*, or against a neutral being given it (the reason is not in the executable). Risk: small.
- ❌ **Casus belli made in play do nothing.** **Kept, by the user's word: the two effects take a tag and no type, and no file of the base game or BlackICE uses them.** Each is of the null type, and the condition answers by the types' `is_valid`. `war.md`, 9 and oddity 6. *Dead.* Risk: war goals.
- ❌ **Casus belli fields unused:** `months`, `truce_months`, `peace_cost_factor`, `penalty_factor`, `prerequisites`, `is_valid_join`, `mutual`, `war_name` and others. `war.md`, 2. *Dead.* Risk: only if brought to life.
- ❌ **`call_ally` is read and does nothing.** **Kept, by the user's word - "a leftover from EU3".** `war.md`, 9. *Dead.* Risk: small.
- ❌ **A widened war is second-class:** no threat, name or limited flag, while the relation hit and influence are still paid. `war.md`, oddity 1. *Oversight.* Risk: small.
- ❌ **Guarantors cannot be asked as allies.** `war.md`, oddity 2. *Oversight.* Risk: small.
- ❌ **A call with `value` unset is accepted for the player** without asking. `war.md`, oddity 4. *Bug.* Risk: none.
- ❌ **A truce counts from the last change of membership,** not a war's end. `war.md`, oddity 7. *Oversight.* Risk: small.
- ❌ **A faction leader joining as defender never leads.** `war.md`, oddity 9. *Oversight.* Risk: small.
- ❌ **A war can outlive its other side,** and `PEACEACCEPT` reaches a player who took no part. `war.md`, oddity 15; see `moving.md`. *Bug.* Risk: AI and war state.
- ❌ **`PEACESELF` and `PEACEDECLINE` mislead.** The first says "negotiating for themselves" and the whole war ends either way; the second's log line is about debt. `war.md`, oddities 16 and 17. *Display.* Risk: none.
- ❌ **Only the first attacker returns land at the peace.** `war.md`, oddity 13. *Oversight.* Risk: small.
- ❌ **A `handles_peace` goal runs everything anyway,** and the country fights on. `war.md`, oddity 23. *Bug.* Risk: moderate.
- ❌ **Annexed land goes to any occupier,** an ally of the annexed included; threat falls by a flat 9999; nothing marks the country dead. `war.md`, oddity 24. *Oversight.* Risk: moderate.
- ❌ **`surrender_inherit` hands control out oddly:** the annexer owns land its enemy holds, the holder is read off areas' first provinces mid-walk so control spreads from one area to the next, a fleet at sea goes to the first candidate wherever it is, and a unit going over leaves its subordinates behind and keeps a dead country's leader. `war.md`, 13 and oddity 30. *Oversight.* Risk: small; BlackICE's eleven uses.
- ❌ **Making an ally a puppet doubles the alliance.** The puppet command makes a second alliance where the two are already allied; the old one stays in the save and comes back on a load. **Not built, by the user's word ("Document only")**: here the standing alliance is the only one. `politics.md`, 11.1. *Bug.* Risk: none - only script or a run of peaces leaves an ally landless.
- ❌ **A puppet follows its faction leader, not its overlord;** with no faction it joins no wars. `war.md`, oddity 25. *Oversight.* Risk: moderate.
- ❌ **Surrender progress counts only owned cores.** One owning none is never near surrender. `war.md`, oddity 19. *Oversight.* Risk: large.
- ❌ **Dissolving an alliance costs an unlisted -30** of relation. `agreements.md`, oddity 2. *Oversight.* Risk: small.
- ❌ **Guarantees cannot be revoked by button.** `agreements.md`, oddities 3 and 5. *Unfinished.* Risk: small.
- ❌ **Guarantees end after twenty years** whatever their history says. `agreements.md`, oddity 9. *Oversight.* Risk: small.
- ❌ **Withdrawn access ends both ways,** and `MILACC_CANCEL_RELATION_CHANGE` is read by nothing. `agreements.md`, oddity 4. *Bug.* Risk: small.
- ❌ **Two tests disagree for alliance and embargo:** what greys a button and what decides an offer. `agreements.md`, oddity 6. *Oversight.* Risk: none.
- ❌ **"Unlikely" means never.** A chance of 10 to 30 reads "Unlikely" and is always declined. `agreements.md`, oddity 7. *Display.* Risk: none.
- ❌ **A proposal made while a diplomat travels is lost without a word.** The post throws it away, but the tests the AI's scripts ask before posting - a call to arms', a guarantee's, an influence's, a trade's - do not look for a diplomat, so the AI makes it, posts it and never learns it went nowhere: in July 1941 Germany calls Italy into its war on Mongolia every few days and Italy comes only once an earlier offer's diplomat has arrived. `agreements.md`, 1. *Oversight.* Risk: moderate - when the AI's allies come into its wars.
- ❌ **Nothing warns.** A warning is a kind of pact that only a save can hold: nothing makes one, it does nothing and never ends, and the call to arms' `CW_WARNWARN2` line reads a list of countries that warned the caller which nothing fills. `agreements.md`, 12. *Unfinished.* Risk: none - an enhanced game could give a country a way to warn another and the dialog its line.
- ❌ **The null faction's progress overflows.** `factions.md`, 7 and oddity 10. *Bug.* Risk: none.
- ❌ **The join dialog prints the alliance's costs.** The faction's action charges nothing. `factions.md`, oddity 1. *Display.* Risk: none.
- ✅ **Debt is repaid for ever.** **Mended by the fix `debt_repaid`.** It is never lowered, and one under 18.250 is never repaid. `aid.md`, 1 and 5. *Bug.* Risk: moderate.
- ✅ **Revoking debt charges the debtor,** and the message names the wrong party. **Mended by the fix `debt_revoke_cost`.** `aid.md`, 5. *Bug.* Risk: small.
- ✅ **The lend-lease cap is enforced by nothing;** over it the receiver gets nothing that day. **Mended by the fix `lend_lease_partial`.** `aid.md`, 5. *Oversight.* Risk: small.
- ❌ **Sharing theories collapses wholesale.** A new sharer of one theory ends every theory the old one gave. `aid.md`, 5. *Oversight.* Risk: small.
- ❌ **A Retrieve's date disagrees with its delay.** `expeditions.md`, 1. *Display.* Risk: none.
- ❌ **An empty expedition offer.** Clearing a fleet's box leaves Accept up, posting nothing useful. `expeditions.md`, 1. *Bug.* Risk: none.
- ❌ **A new game's history threat is resisted only by the countries set up before the one spreading it** (or mobilised by the history's wars): a later country's ministers' `threat_resistance` is not in its modifier yet. `diplomacy.md`, 5.3. *Ordering artefact.* Risk: small - every later start's threat and effective neutrality.
- ❌ **A later bookmark's history wars are stamped at the defines' start date**, `last_war` and mobilisation alike, as the lobby replays them with its clock there; so no country at war at a later start has its mobilisation bonus. `war.md`, 4. *Oversight.* Risk: small.
- ✅ **Taking back an allied objective strikes the asked country's record the wrong way round.** **Mended by the fix `allied_objective_withdraw`.** While others are still in it, losing their askings on that side, and not once it is empty, which then lingers in the asked player's outliner, alert 15 and map marker until a load - the save keeps no empty record, so a loaded game parts from one played on there. `provinceview.md`, 6. *Bug.* Risk: small - the AI's priority provinces.

## Politics and espionage

- ❌ **No province ever defects.** The original's choice was compiled to an empty loop. `rebels.md`, 12. *Dead.* Risk: rebel outcomes.
- ❌ **Rebels make no demands.** `can_enforce_trigger` and `demands_enforced_effect` are never asked. `rebels.md`, 13. *Unfinished.* Risk: new system.
- ❌ **Risings all but never fire,** a one in 365 on top of the risk's own draw. `rebels.md`, 3. *Oversight.* Risk: large.
- ❌ **Revolt risk never decays** once the war ends. `revolt.md`, "What looks wrong". *Oversight.* Risk: moderate.
- ❌ **Suppression counts a province's own units twice** and reaches two edges, across the sea too. `revolt.md`, "What looks wrong". *Bug.* Risk: moderate.
- ❌ **Winning partisans hand land straight back.** `rebels.md`, "What looks wrong". *Oversight.* Risk: small.
- ❌ **Underground figures unused:** `UNDERGROUND_PARTISAN_STRENGTH` and `local_underground`. `undergrounds.md`, 1. *Dead.* Risk: none.
- ❌ **Organized Revolt uses a different threshold** from the day and the buttons. `undergrounds.md`, "What looks wrong". *Oversight.* Risk: small.
- ✅ **Occupation policy is barely checked,** **Mended by the fix `occupation_policy_checked`.** and outlives the war and the peace. `occupation.md`, "What looks wrong". *Oversight.* Risk: small.
- ❌ **A new game's laws read `enemy_ic_ratio` as false while any enemy is set up later** - its IC not worked out yet - so a country at war at a later start stops short of `service_by_requirement` and `total_economic_mobilisation` by where it stands in the countries' order. `politics.md`, 13. *Ordering artefact.* Risk: moderate - every later start's laws, and its units with them.
- ❌ **Spy bands short-change countries.** The cursor never wraps within a day, and a presence in a country that does not exist thins everyone else's share. `espionage.md`, "What looks wrong". *Bug.* Risk: moderate.
- ❌ **Missions at home run every mission,** and threat raised at home is everybody's threat from the country itself. `espionage.md`, "What looks wrong". *Oversight.* Risk: moderate.
- ❌ **`espionage_bonus` helps the wrong way.** The target's bonus lowers the chance of catching spies, its own at home included. `espionage.md`, "What looks wrong". *Bug.* Risk: moderate.
- ❌ **Foreign counter-espionage catches the target's own spies at home.** `espionage.md`, "What looks wrong". *Bug.* Risk: small.
- ❌ **`modify_spies` adds a count it never read,** and `has_hostile_spy_mission` compares with a figure nothing sets. `espionage.md`, 13. *Bug.* Risk: only scripts using them.
- ✅ **Minister intelligence effects do nothing:** **Mended by the choice `minister_intel`.** `peace_offmap_intel` and `offmap_political_intel`. `intelligence.md`, 1. *Dead.* Risk: small.
- ❌ **Radar stays with the old holder after a plain change of hands,** a radar bombed below a whole level stops seeing while one built to the same level sees, and the far radar ring is never reached. `intelligence.md`, 4 and "What looks wrong"; `modifiers.md`, 3, step 13. *Bug.* Risk: small.
- ❌ **A port's blockade is worked out only when its controller is set.** A fleet sailing in or out tells it nothing, so a port that never changes hands is never blockaded, and one taken while the enemy lay off it stays blockaded until it changes hands again; `blockaded`, `is_blockaded` and `blockade` all read that. `modifiers.md`, 3, step 8. *Oversight.* Risk: moderate; mods that fill `blockaded` would start to bite.
- ❌ **A country's rebuild asks whether a province is blockaded and does nothing with the answer.** In its walk of the provinces it controls, at war, it tests each owned province of its capital's area for a blockade and fetches the capital twice, and nothing follows. `modifiers.md`, 4, step 7. *Dead.* Risk: none.
- ❌ **A country's own modifier that nothing fills** is added to it in every rebuild, between neutrality's and its event modifiers. `modifiers.md`, 4. *Dead.* Risk: none.
- ❌ **The law dialog's Ok checks nothing.** `politics.md`, 11. *Oversight.* Risk: small; whether the command refuses was not confirmed.
- ✅ **A minister's second type for the same post is dropped without a word**: **Reported for every game - 74 lines of the base game; the first type stands.** the first his block gives is the one he is, and 71 of the base game's lines that give a post again give it another type. `politics.md`, 7. *Oversight.* Risk: small - the base game's own ministers would change; report the line instead.

## Economy and production

- ❌ **A finished production line uses up a name.** As each unit is delivered the line is named for its next one, and the last delivery does it too without asking whether anything is left: a ship or wing line that ends takes the next name of its type's list and moves the list on past it, a division's a numbered brigade name. Nothing gives the name back. `buildqueue.md`, 6. *Bug.* Risk: small - unit names only.
- ❌ **The strategic warfare records count attrition by two different tests.** The player's own brigade's loss counts only where the province it stands in is held by another than its owner; a foreign brigade's loss in the player's province counts whoever holds it, so an enemy's army wearing down in ground it has taken from him still counts on its record. `strategicwarfare.md`, 3; `upkeep.md`, 3a. *Oversight.* Risk: none to the simulation; the records' figures.

- ❌ **The null technology charges budget for nothing.** `notech` costs 125 and takes 1250 of a new game's head start. `research.md`, 9. *Bug.* Risk: start-save checks.
- ✅ **A unit figure of more than three decimals is read ten times or more too large.** **Mended by the fix `unit_figure_decimals`.** The unit loader reads every digit after the point as one number of thousandths and pads only where there are fewer than three, so `build_cost_ic = 0.3375` - BlackICE's division-size technologies - is 3.375, and `0.0025` would be 0.025; the loader of modifiers and the rest cut to three as written. Built as the original's (`units.md`, 2). *Bug.* Risk: none in Their Finest Hour, which writes no such figure; three lines of BlackICE.
- ❌ **Building orders are barely checked,** and a new line's size is never capped. `buildinglines.md`, "What looks wrong". *Oversight.* Risk: small.
- ❌ **A line's price ignores its size,** and an order joining a line is not priced again. `buildinglines.md`, "What looks wrong". *Oversight.* Risk: moderate.
- ✅ **A queued line keeps an old price.** **Mended by the fix `queue_prices_current`.** A line is priced again only when something of the queue is finished, for a series' next unit, at a new game or on a change of law, so a queue that finishes nothing pays and counts months-old prices - a practical's decay reaching it late, a technology or a minister's efficiency not at all. `buildqueue.md`, 2. *Oversight.* Risk: small - the need and the days follow the country day by day.
- ✅ **The daily sliders miss what later countries trade.** **Mended by the fix `sliders_after_trade`** for a player's slider automation; the AI's countries keep it. A country's shares are weighed at the end of its own turn, and a route is exchanged in its `from`'s turn, so supplies later countries buy of it that midnight are not in the need the script is handed, though the screen shows them. `ministers.md`, 5. *Oversight.* Risk: small - a played country's six shares; mended for the AI it would change every game.
- ❌ **The escort rule is enforced by a button only.** `convoylines.md`, "What looks wrong", 1 and 2. *Oversight.* Risk: small.
- ❌ **A trade's cancel cost is shown and never charged.** `trade.md`, 15. *Display.* Risk: small if charged.
- ❌ **A route with no convoy is accepted and dies the next day.** `trade.md`, 3 and 15. *Oversight.* Risk: small.
- ❌ **Trade runs only in the `from` country's day.** One owning no province never trades. `trade.md`, 15. *Oversight.* Risk: small.
- ❌ **A seller is paid money nobody gave.** `trade.md`, 15. *Bug.* Risk: small.
- ❌ **Britain and France trade over land.** Two countries on one continent need no convoy, whatever lies between. `trade.md`, 15. *Oversight.* Risk: moderate.
- ❌ **Depot step 4 is nearly dead,** and may name a province that is not that area's depot. `supply.md`, 5. *Bug.* Risk: breaks the exact match with saves.
- ❌ **Fuel and supplies use different days,** and a share cut by one province's room stays cut for those after. `supply.md`, 12. *Bug.* Risk: large against saves.
- ❌ **A unit on ground that draws on nothing pays the null country for what it draws.** The depot of such ground is province 0, held by the null country, which the friend test takes for a friend of every country with no overlord, both ids being nought: so the unit's country pays as on a friend's depot, up to a quarter over, out of its stockpile into nowhere, booked as traded away and so in its supply need. A puppet pays nothing. BlackICE's Shanxi spends its whole stockpile so in a new game's two days. `supply.md`, 13; `reversing/findings/FINDINGS-supplypass.md`, section 4. *Bug.* Risk: small; a country's units cut off from any depot.
- ❌ **A road asked for more than it can pass empties the stockpile into the provinces.** A province asked for more than a nearer one can pass throws the difference back on the asker - once for it and once more for each nearer province after it - who asks it all again of the next; and every province keeps what was asked of it. So in a long war behind a narrow road the demand swells on its way in, the provinces beside the capital take it all, and the stockpile ends up lying in them: the original's own Japan had 112,729 supplies in its provinces and 527 in its stockpile in May 1940, and Germany here goes from 29,674 to 1,996 in three weeks from the 1941.12.11 bookmark. Nothing is lost, but whatever is paid out of the stockpile goes short. Taking a negative share as nought mends most of it: tried so, Germany ends 1941 with 22,826 in its stockpile where the rule leaves 1,996, and Berlin is asked about 900 a day with no day of 8,000. `supply.md`, 12.1; `reversing/findings/FINDINGS-supplypass.md`, section 3. *Bug.* Risk: large against saves of a long war; none at a start.
- ❌ **An idle harbour adds to the supply need.** The day's carriage added to what a country's units asked for counts a held province with a unit in it - and also one with a naval base and no supplies through it today, though nothing there asks for any. `supply.md`, 11; `reversing/findings/FINDINGS-laterstart.md`, section 18. *Oversight*, likely. Risk: the AI's supply share, which reads the need.
- ❌ **A new game in Arcade gives no free transports.** The filling before the first hour is one pass in the Arcade game mode, and the look at each country's convoys, its free transports - one for every two of its base IC - and the sharing out all sit on the filling's second pass, which then never comes - the original's own new game in Arcade has Germany at 0 where a Normal start gives 72. `supply.md`, 19; `convoys.md`, 11. *Oversight.* Risk: breaks the exact match with the original's Arcade start, which `startfigures` holds.
- ❌ **In Arcade what a unit brings is lost.** A unit marching still moves its days of supplies and fuel into the province it enters, and one landed or dropped takes them out of the stockpile - into a province's pool, which no unit draws on and nothing carries home in Arcade. `supply.md`, 19. *Oversight.* Risk: moderate; an Arcade stockpile would last longer.
- ❌ **In Arcade the supply need still carries the network's carriage,** the hops times the loss of every held province with a unit in it, though nothing is carried. `supply.md`, 19. *Oversight.* Risk: the AI's supply share, which reads the need.
- ❌ **In Arcade a country's fuel usage counts every unit as moving,** and a rebuild of who stands where in the middle of a day sets its usage of the other goods to nothing until midnight. `supply.md`, 19. *Display*, and the AI's fuel balance. Risk: small.
- ❌ **Exile manpower replaces the whole sum,** where adding may be meant; not settled. `manpower.md`. *Bug.* Risk: small.
- ❌ **A later start counts a country's months at war from the war's first day, not its own.** The Soviet Union, joining World War II at 1941.6.22, starts 21 months war-weary, with 40 days of stockpile and 0.352 of its most manpower gone. `manpower.md`, 4; `stockpile.md`, 2; `reversing/findings/FINDINGS-laterstart.md`, section 5. *Oversight.* Risk: large against the later start saves.
- ❌ **A new game weighs an occupier's most manpower by the order the countries are declared in.** Land held of a country set up later counts by that country's history law, of one set up earlier by its law brought forward: Japan's 130 Chinese provinces give it nothing at 1941.6.22. `manpower.md`, 4. *Oversight.* Risk: large against the later start saves.
- ❌ **An exile's days of stockpile go to its host's capital,** never to its own pool, and a seat moved afterwards leaves them behind: London holds seven exiles' at 1941.6.22, Amsterdam the Netherlands'. `stockpile.md`, 2. *Oversight.* Risk: large against the later start saves.
- ❌ **An exile hands its day's supplies and fuel to whoever holds its seat, an enemy too.** The hand-over comes in its day before the hour that would move its government to its faction leader's seat, so an exile whose seat has just fallen feeds the enemy holding it for a day. `war.md`, 14; `reversing/findings/FINDINGS-surrender.md`, C.8. *Oversight.* Risk: small.
- ❌ **The goods of a country that does not exist go to whoever holds its capital.** Everything lying in cut-off land is moved to its block's largest harbour each day, and a province's pool is also the stockpile of any country whose capital it is - so a country gone from the map ships its goods to the holder of its old capital. Kept by decision, the save bearing it out. `convoys.md`, 8. *Oversight.* Risk: moderate against saves.
- ❌ **What a country that does not exist made at home grows without end.** Its day's money and supplies are added to the pool and only a country owning land or in exile has it cleared, so its ledger - the Lua's `GetDailyIncome` and `GetDailyBalance`, the save's `home` - shows every day's since it last existed as one day's income; its stockpile gets each day's once. `resources.md`, 3. *Oversight.* Risk: none to the stockpile; breaks the save's `home` for those countries.
- ✅ **A province's yield of fuel reads its holder's `global_money`, and of money its `global_fuel`.** **Mended by the fix `yield_modifiers`.** The table of a good's country modifier a province's yield is scaled by has the two the wrong way round, where the province's own table has them right. No province yields either today, so nothing shows it. `resources.md`, 3; `reversing/findings/FINDINGS-supplyconvoys.md`, section 8. *Bug.* Risk: none until a mod gives a province fuel or money to yield.
- ❌ **A change of law leaves the production slider's need at the queue's old prices.** The change prices every line again and counts nothing, so the need stays as last counted until the next midnight or the next order - a new game's first screen shows Germany 13.984 at 1936 where its queue then costs 16.159, the install's Lua having changed its laws after the two days. `buildqueue.md`, 4; `reversing/findings/FINDINGS-production.md`. *Oversight.* Risk: small; the AI's production script reads the need.
- ❌ **A strategic resource once had is kept after its province is lost** - at the best level it ever reached, for as long as the game runs - and **a load forgets it**, so whether a country still has the resource depends on whether a save was loaded since. `modifiers.md`, 6; `reversing/findings/FINDINGS-countrymodifier.md`, section 7. *Oversight.* Risk: moderate; a level would have to be made again each day from nothing.
- ✅ **A minister's technology decay does nothing.** *Done in the enhanced mode: the fix `minister_tech_decay` adds the sitting ministers' `decay` to the technologies' (`CResearch.DecayModifier`).* The rebuild of a country's modifier adds every sitting minister's `decay` to each category and then stores the technologies' figure over it, so 24 minister types' decay is thrown away. BlackICE's DLL mends it with `fixMinisterTechDecay`. `research.md`, 6; `reversing/findings/FINDINGS-bicelibsites.md`, section 4. *Bug.* Risk: every country's abilities, and the saves of an executable carrying the patch on disk, which agree with it (`research.md`, 8).
- ❌ **A lend-lease share with nobody to give to wastes its IC.** Only the open production screen puts the slider back to nought; a player who never opens it - for a week, in a reference 1936 game, at 15.5% - loses that IC, and nothing passes it to the other shares. `sliders.md`, 2; `reversing/findings/FINDINGS-lendleaseslider.md`. *Oversight.* Risk: small; the AI's script already zeroes its own.

## AI

- ❌ **A country the AI runs asks for aircraft and for nothing else.** The full force planner - land brigades by the
  ground, paratroops and marines, transports, submarines, a surface fleet answering the fleets sighted - is the arm
  taken for a country a person plays, for the theatres handed to the AI; a country the AI runs takes the other arm,
  which works out aircraft alone. So what its theatres are short of (`CAI:GetTheatreSubUnitNeedCounts()`) holds
  nought for every brigade and ship, and a production script that reads it - BlackICE's is to, mapping each kind to
  its own types and sharing the need out itself (the user) - has aircraft to go by and nothing more.
  **Put off by the user: "we will not do that now."** A fix would give the AI's countries the full
  planner; it is a piece of work and no switch, the planner leaning on figures only a played country's invasions and
  sealift fill today (`mechanics/agents.md`, sections 9 and 9.1; `mechanics/ministers.md`, section 4). *Design* of
  the original's, where the script builds by ratios of its own. Risk: what every AI country builds, once a script
  follows the needs.
- ❌ **A sea order to a small island can wait months.** Seen in the runs for `garrisons_by_sea`'s correction
  (BlackICE's Pacific): the original's sealift serves its queue one pair at a time, so a division bound
  for a small island in the Pacific may stand at its port for months before a transport takes it. Told to the user
  and not asked for; nothing is measured beyond those runs. *Design* of the original's, or an *oversight*.
  Risk: when every AI's garrisons and landings arrive.
- ❌ **The Allies' brake on invading a great power's capital area is written for the base game by name.** The country
  tagged ENG is kept out of the area of province 812 while the country tagged GER holds it; the faction is the one
  keyed `allies`, Japan is let off by its tag; and what opens a braked area, besides a neighbour's war, is having the
  use of the unit type keyed `assault_ship` and no other. A mod whose landing ships go by another key - BlackICE has
  `landing_craft` and no `assault_ship` - can never open it that way, and one with another map keeps a brake on
  whatever its province 812 is. `mechanics/moving.md`, section 16, *May invade*. *Oversight*, for a mod. Risk: the Allied AI's
  invasions of Italy and Germany; a fix would have the mod name the type, the province and the tags.
- ❌ **The AI gathers a transport fleet that cannot reach the port before one that can.** Its gathering of transports
  for a theatre's sealift scores a fleet by its distance by sea to the port, and the distance between places with no
  way between them is nought, so a squadron in a closed sea scores as though it lay in the port and is taken first, to
  sit where it cannot sail. `mechanics/agents.md`, section 10.4. *Oversight.* Risk: small; a fix would pass over a fleet
  with no way, as ours did at first.
- ✅ **A tactical bomber is handed between two theatres every day, and rebased each time.** **Mended by the fix
  `bombers_settle`** (*What is built*, above). The daily distribution of
  air units takes a unit holding a tactical bomber to a theatre facing a war candidate from one that is not, and takes
  it back by the plans' wants the next day where the candidate's theatre wants none - each move asking nothing of the
  other - and each change of theatre is a change of base. The land of a rising counts as a war's, so a rising in
  France has its bombers flying between Paris and Besançon, or France and Dakar, every day it stands (found in play;
  `mechanics/agents.md`, section 10.3). *Oversight*: both moves read and seen in the running game, and the
  user sees the same turn-about in the original. Risk: where a country's bombers are based in peacetime and before a war; a fix
  would keep the war-candidate move from taking a unit the gain would give back, or the gain from taking one from a
  war candidate's theatre - the first is built, the second would leave every French bomber at Dakar for a rising in
  Guadeloupe.
- ❌ **A transport group is handed between two theatres every day.** The same daily distribution pulls every unit
  holding a transport plane or a paratrooper brigade to the theatre of the capital, with no tally and asking no
  want, and the gain takes it away again by the plans' wants where another theatre wants transports. Seen beside
  `bombers_settle`'s runs (2026-12-14): BlackICE from 1936, headless, forty days - Germany's KGr.zbV 1 and Die
  Fliegerstaffel des Führers, Britain's RAF Transport Groups, the Soviet Union's transport regiments and the United
  States' 1st Transport Group change theatre every one of the forty days, with the fix and without
  (`mechanics/agents.md`, section 10.3). *Oversight*, by the same reading as the bombers', and not watched in the
  original. Risk: where transports are based, and what a paradrop finds at hand; a fix would ask the gain not to take
  from the capital's theatre what its pull would bring back. Not asked for.
- ✅ **The recall and the sealift send one unit to two ports, turn about, and it reaches neither.** **Mended by the fix
  `recall_spares_shipped`** (*What is built*, above). A division standing in a friend's land the AI may not
  widen its fronts into is stranded to the daily recall, which, with no way home by land, sends it to its area's
  nearest port; the same division, holding a sealift target in its plan's embark area, is marched once a day to the
  embark port - for troops inland the first port in the area's own order, every port being as far by sea from a
  province with no coast - and one in an invasion's land force is sent to its port every hour. The recall asks about a
  sealift target only of a trespasser, so each order replaces the other's way, and where the two ways leave by
  different provinces what was walked is lost each time: a unit more than a day's march short of both next provinces
  never leaves. The plan's pair stands while anyone listed for its debark is in embark's area, so the theatre's troops
  bound elsewhere wait as long. `mechanics/moving.md`, sections 13, 15 and 18. *Oversight*: both rules read on the
  listing, the standstill seen here and not on the original's running game. Risk: where the AI's troops abroad go.
- ❌ **A withdrawing plan shares its line by weights on another scale.** At the Withdraw stance the line is shared over the
  hold positions, each 100 or 50, but divided by the sum of the area's scores, which the hold positions do not make - so
  the shares add to some other figure than the line, and the carry or the cut makes up the difference. A plan the AI
  runs never withdraws; a headquarters a player hands to the AI at Withdraw does. `mechanics/moving.md`, section 3.1.
  *Oversight.* Risk: small; a fix would divide by the hold positions' own sum.
- ❌ **An AI's fall-back from a losing defence moves its allies' units, a player's too.** Its loop over the defending side
  asks no owner, so a country's AI pulls every free land defender of the battle out - another AI's, and a human
  player's who stands beside it, with no word to him. `mechanics/moving.md`, section 8. *Oversight.* Risk: small; a fix
  would ask the owner, as every other step of the AI's land block does.
- ✅ **The AI's air merge joins what its split takes apart.** **Mended by the fix `air_regroup_agrees`.** The
  merge's caps know the original's eight air types alone and the split's last rule every other, so a mod's own type -
  BlackICE's `light_bomber`, its `Flying_boat` - is joined to a group of strategic bombers, interceptors or CAS and
  split from it the hour after, for the whole game. `mechanics/agents.md`, section 5.3. *Oversight*, which the
  original's own eight types never meet. Risk: none seen; fewer orders, and air units that keep their names and leaders.
- ❌ **A dropped headquarters costs officers or not by which routine drops it.** The AI's disband of a headquarters it has no use for keeps the country's officers, as every disband does; the headquarters of a theatre its rebuild of theatres leaves over goes through the end-of-hour removal, which takes them. `units.md`, 9. *Oversight.* Risk: small.
- ❌ **The AI loses multi-level research** from its queue the moment a level finishes. `ministers.md`, 9. *Bug.* Risk: AI research.
- ❌ **The lend-lease figure given to the script is always 0.** `ministers.md`, 9. *Bug.* Risk: AI lend-lease.
- ❌ **A finished carrier air group placed after anything else that day looks at the first fleet alone.** The placing's flag
  of a posting is never cleared between deployments, so the walk for a fleet with an empty carrier stops at the first
  fleet once anything has been posted; a group with no empty carrier is never put on an airfield either, and may wait for
  ever. `ministers.md`, 6. *Bug.* Risk: AI carriers.
- ❌ **`GetRandomUnderGroundTarget` is a fixed pick.** `ministers.md`, 9. *Bug.* Risk: small.
- ❌ **The foreign minister's targets never come off.** `foreignminister.md`, 11. *Oversight.* Risk: AI diplomacy.
- ❌ **An agent with no unit ends the stance pass** for the hour. `agents.md`, 11. *Bug.* Risk: AI land.
- ❌ **A submarine in a mixed fleet always ends alone.** `agents.md`, 11. *Bug.* Risk: AI fleets.
- ✅ **The AI makes an empty fleet for a ship that may not be moved.** **Mended by the fix `unbuildable_ships_transfer`.** Its
  split does not ask what the move will refuse, a type that is not buildable or a fleet on loan, so the new fleet stays
  empty, is disbanded and is made again at the next pass. `agents.md`, 11.
  *Oversight.* Risk: small; ships that are not buildable are moved, and unit numbers and names after differ.
- ✅ **A division over 1000 from a theatre's fronts can never be sent there.** **Mended by the fix `balance_any_distance`.** The distance's first best is set against a square, so it caps at 1000, and a capped candidate scores nothing; a theatre with no fronts gets no one. `agents.md`, 10.2. *Bug.* Risk: AI land, where every overseas garrison stays short.
- ✅ **A rising is answered only at the moment it takes a province.** **Mended by the fix `rebels_answered_daily`.** Units busy then are never sent again and an empty rebel province wants nobody, so a rising can stand for good beside idle divisions. `moving.md`, 7.7. *Oversight.* Risk: AI land, revolts.
- ✅ **A unit no transport could lift is listed for the sea for good, and keeps its theatre's transports from every other.** **Mended by the fix `sealift_liftable`.** BlackICE's garrison detachment weighs 9020 against a transport ship's 120. `moving.md`, 15. *Oversight.* Risk: AI land and fleets, overseas theatres.
- ✅ **A rising frees a country of itself and starts a revolutionary war.** **Mended by the choice `no_rebel_independence`**, by the user's word: it makes no sense for the period. `rebels.md`, 12. *Design.* Risk: revolts; a mod counting on independence by rising alone.
- ❌ **Any AI unit on the land of a country with no faction is lent to it, where its own country has none either.** The test is one shared "no faction". `agents.md`, 10.5. *Oversight.* Risk: AI land; the USA's division in the Philippines goes this way on the first day.
- ✅ **A garrison is rated higher the weaker it is.** **Mended by the fix `garrison_rating`.** `moving.md`, 18. *Bug.* Risk: AI land.
- ❌ **The line's pull can pick the same division twice and leave a position short.** It counts its picks on a count of its own, and nothing refuses a division it has already sent to the position, so a second pick of it books it off the position and back on, orders the move again and uses up the pick: Smolensk HQ's 2390 wanted four on 16 July 1941 and got three. `moving.md`, 7.3, step 7; `reversing/findings/FINDINGS-liveread.md`, section 110. *Bug.* Risk: AI land; the fix is to pass over a division already bound for the position.
- ✅ **The order of battle is no matter to where the AI places divisions.** The line, the reserve and the transfers between
  theatres each pick single divisions and never ask who commands them, so a corps' divisions stand hundreds of kilometres
  apart within months of a new game (`savecheck.md`, `cohesion`, has the figures). **Mended by the choice `front_sectors`** (`mechanics/sectors.md`): each army group,
  army and corps is given a stretch of its theatre's front, and its divisions go to the places near it first; how many
  divisions a province wants stays as it is. **Decided by the user**: divisions are
  brought to their corps rather than put under a nearer one, a corps being sticky and not locked. `moving.md`, 7.3 and 7.5; `agents.md`, 4.2 and 10.2.
- ✅ **An area across the sea is shipped its own need, not what its line wants.** **Mended by the choice `sealift_line_need`** (*What is built*, above): the line ships what it cannot walk, and an area's sealift need is at least what its positions want. From 1 September 1939 Germany's AI pulled ten divisions to East Prussia by sea on the 4th, where the harbours' 60 supplies a day were then spoken for - seventeen before the cap - none released as surplus, and the area held 17, 14 and 16 on the 4th, 6th and 8th, against 9, 5 and 7 without the fix, until the corridor fell on the 9th; without it none was sent. On the user's Ireland saves the first build's faults were seen and mended the same day: divisions given their positions' own provinces held a handful of targets and stood at Kiel beside the transports, the plan carrying only those bound for its one debark; the sealift released the line's divisions as surplus and the line sent others; a division landed in Konigsberg was shipped back west. Since, on the save of 1 November 1936, every division bound for East Prussia shares Braunsberg as its target, marches to Stettin and is carried: seven landed in thirty days, three more aboard waiting for four on the march as the original's sailing rule has it, and none released. The sealift fills each area of a theatre up to that area's division need (`agents.md`, 7.5 - its objectives and its fronts' score, with floors and caps), while the line shares the theatre's line divisions over every position of the area of operations by score, and sends or pulls only a division that can reach a position by land. So the positions of an area cut off by land want more than the sealift will ship, and stay short. Germany's East Prussia behind the Polish corridor: in a BlackICE game the area of Cranz needed 10 and had 10 while its fronts were short more than 20, and the user's test game in the original with BlackICE showed the same; seen in the AI debugger (`aidebug.md`). `moving.md`, sections 7.3 and 15. *Oversight.* Risk: AI land wherever a theatre's area is cut off by land; a fix would let an area's sealift need be no less than what its positions want.
- ✅ **What one country's AI sees of an ally's orders depends on thread timing.** The countries' passes run side by side and a unit's destination is written the moment it is sent, so a line counting an ally's divisions sees that hour's orders or not as the threads fall; two runs of one save can differ by it. Ours reads an ally as the hour began, which both July 1941 recordings agree with, but Germany - first on the main thread - as its orders stand, which the recordings agree with too. `moving.md`, 7.3, step 3; `reversing/findings/FINDINGS-liveread.md`, sections 111 and 143. *Bug.* Risk: none for the normal engine, which is already deterministic; an enhanced engine could keep ours on purpose.
- ✅ **The countries' unit AI passes could run side by side, as the original's do, and stay deterministic.** **Built, for every game** (`agents.md`, section 12). Chosen
  as the way to do it, to be taken up once the AI's behaviour is settled: ours runs every country's pass one
  after another, which in a war is about a third of the hour's time. **The plan:**
  - every read of another country's AI fields uses the copy taken as the hour began, as the line's count of an ally
    already does. Those fields are where the AI sent a unit, held back, garrison, staging, sealift target, stranded,
    invasion, agent and promised;
  - the unit pass draws on a generator of its own for each country and hour, as the ministers' Lua already does;
  - each country posts to an outbox of its own, the outboxes joined in the countries' order afterwards;
  - the unit numbers a pass takes are given out again in that order, so they come out as today's.

  Measured that day with eight workers, a probe timing each country's pass:
  - in a 1941 war, 498 ms of a base game day down to about 226, and 776 of BlackICE's down to about 294;
  - in 1936, 126 down to 47 and 220 down to 89;
  - the floor is one country's pass, the Soviet Union's about 97 ms and 151 ms in 1941, so more workers give nothing.

  The orders, ways, plans and joins already go through commands, the caches the pass reads are made again only when
  land changes hands, and the route finder's arrays are safe across threads. *Unfinished.* Risk: AI land, sea and air,
  where a country would no longer see another's same-hour orders; the game parts from today's at the first draw or such
  read, so it needs a `docs/compatibility.md` entry if it is taken into the normal engine. A version keeping today's
  results exactly was weighed and set aside: every draw and every such read would have to wait for the countries before
  it - the draws and numbers alone cost up to a fifth of the gain, the reads more - and a missed read would make the game come apart only now and then.
  `docs/performance.md`, section 2.
- ✅ **The AI odds read a unit last battle figures.** **Mended by the fix `ai_odds_fresh_defence`.** The defence in `CAttackOdds` is the product its last battle left, nought for a unit that has never fought, so a fresh unit counts no toughness at all and a veteran is judged by a battle long over. `moving.md`, 11.4 and 18. *Oversight.* Risk: AI attacks.
- ✅ **The AI odds have no floor.** **Mended by the fix `ai_odds_as_battle`.** Mean toughness is taken as a per cent off the damage and a unit's penalties are added up, neither held above nought, so a mod with figures of a hundred and more has an AI that sees no danger. `moving.md`, 11.4 and 18. *Oversight.* Risk: AI attacks, everywhere.
- ✅ **The terrain figure's neighbour term re-reads the province's own terrain.** **Mended by the fix `ai_terrain_neighbour`.** `moving.md`, 18. *Bug.* Risk: AI attacks.
- ✅ **The AI's air sunset ignores longitude.** **Mended by the fix `ai_air_local_sunset`.** `moving.md`, 17.4 and 18. *Oversight.* Risk: small.
- ✅ **Multi-role wings alone fly nothing.** **Mended by the fix `multi_role_intercepts`**: such a group
  intercepts. `moving.md`, 17.4 and 18. *Oversight.* Risk: AI air.
- ❌ **AI transport planes are never rebased.** `moving.md`, 17.1, 17.3 and 18. *Bug.* Risk: AI air.
- ✅ **Which garrison the AI drops and which it picks hangs on where the heap put its region groups.** The split keeps its blocks of land in a map ordered by the groups' addresses, so two runs of one save can garrison differently: on 17 July 1941 one run sends the German 3. Infanterie-Division from Kirkenes to Oslo and another leaves it. Ours takes the blocks in the order the groups were made. `moving.md`, 7.2 and 19; `reversing/findings/FINDINGS-liveread.md`, section 130. *Bug.* Risk: none for the normal engine, which is already deterministic; an enhanced engine could keep ours on purpose.
- ✅ **A land unit aboard an aeroplane walks off while still aboard.** **Mended by the fix `plane_passenger_march`.** Nothing in the march asks the plane, so the AI's paradrop planner marches a passenger to its staging base, the plane keeps it on its list and the unit keeps pointing at the plane: the July 1941 save's 1. Fallschirmjäger Division stands in Berlin aboard a transport based at Oslo, and walks there through Sweden. `moving.md`, 9.1; `reversing/findings/FINDINGS-liveread.md`, section 127. *Bug.* Risk: AI paradrops; a fix would unload a passenger given a way, or fly it.
- ✅ **The theatre alignment test counts x twice and never y.** **Mended by the fix `theatre_alignment_distance`.** `theatres.md`, 11. *Bug.* Risk: AI theatres.
- ✅ **A cold theatre guards the border of any small neighbour that fears it.** **Mended by the fix `hostile_threat`.** The area of operations' second chance, and whether a province's forts are near, read the neighbour's threat of the country - its fear - where the country's own was meant, and take a whole front with no test that anything there is hostile: Britain's Home Command lines the Irish border with fifty divisions because Ireland fears Britain at 400. `agents.md`, 7.6 and 8.2; `reversing/findings/FINDINGS-agents.md`, E.2 step 7 and E.8. *Bug.* Risk: AI theatres - where every cold theatre stands its army.
- ✅ **Garrisons left over behind the water never leave.** **Mended by the choice `garrisons_by_sea`.** A region group with more garrisons than it wants clears the flag of the surplus - never a garrison brigade's - but a short group only ever takes divisions standing in it, and with no line position nothing else moves them: in a BlackICE save of June 1941, once Home Command's Irish front is gone, Northern Ireland keeps 35 divisions against the 5 it wants while Great Britain lacks 43. Any front that goes away strands its line the same way - a peace, a fix like `hostile_threat`, a save made before one. `moving.md`, 7.2; `reversing/findings/FINDINGS-moving.md`, A.3. *Oversight.* Risk: AI garrisons and the sealift.
- ❌ **A rival's distance is halved, not scaled.** `aistrategy.md`, 11. *Oversight.* Risk: breaks the exact match with the start save.
- ❌ **A country's own land held by an enemy is never on its `conquer_prov`.** The list's making asks for a province "owned by the country, or touching its land", and the adder every rule goes through refuses a province the country owns, so the first half is dead and an occupied country - an exile above all - never aims at its own resources: Norway's Vemork, Poland's 2096, China's 5420 at a later start. `aistrategy.md`, 5. *Dead.* Risk: breaks the exact match with the start saves.
- ❌ **Prepared wars are dropped and prepared again.** `aistrategy.md`, 11. *Oversight.* Risk: AI war timing.

## Interface

- ✅ **The Statistics' pies of all units give the navy's supplies, fuel and need as the air's and the air's as the navy's.** **Mended by the fix `shown_figures`.** Of the page's four pies the first, of numbers, is right; in the other three the slice named Air and drawn green is the fleets' figure and the one named Naval and drawn blue the air units' - the sums are gathered land, naval, air and written out land, air, naval. `statistics.md`, 4, *What looks wrong and is built so*. *Bug.* Risk: none.
- ❌ **A convoy's arrow is not made again when its way is.** Finding a way again is not among the changes the map watches, so the arrow keeps to the old way until another convoy is made or taken away, or the mode is chosen again. `convoyarrows.md`, 4, item 1. *Oversight.* Risk: none.
- ❌ **A convoy the day's look takes away keeps its arrow.** The day's look at each convoy and at the trade convoys removes without marking a change, so the arrow of a gone convoy stays until the next. `convoyarrows.md`, 4, item 2. *Oversight.* Risk: none.
- ❌ **A convoy's arrow leaves out its first leg.** Its points are given with no lead beyond the ends, so the start harbour only shapes the curve and the band begins a province out. `convoyarrows.md`, 4, item 3. *Bug.* Risk: none.
- ❌ **A convoy's arrow across the map's edge hooks back, and one whose last leg crosses overshoots across the map.** The second piece begins a quarter-leg beyond the leg's end; a crossing last leg takes its quarter of the unwrapped leg. `convoyarrows.md`, 4, items 4 and 5. *Bug.* Risk: none.
- ❌ **A convoy with no way makes the convoy arrows again every frame.** It is counted as wanting an arrow and makes none. `convoyarrows.md`, 4, item 6. *Oversight.* Risk: none; a frame's work.
- ✅ **A province's tooltips leave its buildings out.** **Mended by the fix `building_contributions`.** A building's modifier is added to its province's and kept as no source, so the resource figures' tooltips and the revolt risk's list every contributor but the buildings - two oil wells' +60% in no line under a crude oil figure, a police station's revolt risk in none. `provinceview.md`, 7. *Oversight.* Risk: none.
- ❌ **A button's up and down sounds play every frame.** A button sets its look again every frame and plays as it does, so an `upsound` sounds every frame the button is up and a `downsound` every frame it is held, a voice more each time; only the over sound waits for the look to change. No file of the base game, Their Finest Hour or BlackICE sets either, which is likely why. `sound.md`, 5. *Oversight.* Risk: none.
- ❌ **A gone fleet's or air unit's outliner row stays as a base row.** The row of a unit taken out of the game is not
  dropped where its province has a naval or an air base: its test of whether it is still wanted answers yes for any such
  province, so it stays, named for the province, with a figure of 0 and the base's tooltip. `mechanics/outliner.md`,
  section 9. *Oversight* - or a base row nothing was ever built to make. Not built here, by decision. Risk:
  none; a fix would drop the row with its unit.
- ❌ **The unit panel cannot be scrolled.** Its list is 1200 high and declares no scrollbar, in the base game and in
  BlackICE alike, so a panel longer than the screen - a headquarters with many units under it, battles, what a fleet
  carries - runs off the screen's foot with nothing to bring it up, and an entry that begins past 1200 is not shown at
  all. `mechanics/interface.md`, section 2; `mechanics/unitpanel.md`. *Oversight* of the files. Risk: none; a fix
  would give the list a scrollbar, or let the wheel scroll it to the screen's height.
All of these are risk-free but for what the entry says.

- ❌ **F12's picture of the map shows every province's true controller**, whatever the player knows and with the fog of war on, in a game between machines too - and with Shift every player's land. `screenshots.md`, 3. *Oversight.* Not risk-free between machines: a switch would be the host's.
- ❌ **The two pictures' notices and the wait between two pictures are counted in frames**, fifteen and ten, so both hang on the frame rate. `screenshots.md`, 1. *Oversight.*
- ✅ **A message's text on the map lives by frames, not time** **Mended by the fix `map_text_by_time`.**: its time grows by the game's speed and one each drawn frame, paused or not, so it is shorter on a faster machine. `messages.md`, 6. *Oversight.*
- ❌ **A bombing's end has no short account of its damage.** `DAMAGE_SHORT` is given the whole text `DAMAGE` has; the original makes a one-line copy for it and hands over the long one. `messages.md`, 9.2. *Bug.*
- ❌ **A land battle's message says nothing of exhaustion.** `OUREXHAUSTION` and `ENEMYEXHAUSTION` are one constant text, a nought, whatever happened. `messages.md`, 9.1. *Dead rule.*
- ❌ **A long text on the map is measured in lines and drawn in one row**, starting half its widest line left of its point and running off to the right. `messages.md`, 6. *Bug.*
- ❌ **The credits play twice on a second visit.** Each visit reads the file again onto the lines of the visits before, which nothing empties, so the roll is as many times as long as the menu's Credits has been pressed. `frontend.md`, 10. *Oversight.*
- ❌ **A credits file not ending in a line feed loses its last character**, the file's last byte ending a line as a line feed does. `frontend.md`, 10. *Oversight.*
- ✅ **A missing credits file leaves a view nothing leaves** in the original: no window and no Back are made. Here the Back is made. `frontend.md`, 10. *Oversight.*
- ❌ **A finished level's message lists what it allowed as "Allow research of : §YName§W (Folder)"**: the code puts a colon after `ENABLE_TECH`, whose text was written to run straight on into the name. `research.md`, 11. *Oversight.*
- ❌ **A finished level's message gives a technology with no `on_completion` the line "nocategory: +1"**: the category's validity is asked, and the null category answers that it is valid. `research.md`, 11. *Bug.*

- ❌ **The chat in play** (`mechanics/chat.md`; `reversing/findings/FINDINGS-ingamechat.md`, section 7).
  `menubar.gui`'s `chat_window`, with its recipient buttons None, Allies, Foes and All, is built and never shown,
  and the rows of players it would tick are named by no code: choosing who a line goes to was planned and
  dropped, and an enhanced chat could have it. A player who leaves a faction is not seen taken out of its channel
  (here he is, at once). Any faction but the three the executable names shares the Neutral channel, so a mod's
  own faction has no channel of its own. A row leaves `chat_list` only after eleven seconds from the last
  arrival or removal, so ten lines take 110 seconds to clear. The lag lines are signed with the host's name, as
  if the host had typed them.

- ❌ **A text's first word too wide for its box leaves the first line empty, and a last word too wide places its line by that word alone.** The font's line breaking tests a word as its space arrives; with nothing laid out yet the long-word break cannot fire, so a first word wider than the box breaks before itself onto a second line; and at the end a last word wider than the box is kept on its line with the line's width for its placing taken as the word's. The first is built (`CFontLineBreak`), the second not, a line here being placed by its own measured width. `interface.md`, 6; `reversing/findings/FINDINGS-textdraw.md`. *Bug.*

- ❌ **A `textBoxType` breaks a word that fills or overruns its box into empty lines and a character to a line.** Its routine (`CTextBoxLineBreak`) breaks before the word as soon as the line reaches the box, with no test of anything laid out, so a first word that fills the box leaves the first line empty - and the space after it, measured from a line count one short of the line, often a second; and the word's own count is never set back after such a break, so a word wider than the box goes on a character to a line. In a one-line box, cut off at its height less its border, that shows nothing at all. Built.

- ❌ **A `textBoxType` with no height drops its format, and one set right ends a pixel short.** Its font places lines by the box's format only where the box is of fixed size or gives both a width and a height; any other box has every line set left at its border, so the game options' `MustRestartTextBox`, written `centre`, is not centred. A line set right ends at the box's width less the border less one. Built as read. `interface.md`, 6; `reversing/findings/FINDINGS-textdraw.md`, section 2.2.1. *Oversight.* `interface.md`, 6; `reversing/findings/FINDINGS-textdraw.md`, section 2.2. *Bug.*

- ❌ **A box of fixed size counts its height less twice its border across, and loses a line at every full one.** The cut (`CFixedSizeCut`) takes the border's x for the height, the y never read; and the character that fills a line does not set the line's count back, so the next starts a line too, and a box of two lines holds one and a character. Built. `interface.md`, 6; `reversing/findings/FINDINGS-textdraw.md`, section 2.4. *Bug.*

- ❌ **A button's caption on a picture of several frames is laid out at a quarter of the whole picture, whatever the number of frames, and never cut.** The arm of the text sprite's routine for a sprite of more than one frame takes a quarter of the picture's width - one frame's only for a sheet of four - and skips the fixed-size cut the one-frame arm makes. No text sprite of the base game or of BlackICE has more than one frame, so nothing shows it. Built (`CButtonCaption.SpriteBox`). `interface.md`, 6; `reversing/findings/FINDINGS-textdraw.md`, section 2.2.2. *Oversight.*

- ❌ **A bombing's row names its goods under each other's words.** The goods whose stockpile the mission bombs are written after "Production of" and those whose production it bombs after "Stockpiles of", so a logistical strike reads "Production of Supplies and Fuel." `combatview.md`, 12. *Bug.*

- ❌ **A port or an airfield under a counter cannot be clicked.** **Kept, by the user's word.** A click takes the highest score, and a counter's (at least 1.1) always beats a building picture's (1.0), so an air unit at its base or a fleet in port whose base's picture lies under a land stack is reached only from the air map mode, or by moving the map. The enhanced engine could offer the building where the click falls on its badge outside the counter, or a list of what lies under the click. `mapunits.md`, 9; `reversing/findings/FINDINGS-seaair.md`, 6. *Oversight.*

- ❌ **A held arrow key scrolls by the keyboard's repeat.** The map moves by a held arrow only on a frame a key went down, so it moves once, stands still until the system's repeat begins - about half a second - and then moves on the frames a repeat lands; how fast it goes hangs on the player's repeat rate and, through the frame's time each move is sized by, on the frame rate. Left and Right held together move left. The edge scrolls every frame. A fix would move a held arrow every frame, by its six steps. `map.md`, 8; `reversing/findings/FINDINGS-camerazoom.md`, 7.1. *Oversight.* Risk: none.
- ❌ **The map's zoom eases by the frame, not by the second.** **Kept, by the user's word, with the wheel's one notch and the texts timed by frames.** Height and look point close 0.197 of the gap each frame, so the zoom is quicker the faster the game draws. A per-second ease of `1 − 0.803^(60·dt)` would feel the same at every frame rate. `mapunits.md`, 7; `reversing/findings/FINDINGS-camerazoom.md`. *Oversight.*
- ❌ **Only the wheel's sign counts, one notch a frame.** A quick turn is one notch. `reversing/findings/FINDINGS-camerazoom.md`, 1. *Oversight.*

- ❌ **Influence's colour never reaches the screen.** `topbar.md`, 7. *Bug.*
- ✅ **Tribute sent to a master shows green with a plus.** **Mended by the fix `shown_figures`.** `topbar.md`, 14. *Display.*
- ❌ **What governments in exile hand over has no line in a resource's tooltip.** The change at its head counts their supplies and fuel, and no line under it says where they came from, so the lines do not add up to the change. `topbar.md`, 14. *Display.*
- ❌ **The top bar's and the country screens' pictures are set once, as the game is entered**, so a played country changed in play - the console's `tag` - keeps the first one's: the bar's `topbar_TAG` and the six screens' `country_bg_TAG` over another country's name and figures. Built so (`CSessionCarry.EnteredAs`). The enhanced engine would give them again with the country. `topbar.md`, 1; `console.md`, 3. *Oversight.*
- ❌ **The technology screen's sliders take the production screen's locks:** it reads the first four entries of the production screen's mirror for its own four - research locked where upgrades were - and never writes it, so its own locks last only while the screen stands. It reads them **as it is built, when a game is entered** - so only a loaded save's locks, never one set in play, which the user saw in the original; this engine read them at the screen's first opening until then, a regression of ours mended in every game. A fix for the original's part - locks of the screen's own, saved - was built that day and taken out again on his word, the fault he had seen being ours. `sliders.md`, 3. *Bug.*
- ✅ **The technology panel goes stale.** **Mended by the fix `fresh_screens`.** Its name, year, difficulty and rows of what the level does are made only when a technology is pressed, so a level finished or a law changed leaves the old ones up; and a one-level technology is described at level 1 for ever, a many-level one a level past its last. `technologyscreen.md`, 7. *Display.*
- ❌ **Money repaid on a debt counts as coming in.** The top bar's colour, the ledger tooltip's change and the Lua's daily balance take `repaid away` away from what goes out, though it is held above nought, so a repayment turns money green. `topbar.md`, 2. *Bug.*
- ✅ **Ordinals past 110 go wrong:** **Mended by the fix `unit_ordinals`.** "111st", "112nd", "113rd" - only 11, 12 and 13 are sent to "th". `builders.md`, 8; `units.md`, 3. *Bug.*
- ❌ **An unnamed air group and its wing can be numbered apart:** the wing is named as the file is read and the group after it, so a name later in the file takes a group's number but never a wing's. `units.md`, 3. *Oversight.*
- ✅ **Diplomacy rows go stale:** threat, name and flag. **Mended by the fix `fresh_screens`.** `diplomacyscreen.md`, 8. *Display.*
- ❌ **A zero balance reads "surplus"** on a red icon. `diplomacyscreen.md`, 8. *Display.*
- ❌ **The highest-threat tooltip describes the wrong thing.** `diplomacyscreen.md`, 8. *Display.*
- ❌ **The relation breakdown hides the largest cause,** the +2000 of an overlord and a puppet. `diplomacyscreen.md`, 8. *Display.*
- ❌ **`ruler_label` is never filled.** `diplomacyscreen.md`, 8. *Unfinished.*
- ❌ **The intelligence screen's `self_button` does nothing.** `espionagescreen.md`. *Dead.*
- ❌ **Estimates repeat by month,** every target sharing a month's draws. `espionagescreen.md`. *Bug.*
- ❌ **IC is exact though called an estimate,** and the pie and ministers show everything. `espionagescreen.md`. *Display.* Fixing it reveals less.
- ❌ **The spies' tooltip says ten whatever the define.** `espionagescreen.md`. *Display.*
- ✅ **The province view goes stale** until reselected. **Mended by the fix `fresh_screens`.** `provinceview.md`. *Display.*
- ❌ **The claims box shows cores,** the owner's among them. `provinceview.md`. *Display.*
- ❌ **Intelligence keys are one out:** `INTEL_2` is "Intel lvl 3". `provinceview.md`. *Display.*
- ❌ **The port tooltip misstates the rule.** `provinceview.md`. *Display.*
- ❌ **The statistics graph section is dead.** `statistics.md`, 2. *Unfinished.* The nation size's yearly history it would draw is kept and saved, so a graph of it has its data from the game's first year; income and inflation are never sampled (`statistics.md`, 5).
- ❌ **The victory alert names only the last faction.** `endgame.md`, 6. *Bug.*
- ✅ **Closing the menu leaves the game paused** after opening any of its windows. **Mended by the fix `menu_resumes`.** `ingamemenu.md`, 2. *Bug.*
- ❌ **Message settings half-work.** A click on a name does nothing, no tab starts ticked, and Reset leaves the rows. `ingamemenu.md`, 4. *Oversight.*
- 🟡 **A right click with several fleets or air units moves nobody.** **The window it brings up offers several air units what every one may fly, by the fix `air_orders_for_all`; fleets were so already. The click still asks and moves nobody, as for one unit.** `selection.md`, 8. *Oversight.*
- ✅ ~~**Attrition is shown a hundred times too small,**~~ and **a terrain's own attrition is left out** of the designer's line. **The first half was no fault and its fix is taken back**: attrition is a percentage as it stands - a terrain's `attrition = 2` is 2% a month, a technology's `attrition = -1` a point less, and the day takes the figure times a hundredth of a brigade's strength over thirty (`upkeep.md`) - so the original's plain figure with a `%` is right, and `shown_figures` wrote a hundred times it at first, a level of BlackICE's mountain training as -150%. Found when the technology's text was to be given the same hundredfold. **The second half is mended by the fix `shown_figures`**: the designer's terrain summary counts the ground's own attrition in its line, as its attack and defence. `builders.md`; `brigadecard.md`, 6. *Display.*
- ✅ **The positioning penalty lacks its hundredfold.** **Mended by the fix `shown_figures`.** `reorganise.md`, 7. *Display.*
- ✅ **Tooltips can leave the screen** at the left or top. **Mended by the fix `tooltips_on_screen`.** `tooltips.md`, oddity 2. *Oversight.*
- ✅ **A popup that crosses the screen's edge is put off the screen, and still takes Enter and Escape** - one taller than the screen always, as a technology's is in a mod whose technologies do hundreds of things, where Escape then turns the technology screen on instead of the menu. **Mended by the fix `popups_on_screen`**, on the user's report. `messages.md`, 4. *Oversight.*
- ❌ **A dragged window slips under the mouse at the screen's edge.** It is moved by the mouse's step and then held, so a mouse carried past the edge and brought back takes the window off the edge at once, the point held no longer under it. Built so since the original's handler was read. `interface.md`, 7. *Oversight.*
- ✅ **The air map misses updates,** **Mended by the fix `fresh_screens`.** and a count of 128 battles hides the icon. `airmap.md`, oddities 1 and 2. *Bug.*
- ❌ **The second-target hint is backwards.** `fleetsandair.md`, "The air window". *Display.*
- ❌ **Script text errors.** REMOVE_SPIES_EFFECT says "Add", SPIES_INFILTRATED says "Grk", about fifty keys show as their names. `scripttext.md`, 5. *Display.* Mods may ship their own.
- ✅ **A fleet's passenger list goes stale.** **Mended by the fix `fresh_screens`.** `transport.md`, "What looks wrong", 2. *Display.*
- ❌ **An air unit's `select_land` may be pressed and does nothing**: the panel enables it where paratroopers are aboard, and the click asks first whether the carrier is a fleet. `transport.md`, "What looks wrong", 21. *Bug.*
- ❌ **Effects of nothing are red,** and more encirclement bonus is red. `leaders.md`, oddity 27. *Display.*
- ❌ **The elections line says `YEARS` though it counts months.** `politics.md`, 11. *Display.*
- ✅ **Sliders with nothing needed show a hundred times the IC.** **Mended by the fix `shown_figures`.** `sliders.md`. *Display.*
- ✅ **A consumer goods need below nought is wasted IC.** **Mended by the fix `shown_figures`.** The spare IC takes the need off what the share was given as it stands, so a `dissent` modifier below the demand makes IC spare with no consumer goods at all - the top bar red, the alert up. `alerts.md`, 5. *Display.*
- ❌ **Revolt tooltip mismatches, and its alert is never shown.** `revolt.md`, 7. *Unfinished.*
- ❌ **Offers past the tenth are invisible,** and still decline themselves after a week. `agreements.md`, oddity 11. *Oversight.*
- ✅ **The trade list goes stale** when one route ends as another starts. **Mended by the fix `fresh_screens`.** `trade.md`, 15. *Oversight.*
- 🟡 **The organisation bar's hourly regain is not the hour's.** **The roads at sea mended by the fix `shown_figures`; a unit given no supplies is still shown regaining nothing.** It counts the roads at sea too, so a fleet at sea is shown a hundredth of what it regains, and shows a unit given no supplies regaining nothing where the hour takes organisation away. `unitpanel.md`, 10.1; `organisation.md`, 3. *Display.*
- ❌ **A base with nothing based there is shown doing a quarter of its work**, where the hour's crowding counts it whole. `unitpanel.md`, 10.2. *Display.*
- ❌ **A model out of a file that leaves a technology out is marked `+*` wherever it shows**, being matched exactly by nothing, though it is the model the brigade was raised as. `units.md`, 5. *Display.*
- ❌ **The Quick Start panel promises each start its own share of the work and gives all four the same.** FE_QS_USA_INFO says "full control over the production, research, politics and intelligence", FE_QS_SOV_INFO "full control over both your military forces and your production", FE_QS_GER_INFO that the AI handles all but warfare; every button's body hands Diplomacy, Production, Technology, Politics and Intelligence to the AI alike, the tech minister on sliders and research. Built as read. `bookmarks.md`, 4; `reversing/findings/FINDINGS-bookmarks.md`, section 1.5. *Oversight.* Risk: none.
- ❌ **A Quick Start ignores the bookmarks and the defines' date range**: its four dates and tags are the executable's, so a mod that changes its bookmarks or its dates still starts Germany in 1939, the United States in 1936, Japan in 1941 and the Soviet Union in 1941 from its own history - BlackICE, with one bookmark, among them - and Japan's 7 December 1941 is no bookmark's date. A Quick Start also begins at hour 1 where a bookmark begins at hour 0, and chooses no victory conditions. Built as read. `bookmarks.md`, 4. *Oversight.* Risk: a mod's history may not reach the dates.
- ❌ **A projection that does not pulse pulses as it fades.** The fade multiplies the pulse's alpha whether or not the type says `pulsating`, so a plain mark with a `fadeout` flickers at the defaults' 0.4 and 3 as it goes. None of the install's three is touched - the two that fade pulse anyway - but a mod's would be. `movement.md`, 7. *Oversight.* Risk: none.

## Script, events and weather

- ❌ **A spent fire-once event blocks its on_action list.** In the base game 620 never fires behind 619, nor 720, 870 or 970 behind theirs. `events.md`, 8. *Bug.* Risk: events that never fired begin firing.
- ❌ **On_action weights are never read.** `events.md`, 8. *Dead.* Risk: event balance.
- ❌ **Province events with a mean time never fire on their own.** `events.md`, 8. *Dead.* Risk: dormant events begin firing.
- ❌ **Political decisions are read and never offered.** `events.md`, 9. *Unfinished.* Risk: content would appear.
- ❌ **`limit` inside a scope is ignored, and the effects beside it run.** BlackICE writes it 66 times (counted 2026-11-27 by `OpenHOI3.SaveCheck script`, its `Quirk` lines; 63 at the first count). Confirmed in the running game, by the user's own test. `script.md`, 6. *Bug.* Risk: mods' behaviour changes.
- ❌ **A `<unit type> = N` condition holds only for N of nought or less.** `triggers.md`. *Bug.* Risk: script results.
- ❌ **`lost_IC` is the share held, weighed by a modifier.** It keeps the owned provinces the country **holds** where `lost_national` beside it counts those it does not, and weighs each by its `local_ic` modifier, not its IC; with Their Finest Hour's local modifiers all penalties the figure is never above nought, so `lost_IC = 0.1` never holds. `triggers.md`, 5.1. *Bug.* Risk: script results; nothing in either tree asks it.
- ❌ **A battle side's "lost outright" byte is never set.** A side's defeat test and a decided battle's losses figures each read a byte that only the side's constructor writes, zeroing it, so the immediate loss and the figure's standing-strength, ships and wings terms never apply. `triggers.md`, 5.2. *Dead.* Risk: battles end and figures change.
- ✅ **The south has no season.** **Mended by the choice `southern_seasons`.** Latitude is nought everywhere south of the equator. `weather.md`. *Oversight.* Risk: large for southern theatres.
- ✅ **Fronts stop at the date line.** **Mended by the fix `date_line_fronts`**, on the user's word. Which way a neighbour lies is worked out without going round the map, so every border over its left and right edge points the long way, and a front going east or west finds nobody ahead of it there: humidity, cloud, rain, wind and pressure are cut along the line. `weather.md`, "What looks wrong", 9. *Bug.* Risk: other weather over the Pacific and its coasts; nothing to the save.
- ✅ **Small fronts circle near home for good and starve their zone.** **Mended by the fix `stuck_fronts`**, on the user's word ("look for solutions. Anything is fine"). A front of under four provinces dies only far from home, so on BlackICE's map the North Atlantic's zones fill with eight of them in the first months and bear no more fronts, and western Europe's rain falls by half after the first year. `weather.md`, "What looks wrong", 12. *Bug.* Risk: more fronts over the oceans and the lands downwind of them; nothing to the save, which keeps the fronts in their order.
- ❌ **Season 5's doubling is dead** while `TEMPERATURECHANGESPEED` is positive. `weather.md`, "What looks wrong", 3. *Dead.* Risk: small.
- ✅ **A loaded game fires no event until its month turns.** Each country's candidate events are made only by the month's pass, the save keeps none and a load does not make them, so after a load nothing with a mean time to happen fires until the 2nd of the next month, when every candidate has its first roll at once. BlackICE's DLL has the month's making run once after a load with `rebuildCandidates`. `events.md`, 1; `reversing/findings/FINDINGS-events.md`. *Oversight.* Risk: events fire sooner after a load, and the generator moves a draw. **Mended**, `saved_event_candidates`: the enhanced save keeps the lists.
- ✅ **Decision rows are never re-enabled** **Mended by the fix `fresh_screens`.** until the screen is reopened. `events.md`, 12. *Oversight.* Risk: none.

- ❌ **A localisation field not closed on its line runs on into the next**, its line break and the next key with it - Their Finest Hour's own tables have 128 such lines in Spanish and more in later languages. `localisation.md`, *What looks wrong*. *Oversight.* Risk: none in English; mods' texts in other languages change.
- ❌ **A localisation line with no semicolon, or short of its language's field, gives every later key the text of the line before**, to the end of all the tables; a blank line is one. `localisation.md`, *What looks wrong*. *Oversight.* Risk: a mod relying on the shift - none known.

## Music and the loading screen

- ✅ **The next song is the heaviest, not one drawn by weight.** **Mended by the choice `weighted_songs`.** A song's chance times a roll of 5 to 9, the most winning, so a factor of 2 beats every song of factor 1 outright and equal weights always go to the song read first. A weighted draw is what `chance` reads as. `music.md`, 2.2. *Bug.* Risk: none.
- ❌ **Five songs or fewer that can win fall silent for good** once each has played, the six chosen last being left out. `music.md`, 2.3. *Oversight.* Risk: none.
- ❌ **The list of the six chosen last outlives a game**, so a new game's first songs depend on the last game's. `music.md`, 2.3. *Oversight.* Risk: none.
- ❌ **The music volume does not stop the picking; the master volume does**, and the end-of-game screen asks the master volume too. `music.md`, 1 and 4. *Oversight.* Risk: none.
- ❌ **Whether the title theme comes round again is a race** between two looks at the track's end in one frame, which as read it nearly always loses. `music.md`, 3. *Bug.* Risk: none.
- ❌ **Every loading picture but the first is let go at the first main menu**, so a game is always entered over the same picture. `loadingscreen.md`, 1. *Dead.* Risk: none.
- ❌ **The loading picture is a square of the screen's width**, its height taken from the width, so a portrait screen gets black bands and every picture's own bands are cut. `loadingscreen.md`, 1. *Bug.* Risk: none.

## The file checksum

- ❌ **The checksum guards little.** Each file's sum is added to one 32-bit figure, so exchanging two files' contents, moving a file between two summed folders or adding an empty file changes nothing; two installs agree by chance far more often than a real hash would allow; and the AI's Lua, the interface and the localisation are not summed at all, though players who differ there play different games. A hash over every file the game reads, by path and content, would guard a multiplayer of the enhanced engine's own. `checksum.md`, 7. *Oversight.* Risk: the letters would no longer be the original's.

## Sound effects

- ❌ **A misspelled `clicksound` silences a button** rather than falling back to `click`: the choice asks whether a name is written, not whether it is a sound, and ten of the original's buttons name `close_window` or `start_game`, which `sound.sfx` has not got. `sound.md`, 5. *Bug.* Risk: none.
- ❌ **A checkbox sounds its `upsound` when it is unticked**, a key that means the button coming up everywhere else. `sound.md`, 5. *Oversight.* Risk: none.
- ❌ **The effects never go below about −50 dB before they stop.** The volume is linear in decibels from a floor of half, so the effects slider's lower half barely changes anything and its last step is a jump to silence. `sound.md`, 4. *Oversight.* Risk: none.
- ❌ **The event window's `message` stacks** where every other sound the game plays is skipped while it plays, so several events at once are heard over each other. `sound.md`, 7. *Oversight.* Risk: none.
- ❌ **A fleet sent out of its range still sounds its move**, the sound coming before the range is asked. `sound.md`, 7. *Oversight.* Risk: none.
- ❌ **`buzzbeep`, `nuke` and `unit_upgraded` are never played**, nor a checkbox's `oversound`, nor `ambient_volume` read. `sound.md`, 5 and 7. *Dead.* Risk: none.

## Save bloat

What the original's save writes that later play does not need, and that grows with the game. The normal engine writes all of it, since its save keeps the original's keys (`savegame.md`, 7 to 10); an enhanced engine's own save could leave it out or write it shorter. Unlike the replay's list above, these are about what a save holds *beyond* what play needs, not what it lacks.

- ✅ ~~**An enhanced game's record of finished battles grows for the whole game**~~ - **packed**
  (`mechanics/combatreports.md`, section 3), by the user's word: "we could save the combat reports as
  blobs as well, monthly or yearly, to reduce the filesize", and "keep them exact". A block a year, about 12
  bytes a battle and 18% of what a line a battle came to; a war year of BlackICE is some 20,000 battles and a
  quarter of a MiB. Nothing is gathered into sums and nothing dropped, so the record still grows with the game,
  a fifth as fast. *Not decided*: whether old reports are ever to be gathered or dropped.

- ✅ ~~**A battle's side writes a figure for every unit type**~~ - **the types it has**
  (`mechanics/savegame.md`, section 21): `size`, read by nothing but the battle's end message, is a list as long
  as the unit database - some 1,650 figures a side under BlackICE, about ten kilobytes, nearly all nought. An
  enhanced save writes `openhoi_size` in its place, the types the side has any of by name, every figure exact. **Measured** on BlackICE saved on 10 February 1936 with four land battles being fought (`OpenHOI3.SaveCheck reload`): the eight sides' blocks come to 1,388 bytes where the original's lists would be about 79,000, and no figure of a side differs after the load. The first key of the original's an enhanced save leaves out.

- ❌ **Every sunk ship keeps its whole technology list.** `sunk_ships` holds every ship that has left the game - sunk at sea, finished by bombs, taken out with its fleet, or taken off by `remove_brigade` - and nothing is ever taken off it. Each is written as a ship still in a fleet is: its figures and a `<technology>={level progress}` line for every technology its type has. So the list grows with every loss for the whole game, and a late game with hundreds of sunk ships carries hundreds of technology lists nobody reads. What the game actually reads of a sunk ship is its id, owner, name, type and `sunk_by`: `total_of_ours_sunk` counts owners, `total_sunk_by_us` follows `sunk_by`, and a battle's `sunk_ship`, a ship's list of victims and the ledger page find ships by id and show their names and types. Only a brigade card left open on a ship that has gone shows its technology levels, under "Unit models". Keeping those five keys - and the card saying nothing under "Unit models" for a lost ship - would make each entry a few lines. The cost per ship depends on how many technologies its type has (`units/*.txt`, `technologies/*.txt`), so a mod with many ship technologies pays more. The game keeps the whole ship in memory too (`CSunkShips`), which the same change could trim. `savegame.md`, 7 and 10; `brigadecard.md`. *Oversight.* Risk: none to play; the save is no longer the original's, and a save written so is not known to load in the original.

## Existing departures that could become switches

- ❌ **A released puppet joins its master's supply at once** here, where the original takes some days. `compatibility.md`, entry 9. Risk: event chains timed on it.
- ❌ **A modifier's kind is its key in every game**, where the original keeps a modifier block's value by its kind's place in the list and asks for it by the kind's number, which part for the last six kinds: there `local_unit_speed` in a static or an event modifier does nothing, `strategic_resource_efficiency` is what slows the march, and the radar's two boosts are a place out. Mended in every game, the user asking for the speed modifiers to work; as a switch the faithful game would misfile a block's five keys as the original does and the fix would put them right. `compatibility.md`, entry 39; `reversing/findings/FINDINGS-modifierslots.md`. *Bug.* Risk: a player's two covert operations in Their Finest Hour, and any mod's province speed modifiers.

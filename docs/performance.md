# Performance: where the time goes, and whether C++ would help

Ours, not the original's. Written 2026-11-05 on request, as a study of rewriting this project in C++
instead of C# to make it faster - a step to be taken only once the game is finished, so that the two versions can be
set side by side. Nothing here is decided; this is the reasoning to start that decision from, and the habits that keep it
cheap in the meantime.

## 1. The answer, in short

**A whole rewrite would buy little for what it costs, because most of an hour is not spent where C++ helps.** A partial
port - the simulation alone, behind the replay's hashes - is worth keeping open, and is to be decided on a profile of the
finished game, not now. Section 6 says what would decide it.

**The larger gains are not in the language at all**, but in when work is done and what it reads - and they cost the
game doing exactly what the original does. Section 8 lists them, as possibilities and no more.

## 2. Where an hour's time goes

As measured, with `OpenHOI3.SaveCheck profile` and the headless run, both in Release:

- **An ordinary hour about 15 to 24 ms; an hour that turns a day about 90 ms**, and the map stops for that one once a
  game day, because the simulation runs on the frame's thread (`docs/worklist.md`, *Loose ends*).
- **A game year of the headless run about 190 to 280 seconds**, as more of the AI was built (`docs/mechanics/headless.md`).
- **Of thirty days of 1936, the unit agents 10.8 s and the AI's trading in Lua 7.7 s** - about seventy per cent of the
  hour, which is why a replay, which skips them, runs 224 s where its recording ran 584 s (`docs/replay.md`, section 1).
- **The Lua is already C.** It is LuaJIT's interpreter, built from `native/luajit` into `openhoi3_lua.dll` - the
  original's Lua 5.1.4 at first, and behind a switch since (below). A rewrite of the C# around it changes only what crosses between the two: the boxed `float` handed
  over for each figure, the strings, the fields.
- **The runtime was tried on 2026-11-04 and is not the lever**: .NET 9 and 10, Server GC, the GC's budgets and the JIT's
  tiering all came out within the noise. **Allocation was**: the route finder's scratch arrays kept (`CRouteScratch`) and
  `CProvince.Edges` made an array took thirty days from 24.5 s to 18.9 s, the state's hash the same every midnight.
- **Measured on 2026-11-18, thirty days from 1 January 1936 with Germany played**: the base game about 500 to 540 ms a
  day, BlackICE about 1,300 - its ordinary hour 34 ms on the median and the hour that turns a day 275. Of BlackICE's
  day the unit agents take about 230 ms and the ministers' Lua about 220.
- **Then the same day, what the hours ask over and over was kept instead of found again**, each the state's hash the
  same every midnight, base game and BlackICE: a brigade's organisation, morale, officers and strength held as fields
  of its figures (`CSubUnitStats`), worked out again only when the figures change; the levels it holds added up only
  when one changes (`CSubUnitLevels`); its terrain adjusters found by key (`CAdjusters`); a name asked of a unit's
  brigades looked up once for the unit and not once a brigade; a country's facts kept until a province changes hands or
  a building is set, not for the hour (`CCountryFacts`); and the table of who stands where kept - a unit just made
  added to it, and the start of the hour's making it again turned into a check that it still agrees, made again only
  where it does not (`CGameState.Positions`), so it is made 32 times in ten days where it was 741. BlackICE's day came
  to about 1,215 ms, the base game's to about 485: the hourly organisation 30 per cent less, the march 22, the trading
  22, the daily upkeep 44.
- **And then the conditions of script**, which the triggered modifiers' daily test, the events, the decisions and the
  foreign minister all ask: a condition's keyword lowered once as it is read and not at every asking, and which class
  answers it found the first time and kept on it (`CTrigger.Answerer`), the chain of nine not walked again - the classes
  take a keyword or leave it by the keyword alone. The triggered modifiers' test, BlackICE's 1,798 entries for every
  country each day, took half its time; the day's rebuild of every country's modifier 45 per cent less. **It was not run
  side by side**, as was proposed: one country's test reads others' modifiers - a province's revolt risk reads its
  holder's - after their rebuild, and a condition writes the state (`check_variable` makes the variable it asks for), so
  side by side would need every read watched, for less than was had this way. A brigade's figures made again - every
  level an upgrade gives - copy their figures by key and reuse the brigade's own adjusters: the day's production 12 per
  cent less. Each the state's hash the same every midnight, base game and BlackICE, and the `conditions` and
  `scripttext` looks line for line.
- **The hour that turns a day was then made shorter by making its steps faster, and not by spreading them over the
  hours**, which would have moved what happens when, away from the original's order - by decision. What a
  day walked the whole map for, country by country, walks each country's own provinces (`CHeldProvinces`, kept until
  a province changes hands, its walk going on over the rest of the map as before where one changes hands on the way):
  home production 71 per cent less, the roll for a rising with it. The day's look at what countries know weighs a
  beside province's encryption only where a unit stands to be weighed against it, and a province's repair works out
  its rate only where something is short. The midnight hour's median about 215 ms to 201 under BlackICE, against an
  ordinary hour's 30; what is left in it is spread over many steps of a few milliseconds each, and the AI's.
- **The AI's scripts are the interpreter's time, not the crossing's** (measured the same day): of the ministers' time
  four fifths is native - the original's Lua running the install's scripts - and our side of the crossing, the pushes
  and the calls, about a twentieth. The collector is not it either: its pause at 1000 in place of 200 gave about 4 per
  cent, so it was left. A userdata a push stays, as luabind's: two pushes of one object are two values to a script.
- **So the interpreter was changed: LuaJIT's runs the scripts** (`native/luajit/readme.md`). Measured
  2026-11-19 on thirty days of BlackICE with Germany played, the ministers' and the trading's Lua a day, the base game's
  in brackets: Lua 5.1.4 300 ms (101), the same built with profile-guided optimisation 246 (65), **LuaJIT's
  interpreter 201 (56)**, LuaJIT with its compiler on 223 (63) - the day 1,232, 1,066, 992 and 1,035 ms. A second round
  ran beside another session's work and is left out; an earlier one gave profile-guided optimisation 6 per cent and the
  base game's 13. The compiler loses to the interpreter because the scripts call into our classes all the time and
  every call ends what it is compiling; it is left off. Profile-guided optimisation was not taken up: its profile
  comes from a run on an install and fits one compiler's version alone. **As built, set beside 5.1.4 on the same build
  with `lua=5.1.4`, two rounds each run back to back**: BlackICE's Lua 254 and 259 ms a day against LuaJIT's 194 and 204,
  the day 1,075 and 1,102 against 1,005 and 1,064; the base game's Lua 70 against 57 and 59 (5.1.4's second round, 115,
  ran beside other work). So **about a fifth of the Lua, some 55 ms of BlackICE's day** - the first round's 300 for
  5.1.4 was high. **The price is the order of `pairs`**: within
  a new game's first days the ministers post the same commands in another order and the production minister picks other
  brigades among equals, so a game plays otherwise from the same seed - each interpreter the same every run, and every
  check against the start save's figures the same under both. Lua 5.1.4 stays behind a switch for the comparisons that
  want the original's order (`docs/mechanics/lua.md`, section 1; `docs/compatibility.md`, entry 30).
- **The walk of a country's units made one enumerator** (`CUnitWalk`) where it was two nested ones and a new stack a
  walk - the same units in the same order, as live as before: a unit's units are read only as the walk is asked for the
  next, so what a caller does to a unit as it meets it is what the walk then finds. Every walk gains, the AI's among them
  without its code touched: the unit agents about 7 per cent, the research minister 25, the officers 15, the hour's check
  of who stands where 20. A list of each country's units kept between walks was weighed and not built: the tree's lists
  are changed in some hundreds of places, and a kept list would be exact only for callers that change nothing as they
  walk.
- **The hour's weather runs its provinces side by side** (2026-11-19, `CWeatherPass`): a province's hour reads only its
  own figures, the clock, the map's size, its terrain and the defines, and writes only its own, so the order does not
  matter and the state's hash is the same every midnight, base game and BlackICE. The pass went from 1.28 ms an hour to
  0.58 under BlackICE - about 31 ms of the day to 14 - and a new game's 96 hours of weather with it. Eight cores give
  only twice: the pass is its provinces' memory being read, a few lines of it a province, not arithmetic; the
  arithmetic was already the original's integers in a tight loop. It is the first of the simulation's own steps run on
  more than one thread - the trading's Lua was until then the only one.
- **The frame, measured on 2026-11-19** with the client's `--perf` log (the fast build, Germany, a window of 1760 by
  990, another session's work on the machine): paused, 100 frames a second, 7.3 ms of each the rendering server's own
  CPU and under a millisecond of the GPU's; at the top speed Their Finest Hour 77 frames and 73 days a minute, BlackICE
  70 and 35. Two things held it, and both were changed that day:
  - **every mesh of the map's surface was drawn every frame** - 10,010 draw calls wherever the camera was, the effects
    placing the vertices so that Godot could not cull them. They are culled by our own test now (`CMapCulling`;
    `docs/mechanics/mapdraw.md`, section 6), the picture the same to the pixel: 1,617 draw calls at the start's view and
    2.5 ms;
  - **at the top speed the worker sat idle for most of each hour's cycle** - an hour started only after the frame that
    collected the last was drawn, so an hour of 14 ms took about 35. It runs hours back to back now, a twentieth of a
    second at a time (`docs/mechanics/tick.md`, section 2).

  Together: paused 144 frames a second, which the screen holds it to; at the top speed **Their Finest Hour 138 frames
  and 138 days a minute, BlackICE 138 frames and 48 days a minute**. BlackICE's top speed is the hour's own time now,
  its worker busy most of the minute.
- **What keeps the machine's other cores idle** (looked into on 2026-11-19, about 1.6 of 32 busy): the hours run one
  after another and their steps in the original's order, and the steps that already run side by side - the trading and
  the five ministers' scripts on `CAiWorkers` - each wait for their slowest country, a single Lua call. Running the five
  ministers as one batch would save at most 46 ms of a BlackICE day and 9 of a base game's, and was left alone. The one
  large piece that would spread is the countries' unit AI passes, which the original runs side by side; how, and what it
  would give - in a 1941 war 776 ms of a BlackICE day down to about 294 - is in `docs/enhanced.md`, *AI*, to be taken up
  once the AI's behaviour is settled.
- **A BlackICE game of July 1939, 2026-11-26** - a save the user sent with "the drop in performance in 1939", the
  engine's profiler showing `CTransferSubUnitCommand` at the top of its orders. Headless on it
  (`OpenHOI3.SaveCheck profile ... save=FILE`), beside a new game of the same mod five days in: **2.3 s a day against
  1.46**, with 3,007 divisions against 1,658, 20,117 brigades, ships and wings against 11,274 and 883 convoys against
  264 - the day grew as the world did, and no step by more than three times. A day's 2.3 s, by step: the unit AI 300
  ms (side by side already), the production minister's scripts 230, the day's economy country by country 220,
  the hourly organisation 215, the orders drained 170 (the AI's decisions 95 of it), the movement 140, the foreign
  minister 100, the officers' count 82, what countries know 100. A sample of the processor's time (`dotnet-trace`)
  names nothing above 6%: handing objects to the scripts 6%, the organisation's own loop 5.6%, conditions of script
  7% with what they call. Three things came of it:
  - **the transfers were the AI's air groups going round** - a mod's own air types joined and split again each
    regrouping, 180 transfers and 200 joins a day - the original's oversight, mended in an enhanced game by the fix
    `air_regroup_agrees` (`docs/mechanics/agents.md`, section 5.3). It was 2% of the day, not its weight;
  - **the day's reinforcement counted every base in the game once for each country** (`CBaseCrowding`'s walk of
    every unit, 100 times a day). It is counted now when a fleet or an air group is first asked about, so a
    country with neither counts nothing: the economy's step 230 ms to about 205. The state's hash after three days
    is the same part for part;
  - **the officers' count was tried as one walk** in place of each faction member walking every other's units, and
    gave nothing that could be measured - the walk itself is the cost - so it is as it was.
  **Left, and not small**: the organisation pass a country at a time side by side (about 7% of a day, each country's
  brigades its own - to be audited for what it shares); the officers' count made on a change and not each hour (3.5%);
  the foreign minister asking every decision's conditions for every country at its hour (4%); `UnitsInOrder` sorting
  its list at each of forty callers (2%); and the scripts' objects made anew at each push (6%). The profiler left
  running is itself about 1.5% of the processor's time.
- **A war of June 1941, 2026-12-03** - the base game from the 1941 bookmark, Sweden played, five days after three
  (`OpenHOI3.SaveCheck profile <install> 5 SWE from=1941.6.22 warm=3`), with a sample of the processor's time beside
  it. A day took about 1,070 ms on a quiet machine; three steps were seven tenths of the hour - the units' movement
  with the theatres 12.0 ms, the unit AI 11.8, what countries know 6.9 - and each had something a war brings out.
  Four things came of it, together the state's hash the same every midnight as the build before - 20 days from 22
  June 1941, 20 from 1 September 1939, 31 from 1 January 1936, and BlackICE's first 14:
  - **Germany's pass of the unit AI runs beside the other countries'**, where it ran before them all: a pass that
    asks where a German unit is bound waits for Germany's orders, and only Germany's allies ask
    (`docs/mechanics/agents.md`, section 12). The step 11.8 ms an hour to 9.3; 18.2 to 14.1 with other work on the
    machine;
  - **a country is found by its tag as a number**, where every asking hashed the tag's letters blind to case: about
    3% of the processor's time, in every step (`CGameState.Country`). A tag written in another case is found by
    name as before;
  - **radar's part of the knowledge rebuild asks each listening country's figures once** - its decryption, its
    boosts, its radars' levels - where it asked them by name for every province (`CRadarIntel`), and the rebuild
    raises a province once for a run of neighbours one country holds, the same raise again changing nothing. An
    hour that changes who holds a province rebuilds the whole, so in a war this is most hours: the hour's step
    6.9 ms to 3.6, the day's rebuild 14.8 ms to 6.4;
  - **the supply network is made faster**: what scoring a depot asked for every province near every province -
    the area of its owner's capital, whether it is its holder's seat - is found once a making, each province's
    step once, the roads' building once, and the walks keep their stacks (`CSupplyNetworks`). It is made about
    twelve times a day in that war, some 20 ms each before, every one of them read; the movement's step, which
    makes most of them as provinces fall, 12.0 ms an hour to 10.9.

  The day about 1,070 ms to about 900 on the quiet machine, 1,790 to 1,370 on the busy one.
  **What the look also found, and left**: the unit AI's hour is as long as its longest country's pass, and the
  passes are uneven - Germany's 77 ms in one hour of a day, the Soviet Union's 40 in another - so more threads give
  nothing more there, and the next gain is those passes' own work (the sea targets, the sealift, the routes found
  for the land block); the table of distances by sea is measured a row at a time as rows are first asked for,
  about a second in all over a game's first days, which the map cache's `navaldist.bin` could give at once; and the
  units' movement itself, a unit after another by the original's order.
- **A decision that stopped the game for 2.7 seconds, the same day**: ten days further into that war the profile's
  slowest hour was 15:00 on 7 July 1941, all of it Germany's `case_anton` - Vichy's land handed over a province at a
  time, the supply network made whole again for most of them. A block of script over a set of provinces is one run
  of hand-overs now, as an annexation's walk already was, and the AI's answer to a lost province is not asked where
  no enemy stands in it (`docs/replay.md`, section 3): 50 ms, the hash the same every midnight. `profile` names the
  decisions that took longest and what the steps of any hour over a fifth of a second were, which is how it showed.
- **The day's pass, looked at the same day** in that war and in BlackICE's first weeks, by a sample of the
  processor's time. It is many small steps and no large one: under BlackICE about 215 ms of a day, the triggered
  modifiers' test 15% of it, the upgrades 9%, the units' upkeep 8%, the countries' modifiers made again 7%, the
  supply pass 6%, each province's day 5%, and a dozen steps of 2 to 4% - the undergrounds, the revolt roll, base
  crowding, the AI's strategies, the war record, the pacts' expiry, the surrender's count. Three of them walked what
  they need not have, and are mended, the hash the same every midnight on the four runs above:
  - **whether a water is closed** asked the defines by name for each of the five canals, at every step of a
    convoy's way and of a fleet's: read once now and kept until a define is set (`CClosedWaters`). A tenth of the
    base game's day's pass, through the convoys' routes;
  - **`lost_IC`'s count** walked the whole map for each country, and walks the country's own provinces
    (`CWarRecord.CountLostIc`);
  - **a country's undergrounds** were found by walking the whole map for each country each day; the provinces whose
    underground has an owner are gathered once and kept until one is given an owner or loses it
    (`CUndergrounds.Of`).

  - **the countries' economy**, the largest line of the day's pass (`CStockpile.AddHomeProduction to
    CExile.HoldPool, country by country`), was by the sample two fifths the upgrades, a quarter the reinforcement,
    a tenth the convoys and the rest the trade routes and small things. The upgrades asked each brigade's level of
    each of its technologies by name every day, where nearly every brigade is level with its country: a brigade keeps
    its levels in its type's order until one changes (`CSubUnit.LevelsInTypeOrder`), and its build cost is worked
    out once a brigade, not once a technology. The reinforcement asked how crowded a fleet's or an air group's base
    is - a count of every unit in the game, once a country - before knowing whether any of its ships or wings was
    short; it asks when the first is. With the closed waters, which were most of the convoys' part: **the step 38 ms
    a day to 28 under BlackICE, 18.5 ms to 11.4 in the 1941 war.**

  The hour that turns a day: 121 ms to 102 in the 1941 war; under BlackICE 191 ms to 174 on the mean of three
  rounds (an earlier two gave 208 to 179). BlackICE's whole day moved within what the machine varies by - 734 to
  782 ms before, 717 to 762 after - the day's pass being a fifth of it.
  **Left, each small**: the reinforcement's count of bases still walks every unit for each country with a ship or
  a wing short, which a count kept for the day would want every change of base, carrier and brigade told to it;
  the pacts' expiry asks five lists for every pair of countries (3%); and the triggered modifiers' test is the
  conditions' own time now, with no one thing in it.
- **The unit AI's passes, looked at again once warm** (ten days into the 1941 war, ten days sampled): the
  processor's time is spread - the routes found 16%, the sealift 15%, an area's scores 9%, the sea targets 10%, the
  hold list 7%, the land attack 7% - and no function holds more than 6% of it itself. So there is no cheap gain
  left in them as there was in the rebuilds; each would be a change to that part's own working.
- **Every export ran its libraries as debug code until 2026-12-06** - found on re-running the comparison with the
  original of 2026-11-19, after a tester's word that the game "feels slower even at the start date". Godot exports in
  a configuration of its own name, `ExportRelease`. `Godot.NET.Sdk` optimises the client's project for it; the plain
  .NET SDK, which knows `Release` alone, built `OpenHOI3.Sim`, `Content`, `Interface` and `Lua` beside it with no
  optimisation - in every export, the released 0.1.2 among them, read from each assembly's own `DebuggableAttribute`.
  `Directory.Build.targets` optimises them for that configuration now. Measured that day on the user's machine - 32
  logical processors - from the save of 1 January 1936 as Germany, the base game, 200 seconds at the top speed, one
  program at a time, this engine's by `--perf=200`:

  | | days a minute | |
  | --- | --- | --- |
  | the original | 118 and 118 | 9,446 and 9,491 hours; by the minute 104 to 129; about two and a half processors busy, its window behind others |
  | an export as they were | 98 and 108 | 7,797 and 8,678 hours; 130 and 131 frames a second |
  | an export with its libraries optimised | 172 and 172 | 13,776 and 13,752 hours; 135 and 133 frames a second |
  | the editor's Godot, `-p:OpenHOI3Fast=true` | 144 and 163 | 10,336 and 11,751 hours in three minutes; the first run beside two other programs' work |

  And BlackICE's working copy, a new game as Germany from one seed, 200 seconds: **an export as they were 41 days a
  minute, optimised 63**. The original was not run under BlackICE that day. So an export was the slower of the two engines in the base game, by a tenth to a sixth, and is the faster
  by about a half; **and the "100 days a minute against the original's 106" of 2026-11-19 was an export's, where the
  138 of the same day was the fast build's** - the gap between those two was this, and was not looked at.
  *Not the same in the runs*: an export carries .NET 8 and the editor's Godot runs the machine's .NET 9; an export's
  window was 1920 by 1080 and the editor's 1760 by 990; the original's camera stood over open sea, where a save
  loaded without a hand on the mouse leaves it, and this engine's over Germany. The original's frames were not
  counted.
- **The Wiki's polish round of 2026-12-05 left the hour as it was**, measured before and after on the fast build,
  three runs each, alternated: sixty days from the base game's 1942 save 425 ms a day against 426, from BlackICE's of
  1948 2,915 against 2,914, every run of a save ending on the same state's hash in both builds - the record's new
  columns and its battles' countries kept by side cost nothing that shows. Its loads the same, BlackICE's 1952 save in
  16.3 s. What moved is the Wiki's own: its warm-up on that save 3,357 ms before the round and 3,593 after it, and
  then, measured again on its own, 3,516 to 3,364 once a `battle_unit` row's side was worked out once for the whole
  table; the list of countries 17 ms after the
  warm-up against 61, for its new chart of the armies (`wiki.md`, sections 4 and 5).
- **The Wiki's second polish round, 2026-12-06, was not timed against the hour**: its changes read the record and add
  nothing to what it writes. Its own costs, on BlackICE's 1952 save (`wiki.md`, sections 4, 5a, 5b and 7): a battle's map, once it showed
  the engagement of most units and every attack's arrow, read every unit's road again for each engagement - battle
  111221's scene 189 ms - and reads each once for the scene and finds a place by halving since, 6 ms, its page made
  warm 488 ms to 306; the "For other uses" hatnote's names, made with the search's index (about 0.4 s) and never made
  again for a page; the order of battle's tree, 2,567 boxes, laid out in 0.1 ms as it opens and 2.7 ms all open, the
  chart painter passing over the shapes outside its clip.
- **Drawing is already C++** - it is Godot's renderer. The client's C# builds and sets nodes.

## 3. What C++ would buy, part by part

| part | its share | what C++ would give |
| --- | --- | --- |
| the AI's Lua - trading, the ministers | large | **nothing** for the interpreter; a thinner bridge perhaps a tenth to a third of the bridge's own share |
| the unit agents, routes, supply, battles | large | **about 1.3 to 2 times**, and most of that from laying the data out as arrays of plain values, which C# can do too |
| the day's pass - production, supply, convoys | the 90 ms hour | the same; **running it off the frame's thread** is worth more than the language |
| reading an install, the interface's text | start-up, or a frame | nothing that shows |
| the GC's pauses | already few | gone, but little is left of them |

**For a whole hour that comes to about 1.2 to 1.4 times, with the Lua as it is** - an estimate from what code of this kind
usually gains, not a measurement. Most of it is to be had without changing language:

- the simulation on a thread of its own, which every screen reading the state would have to allow for;
- the day's pass spread over the hours, or run side by side as the hour's trading and the ministers' scripts already are (`CAiWorkers`);
- structs, spans and kept scratch arrays in the hot loops, as `CRouteScratch` began;
- NativeAOT for the headless tools, which start and run without the JIT.

## 4. What a rewrite would cost

**The size**, counted on 2026-11-05:

| project | files | lines |
| --- | --- | --- |
| `lib/OpenHOI3.Sim` | 596 | 74,300 |
| `lib/OpenHOI3.Interface` | 170 | 20,868 |
| `src` | 147 | 26,130 |
| `lib/OpenHOI3.Content` | 119 | 16,164 |
| `lib/OpenHOI3.Lua` | 78 | 5,911 |
| `tests` | 214 | 47,622 |
| `tools` | 62 | 13,351 |

The tests (2306) and the savegame tool are what tell a port it is right, so they would have to come along or be driven
across the boundary.

**Godot in C++ is GDExtension**, through `godot-cpp`: the editor's quick rebuild of C# goes, and builds are slower. **A
hybrid avoids most of it** - the simulation a native library, the client, `Interface` and `Content` left in C# - at the
price of every screen reading the game state across a native boundary.

**Determinism leans on .NET's own behaviour in places a port would have to copy exactly**, counted in `lib/OpenHOI3.Sim`
on 2026-11-05:

- **12 `.Sort(` calls and 10 `OrderBy`.** .NET's `Sort` is an introsort and not stable, `OrderBy` is stable, and
  `std::sort` is neither of them. Wherever two equal entries can decide something, a port has to copy .NET's algorithm
  step for step - as `CStdSort` copies the original runtime's.
- **107 `Dictionary` and `HashSet` made.** Enumerating one follows the order things were added while nothing is removed,
  which .NET does not promise; `std::unordered_map` follows nothing of the kind. Any enumeration whose order decides
  something is a desync between the two versions.
- **96 `float` and `double`.** Mostly at the Lua's edge and in the air window's cone, kept in single precision as the
  original works it - deliberate already, and to be kept deliberate.

## 5. Why comparing the two later is cheap

The check a port needs is built:

- **`CHasher` is FNV-1a over whole numbers and text**, with no .NET hash in it, so a C++ simulation can give the same
  hash of the state each midnight (`docs/replay.md`, section 5).
- **A recording holds the AI's commands and draws**, so a C++ simulation can play a C# recording and be set beside it
  day by day, as `OpenHOI3.SaveCheck replaycheck` sets a game beside its replay - without its own AI, and without
  anything built on the C++ side but the rules.
- **`OpenHOI3.SaveCheck` sets the game beside the original's own saves**, which judges both versions alike.

So a port can be proven like for like, a part at a time, which is the reason to wait for a finished game: then there is
one fixed set of rules to port and recordings that hold for it.

## 6. What would decide it

1. **No whole rewrite.** If it is tried, it is the simulation alone, `lib/OpenHOI3.Sim`, behind the hashes of section 5,
   and the client, `Interface` and `Content` stay C#.
2. **A profile of the finished game first.** A port is worth it only if the C# simulation's own share - not the Lua's,
   not drawing - is still above about half an hour's time after the cheaper things of section 3. The guess on
   2026-11-05 is that it will not be.
3. **The cheaper things first**, since they are larger: the simulation off the frame's thread, which ends the stop once
   a day; the day's pass spread out; plain-value data in the agents and the route finder.

## 7. Habits that keep a port cheap meanwhile

These make the C# version sturdier too, so they are worth keeping whether or not a port comes:

- **No decision rests on the order a `Dictionary` or `HashSet` is enumerated in.** Sort, or keep a list beside it.
- **A sort whose equal entries can decide something says so** - stable, or the original's `CStdSort` where the original
  sorts with `std::sort`.
- **`CStateHash` covers every part of the state**, so a difference shows on the day it happens.
- **A recording or two is kept at each finished milestone.** They lapse when the rules change, so each serves that
  milestone's comparison alone, and are kept outside the repository.

## 8. Larger changes, were the original's order set aside

Written 2026-12-04, on the user's question: could a change of architecture, or another large one, make the game
faster, **leaving aside that it plays as the original does**. **Nothing here is decided and nothing is built.** Every
gain below is a guess from the shares of section 2, not a measurement, and is marked so.

Everything in section 2 was held to one rule: the state's hash the same every midnight. That rule is what made each
of those changes safe, and it is also what rules out the ones here - each of them changes *when* something happens or
*what it reads*, and so what the game does.

### 8.1 What there is to gain from, by two profiles

Two profiles of section 2 do not point the same way, which is the first thing to know: the base game's war of June
1941 (2026-12-03, after that day's changes) and the user's BlackICE save of July 1939, with 3,007 divisions
(2026-11-26, before them - its shares are as they were then).

| | a war of June 1941, the base game (about 900 ms a day) | BlackICE in July 1939, a large world (about 2.3 s a day) |
| --- | --- | --- |
| the units' movement, with the supply network made again as provinces fall | about 29% | 6% |
| the unit AI | about 25% | 13% |
| the ministers' scripts | small | 14% (production 10, foreign 4) |
| what countries know | about 10% | 4% |
| the day's economy, country by country | about 1% | 10% |
| the hourly organisation | - | 9% |
| the orders drained, the AI's decisions with them | - | 7% |
| what the hour that turns a day adds, all told | about 8% | - |

A dash is a share not taken for that profile. In the base game's war three steps are two thirds of the day. Under
BlackICE with a large world nothing is above a seventh, and a sample of the processor's time names no function above
6%: there the time is everywhere, in work done once for each country, unit or brigade.

### 8.2 The possibilities

**1. The AI on a clock of its own.** The unit AI runs for every country every hour, and the hour waits for the longest
pass - Germany's 77 ms in one hour of a day, the Soviet Union's 40 in another. It could instead think for each
country every few hours, oftener for one at war, on threads that do not hold the hour up, its orders arriving some
hours after the state they were made from.

- *What makes it possible here*: the AI already changes the game only by commands, and a replay and a machine
  following another's game play back what was posted and run no AI. So neither needs the AI to come out the same
  twice.
- *What it needs*: a state the AI can read while the hours go on - a copy made as it starts, or the parts it reads
  kept from being written under it. How large that copy is was not measured, and it is the cost of the whole idea.
  A decision of the AI's that one of the game's own passes calls (`CReplay.RunCalledStep`) cannot wait and stays
  where it is.
- *What it gives up*: the AI's order of thinking, which is the original's; a game saved and loaded playing on as it
  would have, unless what the AI has in hand at a save is dropped or written; and the three-way check of the passes
  (side by side, `inturn`, `firstlate`), which proves today that the threads change nothing.
- *A tamer form*: orders made from the state of hour H always arrive at hour H + k. The same game twice gives the
  same orders, so the checks hold; the copy is still needed.
- *Guess*: most of the unit AI's share, so up to a fifth or a quarter of a war's day; less under BlackICE.

**2. Every country reading yesterday's figures.** The day's pass, the hourly organisation and the triggered modifiers'
test go country by country, and a country reads what the one before it has just written - a province's revolt risk
reads its holder's modifier after that holder's rebuild, and a condition can write the state it asks about. That is
why they were not run side by side (section 2). Were each step to read a frozen set of figures - last hour's, or
yesterday's - and write only its own country's, every such step could go over all the cores.

- *What it needs*: each step's reads and writes sorted out, and the writes across countries (a trade, a lend-lease
  delivery, a convoy) gathered and applied afterwards in a fixed order. The game stays the same twice over, so the
  hash still proves a later change; it only stops being the original's.
- *What it gives up*: the original's order within a day, in every step it touches, and with it the save checks of
  those steps to the thousandth - a figure that depends on who went first comes out a day apart.
- *It does not fit a switch*: it changes the shape of the pass itself, so an engine with it and one without are two
  passes to keep.
- *Guess*: these steps are about a quarter of that BlackICE day and a tenth of the base game's war. On eight cores
  perhaps three or four times on what is spread, the uneven countries and the gathering held against it.

**3. Hand-overs gathered up.** Each province that changes hands makes the supply network again, whole, and what
countries know with it - about twelve makings a day in the 1941 war, most hours in a hard one. What countries
know is already made once for an hour's hand-overs, and the network is made when it is next read, about once in two
hours there, so gathering by the hour gains little; they could be made once a day, or only the part around what
changed.

- *What it gives up*: a province taken joins its taker's supply at the next midnight and not at once, and a unit
  that would have been in supply at once is not until then. Making only the part that changed keeps the original's
  result, and is the harder work: the network is a walk out from each depot, and what a change reaches is not local.
- *Guess*: perhaps half of the movement's and the knowledge's share in a war, so about a fifth of that day; little in
  peace or under BlackICE's profile.

**4. The scripts reading the state as data.** The ministers' scripts are the interpreter's own time, and LuaJIT's
compiler loses to its interpreter because every call into our classes ends what it is compiling (section 2). Were
what the scripts read - a country's figures, a unit's, a province's - laid out as plain memory the compiler can read
through, with calls kept for what changes the game, the compiler could be turned on.

- *What it needs*: the script API's objects made again over that memory, every script of the install and of every
  mod still running unchanged - or it is not the original's modding API any more. The objects made anew at each
  push (6% of that BlackICE day) would go with it.
- *What it gives up*: nothing of the game's order. It is on this list for its size, not for parity.
- *Guess*: up to twice on the scripts' share, so some 7% of that BlackICE day - and it may be less, since nobody
  has seen these scripts compiled.

**5. The state as arrays of plain values.** Units, brigades and provinces as rows of numbers found by index, where they
are objects found by reference and often by name. Section 3 puts it at 1.3 to 2 times on the agents, the routes,
supply and battles, and it is the one change that helps where the time is everywhere, as in BlackICE's large world.

- *What it gives up*: nothing of the game's order; the hash would prove it a part at a time.
- *What it costs*: most of `lib/OpenHOI3.Sim` touched. It is the rewrite of section 4 in all but the language.

**Also thought of, and put lower.** *Routes found once for many*: units of one country bound for one place share a
route, or the map is routed by region first - the routes are a sixth of the unit AI's time, and equal routes would
be chosen differently. *A coarser game far from any war*: countries at peace run their AI and their day less often -
it changes results most and saves least where it matters, since a war is where the time goes. *The day's pass spread
over the hours* (section 3): no faster, only evener, and since the hours run beside the frame the map no longer stops
for it.

### 8.3 What they cost: the check

The code is the smaller part. Every gain of section 2 was proven by the hash, day for day, and every rule by a save
of the original's to the thousandth (`docs/savecheck.md`). A change that is allowed to play differently has neither
for the parts it touches. What would stand in their place:

- **many headless games set beside each other** - whether Germany is in Paris by the summer of 1940, when the Soviet
  Union falls or holds, what each major's industry is in 1942 - over enough games to tell a change from chance;
- **BlackICE's balance looked at again**, since the mod is tuned on the original's order;
- **the faithful engine kept as it is**, to measure against and to play.

### 8.4 Where they would live

What goes beyond the original belongs to the enhanced mode (`docs/enhanced.md`). Possibilities 1 and 3 can be rules a
mod switches on, the faithful game left as it is. Possibility 2 cannot be a switch. Possibilities 4 and 5 change no
rule and would serve both.

### 8.5 What would decide the order

**What is to be faster**, which was asked and not yet answered: the top speed of the base game in a war - then 1 and 3
first; BlackICE with a large world - then 2, 5 and 4, in that order of gain for cost; or the evenness of the clock,
which the hours beside the frame have largely given already. And **a profile of the game that is to be faster**, taken
first: the two above are a few days each, one of them older than the changes of 2026-12-03, and neither is a late war
under BlackICE, which is likely the slowest game there is.

## 9. Loading a save

Profiled 2026-12-04 on a BlackICE game run headless from 1936 with a quarterly save, on the user's question whether a
load could be faster: `CSaveLoader.Load` of the 1 January 1943 save, 120 MB, took **38 s**, and the 1 January 1942 save,
98 MB, 19.6 s - a save a fifth larger taking twice as long. Two causes held more than half of it, and both are mended
with nothing in the game changed:

- **The generator was moved on draw by draw.** A load seeds the game's generator with the save's `seed` and moves it on
  by the save's `count` (`compatibility.md`, entry 15), and `CRandom.Skip` made every one of those draws: 1.87 billion
  for the 1943 save, 1.08 billion for 1942, 8,315 for the start - **16 s** of the 38, and growing with every year played,
  faster as the war spreads. Now it makes only the twists, one for each 624 draws, which leave the state the draws would
  have; and the twist, which every draw uses too, is written with no branch and eight words at a time where the processor
  can. The skip of the 1943 count takes 0.28 s. It cannot jump further: the original's twist tests two bits of a word
  together (`CRandom`), which makes it no linear map, so the Mersenne Twister's jump-ahead does not hold for it. The
  draws are those of the twist written plainly (`RandomSkipTests`, against a copy of the old code).
- **The rules were read again for each technology.** `CTechnologyReader` asked `CRulesReader.Has` twice for every block
  a technology gives a unit type, and each asking found, read and parsed `common/openhoi_enhanced.txt` again: **5.7 s**
  by the profile, and the world's making - which a new game does as well - went from 9.6 s to 2.3 s once the two were
  read once. Only an enhanced mod paid it: with no such file the asking ends at the file's not being there.

After both, on the same build of everything else: the 1943 save in **9.8 s** and the 1942 save in **8.5 s**. Nothing in
the game changes: every midnight's hash, the generator's among its parts, the same without and with the two - two days
from that save and three of a new BlackICE game, on a build of the Wiki's branch with the same two commits. What is left,
largest first: the save's parse into a tree (2.1 s, 2.3 GB allocated), the world's making from the install (2.3 s), the
statistics' packing and the record's unpacking, and the countries and units. Not yet looked into.

**Found on the way, and mended**: the writer put the draws in `count` cut to 32 bits (`CSaveWriter`), so a save made
past 2,147,483,647 draws held a negative count, and its load moved the generator on by nothing - a game saved and loaded
then rolled otherwise than one played on. That BlackICE game passes it during 1943 (1.87 billion on 1 January, 0.79
billion more in 1942). Now `count` is written whole, on the user's word: the original throws it away, so
a save with a larger figure loads there as any other (`compatibility.md`, entry 15).

## 10. The save's text read as it streams

Measured 2026-12-10 on BlackICE's 1960 save, 331 MB, headless, Release, .NET 8's workstation GC. A load read the save's
bytes whole, made them a string of twice their size, cut that into a list of tokens and built the tree from it: the
tree alone 1,649 MB, 8.7 million nodes, each with a list of entries whether it had any or not, every key and value a
string of its own - 382 MB of them the record's base64, two bytes a letter. The parse peaked at 3.8 GB of RSS and
allocated 4.6 GB.

Since then the reader takes the text a token at a time (`ClausewitzTokenizer`; `mechanics/clausewitz.md`, section 1):
from the file, or from a compressed save's zip entry, through a buffer of 65,536 characters, with one token of
look-ahead. Nothing holds the whole text. A block's entries are listed once it closes, in a list of their number. A
scalar has no list. A word of up to 32 characters is one string for all its repeats. A bare word over 1,024
characters is kept as its bytes, and the statistics', the combat reports' and the record's years are decoded from
them with no string made (`CSaveStatistics.Bytes(ClausewitzNode)`). The same reader serves every file of the install.

The loader also lets go of each of the save's top-level entries once it has read it (`CSaveLoader.Load`). The tree
then shrinks as the state grows, and what is read after the loop is kept by its own reference.

| the 1960 save | before | the reader streams | and lets go |
| --- | --- | --- | --- |
| the parse alone: time | 2.79 s | 1.62 s | |
| its peak RSS | 3,815 MB | 1,117 MB | |
| its peak managed | 3,089 MB | 860 MB | |
| allocated | 4,606 MB | 1,190 MB | |
| the tree, live | 1,649 MB | 866 MB | |
| the whole load (`CSaveLoader.Load`): time | 24.3 s | 23.6 s | 23.0 s |
| its peak RSS | 8,590 MB | 7,262 MB | 6,658 MB |
| its peak managed | 7,199 MB | 7,031 MB | 6,186 MB |
| allocated | 25.3 GB | 20.0 GB | 20.0 GB |
| live after it | 3,373 MB | 3,283 MB | 3,283 MB |

The live state after a load is 90 MB smaller because the strings it keeps from the tree are now shared. The base
game's 1942 save, 21 MB: the parse 356 ms to 285, its peak RSS 453 MB to 169, the tree 165 MB to 85; the load's peak
RSS 868 MB to 515. Every text file of the install parsed one after another - 60,540 files, 252 MB, mods included - 2.3 s
to 1.25 s, allocating 5.1 GB to 1.46 GB. A new game's start - inputs, world and two days, the median of five - the
base game's 3.74 s to 3.64 s, BlackICE's (of three) 8.2 s to 7.9 s, with the same hash and the same reports.

**Nothing read changes**: on the 1960 save and on the base game's, the state's hash after the load is the same and its
reports are the same, line for line - 350,394 of them for the 1960 save. The base game's 1942 save and BlackICE's 1952
save are written back byte for byte as before (`savecheck.md`, `write`). Their records come back the same as before
(`playthrough`), the `decision` table's known difference included. A compressed save loads to the same hash as its
plain text. `ClausewitzStreamTests` reads its texts both ways, buffers from one character up.

**What is left of the peak**: the tree is still a node of 48 bytes for each entry, about 400 MB of the 866. Struct
nodes in arrays would take that down, but every reader of the format (156 files) asks the node for its key, value and
list. The record is written near the top of a save, so it is unpacked with nearly all of the tree alive beside it.

## 11. The playthrough record's memory

Measured 2026-12-10 on BlackICE's 1960 save, headless, Release, .NET 8's workstation GC, the save's text read as it
streams (section 10) in both builds; the record is 56 million rows in 65 tables (`mechanics/playthrough.md`, section 4).
Three changes, each its own commit: the record read from the save in one pass straight into its columns (4.1); each
index packed into four columns where it was a list a value (4.2); and the columns and indexes in chunks of 16,384 rows,
in the client in a file of the game's own, mapped (4.3).

| the 1960 save | before | after, the record in memory | after, in its file (the client's) |
| --- | --- | --- | --- |
| the record read alone (`CSavePlaythrough.Read`): time | 9.7 s | 2.8 s | 2.6 s |
| its allocation | 14,713 MB | 1,699 MB | 177 MB |
| the process's peak RSS meanwhile | 8,494 MB | 2,873 MB | 2,894 MB, 1,575 of it the file's |
| the managed heap the record holds | 1,959 MB | 1,617 MB | 98 MB |
| the whole load (`CSaveLoader.Load`): time | 22.2 s | 16.9 s | 17.6 s |
| its peak RSS | 7,232 MB | 4,274 MB | 4,246 MB |
| its peak managed | 6,957 MB | 3,773 MB | 2,014 MB |
| allocated | 19.7 GB | 6.7 GB | 5.2 GB |
| live after it | 3,237 MB | 2,897 MB | 1,378 MB |
| RSS after it, a full collection made | 6,983 MB | 4,185 MB | 4,180 MB: 2,587 the process's own, 1,576 the file's |
| after eight Wiki pages twice: live | 4,196 MB | 3,857 MB | 2,337 MB |
| and RSS | 6,061 MB | 4,809 MB | 4,819 MB: 3,201 own |

The file is 1,600 MB. **Its pages count in the resident set while they are touched**, as file pages: the RSS after a
load is no smaller with the file than with memory. What differs is whose they are - the system writes a file's pages
out and takes them back when memory is wanted, where the process's own could only go to swap - and the managed heap,
1.5 GB smaller, which the collector no longer walks or keeps room for.

**Where the before's time and memory went**: each year's bytes an array of its own (before the reader streamed, its
letters were first copied as strings three times); each block inflated into a stream that doubled, then every figure
copied into arrays of the year's; every row an array of its own; every column grown by a quarter at a time past 65,536
rows, so copied some twenty-five times; and 4.52 million lists - a million of them of one row - each grown from four. After: the letters decoded and inflated through two buffers kept from year to year, the rows read straight
into columns made long enough at once, and the indexes packed in one pass each.

**What it costs**:

- **The Wiki's pages**, cold and warm - `main`, `war/5`, `battle/222622`, `country/USA`, `country/GER`,
  `battles/war-5`, `campaign/222622`, `oob/GER` - are the same pages, their HTML hashed alike, in the same times but
  one: the first visit of `battle/222622`, 0.86 s before, took 1.5 to 1.6 s after, in memory and with the file alike.
  **It is the collector, not the record**: the smaller heap reaches its budget sooner, and a background collection of
  the whole heap falls inside that page, where before it fell later. With a full collection made before each page,
  the cold pages take 5.6 s, 1.79, 0.86, 0.72, 0.51, 0.26, 0.20 and 0.14 before and 5.8, 1.80, 0.85, 0.71, 0.49,
  0.24, 0.20 and 0.11 with the file; the warm ones within 40 ms of each other.
- **The record's own reads**: a million questions of an index by a value 147 to 153 ms before; 147 to 153 found by
  halving among the sorted, which is why the values are found by their slots (4.2): 76 to 97 ms. A column read through
  is 1 to 2 ms a million rows in both, ten million rows read at random 62 to 77 ms before and 74 to 87 after.
- **The game's speed at the top speed, headless** (`savecheck.md`, `profile`): BlackICE's 1960 save three days, 12.3 s
  a day before, 11.9 with the file and 13.8 in memory; the base game's 1942 save ten days, twice round, 690 and 918 ms
  a day before, 691 and 699 with the file, 704 and 754 in memory - the machine shared with other runs, and no
  difference above its noise. The state's hash the same at the end of every run.
- The client at the top speed for a minute on the base game's 1942 save (`--perf=60`, built with `OpenHOI3Fast`): the
  file 1,876 and 723 hours in two runs, memory 789 and 942 - other games running beside it moved the figures more than
  the store did.

## 12. The memory a load leaves: given back

Measured 2026-12-10 in the client, with its window, on BlackICE's save of 1960, on top of sections 10 and 11: the
editor's binary, which runs .NET 9, built with `OpenHOI3Fast`, then a minute at the top speed (`--perf=60`). The
resident set below counts the record's mapped file (section 11) as well as the process's own memory, so the process's
own - its anonymous pages - is given beside it.

A long game's load allocates several times what it keeps, and the runtime's collector grows its heap to do it. Then it
keeps what it freed committed until the game's own allocations have used it again: after the load the collector held
3.1 GB from the system for a heap of 1.6 GB.

**One collection after the load, behind the loading screen, gives it back** (`CMemoryReturn.GiveBack`, in
`Main.StartSession`): every generation compacted, the large objects with them, and every free part of the heap
decommitted - `GCCollectionMode.Aggressive`, with `GCSettings.LargeObjectHeapCompactionMode` set to compact once. It
runs before the session's hours begin, so no worker is running. It stops every managed thread, the main thread among
them, so the loading screen stands still for it: 1.0 s on this save, 0.2 s on the base game's 1942 save. It is skipped
while a playback's seek crosses from save to save. The same is done on the way back to the menu
(`Main.ShowFrontEndLoaded`), where the game left is freed by then.

| BlackICE's 1960 save, the client | before | the collection |
| --- | --- | --- |
| the load's peak RSS | 6,751 MB | 6,067 MB |
| RSS as the game comes up; its own of it | 6,090 MB; 3,844 MB | 4,696 MB; 2,450 MB |
| RSS over the minute; its own of it | 5,087 to 6,751 MB; 3,844 to 4,495 MB | 3,898 to 6,067 MB; 2,450 to 3,811 MB |
| the collection: time; the collector's committed | - | 990 ms; 3,080 to 1,645 MB |
| from the engine's start to the map modes made | 22.1 s | 22.0 s |
| game days in the minute | 5.2 | 5.3 |

Over the minute the game's own allocations grow the heap again, by about 1.3 GB between full collections, so its own
memory climbs back towards where it stood; it starts 1.4 GB lower and stays about 0.7 GB under. **The longest frames
are full collections** in both columns: one of the two in each minute held the frame for 663 and 578 ms. That is
there with the collection and without it. Before section 11, with a heap twice the size, none did.

**The export**, which ships .NET 8, on the same save: the collection 1,037 ms, the collector's committed 2,980 MB to
1,647; its own memory 2,418 MB as the game comes up and at most 3,745 MB over the minute; the load's peak RSS 5,992
MB. Its one full collection in the minute held no frame (59 ms).

**Found on the way: the game left was kept alive at the menu.** `CMusic` kept the question of which country is played,
a closure of `Main.StartSession` that holds the whole game, after `LeaveGame`. A heap dump at the menu after a resign
showed it as the one root of the game's state. It is let go of now with the game: the base game's 1942 save left a
heap of 765 MB at the menu before, the front end's own and the game's, and 337 MB after.

**.NET 8, which an export ships, leaves the large objects' holes.** Its aggressive collection does not compact them
unless asked: on the export, the 1960 save's heap after it was 4,768 MB, 1,257 MB of it free space between objects,
where .NET 9's was 3,511 MB. Asked to compact them once, .NET 8's is 3,512 MB with none free, in 1.7 s where it took
1.6 (both figures before section 11). Two aggressive collections in a row leave the 1,257 MB as one does.

**Where a setting of the collector would be read.** An export's host reads the runtime's configuration beside the
game's assembly (`OpenHOI3.runtimeconfig.json`, which the project file's `RuntimeHostConfigurationOption` items
write), on Windows as on Linux. The editor's binary, which every run from VS Code or the editor uses, hosts .NET by a
configuration of its own (`GodotPlugins.runtimeconfig.json`, in the editor's folder): it reads none of the game's, and
it takes the newest runtime installed. The runtime's variables (`DOTNET_GCConserveMemory` and the like) reach both.
The collection needs neither: it is code, the same in both. The log line of each collection says the runtime and its
collector's settings.

**What was tried and not taken**:

- **The collector set to conserve memory** (`System.GC.ConserveMemory` = 5), which compacts its oldest generation
  where much is freed. Before section 11 it lowered the load's peak by about 1.5 GB and play by about 0.7 GB more. On
  top of section 11, with the collection: the load's peak 5,912 MB where 6,067; its own memory in play up to 3,479 MB
  where 3,811; but three full collections a minute where two, two of the three holding the frame for 580 and 540 ms,
  and the load a second longer (23.2 s and 23.1 s with it, 22.0 s and 22.1 s without). Alone, it gives back nothing
  of what the load left (3,598 MB its own as the game comes up).
- **The older collector with segments** (`GCName` = `libclrgc.so`, `clrgc.dll` on Windows), shipped with .NET 8 and 9
  in the shared runtime and in an export. Before section 11 it peaked lower, 9,202 MB where the regions collector
  peaked at 10,494, but kept as much after the load, and in play its full collections held the frame for 949 and 396
  ms in two runs. The file's name differs by system, and the runtime does not start where it is missing.
- **A collection when the Wiki closes, or when it lets its indexes go** (section 20). With the game's hours free to
  run, a blocking collection would hold the frame for a second where the player sees it. What the Wiki lets go of is
  collected by the next full collection, within half a minute at the top speed, and its room is used again by the
  game's own allocations.
- **Not tried, for what each does by design**: server collection, which keeps a heap and its budget for each core; a
  hard limit on the heap, which fails a load that needs more; the concurrent collection off, which makes every full
  collection in play hold the frame.

**The savegame tool** gives back after the load in `headless` and `profile`, the two commands that play on for long
after a load. The midnight hashes of `headless` are the same with it and without: three days from the base game's
1942 save, two from BlackICE's 1952 save.

## 13. One game held at a time through a load

Measured 2026-12-10 in the client, with its window, on BlackICE's save of 1960, on top of sections 10, 11 and 12: the
editor's binary (.NET 9) built with `OpenHOI3Fast`, the process's peak resident set (`VmHWM`) over the whole run.
**Wherever the client loads a game while it still holds another, it held both through the load**, and a load's peak
is several times what it keeps (section 12). Four such places, each found by counting the game states alive at every
load's start after a full collection, and the roots of those that should have been gone read from a heap dump:

- **A game recorded beside its saves** (`replay.md`, section 10.2) is loaded a second time, from the save it was
  written as or the save it goes on from. `Main.BeginRecording` held the first game - and Play's front end, with its
  world - until the second was made. Now, once the save's bytes are in hand, the first game's Lua and record are
  closed and nothing holds it: `BeginRecording` takes the game by reference and gives it back as the game loaded,
  Play reads what it needs of the front end and lets it go, and `--load` with `--recordreplay` lets go of the
  switches' game the same way.
- **The map's surface** outlives every view of the map (`CMapSurfaceKeeper`) and kept the last view as its holder,
  with the questions that view had given it - which provinces are known well, which selected, which trees snowed -
  and through them the view's game. The lobby's view kept the save it showed alive through that second load. A view
  freed now lets go of the surface, the surface keeping the answers its questions gave as figures, so what it draws
  meanwhile is the same (`CMapSurface.LetGo`).
- **The game left at the menu**: the interface outlives the session (the front end and the next game are given it
  again), and the session set on it the question of whether one of its windows is being typed into
  (`CGuiContext.TypingElsewhere`) and never took it off. It kept the session and its game alive through the next load
  - after section 12's mending of the music, which was the other root - and the next session, which sets its own only
  where none is set, asked the dead one's Wiki. The session takes it off as it leaves.
- **A game loaded in the place of the one played** - a playback crossing into its next recording or seeking back, a
  game between machines brought into step (`Main.LoadNetGame`): the session given way to, what it left for the next
  and the music held the old game through the load. Now the notes it carries over are taken first, and nothing else
  of the old game is kept; the music plays on and picks no song until it is given the game loaded, which it now is -
  until then it went on asking the old game for the rest of the session (`music.md`, *Ours*). The music's question of
  who plays no longer shares a closure with the game made (`Main.PlayedCountry`).

Also: the front end's content no longer keeps the world it made after handing it to the front end
(`CFrontEndContent.TakeWorld`), so a save loaded in the lobby lets the start's world go.

| BlackICE's 1960 save, the client, peak RSS | before | after |
| --- | --- | --- |
| `--load` alone | 6,062 MB | 6,053 MB |
| `--load` with `--recordreplay` | 10,017 MB | 7,812 MB |
| the same, a day run after it | 9,852 MB | 7,800 MB |
| the lobby: the save loaded and Play with the rule to record, resign, the save loaded again and Play | 13,515 MB | 8,948 MB |
| a playback across one load (`--replay=` of a chain of two recordings, a day each) | 8,733 MB | 8,080 MB |

Counted at each load's start in the lobby's run: before, the first recorded load found the start's world and the
lobby's game alive beside it, and the second round three games - the game left, the new lobby's world and its game;
after, none but the lobby's world as a save is loaded into it. At the menu after the resign the heap was 1,983 MB
before and 685 MB after. In the playback, the heap after the crossing's load was 3,380 MB before and 1,997 after, and
the resident set as it played on 6.9 GB and 5.5. Before section 11 the same recording load peaked at 20,504 MB, and
9,467 MB with this.

**What is played is the same**: the recording begun from the 1960 save with `--recordreplay` and played a day, before
and after, is the same file byte for byte but for its random name, its start the same save, and the midnight's hash
the same. `--load` alone is unchanged, its peak within the noise.

**Left**: a game between machines brought into step still holds the old game through the load - the host's and the
client's link keep the session they played (`CNetHost`, `CNetClient`, `CNetGame.SaveNow`); it was not run, as two
windows cannot be. The lobby keeps the world it shows while a save is loaded into it, which the lobby falls back to
where the load fails: its heap was 324 MB larger as the second round's save load began than as the menu's world
began to be made. A playback writes the save it crosses into to the system's temporary folder, which is memory where
that is a `tmpfs`.

## 14. A paused frame on a long game

Measured 2026-12-10 in the client, with its window (2556 x 1056), on BlackICE's save of 1960 played as the United
States, the clock paused throughout: the editor's binary (.NET 9) built with `OpenHOI3Fast`, on top of sections 10 to
13 and 20. The same frames felt slow on that save even paused - the map, the pointer over it, the country screens.

**How it is measured.** `--perf=` with a `--click=` script whose `perf:name` steps cut it into phases
(`src/Debug/CFrameLog`, `CFrameSections`; the switch's text above `RunDeveloperArguments`). Each phase is written as
the median, 95th and 99th hundredths and the worst of: the frame's length; **the main thread's work**, its own time
on a processor from one process step to the next (Linux's thread clock), split at the drawing's start and end into
the process step, the drawing and the rest; the engine's own measure of the drawing on the processor and the GPU;
and the parts of a frame timed by name - the session, the map view, the surface, the counters and the province names
drawn, the tooltips, the top bar, the outliner, the battle plans, a country screen, the interface's text boxes and
buttons - each with its calls and what it allocates. At a phase's end the memory allocated a frame, the collections
made, the engine's draw calls and the nodes it calls each frame, by kind. `--perf` turns the screen's refresh off:
with it on, at 180 Hz, a frame of 5.6 ms work took two refreshes, 11.1 ms, which the first runs mistook for the work.
**The writing of a phase is no frame's**: the next is measured from after it, its allocations and collections not
counted. Until section 32 it was the next phase's first frame - its sorting, its walk of every node and the young
collection its 3 to 4 MB of garbage brought on, 35 to 77 ms - so the worst frame of every phase that followed another,
the still phases' "young collections" of 30 to 50 ms below among them, may be the measuring's own; a run of the same
phases standing still had them at 35, 49 and 77 ms before and under 4.5 ms after, with no collection in any.
The scenarios: standing still over the whole world, a continent and Europe close in, panning with the arrows close
and far, zooming in and out with the wheel, the pointer moved over the map with its tooltips, a province selected,
each of the sixteen map mode buttons, the Wiki opened, open and shut, the production screen and the diplomacy screen.
`dotnet-trace`'s thread-time sampling named the suspects; its shares were not taken as figures, as it samples a
thread at its safe points and over-counts managed code - a screen it gave two thirds of a frame took a tenth.

**Where a paused frame went, before.** It was the CPU's, on the main thread: the GPU took 0.4 to 0.9 ms of any frame.
The drawing's submission took 2.1 ms with the map's counters in view (7,486 draw calls), 3.6 ms over the whole world
(1,952 calls - the surface's far view, no counter); the process step the rest:

| BlackICE 1960, before, median ms | work | process step | drawing |
| --- | --- | --- | --- |
| the map standing still, the opening view | 3.6 | 1.5 | 2.1 |
| close in over Europe, the pointer on the map | 4.1 | 2.0 | 2.1 |
| panning close in | 5.5 | 3.4 | 2.1 |
| the production screen up | 13.8 | 9.8 | 4.0 |
| the diplomacy screen up | 15.5 | 11.4 | 4.1 |

Its parts:

- **The engine's call of every interface element each frame.** Godot calls `_Process` of every node that has one, shown
  or not, and turns it on as the node is ready: every text box, button and scrollbar of every window, the shut
  screens' rows among them - 383 nodes on the map, **4,951 with a country screen up**, the production screen's convoy
  rows and the diplomacy screen's countries - and almost none had anything to do. The calls into C# alone were most of
  the country screens' process step. The base game's production screen: 1,754 such calls, 6.2 ms of work where the
  map took 2.8.
- **The leaders' figure** (`CSession.Leaders`): with `show_unit_names` off, every unit of every country walked each
  frame, paused too, allocating its walks - about 1 ms and 330 KB a frame.
- **The pointer's tests**: the map's tooltip and its cursor ask which building's picture and which stack is under the
  pointer, several times a frame, over every building and stack of the game - each building asking the layer whether
  it was shown through the engine and putting its billboard's name together. 0.3 to 0.5 ms and 300 KB a frame.
- **The country screens' own refresh**, every frame as the original's: each decision's `allow` and `potential`, who
  owns a province (a walk of every province), the status lines, the war goals, the faction boxes; the production
  queue, the trades, the convoys' rows asking the engine for each icon's visibility, every theatre's headquarters
  found by a walk of the units. 0.5 to 0.9 ms and 150 to 250 KB a frame.
- **The province names close in**: a thousand names drawn again letter by letter every frame, and the view's tiles
  found with a set made of every pixel's column. About 1 ms and 300 KB a frame panning.
- **The collector**: 340 to 1,000 KB allocated a frame - 15 to 33 young collections in each phase of 5 to 10 s, and a
  frame of 30 to 60 ms at the 99th hundredth where one went into the second generation.

**What was changed** (each its own commit; nothing of the game's is touched):

- A text box is processed only where it is an edit box; a button only where it has state sounds or its own tooltip
  box, and only while shown - hiding, it does once what its hidden frames did; a scrollbar only while an end button is
  held (`CGuiTextBox._Ready`, `CGuiButton.FollowVisibility`, `CGuiScrollbar.Press`). 51 nodes processed on the map, 56
  with a country screen up.
- What is the game's alone is worked out again only **where a command has run since** - `CSimulation.Executed`,
  which counts every command the game runs, an hour among them, and so every change to the game (*Settled
  decisions*): the leaders' figure (and on another game), the decisions' conditions, who owns a province, the status
  lines, the war goals, the faction boxes, the production queue, the trades, the convoys and the AI's needs, each
  also where another country is chosen or shown. What follows the player's hand - the sliders, the buttons, the
  dialogs - is refreshed each frame as before.
- The pointer's tests: the layer asked once, each building's picture kept by its key, each stack's place kept as the
  stacks are made (`CBuildingIcons.At`, `CUnitCounters.StackAt`).
- The province names drawn again only where a name takes or frees a slot, one is still fading in or the camera has
  moved, and the tiles found a tile's width at a time into kept sets (`CProvinceNames.SetView`).

**After**, the same runs, median / 95th hundredth / worst of the main thread's work in ms, and the memory allocated a
frame:

| BlackICE 1960 | before | after | KB a frame |
| --- | --- | --- | --- |
| standing still, the opening view | 3.6 / 5.2 / 16 | 2.5 / 3.9 / 14 | 344 to 8 |
| standing still, the whole world | 5.1 / 5.2 / 42 | 3.9 / 4.2 / 47 | 665 to 8 |
| standing still, a continent | 3.6 / 4.3 / 33 | 2.4 / 2.7 / 30 | 665 to 8 |
| standing still, close over Europe | 4.1 / 4.5 / 30 | 2.5 / 2.6 / 30 | 665 to 8 |
| panning close in | 5.5 / 6.0 / 31 | 3.1 / 4.2 / 30 | 1,017 to 16 |
| panning, a continent | 4.3 / 4.6 / 29 | 3.0 / 3.3 / 30 | 665 to 8 |
| zooming in and out | 5.2 / 6.3 / 29 | 3.9 / 4.7 / 33 | 665 to 8 |
| the pointer over the map, tooltips | 5.2 / 5.6 / 68 | 3.9 / 4.1 / 67 | 665 to 8 |
| a province selected | 5.4 / 5.8 / 38 | 4.0 / 4.1 / 48 | 689 to 40 |
| a map mode, each of the sixteen | 5.2 to 5.9 / 5.5 to 6.0 | 4.1 to 4.8 / 4.4 to 5.0 | 40 |
| the Wiki open | 5.4 / 5.5 / 50 | 4.3 / 4.4 / 45 | 64 |
| the Wiki shut after | 5.2 / 13.8 / 537 | 4.1 / 4.3 / 552 | 40 to 32 |
| the production screen | 13.8 / 16.1 / 200 | 4.2 / 4.5 / 176 | 128 to 16 |
| the diplomacy screen | 15.5 / 15.8 / 61 | 4.4 / 4.5 / 52 | 256 to 56 |

The young collections in those phases 0 to 2 where they were 15 to 33. The process step is 0.2 to 0.8 ms of any of
them now; the rest is the drawing. **The base game's 1942 save**, which has a fifth of the units: standing still 2.8
ms to 2.4, the production screen 6.2 to 2.4, close in over Berlin 3.2 to 2.1 and panning there 4.1 to 2.9 - what
grew with the game's size was the screens' rows, the units walked and the stacks and buildings tested, and none of it
is a frame's now.

**Nothing on screen changed**: the pictures of the opening view, the whole world, a continent, close in, the terrain
and supply modes, the pointer's tooltip far and close, the production and diplomacy screens and the province names
close in, standing and after a notch of the wheel, taken before and after, are the same pixel for pixel but where the
water and the rivers move by the clock (`water.fx`'s and the rivers' time, a different instant in each run), which two
runs of the same build differ in as much. **Nothing of the game changed**: the midnight hashes of two days played on
from the base game's 1942 save after the same pointer, screens and clicks, the same before and after, and a day from
BlackICE's 1960 save.

**What is still slow, and why**:

- **The drawing**, 2.1 to 4.1 ms of every frame, the engine's own: the surface's far view over the whole world, 1,952
  draw calls, is the dearest; the counters are 7,500 draw calls in the opening view, a canvas item and a material for
  each counter's plate, its pointer and its figures (`CUnitCounters.DrawStack`). Drawing them as one mesh or a
  `MultiMesh` would cut the calls; the counter's shader takes its colours, mark and ring per counter as uniforms, which
  would have to become instance data.
- **One frame of a change**, the same before and after: a map mode chosen, 40 to 55 ms (its colours made again), the
  first of them 250 to 330 ms; the production screen opened, about 170 ms; the Wiki shut, 550 ms; the first frame with
  the pointer over the map after the load, about 550 ms. Each is one frame as the thing happens, not a frame of every
  second; why the last three take so long was not looked into.
- **The collector's young collections**, 30 to 50 ms when one comes - one or two in a phase of 5 to 10 s now, where
  there were 15 to 33; the full collections' hold of section 12 is untouched.

**Not done**: the counters batched (above); the map modes' colours made beside the frame; the remaining 8 to 56 KB
a frame (the map view's 7 KB, the top bar's and the battle plans' 2 KB each, a country screen's sliders and texts);
and the frame log measures the main thread only - the engine's render thread, where it has one, is not in its work.

## 15. Work kept in the hour's passes

Measured 2026-12-10, headless, with `OpenHOI3.SaveCheck profile` built in Release (.NET 8), on BlackICE's 1960 save -
7,999 divisions, 15 wars, a great war of about fifty countries a side - and the base game's 1942 save. The look at the
client with the clock running, that day, found the hour on the 1960 save slow - 350 ms at the median in the client -
and four exact prototypes that cut it. This is those four made proper code, every way each kept answer can go stale
listed and checked, and the same pattern - a list made to ask "any?", work repeated per unit that is per country -
looked for in the rest of the hour with a sampled trace (`dotnet-trace`'s thread time over two days of the 1960 save,
read by the frames above each hot one).

**What was done** (nothing a game plays changes):

- **The lift of a country's transports, kept for its unit-AI pass** (`CUnitAiPassKept.Lift`; `agents.md`, section 12).
  `CSealift.SumCapacity` walked every unit and brigade of the country and was asked for every agent's sealift, for
  every unit the land block's split weighs for the sea and by the line's fill: two thirds of the unit AI's processor
  time, growing with the square of the units. It is worked out at the pass's first ask and kept in an object the pass
  makes as it begins and drops as it ends, read only for that country on that pass's thread. What moves it - a fleet
  built, placed, sunk, scrapped or given away, a ship lost, a unit removed, a technology or modifier moving
  `transport_capability` - is a command's, a battle's or a day's work, none a pass's, which may change nothing of the
  game; a land unit boarding or landing moves nothing, the figure being what the ships carry.
- **The war candidate, the front-worthy enemy and a unit's figures on a ground, kept the same way** - found by the
  trace once the lift was gone. The land block's ratings (`CUnitRatings.Terrain`, under the line's fill) asked
  `CFrontWorthy.IsWarCandidate` of every neighbour of every province weighed for every unit, each ask walking the
  wars' sides, and read every brigade's terrain figures three times over: together a quarter of what was left of the
  unit AI. Kept for each other country, and for each unit and terrain; moved only by a war declared or ended, a
  diplomatic change, a prepared war, alignment, research or a brigade changed - none a pass's work.
- **A country's naval bases, kept until the map moves** (`CNavalBaseLists`; `fleetsandair.md`, section 2.1). A fleet
  with no base asked for them at the end of each of its hours, its faction's members' too, and each ask walked the
  country's provinces. The prototype kept them until a province changed hands; at war that is between one fleet's
  hour and the next, and each of fifty faction members' lists was then gathered by a walk of the map. Every country's
  are now made in one walk of the provinces with a base built, which are gathered again only when a building's built
  level is set: made again by a change of hands, a building set and a save's load, which sets the lists' order
  afresh. Damage and repair move nothing; the list is of what is built.
- **An exile's land handed over as one run** (`CExile.HandLand` in `CProvinceHands.Batch`; `war.md`, section 14), as a
  puppet's land and an annexation's are: the supply network made once at the end where it was made after each
  province. Nothing between the hand-overs reads it.
- **Enemies asked of the wars with no list made** (`CCountryLists.AnyEnemy`, `HasEnemy`; `theatres.md`, section 12).
  The theatres' war candidate made a set and a list of every enemy for each pair of countries it weighed - a third of
  what the hours allocated on the 1960 save - and six other places made the list only to ask whether it was empty. The
  answer is the list's: the other sides of the country's wars, each a country the game has by its tag as written
  (`CGameState.CountryOfTag`).
- **A building found by its role or name once a game** (`CBuildingRoles.Find`, kept in `CGameState.BuildingRoles`):
  every naval base or air base asked for walked the buildings comparing names with case set aside - 3% of the unit AI
  and a sixth of the fleets' base check. The buildings never change in a game.
- Two copies made for nothing: a unit's battles copied each hour to leave the distant ones, though most units are in
  none (`CCombats.LeaveDistant`), and every country's units copied each hour to check the fleets carrying anyone,
  though most countries have none (`CTransport.CheckEveryOverload`).

**How each is checked.** `CGameState.CheckKept` - the tool's `headless ... checkkept` - works every kept answer out
again at every ask (the lift, the war candidate, the front-worthy enemy, a unit's ground, the naval bases) and throws
where the two differ; the tests set each change that moves them beside a fresh walk, and a change made behind a kept
answer's back beside the check that catches it (`SealiftKeptTests`, `FrontWorthyKeptTests`, `NavalBaseListsTests`,
`EnemiesAskedTests`, `ExileHandLandTests`, `BuildingRolesTests`).

| headless, `profile` from the save | before | after |
| --- | --- | --- |
| BlackICE 1960, three days: ms a game day | 12,473 | **8,614** (-31%) |
| an ordinary hour, median / mean | 303 / 445 ms | 224 / 283 ms |
| the unit AI (`CUnitAiPass`), ms an hour | 126.2 | **41.2** |
| the movement (with the supply network made again as provinces fall), ms an hour | 92.3 | **67.5** |
| the orders drained, ms an hour | 93.0 | 39.1 |
| the exile's hour, 1960.1.3.0 | 5,180 ms | 1,258 ms |
| the base game's 1942, three days, best of three runs each: ms a game day | 916 | 889 |
| its unit AI / movement, ms an hour | 12.6 / 5.0 | 11.5 / 4.8 |

The orders drained fell with the exile's event, whose hand-overs are an order of the hour. The base game's figures
are within a run's noise: it has a fifth of the units and no great war, and moves the same 3% or so as the prototypes
did.

**Nothing of the game changed.** With the build after, every kept answer checked at every ask (`checkkept`): the
midnight hashes of five days from the base game's 1942 save, five from BlackICE's 1952 save and two from BlackICE's
1960 save the same as the build before, none thrown; the 1960 save's hash after three days of `profile` the same; a
recording of the base game's five days made by the build before played back by the build after, every midnight the
recording's. All tests pass.

**What is left**, by the trace after these: the supply network made whole as provinces change hands (a quarter of the
1960 hour, and nearly all of the peace's 3.5 s midnight - `COccupiedLand.Return` in the provinces' day), what
countries know rebuilt whole each hour the map moves (`CProvinceIntel.Rebuild`, a tenth, its radar step most of it),
the officers' count by faction member, and the hour's wait for the slowest country's unit-AI pass - the land block's
line fill, now its own work. Air interception (`CAirIntercept.PickTarget`, a seventh of the movement) asks
`MayStandIn` of every watched province of every interceptor, which reads provinces that change hands inside the step:
not kept. The first three are other pieces of the day's work.

## 16. The hour's other repeated work: a run of provinces made, the officers, the supply network

Measured 2026-12-10, headless, `OpenHOI3.SaveCheck profile` in Release (.NET 8): BlackICE's 1960 save played as the
United States, two days after a day's warm-up, and the base game's 1942 save, five days; a scratch program over the
same saves for the supply network alone, digesting everything it gives. The look at the client of that day
(section 15's) named three more costs: a decision holding a frame for a second at speed 3, the officers counted per
faction member, and the supply network made whole some 280 times a game day.

**What was done** (nothing a game plays changes):

- **A province made alone keeps what its making worked out for the next** (`CProvinceMaking`, kept on
  `CGameState.ProvinceMaking`; `modifiers.md`, section 3). The second's decision is BlackICE's
  `omg_extra_infra_recalc` - OMG's, every seven days - which strips and hands out `extra_infra` province by province
  over the whole map: each building effect made its province again with a making of its own, and each making walked
  its controller's whole capital area to answer "joined to the capital?", and its own area for "an open port?". The
  answers are kept while no owner or controller, no infrastructure or naval base built (counted per building, so
  `extra_infra`, which no area reads, keeps them), no port's blockade and no province count has moved; a controller's
  capital is asked again each time.
- **The officers' count walks the lent units once a pass** (`CLentUnits`; `organisation.md`, section 1): each faction
  member walked every other member's units for its own need and again for its brigades in service - the square of the
  faction, some fifty strong on that save.
- **The supply network made cheaper, the same network** (`supply.md`, section 2, *Ours: the making made cheaper*):
  each holder's list gathered once into one array and sorted only where out of order; an area walked through each
  province's edges in place; neighbours told apart by a mark per area, where each was looked for in the list on every
  edge (the 1960 save's war made that a seventh of a making); a depot by asking asked once per area; a group's depot
  found among its capitals first; its arrays kept and cleared, and each province's step kept beside its modifier's
  version (`CSupplyScratch`); a theatre's areas gathered from its own provinces, where each theatre looked through
  every area of the network. The tick's profile names the makings and the areas carried over as parts of their step.
- **Coalescing was not done.** A run of hand-overs nothing between reads the network is batched already
  (`CProvinceHands.Batch`); a peace's midnight hands land back province by province, and the next province's own day
  reads the network the change left (`COutOfSupplyDays`, `supply.md`, section 18), so every hand-back makes it whole.
  Nor was an incremental network: the spec's areas and ties hang on the order of a whole making (section 2's *Ours*).

| headless, `profile` | before | after |
| --- | --- | --- |
| BlackICE 1960: `omg_extra_infra_recalc`, one order | 966 ms | **92 ms** |
| its hour, 1960.1.2.15 | 1,244 ms | 327 ms |
| `COfficers.Update`, ms an hour | 23.9 | **3.0** |
| the peace's midnight, the provinces' day (`CProvinceDay.RunDaily`) | 3,665 ms | **2,749 ms** |
| a making of the network on that day, and its areas carried over | - | 3.9 ms and 1.5 ms, 658 in two days |
| the base game's 1942: a making of the network (scratch program) | 5.6 ms, 1,234 KB | **4.0 ms, 653 KB** |
| a province handed back there, the network made with it, median | 4.6 ms | 3.2 ms |
| BlackICE 1960, ms a game day, this branch alone on the build before section 15 | 13,342 | 12,208 |
| the same with section 15's work under it | - | 7,019 |

**Nothing of the game changed.** The midnight hashes with the build after, every kept answer checked at every ask
(`checkkept`, which now covers these three): five days of the base game's 1942 save, five of BlackICE's 1952 save and
three of its 1960 save, the peace's midnight among them, each the build's before; the 1960 save's hash after
`profile`'s days the same; recordings of the base game's five days and of BlackICE's 1952 two days made by the build
before played back the same by the build after. The scratch program's digest of every province's depot, distance and
hops, every area, port, neighbour, group and region group, and every area the AI keeps, the same on the 1942 and 1960
saves made whole and after 300 provinces handed back one by one. Tests set the kept answers beside fresh ones after
each change that moves them (`ProvinceMakingTests`, `OrganisationTests`, `SupplyNetworkTests`). All tests pass.

**What is left**: the peace's midnight is still 2.7 s, nearly all of it the network made whole for each province
given back (3.9 ms) and the AI's areas carried over (1.5 ms). Making the network incrementally, keeping the whole
making's orders, is the next lever.

## 17. The orders an hour posts, drained beside the frame

Measured 2026-12-10 in the client with its window (2556 x 1056), the editor's binary (.NET 9) built with
`OpenHOI3Fast`, on BlackICE's save of 1960 played as the United States and on the base game's save of 1942 played as
Germany, `--perf=240 --speed=N --hash`, each build once on one base - the code before the work of sections 15 and
16, whose faster hours bring fewer drains behind slow hours. The machine was shared with other agents' runs.

**What was wrong.** Below the top speed most frames bring no hour. The frame after an hour found that hour's orders
in the queue - the AI's, about 430 an hour on the 1960 save - and drained them on its own thread after it was drawn
(`CSimulation.BeginAdvance`, the drain with no hour). Then the counters were made again for what the orders changed,
in the frame after. The two together made most of a middle speed's long frames that had no hour in them. The
same day's measuring of the running game measured 3.8 s of the main thread in 140 s at speed 3, with faster hours,
and one AI decision that held a frame for 1.06 s.

**Why the top speed never had it.** An hour is due there every frame, so the orders an hour posts are drained in
the next hour's own drain, ahead of its tick, already on the worker. Its one drain with no hour is a host's waiting
for a machine behind (`HourGate`).

**What was changed** (`tick.md`, section 2): where no hour is due and anything is queued, the drain is started on
the worker (`CSimulation.BeginDraining`) and the game is held for it as for an hour until it is collected. It is the
same drain, at the same place in the order and turn, recorded the same; a drain with nothing to run, which only
counts a turn, stays on the frame's thread. A client of a game between machines runs what came between hours on
the worker too (`CNetClient.StartHours`). The frame log now sums each part of the main thread's work over the run
(`the main thread's parts in all`), times `BeginAdvance` as `start hours`, and counts the drains collected and
their time on the worker.

| BlackICE 1960, speed 3 (half a second an hour), 240 s | before | after |
| --- | --- | --- |
| hours run | 426 | 417 |
| frame length, median / p95 / p99 / worst ms | 2.7 / 3.3 / 23.4 / 606 | 2.7 / 3.6 / 24.7 / 566 |
| the main thread's work a frame, median / p95 / p99 ms | 2.6 / 3.1 / 21.5 | 2.6 / 3.1 / 20.8 |
| frames over 33 / 50 / 100 ms | 705 / 119 / 23 | 476 / 68 / 25 |
| frames over 50 ms with no hour in them | 74 | 10 |
| of them with the drain at 5 ms or more | 37 | 0 |
| the drain on the main thread (`start hours`): in all, worst frame | 1,616 ms, 42.6 ms | 7 ms, 0.1 ms |
| drains on the worker: count, median / p95 / worst, in all | - | 309, 4.7 / 17.8 / 50.3 ms, 1,720 ms |

The frames over 100 ms are not the drain, before or after. About 17 are midnights, where the collecting tells the
day's events, about 85 ms. Four or five are full collections, whose large-object wait holds the map's colours or
the map view - a large allocation made to wait for a background collection. Two came while other runs loaded the
machine. No AI decision of a second came at speed 3; it came at speed 2, below. The base game's 1942 save at speed 3,
150 s: the drain on the main thread 139 ms in all, worst 8.1 ms, to 16 ms and 0.2; 299 drains on the worker, the
longest 6.2 ms; frames over 50 ms 3 to 2.

| BlackICE 1960, speed 2 (a second an hour), 240 s | before | after |
| --- | --- | --- |
| hours run | 235 | 235 |
| frame length, median / p95 / p99 / worst ms | 2.8 / 3.3 / 10.9 / **1,058** | 2.8 / 3.3 / 19.3 / 602 |
| the main thread's work a frame, p99 / worst ms | 6.2 / 1,068 | 7.6 / 338 |
| frames over 33 / 50 / 100 ms | 485 / 112 / 14 | 307 / 35 / 13 |
| frames over 50 ms with no hour in them | 73 | 4 |
| of them with the drain at 5 ms or more | 53 | 0 |
| the drain on the main thread (`start hours`): in all, worst frame | 3,898 ms, 994 ms | 11 ms, 0.1 ms |
| drains on the worker: count, median / p95 / worst, in all | - | 313, 5.7 / 17.0 / 1,024 ms, 4,089 ms |

**The second's frames are gone.** Twice in the run, at 41 s and at 236 s, one drain took a second and allocated 1 GB:
an AI decision whose effects make every province's modifiers again. Before, each held a frame for 1,016 and 1,058
ms. After, the same two drains, at the same moments, took 1,015 and 1,024 ms on the worker, and the frames went on,
the map moving under the camera, the interface held for that second as for a slow hour. The worst frame after is a
full collection's (602 ms, the map's colours waiting on it). The p99 of the frame rose from 10.9 to 19.3 ms in this
pair, at speed 3 from 23.4 to 24.7; why was not looked into, one run each. The midnight hashes are the same, 9 of 9.

**Nothing of the game changed**: the midnight hashes the same, 17 of 17 on the 1960 save at speed 3 and 12 of 12 on
the 1942 save at speed 3; a recording made before the change and one made after, both of the 1942 save at speed 3,
each played back by the new build 12 midnights of 12 the same as the run that recorded it, and the two recordings
the same entry for entry but for the turn numbers, which count the empty drains of every frame and so the frames;
the tests, with `SimulationDrainBesideFrameTests` (a game drained beside the frame against one drained in line: the
same commands at the same turns and the same recording) and a case of `TwoMachinesTests`.

**Not done**:

- **The counters' second making after the drain.** Once the drain is collected, `Executed` has moved, and the
  counters are made again on the frame's thread, about 20 ms: a frame of 20 to 30 ms after each hour below the top
  speed. That is a part of the counters' own work.
- **What a drain tells** - a message, a popup - is still made on the frame's thread as it is collected, as an
  hour's is.
- **The client's part has not been tried live with two machines.** A headless client does not get past its
  loading, and two windows are not run at once here. `TwoMachinesTests` holds it.

## 18. The frame after an hour, and the freezes of a full collection

Measured 2026-12-10 in the client, with its window, on BlackICE's save of 1960 played as the United States at the top
speed for 240 s (`--perf=240 --speed=4 --hash`): the editor's binary (.NET 9) built with `OpenHOI3Fast`, on bf0aaa28
and on bf0aaa28 with this section's changes - the same build of everything else. The research before it is
`memwork/unpaused-report.md` of that day's work; its figures are this section's "before" again.

**What froze the frame.** About every 40 s at the top speed a background full collection runs for about half a second,
started by the growth of the large-object heap (`AllocLarge`). While one runs, an allocation on that heap waits for its
end - and every collected hour made the frame's thread allocate about 10.8 MB of large arrays in the map's recolouring
(the sea's two rasters, the fog, the lookups, the palettes read back) and more in the counters' rebuild and the
borders'. So nearly every full collection caught the frame's thread in one and held the frame 0.5 to 0.6 s: 4 of the 5
in the run below, each in `map colours`. **The frame after every hour** was 40 ms at the median besides: the counters
made again (`CMapCounters.Build`, 15 ms) and the map recoloured (8 ms).

**What was changed** (`mapdraw.md` section 5, `mapnames.md` section 4, `mapunits.md` section 3, `tick.md` section 2):

- **The map's colouring keeps its buffers** and gives a texture its bytes only where they changed: the palettes written
  into bytes of the view's own as `Image.SetPixel` writes them, the lookups compared texel by texel, each sea raster and
  the fog written again only at the texels of the provinces whose colour or worth changed (`CProvinceTexels`), the
  border lookup into one of two kept buffers and uploaded only where it differs, the borders' corners listed once, a
  country's far-view name flooded again only where its land or capital changed. Nothing of it allocates an array an
  hour. Most recolourings turn out to change nothing at all - one in 215 in a run of this save changed a province's
  colour; the others come from a change of hands that leaves the colours as they were - and those now upload nothing.
- **The counters, the map's buildings and the capitals are read on the hours' own thread** after the hours, before they
  are collected (`CSimulation.AfterHoursBeside`, `CMapUnitsRead`), and the frame takes them where nothing has run since;
  the frame that turns a day makes them once, where it made them twice. The reading takes 19 ms at the median on the
  worker (p95 31) - time the frame spent before, on the same path: at the top speed the next hour started only after
  that frame anyway.
- **The collector's large-object threshold at 2 MB** (`OpenHOI3.csproj`), so that the hours' arrays of a hundred
  kilobytes - the supply network's, made again at every change of hands - are young objects and no longer grow the
  large-object heap. Where it is read:

  | how the game is run | reads | the threshold |
  | --- | --- | --- |
  | an export (Windows or Linux), started by hand or by the launcher | `OpenHOI3.runtimeconfig.json` beside its assembly, which the project file's `RuntimeHostConfigurationOption` writes | the game's: checked on a Linux export, and gone with the entry taken out of the file |
  | the editor's binary - every run from VS Code or the editor | its own `GodotPlugins.runtimeconfig.json`, none of the game's | only from the variable `DOTNET_GCLOHThreshold=0x200000`, which every launch and Godot task in `.vscode` now sets; a run without it is said at the start of the log |
  | the launcher | nothing of its own: it starts an export by its command line alone (`launcher.md`, section 5) | the export's |

  The runtime gives the threshold out by no other means, so `CGcSettings` asks it by an array a little under 2 MB:
  young under the game's threshold, large under the runtime's own 85,000 bytes. The first line after "OpenHOI3 starting."
  says which.

**After**, the same 240 s, median / 95th hundredth / worst in ms:

| BlackICE 1960, top speed | before | after | after, threshold 2 MB |
| --- | --- | --- | --- |
| hours run; game days a minute | 460; 4.8 | 476; 5.0 | 485; 5.0 |
| full collections (background); frames they held over 100 ms | 5; 4 (547 to 584 ms) | 2; none | 2; none |
| what started them | the large-object heap (`AllocLarge`) | small objects (`AllocSmall`) | small objects |
| the worst frame | 584 | 196 (a day turned: 187 of it collecting what the hours told) | 204 (a day turned: 196 of it collecting) |
| frames over 33 / 50 / 100 ms | 509 / 85 / 23 | 68 / 46 / 10 | 65 / 48 / 8 |
| a frame that collects hours | 39.7 / 139.3 | 11.9 / 21.7 | 11.7 / 20.3 |
| the frame's work after the hours | 30.7 / 49.3 / 578 | 3.5 / 4.2 / 18.5 | 3.4 / 4.1 / 14.8 |
| of it, the counters made again | 21.0 / 38.5 | 1.8 / 2.1 | 1.8 / 2.1 |
| of it, the map recoloured | 8.3 / 10.5, 10.8 MB | under 1 ms, 3 KB | under 1 ms, 3 KB |
| allocated by the frame's thread after the hours | 17.8 MB | 142 KB | 141 KB |
| frames a second; the collector's pauses in all | 307; 9.0 s | 303; 9.4 s | 329; 7.9 s |

The full collections still come, about every 100 s, and still last about 0.6 s on the collector's thread, but nothing
on the frame's thread waits for them. **The buffers carry the fix on their own**: without the threshold the frame's
thread no longer makes a large allocation, and the collections that came were started by small objects even so. The
threshold adds a little - the collector's pauses 9.4 s to 7.9 s, 303 frames a second to 329 - so it is kept, and a
run under the editor's binary without the variable plays as the middle column. The frames over 100 ms left are a day turned: what the hours told collected at
once (`Collect`'s deferred tellings, 90 to 190 ms at a new day on this save), with a young collection on top - not
looked into here. **Since found (section 24) to be mostly `--hash`'s own hash**, worked out in those
tellings on the frame's thread: every figure of a day turned in this section includes it.

**Nothing on screen changed, and nothing of the game.** The midnight hashes of the three runs are the same for all 19
days all reached. Pictures of the base game's 1942 save played as Germany after 48 hours run by a click script, with
`--stillwater` (the water's clock held, so that two runs can be set beside each other) - Berlin, Berlin close,
Smolensk, Smolensk in the supply mode, the far view - are the same pixel for pixel, 1788 by 1056 each. (A window of
another width gives another picture: a pair is taken in one tiling of the screen.) After 240 hours, close over
Moscow, the political mode's pair differs only in the tooltip of where the real pointer stood and an alert's blinking
button, and the supply mode's - coloured again each day, so that some tens to hundreds of provinces change colour at a
time - only in the alert's button. A run with checks not committed wrote every texture whole by the old code beside
every colouring, and made the counters on the frame's thread beside every read it took: 166 colourings and 573 reads
on the base game's save at the top speed, 215 and 95 on BlackICE's, and in that supply mode's 240 hours 34 colourings,
30 of them writing the sea's rasters province by province, the fog likewise - all the same byte for byte. **Most
recolourings change no colour**: in the political mode one colouring in 215 on BlackICE's save, one in 22 on the base
game's over ten days, changed a province's colour - a change of hands is mostly one the map shows no differently.

**The orders drained beside the frame** (section 17) are read after too: a drain that ran anything is followed by the
same reading on its thread, so the frame after it takes the counters as it does after an hour.

**Not done**: the day's `Collect` (above); the counters' drawing, 7,500 draw calls (section 14).

## 19. Many units selected, paused

Measured 2026-12-10 in the client, with its window (1788 x 1056), on BlackICE's save of 1960 played as the United
States, the clock paused: the editor's binary (.NET 9) built with `OpenHOI3Fast`, on 41e076d0 and on it with this
section's changes. Selecting many units at once made the game lag. A `--click=` script with `perf:` phases
(section 14), from `--centre=9714`: standing still, the pointer moved over forty points of the map, the arrows held
right and left - first with nothing selected, then after **a box over most of the screen, which takes 419 land units**,
most of them on the move and the first a theatre's headquarters; then the selection let go, the same box again, and a
box a quarter of the size.

**Where it went, before.** Not the drawing of the ways, as might be thought, but what was made of the selection:

- **The multi-unit panel made a row for every selected unit** at each change of the selection - the single panel's
  header, `unitpanel`, some thirty elements and its leader's portrait - and kept them all, shown or not: the frame of
  the box took **513 ms and allocated 62 MB**, the second box 441 ms, letting it go 127 ms. Each row's name is an edit
  box, which is processed every frame (section 14): 426 nodes processed where there were 51.
- **The panel's buttons and its rows were written every frame** from the game - its lists of units to detach and to put
  under a new headquarters made again, every row's figures and bars.
- **The hierarchy's lines of the first selected unit were worked out from its tree every frame** - here a theatre's
  headquarters over hundreds of units, each asked whether its leader reaches it - and set beside the surface's, which
  made nothing of them unless they differed. With the panel, 1.3 ms and 160 KB a frame of a still map.
- **Each redraw of the counters - each frame of panning - laid every selected unit's way again**, an `ArrayMesh` each,
  and every stack drawn walked the whole selection for the unit on its top (`CUnitCounters.Drawn`): the counters'
  drawing 3.1 ms and 1.1 MB a redraw, where it was 0.4 ms with nothing selected.
- **Whether a unit is selected was a walk of the list**, which the box asks of every unit of the country.

**What was changed** (`selection.md` section 9, `movement.md` section 7, `mapunits.md` section 8):

- **A row is made only while it is in view** - 22 at 1080 lines - as the selection changes or the slider brings it in,
  and let go as it goes out (`CMultiUnitPanel.LayoutRows`). The rows in view and the panel's line and buttons are
  written again only where a command has run since or the selection changed (`CSimulation.Executed`, as in section
  14); the checkboxes, which a click ticks at once, are still set each frame.
- **The selected units' ways have a drawer of their own** (`CUnitCounters._paths`), over the plans' arrows and under
  the counters as they were drawn in one, and are laid again only where the selection changed, the counters were made
  again or a command has run - not as the map pans. Each province's top unit is found once from the selection
  (`CUnitCounters.Cursors`).
- **The hierarchy's lines are worked out again only where a command has run**, or the unit, the setting, whether the
  layer is seen or the surface changed (`CHierarchyLayer`); every change to a unit's tree, place or leader is a
  command.
- **The selection keeps a set beside its list** (`CSelection`), and the cursor's choice reads the list where it copied
  it each frame.
- The frame log has four more parts: `selection told` (the selection's change, the panels made with it), `box
  selection`, `unit rows made` and `hierarchy lines`.

**After**, the same script, median / 95th hundredth / worst of the frame in ms, and the memory allocated a frame
(median); the worst frames of 30 to 50 ms in the still phases are young collections:

| BlackICE 1960, paused | before | after | KB a frame |
| --- | --- | --- | --- |
| nothing selected, standing still | 2.78 / 3.16 / 52 | 2.77 / 3.18 / 53 | 40 to 40 |
| nothing selected, panning | 4.51 / 4.97 / 44 | 4.50 / 4.89 / 46 | 112 to 112 |
| the box of 419 units: its phase, the worst its frame | 4.37 / 5.00 / 513 | 3.11 / 4.02 / 65 | 198 to 8 |
| 419 selected, standing still | 4.34 / 4.71 / 43 | 3.10 / 3.47 / 30 | 198 to 8 |
| 419 selected, the pointer over the map | 4.39 / 7.00 / 50 | 3.16 / 4.40 / 37 | 198 to 8 |
| 419 selected, panning | 9.39 / 16.92 / 94 | 4.75 / 6.48 / 32 | 1,680 to 88 |
| the selection let go | 2.63 / 3.03 / 127 | 2.61 / 2.98 / 29 | 8 to 8 |
| the same box again | 4.47 / 5.13 / 441 | 3.09 / 3.45 / 38 | 206 to 8 |
| a box a quarter the size | 3.88 / 4.36 / 362 | 3.03 / 3.51 / 48 | 32 to 8 |
| that selected, standing still | 3.89 / 4.28 / 54 | 3.03 / 3.36 / 28 | 32 to 8 |
| that selected, panning | 8.32 / 11.35 / 66 | 4.67 / 5.09 / 33 | 1,257 to 88 |

The main thread's work outside the drawing, standing still with the 419 selected: 1.82 ms to 0.61, where it is 0.57
with nothing selected; the frame of the box allocates 21 MB where it allocated 62. **The base game's 1942 save**, played
as Germany from `--centre=1536` (Smolensk) with the same script, a box over the front - 72 land units:
standing still 3.06 to 2.88 ms, panning 4.99 / 5.54 / 49 to 4.08 / 4.41 / 26, the box's frame 144 to 60 ms and the
second box's 128 to 39.

What is left of a box's frame, 40 to 65 ms: the rows in view made, about 1 ms each and 2 to 4 ms where the leader's
portrait is read the first time (`unit rows made`, 22 to 39 ms); the 419 ways laid once (10 ms); the hierarchy's lines
once (7 ms). Making a row again for a unit still selected - a Shift and a click adding a stack - is not avoided: every
row is made again at a change of the selection, as before. The drawing is 2.4 ms with the 419 selected where it is 2.1
with none, the ways and the rows a thousand draw calls more.

**Nothing on screen changed, and nothing of the game.** Pictures with `--stillwater`, before and after, each after the
same box: BlackICE's 1960 save as it stands, a notch of the wheel out, the rows scrolled seven notches down, and after
50 hours with the 419 ordered to a province; the base game's 1942 save after the box, and after 72 hours with the 72
ordered. With the hierarchy's lines on, the pairs differ only along them, whose arrowheads run by the frames' own
time; with them switched off (H), only in the selected counters' rings, which pulse by the clock's seconds
(`CCounterKind.SetPulse`) - every arrow, every counter and the rows the same pixel for pixel, the rows also after the
hours. The midnight hashes of those two runs, three days on the base game's save and two on BlackICE's, the same
before and after. No command was added or changed.

## 20. The Wiki's memory while its window is shut

Measured 2026-12-10 on BlackICE's 1960 save, 56 million rows of record. Headless, Release, .NET 8's workstation GC: a
Wiki warmed step by step as the window warms it, then eight pages made - the main page, war 5, battle 222622, the USA,
Germany, war 5's battles, campaign 222622 and Germany's order of battle - and each part let go in turn, what was alive
measured after a full compacting collection.

| what | held | made again in |
| --- | --- | --- |
| the battles worked out (warming's first step) | 204 MB | 1.1 to 1.5 s, 0.84 GB allocated |
| the record book's commanders | 238 MB | 1.1 to 1.9 s, 0.44 GB |
| its units | 92 MB | 0.4 s, 0.19 GB |
| its countries | 83 MB | 0.5 to 0.8 s, 0.23 GB |
| the divisions' roads | about 0 | 0.55 s |
| the stories, ten steps | about 170 MB | 1.5 s, 0.8 GB |
| the categories and the fallen | 3 MB | 0.06 s |
| the search's index and its shared names | 108 MB | 0.62 s, 0.38 GB |
| **the indexes, in all** | **880 to 920 MB** | **5.4 to 6.1 s, 3.0 GB** |
| the eight pages kept | 84 to 92 MB | 0.1 to 1.8 s each, warm |
| the past days' records | 14 MB | as a past page asks |
| the revisions' days | 6 MB | as a past page asks |

Before this, all of it was kept for as long as the game lasted. Now, as the window is shut, the pages but each tab's
own and the past days' records are let go. The indexes are let go as soon as the record has grown - within the first
hour the clock runs, when the next page would make them all again anyway - or after two minutes shut
(`wiki.md`, section 5, *What the window holds while it is shut*). Letting them go with the pages still kept frees 970
to 990 MB, so the pages hold none of it. Made again afterwards, the first page made cold - the main page - took 4.4 to
5.5 s and 3.0 GB, as the first page after the clock ran always has.

**The search's index allocated a string a character.** `CWiki.Fold` made each character of every name a string. It
now lower-cases a name that is all ASCII and leaves it at that, and spells out the rest a character at a time. The
search's step went from 786 ms to 623 and from 637 MB allocated to 376, and the whole warming from 3,214 MB to 2,951.

In the client (the fast build, .NET 9, BlackICE's 1960 save, `--wikitry=` with `mem:full` and `shut:`), alive after a
full collection, what the collector holds from the system, and the resident set, in the second of two runs:

| the Wiki | alive | committed | resident |
| --- | --- | --- | --- |
| open, warmed, the main page | 4,376 MB | 6,997 MB | 8,913 MB |
| and seven pages more | 4,554 MB | 6,138 MB | 7,904 MB |
| shut 30 s: the pages let go but the tab's | 4,458 MB | 6,127 MB | 7,688 MB |
| opened again: its page in 12 ms, nothing to warm | 4,454 MB | 6,127 MB | 7,687 MB |
| shut 150 s: the indexes let go after 120 | 3,482 MB | 5,814 MB | 7,378 MB |
| opened again: its page in 10 ms, warmed again in 4.4 s | 4,403 MB | 5,544 MB | 7,118 MB |

So shut, the Wiki gives back about 1,070 MB of live memory: about 100 MB at once and the rest with the indexes. The
first run gave the same live figures within 2 MB. Opened again, the tab's page is shown at once either way; after the
indexes were let go, the warming's steps hold the game for 4.4 s in all, as after the clock ran. The resident set
follows the collector, not what is alive: it was 11.3 GB in the first run with the window open, after the load's
peak, and 9.2 GB with the indexes kept; with them let go, 7.0 GB after a full collection. In the second run, 8.9 GB
open and 7.4 GB with them let go.

**Not done: building the indexes beside the hours**, so that the first page after a load is warm. The indexes read the
game as well as the record - wars, commanders, governments, units, notes - which a command changes at once with the
clock stopped and the hours change as they run. The record's tables add rows, and their indexes, as the hours run. And
an index made from the rows up to an hour is outgrown by the next, so the next page would make it again unless the
pages said what they said an hour before. Run in a page's place, with the game held, it would hold a hidden window's
interface for the five or six seconds of its steps. It would take a copy of what the indexes read of the game, taken
between hours; the record's tables readable up to a count while rows are added; and indexes that grow with the record
instead of being made again. The worklist's *Loose ends* has it.

## 21. The Wiki's indexes grown with the record

Measured 2026-12-10, headless, Release (.NET 8), with a scratch program beside the savegame tool (`wikigrow`): BlackICE's
1960 save (56 million rows of record) loaded, the Wiki warmed as the window warms it and ten pages made - the main page,
war 5, battle 222622, the USA, Germany, war 5's battles, campaign 222622, Germany's order of battle, the countries and
the record book - then the clock run 1 hour, 23 more and 696 more, and after each the main page made on the same Wiki,
as the window makes its tab's page on opening, then the rest of the warming. Before, every index was made again from
the whole record once it had grown (`wiki.md`, section 5, *The record warmed ahead of the pages*); now each is grown,
or made again only where it reads the game or everything (`wiki.md`, section 5, *The indexes grown with the record*).

| after the clock ran | first page before | first page now | the rest of the warming before | now |
| --- | --- | --- | --- | --- |
| 1 hour (1,340 rows) | 4,445 ms, 2,619 MB allocated | 1,392 ms, 743 MB | 847 ms, 581 MB | 360 ms, 171 MB |
| 1 day (9,174 rows) | 4,782 ms, 2,619 MB | 1,108 ms, 744 MB | 828 ms, 581 MB | 300 ms, 171 MB |
| 1 month (319,538 rows) | 4,541 ms, 2,625 MB | 1,132 ms, 766 MB | 857 ms, 583 MB | 292 ms, 208 MB |

So the window opened after the clock ran shows its page in 1.1 to 1.4 s where it took 4.4 to 4.8, and is warm 0.3 s
later where it took 0.85 more - about 1.5 s where it was 5.3; the first hour after a load is the slowest, its growing's
code run for the first time. The base game's 1942 save, a month of growth at a time: the
main page in 20 to 90 ms, the rest of the warming 60 to 90 ms, where the whole warming was about 0.5 s. The first
making after a load is unchanged, 5.6 to 7.4 s on the 1960 save: it is paid once a game, as the window is first opened
with the clock stopped.

**What the first page still costs**, from a sampled trace (`dotnet-trace`) of the first pages after an hour and a day:
the growing itself about 0.6 s - the battles placed again from the first one still fought and their titles named again
at each place with a battle not over (0.26 s), the record book's battles made again (0.25 s), the stories' facts
(0.1 s) - and the story patterns still sifted whole, above all the campaigns of the wars still fought (about 0.24 s,
`MakeCampaigns`). Telling every clean sweep again took 0.19 s more until the stories of commanders whose bouts and
battles' titles stand were kept as told, and the unusual battles 0.25 s until they were grown. The rest of the warming is the search's index, made again with its foldings
taken from the one before: 0.23 to 0.31 s where it was 0.48 to 0.50.

**Grown as the next page asks, not on the hours.** Grown after every hour - the record read again and every index grown
with that hour's rows, as a reader in the hour's place would - it costs 520 to 540 ms at the median and 1.3 to 1.4 s at
most on the 1960 save, where the hour itself is 250 to 360 ms at the median headless: it would more than double every
hour while the Wiki is shut. Grown as the next page asks, the same work is done once for every hour since, and not at
all while the Wiki is unused; a month's growth costs about what an hour's does, most of it the battles still being
fought and the places they are fought at.

**The memory**: the indexes are kept while the window is shut, as they were before (section 20). On
the 1960 save, after 24 hours grown one at a time and a month more, the grown Wiki held 780 MB; a Wiki made afresh
then, warmed and its main page made, holds 922 MB. What the growth keeps beside the indexes - the places' battles as
they stood at the first engagement still fought, what each pattern found, the unusual battles' counts - is within
that. A first version kept every record read since the Wiki was opened alive, a campaign bound to the new record
holding the one it was bound from: 48 records on the base game's save after 48 hours grown, none now
(`wiki.md`, section 5, *Nothing of a record before is held*).

**Nothing on any page changed.** After each of the three runs of the clock on the 1960 save, and after 1, 5, 24, 72,
168, 336 and 720 hours on the base game's 1942 save, every page above made by the Wiki that grew its indexes and by a
Wiki made afresh came out the same - the tool's text with every detail and the saved HTML with every map frame painted
(the base game's: the main page, wars 1 and 5, war 5's battles, Germany, Britain, the Soviet Union, the countries, the
record book, Germany's order of battle, the stories, the lists and a unit) - and so did what every index holds: every
battle with its engagements, camps, title, former names, end, victor, camps' countries and cost; every row's side and
camp; every bout of the book's commanders, units and countries and each battle's commanders and units; the divisions'
roads and the provinces they took; every war's campaigns; every story of every pattern and the unusual battles; the
search's index, its shared names and five searches. `WikiRecordGrowTests` does the same in the tests.

**Not done**: the campaigns of a war still being fought grown (its battles grouped again by place and time, named
again); the other story patterns (giant killers, ships afloat, capitals, sieges, pockets and the campaigns' divisions)
sifted from what they found; the titles of a place with a battle not yet over named only from that battle on.

## 22. Who is at war with whom, and the battle look of every idle unit

Measured 2026-12-13, headless, `OpenHOI3.SaveCheck profile` in Release (.NET 8), on BlackICE's 1960 save - some
10,800 divisions, 19 wars, a great war of some fifty countries a side - three days after a day's warm-up, the big
lock held; a run's figures move by a tenth on this machine, shared with other work. A fresh look at that save found
that **every idle land unit at war looks for a battle in its province every hour** (`CCombats.CheckForCombat`, under
the movement), asking for every other unit there whether its country is an enemy - and each such question walked
every war's two sides with a list's `Contains`. The walk was a quarter of the hour's main thread, `Array.IndexOf` the
single hottest function of the day.

### 22.1 The wars' sides kept as a table

**What was done** (nothing a game plays changes): **who is at war with whom is answered from a table of every pair of
countries** (`Wars.CWarPairs`; `war.md`, section 1) - on opposite sides of some war, on one side of some war, and
whether a country is on a side whose other side is not empty - for `CCountryLists.AtWar` (and so
`CMovementRules.IsEnemy`), `CCountryLists.FightingTogether` and `CGameState.IsAtWar`. It is worked out again at the
first ask after **any change to the wars or a side of one**, which a count on the game tells
(`CGameState.WarSidesVersion`): a war's sides are a list of their own (`Wars.CWarSide`) and the game's wars another
(`Wars.CWarList`), each of which moves the count itself at every change, so nothing can change a side behind the
table's back - the compiler refuses a side handed on as a plain list. A war is the game's from the moment it is put in
its list. The answers are the walk's exactly: a country is found by its tag as written, the sides' own equality, and
a tag that is no country's - on a side, or asked - is answered by the walk as before. The table is never saved; a
load makes it again from the wars it reads. It is made before the passes that run side by side read it
(`Ai.CReadFirst`, the unit AI's pass) and never changed once made: a table gone stale is replaced by a new one,
published whole.

| BlackICE 1960, three days after one | before | after |
| --- | --- | --- |
| ms a game day | 5,178 | **4,182** (-19%) |
| an ordinary hour, median / mean | 154.9 / 181.7 ms | 108.3 / 132.3 ms |
| the movement and the theatres, ms an hour | 82.3 | **36.8** |

**Nothing of the game changed**: the state's hash after the three days the same as the build's before, every part;
with `checkkept` (`headless ... load=1960.hoi3 1960.1.4 hash checkkept`), every answer of the table set beside the walk
at every ask, three midnights with nothing thrown and each midnight's hash the build's before. `WarPairsTests` sets
every question of every pair beside the walk in ten shapes of war - a country on both sides, a tag the game has not
got, an empty side - and after every change a side or the list can take.

### 22.2 The battle look's tests that could not change its answer

**What was done** (nothing a game plays changes), with the table of 22.1 under it:

- **A unit that would take its province looks for an enemy standing there only where the holder is the taker's
  enemy** (`CCombats.CheckForCombat`). The capture's own first test (`CProvinceControl.Take`) refuses a holder the taker
  is not at war with and does nothing; the walk of the province's units before it reads and changes nothing. Most
  idle units stand on their own or a friend's ground, and each walked its whole stack every hour to no end.
- **A battle's start remembers, for one walk of the province's units, whether the last country met is an enemy there**
  (`CCombats.Start`, `MayEngage`): a stack is mostly one country's units after another's, and the answer - war, or a war
  nobody declared covering the province - cannot change inside the walk. `checkkept` asks it again at every
  remembered answer.
- **A war nobody declared is looked for with a loop** (`CUndeclaredWars.Between`, `Covers`), where a lambda made a
  closure at every ask - `Covers` made its closure before its first test, so even the ask with no such war at all
  allocated: a fifth of everything the hours allocated.
- **Air interception skips a watched province with no other country's air unit in it** before its two tests
  (`CAirIntercept.PickTarget`): such a province gives nothing whatever they say, and they read and change nothing.

| BlackICE 1960, three days after one | with 22.1 | and these |
| --- | --- | --- |
| ms a game day | 4,182 / 3,939 (two runs) | **3,750** |
| an ordinary hour, median / mean | 108.3 / 132.3, 105.9 / 131.6 ms | 97.8 / 122.5 ms |
| the movement and the theatres, ms an hour | 36.8 / 35.5 | **19.2** |

**Nothing of the game changed**: the hash after the three days the build's before, every part; `checkkept` to
1960.1.4, nothing thrown and the three midnights the build's before.

### 22.3 Less made on the heap

The collector's young collections stop every thread, the frame's too, so what the hours allocate is time the player
waits. `profile` tells it since this work, a line under the hours: what was allocated, the collections of each
generation and the time paused, a day.

**What was done** (nothing a game plays changes):

- **A province's units are handed out by value** (`Units.CUnitsHere`, from `CGameState.UnitsIn` and
  `CUnitPositions.Of`): a read-only list whose walk makes nothing on the heap, where the list handed out as its interface
  made an enumerator at every walk - some hundred callers, the hourly battle look and intelligence among them. The same
  units in the same order; a copy to walk while the table changes is `ToList`.
- **A building named by a condition is found by its key** (`CGameState.BuildingsByKey`, made with the game; the
  buildings never change in one): BlackICE's tech minister asks `any_owned_province` of a building for every owned
  province of every technology it weighs, and each ask walked the buildings comparing names. The first of a key as
  written, as the walk found; `checkkept` walks as well. (A rewrite by the building's place, tried in the same week,
  made the minister 1.7 times slower; this one makes it faster.)
- **A country's units in order** (`CCountry.UnitsInOrder`) made the size they were last time, and sorted only where the
  walk does not give them in strictly rising order already - where it does, the sort leaves them as they are, no two
  being equal.
- **A country's trade gathers each pair's routes** (`CTradeRoutes.RunCountry`) where it copied every route of the
  game for every other country; a route's two ends never change, so the pair's routes are the copy's.
- **The supply network hands its areas on as one delegate** (`CSupplyNetwork.AreaOfDelegate`), where the land block
  and the sealift made one at every hand.

| BlackICE 1960, three days after one | before | after |
| --- | --- | --- |
| ms a game day | 3,592 | **3,419** |
| an ordinary hour, median / mean | 89.6 / 116.2 ms | 85.5 / 107.8 ms |
| allocated a day | 922 MB | **637 MB** |
| young / middle collections a day, paused | 19.3 / 6.0, 102 ms | 13.3 / 4.3, 91 ms |
| the tech minister (`CResearchAi`), ms an hour | 13.2 | **6.0** |

**Nothing of the game changed**: the hash after the three days the build's before, every part; `checkkept` to
1960.1.4, nothing thrown and the three midnights the build's before. `AllocationKeptTests`.

**The three together** (22.1 to 22.3), on this save: 5,178 ms a game day to 3,419 (-34%), the ordinary hour's median
155 ms to 86, the movement 82 ms an hour to 19.

## 23. The autosave made beside the frame

Measured 2026-12-13 in the client, with its window, on BlackICE's save of 1960 (the 2026-12-11 game) played as the United
States at the top speed for 150 s (`--run --perf=150 --hash`), the editor's binary (.NET 9) built with `OpenHOI3Fast`,
the autosave weekly in a scratch player's folder (`-userdir=`): the build before this section and the build after,
each saving on 2, 9, 16 and 23 January.

**What froze the window.** The autosave was written on the frame's thread, at the start of the frame after the one
showing `AUTOSAVING`: the save's text made, then the file. Each held the frame **10.1 to 10.6 s** and allocated 4.4 GB
on this save; headless on .NET 8 it was 21 to 24 s (the felt brainstorm, 2026-12-13). Of the text's making on BlackICE's
1944 save (the `write` command, .NET 8, a sampled trace), 6.9 s of 8.5 were the playthrough record's year blocks deflated
one after another, 0.65 s a walk of every province for each pair of countries, the rest the text itself.

**What was changed** (`mechanics/savegame.md`, section 11; `tick.md`, section 2):

- **The text is made beside the frames, in the hours' place**, as the Wiki makes a page (`CSession.BeginSaving`,
  `CSimulation.BeginReading`): the game held for it as for an hour, the frames drawn and the camera moving. The same
  reading at the same hour, so the same text. The clock is owed what it was owed when the frame's thread made the save
  (`tick.md`, section 2): an autosave's first frame beside it and none of the rest. With none owed the hour after a save
  at the top speed was preceded by a drain of its own and the game went another way from the second midnight - which a
  first window run showed, the hash's countries, provinces and units apart on 3 January; with the whole making owed, as
  this section first had it, the hour came at once below the top speed, where on the frame's thread it did not - Godot
  gave the frame after the save 0.134 s, not the seconds it took (found in review).
- **The file is written on a thread of its own** while the game goes on (`CSavesWriting`): one after another in the
  order made, leaving the game or the program waiting for the last; a failure said by the next frame. The menu's Save
  Game goes the same way.
- **The writer**: the playthrough record's year blocks packed side by side and written in order; the countries owning
  land found once; base64's letters made in one string where it made four; the figures formatted straight into the text;
  the file written from the text's pieces, with no string of the whole (600 MB on this save) and no array of its bytes
  (300 MB). On the 1944 save, the text made in 8.5 s to 2.5 and 1,336 MB allocated to 1,083 (`savecheck.md`, `write`),
  the file the same byte for byte. **Not cut**: the record's packing still allocates about 520 MB on that save - a
  stream for each block's plain bytes grown by doubling, and its deflated copy - and the text's own builder 279 MB.

| BlackICE 1960, top speed, 150 s | before | after |
| --- | --- | --- |
| a frame holding an autosave | 10,078 / 10,627 / 10,628 ms plain; 11,928 / 12,274 / 12,805 compressed (a run without `--hash`) | none: the worst frame of the run 75 ms |
| the game held for the save's text | the same frames | 2.5 to 3.4 s, frames drawn |
| the file written | in those frames, plain, 305 MB | 2.5 s on its own thread, compressed, 131 MB, the game going on |
| frames over 100 ms | 21: 3 autosaves, 18 day turns (section 24) | 0 |
| midnights reached in the 150 s | 21 | 25 |

**Nothing of the game changed.** The 21 midnight hashes both runs reached are the same, and the autosaves of 9 and 16
January the same text byte for byte - the build before writing them plain, the build after compressed, the entry set
beside the plain file (2 January's and 23 January's were rotated out of one folder each) - and the build before's run
without `--hash`, compressed, gave the same three texts of 2, 9 and 16 January again. The 3-day `profile ... hash` of
the save (`warm=1`) ends on the same line as the branch's build before.

## 24. The day-turn frame was `--hash`'s

The same runs. `--hash` printed the state's hash as each day was told - in `Collect`, on the frame's thread - and
`CStateHash.Of` takes 160 to 200 ms on this save. **The frame that turns a day, measured with `--hash` in section 18
(90 to 200 ms, "collecting what the hours told") and in the felt brainstorm, was mostly the measuring.** The hash is now
worked out on the hours' own thread after an hour that turned the day (`CSession.ReadAfterHours`) and printed from there
where nothing has run since, and worked out by the frame as before where something has (`CSession.DayHash`): the same
game, so the same hash. It holds the game that much longer after each midnight instead.

| frame that turns a day, ms (median / 95th / worst) | before | after |
| --- | --- | --- |
| with `--hash` | 102.7 / 187.7 / 216.8, of it collecting 94.1 / 176.4 / 209.1 | 8.4 / 16.9 / 19.7, of it collecting 0.0 / 5.9 / 11.5 |
| without `--hash` | 8.2 / 18.0 / 18.3, of it collecting 0.0 / 5.7 / 10.6 | - |
| any other frame that collects hours | 7.6 / 9.2 / 18.3 | 7.7 / 9.3 / 15.6 |

So without `--hash` the frame that turns a day was already about any other that collects hours, and with it now is
too. The 21 midnights the runs with `--hash` both reached printed the same lines.

## 25. Side by side in the hour: the organisation, the record, the ministers beside the unit AI

Measured 2026-12-13, headless, with `OpenHOI3.SaveCheck profile ... hash warm=1` built in Release (.NET 8), on
BlackICE's 1960 save - 10,788 divisions, 3,760 headquarters, 1,680 fleets and 2,040 air units - three days after a
day played first, the machine shared with other agents' runs. The parallel lens of the optimisation brainstorm
measured where an hour's cores go: 1.3 busy on the mean, most of the hour on one thread. Three of its prototypes are
made proper code here, each changing nothing a game plays. **Measure such a change warm**: the first day after a load
runs on code the runtime has not yet optimised, and threads beside the game's hold that back, so a short run from a
load understates what they gain.

**The units' regains of organisation side by side** (`COrganisation.RunHourly`; `organisation.md`, section 3). Every
unit's hourly regain walked every brigade of every unit on one thread. A unit's regain reads its own brigades, its
chain of command, the map, the countries' figures and the crowding counted before the walk, and writes only its own
brigades - so the units are taken in chunks of 256 on the thread pool, as the weather's provinces are (section 2),
and what the walk did after each regain - a dropped unit settled, a retreat ended - is done after them all in the
walk's order. The step 10.4 ms an hour to 2.5 (two alternated rounds); the state's hash and the record's digest the same.

**The playthrough record's hour beside the AI's phase** (`CTick.RecordBeside`; `playthrough.md`, section 2). The
record's look at the end of every hour - every unit, battle, war, sunk ship and pact set beside the hour before - took
about 10 ms of each hour on its own after the AI. In an ordinary hour - the record begun, no day turned, nothing queued
for removal - it now runs on a thread of its own while the production and tech ministers, the placing of finished
units and the unit AI run, none of which changes what it reads; the unit AI alone takes 30 to 40 ms. `profile ...
hash` writes the record's digest beside the state's hash - the record's block as a save writes it - since the hash
leaves the record out: the same as the build before, 149,348,253 characters. The ordinary hour's median 154 to 146 ms
in one run each, with the regains of the section above in both.

**The production and tech ministers' scripts beside the unit AI's pass** (`CTick.RunMinistersBesideUnits`;
`ministers.md`, *Ours*). The two ministers' scripts, run side by side among their countries on the eight Lua states,
took about 19 ms of an hour - the heaviest country's call, Britain's tech minister up to 300 ms - and the unit pass
waited for them. Now every part that writes the game is done first, in the steps' order - the countdowns, the
desperation, what the scripts read that is made on first use, the theatres' needs they may ask for (read before the
pass changes the agents, about 1 ms an hour), the placing of finished units with its orders held back - and the scripts
run on a thread of their own while the unit pass runs; what each posted goes on the queue after, in the steps' order,
the pass's runs finished last. Not where a game is recorded or played back - its four steps are kept one by one - nor
with the unit AI in turn, traced or fed the original's draws: those go as before. **The organisation's regains and the
war table**: a regain asks who is at war with whom (a march onto enemy ground, a reserve's share), and the table of it
(section 22) is made before the regains, not by whichever asks first; the scripts read it after `CReadFirst`, which
makes it, and the record's ordinary look does not ask it.

**The three together**, on top of section 22's work: two alternated rounds against the build before them (each round
one run of each, warm=1, three days; the machine shared):

| BlackICE | before | after |
| --- | --- | --- |
| 1960: a day | 3,295 / 3,399 ms | 2,943 / 2,923 ms (-12%) |
| 1960: an ordinary hour, mean / median | 103 / 84 ms | 86 / 65 ms |
| 1960: the regains, an hour | 10.3 / 10.6 ms | 2.6 / 2.5 ms |
| 1960: the ministers' scripts, an hour | 11.8 / 11.8 ms, in the hour | 13.7 / 13.5 ms beside, 3.3 waited for |
| 1955 (one round): a day | 3,086 ms | 2,694 ms (-13%) |
| 1955: an ordinary hour, mean / median | 99 / 81 ms | 82 / 65 ms |

The theatres' needs read for the scripts cost 0.9 to 1.0 ms an hour of it. Before section 22's work, against main of
the same day, the three took 1960's day from 5,236 to 4,811 ms (-8%) and 1955's from 4,708 to 4,203; the share they
save grew as the rest of the hour shrank. The state's hash and the record's digest the same on both saves, and again
against the build with section 23's and 24's work; `headless ... checkkept` two days of the 1960 save, nothing thrown;
`replaycheck` 14 of 14 days and `twomachines` every midnight the same on a new game of the base game, where the
ministers go in turn as before; the tests, with `MinistersBesideUnitsTests` (the queue the same post for post, aside
and in turn) and a test of each of the other two.

**Not done**, of the parallel lens's list: the midnight's pure parts side by side and applied in order (attrition,
upgrade targets; estimated 50 to 70 ms a midnight), the longest country's unit-AI pass split (about 20 ms an hour, an
audit of what the agents share), and the intelligence rebuild side by side, which slowed per thread for a reason not
found. The ministers beside the pass would want each step's posts, draws and numbers kept apart to run while a game is
recorded.

## 26. Who stands where, kept through a unit's removal

Measured 2026-12-13, headless, `OpenHOI3.SaveCheck profile` in Release (.NET 8): BlackICE's 1960 save, three days after
a day's warm-up (`warm=1`), played as the save's Germany, each build run twice, the runs alternated; the build before is main's of that day,
without sections 22 to 25. The surrender of the second midnight after a load is in the window (its cause is a
faction's order lost by the saves of that game, `savegame.md`, section 14, not this section's).

A unit taken out of the game - `CPendingUnitRemovals.Remove`, whatever the reason - and one going over to another
country in a surrender (`CAnnexation.GoOver`) each threw the table of who stands where away
(`CGameState.ForgetPositions`), and the next removal's own `CCombatRetreat.RemoveFromGame`, taking its unit off the
table, made it whole again first: a surrender of a country with some 680 units made it 686 times, 1.4 to 1.9 ms each.

**What was done** (nothing a game plays changes): the table is kept (`CGameState.PositionsKept`). `RemoveFromGame`
takes the unit off it where it stands, and what it carries is taken out the same way; what it commanded is handed to
the top of the order of battle - which changes the order the units are walked in, not where any stands - and a unit
going over changes owner and list, not province. Made again, a table keeps the order its last one had for every unit
that stood in it and puts only those it did not hold at the ends of their provinces (`CUnitPositions`), so a table
that holds every unit standing on the map where it stands, and nothing more, comes out itself whatever the walk's
order: so does every reader between the removals. Every other caller of `RemoveFromGame` - a sunk fleet, a shattered
unit, a merge - kept the table already. The table that is not whole when a removal asks it (a unit just made, the
hour's check) is brought up to date first, as before.

**How it is checked**: where what is kept is checked (`CGameState.CheckKept`, the tool's `checkkept`), every removal
and hand-over makes the table again from itself and sets it beside the kept one, unit by unit and in order, a
difference thrown (`CUnitPositions.SameAs`). `UnitPositionsTests` sets a removal of a corps whose division stands
elsewhere beside the table it leaves, no table made, and a unit moved behind the table's back beside the check that
finds it.

**A province's list stays the live table's after a removal** (found in review). Thrown away, the table
left a walk of `UnitsIn` or `Positions.Of` going over a list nothing changed any more, the walk's later removals and
moves going to the table made again; kept, they change the list walked, which a list's own walk throws at. Every walk
of a province's units in `lib/`, `src/` and `tools/` was read for a removal, a hand-over or a move inside it, directly or
through what it calls: the battles (`CCombats`, `CNavalBattle`, `CAirBattle`, `CBombing`, `CCombatRetreat`,
`CCombatModifiers`), movement (`CMovement`, `CMovementRules`, `CRouteFinder`), transport and carriers, the rebels
(`CRebelSiege`, `CResilientRetreat`, `CSuppression`, `CUndergroundAi`), the missions, the script's scopes and
conditions, intelligence, theatres, supply, agreements, the Lua's `CProvinceClass`, every unit-AI agent, the interface's
texts and the tool's trials. **None changes it while walking the list itself**: those that can - a battle's offer to
everyone standing there, a battle finished and its province looked at again, a nuclear strike - already walk a copy
(`ToList`), `CRebelSiege` returns as soon as it takes the province, and the rest only read, or post. The removals
themselves walk lists of their own (a country's `UnitsInOrder`, a battle side's copy, the stranded and the rebels
gathered first). Nothing was changed; `UnitsIn` says it, and `UnitPositionsTests` sets the pattern beside a copy's walk.

| headless, `profile` from the 1960 save, two runs each | before | after |
| --- | --- | --- |
| the surrender's step (`CAlignment.RunDaily` and `CSurrender.RunDaily`), three days | 1,505 / 2,122 ms | **617 / 611 ms** |
| of which who stands where made again | 948 / 1,289 ms, 686 times | 56 / 48 ms, 27 times |
| the surrender's midnight, 1960.1.2.23 | 2,184 / 2,943 ms | **1,379 / 1,220 ms** |
| an hour that turns a day, mean | 1,072 / 1,324 ms | 791 / 733 ms |
| ms a game day | 5,458 / 5,906 | 5,707 / 6,094 |

The game day did not move with it: four agents shared the machine, and the steps the change does not touch - the
movement and the unit AI - ran 10 to 15% slower in the runs after than before, more than the 0.9 s the surrender
gives back over three days.

**On top of sections 22 to 25**, one run each the same way: the surrender's step 1,406 ms to 515, its midnight 1,955 ms
to **1,105**, 2,902 ms a game day to 2,766, the hash the same.

**Nothing of the game changed.** The 1960 save's hash after the three days the same part for part with the build
before; played headless to 1960.1.4 with every kept answer checked (`checkkept`), none thrown and the midnight hashes
the build's before. All tests pass.

**What is left** of the surrender's step, about 0.6 s, was not looked into.

## 27. The distances by sea measured beside the load

Measured 2026-12-13, headless, `OpenHOI3.SaveCheck profile` in Release (.NET 8): BlackICE's 1960 save, three days from
the load with no warm-up (the stall is the first day's), played as the save's Germany, each build twice, alternated;
the build before is main's of that day, without sections 22 to 26.

The table of distances by sea (`CNavalDistances`; `fleetsandair.md`, section 3) was measured a row at a time as it was
first asked. On a load of the 1960 save the second hour's sea targets of Germany's unit AI asked for over two thousand
rows: 740 to 800 ms in that hour, the slowest ordinary hour after every load; about 2,700 rows, 33 MB, in three days.

**What was done** (nothing a game plays changes): the table is the map's - the provinces' edges, centres and ports,
none of which a game changes - so `CMap.NavalDistancesFor` makes one from the first world built on the map and hands
it to every world after, and starts measuring every row side by side then, on every core but one, beside whatever the
loader goes on to do (`MeasureAllBeside`). A row asked for before it is measured is measured by the asker, the same
row; of two measuring one at once the first kept. The table keeps nothing of the world it was made from: its steps
between places are made with it. In the client the first world is the front end's, built at start-up, so the table is
measured while the menus show and no load waits for it; a tool's load starts it once the save is parsed and it runs
beside the rest of the reading. Nothing joins it but `profile`, which waits for it before the first hour so that
nothing timed runs beside it, and says how long that was.

**Not the map's cache.** The cache the client builds holds the original's `navaldist.bin`, one triangle of the table,
which agrees with ours on Their Finest Hour's map to the cell and both ways (`navaldist`, 13 December 2026). Reading it
would save the measuring's processor time and not a moment a player waits: the folder is the client's alone, tools and
the headless game have none, and the client has the table measured long before any game asks. It would also make the
table the file's - written from the shapes' centres where a game measures from `GameCentre`, which differs where a
centre lies on row or column nought. Measured first, as the rule is: no cache.

**How it is checked**: a game whose kept answers are checked (`CGameState.CheckKept`, the tool's `checkkept`) asks a
table of its own, made from its own provinces and measured a row at a time as it asks, which sets each row beside the
map's table and throws where they part. `FleetsAndAirTests` sets a table measured side by side beside the rows measured
one by one, and a game given another map's table beside the check that finds it.

| headless, `profile` from the 1960 save, no warm-up, two runs each | before | after |
| --- | --- | --- |
| the hour of 1960.1.1.2, the unit AI's sea targets | 1,039 / 982 ms, 801 / 737 of them | under 200 ms |
| the sea targets in three days | 1,128 / 1,044 ms | **257 / 280 ms** |
| the slowest ordinary hour | 1,039 / 982 ms | 574 / 567 ms |
| the load | 17,756 / 17,914 ms | 17,986 / 17,975 ms |
| the table measured beside the load / waited for after it | - | 1,460 / 1,164 ms; 0 ms |
| ms a game day | 6,157 / 6,257 | 5,998 / 5,726 |

The measuring took 1.2 to 1.5 s beside the load on a machine four agents shared, about 210 ms on all sixteen cores
after a load as the prototype measured it; the load took no longer. What it holds is the whole table, 5,955 rows of
sixteen bits, 71 MB, once for the map, where a game held the rows it had asked - 33 MB after three days of the 1960
save, more as a game goes on.

**On top of sections 22 to 26**, one run each the same way: the hour of 1960.1.1.2 830 ms, 729 of them the sea targets,
to under 200; the sea targets in three days 983 ms to 327; 3,747 ms a game day to 3,485 (section 26's surrender with
it); the hash the same.

**Nothing of the game changed.** The 1960 save's hash after the three days the same part for part as the build
before; played headless to 1960.1.4 with every kept answer checked, none thrown and the midnight hashes the build's
before. All tests pass.

## 28. Sections 22 to 27 reviewed: the ministers beside the pass soaked, the theatres' needs, four cores

Measured 2026-12-13, headless, `OpenHOI3.SaveCheck` built in Release (.NET 8), BlackICE's saves of the headless game of
2026-12-11, the machine shared with other agents' runs.

**The ministers beside the unit pass, against everything in turn.** The path of section 25 is off wherever a game is
recorded, played back or played between machines, so `replaycheck` and `twomachines` never take it. `headless ...
load=<save> hash` set beside the same with `inturn` - which runs the unit AI's countries and the two ministers' scripts
in turn - from four saves: 1936 ten days, 1944 eight, 1955 six and 1960 six. **30 of 30 midnights the same**, every
part of the hash, the Lua with no error in any run (`savecheck.md`, *headless*).

**The theatres' needs, read for every country or refused.** While the ministers run beside the pass, a country whose
needs were not read before it was read live, from the agents the pass rewrites. Reading every country's with agents
before the pass, `profile 3 ... warm=1`: **14.3 ms an hour** (1,030 ms in 72 hours), against 0.9 ms for the due
ministers' countries alone - so the read stays the due countries', and a country not read is refused with a throw while
the pass runs (`CProductionAi.TheatreNeeds`; `ministers.md`, *Ours*). A script is handed its own country's AI alone, so
none asks.

**On four cores** (`taskset -c 0-3`), `profile 3 ... warm=1 hash` of the 1960 save, main's build of the day (without
sections 22 to 27) and the branch's with this review, alternated twice:

| BlackICE 1960, 4 cores | main | the branch |
| --- | --- | --- |
| a day | 6,203 / 5,495 ms | **2,899 / 3,848 ms** |
| an ordinary hour, mean / median | 220 / 163, 192 / 164 ms | 97 / 73, 127 / 97 ms |
| an hour that turns a day, mean | 1,130 / 1,083 ms | 675 / 931 ms |
| the movement and theatres, an hour | 97.1 / 85.1 ms | 20.7 / 25.2 ms |
| the regains of organisation, an hour | 14.1 / 12.8 ms | 4.6 / 6.8 ms |
| the surrender's step, three days | 1,595 / 1,539 ms | 590 / 998 ms |
| the unit AI's pass, an hour | 37.3 / 31.7 ms | 33.1 / 44.2 ms |
| the production minister's scripts, an hour | 5.6 / 5.2 ms, in the hour | 7.3 / 11.5 ms, beside the pass |
| the record's look, an hour | in the hour | 13.5 / 19.3 ms, beside the AI's phase |
| what the ministers' scripts were waited for, an hour | - | 3.0 / 4.3 ms |

**The work still gains on four cores**: a game day 30 to 53% shorter round by round, the first round's near what it is on sixteen (2,858 ms a day
unpinned the same hour). **What is slower** is what now shares the four cores: the production minister's scripts,
run beside the unit pass, take longer by the clock (they are no longer in the hour's own time, and the hour waits for
them 3 to 4 ms), and the unit pass in the second round, with the record's look and the scripts on the same cores;
the intelligence's daily rebuild went 32 / 45 ms to 40 / 64. The second round of the branch ran a third slower than
the first throughout, the machine's other load; neither main run was below either of the branch's. The hash the same
in all four runs, and the record's digest the same as the build before the review.

## 29. The tech minister's asking kept over its run

Measured 2026-12-13, headless, `OpenHOI3.SaveCheck profile` in Release (.NET 8): BlackICE's 1960 save, three days after
a day's warm-up (`warm=1`), played as the save's Germany, each build run twice, the runs alternated, and its 1955 save
once each; the build before is the one with sections 22 to 27. Four agents shared the machine.

The growth lens of the same day found hours 6 and 7 of a 1960 day at 300 to 500 ms, Britain's and the Soviet Union's
tech ministers 150 to 350 ms a call, and traced it to `CanResearch`. By this build, with the buildings found by key
(section 22) and the ministers beside the unit pass (section 25), what was left was smaller: timed inside the calls,
the Soviet Union's run 42 to 50 ms, 37 to 45 of them in `CanResearch`, and every country's runs in three days 1,159 ms,
494 of them in `CanResearch`. BlackICE's `Process_Tech` walks every technology at each of its passes and, with nothing
left to research in 1960, goes on to the sixth: **7,050 asks a run, of the same 1,175 technologies**. Each ask worked
out the technology's `allow` block again in a scope of the country, and the two atom bombs' blocks may walk every
owned province ten times each, a new scope per province - the Soviet Union's 2,961 provinces, 5 ms a bomb.

**What was done** (nothing a game plays changes):
- **Kept over the run** (`Research.CResearchKept`): `RunTech` hands the minister an object that keeps
  `CResearch.MayResearchNext` - the level arithmetic and the `allow` block - by technology, worked out at the first ask;
  whether the technology is queued is asked each time. It is let go when the call returns, so a script that holds on to
  the minister and asks later is answered afresh. **The span is safe**: the script only reads the game and posts, and what
  it posts runs after it; the unit pass running beside it writes nothing of the game but what the AI keeps for itself,
  which no condition reads; what an `allow` block reads - technology levels, flags, modifiers, variables, the date, wars,
  factions, control of provinces, buildings, ports, planes, battles fought - changes only by commands and passes, none of
  which runs inside a minister's call; the one thing a condition may make, `check_variable`'s nought for a variable not
  there, answers the same made or not, and was made (or set aside for after the runs) at the first ask; and no
  condition draws on a generator. One object a run, on the run's own thread: nothing kept is shared between threads,
  nothing is static, nothing is saved.
- **The scope's country looked up only by the names that read it** (`CNamedConditions.Holds`): a building's level is
  asked of the province, and the country was looked up for nothing at every province of an `any_owned_province` walk -
  the atom bombs' 5 ms to 2.5. Every condition on a building gives that lookup back, a decision's or a triggered
  modifier's as well.
- **Not done: a scope made once for the walk.** `CEventScope` is made anew for each province (`With`); one made once and
  moved from province to province, its state of chance put back each time, was tried and gave about 0.4 ms of the
  Soviet Union's run, within the noise, for making a type every condition shares mutable. Left as it is.

**How it is checked**: where kept answers are checked (`CGameState.CheckKept`, the tool's `checkkept`), every ask is
worked out again and set beside the kept answer, and every kept answer again as the run ends; the first difference is
thrown when the call has returned - outside the script, where a C# exception may go. `ResearchTests` sets a kept answer
beside a change made between two asks and one made after the last; `LuaMinisterTests` runs a minister that asks twice and
a minister held after its run that asks afresh.

| headless, `profile` from the 1960 save, two runs each | before | after |
| --- | --- | --- |
| `CanResearch` inside the calls, three days (timed in a build of its own) | 494 ms | **222 ms** |
| the Soviet Union's call / of it `CanResearch` | 42-50 / 37-45 ms | 8-15 / 5-9 ms |
| every tech minister's call, three days (the same build, one run each) | 1,159 ms | 762 ms |
| the tech minister's step beside the unit pass, three days | 523 / 526 ms | **320 / 443 ms** |
| the ministers' scripts waited for after the pass, three days | 268 / 250 ms | **120 / 154 ms** |
| hour 6, ms a day | 89 / 91 | 82 / 111 |
| hour 7, ms a day | 105 / 106 | **73 / 85** |
| ms a game day | 2,723 / 2,753 | 2,828 / 3,145 |

The 1955 save, one run each: the step 395 ms to 288, waited for 248 ms to 62, hours 6 and 7 102 and 110 ms a day to 76
and 74, 2,703 ms a game day to 2,597. **The game day does not show it**: the scripts run beside the unit pass, so what
they give back is only what they outlasted it by, a few milliseconds in the hours a big country's minister is due;
the second run after was the slowest of the four on every step the change does not touch (the unit pass 2,460 ms
where the other three took 2,058 to 2,071), the machine's, not the change's. The rest of the processor's time goes to
the other threads.

**Nothing of the game changed.** The state's hash and the playthrough record's digest after the three days the same
part for part as the build before, on both saves and in all four 1960 runs; played headless to 1960.1.4 with every kept
answer checked, none thrown and the midnights 1dbce234aba844e5, b8a92638b9e83af9 and 2bae4be0912ab496, the build's
before. All tests pass.

**What is left**: the tech minister's calls are now mostly the script's own Lua; `profile` now tells each hour's time by
the clock hour it began at, which is where a minister's hour shows.

## 30. The supply network remembers its last making

Measured 2026-12-13, headless, `OpenHOI3.SaveCheck` in Release (.NET 8): `supplybench` on BlackICE's 1960 save of the
headless game of 2026-12-11, 300 occupied provinces handed back one by one; and `profile` on the 1960 save of the game
of 2026-12-08, played as the United States three days from the load with no warm-up, whose midnight of 1960.1.2 hands
back the land a peace returns - 835 makings in the three days, most of them at that midnight. The build before is
`pr-sim-speed`'s of that day before sections 28 to 30, each run twice, alternated.

The network was made whole at every change of hands outside a batch (section 16), and the peace's midnight makes it
for each province given back, the next province's day reading the network the last left: 3.6 to 3.9 ms a making on
that save, and 1.3 to 1.4 ms more carrying the AI's areas over. A hand-back changes the land of two countries.

**What was done** (nothing a game plays changes; `supply.md`, section 2, *Ours: what the last making worked out,
taken again*): the network is still made whole, in the same order and with the same ties, but a making takes again
what the last one worked out where nothing it read can have moved (`CSupplyScratch`, kept by the game, never saved):

- **each province's most infrastructure** and the most a province that is no capital can be worth, while the game's
  counts of roads and of naval bases built have not moved (`CGameState.BuiltChangesOf`);
- **a country's areas**, where the provinces an area can start from at its place are the last making's one for one in
  their list's order - the walk crosses those and the map's edges alone;
- **a group's depot that no capital decided**, scored province by province - land held across the sea, an occupied
  block: where its areas are areas taken again, in the same order, and nothing else the scoring reads has moved
  (whose home each area is, whether it may hold a depot, each province's capital term and whether its owner's capital
  is in its area), forgotten whenever a road or a naval base is built;
- **a depot's distances and hops**, where the provinces drawing on it are the last making's and no step of theirs has
  moved - the spread crosses only those.

And a theatre's areas, gathered again from its provinces with each network, look a province's area up in the set
only where it is not the last province's (`CTheatreProvinces.RebuildAreas`).

**Not done**, each for a reason: a coastal list for the ports' ranking (tried: 0.03 ms of a making, within the noise);
an area's neighbours taken through the kept areas, the holders' lists from a log of changes (0.35 and 0.2 ms a making,
each needing the walk it would save to tell what moved); the AI's areas carried over by the kept areas (each theatre's
harbours are ranked from all its provinces at each making, and which of them lie in kept areas is the same walk); and a
split or merge of the one area a province leaves or joins, the original's way - a merge leaves its provinces in
another order than a whole making's, and with it a depot's tie (section 4).

**How it is checked**: where what is kept is checked (`checkkept`), every making is made again from nothing beside it,
in new arrays, and the two set beside each other in everything they give - each province's depot, distance, hops and
area, each area's holder, provinces, ports, neighbours, flags, group and AI grouping, each group's depot and areas
(`CSupplyDigest`) - a difference thrown, where it is said. `supplybench` digests every making it times, so two builds
are set beside each other on one line. `SupplyNetworkTests` set a making with what was kept beside one from nothing
after each of a run of changes - of hands, a capital, a port and roads built, an owner, roads worn - and a depot scored
whole taken again through changes elsewhere, a home moved and owners changed; with the home left out of what is
compared, the check throws.

| | before | after |
| --- | --- | --- |
| `supplybench`, a making | 3.886 ms | **2.114 ms** |
| of which its areas, ports and neighbours / the distances / the groups and their depots | 1.872 / 1.224 / 0.647 ms | 1.223 / 0.439 / 0.304 ms |
| the AI's areas carried over, a making | 0.323 ms | 0.207 ms |
| a hand-back with its making, median | 3.499 ms | 2.044 ms |
| the digest of every making | `B678245040A4E4FD` | `B678245040A4E4FD` |
| the peace's save: a making, 835 in three days | 3.632 / 3.950 ms | **1.906 / 1.916 ms** |
| the AI's areas carried over, a making | 1.305 / 1.384 ms | 1.170 / 1.313 ms |
| the peace's midnight, 1960.1.2.23 | 3,174 / 3,125 ms | **2,289 / 2,371 ms** |
| of which the network made / its areas carried over | 1,577 / 645 ms; 1,590 / 631 | 833 / 550 ms; 834 / 636 |
| ms a game day | 5,908 / 6,807 | 5,380 / 5,547 |
| the 2026-12-11 game's 1960 save, three days `warm=1`: 13 makings | 4.42 / 4.66 ms each | 2.97 / 3.31 ms each |

A making is now as cheap as carrying the AI's areas over beside it: on the peace's save 1.9 ms against 1.2 to 1.3. Of
what is left of a making, the areas' part is most - the provinces gathered by holder, the two changed countries'
areas walked, the ports and neighbours of every area.

**On top of section 29**, rebased, one run each the same way against `pr-sim-speed`'s build with it: the peace's
midnight 3,203 ms to 2,377, a making 3.660 ms to 1.900, 5,934 ms a game day to 5,513; the 2026-12-11 game's 1960 save
2,848 ms a game day to 2,827, its 13 makings 4.40 ms each to 2.94.

**Nothing of the game changed.** The state's hash and the playthrough record's digest after three days the same part
for part as the build before, on the 2026-12-11 game's 1960 save and on the peace's save. Played headless with every
kept answer checked (`checkkept`) - every making set beside one from nothing - none thrown: the 2026-12-11 game's 1960
save to 1960.1.4, the midnights 1dbce234aba844e5, b8a92638b9e83af9 and 2bae4be0912ab496 the build's before; the
peace's save to 1960.1.3, the midnights 9256e9b5a07224e7 and c89467d5da481190, the build's before played without the
check. `supplybench` with `checkkept`, 300 makings, none thrown. `reload` (a new game of the base game to 1 February
1936, saved, loaded and played 48 hours beside the game played on) tells the same paths as the build before, none of
them the network's. All tests pass.

## 31. Beside the original again, 2026-12-16

The comparison of section 2 (6 December) made again after the work of sections 22 to 30, with the late war and BlackICE
in it, which that one had not. The user's machine, one program at a time, the top speed, some 200 seconds each, **one
run each**; this engine an export of `e05312b2`, by `--run --perf=200`. Played as **Ireland** in all of them: a country
out of the war, not one at the centre of it.

| days a minute | this engine | the original | |
| --- | --- | --- | --- |
| the base game, a save of 1 January 1936, 14:00 | **221** | 117 | 1.9 times |
| the base game, a save of 20 June 1944 | **80** | 48 | 1.7 times |
| BlackICE, a new game of 1 January 1936 | **87** | 45 | 1.9 times |

In hours run: this engine 17,674, 6,367 and 6,946 in 200 seconds; the original 9,462 in 202.7, 3,857 in 202.3 and 3,620
in 202.9. The original by the minute: 128, 109, 113; 45, 49, 49; 42, 47, 46. Its 117 is the 118 of 6 December, so the two
days can be set side by side; none of its runs was stopped by a message.

**The late war has turned.** On 21 November a day of 1944 took 1,047 ms here to the original's 809, and one of 1941 798
to 682 (`docs/worklist.md`). Those were timed without the original's drawing, and headless here, so they are not the same
measure as this table's.

*Read with it*:

- Both engines had a player's folder of their own with the same settings - the interface's size 1920 by 1080, a monthly
  autosave, the music off - and their windows behind others. This engine's frames not waiting on the screen: 312, 309
  and 499 a second. The original's were not counted.
- In the same 200 seconds this engine comes further into the game - from January 1936 to January 1938 where the original
  comes to January 1937 - so its figure holds later and heavier months than the original's.
- **BlackICE is not the same game in the two**: the original runs it with BiceLib, this engine in the enhanced mode with
  its playthrough record. That is how each is played.
- BlackICE was begun as a new game because the original crashed on entering a save of 28 November, some 275 of the mod's
  commits old, as it gave a battle its terrain's modifier - probably a battle the mod as it is now no longer fits, not
  proven. This engine played that save, at 81 days a minute.
- The original's clock was read from outside, as on 6 December, at the start and about once a minute; nothing was hooked
  while it ran.

**Not measured**: BlackICE late in the war, in the original.

## 32. The map's seam crossed without a hitch

The user, 2026-12-18: the map "feels jittery when moving the camera through the edges of the screen", on a screen of
180 Hz - 5.5 ms a frame. Measured with the camera driven to the right each frame, the game paused, Italy (`--perf`): the
map view took 2.1 ms of every frame, and of it the surface's culling 1.5 ms at the median and up to 11 ms - `CMapCulling`
asked each of some ten thousand meshes, every frame the camera moved, whether it was still there and what layers it had,
two calls into the engine each. One frame in a hundred ran past the screen's refresh.
The camera crossing the map's seam stopped the frame: the 2D view folds its camera back onto the map there, the
surface's was folded with it, and every tile of the land was given the copy of the map on the other side in one frame -
its world matrix set again on each of its materials, which Godot then uploaded as it drew. Now the surface's camera runs
on a lap east or west and a tile changes copy only as it passes half the world away (`mechanics/mapdraw.md`, section 3).

Each entry now keeps the layers last given to its mesh, and the engine is asked of only where they change (nothing else
sets a surface mesh's layers after it is made). The same run: frames 4.38 / 4.78 / 6.27 ms at the median, 95th and 99th
hundredths before, 3.73 / 4.17 / 4.53 after; the map view 2.12 to 1.45 ms at the median.
Measured with the `Play OpenHOI3 (fast)` build, Germany at the start, a jump of the minimap from beside the seam to
just over it set beside a jump as long that crosses nothing, by `--perf` phases; the surface's part timed by a probe
taken out after:

| | before | after |
| --- | --- | --- |
| tiles given another copy, crossing the seam | 1,742 of 1,774 | 32 |
| their world matrices set | 25.1 ms | 0.5 ms |
| the surface's whole update | 33 ms | 6.8 ms |
| the worst frame of the crossing | 41.5 ms, 35.6 of it drawing | 13.0 ms, 11.9 of it drawing |
| the same jump crossing nothing | 45 tiles, 0.7 ms | the same |

The camera's place drawn a lap away was set beside the same view in the map's own lap, Europe from close by with a
headquarters' lines up: a lap west the pictures are as alike as two runs in the map's own lap are; a lap east some
thousands of pixels move by a shade and a few dozen by more, the last bits of the larger coordinates.

A frame of some 50 to 65 ms seen in the phases after the crossing, with the camera still as much as moving, was the
measuring's own: the writing of the phase before, counted as the next phase's first frame (section 14). The crossing's
phase followed none, so its figures above are the game's. Standing still with no phases, 7,679 frames held none over
18 ms but the first.

**A scroll held at the highest hitched every third crossing**, which the user felt: the camera was set back on the map
at two laps whatever it was doing, every tile given its copy again in a frame of some 45 ms, once in about 3.5 s of the
arrow key held with the whole map on screen. It is set back now only where it has stood still half a second, or where
its lap would draw coarser than a tenth of a pixel at its zoom (`mechanics/mapdraw.md`, section 3).

**And the scroll's garbage brought a young collection every 2.5 s**, each holding its frame some 21 ms: with the whole
map on screen every tile changes copy once a lap, a dozen a frame, and each change handed its effect's parameter names
to the engine as strings, which the engine's C# makes into a name of its own at every call, and walked its materials
through an enumerator. The surface keeps its parameter names as the engine's names now, made once, and asks a tile's
two materials by their places.

Measured with the `Play OpenHOI3 (fast)` build, Germany at the start, the whole map on screen, the arrow key's scroll
east held by a probe taken out after:

| | before | after |
| --- | --- | --- |
| the map view's allocation a frame of the scroll | 30.5 KB | 9.5 KB |
| the whole frame's, the frame log's own 8 KB in it | 56 KB | 40 KB |
| young collections in 15 s of the scroll | 6 | 3 |
| the worst frame crossing the seam, 17 laps of it | 45 ms every third crossing | 22.5 ms, none at the seam |
| the camera set back once the scroll stopped | - | one frame of 65 ms, nothing moving |

The rest of the scroll's garbage is the tooltip of the province under the pointer, made again each frame as the map
moves under it (13 KB a frame), and the frame log's own; not looked into.

## 33. A game's memory left standing: flat here, and Direct3D 12 beside Vulkan

A player reported his game's memory climbing to 40 GB, also while it stood paused, and 20 GB and climbing again after
a load - BlackICE, September 1936, 64 GB in the machine. **None of it was brought about here.** Measured 2026-12-21
on an export of main's with BlackICE, a card with 16 GB of its own, Direct3D 12, the process's own memory read every
five or ten seconds from outside, the window behind the others:

| the game left standing, paused | over | the process's own |
| --- | --- | --- |
| a new game as Germany, the pointer over the map and the top bar | 10 minutes | 5.1 GB, within 15 MB |
| after 15 days run, and after 62 with two autosaves written | 2 and 9 minutes | 5.5 GB, within 15 MB; 5.8 GB, within 40 MB |
| a save of December 1936, and one of December 1944 as Ireland and as Germany | 3 minutes | 5.3 GB; 5.6 GB, within 15 MB |
| the pointer moved over 150 places with a click every tenth | 2 minutes | within 15 MB |
| the Wiki on its main page, a country's and a war's with its map | 2.5 minutes | 6.0 GB, within 45 MB, falling |
| the production screen; the mod's window; the weather map; zoomed out | 2 minutes | within 25 MB each |
| the map scrolled by the arrow keys and zoomed, trees drawn, three map modes | 2 minutes | within 40 MB |

**The clock running at the top speed**, frames between its hours, grew by about 0.8 GB in three to four minutes on a
new game and on the save of 1936: the collector's heap between full collections (section 12), 954 MB of it live in a
heap dump after eight minutes. It was not run for hours.

So what was read here is not it. **Left as what differs on his machine**: his card and its driver, and whatever he
had on screen that a script does not reach. For that the log now says the machine and the memory, and a report is
written by itself (`mechanics/logs.md`, sections 6 and 7).

**Found from his reports and his save, and mended: the battle plans on his map.** His six memory reports, 47 minutes
of one game, had one figure out of all order: the names of the engine's that the program's code holds
(`Godot.StringName`), 9.1 million in the first and 48.3 million in the last, about a million a minute, where a new
game holds seven thousand - and the collector's heap with them, 3.3 GB to 21 GB, its collections stopping the
game for 220 s in all, which is the window not answering. His save, Germany in February 1938, did the same here left
paused: 300 MB a minute, with any screen up. A report that reads what the names say (`logs.md`, section 7) gave five
texts for all of them - `IconPosition`, `IconRotation`, `IconTransparency`, `ArrowColorAlpha`,
`WorldViewProjectionMatrix` - the parameters of the battle plans' icons, set anew every frame.

The map surface keeps a table of the engine's names for an effect's parameters, so that a name is made once and not
at every call (section 32). It was kept by the array of translations the asking came with, and an array compares by
which array it is: the battle plans make one for each call, so no asking of theirs was ever found again, and each
added an entry - the array, the text, a name of the engine's - that nothing let go of. Every frame, for every icon and
arrow on the map, paused or not; a game with no battle plan drawn, which every game tried above was, never ran it.
**The table is kept by which translations are asked for** (`CTranslationSetComparer`): the same save left paused,
before and after, on an export, the process's own memory and the names held read by the report after 5, 95 and 185 s:

| his save, paused | before | after |
| --- | --- | --- |
| the names held after 5 s, 95 s | 89,808; 1,475,687 | 17,830; 7,165; after 185 s 16,834 |
| the process's own memory after 5 s, 95 s, 185 s | 5.3 GB, rising 300 MB a minute | 5,206 MB; 5,190 MB; 5,193 MB |

The plans' icons are drawn as before, seen on the save. Checked by `TranslationSetComparerTests`: a thousand frames'
askings with an array of their own each are four entries.

**Direct3D 12 holds 1.8 GB more than Vulkan here.** The same new game, paused, started with
`--rendering-driver vulkan` before the engine's `--`: 3.4 GB of its own where Direct3D 12 holds 5.2 GB, the map and
the interface drawn the same to the eye. The first memory report of a new game of the base game's on Direct3D 12
shows where that stands: 45 allocations of 64 MB, 2.9 GB of the process's own 4.6 GB, against a collector's heap of
0.4 GB. Whether those are the engine's own blocks or the driver's was not read, and nothing was changed for it:
`project.godot` asks for Direct3D 12 on Windows as before.

## 34. What the AI's odds and the quiet fronts cost

The fix `ai_odds_as_battle` and the quiet fronts with their limit (`mechanics/moving.md`, 11.4 and 11.7), the build before the
first of them beside the build with all of it. Measured 2026-12-22, headless, `OpenHOI3.SaveCheck profile <install> 3 warm=1
save=FILE hash` in Release (.NET 8), BlackICE, one run at a time and the two builds in turn; the median of four runs, of five
in the winter and the last line, in ms:

| the game | a day, before | after | an ordinary hour | the unit AI, three days | its attack step, three days |
| --- | --- | --- | --- | --- | --- |
| January 1940, both lines quiet | 1,776 | 1,621 | 59.9; 52.1 | 735; 882 | 323; 358 |
| July 1940, the campaign in France | 2,038 | 1,894 | 70.3; 63.7 | 1,239; 1,196 | 467; 527 |
| January 1945 | 2,697 | 2,557 | 95.8; 89.9 | 1,865; 1,896 | 383; 501 |
| January 1940, all of it switched off, the same game by the hash | 1,863 | 1,886 | 62.9; 63.1 | 847; 922 | 289; 314 |

A day is no slower. It is quicker in the first three because another game is played, not because the code is: the last line is
the code's own cost, 1 per cent, within the spread of the runs.

**One thing was mended for it.** The odds asked for a unit's terms twice, once for its attack by day and once for its defence.
The night is against the attack alone, so one working out gives both (`CCombatModifiers.DayProducts`). Before that the attack
step of the three games took 527, 753 and 680 ms, against 373, 502 and 451 of the build before beside it. The hash is
the same with and without the mend.

**What spoiled runs on the way**: a mod's file edited between two of them, and the install's copy of the mod written to while one
loaded, whose AI then ran without its scripts. A mod's Lua is read from the install, so a run is
compared only where nothing writes to either, and a hash that differs is explained before a figure is used.

## 35. What the prepared fronts cost

The prepared fronts (`mechanics/moving.md`, 11.8), the build before them beside the build with them, BlackICE with its file of
six entries. Measured as in section 34, the median of four runs, in ms:

| the game | a day, before | after | an ordinary hour | the unit AI, three days |
| --- | --- | --- | --- | --- |
| April 1940, five entries at work | 1,564 | 1,679 | 49.7; 54.0 | 927; 1,057 |
| February 1941, Yugoslavia's at work | 1,662 | 1,651 | 54.6; 54.3 | 1,214; 1,341 |
| January 1945, none at work, the same game by the hash | 2,486 | 2,518 | 87.4; 88.8 | 1,806; 1,848 |

The last line is the code's own cost, 1 per cent, within the spread. April 1940 is another game, with more marching and
fighting in it; of its 115 ms a day the working out of the entries is about 27.

**One thing was mended for it.** Every country was asked for every entry's border, province by province: 3.0 ms an hour in April 1940.
Who borders an entry is now looked up once an hour for all of them (`CPreparedFronts.Borders`): 1.1 ms, the hash the same. The
February line was measured before that.

**The land of allies at peace opened for them** (`CHostLands`), three runs of each build: March 1941 with 33 divisions lined up in
Hungary and Romania, 1,700 ms a day before and 1,813 after, an ordinary hour 55.5 and 60.0 - another game, with more divisions on
the line and at the attack; the opening and closing itself is 0.04 ms an hour. January 1945, none open, the same game by the hash:
2,890 and 2,654, the runs of both spread over 2,531 to 3,491.

## 36. What attacking out of an ally's land costs

The fix `allied_access_attacks` (`mechanics/movement.md`, section 3), the build before it beside the build with it, three runs of
each, BlackICE. Both games are the same by the hash, with the fix, without it and before it: March 1941, 1,800 ms a day before and
1,899 after, the runs 1,757 to 1,850 and 1,691 to 1,921; January 1945, 2,629 and 2,594. The friend test is asked last, only of a
step the original refuses.

## 37. What the allies' part of a prepared front costs

The areas of allies given to the theatre that takes a prepared front (`mechanics/moving.md`, 11.8), the build before it beside the
build with it, three runs of each in turn, BlackICE, the median in ms: June 1941 with 80 divisions asked for against the Soviet Union,
2,086 a day before and 2,010 after, an ordinary hour 71.5 and 68.2, the hour that turns a day 417 and 436; January 1945 with no entry at
work, the same game by the hash, 2,639 and 2,642, an ordinary hour 93.1 and 93.5. Within the spread of the runs.

Own divisions alone along such a front (`count_allies`), the same way with a game of the user's running beside both builds: June 1941 with 120 asked
for, 2,458 a day before (2,453 to 2,580) and 2,351 after (2,257 to 2,458); January 1945 with no entry at work 3,031 (2,797 to 3,260) and
3,179 (2,881 to 3,226). The hash the same in both, and within the spread of the runs.

## 38. What the battle plans' own view costs

The plans are drawn into a 3D view of their own, laid over the counters (`battleplans.md`, section 11). Exports of the
build before and the build with it, in turn, two runs each, a base game at the start of 1936 paused in a window of
1760 by 990, standing still; the middle frame's length:

| | before | with it |
| --- | --- | --- |
| 551 icons and 23 arrows on the map | 8.13 and 7.59 ms | 7.92 and 8.03 ms |
| no plan | 3.15 and 3.31 ms | 3.04 and 3.04 ms |

Nothing beyond the spread of the runs, and the view is not drawn while there is no plan. The plans themselves cost about
5 ms at that many icons, before and after alike: each icon is two meshes with a material of its own.

## 39. What moving a stuck ship costs

The fix `unbuildable_ships_transfer` (`mechanics/agents.md`, section 11), the build before it beside the build with it, three runs of each
in turn, BlackICE, July 1944: 2,905, 3,081 and 2,917 ms a day before, 2,826, 2,969 and 2,890 with it, and 3,029, 2,945 and
3,012 with it switched off - which is the same game as before by the hash, its list of rules aside. An ordinary hour's median 91
to 98 ms before and 90 to 97 with it, the hour that turns a day 542 to 675 and 559 to 582. Within the spread of the runs.

## 40. What a record of automation for each player costs

`multiplayer.md`, section 16, the build before it beside the build with it, three runs of each in turn, the base game,
23 June 1941: 1,239, 1,287 and 1,323 ms a day before, 1,263, 1,240 and 1,255 with it, the hash the same. Within the spread
of the runs.

## 41. The message log and the outliner in a war

A player on an i7-6700K found the game slower than the original once at war, and worse with many bombings. A bombing that
ends is a line in the log and one that starts or ends is a row of the outliner, and **both lists made every row again
for any one that changed**: the log a hundred rows a message once it is full, where the original adds the message's rows
at the end and takes one off the front (`mechanics/messages.md`, section 5). The original does make all the outliner's
again (`mechanics/outliner.md`, section 4), but a row costs far more to make here. Whoever hides the log's combat
lines never sees it.

**Now a row that is still there is kept** (`CMessageLogView.Refill`, `COutliner.Rebuild`, by `CGuiListBox.Arrange`), and an
entry a list moves is drawn again, so that its text stands on whole pixels where it is shown.

Measured in an export with its window, 25 s at the top speed, held to four cores and eight threads of an i9-13900KF and
the young collections' budget to 5 MB (`DOTNET_GCgen0size`), as that processor's cache is expected to give: BlackICE, 21 June
1941, Germany, every category of the log shown, every section of the outliner but the allied objectives. Two runs each:

| | before | after |
| --- | --- | --- |
| frames over 50 ms | 19, 20 | 1, 1 |
| frames over 33 ms | 30, 33 | 4, 4 |
| the outliner in all | 306, 288 ms | 83, 83 ms |
| the log in all | not timed | 86, 82 ms |
| game days a minute | 28.4, 28.6 | 31.0, 32.1 |

With the log's combat lines hidden and shown, 40 s each before the change: 1 and 42 frames over 50 ms, 32.9 and 28.2 days a
minute. The midnight hashes are the same, and so is the picture after four days, pixel for pixel.

**What was not the cause**: the collector - a budget of 64 MB in place of 5 took the young collections from 82 a day to 7
and the day from 1,459 ms to 1,439, the mean of three runs each, headless, BlackICE in September 1940 - and the texts
messages write on the map, with and without which the run is the same.

**Not done**: popups nobody closes stand on top of one another and are all drawn; 40 s of that war left unattended took the
frame rate from 356 to 160 a second.

## 42. What the effects of the enhanced mode's own cost a game that uses none

`mechanics/effects.md`, section 10, the build before it beside the build with it, three runs of each in turn, headless, three
days after one played first. The base game, June 1944: 1,487, 1,479 and 1,272 ms a day before, 1,302, 1,417 and 1,383 with it.
BlackICE, December 1942: 4,096, 3,912 and 3,327 before, 3,947, 4,400 and 3,767 with it, where the difference lies evenly over
steps the change does not touch - the machine's, not the code's. The hash is the same in every run of a game, and so is what is
allocated a day, 224 and 1,147 MB. Within the spread of the runs.

### 42.1 The leader effects on a country of many leaders

BlackICE's start, the effects of `effects.md`, section 10.5, run 800 times over, in a Release build. The Soviet Union has the
most leaders of any country, 4,715, of whom 736 are in service; Germany has 2,013 and 687.

| One effect run (median) | Soviet Union | Germany |
| --- | --- | --- |
| one leader by his number | 0.02 - 0.04 ms | 0.01 - 0.02 ms |
| `leader = all` | 0.09 - 0.13 ms | 0.03 - 0.06 ms |
| `leader = all include_inactive = yes` | 0.36 - 0.46 ms | 0.11 - 0.19 ms |

The first run of all is some milliseconds, the code being compiled. **An option's tooltip is made again each frame**, and it
went through every leader to learn whether any would change: three such lines were 0.4 to 0.55 ms and 690 KB made a frame for
the Soviet Union. It stops at the first now: under 0.03 ms and 4 KB. Where nobody in service would change it still goes on
through the rest.

In a save, the 3,979 Soviet leaders not in service, once changed, are 0.9 MB more of 26.7 plain and 0.04 of 2.2 packed; every
country's together 3.2 and 0.2. The time to write or parse it did not differ beyond the spread of the runs.

### 42.2 The conditions, decisions and modifiers of its own

`triggers.md`, section 9; `events.md`, sections 8.1 and 9.1; `modifiers.md`, section 5.1: the build before them beside the
build with them, in games that use none, measured as above. The base game: 1,582, 1,788 and 1,215 ms a day before, 1,219, 1,453
and 1,207 with them. BlackICE, four runs of each strictly in turn on a machine a third to a half busy with other programs:
4,870, 5,900, 4,668 and 5,363 before, 5,999, 5,809, 4,643 and 4,743 with them. The hash is the same in every run of a game, and
so is what is allocated a day. Within the spread of the runs, which is wide here.

## 43. What counting the provinces cut off costs

The day's step over every province (`mechanics/events.md`, section 8.2), the build before it beside the build with it, three
runs of each in turn, BlackICE, December 1942: 3,573, 3,361 and 3,598 ms a day before, 3,220, 3,255 and 3,113 with it - the
game the same by the hash at every midnight, no mod naming events yet. The step itself is 0.64 to 0.79 ms a day; the rest is
the spread of the runs. Measured again over the main branch it landed on, from 15 December 1942: 5,073 to 5,131 ms
a day before, 5,128 to 5,186 with it.

With military access asked of the holder and the check for a province handed over in the same pass, three days of the same
date, three runs of each in turn on a machine busy with other programs: the step 0.65 to 1.27 ms a day before, 0.87 to 1.32
after, the hash the same in all six.

## 44. What keeping corps whole costs

The choice `front_sectors` (`mechanics/sectors.md`, section 6), BlackICE, 1 April 1942, three days, one build with the choice left out and
named in turn, three runs of each: 3,064, 3,073 and 2,981 ms a day without, 2,959, 3,060 and 3,075 with it. Within the
spread of the runs. Left out, the hash is that of the build before.

## 45. What the front sectors cost

The whole choice `front_sectors`, the sectors with it, BlackICE, `profile` over three days, one build with the choice left out and named in turn, three runs of each.
From a save whose corps it had gathered, 1 July 1942: 2,704, 2,591 and 2,736 ms a day without, 2,568, 2,456 and 2,652 with it - no slower.
From one played without it, 1 April 1942: 2,438, 2,494 and 2,473 without, 2,645, 2,804 and 2,759 with it, a tenth more in the first days, while everybody is on the way to his corps. Its own
work is little: the sectors 56 ms and the relief 24 ms of a worker's time a day, over all countries.

The garrison posts, the blocks and the headquarters behind their stretch, the build before them and with them in turn, a day in the mean. From 1 July 1942, played so far without them: 2,654 ms before (seven
runs, 2,541 to 2,857) and 2,758 with (four, 2,708 to 2,832), a twenty-fifth more while every headquarters is on its way to its new place; no pass of the AI's takes longer.
From 1 November 1939, played with them: 1,426, 1,468 and 1,446 before, 1,496, 1,420 and 1,411 with - no slower.

The order along the front and where a spare division waits, from the same day of November 1939 played with the choice: 1,400, 1,440 and 1,483 before, 1,371, 1,362 and 1,376 with - no slower.

No shared places, the corps of what sails and the open front, the same day, the two in turn, on a machine in other use: 1,490, 1,448 and 1,646 before, 1,634, 1,482 and 1,506 with - no slower
beyond the spread.

A corps taking over its sector and the headquarters amid their divisions, Germany at war in the west, the two in turn: 1,679, 1,829 and 1,544 before, 1,786, 1,479 and 1,515 with - no slower.

No step sending a division where another would send it away, the same day, the two in turn: 1,666, 2,243 and 1,564 before, 1,686, 1,793 and 1,712 with - no slower beyond the spread.

Every corps, army and army group in one piece, 1 July 1942, the two in turn: 2,867 and 3,050 before (a first run of 4,982 left out), 3,059, 3,050 and 2,881 with - no slower beyond
the spread. The sectors' own step takes 190 ms of a worker's time a day against 124, nearly all of it looking for corps to exchange. From December 1939: 1,706, 1,743 and 1,815 before, 1,679, 1,799 and 1,830 with.

The rules of a campaign (`mechanics/sectors.md`, 4.1), Germany and the Soviet Union at war on 9 October 1941, the two in turn: 2,333, 2,380 and 2,468 ms a day before, 2,355, 2,248 and 2,435 with, within
the spread. The sectors' own step takes 241 ms of a worker's time a day against 141.

Who stands in another corps' sector (`mechanics/sectors.md`, 6.5), from 1 September 1939, a weekly look among the three days, the two in turn: 2,112, 2,051 and 2,183 ms a day
before, 2,068, 1,936 and 1,933 with - no slower; an hour that turns a day 413 to 436 ms before and 408 to 431 with, the garbage 377 and 378 MB a day.

## 46. What observer games cost any other

`profile <install> 3 warm=1 hash` of a BlackICE game nobody played, saved on 1 January 1945, the two builds in turn: 2,681, 2,631
and 2,669 ms a day before, 2,729, 2,597 and 2,688 with - no slower; an ordinary hour 93 to 95 ms before and 92 to 96 with, the
garbage 992 MB a day and the hash the same. A run of each, side by side in the order, came out at 4,063 and 4,112 with something else
on the machine, and is left out.

## 47. What a watched game without fog costs in a frame

A game watched draws every unit in view (`observer.md`, section 4). Exports of the build before and the build with, in turn, three runs of each:
a BlackICE game on 1 July 1944 looked through Germany, near enough for the counters, the clock running, 25 seconds.

| | with fog | without |
| --- | --- | --- |
| frames a second | 223, 232, 188 | 202, 199, 188 |
| a frame, median | 3.9, 3.8, 4.6 ms | 4.3, 4.4, 4.6 ms |
| a frame, 95th percentile | 8.1, 7.7, 10.1 ms | 9.6, 9.6, 10.3 ms |
| counters made anew after an hour | about 1.0 ms | 2.1 to 2.6 ms |
| draw calls | about 4,800 | about 5,700 |

About half a millisecond a frame, for watched games alone. The third run with fog was slower in everything, its hours too, so something
else was likely on the machine; without it the gap is 10 to 15 in a hundred frames. The game's own speed is within the spread: 152, 157
and 131 hours in the time with fog, 147, 145 and 140 without. In a game played what is shown asks one flag more; that was not timed.

## 48. What a click on another country costs in a watched game

An export, the same 1944 game standing still, Germany and Sweden clicked in turn 40 times: **the interface is made again in 90 to 133 ms**,
Germany's and Sweden's alike, the frame it falls in 140 to 170 ms. Making the whole session again, as the replay bar does, took 1,480 ms
in a debug build, where the interface was 134 of it: 380 for the map with it, 500 for the memory given back, and a loading screen.

**Each interface left 75 MB of video memory behind**: 2,774 MB before the 40 clicks and 5,810 after. Its nodes were freed, but the
materials of its elements - 361 or 838 of them, one to an element - are held by their .NET wrappers until a full collection, which a game
standing still never came to, and under Direct3D 12 the smallest buffer takes a block of 64 KB. They are let go of as the interface goes
(`CSession.ReleaseMaterials`), in 1 or 2 ms: 3,118 MB before and 3,113 after.

**With BlackICE's declared interface**, an export, January 1936 loaded and standing still, three countries clicked in turn fifteen times: 127 to 163 ms, the
first 322; the video memory 893 MB before and 892 after. The materials of the interface language are shared by all that is drawn with them and are
kept (`CUiMaterialBank.Held`).

## 49. The interface's own garbage, in play and as a page opens (2026-12-24)

Looked through after the redesign of BlackICE's interface, on exports, silent, paused, with `--perf` and, for whose memory it was,
`dotnet-trace`'s allocation ticks. **What an interface allocates is felt as its collections**: a young one holds a frame 20 to 45 ms on
BlackICE, with three thousand declared windows in the tree, and nearly every worst frame of a phase below is one.

**At rest a frame made 16 KB for nothing, 143 over a sea.** Now it makes 8, which is the frame log's own:

- **Who stands where was made again every frame** for the cursor of a land unit chosen over a sea. What a screen is shown while no
  command runs is thrown away as the game goes on (`CGameState.ScreensLook`), and every drain of the command queue counted as that, an empty one
  too - one a frame of a paused game. A drain of nothing now leaves it (`CSimulation.PumpCore`). The supply network shown a screen was made again so as well.
- **A tooltip's words** were asked and put together each frame: 2 to 17 KB for most, **206 to 214 KB for a technology's**. They are kept while
  nothing changes (`mechanics/tooltips.md`, section 3), the map's too, which the map moving under a still pointer made each frame (section 32).
- The figure the map's colours follow diplomacy by walked every country beside every other each frame; it is asked where a command has run. The battle plans'
  drawing and the Wiki's maps gathered lists of nothing each frame.
- The province view worked its rows out each frame, and a covert mission's four times a second for a while, which left a key on for up to a quarter of a second after
  its points were spent. All of it is the game's, so it is worked out where a command has run.

**As a page opens or a key fades:**

- **Every declared window heard of every other laid out**, for the few that stand beside one: a call to each of some three thousand for each window of a
  page, and a list of them all copied as each came or went. The few alone are told (`CUiClient.TellRelaid`).
- **A face fading** put a dozen names a layer together in every frame of it (`CUiStyleTween`); they are kept by the layer's name, and a face come to rest is handed over as it is.
- **A long page of the statistics** has one cell for a figure that many rows have (`CLedgerPages.Figure`) and its rows' words are read off the page as they are drawn.

| BlackICE | before | after |
| --- | --- | --- |
| a frame at rest, the map | 16 KB | 8 KB |
| a land unit chosen, the pointer on a sea, a frame | 143 KB, 1.55 ms | 8 KB, 1.24 ms |
| the technology tree scrolled under the pointer, a frame, and in all | 248 KB, 161 MB | 24 KB, 48 MB |
| a category opened the first time, the worst frame | 31 ms | 11 ms |
| the United States, 1960: the figures of 13,549 brigades (page 17) made the first time | 78 ms, 28 MB | 23 ms, 13 MB |
| the same save, the page of its brigades (14) turned to, the worst frame and its garbage | 142 ms, 22 MB, a collection and the script's looking in it | 12 ms, 5.6 MB |
| the statistics opened there | 101 ms | 29 ms |

**A script's `press:` by a name is no frame's any more**: the looking goes through every node, 17 to 20 ms and 10 MB, and was counted with what the press
brought up - most of the 57 ms a category's opening was first said to take. The clocks begin again after it (`CClickScript.Aimed`), as after a phase's writing.

**Left**: the four pies of the land army in 1960 are 35 to 45 ms the first time, the supply, the fuel and the reinforcement of every brigade; and a switch of density, 2 MB a
frame while every window is laid out again.

## 50. The zoom, and an event answered (2026-12-24)

The user: "the game doesn't feel smooth for some reason when zooming in and zooming out", and "when accepting an event, the
animation is stuttery". Measured on exports of BlackICE on a screen of 180 Hz, silent, with two steps of `--click=` made for it:
`wheel:` turns the wheel by the clock as a hand does, and `cam:` writes each frame's time by the clock on the wall and how the map's
camera stands in it - with the screen's refresh waited on and without `--perf`, whose own walks of the tree bring collections on. The
wheel turned over a point off the middle, slowly, fast, and to and fro. How the camera moves was the larger half
(`mechanics/mapdraw.md`, section 9). What held the frames:

- **The interface held and let go at every run of hours: 11 to 15 ms each, on the frame's thread** - 36,000 nodes told of it, nearly all
  of them in screens that are shut. What stops the telling at a hidden window (`CGuiWindow.FollowShown`) was asked for where a mod has
  scenes, and went with BlackICE's last one; it is asked where a mod declares its interface too, and a window hidden with its screen
  counts as hidden. Under half a millisecond.
- **The province names' font was made in the first frame that came low enough for them**: 80 to 208 ms, 105 MB. It is made with the map.
- **A new event's card is made in 8 to 15 ms**, and all that came in an hour in one frame. A card a frame, and none while one is being shut.

| BlackICE | before | after |
| --- | --- | --- |
| twelve quick notches in, 1936, paused: the zoom's greatest speed, in e-folds a second, and its hardest pull, a second squared | 21.4; 282 | 6.3; 20 |
| the map's point under the pointer, how far it went from it | up to 1,228 pixels | 0 (but where the whole map is on screen) |
| the worst frame of those notches the first time | 80 to 149 ms | 14 ms |
| the clock at the top speed, `--perf`: the interface held, 95th hundredth and worst | 13.8; 30 ms | 0.5; 14 ms (a collection in it) |
| the same, the process step of a frame while zooming, 95th hundredth | 16.2 ms | 3.0 ms |

The steps `edge:`, `middle:`, `centre:` and `also:` of `--click=`, made after it, move the map as a hand does while the wheel turns; `cam:`
tells which of them does in its last column.

Of the rest of a zoomed frame the map's surface takes 0.3 ms, the names 0.2, the interface leaning with the camera 0.1, the counters
next to nothing; the GPU 0.6.

**Left**, at the top speed: the hours' own garbage, whose young collections hold a frame 10 to 20 ms five to eight times a second; the frame
after a run of hours, some 6 ms, of it the top bar laid out again 2.5; and the frame a day turns in, up to 45.

## 51. The unit counters on their way (2026-12-24)

What the counters' motion (`mechanics/mapunits.md`, section 13) costs, one export of BlackICE with the player's box off and on, on
the save of 1960 as the United States, over Italy with some sixty stacks in view, silent, `--perf`; the frame's median, 95th and
worst in ms:

| | off | on |
| --- | --- | --- |
| standing still, paused | 1.31 / 1.52 / 16 | 1.31 / 1.61 / 16 |
| the memory a frame there | 8 KB | 8 KB |
| panned by the arrows; of it the counters drawn, median | 2.13 / 2.77 / 19; 0.24 | 2.16 / 2.36 / 18; 0.30 |
| the clock at the top speed for 40 s, twelve days | 1.61 / 4.80 / 137 | 1.79 / 4.97 / 138 |
| the moving itself there (`counters moved`), median, 95th, 99th and worst | - | 0.00 / 0.01 / 0.01 / 0.46 |

In 1936, with the build before it beside: still 1.00 and 0.95 ms, panned 1.88 and 1.80, the top speed 1.68 and 1.64. A motion draws nothing again:
it moves the canvas items of the counters that travel, a few microseconds each, and laying a selected unit's arrow again is some 25;
what is new in a drawing is one look in a table for each counter in view. At rest it is a test of a count.

The midnight hashes are the same with it on, off and in the build before it - five of 1936, and off and on eleven of 1960 at the top speed.

## 52. The arrows of units' ways filling between the hours (2026-12-25)

What it costs that an arrow fills evenly (`mechanics/mapunits.md`, section 14): one export of BlackICE and the one before it, on the save of
1960 as the United States, **821 land units selected and ordered to Maine**, their arrows over the east coast, silent, `--perf`; the
frame's median, 95th hundredth and worst in ms:

| | before | after |
| --- | --- | --- |
| standing still, paused, the orders given | 1.29 / 1.63 / 5 | 1.30 / 1.51 / 4 |
| half a second an hour, 10 s | 1.37 / 1.94 / 111 | 1.40 / 1.83 / 111 |
| the top speed, 20 s, four days | 1.60 / 2.50 / 36 | 1.67 / 2.61 / 35 |
| of it the counters and arrows drawn, 99th hundredth and worst; memory a frame | 1.47 / 12; 10.8 KB | 0.93 / 1.8; 4.0 KB |
| standing still after it | 1.52 / 1.65 / 19 | 1.53 / 1.68 / 22 |

The filling itself (`ways filled`): 0.00 / 0.01 / 0.05 at half a second an hour and 0.01 / 0.01 / 0.04 at the top speed, no memory; a figure of each
arrow's material in view, and nothing at all once the game stands and the arrows show what they are to. **A way that is as it was is no longer laid
again each hour**, which the drawing of the counters gains.

## 53. The battles on the map (2026-12-25)

What the battles shown on the ground (`mechanics/mapbattles.md`) cost, one export of BlackICE with the player's box off and on, twice each
in turn, with eighteen fights in view at once put there by hand - land, sea, bombers, fighters, three quarters of the most
there can be - 1920 by 1080, silent, `--perf` with every other window kept out; medians in ms:

| | the frame, off | on | the processor's drawing, off | on | the graphics card, off | on | its own step, on |
| --- | --- | --- | --- | --- | --- | --- | --- |
| paused | 0.79 | 0.81 | 0.37 | 0.38 | 0.58 | 0.60 | 0.00 |
| running slowly | 0.81 | 0.82 | 0.38 | 0.38 | 0.58 | 0.60 | 0.00 |
| panned | 1.57 | 1.60 | 0.41 | 0.41 | 0.58 | 0.61 | 0.00 |
| the top speed | 1.42 and 1.54 | 2.11 and 1.42 | 0.51 | 0.53 | 0.68 | 0.70 | 0.00 (99th 0.02) |

So a fiftieth of a millisecond on either side; the top speed's frames differ from run to run by what happens in the game, on and off alike. The
memory a frame is the same, 8 KB. Every shot is worked out in the vertex shader from its number and the clock: a frame sets three
figures, and the fights' own vectors only as one of them changes or the camera moves. With no battle in view the layer is hidden.

Measured again the same day, with a battle made larger at the heights one plays at and a hundred and eighteen quads to a fight, at 2560 by 1080; medians in ms:

| | the frame, off | on | the graphics card, off | on |
| --- | --- | --- | --- | --- |
| the eighteen fights, all in view, paused | 0.90 | 0.92 | 0.70 | 0.74 |
| running slowly; panned | 0.91; 1.69 | 0.92; 1.69 | 0.70 | 0.75 |
| from close by, paused | 0.87 | 0.91 | 0.65 | 0.77 |
| running slowly; panned | 0.87; 2.11 | 0.91; 2.14 | 0.65 | 0.78; 0.76 |
| the save of 1960, none of the player's battles in view, paused | 1.20 | 1.20 | 0.56 | 0.56 |
| running slowly; panned; the top speed | 1.20; 2.81; 2.20 | 1.20; 2.83; 2.18 | 0.56; 0.55; 0.66 | the same |

**The first battle of a game** holds no frame: over twenty seconds in which the first one appears, a frame's worst was 86 and 89 ms with it
and 92 and 80 without - the hours' own - and its own step's worst 0.22.

**With the battles fixed on the ground and the allies' battles in** (2026-12-25, a fresh export, 2560 by 1080, both boxes off and both on, twice in
turn): eighteen fights put there by hand and up to twenty-four markers of allied battles in view (`combatview.md`, section 8), at war in 1942; and the save of 1960, at
peace, with none. Medians in ms, off and on:

| | the frame | the processor's drawing | the graphics card | memory a frame |
| --- | --- | --- | --- | --- |
| eighteen fights and the markers, paused | 1.11, 1.28 | 0.52, 0.61 | 0.71, 0.74 | 32 KB, the same |
| running slowly | 1.16, 1.28 | 0.55, 0.62 | 0.72, 0.75 | 40 KB, the same |
| panned | 1.75, 1.88 | 0.58, 0.63 | 0.72, 0.75 | 8 KB, the same |
| zoomed out and in | 1.77, 1.93 | 0.58, 0.64 | 0.72, 0.75 | 16 KB, the same |
| the top speed | 1.87, 2.03 | 0.63, 0.70 | 0.75, 0.78 | 16 KB, the same |
| 1960: paused | 1.37, 1.38 | 0.67, 0.67 | 0.73, 0.73 | 8 and 16 KB |
| panned; zoomed; the top speed | 3.05, 3.01; 2.96, 2.97; 2.18, 2.17 | 0.71; 0.98; 0.95 | 0.73; 0.77; 0.80 | the same |

So a sixth of a millisecond with a front full of them and nothing without. The fights' own step is under a hundredth; the rest is mostly the markers, some
160 drawing calls for the lot. The table's first five rows are the first of the two pairs: the second gave the same at rest (1.12, 1.28), and its other phases ran
beside other work on the machine and are left out. The rows of 1960 are the second pair; the first says the same but at rest (1.38, 1.46).

## 54. The counters in the order they stand (2026-12-25)

What drawing the nearer counter over the farther one costs (`mechanics/mapunits.md`, 15), an export of before and of after in turn, BlackICE's save of 1960
at 2560 by 1080 with every other window kept out, Europe whole with some hundreds of stacks in view and from close by; medians in ms:

| | the frame, before | after | the counters drawn, before | after | a frame of their motion, before | after |
| --- | --- | --- | --- | --- | --- | --- |
| Europe, paused | 2.37 and 2.36 | 2.39 | nothing | nothing | nothing | nothing |
| panned | 3.79 and 3.92 | 3.91 | 0.74 | 0.80 | - | - |
| the top speed | 2.38 and 2.38 | 2.44 | 1.46 (99th) | 1.71 (99th) | 0.01 | 0.04 |
| close by, paused; panned; the top speed | 1.42; 2.80; 1.25 | 1.32; 2.83; 1.25 | 0.61, panned | 0.61 | 0.00 | 0.01 |

At rest nothing is looked at. A frame in which a counter travels puts the stacks in order again, 0.1 ms with Europe in view. The memory a drawing takes is the same:
266 KB, 84 close by.

## 55. A battle's marker in two views (2026-12-25)

What the small view of the battles' markers and the way between the two cost (`mechanics/uilanguage.md`, 11.7, `views`): one export with BlackICE's markers as they
were, the plate at every height, and with two views, by turns, three runs of the one and one of the other as it ended up, twenty-four markers put there by hand beside the real ones, eight of them going badly and so swelling, the war of 1942 at 2560 by 1080 with every
other window kept out; medians in ms:

| | the frame, one view | two | the processor's drawing, one | two | the graphics card, one | two | memory a frame |
| --- | --- | --- | --- | --- | --- | --- | --- |
| from far off, paused | 1.25, 1.26, 1.26 | 1.23 | 0.57 to 0.59 | 0.58 | 0.73 | 0.71 | 16 KB, the same |
| running slowly | 1.29, 1.29, 1.28 | 1.25 | 0.59 | 0.59 | 0.73 | 0.71 | the same |
| moved | 2.03 | 2.08 | 0.52 | 0.52 | 0.68 | 0.68 | 88 KB, the same |
| zoomed to and fro through the height they open at, seven times | 2.03 (99th 3.03 to 3.20) | 2.04 (3.12) | 0.60 | 0.60 | 0.75 | 0.74 | 96 KB, the same |
| from close by, paused | 2.00 | 2.01 | 0.63 | 0.63 | 0.77 | 0.77 | the same |

**A ring was a hundred and ninety-four smoothed lines**: each edge of a polygon that is neither across nor down has a smoothed line of its own, three commands of the renderer's, and two dozen
badges cost the drawing 1.6 ms a frame, at rest, before their edges were smoothed in one piece (`CUiCanvasPainter.EdgesTogether`). That is done for the markers alone: a window has a ring or two, and its look stays to the pixel.

## 56. A panel made as large as the page (2026-12-30)

What `widens` (`mechanics/uilanguage.md`, 10.4) costs, on an export with BlackICE's save of January 1960, the longest lists there are (eighty nations, two hundred kinds of unit, a hundred trades), 1920 by 1080. The machine was not quiet: other work ran
beside it, so the figures are of the stretches in which the pages themselves opened as fast as in the run before.

| the frame of the press, in ms of work | as first built | as it is |
| --- | --- | --- |
| Diplomacy's nations made wide; put back | 52; 25 | 47; 18 |
| the same a second time | 48; 42 | 19; 25 |
| its decisions made wide | 44 | 23 |
| Production's trades made wide; put back | 52; 39 | 50; 17 |
| the theatre's forces made wide; put back | 82; 64 | 43; 46 |
| for comparison, Diplomacy opened; Production opened | 90; 70 | 86; 67 |

Ten to forty of these are the collector's pause, which that save's heap makes long. The way itself runs at the screen's own rate, its frames 2 to 5 ms of work; at rest a wide panel costs what a page does or less (the median 1.7 to 4 ms), the page under it nothing.

**What it was is the rows**: a list of `uneven` rows laid every one of them out in the frame it was given another width in, seen or not. Now those out of sight wait (`CGuiListBox.WidensLater`), each as high meanwhile as it last was in that width, and on the way out
those that show go by ten milliseconds a frame (`CUiAnimator.RowsEachFrame`).

## 57. What refineries' own capacity costs

`profile <install> 3 warm=1 hash` of a late-war BlackICE game (1 October 1942, nobody played), the build before the choice
`refinery_capacity` beside the build with it, in turn, one run at a time.

**Without the choice**, a game of the mod as it was before: the game's record and hash the same in every run. 5,094, 5,091 and 5,104 ms a
day before against 5,056, 5,261 and 5,410 with; the order turned round and the machine quieter, 3,173, 3,286 and 3,127 against 3,308,
3,298 and 3,165 - no slower beyond the spread of the runs. The garbage is 1,590 MB a day in both.

**With it**, a game begun under the choice: 3,866, 3,859 and 3,862 ms a day, and 4,023, 4,000 and 4,024 on the build before, which
does not know the choice and so plays another game from the first midnight. The step the refining is in, 203 to 227 ms at each midnight
against 218 to 235.

## 58. What the declared interface and the map look hold, and what they cost at the top speed

Measured 2026-12-30 and 31 on exports, BlackICE, Italy from 1 January 1936 paused on the map, and again after 50 seconds at the
top speed with no limit on the frames; a Ryzen 7 9800X3D. *Own* is the process's own memory (`RssAnon`). The runs were held to 5 GB,
which .NET reads as a computer of 3,840 MB, so its collector gives back sooner than it does for a player. Without the
declared interface and the map look, own was 1,683 MB on the map, 2,162 after the 50 seconds, and 44.7 hours went by a second; with them
2,916, 4,032 and 38.8. What each piece holds was found by marking the heaps, .NET's and the C library's, around the making of each
screen, with `dotnet-gcdump` for what .NET holds by type and `dotnet-trace` (the collector's events, verbose) for who allocates.

**The technology screen's trees.** Every folder's tree was made behind the loading screen and kept: 851 `tech_entry` windows, 1,631 small
ones in them, 23,570 nodes, 124 MB of .NET's and 238 of the engine's. A folder's tree is made as it is opened now and let go as another
is (`CTechnologyView.LetGo`), as the original makes it: ten to fifty milliseconds for the twelve to fifty-two entries of one.

**The map's distance fields and fronts** (`mechanics/mapdraw.md`, section 9). `OpenhoiBorderField` was held as four bytes a pixel of
the whole map, once by .NET and once by the engine's image, beside a figure of four bytes a pixel to work in, a copy of the raster and the
last three sets of colours at two bytes a pixel: 235 MB. And each time a province changed hands, some fifteen times a
minute at the top speed, it was all worked out again, with 60 MB of arrays let go after each and 24 more for the set kept; the fronts likewise,
18 MB, whether an effect read them or not. .NET frees arrays that large only in a full collection, so they stood by the hundred
megabytes: that was the growth at the top speed, 283 MB of large objects on the map and 714 after 50 seconds, where a game
without them has 113 and 124. Now each channel is held in squares of 64 pixels (`CMapTiles`), one the same all over as a byte, the alpha as
two classes a province; a change works out the squares within 50 pixels of it alone, in buffers under the large objects' size; a set
of colours kept shares every square that is the same; and the picture for the texture is written into memory of the system's that
is given back at once (`CMapImages`). **The bytes are the same**: old and new were set side by side on BlackICE's map - 14,201 provinces,
110 countries, twelve changes of one to thirty-four provinces, every province a colour of its own, one colour, none, a set put back - and the
fronts with no, few, many and all countries at war: none of the 48.5 million bytes of a field and none of a front's 3 million
differ. A change takes 4 to 7 ms where it took 60 to 150, over all the processor's cores.

**Typefaces measured at 200 pixels** (`mechanics/interface.md`, section 6). The size a font is drawn at is found by setting its letters
200 pixels high; the text server drew each letter for it, into pictures of some megabytes a typeface held beside the ones on the
card, and kept them for the run. A mod with a typeface beside each of its fonts - BlackICE's has 32 - held 148 MB so, the base game's stand-ins 37. The
size is let go of once the typeface is measured (`CGuiFonts.ForgetProbe`): 31 MB stays.

**The pictures of elements a declaration draws.** An element placed with `draw = face` kept what draws it in a faithful game - an icon's
and a button's `TextureRect`, a button's material and caption, a flag's shield, the control a text box is cut off on - bare and never seen. A
control is 3.7 KB of the engine's, a material 1.1 and a block of the card's. They are not made (`CGuiObject.Faced`), and are made
where another look, or a `when`, has the element drawn by its own picture (`MakePicture`).

**A fill as primitives.** The painter of a declared window filled each plate, rule and bar as a polygon and drew each outline as a polyline,
which the renderer gives a vertex and an index buffer of their own on the card: 5 KB of memory each, and a draw call. A convex outline of
up to twelve corners is primitives now, three or four corners each, some hundred bytes in the item's list and drawn together; an outline that
runs across and down likewise, mitred as the renderer mitres it (`CUiCanvasPainter.Fill`, `Straight`). Seen, a technology's card took 158 KB
of the engine's and takes 77, a line of the production queue 190 and 100, a building's 111 and 24.

**The declared windows drawn once behind the loading screen** (`CUiClient.ShowUnseen`) were all 336 made at once, 155 MB of the engine's, and let go
together; the C library keeps such room and little fits into its pieces. They go twenty-four at a time, and the front end's - the lobby alone kept 19 MB,
the end screen 37 - are declared `prepare = never` and left out.
Since 2027-01-01 most of it is done before the main menu (section 64).

**What the top bar did in every frame of a game at its top speed.** Of 11.8 GB allocated in 25 seconds there the interface made 2.0, and it had 11 of a minute's
seconds of the main thread, nearly all for one window: the stocks' figures roll over as they change, once a day, and at that speed some always are. Three things, each measured by window:

- A node painted again had the window's whole list cut into canvas items anew and compared with the last. The plan is **patched where the node's commands stand** now
  (`CUiCanvasPlan.Patch`), and what draws the same as before is not drawn again.
- The date, words of the mod's bound to an element, had the whole bar laid out each hour. Where an element is read for nothing but such words, and their box is as large whatever
  they say, **the words alone are written** (`CUiSurface.Say`): 2.7 ms and 0.5.
- What a token of the look comes to, how wide a letter is and how high a typeface's line were worked out for every letter in every frame. They are kept (`CUiLook.Colour`,
  `CUiGodotMeasure.Advance`).

A frame of the top bar with figures rolling: 0.26 ms and 92 KB before, 0.08 and 35 after. A material's layer is a rectangle of the renderer's and no polygon with buffers of its own.

**Views of the map that are never drawn.** The land has four ways of being drawn, two styles near and far, and the sea its own; the loading screen makes each, so that no
first choice of a map mode stops the map (`mechanics/loadingscreen.md`). A way is some 2,700 instances with materials of their own: 48 MB of the engine's and a quarter of a second. Under a map look with
`near_at_every_height` the far ones are never shown (`mechanics/mapdraw.md`, section 9), and are not made now; a look that has them, taken while a game runs, makes them as it comes.

**The letters' distance fields.** What a `view` enlarges is drawn from fields of every letter of the look's typefaces (`mechanics/uilanguage.md`, section 8.1), 0.6 of the 1.4 seconds the declared windows took
behind the loading screen. They are begun as the interface is read, on a thread beside the load, and only waited for there (`CUiTypefaces.BeginFields`).

**The holes a load leaves in the C library's heap**, where the engine's own objects are, are given back with the collector's (`CMemoryReturn`, section 12): some 100 MB that nothing used and
the library kept. It is what the load itself took and let go of; without the declared interface 10 MB stood so.

**The pages made as they are opened.** BlackICE had its nine pages made, filled and drawn behind the loading screen (`prepare = at_load`) and kept: 10,300 nodes, 60 MB of .NET's and some 120 of the
engine's, for whoever opens them or not. It does not any more; a page is made as it is first opened. What stood in the way of that was three things that held the frame, and none of them is the page:

- *What a page of the mod's Lua reads once and for all.* The one docked in the politics screen worked its tables out in the frame it was first asked in, 81 ms. The six docked pages are asked
  once behind the loading screen (`CNativePages.GatherDocked`), 0.15 s in all, their windows not made.
- *Rows nobody sees.* Diplomacy made a row for each of 135 countries, Production one for every trade, convoy and line: in the save of 1960 the first opening of Production held a frame 299 ms, and 238 without the
  declared interface. The rows are made as they come into view (`CGuiListBox.AddLater`, `Later`).
- *Collections*, 15 to 25 ms each, which come with a page or without one.

The slowest frame of each page's first opening, in ms, the clock paused, one run each:

| | Production | Diplomacy | Technology | Politics | Intelligence | Theatres |
| --- | --- | --- | --- | --- | --- | --- |
| 1936, made at the load | 53 | 35 | 14 | 63 | 64 | 36 |
| 1936, now (two runs) | 65, 90 | 61, 86 | 34, 33 | 64, 65 | 45, 46 | 44, 42 |
| 1960, without the declared interface | 238 | 77 | 136 | 67 | 30 | 74 |
| 1960, now | 63 | 99 | 56 | 57 | 45 | 84 |

**The interface's files read twice.** The loading screen reads them by themselves as the program starts, and the game's own interface read them all again: 0.22 s, and everything they declare, in all five
themes, held twice for the run, 31 MB. The one reading is taken over, checked then against the `.gui` declarations (`CUiEarly.Take`, `CUiLoader.Finish`).

**And the game was not the same.** The production screen made ready at the load held lend-lease to its limit as an open one does, and sent it: Italy's save of 1 January 1936 run thirty hours
with nothing pressed had 16,504 energy and 0.03 dissent, where without the declared interface it has 16,557 and 0.07. It has those now (`mechanics/sliders.md`, section 2).

**All of it together**, exports of 31 December, one game at a time; the middle of four runs without the declared interface and the map look, of two as it was, of three now; 1960 one run each:

| | without | as it was | now |
| --- | --- | --- | --- |
| own memory on the map, 1936 | 1,689 MB | 2,977 | 1,924 |
| after 50 seconds at the top speed | 2,129 | 4,111 | 2,484 |
| after ten minutes there, watched | 2,621 | 3,829 | 2,990 |
| hours a second | 44.7 | 39.2 | 43.7 |
| from the start of the program to the map | 12.5 s | 20.0 | 16.6 |
| own memory in the main menu | 1,854 MB | 1,931 | 1,573 |
| nodes on the map | 22,458 | 58,836 | 17,563 |
| the save of 1960: own memory on the map; after 25 seconds at the top speed | 2,547; 2,771 MB | 4,054; 4,629 | 2,771; 3,008 |

**Left**: 235 MB on the map, 70 of them .NET's; some 120 more than without after a while at the top speed, not told apart; and four seconds of loading - 0.6 the world itself being read more slowly, about half of it for
the loading screen's window beside it, 0.2 the mod's own typefaces, 0.8 each declared window drawn once, 0.3 the mod's Lua pages, and two seconds in making the map and the screens and in the map's first frames under its look, not told apart.

**The look is the same**: ten groups of windows in each of the five themes, default and compact, and eighteen more in the first one at its default size, photographed on the engine before and after and set side by side, 977 pictures. Not photographed: the windows of a late war,
the replay's, the chat and the map modes. What differs is
what differs between two runs of one engine - a flag waving, words in a box one types in standing a pixel higher or lower - and the thumb of a list whose rows are not all made yet, up to seven pixels longer or shorter.

## 59. What keeping cut-off land from the rebels costs

`profile <install> 3 warm=1 hash` of a late-war BlackICE game (1 October 1942, nobody played), the build before the fix
`rebels_leave_stranded_land` beside the build with it, in turn, one run at a time: 3,712, 3,807 and 3,645 ms a day before,
3,660, 3,697 and 3,782 with - no slower beyond the spread of the runs. The step it is in, 0.90 to 0.92 ms an hour before
and 0.91 to 0.95 with; the garbage is 1,140 MB a day in both, and no such land changed hands, so the hash is the same.

## 60. What keeping the front sectors in a recording costs

`headless <install> 1939.12.6 load=<a BlackICE game of 1 December 1939, nobody played, front_sectors on> record=FILE hash`, five days,
the build before beside the build with it, in turn, one run at a time: 14.0, 10.8 and 10.8 s before, 16.2, 11.4 and 10.4 with, the first
of each on a cold disk - no slower beyond the spread of the runs. The recording is 275 KB where it was 267, and the hash is the same at 5 of 5
midnights. A game that is not recorded does none of it.

## 61. What stands in memory unused

Exports of 1 January 2027, BlackICE with its map look, a Ryzen 7 9800X3D and an NVIDIA card, other programs running beside them, so that the times are rough; what is
counted is not.

### 61.1 The loading screen's pictures

A mod's slideshow shows some five or six pictures of 1920 by 1080 while a game loads. The screen's node went with the load, and the textures its code held
stood until the collector's next full collection, which may be minutes away. They are let go of as the screen is taken away
(`CLoadingPicture._ExitTree`), and each decoded picture as soon as its texture is made. As the game comes up, by the engine's own count, two runs each: textures 435 and 444 MB
before, 393 and 393 after. Nothing else of the count differs. The driver counts the card's memory by the blocks the engine has from it, 908 MB in all four: what is let go
of is room for the next textures, not a smaller figure in a system monitor.

### 61.2 The collector's spare room, while nobody plays

A game at the top speed grows by some 700 MB in its first two minutes and by little after. Most of that is room: what the collector freed and holds for what comes next. One
giving back (section 12) returns it and stops the frames for as long as it takes, 0.37 to 0.48 s here and 0.68 s with two other games running beside it. Behind the loading screen of every game, and of
the way back to the menu, it is done already. **In play it is done only while nobody plays** (`CSpareRoom`, `CSpareRoomWatch`), all of it at once:

- the system has said that the window lost the focus, and the clock is stopped, with no hour under way and no playback on its way to a place;
- nothing has been touched for **60 seconds**, the pointer moved over the window counted as a touch;
- the collector holds at least **256 MB more** than the last giving back left it, asked once for each time away;
- **five minutes** have gone by since the last;
- never in a game between machines, where one that stands holds up the others.

A clock running under another window is no such moment: the player may be watching it on a second screen. Nor is the game menu, which moves. **What can be seen of it**: the map's water stands still for
that half second, on a window nobody has touched for a minute. And a player who comes back in that very half second finds the game answering at its end; that is why the wait is a minute and not ten seconds.
It is not impossible, only rare.

| one run, Italy 1936, the finished thing with its own times | |
| --- | --- |
| another window in front for 70 s, the clock running at the top speed | nothing done |
| the clock stopped for 70 s, the game's window in front | nothing done |
| both, after 5 minutes at the top speed | once, after 60 s: own memory 3,105 MB to 2,215, fair share 3,631 to 2,730, 479 ms |
| 25 s played on at the top speed after it; the 240 s before it | 99 of 100 pictures under 11.4 ms, the longest 35; 12.1 and 79 |

**The music plays through it.** The engine mixes sound on a thread of its own, which the collector does not stop. Recorded from a sound system of the test's own: in a minute with twelve givings back, one
every five seconds, no gap of 3 ms or more. Two more runs with other games beside them had four gaps of 11 ms, one buffer: three where nothing was given back, one within some tenths of a second of a giving back's beginning.

Nothing of the game is read but whether it stands, and nothing changed. `SpareRoomWatchTests` has when it is due.

### 61.3 Tried and not taken: a smaller buffer for what goes to the card

What goes to the card passes through a buffer of the engine's that grows to 128 MB at most and is never given back (`rendering_device/staging_buffer/max_size_mb`). Held to
32 MB the game holds 110 to 130 MB less. But whenever the political map's borders are made again - a province changing hands, a change of the map mode - 46 MB go through it at once, and what
does not fit waits for the card. BlackICE's war of 1942: 32 changes of the map mode, the map zoomed out and in ten times, six great countries annexed by the console (9,911 provinces changed hands, 3,060 at most in one
frame); three runs of each size in turn, two of 64, other games beside them.

| | 128 MB | 64 MB | 32 MB |
| --- | --- | --- | --- |
| the borders' 46 MB handed over, the middle of 27 in each run | 3.4, 3.8 ms | 3.7, 3.7 | 8.7, 9.3, 14.5 |
| the longest of them | 5.9 | 6.3 | 35.6 |
| zooming: pictures over 16.7 ms | 1, 1, 2 | 1, 3 | 10, 19, 22 |
| memory the driver holds in common with the program | 340 to 354 MB | 340 to 354 | 203 to 226 |

So 32 MB makes pictures longer each time the borders change, and 64 gives nothing back. It may be asked again if what goes to the card for the borders becomes less. In the first run at 128 MB the map modes were not pressed,
so its borders are not in the table. Not tried: a size between, and a second game loaded.

## 62. The first zoom far out (2027-01-01)

The first time the countries' names came into view the game stood still for a third of a second: their four large fonts were
made in that frame, about 275 ms with every core at work (`mechanics/interface.md`, section 6), and some eighty names laid
over their countries, about 35 (`mechanics/mapnames.md`).

**Both are done beforehand, beside the frames.** As a map view is made one thread begins the fields of the four fonts' glyphs
(`CGuiFonts.BeginAhead`), one after another, while the rest is loaded; as each font's are done the font is made, one a frame,
and then the names are laid out on a thread (`CCountryMapNames.Step`). Nothing of the game that changes is read there: a name
rests on the raster, the provinces' boxes, which provinces are sea, and its piece of land, a set made on the main thread and never
written to after. A name is taken over only where it is still wanted with the signature it was laid for.

**Nothing waits for it, and nothing is missing without it.** A font asked for early has what is left of its fields made at once on every core
(`CDistanceFieldWork`), and a name not laid out when it is drawn is laid out there: at worst the frame is what it was. The fonts are the
interface's and so made once for as long as the program keeps it - the main menu's map begins them, and a second game or a loaded
save finds them made; interface files read again begin them again. A font of a mod's that is not drawn from its own glyphs, a Chinese
translation's among them, has nothing to begin, and its names are laid out ahead all the same.

The longest frame of the way out from the height a game opens at, BlackICE, 1936, exports, 1920 x 1080, other programs beside:

| | before | now |
| --- | --- | --- |
| the first way out, some ten seconds into the game | 361, 531 ms | 11.5, 20.7 |
| at once, in the game's first frames | 398, 335 | 12.8, 18.8 |
| from the start of the program to the game's first frame | 18.5, 16.6, 16.0, 16.4 s | 16.1, 21.4, 16.5, 18.2 |

The loading is no longer beyond the spread of the runs; the second run of each pair now had other games running beside it.

## 63. What the map drew that nobody sees (2027-01-01)

Three things, found by taking one part of the map after another out of the picture:

- **The original's border lines on a political map that has none of them.** BlackICE's effect files draw the borders there
  from the distance fields and give the original's lines an alpha of nought, and they were drawn all the same: about half of all
  the map's draw calls. A map look says so now (`political_borders = no`; `mechanics/mapdraw.md`, section 9), and the
  camera's mask leaves their layer out (`CMapSurface.BordersDrawn`). Their meshes, materials and lookup stay as they are and follow the
  game, so another map mode has them by one change of the mask: nothing is made, and nothing put into or taken out of the
  engine's tree, which is what made showing thousands of nodes slow (section 2).
- **The sea zones' borders, a mesh a tile**, over 900 drawn one after another with the map far out. Four by four tiles are a
  mesh now (`CWaterBorderGroups`). They are made once, with the surface; no change of hands touches them. A mesh is drawn in
  one copy of the map as a whole, so they are no larger: on a screen wider than some 2.5 to 1 with the whole map's height in view
  a piece at the far edge may stand in the other copy up to 100 map pixels sooner than a tile did.
- **The screen's halvings, made for every frame** because the screen pass's shader names them for its blur, though nothing is
  blurred but by a leaning camera and the game's opening. The pass is two shaders, one without
  (`MapScreenFlat.gdshader`), and the one that is needed is shown. Both are drawn in the pass's first three frames, the one not
  needed under the other with nought for every strength, so that neither is first compiled as the camera comes down.

BlackICE, 1936, the clock stopped, exports, 1920 x 1080, one run each beside other programs; the median frame, the draw calls, the card's and
the drawing processor's time, ms:

| | before | now |
| --- | --- | --- |
| political, the height a game opens at | 1.31; 1,859; 0.58; 0.57 | 1.00; 915; 0.37; 0.37 |
| political, near, the camera leaning | 1.52; 1,381; 0.51; 0.47 | 1.03; 554; 0.37; 0.29 |
| political, far out | 3.33; 7,307; 0.97; 1.92 | 2.03; 3,387; 0.68; 0.95 |
| terrain, the height a game opens at | 1.38; 1,859; 0.51; 0.58 | 1.24; 1,821; 0.45; 0.55 |
| terrain, far out | 3.39; 7,295; 0.85; 1.93 | 2.68; 5,049; 0.78; 1.38 |

A change of map mode has a frame or two of 15 to 60 ms in both, the colours and the borders' lookup made again and a collection where one falls in;
coming near, where the other pass takes over, the longest was 66 before and 26 now.

**The pictures are the same.** A hundred and eleven set beside each other, the water held and the camera not moved: at four heights every map mode, a unit
chosen, a page and the menu open in Black ICE, and map modes in Classic and Cold War; and seven under the Legacy map. 107 have no pixel
that differs. Two, of a unit chosen nearer the ground, differ in the running dashes of the lines to its headquarters, and two in Classic by one step of colour in
two and three pixels of the interface. Two runs of the build before, set beside each other at one of these heights, differ in the same ways.

## 64. The declared windows drawn once before the main menu, and the builders as they are opened (2027-01-01)

Exports of BlackICE in its first theme, 1920 x 1080, hidden, no limit on the frames; the build before beside the build with them.

**The declared windows drawn once** (`mechanics/loadingscreen.md`, section 4) took 0.68 s of each entry into a game with the computer quiet and 0.85 to 1.03
beside other work. Two thirds of that is what each window first needs - 549 pictures, five shaders, its tree, its letters - and the rest the making of 319
windows nobody sees, which a second game of a run paid again for nothing. They are drawn while the front end's files are read on their own threads, 0.9 s to
6 s from the program's start, and the client keeps what was drawn. From Play to the map ready, one quiet run each: **7.5 s before, 6.8 after**; in a second and a
third game of the run likewise nothing is drawn. From the start to the loading's end, three runs each in turn: 11.3 to 11.8 s before, 11.0 to 12.3 after, the last beside other work: no
longer beyond the spread. The main menu is not touched: twenty seconds of it had a middle frame of 2.7 ms and a longest of 7.7 before, 2.7 and 10.3 after.

*Behind the main menu itself* it was tried first, one or two windows a frame, and not kept: the technology screen's home takes some 45 ms to make and nine others over 7,
none of which can be cut, and the garbage of all brought four to seven collections of 10 to 20 ms into a picture that moves all the time.

**The builders made as they are opened.** The production screen made the division designer, the ship, air and brigade builders with itself, 11 ms of its first
opening with their pictures and letters at hand and some 23 without; each is made as it is first opened now (`CBuilderWindow.Make`). The longest frame of a first
opening in ms, Italy on 1 January 1936, the clock paused, three runs each, other work beside most of them, .NET's collections in them:

| | Production | division | ship | air | brigade |
| --- | --- | --- | --- | --- | --- |
| before | 55, 64, 74 | 77, 91, 96 | 15, 17, 17 | 34, 10, 9 | 82, 53, 38 |
| after | 77, 43, 41 | 65, 54, 98 | 41, 19, 34 | 67, 10, 47 | 50, 42, 159 |

The first and the last of *after* had the most beside them (7.2 and 5.5 processors' worth; 2.2 in the middle one): what a builder's own making adds to its opening, 2 to 5 ms, is under that spread.
The listing of the 23,000 portraits, which the first look for a picture that is not there makes off Windows, takes 9 to 17 ms and 6 more for the install's; for a game begun from the
menu it was made before the game was, so it is not read ahead.

## 65. What the leader window left behind each time it was opened

A player of BlackICE reported that changing the leaders of a large stack made the leader window open slower and slower, and that the
game closed itself after about fifteen. Exports, Direct3D 12, a new BlackICE game as Germany, paused, three divisions selected: the
window opened and a leader's row clicked 20 times over, a little more than half a second apart, the video memory and the process's own
read from outside. One run of each, *after* being the shared materials alone.

| | before | after |
| --- | --- | --- |
| video memory, before the first and after the last | 3,106 and 5,346 MB | 3,042 and 3,042 MB |
| the process's own memory | 5,169 and 7,947 MB | 5,173 and 5,216 MB |
| the frame a window is made in | 286 to 378 ms | 272 to 353 ms |

The cause is that of section 48: every button had a material of its own, with a row for every leader of the kind and three buttons
to a row, and a closed window's were held by their .NET wrappers until a full collection. **A button's material is now everybody's**:
it differs by nothing but the effect and the look, so there is one for each of those, and a button that changes its look takes another
(`CButtonShader`). That holds for every window, list and scrollbar. A bar's and a shield's are still each their own.

*Not seen here*: the crash, and the growing slowness. The card here has 16 GB, which 20 windows do not fill. That a smaller card's
memory running out is what the player met is inferred from the growth.

**And the window's rows are made as they come into view.** It made one for every leader listed, of which eight are seen, and the trait
filter's with them, whose window is most times never opened. Now the list holds an empty place the size of a row for each leader, filled
as the list first shows it (`CGuiLateRow`), and the filter's rows are made as it is first opened. The same script, one run of each, the
worst frame of each of the 20 openings:

| | the frame a window is made in |
| --- | --- |
| every row made | 272 to 353 ms |
| the leaders' rows as they come into view | 53 to 75 ms |
| the filter's rows too | 12 to 26 ms |

The first opening of the filter has its rows to make, some 40 ms by the difference. Nothing on screen changed: the window sorted, a
trait taken out of the filter, the list dragged to its middle and the mouse over a row, and a leader picked there and the window opened
again, are the same pixel for pixel as the build before.

With the interface language joined in, the rows are the list's own late ones instead (`CGuiListBox.AddLater`), which a declared window lays
out as it lays out any other; `CGuiLateRow` is kept and unused. The times above are upstream's and were not taken again.

## 66. An enhanced game's climates worked out once a day

A mod's climates and weather regions (`mechanics/weather.md`, section 1a) made the weather's hour three to four times
as long. Every figure of a climate - its humidity, cloud, wind and rain bar, its temperature by day and by night, the
year's and the spell's warmth and wetness - was worked out again for every province every hour: up to 48 draws of the
anomalies' lattice, the months' figures searched, and the defines looked up by name. None of them changes within a day.

- **They are kept for the day** (`CClimateDay`, `CClimateDays`), worked out in the first hour that asks and let go of
  when the day, a define, a rule or the seed changes. They are made from the map, the files and the date alone, so
  nothing is saved or hashed. The front's shares of moisture and wind are kept with them. `checkkept` works each out
  again at every asking.
- **The weather's defines are read when one is set**, not for every front that moves; and `OPENHOI_FROZEN_GROUND_AT`,
  which supply asks for every province, likewise.
- **The blend at load** works out each climate's twelve months once, not once for every neighbour of every province.

Measured with BlackICE's climates, before and after. The weather alone, over BlackICE's map with nothing else run:

| | before | after |
| --- | --- | --- |
| an hour of fronts and provinces, 4 threads | 3.13 ms | 0.65 ms |
| the same, 32 threads | 2.21 ms | 0.94 ms |
| the blend at load, 4 threads | 2.3 s | 0.14 s |
| a new game's 96 hours, 4 threads | 1.13 s | 0.24 s |

In the whole game (`profile <install> 5 GER warm=5 hash`, 32 threads, three runs of each in turn): the provinces' hour
1.84 to 1.97 ms before and 0.48 to 0.50 after, the fronts' 0.58 to 0.65 and 0.41 to 0.48, the day 708, 710 and 810 ms and
664, 654 and 724. Without the climates the two were 0.45 to 0.57 and 0.45 to 0.49.

**The weather is the same**: every province's eight figures, its picture, its night and its front, every day of 370 with
the climates, 200 of BlackICE without them and 60 of the base game. The state's hash is the same after a new game's ten
days and after three from a save of July 1944, its record too.

**Left**: the day's first hour works every province out, about 2 ms on 32 threads. In the first days after the engine
starts it can take 15 to 20 ms, until the runtime has compiled it in full; with tiered compilation off it never did.

## 67. What the climates cost in a whole game

`profile <install> 3 warm=1 hash` of a BlackICE game nobody played, saved on 1 July 1944, three set-ups in turn, three runs of each:

| | a day | an ordinary hour | the provinces' weather an hour | the fronts' |
| --- | --- | --- | --- | --- |
| before, without the climates | 2,847, 2,832, 2,759 ms | 94 to 97 ms | 0.68 to 0.96 ms | 0.38 to 0.40 ms |
| with the engine's changes alone | 2,789, 2,737, 2,753 ms | 98 to 99 ms | 0.76 to 0.99 ms | 0.54 to 0.58 ms |
| with BlackICE's climates too | 2,958, 2,936, 2,850 ms | 98 to 103 ms | 1.32 to 1.71 ms | 0.58 to 0.59 ms |

About 4 in a hundred over the day, of which the weather is some 20 ms; the three play out differently, and that is in the rest.
Files were being searched on the machine during part of the runs.

The fix `date_line_fronts`, the weather of BlackICE's first sixty days alone, in turn: 17.8, 21.3 and 19.3 ms a day without it and
19.2, 25.0 and 19.0 with it, more fronts being alive over the Pacific - a millisecond or two of the day above. A border's
record is the 32 bytes it was.

## 55. What the convoy tool's harbours and signs cost a zoom

The harbours lit while a convoy is drawn were two smoothed circles each, three times over for the map's copies beside it, and
all of them were drawn anew at every step of a zoom, as were the signs on marked seas. Both are one multimesh now, whose
shader keeps their size on the screen. `--perf=` on optimised code from the editor's build, a new BlackICE game as Britain from the bookmark of 1 September 1939, its clock not started, on the supply map,
the zoom swung by 0.3 of itself without a stop, a run of each:

| a frame, median and 95th hundredth | before | after |
| --- | --- | --- |
| the supply map, no tool | 9.2 and 11.1 ms | 8.1 and 10.4 ms |
| a convoy drawn, its harbours lit | 23.7 and 26.8 ms | 9.5 and 11.1 ms |

With the seas of a box over most of the North Atlantic marked and the brushes out, the 95th hundredth was 20.5 ms before and 11.9 after;
with the brushes away, which shows no signs, 12.1 and 12.2. The view stood still for a part of those runs, so their medians say nothing.

## 56. What own convoys and marked seas cost

**The game's day** (`mechanics/ownconvoys.md`). `profile <install> 7 warm=1 hash`, Release builds, one run at a time and the three
set-ups in turn, three runs of each, from a BlackICE game with Ireland played, saved on 28 April 1942 (how it was played to that
day was not noted): 13 wars, 47 countries at war, 807 convoys.

| | a day | an ordinary hour | an hour that turns a day | allocated a day |
| --- | --- | --- | --- | --- |
| before | 2,205, 2,234, 2,187 ms | 74 to 75 ms | 486 to 497 ms | 929 MB |
| after, the three choices off | 2,218, 2,212, 2,207 ms | 75 ms | 492 ms | 928 MB |
| after, `own_convoys`, `convoy_sea_marks` and `convoy_ai` on | 2,272, 2,213, 2,319 ms | 75 to 79 ms | 491 to 508 ms | 946 MB |

With the choices off the hash is the same as before, and the cost within the runs' spread. With them on it is some 3 in a hundred,
the spreads touching: the AI's looks take 13 to 17 ms a day and the danger's day 0.8 ms; the rest is another game being played.

**The convoy map mode.** Britain on 1 September 1939 in BlackICE, a build with the debugger, `--perf=`, the map still: 2.90 ms the
middle frame in the naval mode, 3.04 in the convoy mode and 2.97 with convoys pointed at. With the clock at top speed the tool takes
about 1 ms in the frame after an hour and nothing in the others (`convoy tool` among the parts timed), 17 at the worst, as the mode is entered.

**The searches by themselves.** `SaveCheck convoyways`, from the saves of 1 January 1940 and 1944 of a BlackICE game
nobody played (how it was made was not noted), on a machine in use, so rather too long than too short:

| | 1940, 982 convoys of 50 countries | 1944, 773 of 41 |
| --- | --- | --- |
| every way of every country, no marks | 29 ms; 113 as the first thing a process does | 36 ms; 107 |
| of the worst country | Japan, 83 convoys: 4 ms, at the slowest 13 | Britain, 102 convoys: 13 ms, at the slowest 35 |
| each country avoiding the 40 seas it uses most | 462 ms; the worst Britain, 39 | 357 ms; the worst Liberia, 27 |
| the home harbour of every supply and resource convoy, with those marks | 98 ms; the worst Britain, 35 | 124 ms; the worst Britain, 72 |

So a convoy's way is 0.02 to 0.2 ms, one through water it avoids 0.3 to 1 ms, and a home harbour up to 1 ms. A country's own marks
changed are 0.1 s at the worst, and less since a mark turns only the convoys it concerns.

**The AI's looks by themselves.** `SaveCheck convoylook`, from such saves of 1940, 1941 and 1942: 34 to 107 ms for every country
together, which a day of war beginning for all would cost; a country looks on one day in seven. The dearest was Britain's in
January 1941, 50 to 90 ms at 111 convoys, and its marks as they change another 20 to 40: at full speed that day is about twice as
long as its neighbours. Several great powers with many convoys going to war on one day were not measured.

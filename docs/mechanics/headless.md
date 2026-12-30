# The headless run: 1936 to 1948, nobody playing

Stage 2 of the plan is done when "a 1936-1948 run completes headless with totals that are plausible against a real
savegame" (`docs/worklist.md`, *The plan*). This is that run, taken up as item (5) of the order set
for the work. It is a tool and not a mechanic: nothing here is read out of the original, and no rule of the simulation
is changed by it.

## 1. What runs

`OpenHOI3.SaveCheck headless <install> [until year] [savegame ...]` makes a new game as the client makes it - the
history read, the install's Lua loaded, the two days a new game runs first - with **nobody playing**, and runs the
tick hour by hour to the first day of the year given, 1948 by default. Nothing is given to it by hand: no war, no
order, no mission.

**`from=1941.6.22` begins it at a later bookmark**: the new game is made at that date as the lobby's
bookmark of it makes it (`bookmarks.md`, section 3), and the end - a year or a date, `1941.10.22` - must lie after it.
**Run it a few months at a time** (the decision on headless runs). `monthly` writes the great powers'
figures on every month's first day instead of twice a year, which a run of a few months wants; `watch=TAG,TAG` writes
those countries' hold on their land each midnight, with their supplies, fuel, IC and shares of IC; and `tell=TAG,TAG`
prints every message whose actor or recipient is one of them and every event fired for one of them as it happens, and
each hour that one's national unity, capital, exile, faction or enemies change, what they now are. The same `from=`
is taken by `OpenHOI3.SaveCheck profile`.

**`enhanced` and `without=FIX` play it by other rules than its folders'** (`CToolRules`; both are
`profile`'s too): `enhanced` plays a game of folders with no rules file - Their Finest Hour's own - as an enhanced
one from its first hour on, every fix a game asks of its rules on, so that a fix can be tried at the base game's
later starts; `without=NAME`, as often as wanted, plays an enhanced game without that fix, and `with=NAME`
with that choice of a mod's, which is off unless named. The new game itself is
made by the folders' rules either way, so two such runs begin from one start. **A fix of the AI's is set beside
the game without it this way, and beside a run of another `seed=`**: one run each way says nothing by itself.

*The six AI fixes* (`docs/enhanced.md`, the worklist's fixes: `garrison_rating`,
`ai_odds_fresh_defence`, `ai_terrain_neighbour`, `ai_air_local_sunset`, `plane_passenger_march`,
`theatre_alignment_distance`), all on against all six off, nobody playing:

| run | with the six | without | with, `seed=7` |
| --- | --- | --- | --- |
| `from=1939.9.1` to 1 December: Poland surrenders | 28 September | 26 September | |
| the same: Germany declares on Denmark, Denmark surrenders | 4 and 17 October | 6 and 18 October | |
| `from=1941.6.22`, 14 September: provinces Germany holds | 1283 | 1279 | 1333 |
| the same: provinces the Soviet Union holds | 2646 | 2629 | 2581 |
| the same: the Soviet Union's surrender progress, in thousandths | 120 | 177 | 334 |

No Lua error, nothing below nought and no run stopped in any of the five. **The six move a campaign less than
another seed does**: the two 1941 runs end 17 Soviet provinces apart, the same rules on another seed 65 from the
first. So these runs show that nothing breaks and no front changes its course; they do not measure what each fix is
worth, which would want many seeds. On BlackICE itself the fixes were not played at war - it has only its 1936
start; six days of it with `without=ai_odds_fresh_defence` are the game before the fix, hash for hash.

What acts on its own is what is built: the tick's hourly, daily, monthly and yearly passes; the events and decisions
of the base game, the AI's choice of an option on the game's generator; the AI's answers to offers and the install's
Lua for every country nobody plays - trading, its politics minister and its intelligence minister, and
its tech and production ministers, which research, set the sliders and order units, buildings and convoys, and the
engine's placing of what they build (`ministers.md`). **There is no AI for anything else**: no country moves a unit
or declares a war but by script. So the run tests the economy, politics, diplomacy and script running unattended, and
**not** war. (Sections 3 and 4 are the run before the ministers.)

## 2. What it tells

- As it starts, the warnings of the loading, the wars standing and the countries in exile - which a later start has.
- Twice a year, on 1 January and 1 July, the eight great powers' figures - IC, manpower, leadership, officers, the
  seven goods, units, brigades, the build queue, the technology levels summed, national unity, dissent, neutrality,
  the ruling ideology and the faction - and the world's: countries holding their capital, IC, units, wars, trade
  routes, how many countries research and build.
- Every day, any country's goods or manpower below nought, with the first day and how many days.
- As they happen, wars begun and over and countries changing faction.
- At the end: how long each year took; events fired by year and the most fired; decisions taken; the pacts' messages;
  the Lua's errors; and every key of script the events met that is not built, with how often.
- Given savegames of the same game, at each one's hour every country's stockpile, manpower, officers, influence and
  technology levels set beside the save's, as ratios.
- A run that throws stops there and says on which hour.

## 3. The run of 2026-10-16

`headless <install> 1948 <savegame>`, the save one of a German game of the original's at 20 April 1936, set beside the
run as it passes that hour; Their Finest Hour unmodded, a Release build: **1 January 1936
to 1 January 1948 in 2,614 seconds** - about 192 a year, 0.53 a day; 1937 and 1938 ran slower while the test suite
shared the machine. **It completes.** Its first attempt threw on 29 April 1938 (section 4, the first item); with that
mended nothing threw, and no country's goods or manpower was below nought at any day's end.

### What moves

- **Events: 1,107 fired**, 167 in 1936 falling to 55 in 1947 - the politics events (`5040`, `5041`, `5005` the most,
  over 170 times each), the Spanish Civil War on 4 May 1936, Italy's war with Ethiopia carried on from the history,
  France's government changing at an election. Fewer each year: what fires once has fired, and a world that does not
  move gives the rest less to answer.
- **Trade: 994 routes** standing at the end, 33,260 offers accepted and 32,259 routes broken over the twelve years - the
  install's Lua trading for every country, no error from it.
- **Politics and spying**: the ministers act; laws and posts change; national unity drifts (France from 35 to 71).
- **IC** rises a little where events and technology give it: Britain 92 to 108, the United States 153 to 179, China 30
  to 36; the world's from 1,540 to 1,692.

### What does not, because there is no AI

- **No research**: no country queues any; the technology levels summed move only by events (Germany 197 to 202).
- **No production**: the 1936 build queues finish by 1938 and nothing is ordered after; **the world has 1,579 units in
  1948 as in 1936**.
- **The goods pile up to the ceiling of 99,999** - metal, energy, rare materials, crude oil and fuel for every great
  power by 1940 - and manpower and officers grow without end (the Soviet Union 1,173 to 3,186 manpower; Germany 21,779
  to 156,868 officers).
- **The production sliders stay where a new game set them**: France, Italy, Japan and China live on nought supplies and
  nought money for twelve years, and diplomatic influence piles up unspent (fifteen times the April save's by April).
- **No decision is ever taken**: the original's AI takes decisions in its Lua (`events.md`, section 9).
- **No war but by script**, and none goes anywhere: units do not move.

### Beside the save of 20 April 1936

Over 78 countries, ours over the save's, the median: fuel 1.000, crude oil 1.08, manpower 1.08, metal 1.29, supplies
1.31, energy 1.35, rare materials 1.37, money 0.87, officers 0.86, technology levels 0.80, diplomatic influence 14.9. So
in four months fuel, oil and manpower are the save's; the resources run a third high, money and officers low, and
research a fifth behind - each what an AI's spending, building and research would move. The save's own player,
Germany, is the farthest in manpower (908 there, 405 here) and technology (227, 197): a person was playing it.

## 4. What it found

In order of what they cost the run:

1. **A unit's draw divided by nought** where its province's need was nought and its pool below nought - a capital,
   whose pool is its country's stockpile and is charged whatever it holds during the day. The original's division
   answers -1 there; ours threw. **Mended** to the original's rule (`supply.md`, section 13; `FINDINGS-supplypass.md`,
   section 4).
2. **`country_event` is not built**, and it is what event chains hang on. **The Spanish Civil War** breaks first: the
   Republic's event secedes the Nationalists' provinces and declares war, but `split_troops` (not built either) gives
   them no army, the Republic's own troops stand on their land and hold it, and Nationalist Spain capitulates the next
   midnight and is annexed - the war ends on its first day, and event 2002, the Nationalists' own, never fires. **Tannu
   Tuva** leaves the Comintern in January 1944 by event 2101 and the Soviet event 2102 that annexes it never fires, so
   it stays alone. `infantry_brigade`, an effect giving a unit, is met there too.
3. **The Lua: 448 errors, all one line** - `script/country/FIN.lua`, line 38, calling a province's
   `GetNumberOfUnits`, which the classes handed to the scripts lack; Finland's politics minister fails each day from
   June 1939. `JAP.lua` calls it too, so far in no arm the run reached.
4. **`lost_national`**, a condition of a triggered modifier in `common/triggered_modifiers.txt`, met 4,381 times and
   answered false each time: that modifier never comes on.
5. The Lua's unbuilt calls reported once each: tribute, the AI's strategy, releasing a puppet, liberating a country
   and the AI's war plans - all the AI's.

### After the four were mended (2026-10-16)

A shorter run, `headless <install> 1940`, as decided ("you can do shorter runs for now"): 1936 to 1940 in
770 seconds, nothing thrown, nothing below nought. **The Lua: no error** (28 by the end of 1939 before). **The script's
gaps met: none** - every key the twelve years had met is answered or done. Events: 546 in four years, more than before
in each year but 1938, the follow-ups `country_event` fires counted among them.

**The Spanish Civil War still ends on its first day**: on 19 October 1936 the Nationalists get 113 provinces and 34
units by `split_troops`, the Republic's divisions standing in six of those provinces - Burgos, the new capital, and
Valladolid and La Coruña among them, all their victory points - take them at the declaration that comes first in the
event, and the next midnight the Nationalists capitulate and are annexed. **It waits for the AI**: in the original,
by an account of it from play, the AI has moved the Republic's units to the Portuguese border by then and the Nationalists
get units in their capital (`effects.md`, section 9).

### With the tech and production ministers (2026-10-16)

Stage 5's first piece (`ministers.md`). Each snapshot now also writes every great power's research queue, its four
leadership and six IC shares, its units waiting to be placed and its summed research progress. `headless <install>
1937`: 1936 in 189 seconds, nothing thrown, nothing below nought, **no Lua error**; every country holding its capital
researching and building - Germany's technology levels 197 to 243, the world's units 1,579 to 1,686, 21 buildings
finished, none left waiting to be placed. **Set beside the Ireland game's save of 11 March 1936**, where every major
is the original's AI, the summed research progress of the eight majors on that day:

| | GER | ENG | FRA | ITA | SOV | USA | JAP | CHI |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ours | 12.10 | 8.51 | 5.71 | 4.73 | 6.10 | 9.20 | 7.90 | 2.01 |
| the original's | 12.20 | 6.62 | 3.26 | 4.46 | 4.40 | 9.02 | 6.66 | 2.10 |

The levels themselves are still the gap a new game has against the start save (`resources.md`, section 5) - the
original's start gives technology this one does not - so the progress is the measure, and those ahead are countries the
original starts further on. The Soviet Union's supply share ran low, 168 supplies on 1 January 1937 - ~~not looked into~~: gone by 2026-11-21, when a run's Soviet Union holds 55,861 on that day and the Ireland game's figure, about 50,000, at every save of 1937 and 1938 (section 4).
The draws having moved, the Spanish Civil War fired on 30 January 1936 and still ended on its first day.

### With decisions (2026-10-16)

Stage 5's second piece (`foreignminister.md`). Each snapshot also writes every great power's prepared wars and whether
each is ready, and as they happen the decisions taken, by whom. `headless <install> 1938`: 1936 and 1937 in 225 seconds
each, nothing thrown, nothing below nought, **no Lua error**; seven decisions taken by the AI where none was before -
`new_deal`, `trains_run_on_time`, `popular_front`, the three interventions in Spain and `great_officer_purge` - and
Japan's war on Shanxi and China prepared on 1 July 1937, waiting on fronts not built (`foreignminister.md`, section 6).
The first run found `CEU3Date:GetDayOfMonth` missing, which every country with its own decision script reads, and the
second the ceiling for war, which the politics script asks once a war is prepared; both are built. The draws having
moved again, the Spanish Civil War fired on 20 June 1936, and still ended on its first day.

**With the whole foreign minister**, the same day: the same seven decisions, no Lua error, and the ministers' pacts -
67 influences begun and ended, five alignments - with 1936 and 1937 in 254 seconds each. The Spanish Civil War fired on
14 March 1936. What each minister offers is told by `OpenHOI3.SaveCheck foreignai` (`foreignminister.md`, section 9).

### With the AI's strategy (2026-10-16)

Stage 5's fourth piece (`aistrategy.md`): every country's strategy made as the game is entered, every ten days and at a
change of war, and read by the scripts. `headless <install> 1937`: 1936 in 220 seconds, nothing thrown, nothing below
nought, **no Lua error**; three decisions taken (`new_deal`, `popular_front`, `trains_run_on_time`), 37 influences begun
and 35 ended, three alignments, 21 licences bought. The draws having moved, the Spanish Civil War did not fire in 1936
this time.

### With fronts and theatres (2026-10-17)

The military AI's first piece (`theatres.md`): every country's theatres made before its two days and looked after each
hour, each given a headquarters. `headless <install> 1937`: 1936 in 199 seconds, nothing thrown, nothing below nought,
no Lua error; the game starts with 1665 units, the files' 1579 and 86 new theatre headquarters. Readiness for a prepared
war is now answered over the fronts (`foreignminister.md`, section 7), and no unit moves to fill one yet.

### With the unit agents (2026-10-17)

The military AI's second piece (`agents.md`): the order of battle sorted into the theatres, the ladder of commands, fleets
and air groups regrouped, headquarters walked, and every theatre's plan. `headless <install> 1937`: 1936 in 281 seconds,
nothing thrown, nothing below nought, no Lua error; 2120 units at the year's end against 2004 before, the new corps,
armies, army groups, fleets and air units. The run is slower by about two fifths - more units for every daily step, and
the pass itself about 3 ms an hour. A run to April 1936 with the pass entering the game ran clean too.

### With moving and attacking (2026-10-19)

The military AI's third piece (`moving.md`): divisions placed on the line, in garrisons and in reserve, attacks by the
AI's odds, the fleets' hour, the sealift and invasions, and the air. `headless <install> 1937`, twice:

- **Before the air** (section 17 of `moving.md`): 1936 in 377 seconds, nothing thrown, nothing below nought, no Lua error;
  2197 units at the year's end. **The Spanish Civil War fired on 12 November** - Germany, the Soviet Union and Italy took
  their intervention decisions - **and was still being fought on 1 January 1937**, 47 provinces having changed hands in
  the year. Before the third piece nothing kept it past its first day (section 5).
- **With the air**: 1936 in 369 seconds - the air costs nothing that shows - nothing thrown, nothing below nought, no Lua
  error; 2171 units. The draws having moved, the Spanish Civil War did not fire this time.

In both, **Italy's war on Ethiopia is still on at the year's end**: its attack takes provinces - eight by July in a run of
2026-10-19 - but not the country. ~~The original's Italy is slower still: in the reference save of 20 April 1936,
Ethiopia owns and holds all 21 of its provinces~~ - that save is the outlier, by an account from play: in the Ireland
game's save of 2 February 1936 the original's Italy holds 8 of them. Ours, after the corrections of the same evening, holds 9
by that day (`moving.md`, section 21). A run of 1936 now takes about six minutes in Release, half as long again as with
the unit agents alone.

### To 1939, with the attack and the land block corrected (2026-10-19)

`headless <install> 1939`, after the corrections of `moving.md`, section 21: three years in 1422 seconds - 504, 415 and
503 a year, against 369 for 1936 before the reach tests (`moving.md`, section 10), which ask the route finder of every
division a line or a pull considers. Nothing thrown, nothing below nought. What happened, in order:

| date | | the original's history |
| --- | --- | --- |
| 19 March 1936 | Ethiopia surrenders to Italy | Addis Abeba fell on 5 May 1936 |
| 22 July 1936 | the Spanish Civil War - Germany, Italy and the Soviet Union intervene | 17 July 1936 |
| 5 February 1937 | **the Republicans annex the Nationalists** | the Nationalists won in April 1939 |
| 9 March 1938 | the Anschluss | 12 March 1938 |
| 5 July 1938 | **the Marco Polo Bridge incident**: Japan and Manchukuo at war with China and Shanxi | 7 July 1937 |
| 14 July 1938 | Japan and Manchukuo join the Axis | the Anti-Comintern Pact, 1936 |
| 27 August 1938 | Japan annexes Shanxi | |
| 9 September 1938 | the Treaty of Munich | 30 September 1938 |
| 18 December 1938 | **China surrenders to Japan**; Mengkukuo is made | China fought on to 1945 |

Three things to look into, none of them yet looked into:

1. **China falls in five months.** Its IC goes from 56 to 8 and its fuel and supplies to nought within half a year of
   the war. ~~the original's China holds out for years whatever the AI does~~ - that was said with nothing behind it.
   **The original's war, measured** (2026-11-02, the reference Ireland game, Japan and China both its AI, a save a
   month): China controls 339 provinces on 1 July 1937, 274 on 3 October, 224 on 5 January 1938, 188 on 3 April and 176
   on 3 August - half its land in thirteen months, the front slowing from the spring - and **capitulates about 23 August
   1938**: the capitulation enforces Japan's `china_war_goal`, whose `on_completion` is event 520 (`tfh/events/
   surrender2.txt`), giving Japan six regions and a province, ending its wars with China and the warlords with a
   non-aggression pact, and setting the flag that lets Japan make Mengkukuo. China lives on with 194 provinces. Shanxi is
   annexed about 9 October 1937. So the original's ending is ours, and the difference is the speed: 13½ months there,
   5½ here.
2. **The Marco Polo Bridge comes a year late.** Japan's prepared war was "not ready" from 1 July 1937 to 5 July 1938;
   the original's Japan takes the decision on 1 or 2 July 1937. **Mended** (`moving.md`, section 21): a
   province's front read off a cache, and a consumer goods demand without its standing army, had Japan's China front
   empty; with both mended it is ready on 1 July 1937.
3. **The Spanish Civil War is over in six months**, the Republic winning. With nobody playing either side the AI may win
   either way; how fast is worth a look beside the original.

**The Lua**: 40 errors, every one `script/country/JAP.lua` line 699 - the script asks for the faction `"cominterm"`
(sic), our `GetFaction` answers a faction with no leader, and the empty leader's `GetCountry()` answers nil. It runs only
when Japan has no war with a great power, so it begins after China's surrender. What the original's API answers for a
misspelt faction, and for an empty tag's country, is not read. And one event's `load_oob` is not built.

### To 1939 again, with the China front and consumer goods mended

`headless <install> 1939`, with the Ireland game's saves of 1 July and 3 October 1937 and of January, April and August
1938 beside it, after `moving.md` section 21's three mends: nothing thrown, nothing below nought.

| date | ours | the original's, the Ireland game |
| --- | --- | --- |
| 21 March 1936 | Ethiopia surrenders to Italy | 21 or 22 March 1936 |
| 30 January 1937 | the Spanish Civil War, the Republicans annexing the Nationalists on 26 October | the Nationalists win "in less than a year", an account from play |
| 1 July 1937, 19:00 | **the Marco Polo Bridge** | between 1 July 01:00 and 2 July 16:00 |
| 17 September 1937 | Japan annexes Shanxi | about 9 October 1937 |
| 27 December 1937 | **China capitulates**, Mengkukuo made the next day | about 23 August 1938 |
| 12 March 1938 | the Anschluss | |

So the war now starts on the original's day and ends the original's way, **twice as fast**: six months to the original's
thirteen and a half. China's shares are the original's - consumer goods 49.6% on 1 July 1937 to the save's 48.0%,
research 74% of its leadership to 77% - and **its technology is not: 32 levels summed to the save's 56** (Japan's 224 to
241), the gap a new game has against the start save (`resources.md`, section 5). That is the first thing to look at in
the speed. The Lua: 149 errors, all the misspelt faction of `JAP.lua` line 699, which starts once China is out of the
war.

### To September 1938 once more, and a second game of the original's (2026-11-21)

`headless <install> 1938.9.1` with the Ireland game's five saves of July 1937 to August 1938 beside it, a Release build,
291 s: nothing thrown, nothing below nought, **no Lua error** (149 in the run before, all `JAP.lua` line 699).

| date | ours | the original's, the Ireland game | the original's, a second game |
| --- | --- | --- | --- |
| 1 July 1937, 19:00 | the Marco Polo Bridge | 1 or 2 July | |
| 20 October 1937 | Japan annexes Shanxi | about 9 October | |
| 17 January 1938 | **China capitulates**, Mengkukuo made the next day | about 23 August 1938 | **17 January 1938** |

**China's technology is the original's now** - 58 levels summed on 5 July 1937 to the save's 56, 63 to 64 in October, 70
to 69 in January - so it was not what made the war short. What still differs is **its stockpile, from October**: on 5
January 1938 its crude oil 0.75 to the save's 2,718, energy 1.95 to 9,815, metal 4 to 5,465, supplies 127 to 4,176 - a
country losing its war, against one holding on.

**The second game** is the original's own too: the Irish watch at 6 September 1939 18:00 - a game played from 1936
with the AI running every power (`docs/savecheck.md`, *The games the checks were run on*) - the save the war-start recordings are made
from (`docs/replay.md`), which is no bookmark's - its Germany-Soviet pact starts on 6 August 1939 at 16:00, where the
bookmark's history has 23 August, and its finished wars carry no names, where the 1939 bookmark's save has the Spanish
Civil War's and the Abyssinian War's - and so a game the original's AI played on from 1936. Its Japan-China
non-aggression pact, which event 520 makes as China capitulates (section 4), **starts on 17 January 1938 at 00:00**, and it
holds Mengkukuo's 86 provinces and China's 246, as the Ireland game's August save does. So **two games of the original's
end the war six and a half months and thirteen and a half months after it began**, and ours ends it on the first one's
day. *Inferred* - the date of the capitulation is read off the pact the event makes, and the save was not watched being
made. The six months set against thirteen and a half (above) was one game of the original's against ours, and is no gap
by itself; what the original makes of China's war from run to run is not measured beyond these two.

## 5. From a later bookmark (2026-11-15)

Each of the three later bookmarks run forward with `from=`, four months each and nobody playing, Their Finest Hour
unmodded, a Release build, beside the 1936 start run three months as a control. A later start has from its first hour
what a 1936 game reaches only years in - wars standing, seven exiles at 1941, puppets, occupied land, fronts.

| | 1936.1.1 to 1936.4.1 | 1939.9.1 to 1940.1.1 | 1941.6.22 to 1941.10.22 | 1941.12.11 to 1942.4.1 |
| --- | --- | --- | --- | --- |
| time | 100 s | 147 s | 363 s | 325 s |
| thrown | nothing | nothing | nothing | nothing |
| goods or manpower below nought | none | none | none | none |
| the Lua's errors | 0 | 26, all `JAP.lua` 699 | 2, `JAP.lua` 699 | 0 |
| script keys not built | 0 | 0 | 0 | 0 |

With `seed=12345` the three later runs again threw nothing and went below nought nowhere (204, 434 and 493 s), and the
same things happened a few days apart.

**One fault was a later start's own, and is mended**: Lua's list of possible puppets went by `GetPossibleVassals`, a name
the original has not; its registration is `GetPossiblePuppets`, which `ITA.lua`'s `HandlePuppets` calls whenever Italy
`CanCreatePuppet` - from the first hour at 1939.9.1, Italy owning Ethiopia's capital, and from whatever Italy holds at
1941. It failed 10, 8 and 11 times in the three runs; since, Italy releases Ethiopia on 1 October 1939 and it joins the
Axis (`lua.md`, section 4; `politics.md`, section 11.1). A 1936 game reaches it once Italy has annexed Ethiopia.

`JAP.lua` line 699 is the misspelt faction of section 4, which starts once Japan has no war with a great power: at 1939
from Guangxi's annexation on 15 October. Not a later start's own.

What the runs did, as a look and not a check - nothing is tuned to it, and the seed of the run decides much:

- **1939.9.1**: **Poland falls in a month** - surrendering to Germany and annexed on 2 October (5 October with
  `seed=12345`; before the mend, with other draws, it surrendered on 3 October and went into exile), the Soviet Union
  taking `MR_pact` the same day. The original's Poland capitulated on 6 October 1939. Then Germany declares on Denmark
  on 8 October and it surrenders on the 24th; the Soviet Union takes `finnish_winter_war` on 30 November, the Winter
  War's own date. France and Britain hold all their land.
- **1941.6.22**: **the war in the east moves**, slowly: Germany holds 905 provinces on 23 June and 1,328 on 21 October,
  the Soviet Union 2,950 and 2,553 of the 2,936 it owns, its surrender progress 348. The United States takes
  `undeclared_war_one` in the first hour and on 24 June is taken into the Allies by Britain's invitation and so into the
  war - the invitation's Lua score is 100 from its neutrality of 23 (`ai_diplomacy.lua`, `USA.lua`), the original's
  script on the save's figures - and with it `day_of_infamy` six months early, Japan joining Germany's war the next day.
  The Netherlands' event 1751, *The Fall of Holland*, fires on its first check and sends it into exile, its history
  giving no `fall_of_holland` flag - the script's.
- **1941.12.11**: **Japan's war moves on China and the Philippines, hardly on the Indies**: China holds 207 provinces and
  then 95, the Philippines 78 and then 46 of its 85 (progress 903), the British Empire 1,014 and then 970, the
  Netherlands 203 and then 200. The Netherlands goes into exile on 13 December by its event 1751. Polish and Yugoslav
  partisans take their capitals for weeks at a time. Britain's metal is gone by 1 March, and its IC with it - 126 of
  284 - Italy's energy by April (80 of 115), and the Soviet Union's stockpile is all but empty by 1 February.
- **Germany's supplies** fall from 29,621 to 2,009 by 1 January 1942 at the third bookmark, and swing by up to 8,000 in a
  day, all of it inside the day's supply pass - carried out to the provinces and back. The original's Germany keeps
  over 30,000 throughout the Ireland game's war, which is not the same game. **Looked into on 2026-11-15**: nothing is
  lost - Germany's provinces go from 29,571 to 66,676 as its stockpile empties - and it is the original's own rule, a
  province asked for more than it can pass throwing the difference back on the asker, which swells the demand on its
  way in to Berlin while every province keeps what it was asked; the original's own Japan had 112,729 in its provinces
  and 527 in its stockpile in May 1940. Loaded from the original's save of the bookmark it does the same; at 1939.9.1
  and 1941.6.22 Germany holds and Japan empties (`supply.md`, section 12.1; `enhanced.md`).
- **Speed**: a day takes 1.1 s at 1936 and 1.2 s at 1939, about 3 s at either 1941 bookmark, with every unit at war;
  the unit agents' sea targets are the largest step (`profile <install> 2 IRE from=1941.12.11`).

## 6. Played as a country: the stand-in

**Why.** Some mods set themselves up by a decision only a person can take. BlackICE's `Black_ICE`
(`decisions/Specials.txt`) has `ai = no` in its `potential`; its effect fires the difficulty event 48957 for the taker,
sets the global flag `blackICE` and gives the great powers their country flags (the United States' Sherman, Garand,
Mustang, Fletcher and Independence, `usa_activate_heavy_industry`, the Soviet T-34, the German Tiger, ...); the event's
option sets a global flag (`BINormalAI` for "Normal") and fires 50163-50181, which give every country without the
`blackICE` flag its AI modifier (`NORMAL_AI`, `HARD_AI_GER`, ...). With nobody playing none of it happened: every
BlackICE headless game before this one played without the mod's set-up.

**What.** A headless game may be **played as a country**: the AI plays it, nobody being at the keyboard, and the rules
take it as a person's country - a **stand-in** (`CGameState.StandIns`; *Ours*, the original has no such thing). The
country is

- `player=TAG` among the `headless` command's arguments; `player=none` plays with nobody whatever the mod says;
- with neither, the one the mod names in **`common/openhoi_headless.txt`** (`CHeadlessFile`, `CHeadlessSetup`), any
  layer, which sets up the game as a person would by hand - the country, the decisions it takes at the start and the
  options its events are answered with:

      player = BOL
      decisions = { Black_ICE }          # taken by the stand-in at the start, in this order
      answers = {
          48957 = "Normal"               # by event id: an option's name, the case not minded,
          50179 = 3                      # or its place counted from 1
      }

  A file of its own, not a key of `common/openhoi_enhanced.txt`, because that file's being there makes every game an
  enhanced one, and a mod played faithfully must be able to set up its headless games too. It is one of the
  `common/openhoi_*` files a mod may hold (`docs/blackice.md`, *Decided*); the original never opens it, and in the client
  only an observer game reads it (`observer.md`), whose two keys more - `watch` and `choices` - a headless game passes over. Anything else in it is reported: another key,
  a `player` that is no tag, an entry of `decisions` that is not a bare name, one of `answers` that is not an event's id
  given a word. Two `decisions` lists are read one after the other; an event answered twice keeps the later answer.
- **`setup=FILE`** reads a file of the same form from anywhere in place of the mod's own, which is then not read at
  all: a set-up tried on a mod without writing into it, or a long run's own.

**The command line gives its own over the file's**, part by part: `player=` in place of its country; `decision=NAME`,
as often as wanted, in place of its whole list, in the order given - `decision=none` for none; `answer=EVENT:OPTION` in
place of its answer to that event, beside its others. `headless` and `reload` take them all (`reload`'s stand-in is
`standin=`, its `player=` being a person's); `events`, whose country is a person's, takes `decision=` - or its older
`take=` - for him, and leaves his events open.

The stand-in is **never in `CGameState.Played`**, so everything keyed on a person playing stays the AI's unless listed
below; it is set as the played countries would be when the game is made (`CGameStateLoader.LoadStart`, `standIns`),
before the ministers are made, so the draws of a new game are those of a game with nobody playing.

**The model: a person who has handed every area to the AI, and his events and armies too.** The original already has
the first half: an area handed over gives a played country that area's minister (`frontend.md`, section 4.3), and its
foreign minister then puts every decision whose `potential` holds - a person's own among them - to the install's Lua.
The second half is ours: the original never answers a person's events for him nor runs his armies.

| what asks who plays | the stand-in is | why |
| --- | --- | --- |
| the script's `ai` (`CRelationConditions`) | **a person's** | the point of it: a person's decisions and events, `GER = { ai = no }` in another's |
| the decisions offered (`CDecisions.Offered`) and the foreign minister's decisions pass | **a person's**, through `ai` | its foreign minister puts them to the Lua as for a person who handed diplomacy over: `Black_ICE` is taken |
| the difficulty's static modifier and combat modifier (`CDifficulty`) | **a person's** | "played is any played country" [exe]; at Normal, the tool's, neither does anything |
| the Lua's `CCurrentGameState.IsPlayer` and `GetPlayer` | **a person's** | the scripts are written for a person who hands areas to them, and the other countries' scripts plan against him |
| the revolt roll's first range (`CRevoltRoll`), a law's cost in money (`CLaws.ChangeCost`), relations drifting with a puppet or overlord (`CRelations`), a refused or cancelled military access costing relations (`CPacts`), a defending side's lead (`CWarSides`), an AI's threat weighting of a militarist (`CStrategyThreats`) | **a person's** | rules of the game about a person's country, not who does its work |
| the five ministers, the AI's strategy walk, the slider and tech automation (`CAutomation`, `CAiStrategies`) | **the AI's** | as handed over |
| offers made to it (`CPactPasses`), trade (`CTradeAi`) | **the AI's** | as with diplomacy handed over |
| its events (`CEventFiring`) | **open as a person's, answered at once by the AI's choice** | a person's would wait for him; the option is drawn as any AI's - or the one the set-up names - and an event already open is not opened again until its answer runs |
| units, theatres, fronts, missions, deployment, empty units, the underground, a fleet's spotting and wear, demobilising at peace (`CUnitAiPass`, `CAgents`, `CTheatre*`, `CAiDeployment`, `CNavalSpotting`, `CMissions`, `CWarSides`) | **the AI's** | nobody commands them; the rules the original ties to who commands a unit go with it |
| messages told to the player (units deployed, laws, elections, spies, ...), invasion warnings, the fog of war's view, the strategic warfare ledger, the automation record, a conversion of its own, the console's `yesmen`, the Lua's spam penalty | **nobody's** | nobody is there to be told or to have set them |

**Its events open once at a time, as a person's.** A mod's events for a person may fire each other back and wait on him
to stop: BlackICE's introduction pages (`events/IntroduceFeatures.txt`, 59999 and 59998, fired by the decision
`Introduction_event_game_start` to every country with `ai = no`) each have a "Show all" firing a dozen pages whose
"Okay" fires the first again, and no `ai_chance`. Answered as an AI's every time they fire, the first try played as
Germany fired them 16 million times in two days and filled 10 GB; opened as a person's - not opened again while open,
the answer posted as it opens and closing it as it runs - the chain ends by itself within the hour or two, 59999 fired
16 times in Germany's first ten days.

**Its answers.** The file's `answers` and `answer=EVENT:OPTION` answer that event of the stand-in's with that option -
its name, the case not minded, or its place counted from 1 (`CEventFiring.StandInOption`, `OptionTold`) - without the
AI's roll, as a person's answer draws none. **Only the stand-in's events**: another country's are its AI's, as in any
game, and a person could answer none of them either. **The answers are given to the game as it is made, beside the
stand-in** (`CGameStateLoader.LoadStart`'s and `CSaveLoader.Load`'s `standInAnswers`), so a new game holds them from
its two days before the first hour on: no event is a candidate before the month's pass that ends them (`events.md`,
section 2), but one an on_action or a script's effect fires within them is answered as listed. At first the
tool put them in after the game was made, the days already run, and its line "played as ... its events ... answered"
read the set-up's list rather than the game's; now it reads what the game holds. An answer is checked once the game
is made - an event of no file, or a word naming none of its options, is reported, and the event is left to the AI. BlackICE's 48957 needs none: its
"Normal" alone has an `ai_chance` above nought (100). The follow-ups, unless listed, are the mod's own defaults by
`ai_chance`: 50179-50181 Normal for the minors, 50163 Very Easy or Easy Soviets by the roll, 50165 Hard Allies, 50166
Hard Germany, 50168 Hard Italy, 50169 Hard Japan, 50178 Hard China.

**Its set-up decisions.** The listed decisions are taken by the stand-in **before the new game's first hour**, after
entering and its two days - unlike the answers, since a person's first chance to take one is the first screen, which
comes after them - in the order listed (`CListedDecisions`), each asked as it comes - so that one may be offered by what the one
before it did - and run before the next is asked, as a paused person takes one after another from the diplomacy
screen; what they set going, the events they fire and the answers to them, is run to its end before the first hour too,
and before the save of the start. Each is taken only as a person could take it: a diplomatic decision, the only kind
offered, whose `potential` and `allow` hold for the stand-in. **One that does not is reported and never forced** - "its
potential does not hold for BOL; not taken", "offered to BOL, but its allow does not hold", "a political decision,
which no person is offered", "no decision has that name". Each is an order like a person's
(`CExecuteDecisionCommand`), posted and recorded as one; a game replayed takes none, its recording holding them.
**The stand-in's foreign minister still takes its other decisions by `ai_will_do`**, a person's own among them, as
before: it plays as a person who has handed diplomacy over, and the list only makes certain the ones it names, at the
start - BlackICE's `Black_ICE` was taken by `ai_will_do` at 15h on the first day without it, and is taken at 0h with it.

**Saved and loaded.** No save holds the stand-in: the original's keys have no place for an AI playing a person's
country, and a save written by the tool must load in the client as a game nobody has chosen yet. The tool gives it
again to a game it loads - the mod's file, `setup=` or `player=` (`reload` takes `standin=TAG` or `standin=none`, its
`player=` being a person's) - and the answers with it, as the save is loaded. **`headless` with `load=` plays the save on as the stand-in's**,
its events answered as listed, but **takes no set-up decision**: the game took them when it was new, and its save holds
what they did; `reload` takes them in its first game alone, whose save the second loads. **A headless game's recording names
the stand-in and the answers in its header** (`CReplayHeader`), and every playback of it, the client's too, loads
its game with them: without them the country would be the AI's and the playback another game. **A headless save loaded in
the client is played by whoever is chosen, with no stand-in**: the set-up already done stays done. An observer game's save is
the exception and does hold its stand-in (`observer.md`, section 5).

**BlackICE** is best played as **Bolivia**, a far minor. The first choice was `OMG`, its landless manager country:
in `OMG`'s chair it takes `Black_ICE` on the first day, answers 48957 "Normal" and gets `NORMAL_PLAYER`
(`global_revolt_risk = 8`, harmless where it owns nothing), and every real country gets its AI modifier and its
unlocks - but `OMG` in a person's chair stops taking the six `AI_*` decisions and `OMG_Transports`, which are meant for
an AI `OMG` (below). Bolivia as the person costs `NORMAL_PLAYER` and no AI modifier on one minor far from the war -
negligible. The file BlackICE would ship (a suggestion for its maintainer; this repository writes nothing into the mod):

    player = BOL
    decisions = { Black_ICE }
    answers = {
        48957 = "Normal"
        50163 = "Normal Soviets"
        50165 = "Normal Allies"
        50166 = "Normal Germany"
        50168 = "Normal Italy"
        50169 = "Normal Japan"
        50178 = "Normal China"
        50179 = "Normal"
        50180 = "Normal"
        50181 = "Normal"
    }

Until it does, the same file is given by `setup=`, or `player=BOL` and the answers by `answer=`. `player=GER` plays a
game "as Germany": Germany takes `Black_ICE` and every other decision its Lua answers above nought, the player-only
ones too.

**Measured**, three days of BlackICE with that file given by `setup=` (`savecheck.md`, `headless`): `set up:
BOL took Black_ICE of Black_ICE, at the start`; at 0h on the first day `BOL takes Black_ICE`, then answers 48957
"Normal", 50179-50181 "Normal", 50163 "Normal Soviets", 50165 "Normal Allies", 50166 "Normal Germany", 50168 "Normal
Italy", 50169 "Normal Japan" and 50178 "Normal China", every one as listed; from 16h its foreign minister takes its
other decisions by `ai_will_do` (`strategic_doctrine_pick`, `mixed_support_start_decision`, ...) and its other events
are answered by the AI. The save of the start holds the global flags `blackICE` and `BINormalAI`, `NORMAL_PLAYER` on
Bolivia, `NORMAL_AI_GER`, `NORMAL_AI_SOV`, `NORMAL_AI` and `NORMAL_AI_MINOR` on the others, and no `HARD_AI` or
`EASY_AI` anywhere. That save played on with `load=` and the same file: played as Bolivia, its events answered, no
decision taken again.

**Measured** before the set-up list, 2026-12-03, to 1 January 1937 (`savecheck.md`, `headless`): with `player=OMG`, `OMG takes Black_ICE` at
15h on the first day and answers 48957 "Normal" at 16h; the 1937 save holds `blackICE`, `BINormalAI` and `BICE_36`, the
AI modifiers on every great power and minor, and the unlocks; the United States 682 IC against 169 without, the world
4,342 against 3,455. `OMG`'s hourly decisions are the same - 3,927 taken against 3,929 - and by name it takes
`Black_ICE`, `Black_ICE_game_start_events`, `SCW_difficulty_player_choice`, `Leader_Backstory` and its end,
`mixed_support_decision` and `prepare_for_war` in place of the AI's `AI_*` six, `OMG_Transports` and
`mixed_support_decision_AI`: each the player's version of one or acting on the taker alone, but `OMG_Transports`,
which the other countries nobody plays take too. The game without the stand-in is figure for figure the run
made before this change.

**What a stand-in moves in a game that has nothing to set up**: the base game as Germany, beside nobody, parts on 2
January in its units alone, from one rule - an AI's threat weighting of a militarist other is not made for a person's
country (`CStrategyThreats`), so the others plan against Germany as against a person's. With that rule left as for
nobody the two games are the same at the midnights looked at.

**A person's own game is not touched**: only an observer game reads the file or has a stand-in in the client, and with none
`TakenAsPlayed` is `Played.Contains` everywhere it was put. `events <install> GER 1 take=Black_ICE "mod=BlackICE
GitHub"` - the played country taking a decision before the first hour as its person would from the screen - finds
`Black_ICE` offered to the person and may be taken, and 48957 open for him with its eight options, "Defnitely Not
Grofaz" to "Multiplayer". *An event a person leaves for four months takes its first option* (`events.md`): there,
"Defnitely Not Grofaz".

## 7. Not established

- ~~What keeps the original's Spanish Civil War going past its first day~~ - the AI, by an account from play: it
  has moved the Republic's units away from the Nationalists' victory points by the time the event fires. Since the
  military AI's third piece it goes on here too (section 4, *With moving and attacking*).

- ~~Whether the totals are "plausible against a real savegame" past April 1936: no reference save lies later.~~ The
  runs of section 4 are set beside the Ireland game's saves of July 1937 to September 1939 since. As it stood:
  A save of a later year, with nobody playing or with as little played as can be, would be the measure. The Ireland
  game's saves of February and March 1936 are the closest to that so far.


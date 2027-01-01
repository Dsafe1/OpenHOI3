# The savegame tool: what each check does, and what it gave

`tools/OpenHOI3.SaveCheck`, command by command. Moved here from `CLAUDE.md`, word for word: it had
grown to a third of that file. **The rule is in `CLAUDE.md`**: after touching a loader or a formula, run the check
that covers it - each section here ends by saying what it covers - and a figure measured from a save goes in the
spec marked *measured*. The dated results are what each check gave on that day, kept so that a later run has
something to be set beside; they are not what it gives today.

| command | section |
| --- | --- |
| `adjacency` | its own |
| `weather` | under `adjacency` |
| `research` | under `adjacency` |
| `march` | its own |
| `landing` | its own |
| `automate` | its own |
| `twomachines` | its own |
| `lobbystart` | its own |
| `airborne` | its own |
| `revolt` | its own |
| `rebels` | its own |
| `underground` | its own |
| `load` | its own |
| `write` | its own |
| `compress` | its own |
| `checksum` | its own |
| `modsurvey` | its own |
| `settings` | its own |
| `shaders` | its own |
| `quads` | its own |
| `mapcache` | its own |
| `mapcheck` | its own |
| `battleplans` | its own |
| `navaldist` | its own |
| `battle` | its own |
| `seabattle` | its own |
| `raid` | its own |
| `firstdays` | its own |
| `airbattle` | its own |
| `nuke` | its own |
| `bombing` | its own |
| `script` | its own |
| `conditions` | its own |
| `effects` | its own |
| `events` | its own |
| `scripttext` | its own |
| `techgap` | its own |
| `diplomacy` | its own |
| `aiscore` | its own |
| `trade` | its own |
| `declare` | its own |
| `commandlimits` | its own |
| `cohesion` | its own |
| `pages` | its own |
| `enhancedstart` | its own |
| `faction` | its own |
| `politics` | its own |
| `foreignai` | its own |
| `aistrategy` | its own |
| `theatres` | its own |
| `agents` | its own |
| `politicsai` | its own |
| `espionage` | its own |
| `espionageai` | its own |
| `profile` | its own |
| `headless` | its own |
| `replaycheck` | its own |
| `replayload` | its own |
| `replaysave` | under `replayload` |
| `replayclear` | under `replayload` |
| `reload` | its own |
| `playthrough` | its own |
| `wiki` | under `playthrough` |
| `wikigrow` | under `playthrough` |
| `supply` | its own |
| `supplypass` | its own |
| `supplyledger` | its own |
| `startfigures` | its own |

## The start-date check, and the reference saves

**Check against the savegame.** `tools/OpenHOI3.SaveCheck` loads an install and reports,
field by field, where the result differs from a savegame the original wrote on the start
date. Run it after touching a loader or a formula; a rule that reproduces the save to the
thousandth is worth more than one that reads well. The reference save is one anybody makes: the unmodded game, a new
game of 1 January 1936 as Germany, the lobby's difficulty and game mode both Normal, saved on its first screen before
the clock is started - the original names it `Germany1936_01_01_00.hoi3` by itself and puts it in the player's
`Documents\Paradox Interactive\Hearts of Iron III\save games`. **A save made in the lobby's Arcade game mode takes the
same name**, and the checks that make a new game beside a start save make it in the save's own mode and say which:
read that line before setting a figure beside one written here.

**A check says how its save is made, not where one lies.** The saves are on whoever's machine made them and none may
be committed, so a result that names a file and no more can be had again by nobody else. What a spec measures is
written as what the original's own game holds, with how to make that game - the mod, the start, the country, the
lobby's options, what was ordered, the hour saved - and, where it can be, as a check that needs no save at all
(`startfigures`, at this page's end, is the first). *The games the checks were run on*, next, says how each game a
result below names is made, and which of its figures anybody finds again.

The run on a Normal start save also sets every country's leaders in service and every unit's leader beside the
save's - 101 of 101 and 1555 of 1555 - and should after any change to `Sim/Leaders`, the
order of battle's reading or what a unit's figures are made of, which the choice weighs;
and the organisation of every brigade under an army with a commander, 764 of 764, which
his reach decides. It ends by saying how many land units start out of radio range - 95,
none of them Germany's - which is a look, since a save keeps nothing of it.
**Anything that moves from day to day is checked against two saves of one game**:

## The games the checks were run on

**The original names a save by itself**: the played country's name, then the year, month, day and hour -
`Germany1936_01_07_22` is Germany's game at 22:00 on 7 January 1936 (`mechanics/ingamemenu.md`, section 6). So a name
in a result below, or in a spec, says whose game and which hour, and **nothing of where a file lies**: none is in the
repository, and some the results name are no longer where they were made. What a name does not say is how the game
was played to that hour - nor who wrote it, this engine's client naming its saves the same way
(`Germany1936_01_01_08` is one of ours). This is that, for every game the results name - "the reference
saves", where a spec says so - all of them the unmodded Their Finest Hour, the lobby's difficulty and game mode Normal
unless said. **Every one made before 7 November 2026 was written by an executable carrying two of the BlackICE DLL's
patches on disk**, the ministers' technology decay and the war exhaustion held at nought, which those two figures show
and nothing else found (`mechanics/research.md`, section 8; `mechanics/warexhaustion.md`); a save of an untouched game
has the original's there.

**Three kinds of result, and what each asks of a save.**

- **A reading of the save itself** - `load` and `write`: "2,001 of 2,001 units", "byte for byte". The claim is of this
  engine's reader and writer, and **any save of the original's shows it**: the counts are that save's size and the
  result is that each line says all of them. A save with what the line is about in it is what is wanted - a battle of
  each kind, a carrier with its air group, a lend-lease convoy - and the result says which it was run on for that.
- **A figure of the original's that no roll decides** - a first screen, or the played country's own with nothing
  ordered. **Anybody's game made the same way holds it**, and the spec gives the figure: it is where the engine's rule
  can be set beside the original with no save at all (`startfigures`).
- **What one game did** - where the AI marched, which day a battle began, what a country's shares were in its third
  year. **Nobody makes that game again.** Such a result says what was seen and is kept as that; the rule it bears on
  stands on the reading the spec cites and on the tests, not on the file.

| the game | how it is made | its saves | whose figures |
| --- | --- | --- | --- |
| **a first screen** | a new game at a bookmark, the country chosen, saved before the clock is started | Germany at 1936; Ireland at each of 1 September 1938, 1 September 1939, 10 May 1940, 22 June 1941, 11 December 1941, 1 February 1943 and 20 June 1944 | anybody's, but the weather and, in a few countries, the supplies the filling leaves (`mechanics/stockpile.md`, section 3) |
| **the Arcade first month** | Germany's first screen with the lobby's Game Mode set to Arcade, then the clock run with nothing ordered | the first screen, 5 January 02:00, 12 January 06:00 and 1 February 03:00, 1936 | anybody's for the first screen and for Germany's own (`mechanics/supply.md`, section 19, *Measured*); the rest of the world that game's |
| **the German week** | Germany's first screen, then the clock run with nothing handed to the AI; what was ordered in it is not known | 4 January 12:00, 7 January 14:00 and 22:00, and 8 January 02:00, 03:00, 06:00 and 07:00, 1936 | that game's - Germany's own anybody's as far as nothing was ordered |
| **Germany's later 1936** | Germany played on, its sliders on automatic by 31 March and its trade and, in April, its research too; lend-lease given by 31 March; whether one game or three is not known | 31 March 19:00, 20 April 03:00 and 2 September 21:00, 1936 | those games' |
| **the Irish watch from 1936** | Ireland chosen so that the AI plays every power, the clock run; its sliders and trade on automatic from 1937 | 2 and 6 February and 11 March 1936; then about one a month from 5 July 1937 to 3 August 1938, and 25 August 1938 | that game's |
| **the Irish watches from a bookmark** | the same from a later start: Ireland, sliders and trade on automatic, the clock run | from 1 September 1939: 6 September 18:00 to 20:00, hour by hour; from 10 May 1940: 23 May 15:00 to 20:00, hour by hour; from 22 June 1941: 16 July 07:00, and hours of 16 and 17 July; from 20 June 1944: every hour of its first day and 25 June 00:00; and one of 30 March 1941 with production and research handed to the AI | those games' |
| **the Soviet July of 1941** | the Soviet Union's game in July 1941, its start and what was ordered in it not known | 16 July 18:00 to 21:00, hour by hour | that game's; its saves are no longer in the folder they were made in |
| **an autosave** | whatever game last wrote the three rolling files, so the name says nothing | where a result names one it says the month: `olderautosave` of July 1941, a game not known closer; `autosave_prewar` of 1 July 1937, the Irish watch from 1936 | those games' |
| **a game of this engine's** | a headless run saved by this tool - the command is in the result that names it | `1945.hoi3`, `Wiki-1940.hoi3` and the like | made again by the command, the same to the hash for the same build |

**Germany's first screen in Arcade takes the name of its first screen in Normal**, the name not saying the mode: a
check that makes a new game beside a start save reads the save's mode and says it.

## `adjacency`

`OpenHOI3.SaveCheck adjacency <install>` checks the edges between provinces - which
there are, their order, kinds, distances and bearings - against the cache the original keeps of
them in `map/cache/adjacencies.bin`, and each province's climate index against `map/cache/climate.bin`; all 83,596
and all 14,168 agree and should after any change to the
map loader. `OpenHOI3.SaveCheck weather <install> <earlier save> <later save>` gives every province a save's weather
and the game its fronts, runs an hour and sets it beside a save an hour later: on 2026-10-15 `Germany1936_01_08_02`
and `_03` give every front's provinces in order and every province's eight figures but 48 land provinces', each of
which agrees given another terrain - the map's terrain rule, which the check lists (`weather.md`, section 7); since
2026-11-13, the terrain counted round the default text point two pixels south of the centre, all of them; with only
a start save it is a look at a new game's weather beside it. Run it after touching `Sim/Weather` or the map's
terrain. `OpenHOI3.SaveCheck research <install> <earlier save> <later save> [loaded]` does it for research - `loaded`, as
`march`'s, taking the earlier save as loaded, which a mod's play needs (`mods.md`, section 7) -
the monthly decay and the build queue - a building line's price among it, 21 of 21 in January (`buildinglines.md`, section 8), and every convoy line's, 107 of 107 on 1 April, with the lines paid in full worked forward where the two saves are of one session - 69 of 70 to 20 April (`convoylines.md`, section 6) -
and the same folder has four later saves of that game - the three
autosaves and `Germany1936_04_20_03.hoi3`. An autosave is overwritten as the game goes
on, so a comparison that matters should say which dates it was run against.

## `march`

`OpenHOI3.SaveCheck march <install> <earlier save> <later save>` does it for what an
hour adds to a marching division, and wants saves **hours** apart, since the weather
turns: `Germany1936_01_07_22.hoi3` and `Germany1936_01_08_02.hoi3` give 301 of 301, with
`_01_07_14` and `_01_04_12` of the same game before them. The same command moves every
fleet and air unit of the earlier save forward and sets it against the later:
`_01_08_03`, `_01_08_06` and `_01_08_07` have a submarine flotilla and an air fleet of
the reference game's player under way, and give 17 of 17 and 1 of 1. **A fleet's passengers go with it** (`transport.md`, section 14): the French fleet carrying the Division de Tonkin gives 1 of 1 from `_01_07_22` to `_01_08_02` and on to `_07` - where it stands, and where the hours took it.

## `landing`

`OpenHOI3.SaveCheck landing <install> [country] [enemy] [hand|mission][-defended] [days] [seed]` is a trial - no save has a landing: a division put aboard the country's carrying fleet nearest the enemy's coast and landed, by hand or by the invasion mission, each hour told. France against Siam with nothing said: ashore in Trat 48 hours after its order. Run it after touching `Sim/Transport` or the land march.

## `automate`

`OpenHOI3.SaveCheck automate <install> [country] [objective's country] [days] [seed] [corps|army|armygroup]` is a trial too - no save has an automated headquarters: the country's theatre with the most divisions handed to the AI, the other country's capital made its objective, and each day how many divisions march and have left where they stood, and its area (`mapunits.md`, section 12). On 2026-11-09, Germany's OB West with Amsterdam: the area 22 provinces down to the 9 facing the Netherlands, 17 of 24 divisions moved in six days. With a level, that headquarters under the theatre instead (`unitpanel.md`, section 9.1): on 2026-11-21 VII. Armeekorps given Warszawa, twelve provinces and all five divisions marching. Run it after touching `CAgentTick`, `CAgentArea` or the commands of a plan.

## `twomachines`

`OpenHOI3.SaveCheck twomachines <install> [until date] [window] [tcp] [load=SAVE] [frames]` plays a host's game and a client's in one process with nothing between them but the lines two machines would send, and sets the two beside each other at every midnight and, written as saves, at the end (`multiplayer.md`, section 5). A new game with nobody playing, or with `load=` a save both load. Its hours run back to back, the client's frame every third of the host's; **with `frames` they run as in play**: a frame with no hour between any two, which drains the queue, and the client's frame after every single line, so that whatever is begun on a part of what is under way shows. It says how many of the AI's steps were called between hours, and a run with none says nothing of them: the base game's first three and a half months and its wars of May 1940 and July 1941 have none, BlackICE's new game two in its second hour. The lines of the saves that differ after a war are `staging_province`, which the AI writes outside its steps (`replay.md`, *Not established*). On 2026-12-31 a BlackICE game with `front_sectors`, from 7 to 12 September 1939, wrote two saves with the client's sectors out of date; since a recording keeps them (`replay.md`, section 3) the two are the same line for line. Run it after touching `Sim/Multiplayer`, `CReplay` or how `CSimulation` drains its queue - with `frames` and BlackICE among the runs.

## `lobbystart`

`OpenHOI3.SaveCheck lobbystart <install> [host's country] [second player's] [days] [days handed over]` needs no save: a new game begun from a host's lobby with a second player waiting, made, entered, saved and loaded as the machines do it, and the second player's country set beside the same in a game of one - units, headquarters, order of battle, plans, queue, laws, ministers and shares - at each step, and across the game sent again; then the host's production and deployment handed to the AI, which must not touch the second player's (`multiplayer.md`, sections 7 and 16); then what each has handed over, across the game sent again and across a game the second player hosts from the save, which must stay with each country. Germany and the United Kingdom, base game and BlackICE: nothing other than in a game of one. Before the mend the shares of IC were the AI's. Run it after touching the lobby's start, `CSetPlayedCommand` or who hands what to the AI.

## `airborne`

`OpenHOI3.SaveCheck airborne <install> [paradrop|carrier|supply][-defended] [country] [enemy] [days] [seed]` is a trial too - no save has a drop, a carrier group rebased or an air supply, and no 1936 order of battle a transport plane or a paratrooper, so it makes them from the install's own types (`transport.md`, section 14). On 2026-10-16: Germany drops three paratroop brigades from Breslau on Ostrów Wielkopolski, empty and taken at once, Poland told nothing - and on Danzig with `paradrop-defended`, a battle and Poland told; the United Kingdom's group of HMS Furious goes to Glasgow and back, is given carrier protection, follows the Home Fleet to the Moray Firth and goes to Scapa Flow's air base when the fleet is taken away; Germany's air supply carries 13.6 supplies to Garmisch Partenkirchen in five days (12.5 on 2026-11-21). Run it after touching `Sim/Transport`, the air missions or `CMovement.RunHourly`'s choice of who has an hour.

## `revolt`

`OpenHOI3.SaveCheck revolt <install> <earlier save> <later save>` does it for revolt risk, and wants
saves with **one midnight** between them: the world as the earlier save has it - owners, holders, revolt
risk, the policies and every division of the start where it stands with its brigades' strength - and every
province's suppression and one day's step set beside the later save. `Germany1936_01_07_22.hoi3` and
`_01_08_02` give 1 of 1: Italy's 9987, suppression 0.692, 0.031 (`docs/mechanics/revolt.md`, section 6).
Run it after touching `Sim/Revolts` or what a unit's suppression is made of.

## `release`

`OpenHOI3.SaveCheck release <install> [TAG ...]` is a look: on a new game, every country with no land whose cores somebody
owns is made a puppet as the politics screen does it, and the divisions it gets are listed with each brigade's strength
and the sum of its technology levels (`docs/mechanics/rebels.md`, sections 12 and 12.1). A tag named that has land is
stripped of it first. The base game gives a division of three `infantry_brigade` at level nought for each province with
industry, 17 to India. With BlackICE's file, by the start of 1936: one division for Iceland and Jordan, which have no
industry, six for Korea's 14 provinces with it, all at half strength, and the majors' own infantry divisions for the
majors. It found the first build's fault: a brigade is made with a strength of 100, so half of a Japanese infantry
brigade's 130 came out as 50. Run it after touching `CRelease`, `CReleasedArmies` or their reader.

## `rebels`

`OpenHOI3.SaveCheck rebels <install> [occupier] [occupied] [days] [seed] [peace]` is a trial and not a check - no reference
save has a rising: the occupier at war with the occupied and holding ten of its provinces away from its capital,
a rising of the roll's three brigades in the first of them and another in the occupier's own land where no unit stands,
and the days run, telling each faction's armies and land and what the roll makes (`docs/mechanics/rebels.md`, section
14). Germany and Poland for thirty days: the Polish partisans hand Zarasai straight back and march into
the land Germany holds, the rabble take Cranz, and the roll makes nothing - later the rabble's army is gone by
the second day and Germany has Cranz back by 16 January, the unit AI's frontier counting the rebels' land as a war
since (`agents.md`, section 8.2, step 7); `peace` is the rising alone with no war, the same there, each day saying how
many of the country's land units stand beside the rebels' land and are bound for it. **Every rebel brigade is at nought
organisation after its first hour**, the rebels having no officers (`rebels.md`, section 13) - the original's, by the
user's account: they "dont" have organisation. Run it after touching
`Sim/Revolts`, `CRelease`, the capture in `CCombats` or what makes an agent's frontier at war.

`at=ID` makes the rising in the country's own land in that province, `norising` makes none - the control - and the
run ends with every change of base the occupier's air units were given and how often each changed agent;
`airtrace=TEXT` writes the occupier's AI trace lines holding the text, each with its date; and `enhanced` and
`without=NAME` are the rules switches of the other commands (`CToolRules`). On 2026-12-14, for French
planes found changing bases in play: `rebels <install> FRA GER 20 peace at=3345` (Limoges) has the 4e Groupe de
Bombardement rebased 13 times, between Paris and Besançon, under Paris HQ and Strasbourg HQ by turns with 11 changes
of agent, and the 3rd Air wing 11 times, until the rising is put down on the 13th; with the rising left to the first
empty province, Guadeloupe, three bomber groups go between France and Dakar 30, 30 and 8 times in 30 days; with
`norising`, five groups take one change of base and one a second, then none. The air distribution's two moves undoing
each other (`mechanics/agents.md`, section 10.3), the original's as read - and as the user sees the original do.
**The enhanced fix `bombers_settle`** (2026-12-14), the same twenty days with `enhanced` and with
`without=bombers_settle` added: Guadeloupe's rising has two groups change agent 19 times each without the fix, and
with it one goes to Dakar on the 2nd and stays and the other goes and comes back once; Limoges' turns about in an
enhanced game only with `without=balance_any_distance` as well - found by running the trial with each sixth of the
fixes left out, then each fix of the sixth that brought it back - the 4e Groupe de Bombardement 12 changes and the
3rd Air wing 11 without the fix, the 4e two with it. `headless <install> 1936.2.10 hash` gave every midnight main's
on the fix's build, and with `mod="BlackICE GitHub" without=bombers_settle` every midnight main's in every part but
the rules'; with the fix BlackICE parts on 2 January in the countries, the provinces and the units, a repeat of the
run the same to the bit, and `without=weighted_songs` parting in the rules' alone. And `load <install>
Ireland1941_07_16_07.hoi3 36 enhanced`, with the fix and without, for Germany's moves of 16 July
(`enhanced.md`, *What is built*).

## `underground`

`OpenHOI3.SaveCheck underground <install> [occupier] [occupied] [days] [seed] [ai]` is a trial too - no save holds an
underground: the same war and ten provinces held, an underground of the occupied finished in each of the first three,
to spread, to raise partisans and to build up, as a line of the queue would finish it - the queue holds no buildings -
and the days run, telling each one's strength and action (`docs/mechanics/undergrounds.md`, section 9). On 2026-10-15,
ninety days: they start at about 0.33 from Poland's nearest air base and grow 0.01 a day, and Braslaw's partisans
rise in Zarasai, hand it back to Poland and dissolve Zarasai's own underground with it. The occupied is played, so the
three keep their actions; with `ai` the AI sets them (section 10) - on 2026-11-21 all three built up, then raised
together. Run again later that day, neither run keeps an underground to the end - none is left by 20 February, by 31 January with `ai` - the trial's war having run to surrenders and an annexation by then (by its messages; not followed). Run it after touching `CUndergrounds`, `CUndergroundAi` or what a province's suppression is made of.

## `load`

`OpenHOI3.SaveCheck load <install> <savegame> [hours] [later savegame]` loads a save of the original's as a game here: it
lists every key not loaded yet by its block, sets the owners, laws and technology levels beside the save's, then every
unit, brigade, leader in service and line of the queue, found by its number, and runs the hours given - or, given a later
save of the same game, the hours to it, and sets the units beside that, counting what differs by country. On
2026-11-04, `Germany1936_01_07_22.hoi3`: 14,168 of 14,168, 707 of 707, 28,987 of 28,987, and 2,001 of 2,001 units,
4,072 of 4,072 brigades, 3,303 of 3,303 leaders and 179 of 179 lines; four hours on to `_01_08_02`, Germany's every
brigade's organisation the save's (`docs/mechanics/savegame.md`, sections 4 and 5). It also sets the wars, the goals,
every kind of pact, the trade routes, the convoys and each country's pool beside the save: on 2026-11-05 all of both
the 7 January save's and the Ireland game's of August 1938 (section 6). And every battle - kind, province, hours, units,
each side's figures, lists and a bomber's tallies - the list's order, every finished battle and every sunk ship: on
2026-11-05 all of five saves' with every kind of battle but a naval bombing in them, `Ireland1938_08_03_14.hoi3` the
fullest (section 7). It measures each NAP's border again beside the save's figures: on 2026-11-09, `Soviet_Union1941_07_16_21.hoi3`, 7 of 8, Japan and China 118 to 142 as saved; the eighth is 23 against 15 for Germany and Vichy France, the save being of 21 hours after the day's measuring. `examples=TAG` after the rest makes every miss's examples that country's, a dozen of them, and `trace=TAG` gives the game the install's Lua and writes that country's AI as it runs, each balancing pick among it; `generator=FOLDER` puts in the generator dumped from the running game before each battle, with the target each wing or ship was holding to and a ship's distance and experience, which a save does not carry, and `battles=FILE` writes each battle's fronts, each unit's firing and the units after (`landcombat.md`, section 8), `watch=N,N` what those provinces hold after the hours, and `model=FILE` sets each unit's modifier logged from the running game's attack estimate, an attacker's or a defender's, beside ours on the save as loaded - 313 of 313 on 2026-11-12 (`moving.md`, section 11.4). Given a later save it also sets the ways the stretch gave beside the original's - which units the original sent or stopped, how many ours did the same, and what ours gave that the original did not - and `skipentry` leaves out the two AI passes of entering, for a save written after the original's own (`docs/worklist.md`, *Next up*, item 5). `series=A,B,C`, saves an hour apart of the original's own run from the later save on, A being that save, then plays each hour and sets that hour's ways alone beside the original's, one line each, written to `orders=FILE.hN`; two runs of the original differ, so it is judged against the original's own agreement with itself - 54 of 69 land orders over six hours on 2026-11-10, ours 53 of 73. `draws=FOLDER` with the series plays back a run of the original's recorded on the running game by the fact base's `probes/hoidraws.lua`, its hourly saves the series: the game's generator put back each hour and every country's AI draws answered with the original's, so a difference is a rule and not a roll (`docs/replay.md`, section 9) - on 2026-11-15 against such a run of July 1941, 267 the same and 59 ours alone, where without the draws 186 and 128. It takes the rules switches every trial does -
`enhanced`, `without=FIX` (or a choice of the mod's), `noplaythrough`, `nostatistics`, and `with=CHOICE`
for a mod's choice - set once the save is loaded, so a
player's save can be followed with a fix and without it: on the friend's BlackICE save of 14 June 1941, `load <install>
<save> 1008 trace=ENG "mod=BlackICE GitHub"` and again with `without=garrisons_by_sea`, three minutes each - the trace's
`block of` lines Northern Ireland's 35 against 5 for six weeks without the fix, and with it 5 against 5 and Great
Britain's block whole by 22 July (`mechanics/moving.md`, section 7.2). `marches=NAME,NAME` writes those units by name
after each hour - where each stands, its way, what it has walked of the next leg and the leg's length, what an hour
adds, the hours left to the next province, its order and its sealift target - and, given no `trace=`, the AI's orders
to them alone, each with the file and function that gave it, the game then running without the install's Lua. **The
fix `recall_spares_shipped`** was found and measured so (2026-12-06, `docs/enhanced.md`, *What is built*), on the
user's BlackICE save of 11 November 1941: `load <install> <save> 720 trace=USA "marches=30th US Marine Division,45th US
Marine Division,34th US Marine Division" "mod=BlackICE GitHub"`, and again with `without=recall_spares_shipped`, four
minutes each. Without the fix the division at Stoke is sent to Liverpool by `CStrandedRecall.Run` at 22:00 and to
Sunderland by `CSealift.Board` at 12:00 each day, 2,968 of 12,000 and 2,070 of 22,000 walked when the other order
comes, its way changed 60 times in the thirty days; with it the trace's `recall passes over` lines name 22 units and
the division is at Sunderland on 28 November and at sea on the 30th. Without `trace=`, the same two runs have
`CInvasionTick.March` send the divisions waiting at Liverpool to Newcastle from 1 December - halted each evening by the
recall without the fix, at Skipton on the 6th with it. **`voyages=TAG`**
(2026-12-07, `CVoyageLog`) runs the hours one at a time and writes each of that country's divisions, dated, as it is
given a sealift target or loses it, goes aboard and comes ashore - where it stands, the block of land, its strength
share, its garrison mark - each midnight aboard the sea it is in with that sea's attrition, and as one holding a
target changes hands, to an invasion or to no headquarters; at the end how many came ashore, how often, and those
that came ashore more than once with each landing. **`only=TEXT|TEXT`**,
with `trace=`, writes the trace's lines holding one of those texts alone, each with its date and hour - a tenth of the
trace's time. **The fix `garrisons_by_sea` was found shipping garrisons out and back so, and corrected** (the same
day, `mechanics/moving.md`, section 7.2), a tester's game having shown a division with nine crossings of the Pacific:
`load <install> <save> 12000 trace=USA "only=: target|block of|sealift fill|commitment " voyages=USA "mod=BlackICE
GitHub"` on a BlackICE game of nobody's at 1 April 1936 (`pr7_setup_1936_04`), ten minutes, and again with
`without=garrisons_by_sea`, and on main's build before the correction. Five hundred days: without the fix 2 divisions
come ashore, once each; on main's build 15 come ashore 41 times, 10 of them more than once, the 1st Marine Division 8
times, at a mean strength of 134 thousandths as they land, 11 landings with no men at all; corrected, 11 come ashore,
once each. The sea's attrition written each midnight aboard was 484.420 in a `north_pacific` province against 2.900 off
the coast (the mod's `map/terrain.txt`), a division 998, 835, 673, 512, 350 and 189 on six midnights to Alaska - with
the fix or without, the sealift's own Philippine Division landing at nought. **That was this engine's fault and is
mended** (the same day, `mechanics/upkeep.md`, section 3a: at sea the original asks its null country, a friend of
every country with no overlord, and takes nothing): the three runs over with it, ten minutes each - without the fix 2
divisions ashore once each; main's build of that evening with the attrition mended, 14 ashore 53 times, 11 of them
more than once, the 1st Marine Division 11 times; corrected, 11 ashore once each - the figure aboard 0 at every
midnight and the mean strength as they land 924 thousandths where it was 105, the least the Philippine Division's 183,
which the save, written by the earlier build, already holds at 185. And the base game's `Germany1936_01_07_22.hoi3`
run four hours to `_01_08_02`: a brigade's strength the save's in 3,974 of 4,072 where 3,971 before, the three being
France's Division de Tonkin, aboard at sea across the midnight - 29.973 before against the save's 29.982. The base
game's ten days hash otherwise than main's from the first midnight, in the units alone, as they must. On the user's
BlackICE game of 11 November 1941, 2400 hours (before the attrition was mended): without the fix
56 targets given, 47 released as surplus, 20 divisions ashore; on main's build 72 given, 39 of them a garrison's by
sea, with 54 released as surplus, 17 of those in the hour of the load; corrected, 40 given, 20 by sea, 42 released,
one in the hour of the load - and the divisions the invasion planner takes for a day, 06:00 to 07:00 the next or
the third day, keep their targets where main's build released them. And on the friend's save of 14 June 1941,
`voyages=ENG`, 1008 hours: without the fix Northern Ireland's block keeps 35 against 5 and Great Britain's has 66 of
110; on main's build 5 against 5 and Great Britain's whole on 22 July, 104 against 104; corrected, 5 against 5 and
Great Britain's whole on 12 July, 93 against 93, and 115 against 115 from the 19th. The hashes: the base game's ten
days, normal and enhanced `without=garrisons_by_sea`, every midnight main's; enhanced with the fix, the same two runs
over, side by side and `inturn`, and a recording and its replay. **And narrowed the same evening** (`moving.md`,
section 7.2: a theatre's garrisons beyond its targets are brought to its largest block by sea only at home), the
three games again on that build, the attrition mended: the 1936 game 11 ashore once each, as before; the friend's
save Northern Ireland 5 against 5 and Great Britain's block whole on 12 July, 94 against 94, as before; the user's
game of November 1941 - the trace's `block of 8078: wants 336, has 334, 282 of them the rest, not brought by sea`,
61 targets given and 58 taken away, the 25th Infantry Division's and the 166th's targets in Alaska `surplus` in
the hour of the load where the build before it sailed five from Hawaii on 21 December, `block of 5825` 3 against
3 to the end, 16 divisions ashore 17 times, 14 of them in Alaska - the marine divisions the original's sealift
brings from Britain, the same 14 with `without=garrisons_by_sea`. Left in it: 31 marks by sea for 23 boardings, the
10th Marine Division marked on five days of January and let go each next noon as the invasion planner takes a
garrison of the block for a day (`worklist.md`, *Loose ends*). The hashes, the base game's ten days: faithful and
enhanced `without=garrisons_by_sea` the same with the narrowing and before it; enhanced, two runs, side by side
and `inturn`, a recording and its replay. **And the marks for a garrison the invasion planner holds mended** (the
same evening, `moving.md`, section 7.2), the three games again: the 1941 game no `a garrison by sea` line at all
where 31, 19 targets given and 27 taken away where 61 and 58, the same 16 divisions ashore 17 times, the trace's
block lines ending `N of its own out of the count for now` 2,192 times; the friend's save Northern Ireland 5
against 5, Great Britain's block 93 of 101 on 12 July with 3 coming and 8 out of the count, 113 of 114 on the 25th
with 13, 61 divisions ashore 69 times where 76; the 1936 game 11 ashore once each. The hashes: faithful and
enhanced `without=garrisons_by_sea` main's, enhanced two runs, side by side and `inturn`, a recording and its
replay. A
run started in a PowerShell job writes its output as UTF-16. Run it
after touching `Content/Saves`,
`CGameStateLoader.BuildWorld` or the Clausewitz reader.

## `write`

`OpenHOI3.SaveCheck write <install> <savegame> [written file]` loads a save, writes it straight back and sets the two
beside each other: every province block byte for byte, and every block key by key - what the save has and was not
written, what was written and it has not, values that differ, keys out of order. On 2026-11-05 `Germany1936_01_07_22`
gave 9,372 of 14,167 provinces byte for byte, the rest differing only by what the game does not hold (`savegame.md`,
section 8). `keys=text,text` lists every key whose path holds one of the texts, where otherwise only the commonest
are - `keys=theatre,navy,air,construction,active_leaders,deployment,templates` the military part, whose every
country is the save's in six saves of 1936 to 1941 once the keys nothing holds are left out (section 9); the pacts,
the wars, each country's convoys, the battles and the finished battles - `keys=diplomacy,active_war,previous_war,combat,
sunk_ships,convoy` - are the save's byte for byte in fourteen saves but for a NAP's three figures, a sunk ship's `home`
and `builder`, and the bombings a load turns round (section 10); each country's politics and research queue are the
save's byte for byte in eleven saves of 1936 to 1941, but a load's `cabinet`, which is the seats allotted again and
then the save's list, as the original appends it - 22 figures for 11 (section 12) - and each country's spies too
(section 13), and the top level's counters, flags, victory conditions, fired events and fronts (section 14), and a
country's exile, goods pools, battles fought, strategic warfare, alignment and lend-lease (section 15), and its AI's
strategies and theatres but for the figures nothing holds (section 16); `write <install> new <start save>` writes a new game
beside the start save, its history counter the save's 5,608 and its pacts the save's in its order. On 2026-11-29
`keys=lend_lease,lendlease` gave no lend-lease key missing, added or differing in `Germany1936_03_31_19`,
`Ireland1941_03_30_05`, `Ireland1941_07_16_07` and `oldautosave`, the three `*_yesterday` keys held since; main's
build beside it listed those three as in the save and not written. On 2026-12-20, for the selection groups
(`savegame.md`, section 32): a copy of `Germany1936_01_07_22` with two `selectionGroups` blocks of the save's own units
written into it by hand gave the top level 31 of 31 blocks the same and the two blocks byte for byte, and the save as it
is 29 of 29 with none written - no save of the original's holding the key was at hand. Run it after
touching `CSaveWriter`, `CSaveUnitWriter`, a reader's `Write`, how a pact is numbered or anything they write.
On 2026-12-10, after the text format's reader came to stream (`performance.md`, section 10), the build before and the
build after wrote the base game's 1942 save and BlackICE's 1952 save back byte for byte the same - 244,561,323 bytes
for 1952 - and printed the same comparison. `playthrough` gave the same on both builds: the record's rows, and its
known `decision` difference.

Since 2026-12-13 its first line says how long the text took to make and how much the process allocated making it:
on BlackICE's 1944 save of the 2026-12-11 game, 8.5 s and 1,336 MB before the writer's cuts (`performance.md`, section
23) and 2.5 s and 1,083 MB after, on .NET 8, the file written back the same byte for byte - 139,487,825 bytes.

On 2026-12-12, after a save came to say the Wiki's fog of war both ways (`mechanics/savegame.md`, section 31), the base
game's 1942 save, which has no `openhoi_wiki_intel`, was written back with `openhoi_wiki_intel=no` - read as off, as a
save made before the rule is - its one new key of ours in the comparison's "written, not in the save".

**Every command that reads a save takes a compressed one** - a zip archive of one entry, the save's
text (`mechanics/savegame.md`, section 30) - and reads it as the plain one; what a command writes stays text.

## `compress`

`OpenHOI3.SaveCheck compress <install> <savegame> [folder]` loads a save, plain or compressed, makes its text with the
engine's writer, and writes it into the folder - the system's temporary folder where none is named - as a plain save
and as a compressed one at each of .NET's levels, `Fastest`, `Optimal` and `SmallestSize`: each timed and sized, read
back, and its entry's bytes set beside the plain file's. The plain save and the compressed one at the engine's level
are then each loaded and written again, and the two texts set beside each other. It answers 1 where an entry differs
from the plain file or the two loads write different texts. **The tool runs on .NET 8 and the client on .NET 9**, whose
zlib-ng compresses otherwise at the same level: `DOTNET_ROLL_FORWARD=LatestMajor` before `dotnet` runs the tool on 9,
which is what a level is to be chosen by. On 2026-12-09, before the level was `Optimal` (the loads set `Fastest`'s file
beside the plain one):

- the base game's 1942 save of a whole game, 22 MB, on .NET 9: the writer 1.8 s; plain 0.01 s; `Fastest` 9,805,868
  bytes, 43.9%, 0.07 s; `Optimal` 7,024,456, 31.5%, 0.16 s; `SmallestSize` 31.9%, 0.29 s; every entry the plain file's
  bytes; loaded plain in 2.2 s and compressed in 2.1 s, each written again the same text. On .NET 8: `Fastest` 34.7%,
  0.19 s; `Optimal` 31.7%, 0.28 s; `SmallestSize` 31.3%, 0.66 s;
- BlackICE's 1960 save, 331 MB, `"mod=BlackICE GitHub"`, on .NET 9: loaded in 48 s; the writer 17.6 s; plain 0.17 s;
  `Fastest` 228,012,709 bytes, 66.3%, 1.4 s; `Optimal` 168,053,560, 48.9%, 3.0 s; `SmallestSize` 50.0%, 5.0 s; every
  entry the plain file's bytes; loaded plain in 47.4 s and compressed in 47.6 s, each written again the same text. On
  .NET 8: the writer 33.8 s; `Fastest` 51.9%, 4.5 s; `Optimal` 49.4%, 5.7 s; `SmallestSize` 49.3%, 7.3 s; loads 51.7 s
  and 49.7 s, the same text.

It reached 16 GB on the 1960 save, so through the slot alone. Run it after touching `CSaveArchive` or the level.

## `checksum`

`OpenHOI3.SaveCheck checksum <install> [mod name]` works out the original's file checksum and sets it beside the last
`Checksum is` line of the player's `logs/setup.log`, the mod's user folder's with a mod: on 2026-11-13 Their Finest Hour
`1499173604 (GSKH)` and BlackICE 15.1 `-410340735 (ZAUD)`, the original's both (`docs/mechanics/checksum.md`). A log older
than a summed file says nothing. Run it after touching `Content/Checksum` or how the map cache is found. On 2026-11-16,
with the mod layer's search path, BlackICE GitHub `1599539514 (OXLS)` and BlackICE 16.0rc1 `-1864650988 (SDXE)` too.

## `modsurvey`

`OpenHOI3.SaveCheck modsurvey <install> [mod name]` is a look: it lays the mod over the install as the original does
(`docs/mechanics/mods.md`) and reads everything a new game reads - localisation, countries, map, the `.gui` and `.gfx`
with each texture and sprite they name, `autoexec.lua` and, where it stops, each later require on a state of its own, the
world, the script - then makes a new game as far as it goes, and lists every problem by section, kind and file, the
largest first, as **ours** (unbuilt keywords, Lua errors, native modules, the original's Lua classes, statics and methods
nobody provides) or **files** (what the original passes over too). With no mod it is the control: on 2026-11-16 ours 0,
and the script's thirteen problems among the files' 59. BlackICE GitHub the same day: the new game made in 9 s, ours
about 27,000 from a handful of causes - `lfs`, which stopped `autoexec.lua` at its second require so that none of
BlackICE's AI loaded (13,594 since its `file-io.lua` asks the global `OpenHOI3` instead, `mods.md` section 6);
`remove_brigade` 6,919 times; wxLua; BiceLib's 42 functions, read from the mod's Lua and never from BiceLib; the
original's country variables in Lua. It runs in the install as its working folder, where the mod's Lua writes
`lua_output.txt` as the original's does - set `OPENHOI3_WORKDIR` to a scratch folder whose `tfh` links to the install's
for a run that is not to write there - and after touching `CDirectorySettings`, `Content/Mods` or a reader a mod's files reach. **Every
command takes `mod=<name>`** anywhere among its arguments (`CToolDirectories`): the mod laid over the
install, the working folder moved to the install - or to `OPENHOI3_WORKDIR` - and a relative file argument made whole
first. **`mod=A|B` lays several**, a mod and what it depends on, each selected as the client's several `--mod=` are
(`"mod=BlackICE 12.0.3|BlackICE CN"`, a translation in front of the mod it is of). **A mod's save loaded
without it loads against the base game with no error**: the mod's unit types are left out, every ship's maximum
strength reads 100, and the traces look plausible but are wrong - a round of sealift traces and ship
repair probes on BlackICE saves, a heavy cruiser at 134 of 100, had to be run again. So check that the tool's `mod:`
line names the mod. A BlackICE new game runs under `events` and the start-save checks so: `events <linked install> GER 30
mod="BlackICE GitHub"` fired 493 times in 54 s on 2026-11-16. **And `userdir=<folder>`**: the player's folder for the run, as the client's `-userdir=` -
so that a mod's descriptor in that folder's `mod/` is found, its `path` a full one to a mod kept outside the install:
`headless <install> 1945 saves=<folder> userdir=<folder> mod="BlackICE GitHub"` plays BlackICE's repository as it is
checked out. `modsurvey` lays its mod over that folder too, and `settings` with no file reads that folder's
`settings.txt` (`CToolDirectories.Base`; earlier both read the Documents folder's).

## `settings`

`OpenHOI3.SaveCheck settings [settings.txt | install]` reads the player's settings - the file named, an install's
player's folder's (off Windows the Proton prefix's, as the client finds it; earlier a Linux
player's was never found), or the Documents folder's with neither; `userdir=`'s in place of the last two - and
writes them again in memory beside the file: on 2026-11-04 the reference base game file and BlackICE's came out byte
for byte (`docs/mechanics/settings.md`, section 2). Run it after touching `Content/Settings`.

## `shaders`

`OpenHOI3.SaveCheck shaders <install> [mod folder] [out=folder] [file.fx] [pre=file]` reads every effect file of
`gfx/FX`, a mod's laid over the install's, and translates each pass of each technique to a Godot shader, listing every
problem; `out=` writes the shaders, `pre=` one file preprocessed. The client's `--shadercheck=folder` then has Godot
compile what `out=` wrote, printing each name before its errors. On 2026-11-06, the install with BlackICE: 87 of 88 passes
without a problem - `shadowmap.fx`'s own - and all 88 compiling (`docs/mechanics/shaders.md`, section 4). Run both after
touching `Content/Shaders`.

## `quads`

`OpenHOI3.SaveCheck quads <install>` says first whether the map cache is current - its `time` stamp against the map
files', `93E125C4` for TFH (`mapdraw.md`, section 2.1) - and where it was found, then reads the quad cache whole -
`map/cache/quad_index.bin` and `all_quads.bin` - and counts what it holds: on 2026-11-06 1,774 tiles, 565,507 land vertices, 443,825 land triangles over 10,621
provinces and 572,496 beach triangles, the fact base's figures every one, and every tile's land rectangle the size of
its terrain-index picture (`docs/mechanics/mapdraw.md`, section 2) - and the border vertices against the map, the lookup texel's province within a pixel of its quad and the slot's neighbour, by the map's order of edges, within three on all but 456 of 2,790,564 (section 4) - and the surf's quads, 141,831 wave pixels and 567,324 vertices, x −173 to 219 and z −193 to 207 half pixels, and the rivers, 721 traced from 722 sources - `map.bin`'s list where it is current, set beside the bitmap's index-0 pixels - and 282 junctions, 61,532 nodes and 364,866 vertices, the fact base's figures every one - and the trees, 1,136,896 pixels drawing and every pixel of forest, forest2, jungle and jungle2 a tree, 1,002,520 in all. Run it after touching `CQuadCache`, the map's edges, `CSurfQuads`, the rivers' trace and strips or `CTreeField`. **The surface
itself is checked by eye**: `--screenshot` in the political and terrain modes, far and near, against the 2D layers
over it - its first screenshot was upside down.

## `mapcache`

`OpenHOI3.SaveCheck mapcache <install or mod folder> [cache folder] [calls of rand before the first beach] [out=folder]` builds the whole map cache
from the map files and sets every file beside a cache the original wrote, the player's Documents folder's with none given: on 2026-11-08, every file byte for byte on `Hearts of Iron 3` and on
`GitHub/BlackICE` against `Documents\Paradox Interactive\Hearts of Iron III\BlackICE GitHub\map\cache` with `1140`, in 2.3 s each (`docs/mechanics/mapcache.md`). A cache's own count of `rand` calls is the last figure; `1140` for that one, and it varies from one of the original's runs to the next. Run it after touching
`Content/Map/Cache`, the province raster, the map's edges, the distances by sea or terrain.txt's reading.

## `mapcheck`

`OpenHOI3.SaveCheck mapcheck <install> ["mod=<name>"] [all] [check=<name>] [province=<number>]` lists what looks wrong in a mod's
map files, each with the file and line or pixel to mend, less what the base game's map has too and what the mod's
`map/openhoi/mapcheck.txt` silences (`docs/mapinspector.md`, section 5). `all` lists those as well, `check=` one kind, and
`province=` prints a province's whole sheet. It answers 1 where anything is left. On 2026-12-16: BlackICE's checkout
`87ecd368c`, 422 and 354 the base game's too, 1758, 2046 and 7545 among the 241 painted too cold or too warm; the base game
alone, 436 of its own; 2 s each (412, 314 and 388 before the two checks of the coast). With the rivers' checks (`docs/maprivers.md`), later that day: 450, 1,093 and 1,194. It is a check of a mod and not of this engine, and covers of it the map's loaders, the terrain
counted about a province's name and the weather's base.

## `battleplans`

`OpenHOI3.SaveCheck battleplans <install>` reads every shipped battle plan and writes it back: on 2026-11-08, 36 of 36 the same, 17 with no header, the `#empty` ones.

## `navaldist`

`OpenHOI3.SaveCheck navaldist <install>` checks the distances by sea against the
original's `map/cache/navaldist.bin`: all 17,621,016 agree, and it takes twenty seconds.
**A battle has no save to be played forward against**: several reference saves hold one, but a save does not hold the generator's state, and the
original's rolls cannot be made again (`docs/mechanics/landcombat.md`, section 8).

## `battle`

`OpenHOI3.SaveCheck battle <install> [attacker] [defender] [seed]` is a trial instead: it
fights one with the install's own units and says how it went - Italy against Ethiopia with
no tags given, who are at war on the start date. Run it after touching `lib/OpenHOI3.Sim/Combat`.

## `seabattle`

`OpenHOI3.SaveCheck seabattle <install> [attacker] [defender] [seed] [sea=ID or TERRAIN] [enhanced] [without=FIX ...]`
is the same at sea: the strongest fleet of each of two countries is put in one sea province, the first country
played by a person, and the fight is told hour by hour - Germany against the United Kingdom
with no tags given. Run it after touching the `CNaval` classes there.

`sea=` names the sea - a province's number, or a terrain, the first sea province of it - where
the default is the sea the first fleet's port opens onto; the sea's terrain and the game's rules are said, and after
the first round what the hour made of each ship, its attack and every thing noted on it; `enhanced` and `without=`
change the rules as in `headless`. **A fleet with a submarine starts no battle against screens enough, and the other
country's fleet, the AI's, may sail for home before it is found**: "Nothing was sighted" is then the answer, with a
line saying where each fleet now is and how many submarines the first holds - as with France's strongest fleet
attacking in BlackICE, Germany's back in the Helgoland Bight, and Japan's, which is twenty submarines.

- 2026-12-05, the fixes `sea_terrain_combat` and `sea_defence_counts`: Germany against the United Kingdom on Their
  Finest Hour, seed 7, is line for line what main's build gives. On BlackICE's working copy with `sea=arctic_sea`
  (the White Sea), every ship has `Terrain` by its unit file, attack and defence, on either side - a light cruiser
  -0.350/-0.150, a destroyer -0.400/0.200, a torpedo boat -0.500/0.250 - and with `without=sea_terrain_combat`
  none has it. **What the two do to that battle**, Germany's 15 ships of 2201.7 strength against the United Kingdom's
  49 destroyers of 6247.5, the mean of seeds 1 to 5:

  | | hours | Germany loses | ships sunk | the United Kingdom loses | ships sunk |
  | --- | --- | --- | --- | --- | --- |
  | neither fix | 42.6 | 1823.7 (83%) | 9.4 | 2773.1 (44%) | 14.2 |
  | `sea_terrain_combat` alone | 48.0 | 1330.7 (60%) | 4.0 | 2313.5 (37%) | 8.2 |
  | `sea_defence_counts` alone | 42.2 | 974.2 (44%) | 2.6 | 1435.2 (23%) | 4.0 |
  | both | 45.4 | 678.7 (31%) | 0.2 | 1052.7 (17%) | 1.2 |

  So with both, a battle of small ships in an arctic sea costs each side under two fifths of what it did and sinks
  next to nothing: BlackICE's destroyer has a `sea_defence` of 110, meets nearly every shot, and is then missed 88
  times in a hundred where it was missed 70. The mod's `OPENHOI_SEA_CHANCE_TO_AVOID_HIT` and its ships'
  `sea_defence` are what to tune. `raid` on BlackICE, Germany against the United Kingdom, 30 days, seed 7, sank
  nothing with the fix or without - the raiding fleet is caught and beaten either way - so it says nothing of
  convoys; on Their Finest Hour with `enhanced` it sank 7 transports with the fix and 5 without, one seed each.
- 2026-12-05, later: BlackICE's working copy names `sea_defence_counts` among the fixes it goes without and gives
  `OPENHOI_SEA_CHANCE_TO_AVOID_HIT = 88` in its `defines.lua`. Seed 1 of the battle above on those files plays the
  fix off; and with the two files varied for the run and put back - the fix on with the define at 88 and with no
  define, one battle to the digit (50 hours, Germany left 1400.197, the United Kingdom 4964.142); the fix on with
  the define at 70, the mod's `CHANCE_TO_AVOID_HIT_AT_NO_DEF`, the fix-off battle to the digit (41 hours, 1218.832
  and 4491.513), as it must be with no roll more. **The figures are not the table's**: the mod's checkout was
  brought forward between the two (resource and manpower changes), which moves the start.
- The same day the trial ended in an unhandled exception two runs in three with the United Kingdom against France:
  two countries' unit AI passes, run side by side, each counting the controlled provinces anew. The count is now
  made before the passes (`CUnitAiPass.RunHourly`); six runs then ended alike.

## `raid`

`OpenHOI3.SaveCheck raid <install> [raider] [victim] [days] [seed] [air | patrol] [enhanced] [without=FIX ...]`
(the two rules switches as `headless` has them) is the trial of a
fleet's missions: two countries are put at war, the first one's fleet with the most
`convoy_attack` is sent to raid the water the most of the other's convoys go through, and
each sinking is told - Germany against the United Kingdom for thirty days with no tags
given, which sinks 51 transports and 6 escorts on 2026-11-11, with ports, the patrol's shadow and walking on a friend's ground asking the original's friend tests - 44 and 7 after the generator's seeding was corrected on 2026-11-07, 38 and 3
before it, and 37 and none until 2026-10-13, when a war began to mobilise both sides (`docs/mechanics/war.md`, section 4) - and 37 and 5 on 2026-11-14 in the tree the raid from the air was built on, the same before and after it - and 25 and 4 later that day, once the AI's moves asked the click's test and the invasions and sealift were the original's: the dice fall on other convoys, and on 15 January a raid on an escorted one leaves the raider worn enough to go home - and on 2026-11-18 5 and none, a raider found being fought since (`navalmissions.md`, section 4): the British 49th Navy finds the Schlachtflotte in the Channel Approach on 4 January, and Germany's AI gives it a patrol once it is home, 41 and 7 before - and later that day 13 and none, once the AI's fleet orders were refused for no range and a fleet rebased by the naval body was free for nothing else that pass (`moving.md`, section 14): no British fleet meets the raider on 4 January, it sinks 11 in four raids by the 5th, and comes home four ships down to patrol the Southern Baltic. On 2026-11-21, 6 transports and no escort in five raids, and Germany's AI merges the raider into another fleet on 22 January, which ends the trial - it says what took its raider out of the game since; `air` 11 transports in 11 raids, `patrol` 14 transports and 1 escort in nine. And later that day, the unit AI's countries run side by side with a generator each (`agents.md`, section 12): 4 transports in three raids, the raider home six ships strong and patrolling the Kattegat at the end, merged into nothing; `air` 10 in ten, `patrol` the same 14 and 1. It ends by counting the raid's messages by type. With `air` the raider's air unit with the most `sea_attack` that reaches such water is given the raid on convoys from the air and its country is played: `ITA ENG 30 0 air` sinks a transport a raid, 5 raids by 6 January, its organisation worn to nought by then (`docs/mechanics/navalmissions.md`, sections 8.1 to 8.3). With `patrol` the fleet patrols that water instead, its country played, and each fleet it takes up is told with its `PATROLTRACK`: on 2026-11-14 `GER ENG 30 0 patrol` told seven between 5 and 8 January, the plain run 46 transports and 12 escorts before and after (`navalmissions.md`, section 3.1). Run it after touching
`lib/OpenHOI3.Sim/Missions`, `CConvoyRaid` or what a convoy does about an attack.

## `firstdays`

`OpenHOI3.SaveCheck firstdays <install> <start-date savegame>` sets a new game as a player
gets it, its two days run, beside the save country by country. On 2026-11-14, with the Lua's changes of law run after
the days, a new game's shares, manpower and history decisions as the original's (`politics.md`, section 12;
`production.md`, section 1; `events.md`, section 13): every brigade's strength and organisation, technology, ability,
officers, influence, manpower and line of the queue, and every stockpile's metal, rare materials and money, the save's;
Germany's every figure but 0.030 of supplies. What differs is the AI's - shares it has moved, headquarters it has made. On 2026-11-21 the others' supplies are 62 of 77 and their fuel 76 of 77, every other figure the save's, the player's Germany whole (`stockpile.md`, section 2); `points=TAG,TAG` after the save prints those countries' goods at the four points of the two days.
It also sets every province's nationalism and every pair's occupation policy beside the
save's: on 2026-10-14 nationalism 5 of 5 and no policy on either side (`occupation.md`, section 6).
The like-for-like is `supplypass <install> <start-date savegame> countries`, below: with
`history=GER:training_laws+industrial_policy_laws history=DDR:industrial_policy_laws
history=DFR:industrial_policy_laws` after it - the laws the AI changed only after the days
were run - Germany agrees in everything but 0.030 of supplies, and the others'
organisation is 2770 of 2770 where no commander is over them and 764 of 764 where one is.
Run it after touching `CTick.RunFirstDays`, the
daily pass's order, or anything that asks `IsBeingMade`.

## `airbattle`

`OpenHOI3.SaveCheck airbattle <install> [attacker] [defender] [seed]` is the trial of the
battle in the air: the two countries' nearest pair of air units with an air attack, the
second given an intercept over its own base and the first air superiority over it, and a
week told - Germany against Poland with no tags given, ten battles over Warszawa in
two days and eight more over Tomaszów. On 2026-11-21 it tells one day: two battles over Warszawa and a third over Trebnitz, the German unit home with no order after it. Run it after touching the `CAir` classes of `Sim/Missions` or
`Sim/Combat`, or `CIntelligence`.

## `nuke`

`OpenHOI3.SaveCheck nuke <install> [attacker] [defender] [seed]` is a trial too, no save having a bomb: the first country is given one and its air unit with the most strategic attack sent at the second's province with the most industry in its range, what stood there told before and after. On 2026-11-09, Germany on Poznan: 2.0 off Poland's unity scaled to 1.9, every building at nought, the goods gone, brigades down under 3% and their organisation to about 2 (about 4% and 1.8 on 2026-11-21) (`docs/mechanics/nukes.md`). Run it after touching `CNukeMission`.

## `bombing`

`OpenHOI3.SaveCheck bombing <install> [mission] [attacker] [defender] [days] [seed]` is
the trial of bombing: the first country's air unit with the most of what the mission
fires, sent at the province of the second's worth most to it, each sortie told and at the
end what the province has lost - Germany's strategic bombing of Poland for three days
with nothing said, which leaves a tenth of Poznan's factory. The missions are
`strategicbombing`, `logisticalstrike`, `runwaycratering`, `installationstrike`,
`groundattack`, `interdiction`, `portstrike` and `navalstrike`. Run it after touching the
`CBomb` classes of `Sim/Missions` or `Sim/Combat`, `CAntiAircraft`, `CProvinceBombing` or
`CProvinceRepair`.

With `enhanced` last, the game is an enhanced one and records, and the end tells the playthrough record of the bombers
(`mechanics/playthrough.md`): their `bombing` rows and what each sortie's fire dealt and took (`battle_unit`). On
2026-12-03, `bombing <install> strategicbombing GER POL 3 1 enhanced`: each sortie's rows the province's own loss over it
to the thousandth - industry 0.813, 0.146 and 0.029 of a level over the first three, Poznan's factory going from 1.000 to
0.187, 0.041 and 0.012 - with its anti-aircraft guns and its energy and metal made; `logisticalstrike` its infrastructure,
supplies and fuel; `groundattack` what each sortie's bombs took off the Polish divisions, shared out by the shots (0.605
of a point in the first).

## `script`

`OpenHOI3.SaveCheck script <install> [kind]` needs no save: it reads every event and
decision and lists each problem in them, of one kind if a kind is given - `UnknownKey`,
`UnknownName`, `OtherCase`, `WrongShape`, `Structure`, `Quirk` - and counts what it read by
kind. **The base game should give fifteen problems, all its own** - four in its events, seven in its on_actions, whose battle events Their Finest Hour empties, two unknown keys, `unit_transfer` in two rebel types, which the original drops, and two names in `cb_types.txt`'s `peace_order` that are no casus belli type
(`docs/mechanics/script.md`, section 10). Run it after touching `Content/Script` or a list a
key may name.

## `conditions`

`OpenHOI3.SaveCheck conditions <install> [tag]` is a look and not a check: it asks every
event's trigger and every decision's `potential` and `allow` of every country on the start
date, and lists what held and every condition that answered false unasked, with why
(`docs/mechanics/triggers.md`, section 8). On 2026-10-12 the base game gave 16 events
holding for somebody, 5 of them only through an unbuilt condition inside a `not`, and two
decisions allowed. On 2026-11-21: 25 events holding and no decision allowed. Run it after touching `Sim/Script` or anything a condition reads.

## `effects`

`OpenHOI3.SaveCheck effects <install> [tag]` is a look too: it runs every event's and
decision's effects once, one after another on one new game in the country's scope (Germany
by default), and lists what did nothing for want of what is not built. On 2026-10-12 the base
game ran 2,882 effects in 615 blocks in about a second, `country_event` the most often unbuilt
(`relation` was, until diplomacy's first piece on the same day).
**Nothing in the files should trip it**; run it after touching `Sim/Script` or anything an
effect changes.

## `events`

`OpenHOI3.SaveCheck events <install> [tag] [days] [take=DECISION ...]` plays a new game with only that country
played (Germany for 180 days by default) and lists every event that fired, when and for whom,
what is left open for the player, and the decisions offered him. **`take=DECISION`**, as often as wanted - or
`decision=DECISION`, as the headless set-up writes it - has the country take each before the first hour, in order, as
its person would from the screen, where it is offered and may be taken, says of one that is not why, and writes what is
open for him at the end with its options and their `ai_chance` - on 2026-12-03, `events <install> GER 1 take=Black_ICE
"mod=BlackICE GitHub"`: offered and taken, 48957 open with its eight options, "Normal" alone at an `ai_chance` of 100;
with `decision=Black_ICE decision=AI_Nothing` after it, "Black_ICE: its potential does not hold for GER; not taken" and
"AI_Nothing: no decision has that name; not taken". A look: no save keeps what
fired. On 2026-10-12 the first 120 days fired 46 events of 10 kinds, the death of George V for
Britain on 14 January among them; on 2026-11-07, with the seeding corrected, the 180 days fired 129 times, 25 events
(110 times, 26 events, under the old seeding the same day); on 2026-11-20, the event files read in the original's
order (`mods.md`, section 2), 99 times, 24 events, where the build before gave 118 and 29 - the events are asked in
the order they were read, and the draws fall to others. On 2026-11-21, 107 times, 23 events: the entry's two days ask events, and a new game's ministers are drawn as a load's with one AI pass before the first hour (`ministers.md`, section 1). And later that day, the unit AI's countries run side by side with a generator each (`agents.md`, section 12): 100 times, 27 events. Run it after touching `Sim/Events` or the tick's order.

## `scripttext`

`OpenHOI3.SaveCheck scripttext <install> [tag] [event id or decision name]` writes every event
option's tooltip, every `immediate` block and every decision's two tooltips as the country sees
them (Germany by default), counts them and lists the key-shaped keys no table has - or, given
an event or a decision, writes that one out whole. A look: nothing keeps what the original
wrote. On 2026-10-12 the base game gave 689 texts, 2203 lines, none failing, in 150 ms (2282 lines on 2026-11-21), and
event 2602's option "Edward VIII will become Head of State." Run it after touching
`Interface/Script` or a condition or effect it asks.

## `techgap`

`OpenHOI3.SaveCheck techgap <install> <start-date savegame> [examples] [tag]` sets a new game's technology levels
beside the start save's and sorts what differs. The save holds 476 levels above the history's, which **a new game
gives since 2026-11-02** - the original's head start, bought with each country's core leadership
(`docs/mechanics/research.md`, section 9): **28,987 of 28,987 the same**, where they were 28,511. Run it after
touching `CStartTechnology`, research's cost, the technology files' reading or a province's leadership or cores.

## `diplomacy`

`OpenHOI3.SaveCheck diplomacy <install> <start-date savegame> [examples]` makes a new game
with the install's Lua and sets what its countries hold of each other beside the save: every
pair block's relation and threat, each country's neutrality and effective neutrality, its
most-threatening country and where it stands on the alignment triangle. On 2026-10-12 it gave
**7,878 of 7,878 pairs** for relation and threat, 101 of 101 for both neutralities and for the
most-threatening country, and **50 of 101 for alignment** - all 11 of the factions'. On
2026-10-13, with `SpyMission` built and the base game's whole `autoexec.lua` loading, it gave
the same with no Lua error (`docs/mechanics/lua.md`). The alignment misses were the AI's opening laws and the cabinets the
original fills as a game is entered: with both built it gives **79 of 101** (2026-10-14, `politics.md`, section 12), and 80 with the engine's own new-game pass
(2026-11-02, section 13), and **100 of 101** once the Lua's changes of law came after the two days, with the shares,
the manpower and a minister's first type of the same day (2026-11-14, section 12) - the rebels the one left; 101 of 101 on 2026-11-21;
`laws=save` after the save gives every country the save's
laws before the two days (`docs/mechanics/alignment.md`, *Ours*), and
`explain=<tag>` prints a country's drift term by term as its first step weighs it, and
`screen=<tag>` (or `<tag>:<player>`) is a look at what the diplomacy screen says of a country as
Germany sees it - the panel, the status lines, the relation list's first rows with their
tooltips, the marker's drift tooltip and each faction's (`docs/mechanics/diplomacyscreen.md`).
Run it after touching `Sim/Diplomacy`, `lib/OpenHOI3.Lua`, the history's diplomacy or anything
an alignment term reads, and the look after touching the screen's text.

## `aiscore`

`OpenHOI3.SaveCheck aiscore <install> [function] [tag]` is a look: it makes a new game with the
install's Lua and asks the eleven `DiploScore_*` functions that take nothing but tags for every
pair of countries owning land, the recipient's AI answering, and says what they answered, what
failed and what they read that is not built; given a tag, that country's answers to each
(`docs/mechanics/lua.md`, section 6). On 2026-10-13 it asked 6,006 pairs of each in about eleven
seconds and **only `DiploScore_PeaceAction` failed, every time, at `CAIIntel`** - none fails on 2026-11-21, `CAIIntel` built since. No save keeps what
the original's AI answered. Run it after touching `lib/OpenHOI3.Lua/Api` or anything a method
there reads.

## `trade`

`OpenHOI3.SaveCheck trade <install> [days] [tag] [quiet|timed]` is a look too: it plays a new
game with nobody playing and the install's Lua trading for every country, and tells the offers,
the answers, the routes made and ended and every Lua error - `quiet` the hour with the scripts' trading left out, for timing - so no trade is offered at all - `timed` the
time each Lua method took. On 2026-11-16, each country trading once a day at its hour (`trade.md`, section 9), ten days
made 48 offers, 45 accepted and 45 routes standing. On 2026-11-21, 58 offers, 56 accepted and 55 routes standing. On 2026-10-13 ten days made 285 offers, 264 accepted and 194 routes
standing, with no Lua error, under half a second a day; on 2026-11-07 142, 138 and 71 - 145, 142 and 76 under the
generator's old seeding, so the fall came before it - and the trial asks each command `MayExecute` before it runs it,
as the simulation does, where it had crashed on a unit gone (`docs/mechanics/trade.md`). **The trading runs
side by side on eight Lua states of its own** (`CAiWorkers`; `trade.md`, *Ours*), and comes out the same
as one state running the countries in turn: compare this trial's output before and after touching
anything the scripts read, since a script may only read the state and post - something it reads that is
made on first use has to be made before they run (`CTradeAi`), and nothing it calls may change the
state. `timed` runs the countries in turn on the game's own state, which is the one it times. Run it after
touching `Sim/Trade`, `Sim/Agreements` or the Lua classes trade reaches.

## `declare`

`OpenHOI3.SaveCheck declare <install> [actor] [recipient] [limited] [hours] [peace] [occupy]` is a look too: it says
what a new game holds of war - the casus belli types, the history's wars with their goals, who is
mobilised - then has the actor declare on the recipient with the first goal the declare-war dialog
offers, whether or not its row may be pressed, and runs some hours with the AI answering the calls
to arms, telling who is on which side (`docs/mechanics/war.md`). Germany on Poland for 48 hours with
nothing given; `who` instead lists every pair whose row may be pressed - none on a new game.
On 2026-10-13 Italy against France brought the Allies in whole, the Soviet Union against Manchukuo
had Japan called and accept. With `peace` after the rest the actor then offers the recipient peace as the
row would and the hours run to the answer: Turkey's to Iraq scores 66 (70 on 2026-11-21) (79 later that day) and is accepted at the next hour.
With `occupy` the recipient's units are taken away, the actor given all it owns to hold, and a day run:
Ethiopia became Italy's puppet, Austria was annexed by Germany and France went into exile in
London. The land is given as a capture gives it, so it also says the occupation policy the capture set:
`collaboration_government` for Italy towards Ethiopia and `civil_war` for China towards Guangxi, as
the original's saves of February and April hold (`occupation.md`, section 6). With `lend=TAG` after `occupy`, that
country first lends the recipient two divisions, one on a neutral's ground and one in its own seat, and says what
became of each: `GER FRA occupy lend=ENG` sent the first home to London, both sides told, and left the
second France's on loan (`expeditions.md`, section 5). Run it after touching `Sim/Wars`,
`Sim/Occupation`, what a declaration reads or `CExpeditions`.

## `commandlimits`

`OpenHOI3.SaveCheck commandlimits <install> [tag] [tech=NAME:LEVEL ...]` is a look too: whether a new game is an
enhanced one, the four defines, how many triggered modifiers give a limit, and for a country - Germany with none given -
each level's limit with its modifier's and its technology's part, the triggered modifiers that give it and how many of
its commands hold more than they may; `tech=` gives it a technology's level first (`docs/mechanics/attaching.md`,
section 8). On 2026-11-26, BlackICE: four at each level and none over; with the technologies of the mod's table, a
corps 8, an army 7, an army group 6. The base game: five. Run it after touching `CCommandLimit` or the kinds of modifier.

## `cohesion`

`OpenHOI3.SaveCheck cohesion <install> <savegame> [savegame ...] [tags=GER,SOV] [countries=N]` is a look: how close together
the order of battle stands in saved games, as loaded and with no hour run - the divisions of a corps, all and those beside
an enemy; the corps of an army and the armies of an army group, each where the middle of its divisions is. Garrison
brigades and units at sea are left out. For each, the distance to its sisters in the game's kilometres - the middle one,
and the one nine in ten do better than - and, of as many nearest units as it has sisters, the share that are sisters. Every
figure stands beside two controls on the same places: the units dealt to their commands at random within their theatre,
and exchanged within it for as long as that brings sisters closer, which is a figure that can be reached and not the
best. Then how many corps stand in one piece, their divisions in one province or in ones that touch, and how many corps
a province with several divisions holds. From the second save on, given in the order of one game, also how many of the
divisions both saves have under a corps are under another one now: with another theatre, their corps gone, or within the
theatre. Without `tags=`, the countries with the most divisions, six or `countries=`.

It counts the provinces beside an enemy's land that have no division at rest and names those left since the save before, with where who stood there went - saves a day
apart tell the most - and the places of more than one corps. Of a game with the choice `front_sectors` it also counts the divisions by how far they stand from their corps' sector, and the
headquarters by how many provinces they stand from their command's, corps, armies and army groups apart. `corps=TEXT` lists each corps
whose name holds the text - `corps=` every one - with its headquarters' place, its sector with who stands in or is bound for each place, and where each of its divisions is and on what duty. `table=FILE`, a full path, adds a line to that file for each place of a sector,
each division and each headquarters, tab by tab: the day, the kind, the number, the name, the theatre, the army group, the army, the corps, the province, its place on the map, whether it borders
foreign land, and where it is bound - to draw a front from.

BlackICE played with nobody at it, divisions of a corps, the share of the nearest that are sisters:

| | as it is | at random | sorted |
| --- | --- | --- | --- |
| 1 January 1936, Germany, France, the Soviet Union | 91%, 73%, 46% | 25%, 23%, 16% | 97%, 82%, 72% |
| 1 April 1936, the same | 20%, 25%, 20% | 17%, 16%, 9% | 63%, 65%, 65% |
| 1 July 1939, the same | 7%, 23%, 10% | 4%, 14%, 5% | 63%, 63%, 54% |
| 1 July 1942, Germany, the Soviet Union | 4%, 5% | 2%, 1% | 55%, 59% |

So the history's order is gone within three months, and from then on commands stand little better than dealt at random.
On 1 July 1942 one of Germany's 104 corps stood in one piece, the middle division was 498 km from its sisters where 36
can be reached, and a province of 3.0 divisions held 2.8 corps; 6 divisions of 390 were out of their corps' radio, so the
ladder's own test (`mechanics/agents.md`, section 4.2) mends nothing. **At peace the placing does it alone**: none of
Germany's 22 divisions was under another corps after those three months. In a war corps are taken apart as well: 282 of the
Soviet Union's 625 divisions from April to July 1942, 87 of them with another theatre. Run it before and after a change to where the AI
places divisions or whom it puts them under.

## `pages`

`OpenHOI3.SaveCheck pages <install> [page] [hours] [tag] [sort=COLUMN] [mod=NAME]` looks at the windows a mod defines with no screen:
the pages by tab, every Lua error told, and - given a page's name, `engine/profiler` - what that page draws on a new
game, gathered, the hours run with the install's Lua at work, gathered again and drawn into a canvas that keeps what
it was asked (`docs/mechanics/modwindows.md`). Nothing is pressed, but `sort=-4` has a sorted table answer its fourth
heading as clicked, the largest first; a list clipper gives all its rows in one run. The content's problems and the
loaders' warnings are kept as the client keeps its log, for a page that shows it (`engine/logs`). On 2026-11-26 BlackICE
has 34 pages and none fails to load; on 2026-11-30, 36, the Logs page drawn with no Lua error. Run it after touching
`CLuaWindows`, `CLuaImGui` or a page. On 2026-12-01 `engine/profiler` over BlackICE's first 72 hours, with the
decisions' orders kept by the decision (`modwindows.md`, section 6.5): 103 decisions in 1,184 orders, 1,161 taken,
their time the part `CExecuteDecisionCommand`'s to the tenth of a millisecond - and one order of one decision three
quarters of it.

**A native page is filled, not drawn**: one that names a window (`nativepages.md`) has a `Fill` and
no `Draw`, and at first the command drew it all the same and told `attempt to call field 'Draw' (a nil value)` - of
BlackICE's `country_info/lssliders`, `prodsliders` and `tradeai`, which the game itself never draws. Now its `Fill`
runs into a window that keeps what was asked of its elements, a call a line (`SetText title | LS Sliders AI`), nothing
in it pressed, ticked or typed and every element's text empty.

On 2026-12-05, when the global `OpenHOI3` was made in parts (`mods.md`, section 6), every one of BlackICE's 37 pages
as Germany two hours on, and `inspector/combatreports`, `stats/statistics` and `inspector/oobreport` as Italy 72 hours
on, came out the same to the byte from the build before and the build after - but `engine/profiler`, whose times are
never two runs' the same. Run it over every page after touching the folder `lib/OpenHOI3.Lua/Global`.

On 2026-12-14, BlackICE's checkout (`userdir=`) with its new page `engine/choices`: 38 pages and no Lua error, the
page under Debug between Engine Fixes and Logs, 46 calls - its help, "3 of 4 choices are on.", and a ticked box and
a description for `ai_lends_no_units`, `lone_brigade_takes_no_place` and `no_exhaustion_to_neutrality`, an unticked
one for `sub_surprise_per_ship`, as the mod's `with` names them.

A colour a page pushes is printed `{Text 0.85 0.35 0.35 1}`, its pop `{/}`, and a greyed stretch `{greyed True}`.
On BlackICE's checkout (`userdir=`, with `OPENHOI3_WORKDIR` a folder whose `tfh\mod\BlackICE GitHub` is a junction to
it, so that the page's `require` reads the checkout too) the OOB Browser's tree, shut, two hours into 1936: the Soviet
Union's 94 units without a commander made six of its eight districts red, themselves leaderless; Italy's four roots
red; Japan's Daihon'ei the dim red of a formation with a commander and a gap below it; the United Kingdom and France
none. 39 pages, no Lua error.

## `enhancedstart`

`OpenHOI3.SaveCheck enhancedstart <install> [mod=NAME]` is a look at a new game under the fixes and choices taken after
BiceLib's: the rules, each of a mod's choices on or off (the two of them here were defines at first) and the
answers of the two, the land units whose own country's leader has another rank than
their level, the leaders still to come by the rank each comes at, the queued brigades with a historical model, and
every country's candidate events and manpower record written to a save and read back. On 2026-11-26, BlackICE: none at another rank, 377
to come at rank 2, 125 at 3 and 25 at 4, and 914 candidates in 80 countries the same after the load, 107 of 107; the
base game, faithful: four at another rank, all to come at rank 1, and no candidate after the load. Run it after
touching `CLeaders`, `CSaveEventCandidates`, the rules file's reader or a choice. **On 2026-12-14, the choices**: on
the install's copy of BlackICE, whose `defines.lua` still gave the four defines and whose rules file had no `with`,
every choice off, the AI lending and peace paying neutrality, and four lines `said:` - the loader's word that each
define is no longer read and which choice took its place; on BlackICE's checkout (`userdir=`), the four defines gone
and `with = { ai_lends_no_units lone_brigade_takes_no_place no_exhaustion_to_neutrality }`, the rules line ending
`with` those three, the three on and `sub_surprise_per_ship` off, the AI not lending, peace not paying, and nothing
said.

## `faction`

`OpenHOI3.SaveCheck faction <install> [actor] [recipient] [neutral]` is a look too: each faction of a new game with its
members, rules, progress - the start save's 115, 263 and 173 of 1172 - and victory conditions met, how many countries
each leader's join and invite rows are open to - none on 1 January 1936, every neutrality being too high - and then the
actor sending the recipient the faction row that applies, `neutral` setting the joiner's neutrality to nought, with the
install's Lua answering: on 2026-10-13 Hungary asked Germany and was taken in, Britain's invitation to Sweden scored 0
(`docs/mechanics/factions.md`). Run it after touching `CFactions`, `CFactionOffers` or `CFactionProgress`.

## `politics`

`OpenHOI3.SaveCheck politics <install> <start-date savegame> [examples] [laws=save]` sets a new game's government
and laws, the install's Lua having looked at every country's laws and its two days run, beside the start save country
by country: the ruling party, the government, who holds each post, the last election, national unity, dissent, the
laws, each party's organisation and popularity and the cabinet. On 2026-10-14 the ruling party, the government and
the last election 101 of 101, organisation 1010 of 1010, the posts 1009 of 1010, the laws 703 of 707 and national
unity 98 of 101; `laws=save` (the save's laws in place of the AI's) gives 707 and 99 - and since 2026-11-02, with the
engine's own new-game pass before the Lua's (`politics.md`, section 13), **the laws 707 of 707 and national unity 99
of 101** without it. Popularity and the cabinet
carry the drift's draw on a generator whose seeding is ours, so popularity is set beside the save to within five
points (`docs/mechanics/politics.md`, section 10). **Dissent and national unity are 101 of 101 since 2026-11-14**, a
new game's shares being set once its units are read, with the standing army's term, and the Lua's changes of law
run after the days (`production.md`, section 1; `politics.md`, section 12); dissent was 85 of 101 from 2026-11-02. On 2026-11-21 the posts are 1010 of 1010 too, the cabinet 863 of 1010 and popularity within five 903 of 1010. `seed=N` after the save plays the save's player on that seed and runs the first frame's AI pass, telling whose leadership shares it moved - Vichy's alone at the 1941 and 1943 starts with the original's 5 (`ministers.md`, section 1).
Run it after touching `Sim/Politics`, the history's government or
the Lua classes the politics script reaches.

## `foreignai`

`OpenHOI3.SaveCheck foreignai <install> [days]` is a look: a new game with nobody playing and every minister at work
(180 days with none given), telling every offer the foreign ministers make but trade, by kind and value, how each was
answered, the first sixty with the decisions taken, the pacts standing at the end and what of the Lua failed. On
2026-10-16, 180 days: nine influences, three alignments and ten licences, no NAP, guarantee or alliance, no Lua error
(2026-11-07, the seeding corrected: twelve influences, three alignments and fourteen licences - 26 under the old seeding) (2026-11-21: 25 influences offered and 15 taken, three alignments and five licences),
the countries aligning and influenced within days of the original's in the Ireland game's saves
(`docs/mechanics/foreignminister.md`, section 9). Run it after touching `Sim/Ai`, `Sim/Agreements` or the Lua classes the
foreign minister reaches.

## `aistrategy`

`OpenHOI3.SaveCheck aistrategy <install> <start-date savegame> [tag | explain=<tag>:<tag>] [examples]` makes a new game
as a player gets it and sets every country's AI strategy beside the save's `ai` block: the personality and each list -
`conquer_prov`, `defend_prov`, `threat`, `antagonize`, `befriend`, `protect`, `rival`, `vassal` - entry for entry, in
order and weight; given a tag, that country's lists both ways, and `explain=` the figures one country's terms of
another are made of. On 2026-10-16, against `Germany1936_01_01_00.hoi3`, **all eight lists and the personality agree
for all 78 countries with a strategy**, the save's other 23 blocks being empty (`docs/mechanics/aistrategy.md`,
section 13). Run it after touching `Sim/Ai`'s strategy classes, anything a term reads - casus belli, factions,
neighbours, the supply network's areas, a country's brigades - or the victory conditions.

## `theatres`

`OpenHOI3.SaveCheck theatres <install> <start-date savegame> [tag] [examples] [trace=TAG]` makes a new game as a player
gets it and sets every country's theatres beside the save's `area_theatre` blocks: each theatre's number, its fronts -
provinces in order, enemy, heat - its own provinces in order, its key province and headquarters; each headquarters
made, by name, place and brigade; and the next theatre number. Given a tag, that country's both ways; `trace=` tells
one country's making step by step. On 2026-10-17 **all 108 theatres of all 78 countries agree, and the next number,
312**; the new brigades 86 of 86 in name and strength, and since 2026-11-14, the Lua's changes of law run after the
two days, in experience and organisation too (`docs/mechanics/theatres.md`, section 13; `politics.md`, section 12). Run it after touching `Sim/Theatres`, the supply
network's areas, the front-worthy table or the unit names.

## `agents`

`OpenHOI3.SaveCheck agents <install> <start-date savegame> <later savegame> [tag] [examples]` makes a new game as a player
gets it, runs it to the later save's hour, and sets beside the save every theatre's order of battle (army groups,
armies, corps, divisions, fleets and air units under its headquarters) and plan - active, the three stances, the two
powers, the area of operations in order, the objectives and the aircraft wanted - and each country's fleets and air units;
given a tag, that country's fleets and air units both ways. With the start save given twice it is the first screen: on
2026-10-17 every theatre's army groups, armies, corps, divisions and fleets 106 of 106. `_01_01_00` to `_01_04_12`: **active, the
stances, the area and the objectives 106 of 106**, the ladder 87 to 99 of 106 by level, air units 99 of 101 countries,
fleets 95 of 101 - on 2026-11-02 the ladder 91 to 99, air units 96 and fleets 97, on 2026-11-09 the ladder 104 to 106 with the pick of divisions as the running game showed it and the AI's lending of units; what differs is the powers
(`docs/mechanics/agents.md`, section 14). **Since the third piece**, it also sets the plan's axis and embark
and debark beside the save, and every division and air unit of a country nobody plays: where it stands, whether a
division moved or is on its way and where it is bound, and an air unit's mission whole, and the land each country holds
of another; and it counts, each day, the land units left marked falling back with no way, which nothing would clear -
0 to 2 February - the axis 106 of 106, **777 of 908 divisions moving or staying as the save's and 298 of 542 bound for its
province** (2026-11-03, with the may-leave test, `moving.md` section 7.6; 774 and 275 before; 779 and 298 on 2026-11-07
with the seeding corrected), embark and debark 93 of 106, fleets 221 to the save's 222, **air units where the save has them 53 of 59 and
their missions 59 of 59**, Italy's three intercepts an hour before the save's - on 2026-11-21 884 of 908 divisions where the save has them, 905 moving or staying as its and 532 of 542 bound for its province, embark and debark 101 of 106, air units 58 of 59, fleets 221 to 222 (`docs/mechanics/moving.md`, section 21).
`player=TAG` plays another country than the later save's player - the Ireland game's saves have Germany run by the AI -
and `trace=TAG` writes each pass of that country's land block and attack: the split, every position's want, have,
standing and cap, each move and each halt with the step that posted it, and each attack's candidates, odds, bar and
why a candidate was refused - and each day where each of its fleets and air groups is, with its base, way, order, an
air group's wings and its lowest organisation, and its wars as they change, a war with an empty side among them; and
why each air group is or is not merged when the regrouping runs; with `tracedays=N`, the trace for the last N days only,
which a run of a year or more needs. `ready=TAG:TARGET,TARGET` says what the readiness for a prepared war counts on the
country's fronts facing each target at the save's hour - each front province, ours and the save's divisions in it - and
the front day by day for the last 45 days, the country's corps and its brigades' organisation against their ceiling
and the save's; `unit=NAME` writes that land unit hour by hour for the last eight days, with its ceiling, its
commander's bonus and the chain above it. On 2026-11-02, to the Ireland game's autosave of 1 July 1937, Japan holds all
six China front provinces and is ready, as the original's is (`docs/mechanics/moving.md`, section 21). Run it
after touching `Sim/Agents`, `Sim/Theatres` or anything a plan reads.

## `politicsai`

`OpenHOI3.SaveCheck politicsai <install> [days] [tag]` is a look: a new game with that country played (Germany for
sixty days by default) and every other country's politics minister at work, the hourly trading left out, telling each
law, minister and mobilisation they post and what of the Lua failed or read what is not built. On 2026-10-14 a hundred
and ten days changed 198 posts in 64 countries, where the original's changed 194 in 63 between the start save and one
of 20 April 1936, with no Lua error (2026-11-07, the seeding corrected: 204 ministers appointed and 39 laws changed) (2026-11-21: 220 appointed and 48 laws changed, 201 posts differing in 65 countries) (220 and 50 with the unit AI side by side) (`docs/mechanics/politics.md`, section 12). Run it after touching `CPoliticsAi` or
the Lua classes the politics script reaches.

## `espionage`

`OpenHOI3.SaveCheck espionage <install> <start-date savegame> [later savegame] [examples]` sets a new game's spies,
the install's Lua having given the relations and its two days run, beside the start save: the free spies, and in
every presence the level, the priority, the nine mission weights and the covert-ops points; given a later save, it
plays on to that save's hour and sets the player's country beside it. On 2026-10-14 every home level 101 of 101,
every priority, weight and point 10201 of 10201, **the levels abroad 10045 of 10100** (10052 on 2026-11-02, 10055 on 2026-11-07 with the seeding corrected) - each that differs a spy caught
on the two days by another roll, the original catching more: 33 to our 22 with the triggered modifier `neutrality`
built, 18 before it - and the free spies 100 of 101, Germany's for its history's laws - 101 of 101 since 2026-11-02, when the player's laws
came to be brought forward too - the levels abroad 10053 of 10100 on 2026-11-21 (`docs/mechanics/espionage.md`, section 14). Run it
after touching `Sim/Espionage`, the relations a new game gives or the espionage share.

## `espionageai`

`OpenHOI3.SaveCheck espionageai <install> [days] [tag] [save]` plays a new game with that country played (Germany for
110 days by default) and every other country's intelligence and politics ministers at work, the trading left out, and
tells how many ministers acted and what they posted, and what of the Lua failed or read what is not built; given a save
of the day it ends on, it sets every AI country's priority towards every country owning land beside it. On 2026-10-14,
to 21 April 1936 beside `Germany1936_04_20_03.hoi3`: all 77 AI countries owning land had acted, no Lua error, **5921 of
5929 priorities the save's** (5925 on 2026-11-07, the seeding corrected) - on 2026-11-21 all 78 had acted and 6067 of 6084 priorities are the save's, 16 of ours higher, SPA's among them (6065, 17 higher and 2 lower, with the unit AI side by side) (`docs/mechanics/espionage.md`, section 15). Run it after touching `CEspionageAi` or the Lua
classes the intelligence script reaches.

## `profile`

`OpenHOI3.SaveCheck profile <install> [days] [tag] [save=FILE] [orders] [hash] [without=FIX]` is a look at speed: a new game as the client makes it,
the install's Lua loaded and one country played (Germany for 30 days by default), run hour by hour with
`CGameState.Profile` set, so the tick times each of its steps; it tells an ordinary hour, an hour that turns a
day, the slowest hours - for one over a fifth of a second, the steps that made it - every step by its time, and the
decisions whose orders took longest (2026-12-03: `case_anton`'s 2.7 s on 7 July 1941, `docs/performance.md`,
section 2). Build it in Release for figures worth comparing. On
2026-10-13 a day took 0.43 s, an ordinary hour 15 ms - 11 of them the AI's trading in the install's Lua, run
side by side - and an hour that turns a day 90 ms. On 2026-11-16, 760 ms a day before each country traded once a day
at its hour and 530 to 570 after: an ordinary hour's median 22.6 ms to 14 ms, the trading 11.3 ms an hour to 2.5, an
hour that turns a day about 120 ms either way. On 2026-11-21, 547 ms a day, an ordinary hour's median 12.9 ms and an hour that turns a day 109 ms. `warm=DAYS` plays that many days before anything is measured, `inturn` runs the unit AI's countries in turn where they run side by side, to time the one beside the other, and the run tells the world it measured; `save=FILE` loads a saved game in the new one's place, `orders` counts every order by kind and country and a transfer by what was moved, `hash` writes the state's hash as the run ends - two builds that play the same end on one line - and the playthrough record's digest beside it (`record N characters, sha256 ...`: the record's block as a save writes it, which the hash leaves out; `performance.md`, section 25), and `without=FIX` plays an enhanced game without that fix; `enhanced` plays a game of folders with no rules file as an enhanced one, and `headless` takes both too, which is how a fix of the AI's is set beside the game without it (`headless.md`). On 2026-11-26, a BlackICE save of July 1939: 2.3 s a day, 180 transfers of wings a day until the fix `air_regroup_agrees` (`docs/performance.md`, section 2). On 2026-12-03, `5 SWE from=1941.6.22 warm=3`: about 1,070 ms a day before that day's round and about 900 after, the run's last hash the same (`docs/performance.md`, section 2). The original, at its fastest on the July 1941 save, plays an hour a frame,
35 ms, 0.84 s a day with no step at midnight; ours on that save, headless, 62 ms an hour (74 before). Run it after
anything that may have made the hour slower.

Since 2026-12-13 `profile` tells, under the hours, what the collector did a day over the days measured - allocated,
young, middle and full collections, time paused (`performance.md`, section 22.3): BlackICE's 1960 save 922 MB a day
before that day's work and 637 after.

Since 2026-12-10 `profile` and `headless` give back what the game's making or load let go of before the first hour,
and say on a line what that took and left (`CMemoryReturn`; `docs/performance.md`, section 12): the base game's 1942
save, 0.1 s, the collector's committed 411 MB to 217. The midnight hashes are the same with it and without: three days
from that save, and two from BlackICE's 1952 save.

Since 2026-12-13 `profile` waits for the distances by sea, measured side by side from the world's building on, before
the first hour, and says how long their measuring took and how long it waited (`docs/performance.md`, section 27): on
BlackICE's 1960 save 1.2 to 1.5 s beside the load, nothing waited.

Since 2026-12-13 `profile` also tells each hour's time by the clock hour it began at, in ms a day over the days
measured - where a minister's hour shows (`docs/performance.md`, section 29): BlackICE's 1960 save, hour 7 105 ms a day
before the tech minister's asking was kept and 73 to 85 after; the midnight's hour 23 about 660.

## `headless`

**`arcade`** (2026-12-21) makes the new game in the Arcade game mode, as the lobby's Game Mode row sets it before Play,
so that its two days before the first hour are run in it (`mechanics/supply.md`, section 19); the run's first line says
the mode, and with `load=` the switch is refused, a save keeping its own. `replayload` takes it too. That day, on the
base game: **a Normal game's 31 midnights to 1 February 1936 the build's before** (`headless <install> 1936.2.1 hash`,
this build and main's, every part of every line the same) - the mode's every test leaves a Normal game as it was;
`headless <install> 1936.4.1 hash arcade`, 91 days with nothing thrown, no Lua error and nothing below nought, its first
midnight already another game than the Normal one's; `headless <install> 1940.7.2 from=1939.9.1 arcade`, ten months of
the war the same way, beside the same run without the switch - Japan holds 28,296 supplies in July 1940 where the Normal
game's holds 29, its stockpile gone into the provinces across the sea; and **`replayload <install> arcade`: 31 of 31
days the same across 2 loads**, 2 of 2 crossings the start kept, 22 of 22 and 12 of 12 from the later recordings'
starts, each save holding `setgameplayoptions = { 2 1 }`. `reload` takes the switch too: `reload <install> 1936.1.20 24
arcade` gives 218 paths as loaded and 392 as entered, beside 275 and 426 for the same command without it, **none of
them supply's** - no usage, no units' demand, no pool - a loaded game keeping the usage its save holds
(`mechanics/supply.md`, section 19, *Ours*).

**Set beside the original's own Arcade game** the same day, and without a file of anybody's: `startfigures <install>
arcade`, at this page's end, is the check, and `mechanics/supply.md`, section 19, *Measured*, has the original's figures and how
its game is made - a new game of 1936 as Germany, the Game Mode Arcade, nothing ordered. **`firstdays`, `write
<install> new` and so every check that makes a new game beside a start save make it in the save's own mode**
(`CToolGameMode.OfSave`) and say which, and `firstdays` on an Arcade start save also sets each country's usage and
free transports beside the save's: on one made so, **the stockpile's supplies 78 of 78 and fuel 78 of 78**, the usage
of supplies, of fuel and of every other good 78 of 78, free transports 78 of 78, every other line agreeing as on a
Normal start - whose supplies are 61 of 78 on a start save of the same day's build. `write <install> new <such a
save> keys=convoy,escorts,usage,pool`: nothing of those keys missing, added or differing, the province blocks
differing in weather alone. **`load <install> <a save> 24 <a later save of the game>` sets every stockpile's supplies
and fuel beside the later save** (`CStockpileCheck`) and names the player's: Germany's the later save's to the
thousandth with its usage over two stretches of that game, four and seven days, and over a third of twenty its fuel
the save's and its supplies 0.010 over - what a load loses of an upgrade under way, the game played straight on in
`startfigures` having the original's figure. The other countries' differ as their AI's shares do, `load` running none
of it.

**`refining=BUILDING`** (`refining=oil_refinery`) prints on each month's first day a line for every country with crude oil
coming in or a level of that building: the month's daily averages of its IC, the levels, what it can refine, the crude oil
produced, bought and sold, what it refined, and the fuel made, used, bought and sold; then the crude oil and fuel held and
the days it had none. For setting a game with the choice `refinery_capacity` beside one without (`mechanics/ic.md`,
section 4.2). The fuel used is what left the stockpile in the capital
for the provinces and units, not what was burnt.

**`convoys=FILE`** writes a line a month, comma-separated, for every country that had a supply or resource convoy
(`CConvoyFigures`): its convoys and the own ones of them; transports and escorts on convoys, free, wanted, sunk and gained,
trade's with them; supplies and fuel landed across the sea and the four resources brought home; the days its convoys
stood for want of a way, for an end or a strait shut, or of ships; its land units in and out of the capital's block and how many
of them got under 800 of a thousand of their supplies, as the average of the month's days; the average way; the seas
marked. **`convoyorders=FILE`** gives orders about convoys as a player would, each line a day, a country and one of `own`,
`mark`, `automatic`, `end` and `list` with the kind and the two harbours (`CConvoyOrders` has the form),
and prints what became of each, a refused one with its reason; `avoid`, `never` and `clear` with a list of seas mark them.
**`convoyraids=FILE`**, with `convoys=`, writes each raid, one that sank nothing too: the day, whose convoy, its two harbours, the sea, the
ships sunk and there before, and the raider; **`convoywatch=PROVINCE,...`** writes every day of each supply convoy that ends in those harbours, beside the
first file with `.days.csv` after its name: its ships, those wanted, its way and what it landed. `twomachines` and `joinmachines` take `convoyorders=FILE` for the host's orders, `client=TAG` for the country the
client's player is given and `clientorders=FILE` for his; `joinmachines` takes `load=SAVE` too, and `drops=DATE`, a day before the one joined: the client is there from the start, gone on that day and back on the one joined, and what its player had made for his convoys is told before and after. All for `own_convoys` (`mechanics/ownconvoys.md`, section 10).

On 2027-01-01, a headless BlackICE game's save of 1 January 1941 played on to 1 May, `hash`, about two and a half minutes each
(how that game was played to its save - its start, its seed, its build - was not noted, nor for the other BlackICE saves of
1 January 1940, 1942 and 1944 the convoys' checks name; any BlackICE game nobody plays, saved at that day, asks the same of the engine, with other figures):
with the choice off and `convoys=` on, all 120 midnights the same in every part as the build of `main` it came from
(b233d87c4); with `with=own_convoys` and no own convoy, the same but for the rules' part (before the loads were held, `ownconvoys.md`, section 2, which
may move an automatic one too); with `convoyorders=`, a British own
convoy from Liverpool to Alexandria took the 18 ships of the one from Portsmouth and was filled to its 25 the same night, a
second to that harbour and a second out of that block were refused, the block's yield went home from Alexandria, and
two days after it was ended automatic had its own there again with 19; an Italian one to Benghazi was sunk from three to none while
Italy had none free, stood there empty and was filled again in April. In four months raids took two escorts at a time of the
British one's six, and it had them back only as ones came free: an attacked convoy gives none up. On its first day it
carried nothing, which is the harbours' doing and not its own: their room (`mechanics/convoys.md`, section 6) was below nought that
day, as it was two days before with the automatic one.

**Whether own convoys with a fixed number of ships lose more** (an own one could then be told how many to keep, which these runs
helped to take out again; `ownconvoys.md`, section 2): that game to 1 May with `seed=` 1, 2 and 3, each with no own convoy; with
one of Britain's from Liverpool to Alexandria keeping 25 and 6, and one of Italy's from Taranto to Benghazi keeping 3;
and with the automatic convoys to those two harbours marked own and given the same numbers. Transports sunk in the four months:

| | none | own ones made | the automatic ones marked |
| --- | --- | --- | --- |
| Britain's, all | 1199, 1417, 1072 | 1061, 1171, 927 | 1039, 1107, 1237 |
| of them on the way to Alexandria | 12, 6, 16 | 31, 27, 23 | 16, 15, 25 |
| escorts on that way | 2, 0, 0 | 54, 40, 38 | 48, 34, 38 |
| Italy's, all | 66, 75, 56 | 48, 59, 55 | 73, 82, 50 |
| of them on the way to Benghazi | 2, 2, 2 | 5, 10, 10 | 5, 10, 8 |

So a country loses no more for having one - what differs is less than the seeds' own spread - but **the convoy itself loses
more**, **and the cause is the number of ships it was told to keep**. Seed 2 again with `convoywatch=5586,5484`, the last two columns
Italy's, whose own convoy was left at "as needed" this time:

| to Alexandria; to Benghazi | automatic | own, 25 and 6 | automatic | own, as needed |
| --- | --- | --- | --- | --- |
| transports on it, and wanted | 18.2, 18.2 | 24.9, 18.0 | 0.7, 1.0 | 1.0, 1.0 |
| days sailed of 120 | 120 | 120 | 81 | 120 |
| supplies and fuel landed a day | 195 | 187 | 52 | 55 |
| raids fought, and those that sank nothing | 32, 26 | 49, 1 | 4, 2 | 9, 6 |
| transports sunk, and a raid | 6, 0.19 | 44, 0.90 | 2, 0.50 | 3, 0.33 |
| sunk for 1,000 transports a day at sea | 2.8 | 14.7 | 25 | 25 |
| sunk for 1,000 goods landed | 0.26 | 1.96 | 0.32 | 0.46 |

A raid meets a convoy's ships over a fifth of its way, rounded (`mechanics/navalmissions.md`, section 8): on 76 provinces 18
transports are one ship and 25 are two, and an escort is one more. One ship mostly came away with too little damage to count,
two or three hardly ever; without an escort the 25 lost 0.94 a raid as well. And the seven over what is wanted land nothing: what
is loaded at home is the stockpile's times `transports / wanted`, held to what the harbour lands. All the raiders were fleets.

**`checkkept`** (2026-12-10) works every answer the hour keeps to save work - a unit-AI pass's lift, war candidates,
front-worthy enemies and units' figures on a ground, the naval bases kept until the map moves - out again at every ask
and throws where the kept one differs (`CGameState.CheckKept`; `performance.md`, section 15). That day, `load=` with
`hash checkkept`: five days of the base game's 1942 save, five of BlackICE's 1952 save and two of its 1960 save, none
thrown and every midnight the build's before. It plays as fast as the code before the keeping. Since the same day it
also checks what a province made alone keeps, the officers' walk of lent units and the supply network's kept steps and
shortcuts (`performance.md`, section 16): the base game's 1942 save five days, BlackICE's 1952 save five and its 1960
save three, the peace's midnight among them, none thrown and every midnight the build's before. Since 2026-12-13 it
also sets the table of who is at war with whom beside the walk of the wars' sides (`performance.md`, section 22):
BlackICE's 1960 save to 1960.1.4, none thrown and the three midnights the build's before. It also makes the table of
who stands where again at each unit's removal and hand-over and sets it beside the one kept
(`performance.md`, section 26): BlackICE's 1960 save to 1960.1.4, the surrender of its second midnight among them, none
thrown and the midnights 1dbce234aba844e5, b8a92638b9e83af9 and 2bae4be0912ab496, the build's before.
And a game whose kept answers it checks measures its own distances by sea a row at a time and sets each beside the
map's table measured beside the load (`performance.md`, section 27): the same run, none thrown, the same midnights.
And every making of the supply network is made again from nothing beside it, set beside it in everything it gives
(`performance.md`, section 30): the same run, none thrown, the same midnights; and the 2026-12-08 game's 1960 save to
1960.1.3, the peace's midnight among them, none thrown and the midnights 9256e9b5a07224e7 and c89467d5da481190, the
build's before.
And what a tech minister's run keeps of whether it may research each technology is worked out again at every ask and
at the run's end (`performance.md`, section 29): the same run to 1960.1.4, none thrown, the same midnights.
After the work's last review (a refusal beside the ministers thrown after the join, the sea distances'
table made once, saves written whole beside their files): the same run to 1960.1.4, none thrown, the midnights
1dbce234aba844e5, b8a92638b9e83af9 and 2bae4be0912ab496; and `profile <install> 3 save=<1960 save> warm=1 hash` the
end hash and the record's digest (`393602E66B428443`) of the build before.

**A paused client's frames, with no client** (2026-12-24, after a drain of an empty queue was made to keep what a screen
was shown, `performance.md`, section 49): a scratch probe in `headless` and `twomachines`, not kept in the tree, sets
`CGameState.ScreensLook` as a client does and after every hour drains the queue four times, each time asking who stands where of
every unit and the supply network. On the build before the interface's work of that day and after it: the base game's September
and October 1939 (`from=1939.9.1`) and BlackICE's September, with orders given between the hours - a unit split, then one moved,
a spy mission, a covert mission - 61 of 61 and 30 of 30 midnights the same, and every look shown the same units in the same
order. The base game's September looked at and only drained: 30 of 30 the same, so the looking moves nothing. (Drained and not
drained, the midnights are others on either build: what an hour's AI posted then runs before the midnight is read.)
`twomachines ... tcp` with both sides looking: the base game 59 days, BlackICE 14, every midnight the same and the two saves
without a line apart. A machine that follows another is never drained by hand: its next hour throws.

**The declared interface's branch whole against the main it stands on** (`e871b924`), the base game with no mod: `headless <install>
1939.10.15 from=1939.9.1 hash`, 44 of 44 midnights the same; and September 1939 recorded by the older build (`record=`) and
played back by both (`replay=`), 30 of 30.

**`recordreplay`**, with `saves=FOLDER`, records the game beside its saves as the client records one
(`docs/replay.md`, section 10.2): a recording in the folder's `replays`, each save a mark in it and naming its place. With
`load=` it goes on from the place that save names, the save kept as the recording's start, so a long game saved and loaded
is **one run a stretch**, each a process of its own: a new game is written as its first save and the run ends, then
`headless <install> <next date> load=<last save> saves=FOLDER quarterly=PREFIX recordreplay`, and on. `compress` writes the
saves compressed. The last save's `replaysave ... hash` plays the whole chain back, to set beside the runs' own `hash`.
**BlackICE's `autoexec.lua` reads part of its scripts by a path of the working folder's, `tfh/mod/BlackICE GitHub/script`**,
which the tool makes the install: a long run on a copy of the mod wants `OPENHOI3_WORKDIR` set to a folder whose
`tfh/mod/BlackICE GitHub` is that copy, or files moved into the install as a stretch loads leave its AI without scripts - every
minister's function "there is no function", seen so. **On 2026-12-17**, BlackICE with its own set-up to 1945.1.1, 36
stretches: the Lua without an error, nothing thrown, below nought only Free France's money for 8 days twice; about 220 s a
quarter in 1942 to 1944; and played back whole in 3,663 s, **3,285 of 3,285 midnights the same** across 35 loads.

**`journal=TAG`** keeps the AI debugger's decision journal for that country, takes it each hour as the window does and
writes each day's records by kind - with `hash`, the journal's gate (`docs/aidebug.md`, section 5): on 2026-12-01 ten
days from 1 September 1939 with Germany's journal, without it and on main's build before it, the ten midnights the same;
with the rest of the land block journalled, the same again, and five days from 22 June 1941 with the Soviet Union's
journal and without, the five midnights the same; with the sealift and the invasions journalled, Britain's ten from 1
September 1939 as main's, and Japan's five from 7 December 1941 with its journal and without, the same.
**`journalarea=PROVINCE`**, with `journal=`, writes the sealift's records of the area that province heads as they are
written - need, have, want and target - which is how the fix `sealift_line_need` was set beside its absence on 2026-12-02:
`headless <install> 1939.9.21 from=1939.9.1 enhanced journal=GER journalarea=1439`, and again with
`without=sealift_line_need` - with the fix as corrected the same day and capped by what the area can be fed, East Prussia
holding 17, 14 and 16 divisions on the 4th, 6th and 8th, against 9, 5 and 7 without, ten pulled by the line by sea before
its harbours' 60 supplies a day were spoken for, and none released as surplus. A player's BlackICE save is followed the same way with `load <install> <save> HOURS trace=GER
"mod=BlackICE GitHub"` - without the mod the save loads on the base game and says nothing true; on the user's save of 1
November 1936, thirty days: every division bound for East Prussia given Braunsberg, seven landed, none released; the
trace's `sealift room` lines give East Prussia's harbours 81.900 a day there, with 10 to 32 supplies a day to spare,
so the cap does not bind. The
normal game's ten midnights the same as main's with the repair of ships in any port beside it, the enhanced game without
the fix the same as main's in every part but the rules', and the enhanced game's the same with the journal on and off
(`docs/enhanced.md`, *What is built*).

**`firstdays`** after ships were repaired in any port, not only at their base (2026-12-02, `upkeep.md`, section 4): the
same output as main's, every brigade's strength 3620 of 3620 and 172 of 172. On the user's BlackICE save of 3 September
1936 (Ireland), ten days: Japan's ships in port repaired or better 58 of 58 where none had been, Italy's 29 of 33,
England's 22 of 25, the Netherlands' 16 of 16; Spain's 0 of 8, its slider nought while BlackICE's script puts consumer
goods first against its dissent.

**The provinces cut off** (`mechanics/events.md`, section 8.2): a scratch program, not kept in the tree, gave an event to
each of the two on_actions in a BlackICE game of nobody's from the 1936 start, on 1 December 1942 with the Soviet
government gone from Moscow, and ran nine days. Moscow, 16 divisions, fired both on 2 and 9 December; Batumi, a port
with a depot of its own and `out_of_supply_days` at 0, fired as sieged alone on the same two days. Written and
loaded again, all 22 provinces with a count had it unchanged.

Then two wars with a mod's own files: a small mod over BlackICE whose `common/openhoi_on_actions.txt` lists an event for
the encircled and three for the sieged, by `openhoi_days_sieged`, the later two lowering the forts; nobody playing,
every country's Lua running, 45 days each, from BlackICE games of nobody's from the 1936 start (a scratch program, not kept in
the tree, which also worked out each province's siege for itself from who held the land beside it).

| | 1 July to 15 August 1941 | 1 November to 16 December 1942 |
| --- | --- | --- |
| encircled, fired | 171 times in 49 provinces | 169 times in 34 |
| sieged, fired | 15 times, the longest siege 9 days | 29 times, the longest 45 days |
| on another day than 1, 8, 15 and so on | 0 | 0 |
| the wrong event, THIS or FROM | 0 | 0 |
| days a province's count differed from the program's own | 0 | 1 |
| errors of the Lua | 0 | 0 |

The one difference is Al Jufra, which changed hands within the hour: its new holder's count begins the next day, as it is
meant to. Moscow, sieged on 10 November 1942, began again at day 1 on the 13th, because the Soviets held Noginsk beside it
from the 10th to the 12th; by 16 December its land fort was down from 10 to 3 by the events, and it had not fallen.

**`load_oob_openhoi`** (`mechanics/units.md`, *load_oob_openhoi*): three BlackICE games of nobody's from the 1936 start, played on
from 1 November 1942 to 15 January 1943 (a scratch program, not kept in the tree, that lists each day's new divisions). Two
had BlackICE's `events/Soviet_Events.txt` with the effect in the events that form Soviet units in Moscow in those months, the
third had it with `load_oob`. "Forts gone" sets Moscow's two kinds of fort to nought on 14 November; "forts lowered" lowers them by
weekly events of `openhoi_on_province_sieged`.

| | the effect, forts gone | the effect, forts lowered | `load_oob`, forts gone |
| --- | --- | --- | --- |
| divisions made in Moscow while it was sieged | 1, on the siege's first day | 0 | 39 |
| 27 November, three mechanised brigades | Kuybyshev | Kuybyshev | Moscow |
| 2 or 3 December, eleven artillery divisions | Kuybyshev | Kuybyshev | Moscow |
| Moscow falls | 28 November | 26 December | not by 15 January, 23 divisions in it |
| errors of the Lua | 0 | 0 | 0 |

The one on the first day is the count's: a province's siege is counted once a day, so an event of that day may still find it
at nought. In the two games in which Moscow fell, the 11th Guards Tank Brigade (the first alone), January's seven rocket artillery
and two cavalry divisions are not formed at all: BlackICE's decisions for them ask that the country holds Moscow.

**The fix `hostile_threat`** (2026-12-06, `mechanics/agents.md`, section 8.2): `headless <install> 1940.1.1 "mod=BlackICE
GitHub"`, and again with `without=hostile_threat`, each about 31 minutes, with a scratch log of every area made (not
kept in the tree): the second chance gave a front to 44 theatres without the fix and 18 with it, each of the 18
between countries that antagonise each other; the Lua without an error and nothing below nought in either. And `load`
on BlackICE saves of 31 January 1938 and 14 June 1941, two hours, the same log telling each German province near by one
reading of the threat and not the other: 36 and 43, beside Lithuania, Czechoslovakia, Switzerland, Sweden and Finland.

**A `load_oob` file's waiting units numbered block by block** (2026-12-10, `mechanics/units.md`, "A file of units as a
game runs"): `headless <install> 1939.4.1 load=<BlackICE's headless save of 1 January 1939> "mod=BlackICE GitHub"
saves=FOLDER quarterly=q`, three months in about a minute, on the build before and after, each save then read for unit
and brigade blocks written with the same `{ id type }` pair (a scratch script, not kept in the tree). Britain's and
America's events load `AI_CAG_buildup_39.txt` in January, twenty "2nd CAG"s each: before, the 40 air groups and their
40 wings stood under 4 numbers, twenty to a number - the save of 1 January 1939 had none; after, under 80, none shared.
The 1952 save of the same game holds 14 air numbers of 19 or 20 groups each and their wings' and 4 deployments', 634
blocks; the base game's 1942 save none, and none of the base game's files has a `unit_deployment`. Both load as they did:
`playthrough` on the 1952 save gives the same on the builds before and after, down to one difference in writing the
record again, in the `decision` table - which the base game's 1942 save shows too, and which is older than this: both
saves are from before `decision`'s `by`, and its rows come back the same (`playthrough`, "Table by table").

**`CConstruction:IsBuilding()` and `CCountry:GetCoreProvinces()`** (2026-12-06, `mechanics/lua.md`, section 4.8):
BlackICE's `GER.lua` calls both inside its own `pcall`s and writes the failure to `lua_output.txt`, so the run's own count
of Lua errors is 0 with or without them - **read that file, not the count**. It is written to the working folder, which
the tool makes the install's root, so a run on a stand-in install of junctions keeps it apart from any other run's. Three
days from 1 January 1936 and two from 1 September 1939 (`from=1939.9.1`), `"mod=BlackICE GitHub"`: on main's build the
shortfall builder failed at `IsBuilding` twice in the first and the trade weights at `GetCoreProvinces` 28 times in the
second; with the two built, neither failed, and in 1936 the builder queued six levels of rare materials, oil wells and
refineries. The Lua's errors 0 and nothing below nought in all four.

`OpenHOI3.SaveCheck headless <install> [until year or date] [savegame ...] [inspect=TAG]` is stage 2's run: a new game
with the install's Lua and nobody playing, run hour by hour to the year given (1948 by default) with nothing given by
hand. Twice a year it writes the great powers' figures and the world's, each day it looks for goods or manpower below
nought, as they happen it tells wars, surrenders, annexations and changes of faction, and at the end the time of
each year, the events and decisions, the Lua's errors and every key of script met that is not built (through
`CGameState.ScriptReport`, which only a tool sets); given saves of the same start it sets every country's goods,
manpower, officers, influence and technology beside each at its hour; `inspect=TAG` writes that country's hold on
its land each day, its land army on the first of each month, what its units and its enemies' on its land are doing
on the 1st, 11th and 21st - delayed, falling back, moving, fighting, the figures a save can be set beside - each
retreat as it begins with its whole way, and each land unit it loses, as it stood and with the calls that took it out
of the game (through `CGameState.UnitRemovedTrace`, which only a tool sets), and each move the AI posts for one of its
units in a battle, marked where it defends, with the step that posted it (`CGameState.AiTrace`, filtered). A run that throws stops and says on which hour. On 2026-10-16 it ran 1936 to 1948 in 44 minutes
in Release and found four things to mend (`docs/mechanics/headless.md`, section 4). **Since the same day the tech and
production ministers act in it** (`ministers.md`): each snapshot also writes every great power's research queue, its
two sets of shares and its units waiting, and its summed research progress, which is what to set beside a save's -
on 11 March 1936 the eight majors' are the Ireland game's to within a few levels. A run to 1937 takes about three
minutes. **No unit moves yet**: what it tests beyond the economy is everything else running unattended. Run it, in
Release, after a change that a long game could break - and, by the user's decision, a few years at a
time for now. **It records and replays** (`docs/replay.md`): `record=FILE` writes the AI's commands,
draws and unit numbers as the game runs, and `replay=FILE` plays a recording back in the AI's place, the rest of the
game running again at about a third of the time - **a recording holds only while the rules do not change**, so replay
one to trace a run further or to see a bug again, never to try a fix; `hash` writes the state's hash part by part each
midnight, which two runs of one game, or a recording and its replay, should agree on line for line. `inturn` runs the unit AI's countries in turn on the game's thread where they run side by side, which should come out the same hash for hash (`agents.md`, section 12); `firstlate` runs them in turn with Germany's pass as late as it can be - when another first waits for its orders, or last - which should come out the same again, and shows a pass reading anything but those orders of one still running. On 2026-12-03, with Germany's pass run beside the rest: 20 days from 22 June 1941 (`1941.7.12 from=1941.6.22`), 20 from 1 September 1939 and 31 from 1 January 1936, each side by side, `inturn` and `firstlate`, and BlackICE's first 14 days side by side and `firstlate` - every midnight the hash of the build before. `inturn` also runs the production and tech ministers' scripts in turn where they would run beside the unit pass (`ministers.md`, *Ours*), which a recorded game never does: so it is the check of that path too. On 2026-12-13, `load=` BlackICE's saves of the headless game of 2026-12-11, side by side and `inturn`: 1936 ten days, 1944 eight, 1955 six and 1960 six - **30 of 30 midnights the same**, every part of the hash, the Lua with no error (`performance.md`, section 28). The client does the
same with `--record=FILE`, `--replay=FILE` and `--hash`, a played game's player's orders recorded as they come through
`CSimulation.Post` - the one way into the game from outside, which a replay shuts - and played back by whoever played
it (`replay.md`, section 8).

**`saves=FOLDER` keeps the game as the client saves it**: at the start and on each 1 January, `<year>.hoi3`, the time
it takes left out of the year's. With `quarterly=PREFIX` beside it the saves are made at the start and on the first day
of each quarter instead, `<prefix>_<year>_<month>.hoi3`, names of their own in a folder that holds other saves.
`savedates=DATE,DATE,...` saves on those days besides, `<prefix>_<year>_<month>_<day>.hoi3` - the day before a war or an
offensive, for a later run to start from. On
2026-12-02 `headless <install> 1941.1.1 mod="BlackICE GitHub" saves=<the mod's enhanced saves folder>
quarterly=pr5_observer`, on the Wiki's branch before it landed, gave 21 saves, 29 MB growing to 62 MB, the run
2,081 s with no error of the Lua's.

**The AI's odds over a war.** The fix `ai_odds_as_battle` on a BlackICE game of nobody's, played from the 1936 start by
this engine and saved each quarter: its save of 1 July 1939 run on with `watch=GER,FRA` and `quarterly=`, and again with
`without=ai_odds_as_battle`. *Without*, to 1 April 1940 the Axis lost 718,917 men in France against 239,013 and the Allies
144,440 in Germany against 18,068; the Low Countries were invaded on 1 May, France surrendered on 9 July. *With*, the
hopeless assaults stopped, but Sarreguemines was left to two divisions and then one (the choice
`sealift_line_need` counted divisions waiting overseas in its line, `moving.md`, 7.3, since mended), stormed on 2 November; France surrendered on 1 April and the Low Countries were never invaded, to 2
October. So four runs more with the fix, to 1 June 1940, each from one save with and `without=sealift_line_need`:

| from | with the choice | without it |
| --- | --- | --- |
| 31 August 1939 | one province lost from October, the rest held; the Low Countries invaded 1 May | nothing lost before 30 May; the Low Countries invaded 1 May |
| 1 October 1939 | broken in November; France surrendered 26 March, the Low Countries at peace | nothing lost; the Low Countries invaded 1 May |

In the two from August the land fighting between Germany and France ended by 11 October, 11,387 and 11,446 Germans lost
against 23,534 and 22,931 French, and there was none until May. From the save of 1 April 1941 to 2 January 1942 the
Soviet Union's war went much the same: 2,331 provinces held on 1 January 1942 with the fix, 2,308 without. One run of each,
so a week or a few provinces between two says nothing; and a game loaded parts from the one that wrote the save within a day
(`docs/enhanced.md`, what a load loses), so set only runs from one save beside each other.

*With both mended* - nobody bound for the largest area counted at its line - three games to 2 October 1940:

| from | France's land until May | the Low Countries invaded | France surrendered |
| --- | --- | --- | --- |
| 1 July 1939 | all held | 3 May | 12 July |
| 31 August 1939 | all held | 1 May | 10 July |
| 1 October 1939 | all held | 2 May | 3 September |

The game from 31 August run on `without=sealift_line_need` gives 1 May and 21 July. In October 1939 Sarreguemines' line then
counts 5 with 5 standing on 1 November, where it had counted 7 with 2. From 21 June 1941 the Soviet Union holds 2,227
provinces on 1 January 1942. A week of the 1 October save gives the same hash at each of 7 midnights with `inturn`.

Those three still had Germany storm Sarreguemines from May, 107,775 men of both sides lost there in the worst: the fix as
first built added a unit's terms up and only held the sum at a hundredth. *With the terms multiplied* (`moving.md`, 11.4),
the same three saves to 2 October 1940:

| from | the winter | the Low Countries invaded | men lost at Sarreguemines, both sides | France surrendered |
| --- | --- | --- | --- | --- |
| 1 July 1939 | all held | 1 May | 1,507 (7,349 before) | 6 August |
| 31 August 1939 | Colmar lost on 5 October (the worklist's loose end) | never | none | 3 March |
| 1 October 1939 | all held | 1 May | 1,730 (107,775 before) | 10 August |

The Soviet Union holds 2,309 provinces on 1 January 1942. The same hashes: 7 of 7 midnights of BlackICE with `inturn`, 7 of 7
`without=ai_odds_as_battle` beside the build before, 14 of 14 of the base game from 1 September 1939 beside it.

*With BlackICE's quiet fronts* (`moving.md`, 11.7), the same three saves to 2 October 1940, `userdir=` naming the mod's
working copy. No land battle in a barred province while its front was quiet, and all of France held until late May:

| from | the Low Countries invaded | first battle in the Maginot Line | Paris fell | France surrendered |
| --- | --- | --- | --- | --- |
| 1 July 1939 | 2 May | 11 June, Metz, after Verdun on 7 June | 9 July | 12 July |
| 31 August 1939 | 3 May | 3 July, Schirmeck, the day Paris fell | 3 July | 1 August |
| 1 October 1939 | 2 May | 26 June, Metz, after Verdun on 17 June | 7 August | 10 August |

41 to 59 divisions stood in the line's eleven provinces from October to April, so BlackICE's ten is a line stripped to
under a quarter. The game from 21 June 1941 is the same as without the file, whose dates are past. Hashes: 8 of 8 midnights
from 31 August 1939 the same with `inturn`, and other than without the file; without it 7 of 7 the build before's; the base
game 14 of 14.

*With a limit of 4 on Germany's side* (`max_divisions`, `moving.md`, 11.7), the same three saves to 2 October 1940:

| from | Germany's divisions in the Westwall's regions on 1 April 1940 | Verdun fell | first battle in the Maginot Line after it | Paris fell | France surrendered |
| --- | --- | --- | --- | --- | --- |
| 1 July 1939 | 42 | 12 June, no battle | 23 June, Schirmeck | 12 July | 14 July |
| 31 August 1939 | 38 | 6 June | 9 June, Metz | 1 July | 6 July |
| 1 October 1939 | 42 | 27 June | 28 June, Metz | 27 July | 28 July |

The regions held 73 to 82 without the limit. The divisions freed stand in the provinces behind (Mannheim, Stuttgart, Balingen,
the Ruhr). No battle on the line while it was quiet, no error of the Lua's. **Whether the thinner line holds** was tried from
31 August 1939 to 2 April 1940 with the Westwall's own entry taken out of the file and `without=ai_odds_as_battle`, so that
France attacks: with the limit and without it 38 and 41 battles were fought in the line, and on the last day Germany held
every province of it in both. In battle the limit is lifted, and 73 divisions stood there with it, 87 without. One game each.
Hashes: 7 of 7 midnights the same with `inturn`; with the file but no limit in it 14 of 14 the build before's; the base
game 14 of 14.

*With BlackICE's prepared fronts* (`moving.md`, 11.8), the games above played on from July, August and October 1939, with the
file and without it, no error of the Lua's in any: on the eve of the war there 9 to 19 divisions on the Danish border, 29 to 63
on that with the Low Countries, 30 to 57 of France's in the north and 41 to 9 on the Italian border. **An enemy at home**: eight
English divisions put ashore in Mecklenburg on 8 April 1940, 27 German ones were near after ten days while the least figures
held, and the port was not retaken; with them let go 47, and the landing was gone by the 28th.

*Yugoslavia*, from three BlackICE games' 1 January 1941 to 21 June - the first two with Hungary and Romania in the Axis and at
peace, the third with both at war beside Germany. The day of Germany's declaration and of the surrender:

| the entry | the first | the second | the third |
| --- | --- | --- | --- |
| none | 2 April, 31 May | 26 March, 23 May | 10 March, 5 April |
| at least 30, the country not closed to Germany's divisions | 5 March, 28 April | 11 March, 18 May | 19 June, not by the 20th |
| the same, closed | 5 March, 28 April | 11 March, 18 May | 15 April, 29 April |
| at least 40, `from_allies`, closed | 4 March, 25 April | 3 March, 2 May | 13 March, 31 March |
| the same, the land of members at peace open | 5 March, 9 April | 2 March, 13 April | 11 March, 1 April |

In the third game 30 divisions stood in Hungary and Romania on 1 March with `from_allies`, none without. Unclosed, German
divisions on their way through Yugoslavia kept the war from being declared for three months. Closed, none stood there on any of
19 days looked at before the war, and what still held it back was Germany's diplomat on his way there, over military access.
With the borders of the two members at peace counted as well, the first game's war came on 1 April: the agents line up in no such land.
**With that land opened** (`CHostLands`) 33 German divisions stood in Hungary and Romania on 1 March in each of the first two, where
none and one had, and the war took 35 and 42 days for 52 and 60; the third, whose members were at war already, plays by the rule it had.
At first 14 divisions, five of them armoured, were lent to Hungary in the second game and 14 to Slovakia on their way there, and were out of the
war: that game was begun before BlackICE chose `ai_lends_no_units`, and a save keeps its game's choices. One bound for a host's land is no longer lent.

*Barbarossa*, the same three games played on from 5 April 1941 to 2 August, with an entry of BlackICE's of at least 80 against the
Soviet Union from 1 May, `from_allies`, once the Axis holds Belgrade, and Germany calling its allies into its war from that day on.
German divisions on the Soviet border, on 1 June and on 20 June:

| the build | the first | the second | the third |
| --- | --- | --- | --- |
| without the entry and the calls | 41, 113 | 21, 30 | 7, 52 |
| with them | 39, 78 | 23, 59 | 16, 21 |
| the least kept to a country's own cores and continent, allies' areas with the theatre that takes them | 65, 107 | 62, 83 | 19, 36 |

Four things kept the 80 away: Greek troops in annexed Yugoslavia counted as an enemy at home, Manchuria's border took a share, Hungary's
and Romania's areas were the Balkan theatre's, and what they call for was halved away (`moving.md`, 11.8). In the third game Germany has
some 220 divisions and is short in every theatre. By 1 August the Soviet Union had lost 147, 106 and 97 provinces, 165, 78 and
139 without: no clear gain. **In Yugoslavia** the third of the four showed as divisions in Romania that did not attack: from a game's 27 February 1941
none of 20 there on the fourth day of the war, and none before that; with it 7 of 15 on the first night.

*Own divisions alone*, those entries at 40 for Yugoslavia from January and 120 for the Soviet Union, three games of early 1941 played on to 23 June 1941,
with `count_allies` and without (`moving.md`, 11.8):

| | the first | the second | the third |
| --- | --- | --- | --- |
| Yugoslavia surrenders, with `count_allies` | 28 March | 4 May | 18 April |
| without | 28 March | 2 May | 24 April |
| German divisions on the Soviet border on 20 June, with | 134 | 80 | 118 |
| without | 139 | 58 | 133 |

The rule works only while the theatre is at war, so in the campaign against Yugoslavia; the Soviet border in June shows what came of
that, no clear gain or loss. With `count_allies` four days from 25 March play as on the build before the key, by the hash, in the second
and the third.

**`load=FILE` plays the game of a save on**, nobody playing, where a new game would be made: a headless run's own
save of an earlier day taken further, by whatever rules the build has now. The save of its first day is the file
itself and is not written again; `from=` beside it is refused. On 2026-12-02 the 1 January 1941 save of a BlackICE
game run from 1936 with `saves=` and `quarterly=main_observer` was played on to 1 January 1942 with the same two
switches: loaded in 15 s, the year run in 787 s where 1940 took 584 s in the run that wrote it, no error of the Lua's
and nothing below nought, four more saves of 62 MB to 70 MB. The loaded game told 70 countries holding their capital,
11 wars and 986 trade routes as the first run's look of that day had, and an IC of 4,632 where that look had 4,719
and 5,711 units where it had 5,697 - **not looked into**.

**An invasion an event loads, followed through the quarterly saves** (2026-12-03, `mechanics/units.md`, "A file of units
as a game runs"): the same run to 1940.7.1 with `quarterly=fix`. Germany took `GER_landing_norway` on 10 April 1940, and
on 1 July none of the 24 units it puts aboard stood at sea: they had come ashore - the Wiki's pages of the save
(`wiki`) give 196. Infanterie-Division raised at Drammen on the 10th and destroyed there in battle on the 29th, and
9. Sturm-marine Gruppe's landing battle at Kristiansand fought from the 10th and won - and one, 8. Sturm-marine Gruppe, which the file puts in another
sea than its single transport's, fought a landing at Oslo from the sea and left the game at sea on the 15th. The
user's observer game of 2 December on the build before had 16 of them standing at sea with no fleet on 1 July 1940 and
to the end. No land unit of Germany's stood at sea unboarded; four Japanese did, from before the event - BlackICE's
Dutch East Indies landing, which fires on a war with Britain and lands on a Netherlands at peace, halting them where
the file put them (`mechanics/transport.md`, section 5).

**The enhanced fix `stranded_at_sea`** (2026-12-03, `enhanced.md`): `load <install> pr6_observer_1941_01.hoi3 30
battles=FILE watch=10520,10521,10522,10525,11244,11946 "mod=BlackICE GitHub"` on the user's save of 1 January 1941,
which holds 16 German units of Weserübung and three Japanese of the Dutch landing standing in those seas with no fleet:
after thirty hours 10521, 10522 and 11244 hold nothing, and 10520, 10525 and 11946 only fleets and one division of the
Oslo fleet's, the first day's pass having taken the rest out. Their Finest Hour's normal game, `headless <install>
1936.1.11 hash`, gave the same ten midnights as main's; its enhanced game with `without=stranded_at_sea`, the same in
every part but the rules'.

**The enhanced fixes `land_cold_from_threshold` and `land_heat_by_degrees`** (2026-12-07, `mechanics/landcombat.md`,
section 4): `headless <install> 1936.1.31 enhanced hash` on main's build, and on the fixes' build with
`without=land_cold_from_threshold without=land_heat_by_degrees` and without it. Without the two, 30 of 30 midnights
main's in every part but the rules'; with them the hash parts from 17 January in the units and the generator. The Lua
with no error in any of the three.

**The enhanced fix `oob_block_numbers`** (2026-12-12, `mechanics/units.md`, "A file of units as a game runs"):
`headless <install> 1943.1.8 hash load=<BlackICE's headless save of 1 January 1943> "mod=BlackICE GitHub"` on main's
build, and on the fix's build with `without=oob_block_numbers` and without it - an event of the save's first day
loads `AI_CAG_buildup_43`, a file of one block twenty times over. Without the fix, 7 of 7 midnights main's in every
part but the rules'; with it the first midnight main's and the six after differing in the countries, the units and
the theatres. And the normal game, which has no fix: Their Finest Hour's `headless <install> 1936.3.1 hash`, 59 of 59
midnights main's. **A hash of a mod's game is of the mod's files as they stood**: the same save on main's build gave
other hashes a day apart, the install's copy of BlackICE having been written anew between - set two builds beside
each other in one sitting.

**`player=TAG` plays the game as a country** (`headless.md`, section 6): the AI plays it in a person's
place - the script's `ai = no` holds for it, its foreign minister puts a person's decisions to the Lua, its events are
answered at once by the AI, each open once at a time as a person's - so a mod that sets itself up by a person's
decision is set up. With no `player=` the mod's `common/openhoi_headless.txt` names the country; `player=none` plays
with nobody whatever it says. `answer=EVENT:OPTION`, as often as wanted, answers that event of the country's with that
option, by name or by its place from 1, where the AI's choice is not wanted. The run says `played as OMG by the AI` as
it starts, and lists the country's answers among the decisions taken. **On 2026-12-03, BlackICE to 1 January 1937**
(`headless <install> 1937.1.1 "mod=BlackICE GitHub" player=OMG saves=...`, 291 s, no error of the Lua's): `OMG takes
Black_ICE` at 15h on the first day, `OMG answers event 48957 'Normal'` at 16h, then 50179-50181 Normal, 50163 Easy
Soviets (Very Easy by another roll), 50165 Hard Allies, 50166 Hard Germany, 50168 Hard Italy, 50169 Hard Japan, 50178
Hard China; the 1937 save holds the global flags `blackICE`, `BINormalAI` and `BICE_36`, `NORMAL_PLAYER` on `OMG`,
`HARD_AI_GER` on Germany, `HARD_AI` on Britain, Italy, the United States, Japan and China, `EASY_AI` on the Soviet Union,
`NORMAL_AI_MINOR` on the minors, the United States' five unlocks and its heavy industry at level 1, the Soviet T-34 and
four more, Germany's Tiger and three more, Britain's four - none of which the game with nobody playing has. `OMG`'s
hourly decisions are the same, 3,927 against 3,929; by name it takes `Black_ICE` and the player's versions of eight
(`docs/blackice.md`, *A game nobody plays*). On 1 January 1937, with the set-up against without (the run without the
same, figure for figure, as the 1948 run of 2026-12-02 before this change):

| | IC | manpower | leadership | technology levels |
| --- | --- | --- | --- | --- |
| Germany | 373 / 317 | 3678 / 3503 | 69.7 / 60.7 | 836 / 803 |
| Britain | 289 / 223 | 1112 / 1008 | 65.4 / 57.0 | 883 / 840 |
| France | 254 / 264 | 2217 / 2228 | 51.8 / 42.9 | 679 / 684 |
| Italy | 161 / 136 | 5315 / 5234 | 63.6 / 50.2 | 688 / 642 |
| the Soviet Union | 365 / 344 | 5765 / 5710 | 65.3 / 59.2 | 547 / 527 |
| the United States | 682 / 169 | 5712 / 5414 | 102.7 / 90.5 | 952 / 927 |
| Japan | 189 / 165 | 1469 / 1466 | 58.7 / 52.5 | 888 / 836 |
| China | 121 / 105 | 1318 / 1378 | 45.9 / 37.8 | 230 / 198 |
| the world | 4342 / 3455 | | | |

`player=GER`, the same year: `GER takes Black_ICE` at 16h, 48957 Normal, the same figures within a few per cent
(Germany 371 IC, the United States 668), and Germany taking its player-only decisions - `Kriegsmarine_creation_decision`,
`Luftwaffe_Creation_decision`, `SS_starting`, `Bismarck_decision`, `Tirpitz_decision`, `money_printing_decision` and the
resource trades - in place of the AI's. **The base game**, `headless <install> 1936.4.1 hash monthly`, with
`player=none` and with `player=GER`: the same decisions; the hash parts first on 2 January in `units` alone, and that
from the one rule that reads the stand-in in an AI country's day, an AI's threat weighting of a militarist
(`CStrategyThreats`) - with that rule left as for nobody the two games are the same at the three midnights looked at; by 1
April Italy 87 units to 90, China 51 IC to 45, every other great power's IC, manpower and technology the same.

**The set-up as a list** (`headless.md`, section 6): the mod's `common/openhoi_headless.txt` holds, beside
`player`, `decisions = { ... }`, taken by the stand-in before the first hour in that order, and `answers = { EVENT =
OPTION ... }`; **`setup=FILE`** reads a file of that form from anywhere in place of the mod's; `decision=NAME`, as often
as wanted, replaces the file's list (`decision=none`: none), and `answer=` the file's answer to that event. A listed
decision that may not be taken is told (`set-up: NAME: its potential does not hold for BOL; not taken`), and an answer
naming no event or option is warned of. The run says `played as BOL by the AI in a person's place, by bice-setup.txt;
to take Black_ICE; its events 48957 answered 'Normal', ...` and `set up: BOL took Black_ICE of Black_ICE, at the start`.
`load=` with a set-up plays the save on as the stand-in's and takes no decision again. **On 2026-12-03, BlackICE for
three days** (`headless <install> 1936.1.4 "mod=BlackICE GitHub" setup=bice-setup.txt`, 5.8 s for the days, no error of
the Lua's), the file Bolivia in the chair, `Black_ICE` listed and Normal for 48957 and every per-side follow-up:

    1936.1.1 0h: BOL takes Black_ICE
    1936.1.1 0h: BOL answers event 48957 'Normal'
    1936.1.1 0h: BOL answers event 50179 'Normal'
    1936.1.1 0h: BOL answers event 50180 'Normal'
    1936.1.1 0h: BOL answers event 50181 'Normal'
    1936.1.1 0h: BOL answers event 50163 'Normal Soviets'
    1936.1.1 0h: BOL answers event 50165 'Normal Allies'
    1936.1.1 0h: BOL answers event 50166 'Normal Germany'
    1936.1.1 0h: BOL answers event 50168 'Normal Italy'
    1936.1.1 0h: BOL answers event 50169 'Normal Japan'
    1936.1.1 0h: BOL answers event 50178 'Normal China'

then from 16h its other decisions by `ai_will_do` and its other events by the AI. With `saves=`, the save of the start
holds `blackICE` and `BINormalAI`, `NORMAL_PLAYER` on Bolivia, `NORMAL_AI_GER`, `NORMAL_AI_SOV`, `NORMAL_AI` and
`NORMAL_AI_MINOR` on the others and no `HARD_AI` or `EASY_AI`; that save played on a day with `load=` and the same
file, played as Bolivia, its events answered, `Black_ICE` not taken again. `reload <install> 1936.1.3 2 "mod=BlackICE
GitHub" setup=bice-setup.txt`: the set-up taken in the first game, the stand-in given to both, 1,349 paths as loaded and
1,822 as entered, 36 of 48 tables row for row - not set beside a run without the set-up.

**The answers in place before the two days** (2026-12-04, `headless.md`, section 6): the tool gave a new game its
answers only once `LoadStart` had run the two days before the first hour, and its line `played as ... its events ...
answered` read the set-up's list; now they are given to `LoadStart` (and to the save loader) beside the stand-in, and
the line reads what the game holds. `MapLoadingTests` fires a stand-in's event within the days and finds it answered
as told, and by the AI's roll with no answer given. Before and after, Their Finest Hour's `headless <install> 1938
hash` with nobody playing gave **730 of 730 midnights the same**, and `headless <install> 1936.1.11 player=GER
answer=1101:2 answer=99999:1 hash` the same 10 of 10, 99999 warned of as answering no event - none of Germany's events
fires in its first days. BlackICE's set-up was not run again: its ten listed events are all fired by `Black_ICE`,
taken after the days.

**BlackICE set up, to 1950** (2026-12-04, on this branch's build of that day): `headless <install> 1950 "mod=BlackICE
GitHub" setup=bice-setup.txt saves=<folder>`, the file the mod's set-up list as above - Bolivia in the chair,
`Black_ICE` taken, Normal for 48957 and every per-side follow-up. 1 January 1936 to 1 January 1950 in 12,215.5 s, from
237 s for 1936 to 1,394 s for 1949, a save each 1 January: **the Lua's errors 0** at every year's end and "the Lua: 0
errors in all" at the run's; 4,022 to 4,897 events fired and 6,918 to 7,849 decisions taken a year. The United States in
the run's table of the great powers: 2,894 IC on 1 January 1940, 3,799 on 1 January 1942, 3,528 on 1 January 1943 and
4,128 on 1 January 1950.

**Two builds set beside each other with `hash`**: on 2026-12-01, for the named unit types put in one place
(`mechanics/units.md`, section 10), `headless <install> 1940.1.1 from=1939.9.1 hash` gave the same 122 midnights before
and after - Poland's fall and the Winter War's start in them - and `headless <install> 1936.2.10 hash
mod="BlackICE GitHub"` the same 40. The same two again the same day, after the unit files' keys and the chains of a
plan's wants (sections 10.1 and 10.2): the same 122 and the same 40, BlackICE's being an enhanced game with nothing
declared. Nobody plays in a headless run, so the played country's wants are not in it. On 2026-12-02, for the
province's `strategic_resource_efficiency` added to its resource's efficiency (`mechanics/modifiers.md`, section 6),
`headless <install> 1936.2.10 hash` and the same with `mod="BlackICE GitHub"` gave the same 40 midnights each before
and after - as they must, no province holding the kind unless a player's covert operation gives it.

**Land in no area between two enemies** (2026-12-14, `mechanics/war.md`, section 11; a contributor's, built on its branch for
every game, then as a fix, and landed as the enhanced mode's choice `stranded_land_blocks`, below - so
the runs of this paragraph and the next two had it on in every game, a faithful one too, and every run of these four
paragraphs is its contributor's), on main's build and the branch's: `headless <install> <ten days on>
from=<start> hash` from each of the eight bookmarks - 1936.1.1, 1938.9.1, 1939.9.1, 1940.5.10, 1941.6.22,
1941.12.11, 1943.2.1 and 1944.6.20 - gave the same 10 midnights each, every part of the hash, so the start saves'
controllers the rule gives (the 15 provinces of section 11, every one of them a single enemy's) are as they were; the original's start saves were not at hand for `write <install> new
<start save>` itself. BlackICE's game of the end of the war, `headless <install> 1944.1.3 load=<its 1944 save>
"mod=BlackICE GitHub" userdir=<a folder naming that checkout> inspect=RSI hash`: Ghat (5579) the Italian Social
Republic's on main's build, France's at the first hour on the branch's, the Republic holding 125 provinces where 126;
the hash parts from the first midnight in the provinces, the diplomacy and the units, the generator the same. With
the blocks of the same day (land in no area joined to a friend's), the eight starts gave the same 10 midnights each
again, and a probe naming each province handed over, taken out after, gave on that 1944 save Ghat and **nine Soviet
provinces by the White Sea - Kharlovka, Chalmny Varre, Iokanga, Lebyazhe, Kanevka, Ponoy, Olenitsa, Onega and
Sosnovka - to Finland at the first hour, one block**, the provinces part of the hash moving again and nothing else;
the runs' times were main's within their noise, 5.1 to 9.7 s for each start's ten days on both. And
its 1956 save, `headless <install> 1956.1.4 load=<its 1956 save> ... inspect=RSI tell=RSI hash`, where Ghat is the
Republic's one province: on main's build it holds Ghat and capitulates to nobody; on the branch's Ghat goes at the
first hour, the Republic's surrender progress is 1000, it capitulates to Britain at the first midnight and is at war
with nobody from the next hour, BlackICE's events then taking it into the Allies - the same three midnights with
the blocks and without. The load's warnings are the same
count on both builds in every run - BlackICE's 33,316, the 20 printed texts of its localisation with no English; the
base game's 165 to 186 by the start, the install's own province bitmap colours and localisation header rows.

**The blocks once a week** (2026-12-15, after main's rebase onto PR #19's work): the eight starts, as above, on main's
build and the weekly rule's, 80 of 80 midnights the same. The 1944 save, two days: the weekly rule's hashes those of
the walk made every hour, midnight for midnight - its first day's hour 1 is the week's - and Ghat France's in both;
main's differs from the first midnight, Ghat the Republic's. The 1956 save, three days: the Republic capitulates at
the first midnight as before. **What the walk cost**, `profile <install> 7 save=<the 1956 save> userdir=<...> "mod=BlackICE
GitHub"`, seven days as Germany: the step `CStrandedLand.Run and CProvinceModifiers.RebuildMoved` 2.47 ms an hour on
main's build, 1.09 with the walk made every hour, 1.04 once a week - most of it the moved buildings' making and the
supply network's refresh, and main's game a different one from the first hour, the Republic not capitulating; of it,
on the probe that walks every hour (the rule's test of the hour, `CAgentWeek.IsWeeklyHour` since, answering yes, reversed after; the rebuilt library byte for byte the
one profiled), **the walk 16 ms in 7 days, 112 provinces an hour, 2.3 ms a game day**; once a week 3 ms in its one
hour and the original's look every other hour 2 ms, 0.7 ms a day together. The day: 6,519 ms on main, 5,046 with the
walk every hour, 5,091 once a week, 5,062 on the probe - the spread the game's own. The profile's two parts are
`the stranded blocks walked` and `the stranded land looked at alone`.

**The anchors** (2026-12-15, after a review: a neutral's ground keeps no block, and a block goes only to an enemy
whose land beside it is anchored): the eight starts on main's build and this one, 80 of 80 midnights the same; the
1944 save's two days and the 1956 save's three hash as the week's rule before the anchors at every midnight - Ghat
France's at the week's hour, the White Sea's nine Finland's with it, the Republic capitulating at the 1956 save's first
midnight; so the anchors changed no answer there, Britain's and France's land round Ghat anchored enough to take it. The
profile of the 1956 save: the week's walk with its anchors 3 ms in 112 runs, as without them, the step 0.89 ms an hour,
4,526 ms a day.

**As an enhanced fix**, which it was on its branch for a day (2026-12-15; `mechanics/war.md`, section
11; `enhanced.md`) - on unless gone without, so "with the fix" below is the choice named and
`without=stranded_land_blocks` the choice left unnamed - main's build (`c21e6265`) and the fix's set side by side in one sitting. **A faithful game**: the
eight starts, `headless <install> <ten days on> from=<start> hash`, 80 of 80 midnights the same, every part of the hash.
**The base game enhanced**, `headless <install> 1936.2.1 enhanced hash`: the fix's with the fix 31 of 31 midnights main's
whole - no land is handed over by the blocks in that month, five weekly hours among it - and with
`without=stranded_land_blocks` 31 of 31 the same in every part but the rules'. **BlackICE's 1956 save** of that game,
enhanced, its rules naming none of the fixes it goes without (`headless <install> 1956.1.4 load=<its 1956 save>
userdir=<a copy of that game's player's folder> "mod=BlackICE GitHub" inspect=RSI tell=RSI hash`): with the fix Ghat
goes at the first hour, the Republic's surrender progress 1000, it capitulates to Britain at the first midnight and is
at war with nobody an hour later; on main's build and on the fix's `without=stranded_land_blocks` the Republic holds
Ghat and capitulates to nobody, those two the same at 3 of 3 midnights in every part but the rules', and the fix's
parting from them from the first midnight in the generator, the countries, the diplomacy, the provinces, the units,
the wars and the theatres. The Lua with no error in any run. The load's warnings the same count on every build: the
base game's 165 to 186 by the start, the install's province bitmap colours and localisation header rows; BlackICE's
33,344 - 28 more than the runs above, the mod's checkout having changed between, the texts of its localisation with
no English. The unit tests: 21 in `StrandedLandTests`, two of them the fix off and the faithful game at the weekly
hour; the air battle's and the bombing's test maps, given roads while the rule was every game's, are main's again.

**As the choice it landed as** (2026-12-15, the review's runs, on the branch rebased onto main `72cdcc39`, main's
build and the branch's side by side, optimised): `headless <install> 1936.1.16 hash`, a faithful game, 15 of 15
midnights the same whole; the same with `enhanced`, the choice not named, 15 of 15 the same whole - the blocks are
never reached; and the branch's with `enhanced with=stranded_land_blocks` against its own without, 15 of 15 the same
in every part but the rules', three weekly hours among them - the base game's first fortnight hands nothing over by
the blocks, so this shows the choice read and hashed and no more. The Lua with no error and 165 warnings while
loading in all five, the install's own. **Not run again as the choice**: BlackICE's 1944 and 1956 saves, which are
their contributor's; what the blocks hand over is held by the 21 tests of `StrandedLandTests`, every world's rules
naming the choice, two of them without it and in a faithful game.

**The enhanced fix `building_effect_floor`** (2026-12-15, `mechanics/effects.md`, section 5), the branch's build
beside main's runs above (`72cdcc39`; the stranded land's commits between hashed as it): `headless <install>
1936.1.16 hash`, a faithful game, 15 of 15 midnights the same whole; with `enhanced`, 15 of 15 the same whole - no
effect of the base game's takes a building below nought in that fortnight, so this shows nothing else moved and no
more; and with `enhanced without=building_effect_floor` against its own with the fix, 15 of 15 the same in every part
but the rules'. The Lua with no error and 165 warnings while loading in all, the install's own. The rule is held by
`EffectTests`: twenty off three levels is seventeen below nought in a faithful game and without the fix, and nought
with it. BlackICE's bomb events were not run with it.

`attaches=TAG,TAG` on `headless` tells at the end how often each of the AI's passes took a division from its corps, and moved a
corps whole, for those countries and the world; how often the balance of the theatres moved the same unit; and what each of
the countries' theatres has of the divisions it needs (`mechanics/sectors.md`, sections 6 and 10, with what it gave); for each month, the share of the divisions on the march at midnight and of the
line's positions beside an enemy where nobody stands; and at the end, by what the AI has each division for - the line, a garrison, held back -
how far it stands from its corps' sector, or without the choice `front_sectors` from the middle of its corps. It changes nothing.

**The sliders weighed after every country's trade** (`sliders_after_trade`; `mechanics/ministers.md`, section 5; 2027-01-01),
on copies of these tools that keep a save's played country, where they clear it, its slider automation on: with no
player's slider automation nothing differs, so a check as they stand shows nothing of it. **Without the fix, main's**: the base game with Germany
played, 31 of 31 midnights faithful, and 30 of 30 enhanced with `without=sliders_after_trade`, every part but the rules';
BlackICE with Italy played, 30 of 30 from 2 March 1939; the base game enhanced with nobody playing, 19 of 19 with the
fix on. **With it**, Italy and Britain played: `replayload`, a save and a load in the middle, 31 of 31 days, 1 of 1
crossings the start kept and 16 of 16 from it; `twomachines ... frames`, ten days, the same each midnight and no line of
the two saves differing; `joinmachines`, ten days after the load, the same.

**An observer game** (`mechanics/observer.md`), BlackICE from its checkout with the new `common/openhoi_headless.txt`. The
taking of the set-up's decisions moved from the tool into the library: `headless <install> 1936.1.7 hash seed=7 "mod=BlackICE
GitHub"` on main's build and on this one gave the same 6 of 6 midnights, and Their Finest Hour's `headless <install>
1936.1.10 hash` 9 of 9. **The client**: `--observe=GER --seed=7 --hash --days=3` and `--observe=SOV` with the same gave the same
hash each midnight, the country looked through moving nothing; it is not the tool's game of that seed, whose `seed=` is set
only after the two days before the first hour. Saved on 4 January and loaded with `--load=`, the save's `openhoi_observer` came back
the same and was written the same by the save of 7 January; the three midnights between are other than those of the game played
straight on, as after every load (`reload`). **From the lobby**, by `--click`: two rows stepped to Hard and Start pressed, the save of the
next day holds `50163="Hard Soviets"`, `50165="Hard Allies"` and `HARD_AI_SOV` where the untouched game's has `NORMAL_AI_SOV`, and the
next observer game began with the same two; Reset, Back, a loaded save watched, and the button greyed in Saved Games with
none chosen. `--observe=GER --date=1967.12.30 --days=4`: the dialog comes past the end date, titled *Victory!* for the Allies.

**Without fog of war** (`observer.md`, section 4), in the client: `--observe=GER --seed=7 --hash --days=3` gives the three midnights it gave
with the fog drawn, so nothing of it reaches the game. A BlackICE game nobody played, saved on 1 July 1944, looked at through Sweden, at
peace, near Königsberg: every German and Soviet unit with its type and figures and three battles with their markers, where the
same save played as Sweden shows none of them and "?" in the province view; and through Germany, the Soviet Union's stocks, its whole
research queue and its production on the intelligence screen.

**Another country clicked** (`observer.md`, section 3), in the client with the clock running: that save looked at through Sweden, and
Germany and Sweden clicked in turn four times - the two midnights after it are those of the same run with nothing clicked.
Looked at besides: the production screen of the country clicked, the diplomatic mode in its colours, a click on the sea that changes
nothing, Versailles held by Germany looking through Germany, the victory dialog up again after a change, and BlackICE's Utility
staying open and naming the new country.

**Recorded** (`replay.md`, section 19), in the client on BlackICE with `--recordreplay`, each chain played back with
`--replay=<its last save> --hash`: a new game watched for three days, saved, loaded and watched for two more, **5 of 5
midnights**; a game played as Germany for two days, its save watched for two, **4 of 4**, and with `replaysave` the
same; a watched game's save played on as Germany for two, **5 of 5**. From the lobby by `--click`: the rule ticked and Observer
game pressed records, and Watch replay on such a save plays it back. While played back, Sweden, Germany and the
Soviet Union clicked with the clock running and Argentina chosen on the bar, the next save then loaded and run on from: the midnights
the same, Argentina still looked through. And on an export a BlackICE game nobody played, saved on 1 July 1944, recorded to the 8th
with the clock at the top speed and two countries clicked: **7 of 7**; in 20 seconds of such running, recorded and not, both
come to 5 July, two runs of each.

## `replaycheck`

`OpenHOI3.SaveCheck replaycheck <install> [date]` runs two new games hour by hour side by side to the date (1 February
1936 by default), the first recording its AI and the second playing it back with each step taken through the file's form
and back, sets them beside each other every midnight and names every country's, province's and unit's figure they part
on the first day they do, and how long each took. On 2026-11-03, 608 of 608 days to 1 September 1937, the replay's
hours 224 s to the recording's 584 s. From 2026-11-14 to 2026-11-15 it parted on 5 January 1936, 3 of 31 days the same,
because the sealift's decision as a land unit enters a province ran in the march outside any AI step; kept as one since
(`CReplay.RunCalledStep`; `docs/replay.md`, section 3), 365 of 365 days to 1 January 1937 on 2026-11-15, the replay
153 s to the recording's 354 s. On 2026-11-21, 365 of 365 again, 88 s to 165 s. With the unit AI's countries side by side, later that day: 365 of 365, 82 s to 112 s. On 2026-12-01, with a lend-lease convoy scrapped in the hourly look where the way is not by sea (`aid.md`, section 3), 31 of 31 to 1 February 1936, 6.7 s to 10.1 s - no check covers that look itself; `AidTests` do. Run it after touching what an AI step does to the game, `Sim/Replay` or a
command's fields: an AI step that changes the game other than by a command shows here the day it does - and so does a
call from the game's own passes into the AI, which has to go through `RunCalledStep` or be worked out from the game alone.

## `replayload`

`OpenHOI3.SaveCheck replayload <install> [save date ...] [player=TAG] [folder=FOLDER]` records a game beside its saves,
saves and loads it at each date with each loaded game recorded on, then plays the chain to the last save back from a
new game, writing and loading a save of its own at each crossing, and sets every midnight's hash beside the played
game's (`docs/replay.md`, section 10). On 2026-11-25: the base game, saves on 10 and 20 January and 1 February 1936,
31 of 31 days across 2 loads; BlackICE as Germany, 6, 12 and 18 January, 17 of 17. `takeover=DATE` also saves from the
playback at that date, plays on from that save recorded and plays the new line back from the start: 24 of 24 on the
base game. **Since 2026-11-30 it keeps each loaded save as its recording's start** (`docs/replay.md`, section 18), says
whether the save each crossing writes is that start - but for the line naming the player's save's place - and plays
each later recording back from its start alone, beside the days the game played after its save. That day: the base
game 31 of 31 days, 2 of 2 crossings the start kept, 22 of 22 from the second recording's start and 12 of 12 from the
third's; BlackICE as Germany 17 of 17, 2 of 2, 12 of 12 and 6 of 6. On 2026-12-31 BlackICE, with `front_sectors` among its choices, gave 7 of 11 days
and 0 of 1 crossings, the front sectors missing from a save written in a playback (`docs/replay.md`, section 3); mended, 11 of 11 and 1 of 1, and as Germany and the
base game the figures above again. A pair that differs is left beside each other in
the folder as `crossing_<date>.hoi3` and `kept_<date>.hoi3`. And `OpenHOI3.SaveCheck replaysave <install> <save.hoi3> [hash]` plays the game that led to a player's own
save back with no screen and says where each recording ended or stopped fitting - the look to take when a replay
made in play stops. **`until=Y.M.D,Y.M.D,... saveto=FOLDER`** writes the game as played back at midnight of
each date into the folder as `played_<year>_<month>_<day>.hoi3` and stops after the last: what the player's game looked
like before any save of theirs, to load with `load ... trace=TAG`, since a playback runs none of the AI's steps and a
trace of one says nothing. A BlackICE game wants `"mod=BlackICE GitHub"`, or it stops fitting on its first day. On the
user's Ireland game, thirteen dates from April 1936 to June 1937 in about twenty minutes, which is how France's idle
divisions in Indochina were found (`mechanics/moving.md`, section 7.7). **`replaysave` crosses as the client does**: each later recording is
played with its header's lobby choices from the start it keeps, where the tool had loaded the save written at the crossing,
which need not be the player's; it says where the two differ, and with `saveto=` leaves them as `recording_2_kept.hoi3` and
`recording_2_written.hoi3`. On the user's Ireland game of 2026-12-17, hashes beside the client's: 488 of 488 midnights across its
load, where before the 206 after it were others - and the two saves did differ (`docs/replay.md`, *Not established*).
Run it after touching `Sim/Replay`,
`Content/Replays`, the save's writer or loader, or anything entering a loaded game does.

**A Chinese game** (2026-12-05; `mechanics/savegame.md`, section 28): a Chinese translation of BlackICE 12 laid over
the base game in a stand-in install of links, `replayload <stand-in> 1936.1.10 1936.1.20 1936.2.1 "mod=BlackICE CN"`:
31 of 31 days the same across 2 loads, 2 of 2 crossings the start kept, 22 of 22 and 12 of 12 - each save a
character a byte as ever, its Chinese names the bytes of GBK the tables gave them. And
`reload <stand-in> 1936.2.1 3 "mod=BlackICE CN" between` beside the same without the mod: 260 paths as loaded and 451
as entered in both, the same rows. **`reload` also lists the events waiting for an answer** in both games (`events.md`, section 7): `reload <install> 1936.1.10 2 player=GER "mod=BlackICE GitHub"` gives Germany's, the same list after the load. **`reload` is the one that sees a text a load changes**: while a save's names
were still put into bytes as it was written and read out of them as it was loaded, it gave 261 and 452, Brazil's
`Aviação Militar` another text in the loaded game, where `replayload`, both of whose games load, said 31 of 31.
**Over BlackICE 12.0.3**, the mod it translates:
`replayload <stand-in> 1936.1.6 1936.1.12 1936.1.18 "mod=BlackICE 12.0.3|BlackICE CN" userdir=<folder>`, 17 of 17
days across 2 loads, 2 of 2, 12 of 12 and 6 of 6; and `headless <stand-in> 1936.1.4 ... hash` with the
translation and without, every part of each midnight's hash the same but the units'. BlackICE 12.0.3's own scripts
give the same 16 errors of the Lua in both: its `gui-utility.lua` asks for the module `wx`, a library of the mod's
own that is not there, `autoexec.lua` ends at it, and the five ministers' scripts then call a function it never
loaded.

**With the effects of the enhanced mode's own** (`mechanics/effects.md`, section 10): the base game with a mod of three
events and one order of battle, of January 1936, that use every one of them - delayed events waiting over both loads, a unit
removed, a brigade converted and one upgraded, damage to buildings, units and stockpiles, and lines at a fixed price. 31 of 31
days the same across 2 loads, 2 of 2 crossings, and 22 of 22 and 12 of 12 from the later starts; with a fixed price for a
destroyer 13 of 13 across a load and 4 of 4. In the saves: an event ordered for a later day there until its day and gone after
it, the variables' sums as reckoned, the removed units gone, the taken trait still taken. With two leaders not
in service changed by `include_inactive = yes`: 19 of 19 days across 2 loads, 2 of 2, 11 of 11 and 6 of 6, one of them put in
service after the second load with his changes, the other still out of it with his. The same again with `leader = all`: of
Germany's 995 leaders the 253 in service and the 742 who are not each a skill higher, a land leaders' trait on 184 and 556 of
them and on no other, and a later `all` without `include_inactive` lowering those in service alone. And with
`strength` in the conversion and the upgrade's work all done: 24 of 24 and 6 of 6 days the same; the upgraded brigade, a reserve,
back in its division within two days at 15 of 30 and no organisation, 2.352 a day later. `script` on BlackICE: the same
problems as main's build but one, an empty `change_variable = { }` in `events/zBI_USA_EventOOBs.txt` now reported.

**With the conditions, decisions and modifiers of its own** (`triggers.md`, section 9; `events.md`, sections 8.1 and 9.1;
`modifiers.md`, section 5.1): the base game with a mod of a decision against any country at peace, a modifier going with a
variable that rises each month, and events on each of the three on_actions, two on a list to see that both fire. `replayload`
as Germany from 1936.1.20 to 2.12: 42 of 42 days the same across 2 loads, 2 of 2 crossings, 23 of 23 and 9 of 9 from the later
starts; as Italy, over two turns of a month, to 1936.3.8: 66 of 66, 2 of 2, 35 of 35 and 4 of 4. In the saves: the month's
event fired once for each of 78 countries by February and twice for 77 by March; the AI's countries had taken the decision
against 49 and 51 others; and both events of each list had fired alike, 3 units lost and 7 provinces taken by one country.

**With a seed for each event of a list and what is not told yet in the save** (`events.md`, section 8.1): the base game with a mod
whose lists hold two or three events, each rolling `random = { chance = 50 ... }`. `replayload` as Italy, saves on 1936.1.20, 2.5 and
2.12: 42 of 42 days the same across 2 loads, 2 of 2 crossings, 23 of 23 and 7 of 7 from the later starts; the month's three events hit
44, 32 and 33 countries, where one seed gave all three the same. The save of 2.5 with an `openhoi_hour_events` of one ship lost and one
province taken put in by hand, played on by `headless ... load=`: both events of each list fired by the next midnight, and none of them on
the build before, which does not read the key. A BlackICE save of July 1944, `profile ... 3 warm=1 hash`: the hash and the record's
digest the same as the build before's.

`OpenHOI3.SaveCheck replayclear <save folder> [delete]` lists the recordings beside a folder of saves that no save
leads to, which the client deletes at its main menu, with what each holds and what stays - and deletes them only
with `delete` (`docs/replay.md`, section 10.1). On 2026-11-30, over the player's three BlackICE folders without
`delete`: 16.0rc1 15.9 MB, nothing to clear; 16.0rc2 17.1 MB, 3 recordings to clear, 6.8 MB - three new games'
starts of 2.3 MB whose recordings hold a header alone; the working copy's 47.5 MB, 3 to clear, 2.3 MB - one start and
two recordings of a header's 1 KB begun from a save - its 34 saves' tops read at once. A copy of the 16.0rc2 folder
in a scratch player's folder, the client brought to its main menu: `Replays: 3 recordings no save leads to cleared,
6.8 MB`, the one recording a save leads to left with its start, 10.3 MB.

## `playthrough`

`OpenHOI3.SaveCheck playthrough <install> <save.hoi3>` is the check of an enhanced save's playthrough record
(`mechanics/playthrough.md`): its size in the save and table by table, the time to read it back alone and what it
then holds in memory, the time to load the whole save, whether the loaded game writes it again word for word - its
rows, open battles, month's losses and open day - and the time of each question a mod's page asks (`OpenHOI3.Playthrough`'s
`Unit`, `UnitMoves`, `Battle`, `Leader`, `Country`, `Province`) over a sample of the game's own. On 2026-12-01, the save
of 1 January 1945 of a 1936 game run with `headless ... enhanced saves=`: the record 9.8 MB of 31.0 MB, 2.39 million
rows, read back in 480 ms, written again the same, every question under a millisecond on average. The run before had
not passed over a convoy raid's fight and was told apart by writing it again: 3,900 battles open for good.

**Table by table** (2026-12-10, `CPlaythroughTableCompare`): where the block is not written again word for word, it says
so ("not word for word", where it said "DIFFERENT") and then each table that is not, and why: the same row for row,
its years packed of fewer columns than they are written of - an older save's, from before a column was added; the
save's rows kept and more told at the load's hour, each of the first eight shown - a table the record's start fills
where it holds nothing, or a game change entering made; or DIFFERENT, at the first row that is, or by its count. And
the open part's keys gained - lacking in a save from before they were kept - and those different. It ends "every table
comes back row for row, and every key of the open part kept", or how many do not. On that day, `written again:
DIFFERENT` on the base game's 1942 save and BlackICE's 1952 one was `decision` alone at its first word: both saves
are from before its `by`, its years of two columns written of three, the rows the same - 48 and
119,050. The 1942 save also had `capital_moved` (100 rows) and `pact` (530) told at the load's hour, both kept since
after it was made, and `ships_kept`, `pacts_kept` and `reinforced` gained; the 1952 save `ships_kept`. BlackICE's 1960
save had `decision` word for word, and six `war_side` leavings told at the load's hour - Canada, Honduras and El
Salvador, owning no land, each taken off wars 8 and 12 as the loaded game was entered, the original's rule. Every other table word for word: 52 of 55 (1942), 59
of 60 (1952), 60 of 61 (1960). Each save written once by the `write` command and checked again: every table and key
word for word (`mechanics/playthrough.md`, section 5).

**Every command keeps the record in memory**, as the tests do, where the client keeps each game's in a file of its own
(`mechanics/playthrough.md`, section 4.3): `OPENHOI3_RECORD=file` in the environment runs any command with the file, as
the client does, and `OPENHOI3_RECORD=memory` runs the client with memory. On 2026-12-10, with the record's chunks and
packed indexes: `write` of the vanilla 1942 save, with the file and with memory, and of BlackICE's 1952 save with the
file, wrote the same bytes as the build before; `reload <install> 1936.3.1 3 enhanced between` with the file, 58 of 65
tables row for row and the same seven parting at the same rows as the build before - the paths that differ two fewer
as loaded, the record's own columns and indexes, which `reload` now leaves to its own comparison (`CReloadCheck.Skipped`).

After the table of tables it tells (2026-12-03) what the record keeps of units beyond land battles: the orders kept
(`unit_mission`) by the kind of unit, with how many are a change of province alone and how many an order's end; the
rows of damage dealt by the kind of battle, and the three units dealing most in each - pages worth looking at; the
bombs' rows by what they took, and the units bombing most; and the passengers boarding, getting off and landing on an
enemy's ground, with the carriers landing most. On BlackICE's headless game to 1938 that day: 56,844 orders (air units
44,084, fleets 12,760), 4,420 rows of damage dealt in bombings of troops, 249 in the air, 201 at sea; 421 rows of
bombs; 345 boardings, five landings on an enemy's ground (`playthrough.md`, section 8, has the sizes).

And (2026-12-04) the units' recorded moves set beside the map: by the kind of unit, how many hourly steps went to a
province beside the one before and how many further - provinces crossed within the hour, which a road counted in
provinces misses. BlackICE's headless game to 1 July 1937: land units 39,493 beside and 21 further, fleets 58,367 and 2,
air units 150,189 and 42,323 (their flights to their missions); the base game to 1938: land 20,138 and 6, fleets 24,006
and 13 - so the Wiki counts neither land units' nor fleets' provinces (`wiki.md`, section 4).

And each ended engagement's dealt set beside what was taken in it, by its kind (2026-12-04): each side's strength dealt
against the other side's taken, to a few thousandths, the engagements with more dealt than taken - which would be a
point counted twice - and the totals; with `unit=ID`, that unit's engagements one by one with their dates, its dealt,
its side's and what the other side took; with `unit=-N`, engagement N's rows. Its results are in `playthrough.md`,
section 8 (*A land battle's damage, the record's own*): no engagement with more dealt than taken, land battles 99.93% and
99.89% of what was taken credited to the units that caused it.

Then each division's battle losses beside its strength (2026-12-04): its stints - a `battle_unit` row, from joining an
engagement to leaving it or the end - against the most it ever held at a month's turn (`unit_month`), how many lost more,
or over a tenth, a quarter or a half of it; and its months refilled - the next turn's strength less this one's, plus the
month's losses of every cause - by more than 1.2 times that most, past what reinforcement can bring. A loss counted twice,
or a whole unit counted at each engagement, would show in both. BlackICE master's game to 1 January 1945
(`"mod=BlackICE GitHub"`): 374,889 stints, 44 losing more than the division held at a turn (partisans and units made
since the last turn), 28,036 over a tenth, 12,797 a quarter, 3,278 a half; 386,698 months, 3 refilled faster. The base
game's to 1940: 4,681 stints, none over a quarter and seven over a tenth; 50,899 months, none. `playthrough.md`,
section 8 (*A battle's men lost against the units' strength*).

After the units' record it tells the pacts by kind - standing as the record began, made and ended - the
war goals enforced by type with what they did, then each goal a line (its date, war, who on whom, its type, "made up"
where the capitulation made it, annexed, exiled or puppet, its provinces), each peace by who offered it, and each
exile; and after the load, *the pacts' look of an hour*, the hour's look at the pacts timed over 200 on the loaded game.

It ends with each war's countries and what each lost in the war's battles - men in land battles, a strength point a
hundred, ships sunk, air strength, strength lost to bombing - and three counts that say whether the losses found their
battles: the land battles whose units' losses, a hundred men a point, are their sides' own counts; the battles and
convoy raids that found their war; and the ships gone with no battle, by whether a convoy raid sank them, something
else fired, or nothing did. On 2026-12-01, the save of 1 January 1940: 913 of 913 land battles adding up, 3,345 of
3,351 battles and 786 of 786 raids in a war, the ships gone with no battle 231 a convoy's escorts and 6 with no firer.

With `noplaythrough`, `headless` makes an enhanced game record nothing: on 2026-12-01, to 1938 with `hash`, the 730
midnights were the same with the record and without it. With `enhanced`, `reload` sets the two games' records beside
each other table by table: on 2026-12-01, saved on 1 March 1936 and run 72 hours, every row before the save the same in
all 35 tables and the battles numbered alike after it; what each recorded after differs as the two games part, in the
first hour.

On 2026-12-02, after
the record gained a battle's weather and theatres, the theatres a month and every change of a province's hands: the
same game to 1940 with `hash`, recorded and with `noplaythrough`, 1,460 of 1,460 midnights the same; the 1940 save's
record written again the same. With the encirclements: to 1942, 2,190 of 2,190 midnights the same, recorded and not,
the whole record some 3% of the time played (667 s against 645, the two run side by side); the 1942 save's record
written again the same, 63 pockets in it. Again on the branch rebased on `main` of 2 December (`baab52d1`): to 1942, 2,190 of
2,190 midnights the same, recorded and with `noplaythrough`; the 1942 save 20.4 MB, its record 3.7 MB (18.2%), 1.03
million rows read back in 246 ms and written again the same, word for word. After the record kept a month's losses under their owner as they fell and a country's
month only while it holds land (2 December): to 1942 again, 2,190 of 2,190 midnights the same; the 1942 save 20.4 MB,
its record 3.7 MB, written again the same.

After the record kept how wars are left and end, changes of owner, surrenders, the home front and the parties a month
(2 December): to 1 July 1940, 1,641 of 1,641 midnights the same, recorded and with `noplaythrough`; again on the
branch's last build to 1939, 1,096 of 1,096, the same game as the first run's; the 1940 save 16.0 MB, its record
1.72 MB, 541,287 rows read back in 123 ms and written again the same, word for word.

After a pocket kept its land as it formed and at its largest, and `pocket_province` its three stages as it ends
(2 December): `headless <install> 1939 enhanced hash`, recorded with `saves=` and with `noplaythrough`, 1,095 of 1,095
midnights the same; the 1939 save 14.3 MB, its record 1.13 MB, 371,969 rows - 284 of them `pocket_province`, of 11
pockets - written again the same, word for word. `wiki` drew every pocket's three frames from it.

After a land shot's two chances to avoid a hit were read once for all of a unit's shots at its target, not twice a
shot (4 December, `playthrough.md`, section 3): `headless <install> 1938.1.1 enhanced hash` on the build before, on the
build after and on the build after with `noplaythrough`, 730 of 730 midnights the same in all three; `profile <install>
3 save=<BlackICE's 1944 save> warm=1 hash` the same hash before and after, the combat step about 21 ms an hour before
and 19 to 21 after (two runs of each, the machine shared). After the record's columns were cut to their rows on a load
(`playthrough.md`, section 4), and the Wiki's battles, camps and war pages made faster (`wiki.md`, section 7): every
page of a crawl of 254 on BlackICE's 1945 save and 244 on the base game's 1942 save, written with its links and every
row, the same to the byte before and after.

After the record kept a country's month of replacements (`country_reinforced`) and every brigade's end
(`brigade_removed`) (4 December; `playthrough.md`, sections 2 and 3): `headless <install> 1938.1.1 enhanced hash`
recorded with `saves=` and with `noplaythrough`, 730 of 730 midnights the same, 75 and 77 s a year recorded against 69
and 79; the 1938 save 13.1 MB, its record 1.00 MB, 268,350 rows - `country_reinforced` 8,199 (21 kB), `brigade_removed`
130 (1 kB) - read back in 119 ms and written again the same, word for word. BlackICE master (`"mod=BlackICE GitHub"`,
the install's copy as updated that day) to 1 October 1936 with `hash`, recorded and with `noplaythrough`, 273 of 273
midnights the same; its October save 36.5 MB, the record 1.45 MB and 333,346 rows - `country_reinforced` 2,977 (12 kB)
for nine months, `brigade_removed` 479 (2 kB), beside `unit_removed`'s 854 and `ship_sunk`'s 8 - written again the
same. `wiki` drew the new chart on both: Republican Spain's divisions losing 7,407, 18,677 and 26,681 men in July to
September 1936 against 14,919, 26,196 and 27,976 put back, no crossover yet; Germany's peacetime months lost 2,000-odd
against tens of thousands of new and refilled men. The base game's Germany in peace lost 350-550 men a month to
rotation and attrition against some 250-650 put back by reinforcement, new units aside.

After `war_started` lost its name column (2 December; `playthrough.md`, section 5), the wars' table names each war
from the game (`CWarText.Name`), not from the record. Run on a 1938 save written before, with the four columns: one
year unread - `war_started`'s, 0 rows of it - the rest of the record read, and written again different only from that
table on; the wars named as the game names them ("War of Spanish Aggression", "2nd War of Japanese Aggression").

After a pocket's divisions were counted where they fall back to, its losses by the divisions it held at the last look and risings left out (2 December): BlackICE 15.1's headless game of 1936, its record to 1945 read for its 776 pockets - 756 of them risings, and of the other 20 the Khartoum pocket of 1942 "overrun" with six divisions falling back into its last province, where all six were destroyed in the nine days after, and 15 of its divisions lost uncounted; the two other overrun pockets each with its one division on enemy land and destroyed within days. Its 1942 save loaded and played to 1943 on the fix - a game that parts from the recorded one after the load - formed no rising's pocket, and an Italian pocket of 30 divisions in Somalia ended destroyed, its last land dated by the last look, 23 of its divisions told lost in it and the other seven lost in a part cut off from it, which the record does not follow (a pocket cut in two goes on as its larger part); its record written again the same, word for word.

After the record kept pacts, the war goals enforced, the peaces' offers and the exiles (4 December; `playthrough.md`,
sections 2 and 3). **Recording changes nothing**: `headless <install> 1938 enhanced hash`, recorded and with
`noplaythrough`, 730 of 730 midnights the same, every part of the hash - twice, on the build that first recorded them and
on the branch's last, the same hashes in all four runs. **Over a save**: `reload <install> 1936.3.1 3 enhanced between`
(Germany at war with Poland, a division renamed and a fleet disbanded while paused): the open hour 17 entries, the same
after the load entry for entry, and `pact` among the 54 of 58 tables the same row for row - the other four parting
with the games, as before; `reload <install> 1936.6.1 3 "mod=BlackICE GitHub" setup=bice-setup.txt between`: `pact`
the same up to the hour after the games part (a trade between the United Kingdom and Lithuania ended in the loaded
game alone), 50 of 58 tables alike. **The base game's 1938 save** (13.1 MB): `pact` 1,379 rows in 10 kB - alliances 9
standing, 1 made, 1 ended; guarantees 22 standing, 1 ended; military access 4 made; influence 87 and 85; alignment 11
and 8; trade 795 and 352; debts 3 - two goals enforced, Italy's `puppet` on Ethiopia on 3 May 1936 and a `conquer` made
up for Japan on Shanxi, annexing it with its 42 provinces; written again the same, word for word. **BlackICE**
(`headless <install> 1941.1.1 "mod=BlackICE GitHub" setup=bice-setup.txt saves=<folder>`, the set-up above; 2,040 s,
the Lua's errors 0): its save of 1 January 1941, 85.28 MB, the record 16.85 MB; `pact` 10,088 rows in 67 kB -
standing/made/ended: alliances 12/22/20, non-aggression pacts 0/16/8, guarantees 39/5/17, military access 0/10/5,
embargoes 0/20/0, influence 0/1,229/1,190, alignment 0/110/102, trade 0/3,753/3,176, lend-lease 0/2/0, debts
0/199/153 - and `war_goal` 12 rows and `exile` 7, under a kB each. **Trade measured first and kept**: to 1 July 1936
1,217 of 1,482 pact rows were trade's, 8 kB; to 1941, 6,929 of 10,088, some 46 kB of an 85 MB save - few bytes
for which country traded with which, so kept, and shown on a country's page in one sentence, never row by row. The
goals: Italy's `conquer` on Ethiopia (21 provinces annexed), Nationalist Spain's `civil_war` on the Republic, Germany's
`poland_war_goal` on Poland and five `conquer` made up for Norway, Denmark, the Netherlands, Luxemburg and Belgium,
each sending its government into exile, its `vichy_war_goal` on France, and the Soviet Union's three on the Baltic
states, each annexed; seven governments gone into exile, none home; no peace accepted. Written again the same, word
for word, read back in 762 ms. **The look's cost**, `playthrough`'s *the pacts' look of an hour*: 0.239 ms on the base
game's 1938 save (101 countries) and 0.401 ms on BlackICE's 1941 (107), against some 77 ms an hour BlackICE's 1940
took to play - half a percent. `wiki` on that save: the War of German Aggression's aftermath "Germany enforced its war
goal “Fall Weiss” on Poland, whose government went into exile" and five goals "imposed"; Germany's and the Soviet Union's
foreign relations each with their non-aggression pact of 20 August 1939, the Soviet Union's seven with the Chinese
factions of 21 August 1937 ended on 22 May 1939; that day's page "Germany and the Soviet Union signed a non-aggression
pact." under the event of the Molotov-Ribbentrop Pact; and the Soviet and German papers of the week leading with "Pact
of Non-Aggression Between Germany and Soviet Union". A 1938 save of the base game recorded before, read on this build:
its standing pacts told at the load, its country pages "by 1 Jan 1938" where the game kept no date and a note from
which day pacts are recorded, and Shanxi's war "Which war goals were enforced at its capitulations is not recorded".
After the pages' fixes of the same day: BlackICE's 11 July 1940 tells Lithuania's surrender, the Soviet goal that
annexed it, then the war's end - the annexation once, not again as "was annexed by", and the year's page alike for
Lithuania and Latvia; the base game's 3 May 1936 and Rome's paper tell no alliance of Ethiopia and Italy beside its
making a puppet; the German and Soviet papers of 20 August 1939 add "Between them the two countries had 1,261 IC on 1
August."; France's leave to run a debt is two sentences, not 19 rows. The older 1942 save's Switzerland opens its
foreign relations with the note before "It had trade routes with four countries." and Germany's page as of 1 January
1940 says "Not recorded". `reload <install> 1936.3.1 3 enhanced between`: `pacts_kept` among the block's keys, the
block the same word for word, 59 of 63 tables the same row for row.

With the other record tables of that day beside these (`country_reinforced`, `brigade_removed`, `capital_moved`,
`leader_country`, `technology_start`, all 63 tables together; 4 December): `headless <install> 1938 enhanced hash`,
recorded and with `noplaythrough`, 730 of 730 midnights the same, and the same hashes as the runs above. `reload`
now sets the whole record's block written by the game played straight on beside the one the loaded game writes, before
either plays on, word for word, and names the keys it held; and `between` also has the United Kingdom embargo Germany,
a law of Germany's changed and a German commander in service promoted while paused. `reload <install> 1936.3.1 3
enhanced between`: the open hour 20 entries alike entry for entry - the embargo among them - and the block the same,
250,662 characters, with `open_leaders`, `open_facts` and the open hour's `units`, `removed_told`, `brigades`, `wars`,
`war`, `sunk`, `missions`, `removed_brigades_told` and `pacts` in it (`open_leader_countries` none: no order changes a
commander's country); 59 of 63 tables the same after the three hours, the four others parting with the games. A
commander out of service promoted while paused is no test of it: the save keeps no rank for one, so the loaded game has
him at nought again and the record, following the game, has nothing open for him.

With a land unit's setting out (`unit_set_out`, 8 December; `playthrough.md`, sections 2 and 3): `headless <install>
1940.1.1 from=1939.9.1 enhanced hash`, recorded with `saves=` and with `noplaythrough`, 122 of 122 midnights the same,
some 100 s each. `playthrough` on its 1940 save: 4,615 rows of `unit_set_out` in 22 kB against `unit_moved`'s 56,509 in
208 kB; the record 0.68 MB of 12.66 MB, 127,044 rows read back in 56 ms and written again word for word. Over a save,
`reload ... between` below.

`OpenHOI3.SaveCheck video <install> <save.hoi3> [from=Y.M.D] [to=Y.M.D] [area=europe|campaign:N|war:N|x,y,w,h] [zoom=100] [every=7] [speed=10] [fps=10] [shading=factions|political|mixed] [overlay=numbers|counters|counters-and-numbers|nothing] [frames=FOLDER] [sweeps=1] [mod=NAME]`
walks a video of the war (`mechanics/video.md`) without the client: every so many frames the provinces in view a side,
the front's pairs and the armies written with their places - or the counters, by size mark, the first six with their
type and province - each caption as it comes, the legend, and the walk's time; `frames=` paints those days' land flat
in the shading, the factions' by default, 960 by 540, the overlays not drawn. Run on the BlackICE master game's 1945 save (4 December
2026): 1 August 1939 to 31 December 1941, 883 days walked in 2.9 s, the load 15 s; its captions from "Germany declares
war on Poland" to "107 Soviet divisions are encircled near Netyshin". The shading and the overlay (8 December 2026,
`video.md`, section 4, *The choices*), on BlackICE master's 1952 save, Europe, 20 June to 5 July 1941, `every=5`: the
defaults the same text and the same four frames to the byte as the tool built before them; the counters 684, 771, 850
and 882 in the factions' shading on the four days, 721 to 947 in the mixed - a side's owners apart - the most of a
division's (388 of 684 on 20 June) and two of an army group's by 5 July; the political and the mixed legend empty.
`speed=` is the war's days a second and `fps=` the film's frames a second (`video.md`, section 4, *The frames*), each
the other by default and 10 where neither is given - a frame a day, as the tool walked before they were apart; given
apart, a frame is `24 × speed / fps` hours of the war, `every=` counts frames, each frame's hour is written after its
date and the PNGs are `frame-00000.png` on. The frames (8 December 2026), on the same save, days and view: `fps=8`
alone and `speed=8 fps=8 overlay=counters` the same text and the same four frames to the byte as the tool built before,
and `speed=8 fps=8` over 25 August 1939 to 1 July 1940 (`every=20`, no frames) the same text; `speed=4 fps=30`, 120
frames of 3.2 hours, the hours 03:00, 06:00, 09:00, 12:00, 15:00, 19:00, 22:00 and the next day's 01:00 on, the front
of 22 June 1941 30 pairs at 15:00 and 97 at 19:00, "Germany declares war on the Soviet Union" at 19:00.
With `overlay=numbers` (17 December 2026, `video.md`, section 4, *Behind the front*) it tells at the end how the
figures lie to the front over every frame, counted from the frames alone (`CFiguresOverFront`): how many over a front's
line, over a province as it changed hands and over two sides' land, the map pixels a figure moves a frame, and the jumps
of more than two capitals' heights. BlackICE's nine-year game's 1945 save, from 1 September 1939 at 8 days and 30
frames, over a front's line before and after the figures were put behind it: `europe` 41.0% and 0.8%, `east` (political)
27.5% and 0.8%, `mediterranean` 24.0% and 1.1%, `asia` (mixed) 55.6% and 0.2%, `war:1` 23.9% and 7.0%, `world` 70.7%
and 6.1%; over a province as it changed hands 2.3% and 0.1% in Europe, 7.6% and 0.4% over the world; as many jumps as
before or fewer but for the Mediterranean's, 76 for 71, and `war:1`'s, 45 for 44, and Europe's, 211 for 210.
With `overlay=counters` (8 December 2026, `video.md`, section 4, *Moving*) it also tells the divisions' legs over the
film - how many glided, jumped and to or from the sea, how many glides set out as the record has it and how many
estimated, a glide's hours at its quarters, and the moves between provinces that do not touch and how far apart; where
the record keeps the headings, how the 96 hours' estimate would have done beside them - each frame's counters on their
way, and at the end **the counters' steps** (`CCounterSteps`): each counter set beside the nearest of its colour in the
frame before - still, a map pixel or less (gliding), a step of up to 12 (a stack's counter drawn at another place as
stacks merge and part) or farther (come, gone or jumped). The base game's 1940 save, 1 September to 31 December 1939,
Europe, 4 days and 30 frames a second: 14,678 legs, 13,105 glided - 12,196 set out as the record has it, 10,919 of them
straight on from an arrival, 909 estimated - none jumped, 1,573 to or from the sea; the estimate exact for 82% of the
record's and within 28 hours for 89%; of 129,451 counters, 94.4% still or a map pixel at most from the frame before,
4.8% a step and 0.8% farther or new. Over Poland (`area=2900,1615,360,203`), 10 to 24 September 1939, a day and 30 frames
a second: 98.9% still or gliding, 1.1% a step. BlackICE master's 1952 save, Europe, 1 September 1939 to 8 May 1945 at 4
days and 30 frames: 901,218 legs in 337 ms, 835,190 glided, all estimated, 1,991 jumped, 64,037 to or from the sea; 4,999
moves between provinces that do not touch, 3,008 within 120 map pixels glided as hops; 15,563 frames walked in 114 s
with the steps counted; of 4,447,101 counters, 92.3% still or gliding, 6.1% a step and 1.6% farther or new.
With `sweeps=1` (8 December 2026, `video.md`, section 4, *Borders that move*) it plans the borders that move as a film
through the map's surface does - over the view's raster, each taker's window its counter's leg's - and tells how many,
by where each starts (*Origin*, *TakerLand*, *Middle*, *Handover*), the regions handed over, the texels of the fields
and rings and their memory, the windows' median and longest, the planning's time, and at the end the frames they were
under way in and the most at once. BlackICE master's 1952 save, Europe, 1 September 1939 to 8 May 1945 at 8 days and
30 frames, optimised: 6,440 sweeps planned in 447 ms (952 ms with the raster, its edges and the legs) - 5,925 from the
taker's province, 32 from its side's land, 23 from the middle, 460 handed over, 132 of them regions of 1,829 provinces
- 1,536,811 texels of fields and rings, 11.7 MB; windows a median of 96 hours (the save keeps no headings, so the
estimate's), the longest 97; 7,782 frames walked in 11.2 s, sweeps under way in 7,048 of them, at most 49 at once.
Since 9 December 2026 it also tells the shortest window and the least the frames allow (`video.md`, section 4, *The
least window*), the slots the sweeps need (*Slots*) and how many provinces in how many frames were kept their holder's
before a sweep not yet begun (*Never the taker before the sweep*). The base game's 1940 save, Europe, 1 September to 31
December 1939, optimised: 232 sweeps (214 from the taker's province, 1 from its side's land, 2 from the middle, 15
handed over, 8 regions of 187 provinces); at 8 days and 30 frames the windows 19.2 to 96 hours, 22 slots, 458 frames,
at most 21 under way at once, 804 provinces in 10 frames kept; at 2 days and 30 frames 1,830 frames, at most 22 at
once, 2,946 provinces in 36 frames kept; at 60 days and 30 frames every window 144 hours, 42 slots, 61 frames, at most
36 at once, 270 provinces in 6 frames kept.
`area=campaign:N` and `area=war:N` (8 December 2026, `video.md`, section 8, *Filled for the page*) fit the view to that
campaign's or war's fighting as the Wiki's video dialog does, and `zoom=` zooms any view about its middle (50 to 200);
either tells the view before and after the zoom, and a campaign its battles, the provinces it was fought over and their
box. BlackICE master's 1952 save: the Invasion of Poland (`campaign:5336`, of war 5) 109 battles on 89 provinces,
fought over 128 from 3,016 to 3,159 across and 1,634 to 1,774 up, framed 2934,1618 307 by 173; at `zoom=150` 205 by 115;
the War of German Aggression (`war:5`) 2,866 by 1,612. Europe, 20 June to 5 July 1941 with the counters of 16 pixels and
their plates' footprint (`video.md`, section 4, *The choices*): 294 counters on 20 June (39 on their way; 81 of a
division, 145 of a corps, 50 of an army, 18 of an army group), 310 on 5 July.
With `overlay=counters-and-numbers` (8 December 2026, `video.md`, section 4, *Lettered*) it tells what `counters` tells
and, every so many frames, the lines lettered onto the land: each figure, its middle in the view's texels, its angle, its
capitals' height in texels, and how far it has faded in where not whole - `8.45M@703,416/0°/66.6`. BlackICE master's 1952
save, Europe, 22 June to 22 July 1941 at 4 days and 30 frames, `every=60`: six lines on 22 June at 03:00 - the Axis
"8.45M" over Germany at 66.6 texels, the Soviet Union's "7.80M" at the most, 103 (12% of the view's 858 rows), Britain's
"696,000" turned 60 degrees, the Axis in Libya's "677,000", Finland's front "617,000" at the least, 12.8, and Spain's
"365,000" turned 24 degrees - every line at the same place and angle through the month, the figures moving ("9.02M",
"8.54M" by 16 July); 233 frames walked in 4,772 ms, against 1,784 with `overlay=counters`.

`OpenHOI3.SaveCheck wikigrow <install> <save.hoi3> [pages=N] [steps=H,H,...] [player=TAG] [mod=NAME] [address ...]`
(`CWikiGrowCheck`) asks **whether a Wiki that grows its indexes with the record says what one that reads
the record whole says** (`wiki.md`, section 5, *The indexes grown with the record*). The save is loaded and played on,
nobody playing, in steps of the hours given (`1,23,24,168` where none are); after each step every page of a crawl -
from the main page, the lists, the majors and each war, with the newest battles and a spread of the older, 300 pages
where `pages=` gives no other figure, or the addresses given - is made by a Wiki read whole there and then, and set
beside the same page of a second one read whole (a control), of a Wiki that has lived since the load and never grows an
index (a control of a Wiki's age), and of three that have lived since the load and grow: one warmed and asked every page
at every step, one asked at every other step, one never warmed and asked a seventh of the pages. A page is everything
public it holds, to any depth - runs, tables, maps' frames, charts. It tells how many pages differ from the step
before, so that the comparison is seen to see a difference; which indexes each grown Wiki grew and which it made whole
again; the search's answers to eight words; and the pages again after `LetGoPast` and `LetGo`. It answers 0 where
nothing differs. **Each Wiki that has lived has its search's index made for the game as it stands before its pages
are**: a page's "other uses" note reads the names two pages share as that index was last made, by design
(`CWiki.AddOtherUses`), and without that a Wiki whose index is some days old says a note fewer than one read whole -
which is its age's, and the control that never grows says the same. On 2026-12-12, on four quarterly saves of a
BlackICE game played headless from 1936 (`mod=BlackICE GitHub`, 300 pages each): 1 July 1936 in six steps to 8
September, 1 October 1939 in eight to 11 November, 1 July 1941 in six to 24 July and 1 October 1943 in six to 13
October - **no difference in any comparison**, with 115 to 139 of the 300 pages differing from the step before at the
second step. The same four on the branch as it came, 500 to 600 pages and up to seventeen steps and 99 days, by the
scratch program this was made from: the same but for one page in two of the runs, a unit's and a battle's, each
lacking its "other uses" note in the grown Wiki and in the aged control alike.

`OpenHOI3.SaveCheck wiki <install> <save.hoi3> [address ...] [search=TEXT] [find=TEXT] [links] [details] [all] [events] [decisions] [campaigns] [titles] [grades] [arrows] [mod=NAME] [note=FILE] [player=TAG] [intel=on|off] [typed]` writes the Wiki's pages
(`mechanics/wiki.md`) from an enhanced save as plain text - each address given (`wiki://battle/2206`), or the player's
country's - with the time each took to make, and a search's results: what the window shows, without the window.
`player=TAG` reads the pages as that country's player reads them, the war squares' side among them; without it, the
save's played country, else Germany. `intel=on` or `intel=off` reads them with the Wiki's fog of war on or off
(`wiki.md`, section 10), whatever the save holds - another word off - and writes for it the countries the reader knows to less than a
year back with their lags, the latest battle its side did not fight that it sees at a past day and the latest it may
not open yet, for each address the day the reader sees it at and whether the page shown is, line for line, the page an
open reader reads as of that day, and the game's hash before the pages and after; `typed`, with `search=`, searches the text as it is typed, a letter
at a time from the second, each keystroke timed after the index is made - with addresses given, once before the pages
and once after, so that what reading them cost the search is the difference. **2026-12-12, the search after foreign
pages**: BlackICE's 1952 save as Germany, `intel=on`, `"search=panzer division" typed` after the pages of the Soviet
Union, the USA, the United Kingdom, China and Sweden, each of a day of its own: the first letter 631 ms and 725 ms in all
by the tool built before the world's record was kept apart - three cut records kept, the world's put out - and 14 ms
and 124 ms after (`wiki.md`, section 10, *One view is shared*). **The world's figures of their day and the reader's
paper, 2026-12-12**: the vanilla 1942 save as the United Kingdom, `intel=on`, `wiki://countries` "IC (1 January 1941)"
with Germany at 316 where it gave today's 343, and `wiki://paper/ENG` without the German-Soviet battles and their
"From the fronts" that `intel=off` prints; the hash untouched. **2026-12-12**, BlackICE's 1952 save as
Germany, `intel=discovery` (now `intel=on`) `typed "search=panzer division"`, the tool's Release build: before the view was shared, the
first keystroke 576 ms and each after 27 to 35 ms (1,030 ms for the fourteen); after, 524 ms and 5 to 7 ms (635 ms in
all, one keystroke of 36) - with fog of war off 469 ms and 5 to 7 ms (561 ms). The first keystroke is the index's own,
under any rule. **The dated revisions, 2026-12-12**: the vanilla 1942 save as the United Kingdom and BlackICE's 1952 save as
Germany, with fog of war on (then `intel=discovery`), thirteen and twelve addresses - each foreign page its open revision of the reader's day line
for line (Finland as of 25 June 1941, 190 days; Bulgaria as of 15 December 1951, 17 days), the pages not yet held none,
the hash the same before and after; and 27 addresses with fog of war off with `links`, by the tool built before the
rule and after it, the same but for "Did you know" (`wiki.md`, section 10, *Checked*). The main page, made today with
fog of war on, writes for each subject it links - battle, war, unit, commander, encirclement, country, story - the day
the reader sees it at, its first day and whether it may be opened. **The main page made today, 2026-12-12**: the vanilla
1942 save as the United Kingdom and BlackICE's 1952 save as Germany, `intel=on`, each foreign entry set beside its page
of its day by `wiki://…@day` with `intel=off` - industry, a march, a battle's title and cost, a battle's length the
same; `intel=off` the page byte for byte as the tool built before the change wrote it; the hash untouched; BlackICE's
main page 4.8 to 5.0 s (`wiki.md`, section 10, *Checked*). **Daily rows, sources and days collected, 2026-12-12**:
under `intel=on` the tool writes each lagged country's source and day collected, the page's source and day collected
after its day, and `intel_change`'s rows beside those a row a month for each pair would have made over the same days, with
the record's rows and bytes. The vanilla 1942 save as the United Kingdom: Finland "Source: Espionage [collected: 1
January 1942]", the Soviet Union "Time", the list of countries "…as of 1 January 1941.", the briefing's 53 newer
revisions and 33 new pages each with its source and day, ordered by it; the hash untouched. BlackICE's 1952 save as
Germany the same (Bulgaria Espionage, Sweden Time); a quarter played on from it with `headless … 1952.4.1 load=… enhanced
hash saves=… quarterly=q`, its save of 1 April: `intel_change` 3,210 rows - some 1,900 the first day, then about 14 a
day - where a row a month would have been 5,752; the record 32,373,323 rows before the quarter and 33,235,110 after
(957 and 979 MB in memory), the table 0.01% of it; Bulgaria, the Soviet Union and Sweden rendered, the hash untouched.
The midnights of ten days recorded and not (`noplaythrough`) the same on both saves. **The briefing by how things were
obtained, and a battle at its best-known country's day, 2026-12-12**, `intel=on`: the vanilla 1942 save as the United
Kingdom, "Pages fetched through espionage" Finland and two units, "Time passed by" 52 countries; BlackICE's 1952 save as
Germany 12 newer revisions, 200 pages new and 53 by time, the Second Bombing of Tokyo (`wiki://battle/187064`) seen at
16 July 1951, the United Kingdom's day, where it was Japan's 25 June, its revision line for line and "Source: Espionage";
on both the main page and `wiki://countries` line for line as the tool built before the change wrote them, the hash
untouched (`wiki.md`, section 10, *Checked*). **A country with no government, 2026-12-12**, `wiki://countries
wiki://discoveries wiki://main intel=on links all`, beside the tool built before the change: BlackICE's 1952 save as
Germany, `OMG` gone from "Standing" (70 of 71) and "Time passed by" (52 of 53), named behind the criteria's "[?]", the
main page's count 88 where it was 89, no other line changed; the vanilla 1942 save as the United Kingdom line for line
as before; the hash untouched (`wiki.md`, section 10, *Checked*).
`links` writes each link with its address (`<Poland|wiki://country/POL>`), and the page a year's fold or a timeline's
date names (`1940|wiki://year/1940`); a web link, one that opens in the browser, always with its address, with
`links` or without, as the window shows it on hover (`<forum|https://…>`; `wiki.md`, section 4, *About the
Wiki*); a section with no heading - a country's trivia, one list - no `##` line; a fold is written open or shut with all it holds, a timeline a line an entry, a
capped table or list with how many more it holds; a page's categories a last line, `[categories: …]`, then a page's
card sentence, `[card: …]`, and a war's squares, `[squares]` (`wiki.md`, section 5, *Cards and squares*); `details` writes
an entry's text to open whole (an event's, with the option chosen and what it did), not its first words; `all` writes
a table's every row, not as many as its cap shows; `events` the record's events fired by whether each has a page
(`wiki.md`, section 4, *Event*): how many events and firings are left out as hidden, and the most fired of each, with
the title as written and as localised, the text, the options, the picture and the countries it fired for (with `all`,
every one); `decisions` the record's decisions taken, each with its title, how often, who took it, and whether it has a
page or why not - no title in words, or none the game declares by its name (`wiki.md`, section 4, *Decision*): on
2026-12-05 the vanilla 1942 save, read from the install's root, 48 decisions each taken once, all with a page and who
took them not known (the record is older than its `by`); read from `tfh` alone, without the base game's localisation,
29 had no page - 20 with no title in words, 9 that the game did not declare. The infobox line names a page's flag (`/ flag GER`), and its second picture where it has one (`/ else GFX_terrainimg_urban`, a province's: `wiki.md`, section 4, *Province*). `maps=FOLDER` paints a page's maps as PNGs - in the two modes offered, mixed and factions, or the one a map names, where it painted four - and `html=FOLDER` saves each page as the Wiki menu's *Share*
saves it, its maps painted in their scenes' modes, else the mixed (by role at first), with their overlays as an SVG over them (`wiki.md`, section 5a) - in the light encyclopedia's colours, the tool having no window's look to hand it (`CWikiHtmlColours.Encyclopedia`; the vanilla 1942 save's Germany and main page, the style's colours as its first rule): on
2026-12-04 the vanilla 1940 save's First Battle of Pinerolo and Polish campaign, and BlackICE's 1942 save's Second Battle
of Zarasai and Soviet campaign (Stepan) - its labels 2,192,179 and 5,434,157 men in and beside its battles' provinces on
1 July 1941. `note=FILE`, given again for more, writes an article of the player's before any page is made, named as the
file and holding its text, to try the editor's markup and templates without the window (`wiki.md`, section 8.1) -
markup the page cannot read is written `[red: … - why]`, a card `[card: …]`, a rule `----`, a list's items with their
depth and number: on 2026-12-04 the vanilla run's 1942 save's sample page in 584 ms, its figures and red marks as
section 8.1 has them; after the markup was bounded the same day, 544 ms, and a hostile note of 64 kB on that save - a
row of 600 cells, a line of 60,000 `=`, bare addresses to no page, a list of map modes - in 25 ms: 64 columns and the
rest of the row red, the line words, each address and the modes red. A chart is a line, `[chart: …]`, its style where it is not lines (`[chart bars: …]`), its points with the
first's and last's figures, and what else it carries - a bar's days and each side's sum, a calendar's steps, the spans
shaded and days marked; a labelled chart's sum and highest point a line (`sums 28341818/15562255; highest 921346
1939.10.1/837573 1942.9.1`), and with `details` every point (`1939.9.1=619147/282831 …`) - a war's casualties by
month (2026-12-07, `wiki.md`, section 4), whose sums are the infobox's men: on that day every war of BlackICE's 1952
save with such a chart (1-5, 7-10, 12; war 6 fought in one month and 11 with no battle have none) and every one of the
base game's 1942 save (1-7) gave its infobox's two figures to the man, war 5 of the first 28,341,818 | 15,562,255 in
148 months and of the second 160,505 | 184,406 in 28; war 5's page 3,001 ms on a fresh record and 1,019 again, where
2,931 and 1,007 before the chart. The same day, a war's casualties to date (`[chart: Men lost to date; … last
28341818/15562255; …]`, its sums, of running totals, meaning nothing), whose last point is the infobox's men: every war
of BlackICE's 1952 save with a chart (the same ten) ended on its infobox's two figures, war 5's page 2,941 ms on a
fresh record; written with `charts=`, war 5's (`war-5-6.svg`) and the Winter War's (`war-7-6.svg`) looked at. A sparkline in running text `[spark: 49 points, 201/316]`. `charts=FOLDER` writes each chart
of a page as SVG standing alone, laid out as the saved page lays it out (`wiki.md`, section 5b): `war-12-1.svg`, the
page's first chart - `rsvg-convert` makes a picture of one. An order of battle's tree (`wiki.md`, section
5b, *Tree*) is written `[chart tree: Army; N boxes in L levels; as it opens W x H, S shapes, T ms; all open W x H, S
shapes, T ms; top > children]`, and with `charts=FOLDER` also as `<page>-<n>-open.svg`, the tree wholly open. A
page's filter bar (`wiki.md`, section 4, *Filters*) is written under its lead as `[filters]` and a line a
filter - `Kind (chips): All 7,811 · Land 2,071 · *Naval* 4,820 · Air 920`, the chosen in stars, a step in a `>`, a
list's first 12 choices and how many more (every one with `all`, each with its address with `links`) - then the
search box, what is shown with the link back to all, and in red what of the address was not read; an order of battle
is filtered by its address's query, `wiki://oob/USA?kind=land&type=armor_brigade` (quote it for the shell). On
2026-12-09, BlackICE's 1952 save: the USA unfiltered 112 ms, its page otherwise the same line for line as before the
filters, `kind=naval` 82 ms (315 of 2,698 units in service and 4,505 of 5,113 gone), `kind=land&type=armor_brigade` 84
ms (176 and 9), `name=patton` 95 ms (two in service: his Seventh Army, and a wing led by Oliver Patton Echols - one of
eighteen "2nd CAG" of one id, alone); Germany, annexed, `kind=land&status=destroyed` 70 ms (455 of 3,103 gone). On
2026-12-02, a 1936 game's save of 1 January 1942: a war's page in 74 ms, a battle's 49, a country's 14, a commander's 7;
a year's page 145 ms, the lists' index 109 (the first look at the categories of battles included), a category's 4, a
disambiguation page 195, a search for "berlin" 53.

`campaigns` (`wiki.md`, section 2) writes every war's campaigns - id, dates, battles, name, then the land
`[TAG/continent, attacker leader v defender leader]` - after the time the campaigns of every war took to make, three
times on a record read afresh with its battles worked out first, and the time of the grouping alone
(`CWikiCampaignGrouping.Of`). On 2026-12-07, Release builds run one after the other: BlackICE's 1952 save
(`"mod=BlackICE GitHub" player=USA`) 99, 40 and 75-87 ms for its twelve wars, the grouping alone 26-65 ms, where the
pair-and-lull grouping it replaced took 92-109 ms; the base game's 1942 save 26, 3 and 2 ms where 12, 3 and 3. The
side leaders, worked out only when a campaign's page or map asks, are not in it; for every campaign they had cost 33-72
ms more. Under each campaign its result as its infobox gives it, from its page made on a record with
no map, and how it was judged - `result: German victory  [Gained: 3-0 of 7]`, the provinces each side took of those
fought over (`wiki.md`, section 4, *Campaign*, *Its result*). Last, two lines: how many listed
campaigns' addresses open their own page, naming any that opens another war's, and how many titles two campaigns of
one war share (`wiki.md`, section 2, *A campaign's id*, *Named*). On 2026-12-09: BlackICE's 1952 save (`final1952`,
`"mod=BlackICE 15.1"`) "201 of 201" and "0 shared", where five of its campaigns at sea had opened the other war's page
and their result lines had shown that page's result (77983 "Inconclusive [Sunk: sank 3-7 of 10]", now 78815 "Allies
victory"); the base game's 1942 save (`package/review`) "49 of 49" and "0 shared", where two "Polish campaign (1941,
Western Poland, Plock)" were alike. A campaign at sea's warships now count its own war's engagements alone: nine of
BlackICE's count fewer (59852 "sank 69-18 of 87" to "68-18 of 86"), none of the base game's changes.
- **The base game's 1942 save**: 24 campaigns where there were 29, 1,228 of its wars' 1,424 land battles listed where
  1,312: Invasion of Ethiopia, of Nationalist China, of Shanxi; one Spanish campaign of 103 battles (land "SPA+SPR",
  the civil war's two lands one); war 5 by continent - Europe: Invasion of Poland (105), of France (110), Dutch campaign,
  Invasion of Belgium, Norwegian campaign (1940–1941) and (1941), Greek campaign, Invasion of Yugoslavia (70); Africa:
  Ethiopian campaign (1939–1940) and (1941), Libya, Egyptian, Anaghit Region and Sudan campaigns; Asia: British campaign
  in Asia (Burma), Egypt and the Middle East campaign (1940) and (1941), Invasion of Iraq; the Finnish campaign; one
  Soviet campaign of 163. Beside the prototype the rule was taken from: the same 24 ids and the same battles in all but
  the Spanish campaign, which it had as two, 26 and 73 battles.
- **BlackICE's 1952 save**: 132 campaigns where there were 120, 19,520 of its wars' 19,966 land battles listed where
  19,096. War 5's 64 by continent - Europe 39, Asia 14, Africa 10, Oceania 1 - from Invasion of Poland (109), Invasion
  of France (115), of Norway, of Belgium, of the Netherlands to the Italian campaign a year (1942–1943, 104;
  1943–1944; 1944–1945; ...), French campaign (1944–1945) (82), French campaign (1944) (37, Southern France), Belgian
  campaign, Dutch campaign (1944), and in 1949-50 Invasion of Italy, of Germany, of Bulgaria, of Romania, of Slovakia, of
  Hungary; in Asia the Federated Malaya, French Indochine, Philippino, Siamese and Burmese campaigns. War 12's 41: the
  Soviet campaign a year from 22 June 1941 (1,808 battles, then 1,549, 1,131 and 137 told apart by place, 1,450, 1,024,
  966, 950, 1,526, 1,156), the Khabarovskiy Kray campaign a year, Japanese, Romanian and Finnish campaigns, Invasion of
  Manchuria. Beside the prototype's 132: 130 ids the same, 120 with the same battles. Spain is one campaign (156, 245
  battles) where two (156 and 166, 54 and 189) - the civil war's rule; the Invasion of Germany of 1950 (179925) is 14
  battles where 102, closed by Germany's surrender of 26 March 1950, the 88 after it the German campaign (1950)
  (180905) - the prototype closed a campaign only at its land's country's first surrender in the war, here the rule's
  first after the campaign opened; 182989, a Japanese campaign of ten battles in 1950, where 180120 of 14; and eight
  one to three battles larger, the war's own engagements giving war 12 12,920 land battles where the prototype's dump
  gave each battle one war, 12,913.
- **Pages read**: `wiki://campaign/37248` opens the Italian campaign (1942–1943) (37137, 104 battles, 18 March 1942 - 8
  October 1943, "Location: South Europe, Italy", 1,198,724 | 2,368,953 men at most on 1 August 1943, two pockets, both
  at Ovada); `wiki://battle/37248`, the First Battle of Caserta, "part of the Italian campaign (1942–1943) of the War of
  German Aggression". `78047`, French campaign (1944): 10 June - 7 September 1944, "Southern France, France", Germany,
  Romania, Slovakia and Italy against the USA and France. `41714`, Soviet campaign (1942–1943): 1,549 battles, "Western
  Russia and Central Western Russia, Soviet Union", 8,574,935 | 6,507,389 men at most on 1 April 1943. `156`, Spanish
  campaign: 245 battles, "Castilla la Nueva, Spanish State and Spanish Republic". `8781`, Federated Malaya campaign:
  Japan against the United Kingdom, "Singapore region, United Kingdom". `179925`, Invasion of Germany (1950, West
  Germany, Heide), "... Germany surrendered on 26 March 1950." On the base game's save `1448`, Invasion of Poland:
  "Western Poland, Poland", "... a German victory. Poland surrendered on 4 October 1939."; `856`, Spanish campaign,
  "Andalucía, Nationalist Spain and Republican Spain"; `3743`, British campaign in Asia, "Moulmein Region and Pegu
  Region, United Kingdom". `wiki://war/5` on both saves: the campaigns' tables under "Europe", "Africa" and "Asia" (and
  "Oceania" on BlackICE), its box a row a continent. Of the old ids no campaign's now, the base game's 16 open 7
  campaigns and 9 times their war; BlackICE's 86, 77 and 9.
- **The strength row as a battle's** (2026-12-07, `wiki.md`, section 4, *Campaign*): each side's men at the start and
  its own most, dated. BlackICE's 1952 save: `176686`, Invasion of Italy (1949–1950), "528,224 men at the start, 582,835
  men at most (1 Jan 1950) | 1,778,810 men at the start, 2,665,263 men at most (1 Jul 1950)" where "Strength (at most,
  1 Jul 1950)" read "0 men | 2,665,263 men", the map still "as of 1 Jul 1950"; `37248` (37137) "223,795 ..., 1,311,696
  at most (1 Oct 1942) | 0 men at the start, 2,369,442 at most (1 Oct 1943)", the map 1 Aug 1943; `41714`, Soviet
  campaign (1942–1943), "5,225,054 ..., 8,574,935 at most (1 Apr 1943) | 4,779,577 ..., 7,265,721 at most (1 Jul 1943)",
  the map 1 Apr 1943. The base game's 1942 save, `1448`, Invasion of Poland: "481,120 men at the start, 567,017 men at
  most (1 Oct 1939) | 304,817 men at the start" (Poland never more in its span than at its start), the map 1 Oct
  1939.
- **The result** (2026-12-07, `wiki.md`, section 4, *Campaign*, *Its result*), every listed campaign of both saves.
  - The base game's 1942 save, 24: 8 closed by a surrender, 12 won on the ground, 2 inconclusive, 2 ongoing. War 1-3
    "Italian victory; Ethiopia surrendered", "Japanese victory; Nationalist China surrendered", "... Shanxi
    surrendered"; the Spanish campaign "Nationalist Spain victory" (1 and 57 of 79, the civil war's two "Spanish" by
    their names, as its battles); war 5 Invasion of Poland, of France and of Yugoslavia "Victory for the Axis; ...
    surrendered", of Belgium "German victory; Belgium surrendered", Invasion of Iraq, still dated "– present", "Italian
    victory; Iraq surrendered"; the Dutch campaign "Victory for the Axis" (21 of 21); the Greek, Egyptian, Libya and
    Egypt and the Middle East campaigns Italian victories, the Norwegian (1940–1941) German (3 of 7); the two Ethiopian
    campaigns inconclusive (0 and 2 of 14, none of 3), the Norwegian (1941) ongoing; the Finnish campaign "Soviet
    victory" (26 of 31) - read at its end before the war's last hour was kept, none of 31; the Soviet campaign ongoing.
  - BlackICE's 1952 save, 132: 21 closed by a surrender, 58 won on the ground, 53 inconclusive. `176686`, Invasion of
    Italy (1949–1950), "Victory for the Allies; Italy surrendered", as the Invasion of Italy (1950); `177970` and `179925`,
    Invasion of Germany (1950), "Victory for the Allies; Germany surrendered" and "American victory; Germany surrendered"
    (the second's belligerents the USA alone against Germany); `37137`, Italian campaign (1942–1943), "Victory for the
    Allies" (none and 12 of 43, a landing that held at Napoli), the Italian campaigns of 1943–1944 and 1944–1945
    inconclusive (7 and 6 of 19, 5 of 21), of 1945–1946 and 1946–1947 Axis victories (5 of 19, 6 and 1 of 11). Nearest
    the line: won with 26% (Italian, 1945–1946) and 28% (Italian, 1942–1943); inconclusive with 24.5% (German campaign
    (1950), 12 of 49), 24.1% (the Soviet campaign at Nyukhcha, 3 and 10 of 29) and 23.8% (Italian, 1944–1945); the Soviet campaign a year: 1941–1942 "Victory for the Axis" (598 of 894), 1942–1943 inconclusive (94 and
    20 of 525), 1943–1944 at Yelnya "Victory for the Comintern" (367 of 375) and at Nyukhcha inconclusive, 1944–1945
    "Soviet and allied victory" (166 of 396), 1945–1946 Axis (76 and 3 of 172), 1946–1947 inconclusive (36 and 5 of
    157), 1947–1948 and 1948–1949 Axis, 1949–1950 "Soviet and Mongolian victory" (377 of 489); colonial ones: the
    Ethiopian campaign (Italian East Africa) "Victory for the Allies" (19 of 26), Italian Somaliland "Victory for the
    Allies" (11 of 11), British Somaliland (1940–1941) inconclusive (2 of 24), French Indochine (1941–1942) "Victory
    for the Allies" (49 of 50), Federated Malaya inconclusive (3 of 25). The Winter War's two campaigns: the Finnish one
    a Soviet victory (10 of 14), the Soviet one inconclusive. Where the two adjectives of a civil war are one, a side is
    named by its country: "Spanish State victory" - as the battles are. Two at
    least: the Chinese campaign (1936, Ningxia) and the Khabarovskiy Kray campaign (1941–1942), one province of three
    and four, inconclusive.
- **Campaigns at sea** (2026-12-07, `wiki.md`, section 2, *Campaigns at sea*; section 4, *Campaign at sea*). Under a
  campaign on land that battles at sea joined, `joined at sea: 26 (5 air attacks on shipping), warships sunk 2-7: Sea of
  Crete 7, Gulf of Bomba 5, ...`; after a war's campaigns on land, `== war 5 at sea: ...` - its battles at sea, how many
  joined campaigns on land, how many in its listed campaigns at sea and in smaller groups, the raids counted of all -
  and each campaign at sea, `sea <id> <dates> <battles> <name> [leaders; air attacks on shipping; warships 109-74,
  convoy ships 324-1481 from 3791 raids]` (each side's losses, the first side's first) and its result, `[Sunk: sank 9-16
  of 25]`. The timing line gives the grouping on land alone and the battles at sea alone after it. Debug builds, one
  after the other: BlackICE's 1952 save made in 194-261 ms where 88-124 before, the grouping on land alone 72-147 ms
  and at sea 30-79 ms more - the rest the raids counted (about 40 ms, war 5's 33,610) and the names (about 25 ms, war
  5's coasts); the base game's 1942 save 27-66 ms where 3-24, at sea 3 ms. **No campaign on land changed**: the listing
  of both saves, the lines added left out, is the one written before, line for line.
  - **BlackICE's 1952 save**: 5,834 battles at sea counted by their wars' engagements; 222 joined 16 campaigns on land -
    the Invasion of Greece 26 (Sea of Crete 7, Gulf of Bomba 5, Central Aegean 4, ...), the Italian campaign (1941,
    Siracusa) 41, (1942–1943) 29, (1943–1944) 18, (1944–1945) 28, (1945–1946) 18, the Egyptian campaign (1940–1941) 26,
    Egypt and the Middle East (1941–1942) 9, the Spanish campaign 5, French Indochine (1940) 5, the Japanese campaign
    (1941–1942, South Korea) 4, the Dutch campaign (1949–1950) 4, and smaller. The Egyptian campaign is amphibious by a
    landing at El Iskandarîya on 13 October 1940, on its own land - British as the war began - so its 26 stay where the
    prototype's landing anywhere on the continent had them; the own-land rule drops the prototype's German campaign
    (1939–1940), Invasion of France, of the Netherlands and of Belgium (5 between them) and war 12's Soviet campaign
    (1944–1945) (13 in the Baltic and at the Danube's mouth), its landings on other countries' land. 69 campaigns at sea
    (the prototype's 66), war 5's 51 holding 4,852, 200 left in 83 smaller groups; 26,830 of its 33,610 raids counted.
    Names: the Mediterranean a year, two at once told apart by their zones - "(1941–1942, Gulf of Tunis)" and
    "(1941–1942, Coast of Cape Matapan)"; the North Sea "Naval campaign off Denmark and the Netherlands" (1939–1940, 330),
    "Naval campaign in the Devils Hole" (1941–1942, 432), "... off the Netherlands and the United Kingdom (1942–1943)";
    the South China Sea of 1939–1940 "Naval campaign in the Kagoshima Bay" (329), no coast as the war began holding
    three in five where the prototype's today's owners gave "off Japan and United Kingdom"; "Naval campaign off British
    Asia and Dutch East Indies"; "Eastern Atlantic campaign (1943)"; wars 7 and 9 "Baltic Sea campaign" (11 and 7, the
    prototype's single battle no longer alone with air attacks on shipping in), war 12 the Baltic, Black Sea and
    Mediterranean a year. Results: 47 won by the warships sunk, 22 inconclusive - the 1940–1941 Mediterranean 109 and 74
    lost of 183, the North Sea 1939–1940 40 and 43.
  - **The base game's 1942 save**: no battle at sea joins a campaign on land, as in the prototype - its AI landed 27
    times in six years and its island fights are smaller than ten battles. 18 campaigns at sea holding 948 battles, the
    prototype's figures with air attacks on shipping exactly: war 2 "Naval campaign off Japan and Nationalist China" (16);
    war 4 off Nationalist Spain (6) and a Mediterranean Sea campaign of three; war 5's 14, from the Mediterranean Sea
    campaign (1939–1940) (206, one where the prototype without air attacks had two concurrent namesakes) and (1940–1941),
    off France and the United Kingdom, off Dutch East Indies (1939–1940), (1940–1941), (1941), "off British Asia" a year
    (the prototype's "off United Kingdom", the coasts of Malaya and Burma), off Italian Somaliland, the Eastern Atlantic
    campaign; war 7's Baltic Sea campaign (12). 12 won, 5 inconclusive, one ongoing; 2,488 of war 5's 3,267 raids
    counted.
  - **Pages read**, BlackICE: `wiki://campaign/17282`, Invasion of Greece - "Battles at sea: 26", its losses "457,328
    men, two warships sunk | 185,816 men, seven warships sunk", a "Naval battles" table, its box's "Land" and "Naval"
    rows (24 of 54 and 24 of 26 shown); `wiki://campaign/13396`, Mediterranean Sea campaign (1940–1941): "Location:
    Mediterranean Sea", "Inconclusive", 424 battles, 3,791 raids, Italy, Bulgaria and Romania against the United
    Kingdom, Greece and the rest, admirals Ricci, Bonzano, Burduloiu against Ludlow-Hewitt, Courtney, Ruck-Keene, its
    map the Mediterranean's zones and 102 marks; `wiki://campaign/55811`, Eastern Atlantic campaign (1943), ten battles,
    one warship sunk; `wiki://battle/19147`, Eighth Battle of the Sea of Crete, "Part of the Invasion of Greece of the
    War of German Aggression", its box among the campaign's battles at sea; `wiki://war/5`, "At sea" after "Oceania",
    51 campaigns at sea in a table, the box's "Campaigns at sea". The base game: `wiki://campaign/1479`, Mediterranean
    Sea campaign (1939–1940), "Victory for the Allies" (16 and 9 lost); `2394`, Naval campaign off British Asia
    (1939–1940); `wiki://war/5`, its land tables as before and "At sea", 14. The maps, painted with `maps=`, show the
    zones fought in and the marks; the BlackICE Mediterranean's view runs from Gibraltar to the Black Sea and the Red
    Sea, its zones fought in reaching both.
- **A campaign's losses' band, its divisions lost at sea and its sides' names** (2026-12-07, `wiki.md`, section 4,
  *Campaign*, *Campaign at sea*; section 5a). Each campaign, on land and at sea, has a line more, `losses: Casualties`
  - the band over its infobox's losses - with `; divisions lost at sea 1-2` where it lost any (each side's, by the side
  its country was on as the engagement began); after every war, `== divisions lost at sea: 32, 15 in campaigns, 8 tied
  to no engagement`.
  - **BlackICE's 1952 save**: 120 campaigns "Casualties", 19 "Casualties and losses", 62 "Losses" (every campaign at sea
    that lost no division). Divisions lost at sea: 32, 15 counted in eight campaigns - the Italian campaign (1944–1945)
    0-1 (the Battle of Trieste's), the Mediterranean Sea campaign (1940–1941) 1-2, off Japan (1941–1942) 2-0, off
    Pacific Island Military Core (1943, Far Western Mariana Basin) 3-0, the Mediterranean (1945–1946, Skerks Channel)
    0-1, off Japanese Pacific Bases (1945) 1-0, off Dutch East Indies and Japan 3-0, the Mediterranean (1948–1949,
    Ligurian Sea) 0-1; eight tied to no engagement, counted in none; nine of battles in no listed campaign. Pages:
    `wiki://campaign/24650`, Mediterranean Sea campaign (1941–1942, Gulf of Tunis), "Losses", its map "Map of the naval
    encounters, as of 1 Jun 1942" keyed "Axis · Allies · Others · Sea zones fought in · Battle won by the Axis · Battle
    won by the Allies · Battle undecided" (until then "Battle won by Italy's side" under "Victory for the Axis"), "It
    ended in a victory for the Axis, the Axis' side having sunk 24 warships for ten of its own", "The Axis' side won 15
    of its battles and the Allies' side 24", its casualties' totals "Axis" and "Allies"; `13396`, "Casualties and
    losses", "109 warships sunk, 324 convoy ships lost, 1,129 air strength, one division lost at sea | 74 warships sunk,
    1,481 convoy ships lost, 616 air strength, two divisions lost at sea", keyed "Battle won by the United Kingdom and
    allies"; `17282`, Invasion of Greece, "Casualties and losses" (nine warships sunk in its battles at sea), keyed
    "Axis · Greece and allies · Others"; `1`, Invasion of Abyssinia, "Casualties", "36,128 men | 69,625 men"; `74799`,
    Italian campaign (1944–1945), "2,622,191 men, no divisions lost at sea, five warships sunk | 1,593,021 men, one
    division lost at sea, 11 warships sunk"; `37137`, "of the 43 provinces its battles were fought in, the Axis' side
    took none and the Allies' side 12".
  - **The base game's 1942 save**: 24 "Casualties", one "Casualties and losses", 17 "Losses"; two divisions lost at sea,
    one in a campaign - `wiki://campaign/1521`, Naval campaign off France and the United Kingdom, "one division lost at
    sea" on the United Kingdom's side, keyed "Germany · United Kingdom and allies", "Battle won by Germany", "Battle won
    by the United Kingdom and allies" - and one tied to no engagement. `1479`, Mediterranean Sea campaign (1939–1940),
    "Losses", keyed "Axis · Allies"; `1448`, Invasion of Poland, "Casualties", "The Axis' side won 103 of its battles and
    Poland two". `wiki://battle/1479`, an air attack on shipping, "Losses"; `wiki://battle/1448`, a land battle,
    "Casualties"; `wiki://war/5`, "Casualties and losses", its At sea note "... those lost by the Axis' side, then by the
    Allies' side".

`titles` (`wiki.md`, section 2, *Its name*) writes the time a record read afresh takes to work its battles
out, titles and all, three times; each kind's battles by form; how many titles are numbered, the tenth or later, with
a year or date, and with a former name; and with `all` every battle - number, form, title, former names, a tab apart.
Run on 2026-12-07, Debug builds, beside the same listing of the titles before (a probe on the previous build's
libraries), joined by battle number:
- **BlackICE's 1952 save** (`"mod=BlackICE GitHub" player=USA`): 53,966 battles in 582-1,109 ms, where without forms
  and former names 345-475 ms (3.5 s before the forms were judged from facts gathered once a battle). Forms: Liberation
  113, Fall 45, Siege 170, Defence 1,286, **Landing 24, Capture 179, Action 422** (of 1,597 at sea). 47,230 titles
  changed; numbered 38,545, **none the tenth or later** (16,844 before, the highest the 126th), the highest the Ninth;
  46,785 with a year or date; 25,187 with a former name. Captures: Battle of Zaragoza → Capture of Zaragoza; First
  Battle of Wuhan → Capture of Wuhan; Battle of Sevastopol → Capture of Sevastopol; Fifth Battle of Voronezh → Capture
  of Voronezh (1942); Fourth Battle of Dunkerque → Capture of Dunkerque (July 1944). Landings: Battle of Tánger →
  Landing at Tánger; Battle of Da Nang → Landing at Da Nang; 13th Battle of Cerignola → Landing at Cerignola; Eighth
  Battle of Lauria → Landing at Lauria (November 1945). Actions: First Battle of the Western Alboran Sea → Action off
  the Western Alboran Sea (1936); 13th Battle of the Gulf of Tunis → Action off the Gulf of Tunis (1943); 12th Battle
  of The Bosphorus → Action off The Bosphorus (August 1946). The year rule: 41st Battle of Jincheng → Ninth Battle of
  Jincheng (1941); 44th Bombing of Parchim → First Bombing of Parchim (February 1949); Third Fall of Amsterdam → Fall of
  Amsterdam (8 October 1944). No title begins in lower case; 793 air battles over a sea now say "the".
- **The base game's 1942 save**: 4,091 battles in 49-128 ms, where 16-77. Liberation 8, Fall 14, Siege 5, **Landing 4,
  Capture 38, Action 75** (of 369 at sea); 1,745 titles changed, none the tenth or later (233 before); First Fall of
  Amsterdam → Fall of Amsterdam (March 1940), Second → (April 1940); Battle of Shanghai → Capture of Shanghai; Battle of
  Salimau → Landing at Salimau; Battle of the Beibu Wan → Action off the Beibu Wan; Tenth Bombing of Valladolid → Third
  Bombing of Valladolid (December 1938).
- **Pages read**: the Capture of Shanghai (`wiki://battle/663`), the Landing at Salimau (`3606`), the Action off the
  Beibu Wan (`293`, in its campaign at sea's box and list as such), the Battle of Makale (1936) and (1939) (`2`,
  `1745`) and `wiki://disambiguation/Battle of Makale`, "Battle of Makale may refer to:" and its 15 battles in the
  order they began; `wiki://search/battle of shanghai`, its former name leading to the Capture; BlackICE's Capture of
  Sevastopol (`28523`), Landing at Da Nang (`32217`), Action off the Western Alboran Sea (1936) (`400`) and
  `search=battle of sevastopol`, a disambiguation of the Capture, the Siege and the Liberation, each by its former name.
  As of a past day: `wiki://battle/663@1937-11-15` "Battle of Shanghai ... has been fought ... since 14 November",
  `293@1937-09-10` "Battle of the Beibu Wan" in its lull, `2@1936-06-01` "Battle of Makale", none at Makale yet.

`grades` (`wiki.md`, section 4, *A battle's grade*) writes how many land victories over have each grade,
then the first 30 Pyrrhic ones - number, grade, title, the men each side lost, the engagements each won, and the most
men the victors had as their infobox gives them ("?" where the record cannot say) - and with `all` every land victory
so. Run on 2026-12-07, Debug builds, before and after a Pyrrhic victory had to cost the victors a third or more of the
most they had, the two listings joined by battle number:
- **BlackICE's 1952 save** (`"mod=BlackICE GitHub" player=USA`): 20,773 land victories. Before: Pyrrhic 4,474,
  decisive 10,188, close 322, ungraded 5,789; after: **Pyrrhic 894**, decisive 10,188, close 606, ungraded 9,085 -
  of the 4,474, 3,296 ungraded and 284 close, nothing else moved. Two victories' most is not known, both with no man
  lost. The victors' losses over their most run from 33.3% to ten times it, the middle 52%. Still Pyrrhic: First
  Battle of Holm Zirkovskij (June 1942) (`wiki://battle/41016`), 8,805 men lost to 3,545, of 17,168; Third Battle of
  Tarnopol (1944) (`86061`), 13,619 to 13,612 of 25,584, Pyrrhic before close; Third Battle of Niz (1942) (`41042`),
  42,568 to 5,076 of 84,661; First Battle of Mykolaiv (1945) (`107760`), 21,964 to 3,737 of 40,644; Second Battle of
  Sofiysk (1942) (`48259`), 3,410 to 1,079 of 6,527; Battle of Novaya Ladoga (1941) (`31791`), 43,661 to 4,063 of
  120,727; Battle of Tamala (1942) (`34431`), 16,245 to 13,862 of 47,276; Third Battle of Pervomaysk (1946)
  (`124781`), 5,899 to 2,064 of 17,692, the nearest the line; Battle of Cattenom (1939) (`6838`), 9 October 1939 to 31
  July 1940, 767,106 to 1,523 of 232,831. This save's Zaragoza of July 1936 is the Capture of Zaragoza (`156`), 17-25
  July, 46,400 men against 498, one man lost to 250: decisive, before and after.
- **The base game's 1942 save**: 1,417 land victories. Before: Pyrrhic 303, decisive 253, close 65, ungraded 796;
  after: **no Pyrrhic victory**, close 100, ungraded 1,064 - 268 ungraded and 35 close. The most any victor that lost
  more lost of its most was 15%, the First Battle of Kolki (1941) (`7589`), 1,225 to 725 of 7,998. The Capture of Jinan
  (`69`), 175 to 170, reads "Close Japanese victory"; the Battle of Dibre (`9`), 146 to 88 of 6,000, "Italian victory",
  "it meets none of the rules for a grade".

`ships` (`wiki.md`, section 4, *A battle at sea's ships*; `playthrough.md`, `battle_ship`) writes the
record's `battle_ship` rows and the days they span; how long the ships of every battle at sea take to work out; then,
of the battles whose ships the record kept and of those made out of their fleets, how many battles, ships, sunk and
damaged, and each battle's - ships, sunk, damaged, held the field, retreated, and for a recorded one the strength its
fire took against its ships' start less their end - the largest first, twenty of each, every one with `all`. Run on
2026-12-07, Debug builds:
- **BlackICE's 1952 save** (`"mod=BlackICE GitHub" player=USA`), recorded before the table: no row; 1,597 battles at
  sea in 258 ms, every one made out of its fleets - 25,725 ships, 683 sunk, 6,032 seen hit - none with no ship. The
  largest the Battle of the West Central Mediterranean Sea (1944), `wiki://battle/88133`, 186 ships. Pages read:
  `8478`, the Action off The Bälts - HMS York (Heavy Cruiser) and HMS Delhi (Light Cruiser) of the Mediterranean Fleet
  II against U-8, U-12 and U-6 (Coastal Submarine) of two flotillas, each below its fleet in the opposing forces; York
  "Damaged; held the field", Delhi "Held the field", the U-boats "Retreated", every figure "Not recorded" and the note
  saying so; `1281`, the Action off the Hangzhou Bay (September 1937), Ping Hai "Sunk by Nashi" as the infobox's one
  ship lost, the three Japanese destroyers damaged; `5579`, the First Battle of the Fisher Bank (1939), 128 ships, ten
  sunk on the infobox and in the table.
- **The base game's 1942 save played on three months** (`headless <install> 1942.4.1 load=final/vanilla/saves/1942.hoi3
  enhanced saves=... quarterly=naval`, two minutes): `battle_ship` 454 rows, 6 January to 1 April 1942, 6 kB of the
  23.3 MB save, its record written again word for word (`playthrough`); 401 battles at sea in 66 ms, 30 recorded - 403
  ships, 12 sunk, 105 damaged - and 371 made of their fleets, those before the load and those open at it. The run made
  twice gave the same twenty largest, figure for figure. The strength the fire took equals the ships' start less end in 17 of the 30; in the other 13
  aircraft over the same sea took strength off between rounds (the First Battle of the Coast of Cape Matapan (1942),
  `8854`, none taken and 163 lost, with an air attack on shipping there that day). Pages read: `9237`, the Battle of the
  Eastern Tyrrhenian Sea (1942), two engagements, RM Trieste "100 of 100 | 41.7 of 41.7 | 2 | Sunk by 64th Destroyer
  Flotilla", RN Vittorio Veneto "43.3 of 99.9 ... Damaged; retreated", the 27th Destroyer Flotilla "8.6 of 100 ...
  Damaged; held the field"; `8854`, its twenty ships "Undamaged", the British "retreated", the Italians "held the
  field".

`arrows` (2026-12-09, `wiki.md`, section 5a, *Battle*) writes how many land battles have a map, how many of those draw
an attack's arrow, the arrows by where they come from - land beside, the sea, land further off - and how many battles
draw attackers standing in the province beside its defenders; then the battles with no arrow by where their
attackers' land units stood as each engagement began (made in the province as it began, there before, beside on land
or at sea, further off on land or at sea, nowhere yet, landed or dropped in), six of each named - every one with
`all`, and with `details` four of each with their attackers' steps of the two days before. Run on BlackICE's 1960 save
(`"mod=BlackICE GitHub" player=USA`), Debug build, some 60 s over the 35,527 land battles:
- **Before** the sea and the province were placed (the tool as it was first written, reading the scene of the day):
  34,693 with an arrow, 834 with none - 561 attackers in the province, 142 at sea beside it, 48 further off on land, 31
  at sea beside and further off, and the rest several of these; `210610`, the Fall of Napoli, among the 142.
- **After**: 34,881 with an arrow, 646 with none; 48,310 arrows from land beside, 212 from the sea, none from a landing
  or a drop into the province; 1,126 battles drawing attackers beside the defenders. Of the 646, 406 attackers made in
  the province as it began or in the hour after, 159 there before, 48 further off on land, 33 several of these.
  `wiki://battle/210610` reads "markers 1 fascist_militia_brigade, 1 usa_third_id (words: 13,895, 16,198); arrows 1",
  view 43 x 28 where it was 60 x 40; painted with `maps=`, the American stack off the coast south-west of Napoli.

The Wiki's data round (4 December, `wiki.md`, sections 4 and 5), on the BlackICE master game's save of 1 January 1944
(`final1952`): `wiki://unit/131350` titled "I. Ustaška divizija", the page, its saved HTML and the saved file's name
with "š" and no control of 0x80 to 0x9F, and `search=ustaska` finding it; the Fourth Battle of Zinkiv
(`wiki://battle/68942`) "10,094 men at the start, 29,361 men at most | 5,898 men at the start, 28,726 men at most", the
Defence of Zinkiv (`66836`) 9,989 and 17,689 against 18,250 and 29,868; `wiki://country/OMG`'s *Beside the world* "Not
ranked" in every row, Germany's "3rd of 71" in industry with Bhutan the lowest, not BlackICE, its note "among the 71
countries that held land then and had a government ... BlackICE is not ranked: its files declare no minister, so it
has no government."; the neutrals "Of the 85 countries that have held land and had a government in this playthrough, 18
have never been at war". A probe over the same build: Random article's pool 69,712 pages, where it had been 168,788,
the 99,076 units left out every one an empty fleet; six units that held something are still titled "#id". Of every
country of the two installs - 107 BlackICE tags on that save and 101 on the base game's 1942 save - only `OMG` and `REB`
declare no minister, and `REB` holds no land; Luxembourg (41), Tannu Tuva (12), Bhutan (19) and BlackICE's Nanjing
(10) are ranked.
A hint, the text behind a "[?]" (`wiki.md`, section 4, *Notes and hints*), is written `[?: …]` where the window prints
it pinned - after its section's blocks, after its block - or inline after its run, paragraphs apart by " / "; a printed
note stays `(…)`. When the notes became hints (4 December 2026), the pages before and after were set side by side on
the base game's 1942 save (299 pages: every list and record page, four of each other kind) and BlackICE's 1944 save of
the 1952 run (341): every line but the notes the same - but an ungraded victory's "rules below", now "rules for a
grade", and the main page's "Did you know", drawn afresh each time - and of the notes, 352 and 382 whole in a hint or
printed, the rest the sentences meant to go ("A heading sorts by its column.", "A day's square opens its page.") and
the splits; the divisions lost at sea of both records print that a division with no carrier is from an older record,
and BlackICE's `wiki://province/1861`, more than 500 units through it, "The first 500 by when they came."
A strip of maps laid out otherwise than one frame under another says so, `[shown as: slider; steps: At its start ·
Most land held by the Axis · …]` - its layout and its moments' short names - over its frames, which are written as
before (`wiki.md`, section 5a). **One picture a section** (2026-12-04), set beside the pages before it on the vanilla
1942 save: 59 pages - the seven wars, eight countries, a unit, a province, 19 campaigns and 23 pockets - the same text
line for line but the 56 `[shown as: …]` lines (seven wars a slider, the countries that once held more a switch, the
campaigns a slider, the pockets a row); saved with `html=`, every frame still in the page, as a gallery
(`<div class="maps gallery">`) where there are two or more.
A war's map frame writes the sides as they stood at its moment, `[map: …; sides then: The Axis · The Allies]`, the
infobox's moment too (`wiki.md`, section 5a). `find=TEXT` runs find in page on each page given, as the window finds it,
a table with a gallery read as its boxes: `[find 'X': N places]`, then a line a place in the order Next goes to them -
which text of which part (`Runs`, `Caption`, `StepName`, …), a table's row, what it is inside, and the words around it.
On 2026-12-04, the sides named as they stood: on the vanilla 1942 save, war 5's moments all "The Axis · The Allies" and
its course "… joined the war on the Allies' side", no longer "Germany's side · United Kingdom's side" at its start;
war 2's start "Japan's side · Nationalist China's side", then "The most land held by the Axis, 11 January 1938: 666
provinces", its end "As it ended, 12 January 1938" as the page dates it (11 January until then); war 6 "When it
ended, the Soviet Union's side held all 35 provinces that passed between the sides", where it had said "held none and
Finland none". On BlackICE's 1944 save of the 1952 run, war 5 "The most land held by the Allies, 17 November 1943:
4,351 provinces", Poland's government in exile no longer naming the side; the day of 3 September 1939 "Canada joined
the War of German Aggression on the Allies' side.", and of the 6th Australia; Germany's *Beside the world* hint "… among the 71 countries
that held land then and had a government …" and printed "(BlackICE is not ranked: …)", the mobilisation race and the
neutrals likewise "(BlackICE is not counted: …)"; `find=Since 1` on Germany's page the two boxes' "Since 12 May 1941 ·
964 days" and "Since 10 Jan 1941 · 1,086 days", and `find=National Socialist` on the vanilla Germany seven places,
rows 0, 1, 8, 3, 4, 7 and 6 - the boxes' order, not the table's.

The Wiki's maps across the seam (2026-12-07, `wiki.md`, section 5a): `maps=` on the BlackICE master game's save of 1
January 1952 (`final1952`, `player=USA`), the build before and after. The infobox line `[infobox map: view X,Y WxH]`
gives the framing: the Philippine Division (`wiki://unit/4936`) `view 1188,0 3240x2160` before - the Atlantic to India -
and `4390,0 3240x2160` after, running 2,014 past the map's 5,616: Manila to Detroit over the Pacific, its slider the
same. The 43rd Sub Navy (`unit/49710`), the 246th and 181st Ftr Air wings and Momyer (`leader/606366`) moved so too;
Hawaii's division, the 6th AV Navy, Katagiri, Wake Island and the Soviet Union left about their land; European units,
Spruance, the USA, Japan and the base game's 1942 units as before, two of their pictures byte for byte.

**The Wiki's maps in the client** (2026-12-04; not a SaveCheck command: `--perf=` with `--screen=wiki:` and
`--wikitry=`, steps `wait:`, `contents:`, `end`, `home`, `go:`, `back` and `mapstep:`, the optimised build). Under
`--perf=` the renderer writes each picture drawn, its time on the main thread, each let go and each strip, and the
`--perf` line the memory - the managed heap and its full collections, the engine's, video and textures, objects and
nodes - and each frame's length by the wall clock (the engine's delta, smoothed, had shown a frame of a third of a second
as a tenth). BlackICE's 1944 save at `wiki://war/5`, the War of German Aggression, its view the world (3,240 by 2,160
map pixels), in a window of 1,040 by 760: the infobox's map 324 by 216, the fronts' 915 by 610, all in the factions' mode.
Before, with its fronts a column of four:
- the page opened: the infobox's map 812 ms on the main thread, a frame of 960 ms;
- scrolled to the fronts: two pictures, 487 and 403 ms, a frame of 632;
- twelve seconds at the page's end and back: both let go and made again, 301 and 439 ms, a frame of 604; the infobox's
  again on the way up, 327;
- fifteen seconds on Germany's page and back: the infobox's 290 ms, the fronts' 358 and 397, a frame of 549;
- held, with the infobox's and two fronts' pictures: the engine's memory 702 to 714 MB against 476 to 483 with none, video
  memory 852 to 896 MB against 767, 75,004 objects against 46,114 and 33,669 nodes against 19,236 - each world-sized
  picture some 75 to 100 MB of the engine's, 9,600 objects and 4,800 nodes.
After (the fronts one slider, pictures kept with their page and stripped once drawn, the raster cut on its own thread):
- the page opened: the infobox's map 159 to 211 ms (its effects' shaders made the first time), its raster cut beside
  the frames in 20 ms;
- scrolled to the fronts: one picture, 98 to 103 ms;
- twelve seconds at the end and back: nothing drawn again;
- fifteen seconds on Germany's page and back: the infobox's 86 to 92 ms, the fronts' 87 to 90;
- a step of the slider 22 to 29 ms; a step more than twenty seconds after the last, the picture stripped and aimed again,
  90 to 116 ms;
- a picture stripped: under a millisecond on the main thread, the frame after it 16 to 19 ms, its meshes and materials
  freed a thousand a frame. Freed at once they held the next frame 55 ms; freed by asking the node for each child by
  its place, each ask went over all the children left, 32 ms a frame of 400 falling to nothing;
- held: with both pictures stripped, the engine's memory 489 MB, 46,146 objects and 19,248 nodes - each picture its
  render target and lookups alone.
Frames of 500 ms or so come about once in ten seconds in both runs whatever the Wiki does, the clock stopped and no full
collection among them - not the maps'; not looked into here.

A country's life (4 December, `wiki.md`, section 4): the base game's 1936 game, its save of 1 January 1942 - Poland,
annexed on 4 October 1939, "changed its laws 16 times" (20 with the four the game adopted for it the next day) and
researched 51 levels to 1939, not 58 to 1940; Slovakia "has changed its laws ten times" (not 14), its laws held from its
forming on 26 March 1939, its research 22 levels (not 192, 170 of them what it was formed with) and no first in the
world; the year 1939's firsts lose Slovakia's 31 and ten more that some country held as the record began (the history
files agree: Basic Four Engine Airframe in Germany's, Japan's and four others', Trade Interdiction Submarine Doctrine in
Germany's and the United Kingdom's); the mobilisation race seven countries at War Economy from the start, not nine,
Slovakia and Nationalist Spain "Formed"; Germany's page of 9 March 1938 "fell from 92.4% ... to 91.7%" beside its table's
91.7%; Canada joining on the United Kingdom's side, Siam against the United Kingdom and once, its puppet made on 9 March
on its page and in the papers; war 5's commanders flagged Italian, Japanese and, on its page of 1 January 1940, French.
BlackICE master's 1945 save: Lebanon "Formed 8 Nov 1943" in the race, not "Start" - but that cell was still wrong, Basic
Mobilisation told held from its forming: Lebanon, formed by an event's answer at midnight, had what it was formed with
written at the next midnight and counted as its own (corrected the same day, below). The video's walk of the base game
from September 1939 to December 1941: "Finland joins the war against the United Kingdom", not Poland.

The record's capitals, commanders' countries and start levels (4 December, `playthrough.md`, sections 2 and 3):
`headless <install> 1938.1.1 enhanced hash saves=...` and the same with `noplaythrough`, 730 of 730 midnights the
same, 146 s recorded and 140 s not; the 1938 save 13.1 MB, its record 0.99 MB, 262,307 rows - `capital_moved` 100,
`technology_start` 2,186 in 5 kB - read back and written again the same, word for word. BlackICE (`mod="BlackICE
GitHub" player=BOL setup=...`): a new game to 11 January 1936, its first save's record 106 capitals as it began and
5,189 levels in `technology_start` (12 kB of a 29.3 MB save); a new game to 2 October 1936 (192 s), past the Spanish
Civil War's events, which declare both Spains' capitals: `capital_moved` 108 rows, the 106 and the two moves, the 1
October save's record read back and written again the same; the Republic's page "governed from Madrid" to 13 July and
Valencia from 20 July and today, its paper "The Madrid Chronicle" for the week of 5 July and "The Valencia Chronicle"
for that of 13-19 July, the Spanish State "Not formed" on 15 July and governed from Burgos on 20 July; the 1939 save of the master game, recorded before the
tables, loaded and played to 2 April 1939 in 108 s - its 1 April save's record 1,551,092 rows, `capital_moved` the 106
written as it was loaded and no `technology_start`, read back and written again the same. With the lifetime's two
fixes, on the master game's 1945 save: Lebanon "researched 91 technology levels between 1943 and 1944" (453 before),
its laws "changed nine times", Basic Mobilisation from 20 November, the first cabinet Riad as-Solh's from 8 November
1943 to 1 January 1944 (the tag's old ministers' one day before), the race's cell "20 Nov 1943"; Abyssinia "until 27
June 1936" and its laws changed once (until 17 July and five times before). On the base game's 1942 save, war 5's
Ruoff and von Kempski flagged German, not Italian; on its 1940 save, France's page of 1 January 1938, its capital "Not
recorded" - a record from before the table.

**`nostatistics`** turns the lobby's rule to collect statistics off for a game the tool plays - `headless`, `profile`,
`reload` and the bombing trial - as a host turns it off before Play: the statistics and the playthrough record are not
kept, and a save loaded with `load=` has its record dropped (`CPlaythrough.FollowRule`; `playthrough.md`, section 1).
On 4 December, after the record came to follow the rule: `headless <install> 1938.1.1 enhanced hash` and the same with
`nostatistics`, **730 of 730 midnights the same**, every part of the hash, so neither the rule nor the record reaches
anything machines must match. The base game's save of 1 January 1942 loaded and played to 1 April with `saves=...
quarterly=q`, with the rule on and with `nostatistics`: the 1 April save 23.4 MB with `collect=yes` and its
`openhoi_playthrough` block, and 17.2 MB with `collect=no` and no block. The client loading each (`--load=`, with
`--screen=wiki` asking for the Wiki): with the rule off no W in the screen's corner and no window; with it on, the W and
the Wiki on its main page.

The events' pages (4 December): on the base game's save of 1 January 1940, 70 events fired 563 times, none hidden;
the Anschluss's pages (`wiki://event/1101`, `1102`) in 29 ms and 1 ms, the picture `gfx/pictures/events/anchsluss.tga`;
search finds the two by "anschluss" and the three of Munich by "munich". BlackICE master's game of 1936-1940 (its 1940
save, the AI's own): 1,345 events fired 17,145 times, 1,294 with a page, 51 hidden - 3,802 firings, `OMG`'s utility
events most (two "buildings tech variable based event" 1,460 times each, "Whatever" 306, "air bases bonus" 244,
"HIDDEN TECHS" 122); "Pause Trading", fired 4,366 times for 67 countries, in 66 ms; the page of `OMG` itself, whose
history worded every firing's effects from the game today, from some 18 s to 64 ms.

The pages after the review of 4 December, on the base game's save of 1 January 1942: the Siege of Punakha as of 1 May
1941 "13 April 1941 – present", "Ongoing" (it had read "ended in a Bhutanese victory", 21 days before it went on); the
27th Air wing, lost in the third of its three defeats, "was three battles, from the First air battle over Dover … its
last battle", not "the present one"; `wiki://compare/1900-01-01/1941-01-01/country/GER` and `…/2000-01-01/…` no page;
the 35. Infanterie-Division's history 27 months, not 73, and its infobox "5,918 men on land, 1.2 times what it lost
there" (its assignments' days were right already: 12 January to 26 April 1940 is 104 in a calendar of no 29 February); the memorial of war 5 28 months, from September 1939; the Squadrone Panigaglia's
fourth patrol with the battle that sank it; November 1937's shipwrecks "Raids on convoys sank one convoy ship in the
month - one transport, in one raid"; `wiki://main@1937-12-01`'s hook and the 14. Hoheishidan's "Main article" led to
`wiki://story/undefeated/1874@1937-12-01`, a page; the main page of 1 January 1936 "Countries and lists" with no
empty "Great powers"; the Kinu "the Kinu". BlackICE's save of 1945: the mobilisation race "The Spanish Republic was
the first to reach it".

The papers and lists after the final review of 4 December, set beside the build before it. The base game's save of
1 January 1942: `wiki://list/longest-battles` "Bombing of Admiralty Islands | 18 Nov 1941 – present | Ongoing | 45"
(43 before, to its last raid); the German paper of 29 December 1941 leads with the Fourth Battle of Krzywicze, "ended on
21 December" and over on the 28th, which the issue of 22 December no longer carries; the Slovak paper's HMAS Canberra
"sunk by the 18 Kaigunkugekiki no Hikodan"; the sweeps "von Förster beat Eliseev". BlackICE's 1945 save: the British
paper of 26 December 1944 leads with the Fourth Battle of Cherbourg, a city's battle ended on 21 November and over a
month later, its "From the fronts" 15 battles won; Caen, ended on 21 December, waits for an issue of January; the
British paper of 18 March 1940 "RN Giulio Cesare (BB) (RM Giulio Cesare)", not "the rm giulio cesare".

The galleries (4 December, `wiki.md`, sections 4 and 5, *Galleries*): a table with a gallery is written with `[gallery]`
after its headings, its rows as before. Set beside the build before them, with `links all`, the base game's save of 1
January 1942 - Germany, Luxembourg, Tannu Tuva and Germany as of 1 June 1939 - and BlackICE's of 1 January 1944 -
Germany, Tannu Tuva, the helper OMG and Germany as of 1 June 1940: every line the same but the Government's and the
Laws' headings, which gain the mark. The saved Luxembourg of 1942: its ten offices from the start first - the head of
state, the head of government, the army's, the navy's and the air force's chiefs - then the five filled on 12 July 1940
in the files' order, Pierre Krier and Emile Speller each in two boxes; its laws Civil, Education and Training from the
start, then the four changed on 15 March 1940, Economic Laws "Before: War Economy (to 15 Mar 1940)", "changed four
times", the chain of four on hover.

A war's sides at the hour (4 December, `wiki.md`, sections 4 and 5a), on BlackICE's `final1952` save of 1952, set
beside the build before. War 5, the War of German Aggression:
- the infobox's casualties "28,332,133 men, 1,333 warships, 8,449 convoy ships | 15,551,002 men, 1,163 warships, 17,042
  convoy ships", where they were "19,837,691 men | 24,045,444 men"; both sides' total the same, 43,883,135;
- Italy's 6,399,046 men lost in land battles, all under "Poland and allies" before, now 6,371,912 under "Axis" (3 Aug
  1940 – 19 Jun 1950) and 27,134 under "Allies" (from 19 Jun 1950); Hungary, Romania, Slovakia, Manchuria, Bulgaria,
  Croatia, Saudi Arabia and Yemen split the same way;
- the lead "14 countries were on the Axis' side and 58 on the Allies' side. Slovakia, Hungary, ... changed sides in it
  and are counted on both", where it said "five countries were on Japan's side and 58 on Poland's";
- the campaigns' "Won" the right way round - Roma 12–154, Rethymno 133–285, Koprivica 16–1 - where almost every one
  read "0–N";
- the map's step "The most land held by the Axis, 10 March 1943: 3,278 provinces; sides then: The Axis · The Allies",
  where it was "Germany's side at its largest ... sides then: Germany's side · Slovakia's side";
- Croatia's gain from Yugoslavia 57 provinces, not 56: a country's side before it first joined is now the side it
  first took, not its last.

War 11, the War of Italian Aggression: its lead "... In all, 46 countries were on the Allies' side; Italy stood alone.
It ended on 19 February 1950. Its battles were counted in the War of German Aggression, ...", where it said "after no
battles"; no casualties band and no attrition; `battles/war-11` leading with the same sentence, its squares "Its battles
counted in the War of German Aggression". Pocket 93: its first frame "Counters: the divisions of Italy's side beside it
on 5 Nov 1946, each stack's men as of the month's turn before, 1 Nov 1946. The trapped are not drawn: 135 divisions
were found in its land at that hour, not the 137 the record counted", the mixed stack at 4868 in the encircler's side's
shade; in its second, 4917 (9 German divisions, 2 Italian) in the shade, 4962 (the USA's 79) in #6b8e23. Italy's page:
"War of German Aggression | With Germany | 3 Aug 1940 – 19 Jun 1950 | Changed sides", then "With the Allies | 19 Jun
1950 – present | Ongoing"; its attrition, 1,657,019, on its page alone. The base game's save of 1 January 1942, wars 1
to 8: no country changed sides, so every figure of men, ships, convoys and the air the same as before; the Attrition
column and sentence gone; sides of more than one country named by faction ("12 countries were on the Axis' side and 22
on the Allies' side"; "Comintern" in the Winter War and the 2nd War of German Aggression), one country's by itself ("won
by Italy, then by Ethiopia"); the navbox's rows "Axis" and "Allies"; the paper of 2 September 1939 "entered the war on
the Axis' side ... and ... on the Allies' side".

Then the country page's enemies and the squares' side read at the page's hour, with `player=ITA` on the 1952 save:
`country/ITA` today "It is at war with Japan and Finland."; as of 1 January 1945, on the Axis' side, "with Poland, the
United Kingdom, France and 41 other countries"; as of 1 July 1950 "with Hungary, Japan, Romania and two other
countries"; war 5's squares the Allies' today ("23,395 battles · The Allies' side lost 15,551,002 men in land battles"),
the Axis' as of 1 January 1945 ("12,404 battles · The Axis' side lost 11,837,370 men in land battles"), the Allies' as
of 1 July 1950 ("23,051 battles · ... 15,152,387 men"). Every page the same before and after - those, `links`, and
`country/ITA`, `war/1` to `war/8`, `country/ITA@1940-01-01` and `war/5@1941-06-01` of the base game's 1942 save: a
past day's page reads a record cut at that day, so the side joined last was already the side at the hour, and today's
is the side now. The change makes the page ask for the side at the hour rather than lean on the cut.

A battle's units read in their owner's camp (5 December, `wiki.md`, section 4, *Battle*; `playthrough.md`, section 3,
`battle_unit`), on BlackICE's `final1952` save of 1952, set beside the build before: `battle/96377`'s Axis order of
battle 20 rows, where it was 44 - the 24 at its foot Soviet attackers given a second row on the defenders' side by a
record written before the fix, each with "–" lost; its headings and every row above them the same. The base game's
1942 save: `battle/9` and `battle/46` the same as before.

The second polish round (6 December, `wiki.md`, sections 4, 5a and 5b; section 7 there lists every page looked at). On
the base game's 1942 save: `province/1861` in 256 ms with the search's index made for its hatnote - "For other uses,
see Berlin (disambiguation).", State Berlin, Region East Germany, Continent Europe, the picture `provimg_1861.dds` else
`GFX_terrainimg_urban`, "History (1936 – 1942)" with Units and Airfield; `disambiguation/Berlin` "Berlin, a province of
Germany, in East Germany" and "Berlin, a province of the USA, in New Hampshire"; `leader/17`, the commander Berlin,
with the hatnote; battle 1448's map "as it began" with two arrows, 1461 (Bielsko Biala) "at its largest, 6 Sep 1939",
8,995 Axis men against 8,863, and 1451 (Djibouti) "at its largest, 4 Sep" with three; pockets 1 to 3 captioned ("one
division, 5,701 men as of 1 Aug 1937", Villa Bens "none of its divisions found"); `siege/1` no page once the siege's
page went, and after the old address was made a redirect "Yangyuan pocket" (no "Redirected from" line, no siege
there) and `talk/siege/1` "Talk:Yangyuan pocket"; `versus/country-GER-SOV` with its total row, sortable; 229 warships
sunk in the lists of shipwrecks. On BlackICE's 1952 save (`player=USA`): the two Berlins "..., in East Germany" and
"..., in New Hampshire", where both read "a province of the USA"; `province/1861` "History (1936 – 1952)" with the
capital story "Berlin, the capital of Germany, has changed hands four times ..." above the owners' table and 877 units;
battle 96377 "at its largest, 9 Jun 1945: 12,864 men of the Soviet Union attacking, 80,348 men of the Axis defending",
two arrows, one from an engagement not drawn, and battle 177745 "at its largest, 8 Jan 1950", both leads naming their
campaign; pocket 30 "As it formed, 3 Nov 1941: 76 divisions, 633,753 men as of 1 Nov 1941." (the record 94) and "Its
last stand, 15 Jan 1942: none of its divisions found in its land.", pocket 93 135 and 79 divisions, pocket 34's lead
ending "The siege of Novgorod, worth two victory points, lasted 101 days: it passed to Germany on 2 March 1942." with
the longest-siege story, and `province/909`'s hatnote and the list linking it; `ship/81716` (Bismarck) "Lost when its
country was annexed, 26 March 1950", the lists of shipwrecks 2,678 warships where 2,772 (March 1950 30 where 42, May
1941 48 where 50); `battle/64813`'s "one ship" with "Gneisenau (BB)" under it; `versus/country-GER-SOV`'s casualties
48,093,367–96,692,015, Germany's *Enemies* row for the Soviet Union; `country/SPR`'s losses and replacements 15 points,
January 1936 to March 1937 (192 before), `country/USA`'s 192 unchanged; war 5 "(12 years, 4 months)", war 11 "(9
years, 6 months, 16 days)" and "Ended by the event The Allies accepted"; campaign 37248's infobox map first "With the
most men about its battles, 1 Feb 1945", 4,612,402 and 2,150,716, and after the campaign's own fix "The campaign map
as of 1 Feb 1945." beside "Strength (at most, 1 Feb 1945)" 2,150,716 | 4,612,402 men (it read "at start, 1 Mar 1942"
319,714 | 46), its slider's steps "As it opened · 1 Feb 1945 · As it ended"; on the base game's 1942 save every one
of 20 campaigns with a peak row inside its dates, 7325, still fought, "at most, 1 Nov 1941". `wiki://oob/USA`, asked twice: 2,567 boxes in 6 levels;
as it opens 701 x 286 units, 153 shapes, 0.1 ms (8 ms the first time, the code's first run); all open 77,290 x 1,006,
37,941 shapes, 2.7 ms (25 ms the first); the page 127 ms the second time; on the base game's 1942 save
`wiki://oob/GER` 234 boxes, as it opens 3,627 x 504, all open 8,356 x 878. The search's index, which the "For other
uses" hatnote's names are made with: about 0.4 s on BlackICE's 1952 save (its disambiguation page 469 ms cold, 19 ms
once made), well under 0.1 s on the base game's 1942. `html=` and `maps=` on campaign 3351 and war 1 of the base
game: two modes painted a map, the infobox's in its mixed. With `maps=`, the scenes' timing (`TimeScenes`) takes a
battle's scene too since that day: on BlackICE's 1952 save, the release build, a battle's map placing its units by
each road read once and halved (`wiki.md`, section 5a), battle 111221's scene 6 ms where it took 189 and its page made
warm 306 ms where 488, 111222 5 ms where 165 (page 200 where 344), 144924 4 where 84 (195 where 251), 108579 6 where
54 (122 where 163); the six battles' infobox pictures byte for byte the same.

Men rounded once (7 December 2026, `wiki.md`, section 4): BlackICE's 1952 save, `player=USA`, `wiki://country/USA` -
the War of German Aggression's men 7,119,376 where 7,113,984, the figure a probe summing the same rows exact gave; the
enemies table's Germany 7,083,208 and 15,984,418 where 7,077,306 and 15,979,534; the losses by cause's total
32,700,761 where 32,700,757. On the base game's 1942 save Germany's casualties by war 37,293 and 45,387, a total of
82,681.

A country's casualties by war whole (7 December 2026, `wiki.md`, section 4), the same save's `wiki://country/USA`:
"War of Italian Aggression[?] | – | – | – | –", the [?] the war page's "Its battles were counted in the War of German
Aggression, …"; "Beside others in the War of Japanese Aggression and the 2nd War of German Aggression | 236 | 2 | 0 |
58"; "Outside any war | 45 | 0 | 0 | 0"; the total 7,119,658 men, 406 warships, 3,327 convoy ships and 313,678 air
strength - the men the probe's sum of the USA's land losses in every war, the air strength its wings' losses to combat
and to bombing, 240,898 and 72,780, as the probe gave them - and the lead "losing 7,119,658 men in its battles on land,
406 warships in battle and 3,327 ships from its convoys".

A country's coming and going (7 December, `wiki.md`, section 4, *Country*), every tag of each game's `countries.txt`
asked at once. On BlackICE's 1952 save (`player=USA`), the eight countries formed in play each with the script that
formed them: `country/SYR` "It held no land as the game began, and came into being on 3 March 1946, when it was
released from France by the event Syria Gains Independence." and "Formed: Released from France, 3 March 1946" (BlackICE's
`FRA_new_events.txt`, event 32501: `release = SYR` and a `secede_province` for each province, the release giving them
all), Lebanon on 9 November 1943 by "The Independence Of Lebanon", Burma on 1 April 1937 and Iceland on 19 February 1950
by decisions, Slovakia, Croatia, the Spanish State and Vichy France by events ("when Italy ceded land to it by the event
Begin the creation of Croatia"); ten of the seventeen annexations told with their scripts ("Luxemburg ... annexed by
Germany through the event Annexation of Luxembourg", its land handed over an hour before by the same event and not told
twice); no country lost all its land and came back, and none was gone but by an annexation. On the base game's 1942
save, Mengkukuo by a decision and Slovakia, Nationalist Spain and Vichy France by events; Estonia, Latvia and Lithuania
"annexed by the Soviet Union through the event Ultimatum - Estonia Accepts Annexation" (each its own of the three
answered in one hour), "The last of its land passed to the Soviet Union earlier that day by the event Ultimatum From
the Soviet Union."; six of nine annexations with their scripts.

A battle's commanders the most involved (7 December 2026, `wiki.md`, section 2, *Its commanders*): BlackICE's 1952
save, `player=USA`, `wiki://battle/144924`, the Fifth Defence of Gioia Tauro - "– | Baer, Joseph Augustus" where now
"Fehn G., Krause, Reischle | Baer, Joseph Augustus, Barker, Ray Wehnes, Hickey, Doyle Overton", the attack opening
"under Brenner", and a head-to-head of Fehn G. and Baer, 12 battles; `111221`, the First Defence of Gioia Tauro, 1,000
engagements, "–" for the Axis where Scheller W., Stumme, von Niebelschütz, the Allies' Bragdon first as before;
`132043`, Siderno, Axis "–" where von Chappuis first, the Allies' Valgas Neves where Row; `2`, Hancheng, one engagement,
the Republic of China's "–" where Chen Anbao; `wiki://campaign/37248` Snejdarek, von Sponeck H., Meindl | Baer,
Bragdon, Stayer where Scheller W., von Sponeck H., Fehn G. | Prentiss, Stayer, Baer. The base game's 1942 save: `23`,
the Siege of Addis Ababa, "Dalmazzo, Tellera | –" where "Tellera, Dalmazzo, Volpini | Abba Mersa, Balcha, Hapte
Mariam"; `1`, Rocca Littorio, "– | –" where "Fikremariam | D'Oro"; `6891`, the 15th Battle of Barentu, Dickinson first
where Lafont Chabert. A probe over every battle beside the old rule: BlackICE 19,234 camps of 53,966 battles named
where "–", 4,029 another first, none the other way; the base game 1,693 and 134 of 4,091 - and every commander a
battle's infobox names has the battle on his page, where 7 and 8 had not, each named in one still being fought.

When a commander enters service (2 December): BlackICE 15.1's headless game of 1936, its 1938 save - Germany's 2,014
commanders, 1,180 not in service, every one of them with a day his history puts him in it ("From 1 Jan 1939" for
Rommel), and Wever, who left in 1936, "Until 4 June 1936"; its 1941 save - 661 not in service, 655 with a day still to
come and six who left, Rommel "Since 1 January 1939" and "entered service on 1 January 1939, as Maj. General". The
vanilla game to 1940: Auleb and Behlendorff in service since the days their history names, Bader since the start, Kluge
to enter service on 1 January 1942.

## `reload`

`OpenHOI3.SaveCheck reload <install> [date] [hours after] [player=TAG] [standin=TAG | standin=none] [setup=FILE] [decision=NAME ...] [answer=EVENT:OPTION ...] [save=FILE] [groups=N] [examples=N] [enhanced] [between] [midbattle] [midland]` is the
check of the rule on a whole game's replay below: a new game with the install's Lua run to the date (1 February 1936
by default), written as a save, the save loaded as a second game, and the two set beside each other field by field -
every object either holds walked by reflection, the AI's own state with the rest, each path that differs told once
with its count and examples - as loaded and again as entered, then hour by hour for the hours given (48 by default),
the hash's parts and the first figures they part on. On 2026-11-14, saved on 1 March 1936 with `groups=5000`: 154
paths as loaded and 297 as entered, every one under an entry of `docs/enhanced.md`, *A whole game's replay*, or one
of the two of ours `savegame.md`, section 20, names, the
check leaving out its own noise (`CReloadCheck.Skipped`; `savegame.md`, section 20), the two games parting in the
first hour. On 2026-11-21, 229 paths as loaded and 391 as entered - 263 and 451 before that day's first-frame AI pass; sorted again that day, 218 and 380 with a modifier set beside its like by key, three paths under no entry listed since (`savegame.md`, section 20). Run it after adding anything the game keeps, and list what it shows lost.

With `between`, orders are run between the last hour and the save, as a paused player gives them - Germany put at war
with Poland, the first division renamed, the first fleet disbanded - and with `enhanced` the record's open hour, what
the next hour will tell of them (`playthrough.md`, section 5), is written for the game played on and for the loaded one,
and said to be the same or not. On 2026-12-02, `reload <install> 1936.3.1 3 enhanced between`: the same - a war begun,
five units and six brigades changed or gone, two units told gone, five ships sunk unseen - and after three hours
`war_started`, `war_side`, `unit_renamed` and `ship_sunk` alike, 42 of 45 tables row for row, the other three parting
with the games. With the open hour not set back, as before it was kept, the loaded game's was empty and those four
tables lacked the war, its two sides, the renaming and the five ships: 38 of 45.
Later that day the open hour was set beside the loaded game's **entry for entry** - each unit with its owner, province,
higher unit, leader and name, each brigade's unit, each war's sides - where it had been a summary of counts and unit
numbers, which a wrong name, parent or side would have passed; and `between` first calls a country into the first war
going on, one the record knows - Germany where it may be called, into Italy's war on Ethiopia at that date - so that
the open hour's war part, a known war's sides as the last hour saw them, is exercised: before, it read "0 wars' sides
changed". The same: 16 entries alike, war 1's sides among them, and after three hours `war_side` alike with Germany's
joining, 42 of 45 tables row for row, the same three parting with the games. Its control, the war part not set back
after the load: "16 entries against 15", "straight on only: war 1: attackers ITA; defenders ETH", and `war_side`
parting at its first row of the hour - Germany's joining war 1 lost - 41 of 45.
Of the three, `unit_parent` was read that day, and it is not the disbanded fleet: the war drops Poland's Lwów theatre
with its headquarters, its 3rd Army Group is left at the top of the order of battle, an orphan, and Poland's pass waits
at its gate (`agents.md`, 2.2). The game played on puts it under the Warszawa headquarters in its second hour, the
gate's sort at the first posting the order; after the load, entering's two passes do it before the first hour - so the
record holds `5492 -> 0` and `0 -> 5490` straight on, `5492 -> 5490` after the load, and the army group
under the same headquarters in both from the second hour - still marked an orphan in the one played on alone. A French army disbanded between the hours the same: its four corps under another headquarters an hour sooner. The
save is right in both - the orphans written at the top of their countries' trees and read so; what parts is entering's
passes and the gate's `theatres_changed`, which a load clears, both the original's (`savegame.md`, section 2), and the
mark of an orphan, which no save holds (`theatres.md`, section 10; `docs/enhanced.md`, *A whole game's replay*).

Since 2026-12-03 `between` also sends the first air unit to win the air where it stands, which the record's orders
(`unit_mission`) tell at the next hour - an entry of the open hour - and with `enhanced` the record's open damage and
bombing in the battles of other kinds than land being fought (`playthrough.md`, section 5) are set beside each other
entry for entry. **`midbattle`** plays on from the date, hour by hour for up to ten days, its orders drained, until such
a battle is fought with damage dealt in it, so that the save has some to keep. That day: `reload <install> 1937.9.1 3
enhanced between midbattle`, a bombing over China open, two entries alike and the open hour's 16; the games part in
the first hour, the bombing ending in it told by each with its own hour's damage, 42 of 48 tables row for row. On 1936.2.1
none was fought at an hour's end in ten days. `"mod=BlackICE GitHub"` at 1936.6.1 with `between`: 18 entries of the open
hour alike, 44 of 48 tables, the four parting with the games (`unit_moved`, `unit_parent`, `battle_started`,
`unit_mission` - an AI's air unit sent an hour sooner after the load).

Since 2026-12-04 the open damage set beside each other includes the record's tallies of the land battles being fought -
each side's sums, each factor, each tactic and day (`playthrough.md`, section 5) - and **`midland`** plays on, as
`midbattle` does, until a land battle is being fought whose tally has both sides firing and a tactic picked. That day:
`reload <install> 1936.2.1 3 enhanced between midland`, on to 11 February 3:00 with a battle in Ethiopia open: 15 entries
alike, its tally among them, and the open hour's 16; the games part in the first hour, 48 of 53 tables row for row, the
four new tables among them, the other five (`unit_moved`, `unit_parent`, `battle_started`, `battle_country`,
`unit_mission`) parting with the games. Asked for a battle a full day old, both sides firing, it found none open at an hour's end in twenty
days from 1 February; the tally kept over a save a day and more is the tests' (`PlaythroughBattleAnalysisTests`).
Again that day after the open part came to list the land battles a save from before had open and those with no tally
(`legacy_land`, `partial_analysis`; `playthrough.md`, section 5), the same command: 15 entries of the open damage alike,
the open hour's 16 alike, 49 of 54 tables row for row and the same five parting with the games - the lists empty in a
game made on this build, so this shows they change nothing else; their being kept over a second save and load is the
tests' (`PlaythroughLandDealtTests`, `PlaythroughBattleAnalysisTests`).

Since 2026-12-07 the open damage set beside each other includes each ship of each battle at sea being fought, with its
figures so far, and the battles at sea that keep none (`battle_ship`, `open_battle_ships`, `partial_ships`;
`playthrough.md`, section 5), and **`midsea`** plays on, as `midland` does for up to thirty days, until a battle at sea
is being fought whose ships the record keeps, one of them hit. That day, the base game: `reload <install> 1939.9.10 3
enhanced midsea`, on to 10 September 5:00 with one such battle open: 272 entries of the open damage alike, the open
hour's 6 alike, the record's block written by both the same word for word (1,753,469 characters, `ships_kept` and
`open_battle_ships` among its keys); the games part in the first hour as every reload does, 51 of 64 tables row for row,
`battle_ship` among them, the other 13 parting with the games. About twenty minutes.

Since 2026-12-08 `between` also sends the first division standing still that may march to a province beside it, which
the record tells setting out at the next hour (`unit_set_out`, from the open hour's `headings`; `playthrough.md`,
sections 2 and 5), and the open hour's entries include each heading. And of each table that parts, the rows of the
first hour after the save are set beside each other as sets - told by both, straight on only, after the load only -
so that what the open hour carried over is told apart from what the games did differently. That day, the base game:
`reload <install> 1936.3.1 3 enhanced between`: the open hour's 21 entries alike, unit 26's heading 0 among them; the
record's block written by both the same word for word (260,839 characters); 58 of 65 tables row for row; of
`unit_set_out`, the first hour's one row straight on told by both, and 115 after the load only - the loaded game's AI
ordering its divisions in its first hour, as `unit_moved` (5 rows by both, 9 after the load only) and `unit_mission`
(1 and 11) show it: the games part in the first hour. About two minutes.

**`standin=TAG`** plays both games as that country, the AI in a person's place (`headless.md`, section 6), and
`standin=none` as nobody's; with neither, the country the mod's `common/openhoi_headless.txt` names - no save holds it,
so the check gives it to the loaded game as the tool does. Its `player=` is a person's country, as before. On
2026-12-03, set beside the same game with `standin=none`: the base game saved on 20 January 1936 as Germany's, 264 paths
as loaded and 415 as entered against 266 and 417, the families the same but which of a trade route's figures part;
BlackICE saved on 10 January 1936 as `OMG`'s - `Black_ICE` taken, the AI modifiers given - 1,436 and 1,938 against 383
and 677, the most of them the theatres' areas walked deeper in a world that now differs, and **one family the game
without the stand-in does not show: `CCountry.CoreHomeIc`**, Germany's 243.250 straight on and 251.750 loaded - the
figure worked out in its IC's day, which no save keeps and the load works out again from the provinces as they then
stand; in this game something had moved them since, which was not looked into. Not the stand-in's own: a figure the
save does not keep, met in a game that moves more (the worklist's *Loose ends*). The games part in the first hour either way, as every reload here does.
`setup=FILE`, `decision=NAME` and `answer=EVENT:OPTION` set it up as `headless` does: the decisions taken in the first
game before its first hour, the answers given to both (`headless`, *The set-up as a list*).

**Two kept answers left out** (2026-12-12): what the making of a province's modifier keeps between makings
(`CGameState.ProvinceMaking`) and the supply network's working arrays (`CGameState._supplyScratch`), both made again
on demand to the same figures, are on `CReloadCheck.Skipped` with the other caches. The base game's `reload
<install>`, saved on 1 February 1936, then tells 254 paths as loaded and 383 as entered, as main's build does; with
the two not left out it told 256 and 385, the two more being those and nothing of the game's.

**A faction's order** (2026-12-13, `savegame.md`, section 14): a member's seat and the two counters seats are drawn
from are on `CReloadCheck.Skipped` - a load counts them again from one - and each faction's members in their order, the
leader first, are set beside the other game's as `faction[NAME].members`. The base game's `reload <install> 1936.1.10
3`: no faction path, 233 paths as loaded and 488 as entered, the games parting in the first hour. **The order kept over
a load**, BlackICE: the research copy of the 1946 save of the game of 2026-12-11 with the Axis named Japan first, as
the game played on had it, loaded and written again with `write` - its Axis written Japan first; that file played to
1946.1.5 with `headless ... load=FILE inspect=GER hash`: Germany stays in exile, its progress 0, through the four
midnights, nothing annexed; on the build before, the same file loaded with Germany at the Axis's head, Germany came home,
its progress 1000 at the first midnight, and it surrendered and was annexed at the second. A save of that game as it
was written, Germany first, loads as it did: `profile <install> 3 save=<1960 save> warm=1 hash`, the end hash and the
record's digest those of the build before.

## `supply`

`OpenHOI3.SaveCheck supply <install> <savegame>` checks the supply network against what a
save says of it, with the save's own owners, controllers and capitals, so a save of any
day will do: the provinces marked `out_of_supply_days` are ours that draw on no depot -
the same 4,400 in the saves of 1 and 8 January and 20 April 1936 - and the provinces
marked `capital` are ours that are a capital or beside one, 402 and 400. It also says
where the supplies lie in each network, which is all a save has on which province a
depot is (`docs/mechanics/supply.md`, section 9). With `release=PRK:JAP` after the save it
is a trial instead: the country is given its cores out of its master's land as a puppet
and the check says who then draws on what - the three states watched in
the original are `release=PRK:JAP`, the same with `release=KOR:JAP` after it, and neither.
Run it after touching
`lib/OpenHOI3.Sim/Supply` - and the start-date check too, since home production, the
`overseas` modifier and where a unit may be placed all ask the same areas.

## `supplybench`

`OpenHOI3.SaveCheck supplybench <install> save=FILE [count=N] [checkkept]` (2026-12-13) times the supply network's
making as a peace's midnight asks for it: the save loaded, then up to N occupied provinces (300 by default) handed back
to their owners one at a time, the network made again after each with the AI's areas carried over, as the game does.
It tells each hand-back's time with its making - mean, median and most - the making's parts, and a digest of
everything every making gave (`CSupplyDigest`: each province's depot, distance, hops and area, each area's holder,
provinces, ports, neighbours, flags, group and AI grouping, each group's depot and areas), so two builds that make the
network differently are set beside each other on one line. With `checkkept` every making is also made from nothing
beside it, a difference thrown. On BlackICE's 1960 save that day, 300 hand-backs: a making 3.89 ms before the network
remembered its last making and 2.11 after, the digest `B678245040A4E4FD` both, and with `checkkept` nothing thrown
(`docs/performance.md`, section 30). Run it after touching `CSupplyNetworks` or `CSupplyScratch`.

## `convoyways`

`OpenHOI3.SaveCheck convoyways <install> save=FILE [rounds=N]` times the search for convoys' ways by itself: a
save loaded, every convoy's way of every country looked for again, ten rounds of it by default, and the middle round told
for all countries and for the slowest eight. It gives a digest of every way the original's search finds, so two builds are
set beside each other on one line; then the same with the choice `convoy_sea_marks` on and no mark made, **which has to be
the same digest**; then each country avoiding the 40 seas it uses most, the home harbours, and the danger's day
(`docs/mechanics/ownconvoys.md`, sections 3 and 4; the times are in `docs/performance.md`, section 56). On 2027-01-01, on the saves
of 1 January 1940 and 1944 of a BlackICE game nobody played, the digests were `CA6B15BCFADD4D92` (982 convoys) and `5D927CD19B9B9A33` (773) before the search took
marks, after it, and with the choice on. Run it after touching `CConvoyRoute`, `CConvoyWays` or `CRouteScratch`.

## `convoylook`

`OpenHOI3.SaveCheck convoylook <install> save=FILE [tags=TAG,TAG] [losses] [define=NAME:VALUE ...]` says in words
what the AI would do for its convoys today (`mechanics/ownconvoys.md`, section 9): the save loaded, the three convoy choices
turned on, one look taken for each country and its commands run - the seas marked, by their names and danger, the convoys
turned, from what way to what, the ships at risk before and after, what a second look at once would change, and how long each
look and its commands took. A save made without the choices holds no danger, so a look at it is one as a war begins, by the
enemy's harbours alone; **`losses`** fills the danger from the record of raids in the save, as it would stand had it been
kept, in `headless` too; `ways` writes every convoy's way, sea by sea. **`define=`** sets a figure of the `military` defines for the run, in `headless` too. `never=SEA,SEA` closes those seas and says what the map would
ask before, where each convoy through them sails then, and where once they are open again. Three more looks at the record:
`raids` tells each country's raids by year, by the escorts to a province and by the nearness of enemy harbours; `raiders` the
convoy attack of every fleet and wing that raids or patrols today; `dump=PREFIX` writes the seas its convoys use with their
danger and nearness, and every raid, to set an earlier save's danger beside a later save's raids.

**`watchmarks`**, with `headless`, writes a line for every midnight a country's marks or own convoys changed, and at the end
how many came back within three months of being taken off, and how many raids met own convoys.

What they gave is in `mechanics/ownconvoys.md`, sections 4, 9 and 10, and the time the looks took in `docs/performance.md`,
section 56.
**Recorded and played back**, on 2027-01-01: BlackICE from 2 January to 11 February 1940 with the three choices and the AI marking seas,
saved and loaded on 25 January, `recordreplay` and `replaysave ... hash`: 40 of 40 midnights the same; and again after
who made a mark was kept, 2 to 25 January over a load on the 14th: 23 of 23. And without the three
choices the games are still main's: 61 of 61 midnights of the base game and 59 of 59 of BlackICE's, as under `markseas` below.

## `markseas`, a switch of `headless` and `reload`

`markseas` (`CToolSeaMarks`) gives every country with convoys something of its own to keep, by the commands a
player's clicks post: the 30 seas most of its ways go through avoided, the next one never to be entered, and its first
convoy its own. It wants a game with `convoy_sea_marks` and `own_convoys` - `with=` each
- and for a recording a save that has them already, since a playback starts from the save. Run it after touching what
`ownconvoys.md`, section 6, has saved.
The results below are of a build where an own convoy could also be told how many ships to keep, here 3 transports and 1 escort.

On 2027-01-01, `reload <install> 1936.1.20 48 enhanced with=convoy_sea_marks with=own_convoys markseas between`: 400 seas of
19 countries and 15 own convoys, Germany at war with Poland since that hour, and **not one path of them among those that
differ as loaded** - what differs of the convoys, `TransportsWanted` and its like, is worked out again each day as before.
And BlackICE's game of 1 January 1940, 1,498 seas of 50 countries and 23 own convoys, `recordreplay` from the 2nd, saved and
loaded on the 11th and played to the 21st: played back by `replaysave ... hash`, **19 of 19 midnights the same**.

**With orders given as the game runs**: BlackICE's game of 1 January 1941 with `markseas`, 1,367
seas of 47 countries and 21 own convoys, saved on the 3rd and played on from there with ten orders of `convoyorders=`
in two months - own convoys made and ended, numbers changed, seas marked and cleared.
Recorded with `recordreplay` and played back by `replaysave ... hash`: **60 of 60 midnights the same**; saved and loaded on 1
February between, the chain of two recordings **60 of 60** (a playback that crosses a load holds two games: give it 5 GB). As machines:
`twomachines ... 1941.2.10 load= frames client=ENG convoyorders= clientorders=`, Britain the client's with nine orders, one
of them refused, and the host giving Italy's and Japan's: **38 days, every midnight the same and alike at the end**; and
`joinmachines ... 1941.1.16 1941.2.10 load=` with the same orders, the client joining with the 21 own convoys and the host's made: **25 days the same**.

**The same with the AI's part too** (`with=convoy_ai`, a release build), the
same game and orders, shorter: recorded for a month and played back, **30 of 30 midnights the same**; saved and loaded on 18 January between,
the chain of two **30 of 30**; `twomachines` to 23 January, orders from both sides, **20 days the same**; `joinmachines`, the client joining
on 12 January, **20 days the same**. The AI's countries took nearly all of the switch's marks and own convoys away again in their looks, 89 seas and 2 own
convoys being left; since then it leaves alone what a player made. With the three choices off, a week: 7 of 7 midnights main's. **A build for debugging stopped in two of these runs**, where an
event of `on_unit_lost` fired in an hour whose playthrough look is read beside the AI (`CTick.RunHour`: `COwnOnActions.RunHourly` comes before
`EndLookAside`, and `CPlaythrough.Told` throws). It is no fault of the convoys: main has the same lines. A release build does not look.

**The whole of it on main as of 2027-01-01** (1e750f86e; release builds, the same game, BlackICE
on its master of the day, 348a6ccab5). *Without the choices*, each midnight beside a build of that main: the base game from 1 September 1939,
faithful 45 of 45 and `enhanced` 30 of 30, BlackICE's game of 1 January 1941 31 of 31. *With all three*: a month recorded and played
back 30 of 30, and the chain over a save and a load on 18 January 30 of 30; `twomachines ... frames` with orders from both sides 20
days and `joinmachines` from 12 January 20 days, every midnight the same. **A player who drops out and comes back**: `joinmachines ... 1941.1.31
1941.2.8 drops=1941.1.14 client=ENG`, Britain's player gone after eleven days with three own convoys, the numbers they keep and 34 marked seas, Britain
the AI's for seventeen days, and he back from the host's save: **all of it as he had left it**, the two games the same each midnight before and after, and his next
orders taken. What he finds besides is what the AI added meanwhile, no convoy and 63 more seas to avoid, which are his to take off.

**Without the numbers**, on 2027-01-01: a BlackICE game with the three choices, nobody playing, saved on 29 April 1942.
`twomachines ... 1942.5.8 frames client=ENG` with orders from both sides, 9 days, and `joinmachines ... 1942.5.5 1942.5.9
drops=1942.5.3`, Britain's player gone and back: every midnight the same and the two games alike at the end, his convoys and marks as he left them.

**The games without it**, on 2027-01-01: main's build and this one, `headless ... hash`, each midnight alike - the base game
from 1 September to 1 November 1939, faithful, 61 of 61, and `enhanced`, 61 of 61; BlackICE's save of 1 January 1940 to 1
March, its own choices and none of these, 59 of 59.

## `supplypass`

`OpenHOI3.SaveCheck supplypass <install> <start-date savegame>` checks the carrying of
supplies: it makes the units as the save has them, with the save's laws, ministers,
technology and mud, runs what the original runs before a game's first hour - a day, the
filling of the provinces, a day - and sets every province's supplies and fuel beside the
save's: what lies there, what was asked of it and what passed through it, today and
yesterday. 184 of 234 networks agree in every province and every figure (204 of 234 on 2026-11-21); the rest differ
where the original's AI has a unit on the move or has moved a share, and in Moscow's, whose
garrison is the save's since factions' modifiers apply, and whose network differs for a reason not found (`docs/mechanics/supply.md`, section 17). **The same run sets the convoys it made beside
the save's** and should say 261 of 261 on every line and 20 of 20 countries, **and the
money and resources lying in every province**: 88 of 88 harbours to the thousandth, and
49 of 49 capitals that somebody else holds within a fiftieth
(`docs/mechanics/convoys.md`, section 12). `network=<depot's number>` after the save prints
one network province by province, `country=<tag>` one country's day and `convoys=<tag>`
one country's convoys that are not the save's. Run it after touching the pass, the draw,
where supplies are made, the filling or anything under `lib/OpenHOI3.Sim/Convoys` - and
after touching the order of an area's provinces or harbours, which the convoys hang on.

## `supplyledger`

`OpenHOI3.SaveCheck supplyledger <install> <savegame | from=DATE> [days] [TAG,TAG] [dump=FOLDER]` is a look at where a
country's supplies go over a stretch of days: each midnight its stockpile, what lies in the provinces it holds, the
day's ledgers, what its provinces were asked for and passed and how many were asked for more than they can pass, and at
the end where the goods lie. On 2026-11-15, from the 1941.12.11 bookmark, Germany's stockpile 29,674 to 1,996 by 31
December and its provinces 29,571 to 66,676 (2026-11-21, twenty days: 29,604 to 16,492 and 28,194 to 65,669) (to 15,504 and 66,444 with the unit AI side by side), nothing lost - the original's throwing back of demand behind a narrow road
(`supply.md`, section 12.1). Run it when a stockpile empties in a long run.
Never copy a savegame, or anything from one, into the repository; a formula measured from
it goes in the spec marked *measured*, with the figure it reproduced.

## `startfigures`

`OpenHOI3.SaveCheck startfigures <install> [arcade]` sets a new game beside the original's own **with no savegame**:
it makes a new game of 1936 here, Germany played and nothing ordered, the install's Lua for every other country, and
sets it beside the figures the original's own such game holds, which the specs list with how anybody with the original
finds them again - `mechanics/stockpile.md`, section 3, for the Normal game mode, and `mechanics/supply.md`, section
19, *Measured*, for Arcade. At the first screen, each of the eight great powers' stockpile of supplies and of fuel,
its free transports and escorts and its convoys; with `arcade`, its usage of supplies, of fuel and of every other good
and how many of its convoys are supply convoys too, and then Germany's stockpile and free transports 4, 11 and 31
midnights on. A figure that is one game's - the supplies the Normal filling leaves five of the eight, which the
original's own runs part in - is told apart as `known`, and as `CLOSED` should ours come to meet it, to be taken off
the list. It ends 0 where every other figure is the original's, and 1 on a miss. On 2026-12-21: **Normal, 35 of 35**
and the five known - the United Kingdom's 256.514 over, the original's own two games of that day's reading being
where ours is and six convoys to British India the difference (`mechanics/stockpile.md`, section 3), the rest within
the original's spread or near it; **Arcade, 84 of 84**, Germany's 14,207.767 supplies and 9,444.810 fuel on 1 February among them. Run on with
the Arcade days counted as a plain 173.661 supplies a midnight, it said the 31st was off by 0.040, a destroyer
flotilla's upgrade being done by then, which is how a miss was seen to be told. Run it after touching what a new
game starts a stockpile with, the two days before the first hour, the unit's draw, where supplies and fuel are made,
the filling, the making of convoys or a country's usage - and, the figures being the unmodded game's, with no mod laid
over the install.

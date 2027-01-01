# The worklist

The project's working notes: the staged plan, what is next, what was left, and a detailed account of what
is built. `readme.md` is the overview for players and contributors; this file is what a working session
starts from. Keep *Next up* and *Loose ends* current: when a piece of the plan lands, move it out of
*Next up* and into *Where things stand*; when something is deferred, it goes under *Loose ends*.

## The plan

Agreed. Each stage ends with something that runs.

| Stage | What gets built | Done when |
| --- | --- | --- |
| 1. The world on screen | Provinces, adjacency, terrain, countries and start-date ownership read from an install; a political map with pan, zoom and province picking | The map of the start date is on screen. **Reached** |
| 2. The clock and the economy | The hourly tick with its daily and monthly passes in the original's order; every state change as a command; IC, resources, manpower, production, research. The interface runtime arrives here, with the top bar as its first screen | A 1936-1948 run completes headless with totals that are plausible against a real savegame. **The clock, the command queue, fixed-point numbers, buildings, laws, ministers, technology levels, each country's IC, its home production, what its stockpile starts with, its six shares of IC and what consumer goods and supplies do with theirs, its leadership with what its four shares make, research and manpower are in and checked against savegames, and so is the interface runtime with the top bar and the production and technology screens; of what needs units, reinforcement, upgrades and the build queue are in (stage 3), with the four windows a unit is ordered from** |
| 3. Units and war | Orders of battle, units on the map, movement, land combat, supply; then air and naval | Two countries can fight a land war to a result. **The unit types and the orders of battle are in: every brigade, ship and wing the base game starts with, holding what the original gives it on the first hour, checked one by one against a savegame. So is what a unit draws each day - supplies and fuel, the men who go home, reinforcement and upgrades - checked brigade by brigade two days on; and the officer ratio with what it does to organisation, hour by hour, checked the same way. And the build queue: what a unit costs and takes, the day's work on it, and the unit that comes out, checked against five saves of one game over four months - with the division designer and the ship, air and brigade builders that order one, read out of the original and not yet looked at beside it. And the units are on the map: a counter for every unit that is not in port or at its base, stacked by province, and the menu a finished unit is placed from. And land units move: an order by a right click, a route found as the original finds it, and an hourly march at the original's speed over the original's distances - every one of the map's 83,596 edges checked against the cache the game keeps of its own. And a selected unit has its panel. And fleets and air units are sent about: the port and the airfield on the map a docked fleet and a grounded wing are picked by, the window of orders a right click brings up, a move and a change of base, the range, and the sea's own distances - all 17,621,016 of them checked against the cache the game keeps of them, and the sailing and the routes against savegames. And land units fight: a unit walking at an enemy starts a battle and fights it from where it stands, the front and the reserves, the hourly round with its damage, the side that gives way and falls back, the province taken, and the delay an attack leaves - read out of the original and not watched, there being no savegame with a battle in it. What a leader does to a battle is not in yet. And units are supplied: a network of depots, the day's carrying province by province, and convoys across the sea - the network set against three savegames province for province, the carrying against a fourth in 184 networks of 234, and all 261 of that save's convoys made again way for way. And fleets fight at sea, the first of five pieces of air and naval combat: the sighting, each ship's own distance, who it shoots at, sinking, breaking away and falling back - read out of the original and not watched, like the land battle** |
| 4. Politics and script | Events and decisions with their triggers and effects; diplomacy, factions, politics, espionage, occupation, revolt | The base game's events load with no unknown key and fire on schedule. **The first half is reached: every event and decision of the base game is read, with no unknown key** |
| 5. AI | The planning and scoring layers, last because they consume everything else | A whole game runs with no human player. **Reached 2026-11-20**: the full 1936-1948 headless run of that day, every country's AI at work and nobody playing, threw nothing, had no Lua error and no goods or manpower below nought; its replay parted from its recording at midnight on 19 July 1942, which `CAiEntry.Prepare` mended (`replay.md`, section 3), and the run's three leads are in *Loose ends*. The last of the AI's named gaps - its strategic bombing and nukes, and the war's end in a captured base and a landless country - were built, and a run to September 1938 after them was clean (`headless.md`, section 4). **The tech and production ministers are in: every country nobody plays researches, sets its sliders, builds and places its units by the install's Lua** |

Two notes on stage 1. The province bitmap turned out not to need a cache: it is read in
about 120 ms. And `docs/mechanics/map.md` lists the things about the map that are not
established - among them that the terrain rule comes from modding experience rather than
from the executable.

Four choices sit under all of it:

- **The base game first, mods second.** Their Finest Hour on its own is the target until
  it works; BlackICE then becomes a third layer over it, and a much harder test.
- **Fixed-point numbers.** Values are held in thousandths, as the original stores them,
  so that the simulation is deterministic and rounds the way the original does.
- **Every change to the game state is a command.** Nothing mutates the simulation
  directly, which is what lets a run be replayed and, later, shared between players.
- **A written mechanics spec comes before each system.** The reverse engineering
  write-ups mix formulas with addresses, so each system gets a spec of its own here -
  formulas, ordering, rounding, caps, no addresses - citing the write-up it came from.

## Next up

**Observer games** (`mechanics/observer.md`): the lobby's button, the set-up window, the save and the end, and the map and
the screens without fog of war, a click on a province to look through its holder, and its recording as a replay (`replay.md`,
section 19) are built - all four steps agreed. Decided: no bar like the replay's, nobody takes a country over from a
watched game, it is a game of one machine, and an open country screen closes the map to the click.

**The AI's commands kept together on the front**, the choice `front_sectors` (`mechanics/sectors.md`): built and measured
with `SaveCheck cohesion` and `headless attaches=` (its section 10). BlackICE plays it. **Left**: the attack still picks
single divisions (section 9); the theatre's own headquarters stands where the original puts it.

**Own convoys and marked seas**, the choices `own_convoys`, `convoy_sea_marks` and `convoy_ai` (`mechanics/ownconvoys.md`): built, the
player's side and the AI's. BlackICE plays all three. **Left**: the AI is measured over three months from single saves, and against orders its
maker wrote, not a player's (section 10); nobody has played a long war with it yet.

**The Arcade game mode** (`mechanics/supply.md`, section 19): built, every place the original asks the mode at, the
lobby's row no longer greyed (`docs/compatibility.md`, entry 18, struck). Tested, played without a screen through the
first year of the war, recorded and played back across two loads, and tried with `--click` in the lobby and in play.
**Measured** against the original's own Arcade game, and held in a check that needs no savegame
(`SaveCheck startfigures <install> arcade`, 84 of 84): at the first screen each great power's stockpile of supplies and fuel,
its usage, its convoys and its free transports the original's, none having any - the reading's most surprising
consequence, and the original's; and Germany's stockpile the original's to the thousandth on three days of the first
month (`supply.md`, section 19, *Measured*, which says how that game is made). **To be tried by hand**: a game played
in it for a while, at war.

**The specs no longer hang on saves one machine has** (`CLAUDE.md`, *Always*, *Check against the savegame*). Done:
`savecheck.md`, *The games the checks were run on*, says how each game a result names is made and whose its figures
are - anybody's for a first screen and a country nothing was ordered in, one game's for what the AI did; every spec
passage that named a file says which kind it is; `savegame.md` says at its head that its results are readings any
save of the original's shows; and `SaveCheck startfigures <install> [arcade]` holds the original's 1936 first screen,
Normal and Arcade, with no savegame. **Left**:

- ~~**The United Kingdom's supplies at a Normal first screen**, 256.514 over the original's in ours - more than the
  original's own runs part by, found in making the table and not explained~~ - run down: the original gives both
  figures itself, six convoys to British India landing on the second day in one game and not in two others, where ours
  stands with the two (`stockpile.md`, section 3).
- **The later bookmarks' first screens** are anybody's and are in no check without a save yet: the next unit number at
  each (7201, 7875, 8098; `units.md`, section 3) and the great powers' stockpiles would go in `startfigures`.
- **A game with something of each kind in it, made by a recipe**: the battles, carriers and lend-lease the reader's
  results want were found in the Irish watches and Germany's later 1936, which nobody makes again. A short list of
  what to order from a first screen to have each in a save a week on would let anybody run those results.
- **What one game did** stays what it was seen to be: the AI's marches of the first days, the orders of 20 June 1944,
  Italy's seats of March 1936. No recipe gives those again; the rules they bear on stand on the readings and the tests.

**The Strategic Effects window's search** (`mechanics/strategiceffects.md`, section 9): a box right of the event tab
that narrows both views by name or effect, an enhanced game's, the mod's window. Built, tested and tried with
`--click` on BlackICE's working copy in both views; BlackICE's files are on its master (the window in
`interface/openhoi/modifiertabs.gui`, the hint in `localisation/openhoi/texts.csv`). **Chosen without being
asked, to be confirmed**: the text is kept while the window is shut; the box takes the keyboard at a click, not as the
window opens; one text is looked for whole, not word by word; the hint stands in the font's black, its grey being too
pale on the field.
**A mod's front end look** (`mechanics/frontendlook.md`), the start of the user's rework of BlackICE's every screen ("a
mix of cyberpunk and CoD: World at War"). Built, each a mod's to declare: the loading screen's slideshow and the title
music in parts timed to it, the main menu's scene with its lightning, the lobby's arrival and the game's start with the
map coming into focus, buttons of glass, windows' ways in and out; and the map's own look by theme - its colours, the
camera that leans, glides and springs, the counters on their way and in the order they stand, the arrows that fill
evenly, the battles shown over the player's and his friends' fights (`mapdraw.md`, `mapunits.md`, `mapbattles.md`).

**The interface language** (`mechanics/uilanguage.md`): BlackICE's team asked for the mod's Godot scenes to go - their
code duplicated window by window and tied to Godot - so a mod's windows are declared in `.ui` files of the original's
syntax, with materials in a shading language of its own (`.shade`), and drawn by the engine. Every window of BlackICE's
is declared, the main menu and the lobby too, in two themes and three densities, and the engine reads scenes no more.
How each was built is in `mechanics/uilanguagenotes.md`, what is specified and not built at the end of the spec.
**Not tried by hand**: a second player in the lobby (the kick and ban keys, a client's greyed lobby), its replay keys; in a
window of 1024 by 768 the orders of land units and fleets, the restructure and reorganise windows, and the diplomatic
dialogs with lists in them. **Loose**: `CUiSurface` is one class, its files parted by subject;
`UiCheck`'s findings on BlackICE are accepted one by one in the mod's file (`uicheck.md`, section 6).

**The AI debugger - begun** (`docs/aidebug.md`). Stage 1, the inspector, is built: the window on
`--aidebug`, Shift and 5 and `debug ai`, what an AI country's agents keep, written on the map. Stage 2, the decision
journal, is built for the land AI whole: the commitment, the land block - split, line, garrisons, reserve, fallback,
march check, paradrops - the attack, the sealift, the invasions and their planner, and every move with its caller; its
gate passed - the hashes the same with it, without it and on the build before it, for Germany and Britain in 1939, the
Soviet Union and Japan in 1941. **To be tried by hand**: the tabs, choosing an agent and a unit, the pick on the map,
the decisions' hour slider and trees - the window cannot be driven by `--click`. **Next**: stage 3, replay to an hour;
then, if wanted, the air and the fleets.

**The restructuring window** (`mechanics/restructure.md`): three or more units standing together dealt
out again as units of one template, an enhanced game's, from the reorganise button - the mod's window, one order
(`CRestructureCommand`). Built and tested, and tried with `--click` on BlackICE's working copy for land units, fleets
and air units; **BlackICE's files are in its working copy, not committed** (`interface/openhoi/restructure.gui` and
the texts in `localisation/openhoi/texts.csv`). **To be tried by hand**: section 8's list.
**The user's to say**: whether the units outside the template staying selected after the order, with the window up
again for them, is what is wanted; whether a fleet's or an air unit's leftovers should go to a unit of their own
where today they all go to the first other selected one, which has no limit; whether ships and wings want lines by
class as the headquarters have by group (section 9); and the window's place, size and words, which are the mod's.
**The province the units formed walk to** (section 5 and 6, asked the same day) is chosen by two buttons that step
round the neighbours; his to say there: whether the units made for what was left over should go too - today the
template's units alone - and whether the choice should be made by a click on the map instead.

**A desktop's title bar on the library's windows** (`mechanics/modwindows.md`, section 7, *The title
bar*): the Wiki's, the mod window's and the AI debugger's. The collapse arrow gone,
and left of the close box a minimise and a full-screen button, a double click on the bar filling the screen
(`CImGuiWindowFrame`, `CWindowFrame`); one window over the screen at a time, the others in front of it; the Wiki's
kept place never the bar's or the screen's. Drawn and its buttons pressed in scripted runs on all three; **to be tried
by hand**: the real pointer on the buttons, the map held still under a full window, the resize grip's double click,
the mod window's layout put back from the whole screen, a video dialog open as the Wiki fills the screen. **The
user's to say**: whether full leaves the game's top bar in sight; what Escape does to a full window, and a key for it;
whether a full Wiki's text gets a column of a readable width - it wraps at the window's edge today; whether the state
is kept from one game to the next; whether the Wiki's "How to use the Wiki" page says of the buttons - its words are
the localisation's; and whether the Wiki's tabs move into a title bar of our own, as a browser has them.

**The Wiki** (`mechanics/wiki.md`): the record read in the game as an encyclopedia - a main page and
pages for wars, campaigns, lists of battles, battles, commanders, politicians, units, ships, provinces, pockets and
countries; drawn in the client and checked with `--click` as far as a scripted click reaches; **its links, event texts,
back and forward, sorting and search are to be tried by hand**. Reviewed the same day by three readers - structure, the
record's use, the English - and mended: losses by what lost them, battles split where the ground changed hands,
campaigns named by whose land, one table where two repeated each other, a war's convoys and attrition, a unit's road and
losses by cause, a country's economy and research, a two-column main page. Open to mods (`wiki.md`, section 6): a mod window's pages are
pages of the Wiki, a mod writes articles and adds sections to its pages, a page opens the Wiki - **BlackICE's utility
pages to be tried in it with the mod's own files**, which this machine has not. Every page reworked the same day after a
second review, and a second round added tabs, previews, find, a contents box, categories, lists, years, the order of
battle, how wars end and the home front, and Alt and a click from the game's own windows (`built.md`). **To try by hand**:
Ctrl and middle clicks into tabs, previews on hover, a tab's cross - a scripted click does not move ImGui's pointer -
and an Alt click on a battle (its marker, the combat window, its message), which no scripted game reached. **Its maps
are drawn through the game's own map surface**, in a view of their own with the scene's colours, no
pan or zoom (`wiki.md`, section 5a; `mapdraw.md`, section 7) - **still to be looked at in play**; over them, drawn into
the same view, the game's own counters through `counter.fx`, arrows, paths and figures: a battle's close-up in its
infobox, a campaign's men a side at its start, most and end, a unit's slider with play and steps, a marker's click
opening its page. **To try by hand**: the slider's buttons and a marker's click, which no scripted run
pressed. **One picture a section since the war pages lagged**: a war's fronts and a campaign's
course a slider, a country's territory a switch, a pocket's stages a row, pictures kept while their page is shown and
stripped once drawn (`wiki.md`, section 5a) - **to be looked at in play**, and with it whether a section still wants
folding shut until asked (a spoiler, `CWikiFold`), put off until then. Not done from the same research: a far view drawn
lighter - no rivers, surf or sea zones' borders where a map pixel is under half a screen pixel, or the flat picture
under the wash - which changes the look and waits for a word on it; one shared mirror rendered into textures; the
colours, lookups and junctions worked out off the main thread. Left: a battle's engagements as frames; a unit's road drawn on the game's map; the text size kept between runs (in `openhoi_settings.txt`, as the mod window's settings are); **the keys after the
merge's review, to be tried by hand** (no scripted key reaches the library's windows): Up and Home in the console and
Ctrl+W in the chat with the Wiki clicked last, a box of the Wiki typed into with the chat open, and with the mod window
shown a click on the map then on the Wiki's address box and its arrows (`wiki.md`, section 5); a sort kept across a
page's change and the window collapsed, likewise; the window lets the map
show through over bright land, though its colour is the mod window's 96% - how the ImGui layer is composited, not yet
looked at; a lent unit whose `Owner` is still its lender in the 1942 save (`CExpeditions`), which the order of battle
reads around; a pocket's encircler, the holder of the first enemy land beside it - France for BlackICE's Khartoum
pocket of 1942, which Britain fought - where the enemy holding most of the land around it would read better; a pocket
cut in two goes on as its larger part by provinces, and the divisions of the other part are lost to it - seven of the 30
of a BlackICE game's Somalia pocket of 1942 (`savecheck.md`, `playthrough`): following every part, or the part with the
most divisions, is a change of the rule to be decided. English only, by this fork's choice. **A page is saved to share** - the menu's *Share*, as a web page
(`CWikiHtml`) or a picture of the window, into `openhoi_wiki/` below the player's folder (`wiki.md`, section 5) - which
reverses the fork's first "no export" at the user's word; both tried on a country of the 1940 save and an
encirclement with its maps, the web page rendered in a headless Chromium and printed to PDF. Left there: *Share*
clicked by hand (only `--wikitry=save:html;save:png` drove it); a table saved in its reader's sort; links between pages
saved together; a picture of the whole page rather than the window's part of it. **The player's own notes**, talk
and articles (`wiki.md`, section 8): left, typing, Ctrl+S and the popups tried by hand (a script opened the
box and wrote it), and a client's notes in a game between machines started again from the host's save, which has none
of his. Their editor (`wiki.md`, section 8.1): markup, templates pulling from the record, a preview,
revisions. Left: typing, the bar, Ctrl+Z and Cancel's popup tried by hand (scripts drove the editor); a template's page
is made whole, so a page of twenty templates on a BlackICE record is slow to make (not timed); a link to an article
renamed since is red; more figures, each a rule written first. **A video of the war** (`video.md`): from a save by `--export-video=`, and in the game from the
*Share*'s one video item, *Save map video…*, filled for the page - with the clock held while it is made (section 8); a
WebM the engine writes itself always, an MP4 by ffmpeg or Windows' encoder, PNGs only where chosen (section 1). Left:
**Windows' H.264 encoder (`CWikiVideoMediaFoundation`) never run** - written to the SDK's declarations and compiled
on Linux, its choice tested; to try on Windows 10 and 11, and an N edition without the Media Feature Pack (offered
greyed, as "needs ffmpeg"), that the film plays and the colours are right; **the WebM's size**, every frame a key
frame, some 100 KB a frame - inter frames of our own, a small VP8 encoder in C# that skips the unchanged blocks (1 to
3% change a day), would bring it near the MP4's (the research's phase B); the WebM in Windows' own player, untried;
*Share*'s item and the dialog's boxes clicked and typed by hand (`--wikitry=video...` drove them); **the shading and
the overlay** (`video.md`, section 4, *The choices*), and **the look** - the game's near
map at any height, the front smoothed, the counters larger, bold and merged - seen in the client on BlackICE's 1952
save, Poland and Europe, and to be judged in play: the factions' Axis grey near the neutrals' paper over the terrain,
the speckle of the terrain sheet over the Soviet Union and the deserts at Europe's scale, the counters' height and
merging; the size estimate for another shading or overlay; **the counters that move** (`video.md`,
section 4, *Moving*), seen in the client over Poland on both saves and over Europe on BlackICE's, to be judged in play:
at a continent's scale a counter on its way joins a stack it passes and parts from it again, a step of a counter's
width (more than a map pixel from the frame before for 6% of the counters of BlackICE's whole war at 4 days and 30
frames, some of them only fast glides; 1% over Poland at a day and 30 frames), where a counter
drawn at its group's middle, or merged only standing, might read smoother; a game with no headings recorded (BlackICE's
save from before them) moves most of its counters at once, each leg glided over up to four days; a march stopped short
of its next province is drawn standing, as the record has it; **the frames a
second** (`video.md`, section 4, *The frames*; 30 by default, a frame every 6.4 hours of the war) checked
by the tests and the tool only - a film at 30 a second through the map's surface, its time a frame (some four times
the frames of a frame a day) and the labels' glide to be seen in the client; **the borders that move** (`video.md`, section 4, *Borders that move*) seen on
BlackICE's Poland of 1939 and the east of 1941 (section 7) - left: a map drawn flat still turns a province whole, the
Wiki window's own maps never sweep, a sweep where the record keeps `unit_set_out` not yet seen (every save looked at is
older, its windows estimated), and a whole war's film with its sweeps not yet timed; the review fixes
(`video.md`, section 4: no taker's colour before its sweep, the least window three frames, slots, the raster sent in
tiles; section 7, bounded waits) checked by the tests and the tool only - the tiled upload and the second view's wait
to be seen in a film through the map's surface, and a failing export from a save seen to quit; **the armies' men lettered onto
their land** (`video.md`, section 4, *Lettered*) seen on BlackICE's Poland of 1939 and Europe of 1941 -
left: the lines straight, a curve along the land's spine the next step; a line under the densest counters (the Axis
over Germany and Poland in 1941) read only with care; the letters' cost, some 13 ms a frame over Europe, not cut; and
the MP4's size a frame at more than a frame a day measured (the estimate is the day's,
likely high); the film's
size, fixed at 1920 by 1080; **the figures behind the front** (`video.md`, section 4) to be judged in a
film as it runs - left: an army whose whole land is about to fall is written some way off over the sea; **the area drawn by hand** (`video.md`, section 8, *The picker*) to be judged in
play - left: no area across the map's eastern edge, a film's counters and words being placed by the map's own pixels
(the Pacific's preset crosses it, and theirs past the edge should be missing: read in the code, not looked at), and no
`area=` in the Wiki's `video` URL command; a video in a game between machines, refused; the hang once seen at a BlackICE export's quit, not seen again since the forced exit after it was taken out
(`video.md`, section 7, *The quit*) - should a film's game not leave, its threads' names and states under
`/proc/<pid>/task` while it hangs say what holds it; **the caption's band over the date**: a
caption too long for the room right of the date moves its band left (`CWikiVideoTitles`) until it runs over the date in
the top left corner - a long caption to be wrapped, or the band held clear of the date. **One round** -
events, lineage and places, the memorial, the record book and Trivia, a land battle's Analysis, politics,
newspapers, the stories, charts, cards and squares, the Wiki on any date (`built.md`) - is checked through
`OpenHOI3.SaveCheck wiki` and the tests, and in the client only through `--screen=wiki:` and `--wikitry=` steps.
**To try by hand**, none of it clicked yet: a past page's revision header - its older, latest and newer revisions -
and "View page history" at the tabs' right; the bar's menu and *Share*'s card items and the infobox's right-click menu; the map's mode
buttons, *Factions* among them; a paper's issues before and after; the stories' links and "Did you know". **The
second polish round** (`built.md`) likewise, none of it seen in the window: the engine's Wiki button
in the alerts' look (its size, alignment and the W's place); a link card's new-tab line; About the Wiki's how-to; an
order of battle's tree in each look (`wiki://oob/USA` on BlackICE's 1952 save - the strip scrolling across from the
USA's box, plus and minus, boxes, commanders and places opening their pages, Ctrl and middle clicks, the numbered
names, whether 17 letters a line overrun a box in a wide face, and Washington D.C. HQ and an army group opened, not
slow, and what was opened or shut still so when the page is made again the next day); a commander's career list
(`wiki://leader/6547`); a unit's brigade list and lands (`wiki://unit/240901`); the versus pages' casualties column and
total row - sort marks on the headings, a click sorting, the total staying last (`wiki://versus/country-GER-SOV`); a
battle's *See also*; the lists of shipwrecks' infoboxes (`wiki://shipwrecks/1941-05`, `wiki://shipwrecks`) and
`wiki://battle/64813`'s ship line; a province's picture and History (`wiki://province/1861`);
`wiki://country/SPR`'s losses and replacements ending in March 1937; a campaign's infobox caption and its slider's
middle step, "1 Feb 1945" (`wiki://campaign/37248`); the window's place kept from a drag and not from a minimised
game; a value set in the Wiki's menu while Game Options stands open, kept after its Apply. **The wars the record found
over** (`built.md`): checked by the tests alone - to be read in the Wiki on a save with no record's block
(every ended war "Ended before the record began", Spain's at war with no one) and on a recorded save loaded after a
country was left landless on its wars (its leaving and the war's end dated at the load), and its war page, country page
and paper looked at. **A battle at sea's ships** (`built.md`): read in the savegame tool's text alone - the
opposing forces' ship lines under each fleet (a type greyed after each name), the order of battle's wider table of
six to eight columns and its two notes are to be looked at in the window, on `wiki://battle/8478` of BlackICE's 1952
save and on one of a hundred ships or more (`88133`). Neither the infobox nor a ship's page reads `battle_ship` yet:
"two damaged" beside the ships sunk, and a ship's battles with its damage in each, would come from it. **The
Wiki's rule on intelligence as dated revisions** (`wiki.md`, section 10): a foreign page is its own
revision at the day the reader knows its countries to, a page of several at the earliest, one the reader's side fought
live; links, search and random articles held to the days; the briefing of newer revisions and new pages. **To be tried
in the window** with fog of war on: a foreign country's page and its revision header, a link with no day
from a live page to a foreign one, the main page's box and `wiki://discoveries` with its Compare links, a foreign order
of battle "not shown", the main page made today with each item at its own day. *Not settled* (section 10, *Not
established*): the lists, categories, years and days a year old wherever a country holds no spy - the main page's
item-by-item rule (section 10, *The main page*) could be theirs, not decided; a foreign story - one with no live
subject - is left off the main page. A kind not kept for past days made from the cut record gives its figures of the
day since the review's fixes (section 10, *A page about the world tells every figure as of its day*), the reader's own
paper holds each story to its day and a story with one live subject is told; the other pages about the world were
looked over, not proven free of every read of today. **The lobby's Wiki behaviour** (Normal, No fog of war,
Disabled; fog of war on in a new game, off for a save without the key) is BlackICE's to take in, a patch on its branch
`openhoi-wiki-behavior` (`blackice.md`, *Open*), laid on the mod's working copy and not yet
committed there; **to be tried in the window**: the button stepping through the three
in BlackICE's lobby and Play starting with the rules it shows, and a new game begun after a save was looked at in the
lobby starting with the fog on again (`CFrontEnd.MakeWorldAt`). **After the review of the same day** (`mechanics/wiki.md`,
section 10, *The pages beside the rule* and *Not established*): a sea zone, a country page's figures beside the
world's, the notes' figures, a disambiguation's entries, a talk page's title and "For other uses" are held to the rule,
a war is not live for one member annexed, and the day a country is known to no longer goes back for a release, a
former ally's victory or spies in a government in exile - each read and tested, the sea zone, the figures beside the
world and the notes' figures also seen on BlackICE's 1943 save with the savegame tool; none looked at in the window.
Left: a unit's hatnote among its namesakes, the main page of a past day's box, a minister changed with the clock
stopped, and the cost of the main page under the rule. **Nothing tests that the loader reads a save without the key
as fog off** but a test that calls `CSaveTop.BeforeRead` itself: no test loads a save through `CSaveLoader`. **Since the same day** the record
looks every day and writes `intel_change` only where a pair changed; a foreign page's latest revision has two lines, its
source and the day it was collected, in place of the past page's caveat; the briefing lists by the day collected and
leaves diplomacy out. *To be decided*: whether the past page's caveat is worded otherwise on an earlier revision opened
on purpose, and whether a former ally's page should name "Diplomacy" (section 10, *Not established*).

**The playthrough record - a prototype** (`mechanics/playthrough.md`): an enhanced game keeps what
happened in it - units, brigades, battles, convoy raids, leaders, wars, countries - in tables with indexes, in the game
and its save, with `OpenHOI3.Playthrough` for a mod's pages. Proposed so that a mod's wiki of the playthrough can be
built and its shape found before anything is made smaller. Left: the pages themselves; whether a lobby rule turns it
off - **done**, the rule to collect statistics (`playthrough.md`, section 1); the moves kept as paths of neighbours (measured 71% smaller); pacts and what a peace gave - **done**
(`pact`, `war_goal`, `peace`, `exile`; left: a pact's terms and peace offers declined, `playthrough.md`, section 7); a save loaded and
played on set beside the same game played straight through, its record compared - **done** with the
reload check's `between` (`savecheck.md`): the open hour is kept in the save, and the record reads the same after a
load but for the games' own parting. Left from it: a unit's orphan mark, which no save holds, and whether the original's
attaching clears it - to be read in the fact base (`theatres.md`, section 10; `enhanced.md`).

**The enhanced mode and BlackICE's release on it - begun** (`docs/blackice.md`, which holds the plan, its
decisions and what of each step is built; `docs/enhanced.md`, *The shape*, for the mode itself). Step 1, the mode's
skeleton, is built: `common/openhoi_enhanced.txt`, the rules a game carries, an enhanced save's keys and folder, the
Lua's `OpenHOI3.Enhanced`, and two fixes. Step 2 is built too: the engine's version of its own, `openhoi3-<x>` by a
tag, and `tools/build_release.ps1`, which packs a release and publishes nothing - tagged to `v0.1.2` by the user.
Steps 3 to 5 are written on BlackICE's side - the pinned engine and its fetch, the installer, which the user has
installed and played from, and the page on what a file for both engines may hold. Of step 6, the first features,
the game options are built: four rows on the Game tab for two more autosaves, scrolling at the screen's edge - built
with it, the engine not having had it - and where an event's window comes up (`docs/mechanics/gameoptions.md`,
section 5). And the windows a mod defines are built as far as a page that reads (`docs/mechanics/modwindows.md`):
drawn with Dear ImGui, by the user's decision - one window on Insert with a tab a group and its pages listed down the left, a page a Lua file of the
mod's `script/openhoi/windows/` that gathers with `Collect` and draws with `Draw` and `OpenHOI3.ImGui`, and the
first page, BlackICE's Active Flags - after the fact base's reading that the original opens no subfolder of
`interface`, `localisation` or `script`. **To be tried by hand**: the mouse and the keyboard on those windows.
**And the conversion of resources** is built: a setting of a country's own with its command, in an
enhanced save and the hash (`docs/mechanics/ic.md`, section 4.1), and its page, the first that changes the game - a
page gives an order as it draws (`docs/mechanics/modwindows.md`, section 6.1). **To be tried by hand**: the page's
Apply buttons. **And the Inspector's and Game Info's pages**: Active Variables and Active Event
Modifiers on two new reads, and Traits, Generals, Modifiers, Techs, Units and Unit Models on BlackICE's own data
functions, which run here unchanged (`modwindows.md`, sections 6.2 and 6.3). **To be tried by hand**: choosing a
row, the level buttons and the filters on them - tried, "looks good". **And Country Info whole**, the same day:
eleven more pages, their setters posting the original's `CSetVariableCommand` as the page gathers
(`modwindows.md`, section 6.1). **To be tried by hand**: everything on them that sets something. **And Setup**, on the
mod's side alone: Country, which chooses the country the pages report on, and Misc (`docs/blackice.md`). **And Stats**: Setup and
Statistics, with a line plot for a page. BlackICE's collection of statistics itself does not work on this engine
and is set aside by the user's word, the Statistics page having nothing to read until then. **After the port**
(`docs/enhanced.md`, *Interface*): the statistics from a record of the engine's own, and the custom sliders and
trade AI in the game's own screens. **And Options and Help**: Help's three
pages, and Utility Options on the window's own settings - its key, look, text size and layout - which the engine
holds (`modwindows.md`, section 6.4). **To be tried by hand**: choosing another key, the looks, the size, the
layout's reset. **And three of the Inspector's larger pages**: Province Buildings, OOB Browser and OOB
Report, on reads of a province's figures and of a country's whole order of battle. **To be tried by hand**: the
tree's arrows and keys, the lists, the Copy buttons. **And Combat Reports**, the last of the utility's pages to be
ported but the Debug tab, which is left out by the user's decision ("We can skip the debug tab"): an enhanced game keeps a report for every battle that ends, in its state and its save
(`docs/mechanics/combatreports.md`), and the page reads it. **With that the utility stands here as far as it is to
be a utility.** **Next**, as the user placed the Inspector's other two (`docs/enhanced.md`,
*Interface*), in the game's own interface: **the unit inspector** - built as the card of a whole unit,
opened from the ribbon over its brigades in an enhanced game (`mechanics/brigadecard.md`, section 7), tried with
`--click` and not reviewed in play - and
**the weather's custom map modes** - built (`custommapmodes.md`, section 9), their colours and how strongly they
are laid over the terrain judged good by the user; and, found with them, the tiles' rivers, borders and surf may be drawn in
the reverse of the order `CMapCulling.Add` means, which gives each later mesh a lower sorting offset where a higher one
is drawn later (`mapdraw.md`, section 8) - not looked into;
**the map inspector** - built as the first stage of a map editor (`mapinspector.md`), not yet used by a mapmaker;
its stage 2, **the map editor** (`mapeditor.md`), built the same day: BlackICE's own map is its maker's to mend, the first province of it seen right in the original too. Stage 3, **province shapes** (`mapshapes.md`), built the same day and tried on a copy alone: one merge is to be
tried in the original first, which nobody has seen with a province without a pixel. **Rivers** and the ways between provinces (`maprivers.md`), built the same day, and seen
by the user to work in the original;
**the custom map mode** - built as a list a right click on the Infrastructure, Resources or Supply
button opens, each kind on the button it belongs to by the user's choice (`mechanics/custommapmodes.md`), tried with
`--click` and not reviewed in play; **the custom sliders** - built as the first native pages, windows of
the game's own interface a mod's Lua fills (`mechanics/nativepages.md`), BlackICE's Prod. Sliders AI on the
production screen and LS Sliders AI on the technology screen, and **Trade AI** the same way behind a button in the
production screen, under the sliders' one, tried with `--click` and not reviewed in play; and **the statistics**,
built the same day as a record of the engine's own in the game and its save
(`mechanics/statisticsrecord.md`), every country a value a day, with the lobby's rule and BlackICE's page over it -
a plot, the export and a save and load on screen not reviewed in play, and a year of war not measured for size; and
what was set down for after the
port (below). **Before those, built-in elements** (`mechanics/builtin.md`): an icon or a button says
`built_in = { style = .. size = .. color = .. }` in a file of `interface/openhoi/` and the engine paints it, in one of
eight styles a mod's `builtin_styles.txt` may change - so the pages to come need no texture and no sprite entry for
each part. Tried with `--window=openhoi_builtin_sample` and `--click`; not reviewed in play. What was set down for after the
port - the statistics from a record of the engine's own, the custom sliders and trade AI in the game's own
screens. Also open: whether old battle reports are gathered or dropped; a way for
a page to move the map. The two figures Country Modifiers lacked are built since: a country's off-map
IC, with the fix `offmap_ic` that makes a country-level `ic` count (`mechanics/ic.md`, section 3), and its
trickleback (`OpenHOI3.OffmapIc`, `OpenHOI3.Trickleback`). BlackICE gives no country-level `ic` today, so its
figure reads 0 until some modifier of the mod's does.

**Found on the way, the normal engine's own gap** - the user's: "The message popup for it also doesnt
work", of a bombing's end. None of the five messages of a battle that is over was built. **Built the same day**, read
first (`reversing/findings/FINDINGS-battleover.md`, `FINDINGS-bombend.md`): `LANDBATTLEOVER`, `NAVALBATTLEOVER` and
`AIRBATTLEOVER` as a battle is decided, `BOMBENDTHEM` and `BOMBENDUS` as a bombing ends, with the bombing's account of
what it damaged (`docs/mechanics/messages.md`, sections 9.1 and 9.2; `CBattleOverMessages`). Tried with a scripted run
of Ethiopia's first weeks; **not reviewed in play**, and they come up in the plain message popup - whether the
original's has a popup of its own for them was not read.

**Multiplayer - the last large piece of the normal engine** (`docs/multiplayer.md`, which holds every decision, what is
built and what is not). **Finished, by the user's word: "I think multiplayer is finished
now."** What the list below still names as left - of the original's lobby, of the chat, a screen for the port - is
polish nobody has asked for, and nothing here is next. **The simulation's side is built and on main**, all of it without the client:
a host's game records and a client's follows the recording as it is made (`replay.md`, section 8), in lines of text
(`lib/OpenHOI3.Sim/Multiplayer`: `CHostSession`, `CClientSession`, `CWire`) over TCP with a Deflate stream each way
(`CLineLink`, `CLineListener`); a client's order to the host and back, while the clock stands too; the hour held until
whole; the host's waiting within three hours; anybody's pause and the host's speed (`CPace`); the midnight's hash; a
machine let in by its play checksum (`CPlayChecksum`; `mechanics/checksum.md`, section 8); a game sent whole or kept by
its hash (`CGameSender`, `CGameReceiver`); an order dropped that is not its sender's country's; and who plays a country
changed in play (`CSetPlayedCommand`). **Its pass marks**, to run after touching any of it or anything the AI writes:
`OpenHOI3.SaveCheck replaycheck` (the state's hash has a seventh part since, `theatres`), `twomachines <install> [date]
[window] [tcp]` and `joinmachines <install> <date joined> <until>` - on 2026-11-20 59 of 59 days, every midnight the
same over a real connection, and 28 days the same after a save sent and loaded by both.
**The client's side is begun** (`multiplayer.md`, section 6; `src/Multiplayer`): with `--host` beside
`--country=GER` and `--join=127.0.0.1 --country=ENG` on a second, two clients play one game - the joiner let in, the
game saved, sent and loaded by both, the sessions driving the loop, each machine's player the country the host gave -
and on 2026-11-20 stayed in step for 131 midnights. **Looked at in play the same day, from an export, and found good**:
unit orders, trade deals, production automation, the catching up at speed 5, and the pause from the host and from
the client. **And everything below that asked to be looked at was, later that day, and "looked good"**: the
multiplayer menu and Host from it, the shared lobby with its chat, kick and ban, co-op, a client's hours beside its
frame, the console's refusal and a headquarters handed to the AI on a client; a client's lobby then lost its victory
conditions button by request. What is next:
1. **looked at in play, over the internet too, and found good**: the menu and the shared lobby, a
   save chosen in the lobby reaching the others, kick, co-op with its primary and the primary handed on, a machine
   joining a game that runs and choosing its country, a client gone and come back, the host gone - a client then
   saves the game and says so - and the resync, whose one cause in play, an event's answer dropped on a client, is
   mended. The copy and paste in edit boxes and the play checksum on the menu with them;
2. **built and checked by processes and screenshots, not in play** (`multiplayer.md`, sections 12 and 13):
   a second Lua state for a dialog's chance, with the strategies' lists made on a client too; a ban that holds
   while the host's program runs; the port as `openhoi3_port` in `settings.txt`, named in the host's chat; how far
   a game being sent has come, in the lobby's chat and over a game in play - **the figure in play not seen**, two
   processes of one machine being too quick; the host's Options panel on a client, every arrow faint;
3. **left of the original's lobby** (`mechanics/frontend.md`, section 9): the figure on the rows' `save_progress`,
   the dialog a thrown-out player gets, a row's shield centring the map, LOST_PLR, the victory conditions reaching
   the others before the game is sent;
4. **built** (`multiplayer.md`, section 14): a client in step makes the game the host offers itself and
   is sent nothing - three processes, the first client sent nothing as a second joined, 78 midnights the same
   after; a save chosen in the lobby looked for among the client's own and kept once sent; and a link that sends
   on a thread of its own, so that a sending holds up no frame and goes to every machine at once. **To be looked
   at over the internet**: the host's percentage beside each name, and a save kept on another machine;
5. **the chat in play is built** (`mechanics/chat.md`), after a reading that found the original's
   `menubar.gui` chat window dead and its `chat.gui` one the chat players use
   (`reversing/findings/FINDINGS-ingamechat.md`): the inbox button, Tab and Escape, the five channels by faction
   with Ctrl and Tab, the users with their flags, `/whisper` and `/reply`, Up and Down, the alerts' row moved clear
   of the button; a channel's line sent by the host to the players in it. Checked by two processes and on the
   host's screen. **To be looked at in play**: the window on a client, Tab and Escape, a faction's channel, and
   how a row reads beside the original's - its order and colours are ours. **Left of it**: the other nine slash
   commands, channels players make, completion, and `chat_list` with its CHATMESSAGE - each wants reading first;
6. **left of ours** (`multiplayer.md`, section 6): a screen for the port.
**The screens no longer ask the AI's agent of a headquarters**: the unit panel, the objectives, the plan
markers and rows, the alert, Disband All, the order tooltip and the right click ask whether a plan is on
(`CAgents.HighestAutomated`, `CUnit.Plan.Active`), which every machine holds, a client holding no agent. To be looked
at on a client: a headquarters handed to the AI and taken back, its rows and its lines on the map.
**Each of these wants two clients running and looked at**; no tool can pass them. And two things changed for a player
of one, to be looked at in play: a headquarters handed to the AI gets its area and front line with the AI's next pass
and not while the clock stands, and a tooltip no longer has the supply network made again for the game
(`multiplayer.md`, section 3).

**The BlackICE layer, a stage of its own** (`docs/mechanics/mods.md`). **Stage 1 - built**: a mod laid over the
install as the original lays it - its descriptor found and matched as the launcher names it, its folder in front of
`tfh/` and the install, `replace_path` on a folder's listing alone, the player's folder its `user_dir`, several mods in
the order of their dependencies - by `--mod=<name>`, by the original launcher's `-mod=mod/<file>.mod`, by VS Code's *Play
OpenHOI3 (mod)* and by the savegame tool's `mod=`; the file checksum is the original's for Their Finest Hour and for two
BlackICE builds; and `OpenHOI3.SaveCheck modsurvey`, which on BlackICE GitHub makes a new game and finds what the mod asks
that is not answered - LuaFileSystem first, without which none of BlackICE's AI loads, then `remove_brigade`, wxLua,
BiceLib's 42 functions and the original's country variables in Lua. **Stage 2 - begun** (`mods.md`, section
7): a BlackICE new game set beside a BlackICE start save the original made with BiceLib's infrastructure fix alone, by the
base game's checks given `mod=`. Two rules the base game cannot show were mended - a new game's look at the laws comes
before its manpower, and its most manpower reads the provinces without any country's revolt risk - and laws, theatres,
relations, threat and neutrality are the save's whole, manpower 77 of 79. The later saves load whole, and the checks that
play forward are run from the save as loaded under BlackICE (`march`, `research ... loaded`), what is left of them the
AI's; a technology declared twice is two under one name, as the original's. The writer leaves out nothing of the March
save it holds, and the start's stockpiles follow the AI's shares of the two days (`mods.md`, section 7); open in it are
Ethiopia's manpower and a thousandth of organisation, neither explained. **Stage 3**, playing it, waits for the user's word and
the AI work.

**Next: checking the original's running game against ours, through Cheat Engine.** The balancing was settled this
way: the original is read live, its AI's picks logged, and ours run from the same start and set beside them
(`docs/mechanics/agents.md`, section 14; the fact base's `findings/FINDINGS-balancing.md`). The bridge is the workspace's
`.mcp.json`. The user starts the game and Cheat Engine; a session needs nothing else. What each session logs is in the fact
base's `CANDIDATES.md`, *Live probes queued*. In order:

1. ~~**Short reads.**~~ Done (`reversing/findings/FINDINGS-liveread.md`): the generator is seeded once and runs on, and
   the hourly reseeding is gone from here; the AI comes after all of the hour's passes; the attack odds' toughness was mended; a unit's
   totals were right; Italy's 5% was `veteran_army`, which ours gives. ~~The Soviet Union's odds stand about 4% high by a term
   not found~~ - set beside the running game again on 2026-11-12 with the units' cached halves fresh, every attacker's and
   defender's modifier of three countries is the original's, 313 of 313, once `unit_cooperation` was taken off the crowding as
   the original does, in the AI's estimate and in a battle (section 55; `moving.md`, section 11.4). ~~Three AI steps draw on
   the game's generator~~ - the AI has a generator of its own, as the original keeps its game state's beside
   the static one battles draw on, and every draw the record puts on it goes there (section 59; `landcombat.md`, section 8):
   the invasion planner and the convoy raid as the original's; the patrol's centre, which the original draws on the C
   runtime's per-thread `rand`, there too. The savegame tool's trials that roll (the raid, the trade, the foreign minister,
   the events) moved with it, and their figures in `docs/savecheck.md` predate it; every recording made before no longer replays.
2. ~~**The land battle**~~: *done* (`reversing/findings/FINDINGS-liveread.md`, sections 7 and 28 to 31). Over four series of
   hourly saves of the original's, about 250 hours, with the generator restored before each battle, a battle's every hour after its first
   is the original's shot for shot, its tactic picks, new fronts and reserves coming up among them - once the tactic's aggressiveness was
   given to the attacker alone, combined arms counted every brigade, a broken support brigade dropped out of its unit's terrain and the
   other adjusters, and encirclement was built. Left: two single hours where one unit's one shot falls the other way, cause not found;
   and a battle's or bombing's first hour, which the rolls made before the battles decide and a save does not carry.
3. ~~**Air, bombing and the sea**~~: *done as far as the logs reach* (the same, section 30). Every bombing of land units, of
   the ground and of ships logged is the original's after its first hour, since the province's fire at bombers was given the original's
   friend test - at sea every unit of a country that is nobody's puppet fires, the bombers' own side too - and a carrier's air group was
   counted standing with its carrier; the air battles of the last series are the original's. Left: one bombing at sea three shots short,
   six hours of air battles in the first series over the sea south of Italy, and a sea battle at 10538 that drifts after its fourth
   hour, none of them logged closely enough to say why; and, as for land, each battle's first hour. A sea battle's breaking off was not looked at closely.
4. ~~**Republican Spain surrendering on 1 October 1936**~~: dropped by decision, the original's run varying too much for one war's date to say anything.
5. **The AI's land movement**: after four days 782 of 908 divisions stand where the save has them, 789 move or stay as it does, and
   317 of 542 are bound for its province. Load from a save rather than a new game, since differences compound from day one.
   *Begun.* The original can now be started, loaded, stepped by the hour and saved with nobody at the machine (the fact base's
   `probes/hoi.lua`), and `OpenHOI3.SaveCheck load` sets the ways a stretch of hours gave beside the original's. **A load's two AI passes before
   its first hour are built** (`savegame.md`, section 2), which moved a burst of about 180 orders out of the first hour. Each of the six hours after the save of 16 July 1941 beside
   the original's (`skipentry`, the generator not restored): 5 of the original's 72 land ways the same, and 235 given that the original did not - but that compares fresh agents here with the original's running ones, so **entering is the like-for-like**: both sides' agents new, off one save.
   Two things found so: a loaded game's list of units is the save's tree walked children first (`CUnit.ListOrder`), and the garrison step was mended as read (`CPositionCount`, `CGarrisonFill`; `reversing/findings/FINDINGS-liveread.md`, section 13).
   Then, the same way: where a headquarters goes among its subordinates, the region mark `ai_prio`, a country's value without what is lent to it, and the line split from every division first committed, those since held back too (`CAgent.CommittedAtFirst`; section 14 of the same).
   And the hold list: 87 of the 96 agents' the running game's, province, score and order (section 15 of the same).
   Entering now: of the original's 167 land ways ours has 133 the same, 14 more to the same province by another road, 8 elsewhere, 12 none, and 11 the original did not give (on the saves of 3 August 1938 and 20 April 1936, 92 of 110 and 59 of 73; almost none of the three saves' orders on entering are attacks, so the attack has still to be set beside the original's, over hours), the reserve's size agreeing for the Soviet Union and Germany (section 16 of the same); the Soviet agents' position scores all agree with the running game's. Germany's and the Soviet Union's every position agrees in score, order and want, 95 of the 96 agents' committed lists in order, 89 of the hold lists, 92 of the garrison marks and 1,324 of 1,327 divisions' roles. **Hour by hour after entering** (`load`'s `series=`): two runs of the original from one save agree on 54 of 69 land orders over six hours; ours gives 53 of 73 the same, and over 48 hours 147 of 299, with 188 of its own - two runs of the original differ there too: a fall-back from 2390 one run made at the second hour and the other did not, which ours now makes as the first, the same three divisions to the same three provinces (section 24) - since the reserve's ring and the garrison step's records were mended as read (`reversing/findings/FINDINGS-liveread.md`, section 23), which also made entering 136 of 173. Germany's attacks of the hour its theatre goes to stance 3 are the original's, eight divisions of ten. Every strategy is made again as a save is entered, as the running game showed, which took out a burst of 67 orders at the first midnight. **The twelve long Soviet redeployments are the original's road since 2026-11-10**: a land unit may not stand in, or pass through, land with one level of infrastructure or none, which is in no area, and that keeps a long march on the railways (`movement.md`, section 3; `reversing/findings/FINDINGS-liveread.md`, section 32) - on entering 150 of 167 the same, 8 by another road, 9 none (97 of 110 and 65 of 73 on the other two saves), and over 48 hours 155 of 299 the same and 2 by another road where there were 11. Left: what ours' own orders are - about 130 in the first 45 hours, the Soviet Union's 37, Germany's 23, Italy's 17 and Slovakia's 10, many of them headquarters moved - and those follow their divisions' orders of the same hour, the pull-in being the original's on the same inputs, 72 of 72 (`agents.md`, section 6.4; `reversing/findings/FINDINGS-liveread.md`, section 33), so the divisions' own orders are what is left to explain; of them, the garrison pick weighs a division by its strength share and not its organisation, as the running game showed (`moving.md`, section 7.2; `reversing/findings/FINDINGS-liveread.md`, section 34), and the garrisons go out in the split's order and are picked in the original's precision (section 35), Japan's at 5315 as the original's, and a province the hold list names twice is two garrison targets (section 36), Bulgaria's as the original's, and an ally's front taken where an area beside it is held by an enemy at war and the allied-soil test asked by where a division is bound (section 37; `agents.md`, section 8.2), Slovakia's as the original's, and a reserve's strength share of its reduced most (section 38), Germany's garrisons of August 1938 as the original's, and a puppet's, an ally's or an access-giver's ground entered as the original's (`movement.md`, section 3), Japan's divisions of April 1936 marching through Manchukuo, and a load's agents bound in its first pass and running their land block in the second (section 39), Italy's garrisons of August 1938 as the original's - entering 165 of 167, 106 of 110 and 73 of 73, with 5, 4 and 2 of ours alone, and over 48 hours 211 of 299 with 154 of ours alone, 147 and 188 before - **the original's own attacks on entering vary from run to run**: the same save entered twice gave 1750's odds 1.890 and 1.395 and sent the 81. Infanterie-Division there in one run only, its weights and bars OpenHOI3's in both (section 40), so the attacks on 1750 the series has in its first hour are that run's - and a fleet holding a transport sent on no patrol or intercept (section 42), the fleet orders ours gave on entering and the original did not 1 and none on the saves of 1941 and 1938, 7 and 2 before - and the sealift run on entering by its agents' flag, its embark port by the area's order and its embark kept by where the troops are bound (section 43), Australia's cavalry and transports as the original's, and the theatres refreshed on entering, the provinces a country holds placed in them (section 44), China's, Mongolia's and Britain's headquarters standing as the original's - entering 166 of 167, 106 of 110 and 73 of 73, with 1, 4 and 2 of ours alone, and over 48 hours 212 of 299, and a change of stance releasing the reserve (section 45), Japan's held-back divisions of August 1938 the original's - entering 107 of 110 with 2 of ours alone, and over 48 hours 215 of 299 - and **why the original's attacks vary**: the part of each unit's modifier the AI keeps between the unit's hours is never initialised, so a loaded unit's first estimate counts it or nought by what memory held (section 46; `moving.md`, section 11.4; `docs/compatibility.md`, entry 24), which is the Japanese attack on 9381 and the odds on 5596 that August 1938 differs on - ours counts it always, and nought for every loaded unit, tried, gave 110 of 110 there and 16 of ours alone in July 1941 - and a headquarters trespassing left on its way and one the sealift has claimed kept off the list of those pulled in (section 48; `agents.md`, sections 5.1 and 6.4), Guangxi's and Italy's corps of April 1936 the original's - entering 165 of 167, 107 of 110 and 73 of 73, with 1, 2 and none of ours alone; the one lost, Britain's 3rd Corps, was a hold list one province longer, as the original's, whose eighth is the original's Yemeni 9768 where ours had 9664 - a puppet's unguarded provinces are taken province by province since (section 52), and the 3rd Corps is the original's - and the recall from the reserve in single precision (section 49; `moving.md`, section 2), Smolensk HQ's 23 held back the original's in order - entering 165 of 167, 107 of 110 and 73 of 73 with none, 2 and none of ours alone, the two 1941 misses the 3rd Corps and the 61. Infanterie-Division's attack, which the original's second run kept on its way as ours does - and the sea lift weighing a unit by the brigades that count towards it (section 50; `moving.md`, the sealift), Italy's 2nd Navy left in port as the original's, the fleets ours gave alone entering July 1941 1 - and a loaded join_air dead to the AI as the original's, its target not restored where the AI looks (section 51; `agents.md`, section 5.4), the air orders entering August 1938 2 of 2 - and the two fleet orders still apart entering July 1941, Britain's 23rd Navy and the Soviet Baltic Fleet, both a patrol's centre the original draws on the C runtime's `rand` of the thread that ran the country, the main thread's stream for both (section 53; `moving.md`, the fleets), which nothing here repeats - and **the attacks over the 48 hours**, the attack's every target, odds and joining unit logged on the running game (section 54; `moving.md`, section 11.2): a joining unit supports rather than marches where nobody else there can stand in for it - one already joined to the attack counting for nobody - where its province draws on any depot, not only where it is one, and where it does not stand in a target area, so the third of three German divisions at 1576 supports the attack on 1577 and a lone British division beside broken Italian defenders holds back, as the original's, the 12th at 5506 and the 4th at 5484 - over 48 hours 221 of 299 the same and 110 of ours alone, where 214 and about 142, the attacks of ours alone 10 where 16 - the 1750 and 2390 the original's run varies on, the burst near the 46th hour, and the 197. Infanterie-Division on 2102, an attack both make of the units on their way there, which the two runs differ on; entering unchanged, 1938's two of ours alone gone - and the crowding less `unit_cooperation` (section 55), which brings ours' attack on 2390, the one this run of the original stopped at entering, forward from the 11th hour to the 5th, so the 48 hours give 220 the same and 146 of ours alone, every one of the rise after that hour - and a burst at the 46th hour after a battle ours ended an hour before the original (the series does not restore the generator) - 190 before the fleets' war nobody declared and their forced pass were mended as read, which also took the fleet orders ours gave on entering that the original did not from 24 to 7 (section 25), and the air rebase's crowding counted over every air unit based at a base, which took the air orders ours gave on entering that the original did not from 18 to 4, the original's 5 all the same (section 26), and then the air base lists' overlord and puppets and the triage's two pairs of thresholds, which took them to none and the 48 hours' air orders of ours alone from 20 to 11 (section 27) - the Soviet front's one division of the reserve, and the fleets' and air units' orders. **A pair of countries' military access is read from a save and written since** (`savegame.md`, section 2 lists what a load reads).
   **From a new game** (since 2026-11-12, `probes/hoi.lua`'s `hoiNewGame` and hourly saves): the line's reach tests ask whether the
   areas are joined, as the original's (`moving.md`, section 10; `reversing/findings/FINDINGS-liveread.md`, section 60), and Italy's line
   of the second hour is the original's move for move, Tevere pulled to 9960; on 4 January 857 of 908 divisions where the save has
   them and 450 of 542 bound for its province (854 and 447 before), entering and the 48 hours unchanged, 217 of 299 and 135 of ours alone.
   The sealift's pick is the original's score for score (section 61) and its vote walks the original's hash map (section 62).
   Since 2026-11-13, with a join_air ending at its range (section 67), the hold list's weekly rebuild on the 1st, 8th,
   15th, 22nd and 29th (section 68), the peace-time +20 spread in single precision (section 69) and the garrison dropped
   scored by the garrison targets (section 70): on 4 January 892 of 908 divisions where the hourly saves have them, 902
   move or stay as theirs, 499 of 541 bound for their province, and every air figure theirs. With a dropped garrison
   taken out by the original's swap with the last entry (section 71): 896, 905 and 529 of 541; with the naval body's
   handled fleets taken off its ready list the same way (section 72), 906 and 530; with every province's terrain the
   running game's (section 74 - counted round the default text point two pixels south of the centre, which also leaves
   the weather check agreeing in every province), 897, 906 and 533; with a unit already redeploying given a new
   redeployment when sent far off (section 75), 901 placed; and with an inactive plan's powers made again from its order
   of battle (section 76), the plans' own power 93 of 106 where it was 44 - what still differs is shared by both of the original's
   runs, and the 1 Moukogo Kiheishidan's place is the new game's weather, a front over it that the original has not. **Britain's fleets are the hourly saves' since section 77** - a joining fleet aimed again only at midnight, and the
   fleet joined put on the handled list before its joiner - every country's fleets 101 of 101 and every theatre's 106 of 106.
   **Three more differences are the original's own run-to-run spread**, read on the running game (sections 75 and 77): its
   new game's weather differs between its runs in half the provinces, so the 1 Moukogo Kiheishidan and the Superga, slowed
   by a front ours has, are not faults here; and the Dutch East Indies' second sealift target came out 7780, 7744 and 6434
   in three runs. With a ship weighed once in the naval score and a country's own fleets handed out within the same reach
   as the enemy's (section 78), the plans' `min` 105 of 106 and 106 of 106 against the played save - the one left, Japan's
   Kwantung Army, is the hourly run's own: run B and a third run have ours. With a unit lent out counted by neither country
   for its officers (section 79), the plans' own power 96 of 106; with the AI's promotions for its leaderless headquarters
   (section 80), the enemy power 99 of 106. **What is left of the 4 January check is accounted for** (section 81): the
   sealift plans apart are the original's run-to-run order of areas, Italy's intercepts an hour early are the played run's
   own, Japan's air groups' fuel is the province's pool (about 0.05 fuel less at 4986 before the midnight draws, the daily
   pass's), and the last own and enemy power figures are organisation a fraction of a percent apart.
   **The plans' embark and debark that still differ vary with the original's own run**: two runs of the same new game gave
   Australia, Republican Spain and the Dutch East Indies other targets or another order of votes, and Japan another port;
   a third run, watched live, gave Australia a third order of its sealift's areas and a third debark (section 71) - so its
   1st and 4th Australian Divisions, apart from both saves, are the original's spread and not a fault here.
   **The 48 hours after July 1941 are set beside three runs of the original since 2026-11-14** (section 82): they give
   each other the same new way for 228 land units, another for 18, and one run alone gives one 105 times, so a difference
   is ours only where all three agree. The first found was the reorganisation's: a unit with a sealift `target`, or under
   one, keeps its commander, and a command is scored by how far the unit is beyond *its* reach - Italy's army group no
   longer walks to two armies the original never gives it, nor do Canada's, Spain's, China's, Brazil's, Argentina's or the
   United States' headquarters move; ways no run of the original gives 84, mostly the Soviet Union's and Germany's.
   With the friends told when a country's theatres are made or refreshed, and an agent's full pass asked after its area
   (section 83), a province changing hands sets off a full pass that hour for every friend near - Barce's capture moves
   Bulgaria's divisions in Serbia as all three runs do - and the ways all three give that ours did not fall 12 to 5. What
   is left is mostly downstream of a battle at 2390 that ours wins at hour 45 (an attack at hour 5 at odds just over the
   bar) and of Sinkiang joining the Comintern at 18:00 on the second day, which is the install's Lua drawing its
   invitation (`math.random(10)`) where none of the original's three runs drew it.
   **A new game's first month is set beside two runs of the original saved daily since 2026-11-14** (section 84): they
   agree on 902 of 908 divisions' places on day 7, 889 on day 14 and 856 of 892 on day 30. The first shared difference
   was France's two sealifts, which waited at their ports: a fleet on a plain way is sent to embark, and the AI's moves
   and fleet missions are held to no range - the original asks range only where the player orders. Divisions placed as
   the runs' on day 14 went 857 to 869, on day 30 825 to 831 and 834 to 850; Italy's divisions in Italy are now the most
   of what both runs share and ours misses. The agents check's `places=FILE` writes every division's place and way for
   setting two runs beside ours.
   **A war's start is set beside two runs of the original too** (section 85): 48 hours from `Ireland1939_09_06_18`, Germany
   six days into Poland, where the runs agree on 122 new ways and one alone gives 34. With the uncovered count leaving out
   the province attacked, ours gives 77 of the runs' shared ways where it gave 54, misses 33 where it missed 54, and gives
   46 of its own alone where 52 - still the furthest of the three tests from the original, and the next place to look.
   With a change of stance scoring the area at the stance it leaves (section 86), as a load's entering does it, ours'
   ways alone fall to 37 there and to 77 in the July 1941 series, where they were 102.
   **Its march speeds were never the difference** (section 88): the `march` check's `loaded` switch takes each division
   as the save loads it, and 57 to 60 of about 60 an hour agree where a new game's brigades gave 45. Two things were:
   a battle whose defenders have all gone picks no tactic, so its attacker walks at the plain combat pace; and the AI's
   move asks the click's test first, so a unit marching into a battle is neither halted nor pulled back - Poland's Armia
   Modlin kept on its attack. With both, ours gives 105 of the runs' shared ways, misses 14 and gives 26 of its own
   alone, where it was 94, 24 and 36; entering, 4 January and the July series are unchanged by them.
   **Britain's Royal Marines are the original's since** (section 89): the invasion ranking's staging areas - Germany's
   capital area failed for touching France's, France's ranked at -1926 - and the planner's friendly branch send the 1st to
   Newcastle for Cherbourg; a division boards at the embark port the hour it arrives and the transport sails behind the
   load; a unit at sea may not be shipped at war, so the 2nd fills Lerwick. The July 1941 series' shared ways went 186 to
   215 and its own alone 114 to 78. At the war's start the staging draw shifts the AI's generator, a German diplomacy
   change remakes Germany's theatres and a western one neither run makes moves its divisions: Germany's ways alone 17 to
   46. **That remake is the original's** (section 90): its own build from nothing, called on the running game at the same
   hour, makes the same four theatres province for province; what neither run had is the trigger - Britain's
   invitation to Australia, which the install's Lua makes only on a one-in-seven draw of the AI's generator.
   **A finished battle's toughness stays in the odds** (section 93; `moving.md`, section 11.4): the defence product its
   last hour made is never cleared, so four German divisions whose attack on 2390 is over still give odds of about 10 at
   noon on 16 July 1941 and the 6th H Arm Division keeps its way to 2448, as in all three runs; ours, counting toughness
   only while a unit fought, had fallen to 2.8 and sent it in. Against the July series' three runs ours' ways alone went
   75 to 58; at the war's start 110 to 113 the same, 9 to 6 missed and 45 to 42 alone. The same save's first odds on a
   loaded battle differ from load to load in the original - section 46's uninitialised cache - so 2390's attack is
   called off at entering in one recorded run of three.
   **A province is covered against a unit merely passing through** (section 94; `moving.md`, section 11): the original's
   count of units moving into a province asks where each one's way ends, not its next step, so the Soviet 5th Army
   crossing 1351 for 1530 leaves it covered and the 5th H Arm Division goes into 1395 at 21:00 by a plain move, as in all
   three runs. July: 216 the same, 57 alone, 4 none; the war's start 114, 5 missed, 43 alone.
   **The hour walks a country's units in the order of its own list** (section 95; `movement.md`, section 6): the save's
   tree children first, as ours already kept for reinforcement, where the hour had gone by number - so the 181.
   Infanterie-Division, 31st, looks at its support attack on 1750 before the divisions that start that battle and gets
   its way an hour later, as in both runs. Every battle's rolls fall otherwise after it, and the series moved with them:
   July 216 the same and 59 alone, the war's start 109, 12 missed and 45 alone - the misses a battle at 2213 that ours
   still fights at its 28th hour where the original's was over before its 18th, so 2213 falls later and Poland's
   agents redo their area six hours late.
   **An invasion planned for an hour takes its division out of its theatre's lists** (section 100; `moving.md`, section
   16): the Soviet Union lands the 195. Strelkovaya Diviziya at Trondheim at 04:00 on 17 July, which keeps it out of
   Smolensk HQ's split at 06:00, so the 173. is not dropped and sent to 1577. Ours planned nothing, for three reasons now
   mended: a candidate's spare is worked out again whenever its area differs from the unit before's, by that unit's
   agent; an area's enemy strength is brigades in thirds weighed against our friends' (`CAreaEnemies`, also an
   enemy-held area's need), where ours counted units, headquarters too; and the ranking's score is the original's in
   single precision, with its 30 for a resource and its twenties. July 219 the same, 1 missed, 53 alone.
   **A halted division still answers its order's province** (section 101; `moving.md`, section 10): the AI's halt posts
   its "no order" as a command, so until it runs the original's destination reader answers the old order's province -
   the Soviet 99. Strelkovaya Diviziya, halted at 144 at 06:00 on 17 July on its way to 1589, is seen bound for no
   position and pulled to 619, as in all three runs. The 78. and 117. Strelkovaya Diviziya at 10:00, next on the list,
   follow from 06:00, where the original's own runs part over the 176. Strelkovaya's way (1395, 2636 or 2390); no rule of
   ours was found wrong there.
   **The later-starts commit (`ba1b07b2`) moved the July series by a draw, not a rule**: from 219 the same and 53 alone
   to 189 and 104, through Italy's Cdo. Sup. Metropolitana sending its reserves to the Soviet front from 17:00 on 17
   July. At 15:00 Germany's foreign minister calls Italy into its war - against Mongolia, Their Finest Hour's `GER.lua`
   calling Italy against anyone but the Soviet Union once Paris is the Axis's - and Italy, of its faction, joins; its
   strategy made again takes Germany's eastern front into its home theatre's area. That step runs on the script's
   `math.random(6)`, which every script here draws on in turn (`lua.md`, section 3); the commit changed how often the
   scripts draw before that hour, and the roll that missed now hits. The original's three runs miss it, as two days'
   rolls at one in six will two times in three, and its rolls cannot be set beside ours. Nothing to mend; the series is
   set beside main from here: July 190 the same, 25 other end, 109 alone; the war's start 109, 12 missed, 45 alone.
   **Where a unit is bound is two readers** (`moving.md`, section 10): the pending one, which the attack and the line's
   look at its committed divisions ask, counts a division waiting on a support attack as bound for the province it
   supports; the movement one, which the pull, the count of positions, the headquarters, the detach, the sealift and an
   invasion's march ask, answers nowhere for it. Ours had one reader; given the support attack's nowhere alone, Poland's
   attack on 1749 lost its 30 Dywizja Piechoty, fell to odds of 0.04 and was called off at the war's start, which neither
   run does. July 102 alone, the 1. Gebirgsjäger-Division at hour 29 gone; the war's start, entering and 4 January
   unchanged.
   **The usage commit (`993908c0`) moved the series** to July 212 the same, 5 other end, 125 alone, 4 none; the war's
   start, entering and 4 January unmoved.
   **The line's rest gives every position one** (section 102; `moving.md`, section 7.3): where the share gives nothing
   out, the original gives two only where a unit there holds an entry on a list of its own, which no unit in the running
   game held - not where it is dug in, as ours had it. So Iraq's 1. Infantry Division is no longer pulled to 5463 at noon
   on 17 July: July 124 alone, nothing else moved.
   **The home production commit (`b68289c0`) moved the series by the draw again** - Germany's call of Italy came up at its
   first tick instead of its second, July 143 the same and 118 alone - and so **a run of the original's is now played back
   draw for draw** (`docs/replay.md`, section 9; section 103): recorded on the running game with the fact base's
   `probes/hoidraws.lua`, and `OpenHOI3.SaveCheck load ... series=... draws=FOLDER` puts the original's generator back each
   hour and answers every country's AI draws, on the AI's generator and in `math.random`, with the original's for it.
   Against that one run: 267 the same, 59 alone, 21 none, 6 other end, where without the draws 186, 128, 27 and 81 -
   Italy's join gone with the roll. The kit's series against the earlier runs still drifts with every commit; measure
   against the recorded run with its draws from here.
   **Each country trades once a day** (section 104; `trade.md`, section 9): the original hands the hour's trading a 24th of
   its list of countries by the hour of the day, so each trades at one hour, where ours rolled for every country every hour
   - about 180 draws an hour where the original makes 4 to 8, and the scripts' trading some 25 times an hour. Built: the
   draws line up with the recording's, the units' orders unmoved, and the trading's share of an ordinary hour 11.3 ms to
   2.5 (`docs/savecheck.md`, `profile`).
   **Where ours drew beyond the original** (section 105), the playback naming each extra draw's caller: a patrol's centre,
   drawn on the AI's generator where the original draws on a thread's C runtime `rand()` - now a `rand()` of its own,
   its lists swap-removed as the original's - and Italy's invasion ranking, 24 areas scored where the original scores 5,
   a fellow fighter's port counting only where an own port reaches it (`moving.md`, sections 14 and 16). **The war's
   start is recorded too** (`wz`): with its draws, 128 the same, 10 alone, 6 none, before and after; without them the
   patrol's change had moved it by a roll.
   **The ranking's staging step was right**: the original draws it inline, past the recorder, which now logs that one too
   (section 105); a July recording with it (`wr4`) has every draw of the AI's generator, and ours's staging draws match.
   **Then** each difference against a recording was read and built, liveread sections 106 to
   126: what a load draws before its first hour, a lent unit's officers, the scripts' first day after a load, the line's
   pull counting its picks on a count of its own, the countries' passes racing, the patrols' end and `rand()`, a way round
   a known enemy stack, the submarines' raid, a neutral's raided waters, a loaded game's first midnight, a redeployed
   brigade's organisation, falling back's stop, a raid's convoy ship, the country's day one country at a time, a province
   lost and a redeployment into an enemy's province, a support attack binding nothing for the rest of the pass, a fleet
   under bombs seen with no roll, and a battle started by the asker's order (`moving.md`, section 10; `navalcombat.md`,
   section 1). The recordings grew probes as they went (`wr5` to `wr19`: draws, the game generator's callers, every AI
   move with its caller, the reserve's picks, the sighting calls, the caches).
   **Then sections 127 and 128**: the paradrop planner and its daily list of weak enemy ports, an airborne
   army staged at its target's air base and a plane's passenger free to walk (`moving.md`, section 9.1), and a fleet the
   naval body rebases free for nothing else that pass, its orders refused for no range (section 14). Hour 41's weather was
   a name the comparison had not mapped, and is mapped in the kit's `runcmp.py`. **And section 129**: the AI's naval strike
   covers every sea in reach (`moving.md`, section 17.4). **And section 130**: the split's blocks taken in the order their
   region groups were made, standing in for the original's, which follows the heap and differs from run to run
   (`moving.md`, sections 7.2 and 19).
   **Then sections 131 and 132**: a strategic redeployment's supplies (`upkeep.md`, section 1), which had
   pushed Moscow's stockpile over the line the production script shuts supplies off at, and the submarines' raidable
   tonnage counted over every step of a convoy's way (`moving.md`, section 14), which had made the Soviet raids one draw out.
   **Open, in order**, measured against `wr19` (48 hours from `Ireland1941_07_16_07`, every probe) on 2026-11-19: 468 of
   469 land orders the same, none of ours alone, fleets 165 of 165 (none of ours alone), air units 26 of 26; `wr15` 467 of
   467 (one of ours alone, that run's original keeping the 3. Infanterie-Division off to 38), fleets 164 of 164 and air 28
   of 28, `wr14` 477 of 484 (4 of ours alone), 160 of 163 and 27 of 27, `wr11` 464 of 488 (27 alone), 147 of 167 and 26
   of 26 - `wr14` 466 and `wr11` 453 until Germany's orders of the hour were read as given and the reserve's half
   whole (below). **Every hour of `wr19` agrees draw for draw before its first battle, and no battle's dice
   part in its 47 hours**, so what is left of it is orders no draw shows - and the AI's own draws, which the playback
   counts by country. **Every `math.random` draw of `wr19` is the original's since 2026-11-19**: Cuba's and Haiti's two
   beyond at hours 27 and 31 were a puppet's debt revoke ours let through, which cost Britain the influence that pays
   its upkeep on the Dominican Republic, whose influence modifier then went and with it the friend Cuba's and Haiti's
   intelligence ministers saw (`aid.md`, section 1). **And every patrol draw but two**: the Soviet one left at 34 was a
   full pass the fall-back asks for the next hour, which ours wiped (`agents.md`, section 3); New Zealand's and France's
   at hours 6 and 29 the original makes too - read on the running game - and the recording lost
   (`reversing/findings/FINDINGS-liveread.md`, section 134), so a playback reports them as ours beyond. **Every draw of
   `wr15` is the original's in its 48 hours since 2026-11-19, and every offer the AI answers in `wr14` and `wr11`**: the
   offers answered one draw out (`CPactPasses.Answer`) - `wr15`'s at hours 24, 36 and 38, `wr14`'s at 24 and 36,
   `wr11`'s at 25 and 46, Sweden's Lua draw at 46 going with them - were the daily pass making every country's money after every country's trade, where the
   original makes each country's in its own day, after its trade and before the next country's - so `wr15`'s Soviet
   Union could not pay two Italian purchases at the first midnight and paid Hungary's supplies route, which the
   original's cannot, Hungary then offering Germany a trade the original never makes (section 140, read on the running
   game: the Soviet money country by country). The economy now runs a country at a time (`tick.md`, section 3), the
   savegame checks of it - `firstdays`, `supplypass`, `research`, `politics` - line for line as before, and a day no
   slower; the land, fleet and air scores of all four unchanged. **And every draw of `wr14`**: the Soviet `math.random`
   draw beyond at hour 26 was a tenth unit its production minister made, its supply share having come out of the
   midnight's sliders 0.10193 where the original's is 0.12134 - ours weighed every country's sliders after every
   country's day, the original weighs each in its own, before the later countries' days trade with it, so its supply need
   counts 0.814 supplies traded for where the day ends with 145.633 (`ministers.md`, section 5; section 141, read on the
   running game). **And every draw of `wr11`, so of all four recordings** but `wr19`'s two lost patrol draws: the last,
   at hour 36, was the raid's draw for the Soviet 4th Navy, a submarine flotilla given a raid from its base 782 at 10:00
   that found no way - the original's next pass cancels such a raid, standing in port with no pending destination, and
   frees the flotilla for the pass after; ours kept a raid out of that test (`moving.md`, section 14; section 142, watched
   on an unbroken run of the original - a load from one of a recording's own saves changes what the AI does there).
   **And Germany's orders of the hour are read as given by the later countries' counts** (`moving.md`, section 7.3; section
   143, from the recordings' logs): `wr14` and `wr11` part at hour 5 because the Slovak 2. Pesi divize's count at hour 2
   saw Germany's three pulls to 1306 in both runs, which ours read as the hour began; the 6. SS 'Nord' was then pulled
   again from an over-full 1306 and the reserves Germany places at hour 5 waited three hours. `wr14` 476 of 484 (466),
   `wr11` 463 of 488 (453), `wr19` and `wr15` unchanged, every draw as before. **And a held-back division's test for
   company halves the enemy's units in whole numbers** (`moving.md`, section 7.5; section 144, on the listing): the
   German 206. Infanterie-Division in 1808 had two idle divisions beside it against five Soviet units, which ours took
   as outnumbered and the original as enough, sending it to the ring at `wr14`'s hour 17. `wr14` 477, `wr11` 464.
   **Three new recordings, 2026-11-19, every probe** (48 hours each from `Ireland1941_07_16_07`, beside `wr19` in session
   eb4eed6b's scratchpad): `wr20`, `wr21` and `wr22`, the last with `probes/hoiodds.lua` (every attack estimate, look by look).
   **And a proposal is thrown away at its post while a diplomat is on his way** (`agreements.md`, section 1; section
   151, which corrects 145): `wr20` parted at hour 33, ours having Germany's foreign minister call Italy into its war on
   Mongolia, which the original's makes too and loses at the post, Germany's diplomat to Rome not due until 21 July. At first
   ours had it so by giving `GetAllies` the alliances alone, which is not the original's list:
   `GetAllies`, `GetNumOfAllies`, the `ally` scope and `num_of_allies` are the alliances and then the faction again
   (`CCountryLists.Allies`, the one list). Its nine other readers - battle plans' sharing, the ledger, the offer
   dialog, the allied objectives, the theatres screen, a Lua economy method, the underground's two - were built on that
   list and stay on it; which list each one's original reads was not checked one by one. All seven recordings
   play back as before: `wr20` 523 of 523, fleets 170 of 170, air 34 of 34. **Ours' attack estimates are the original's look for look** (section 146: `wr22`'s every
   Soviet look on entering to the thousandth, clean defenders among them).
   **And `wr11`'s and `wr21`'s entering is the recording's** (`replay.md`, section 9; section 147): the Soviet attacks on 1576
   and 1440 ours makes and those originals decline are at stance 4 in ours and in every entering made without
   `probes/hoidraws.lua` - the target weights logged live are ours to the thousandth, and those enterings attack as ours
   does - while `hoidraws.lua`'s breakpoints put Smolensk HQ's other front (779) at the head of its area, which moves the
   ramp's depot. Not a rule of ours. **And the march check looks at a unit the same pass has just reordered** (`moving.md`,
   section 9; section 148, on the listing): by its new destination and its old way, so the Soviet 15. Tankovaya, sent to 2509
   by the line at `wr20`'s hour 42, is cut to 2770, its old way crossing 2390, Germany's since that hour - ours had passed
   over such a unit. `wr20` 523 of 523 land orders (520), the others unchanged. `wr22` 468 of 468, 166 of 166 and 26 of 26.
   **A war-start recording, `wz3`** (2026-11-19, 48 hours from `Ireland1939_09_06_18`, every probe, T0 60791610): **and the
   pull's taken-without-test rule reads the standing as the pull began** (`moving.md`, section 7.3, step 7; section 149,
   on the running game): the German 71. Infanterie-Division, standing in 2443 on a strategic redeployment to 2700, is taken
   by 2443's pull twice, where ours took it and then the 56., whose way then moved the 4th Corps' pick on entering. `wz3`
   238 of 241 land orders (237), 2 of ours alone (8), fleets 128 of 137 (124); the July recordings unchanged.
   Open: (a) the orders the draws leave: `wz3`'s - its draws part at hours 16 and 43, where ours' Belgian and Luxembourg
   politics ministers, rolling into `Mobilization` as the original's do (Belgium's draw 1159696909, a multiple of 7), find
   Germany threatening, ask `CalculateWarDesirability(GER, them)` and its `CAIIntel` draws a unit, which the original's never
   do - `CanDeclareWar(GER, BEL)` is true in ours, every condition of `CDeclareWarAction::IsSelectable` on the listing passes
   on the save's figures (threat 96.714, alignment distance about 302, Germany's effective neutrality 0, no German unit on
   Belgian ground), and Germany's strategy has no `befriend` for Belgium (only `protect` 50); not found where the original
   stops, and in four days of a live run nobody's `CanDeclareWar` or `CAIIntel` was logged at
   all; its fleets and air from hour 15 (the RAF's Strategic Bomber Command); **hours 19 and 26 agree since 2026-11-20**
   (section 152: the 5.1.4 Lua's arithmetic at 24 bits, a convoy's harbour connected for its country, a trade convoy's
   partner by its far end, a country's trade convoys looked at and its convoys manned in its own economy, and a Baltic
   port ranked nought while the Baltic is closed to it), and of the routes after the first midnight 641 of 642 are the
   save's, Cuba's two with Canada and Italy, cancelled by the original's Cuba in its first two hours, surviving in ours -
   not looked into;
   `wr14`'s from hour 32 - Soviet divisions; `wr20`'s one of ours alone at hour 47, the
   German 6th H Arm Division sent at 2275 at odds 1.693 over a bar of 1.5 where the original makes no attack (no odds probe in
   that recording); `wr21` 440 of 468 and `wr11` 464 of 488, both from that entering on, so to be measured only past it;
   `wr11`'s twenty fleets are its recording's, which has no patrol
   draws (`P` lines, `probes/hoidraws.lua` since `wr14`), so its patrols roll ours: the US Cruiser Fleet 5's way at hour
   6 is every other recording's. A hook naming each `math.random` caller is in the session scratchpad as
   `dbg7-luarand.patch` (`OHDBG_LUARAND=TAG`); (b) **every fleet order of `wr19`, `wr15` and `wr14` is the original's**, none
   of ours alone (the British 31st and 41st Navies were a submarine fleet sent raiding that ours left free for the
   intercept, `moving.md` section 14; the German 33. Unterseebootsflottille, 5th and 6th Navy the sea targets' undeclared
   war and capital-area fifth and a fleet's share counted out of its own agent, `moving.md` section 12 and `agents.md`
   10.4; the Soviet Cernoje Flote an invasion's fleet under an order sailing an hour too soon, `moving.md` section 16) -
   what is left is `wr14`'s three - Britain's patrols there drawing from lists of two where the other runs' have one,
   its world having parted by then - and `wr11`'s twenty. The one land order of `wr19` ours gives otherwise, Tannu Tuva's 1ya
   Tunska Armiya at hour 2, is the runs' own: `wr19`'s and `wr11`'s originals send it to 2390, `wr15`'s and `wr14`'s keep it
   bound for 2275 as ours does - what a line counts of an ally's orders depends on the threads (`docs/enhanced.md`).
   **Every air order of `wr19` is the original's since
   2026-11-19**: the Omani dive bombers' rebase was Britain's waiting carrier groups, which ours had put on an airfield
   (`ministers.md`, section 6), and the German 26th Air wing's a multi-role wing ours let bar a bomber's move to a war
   candidate's front (`agents.md`, section 10.3); (c) `wr14`, whose dice part at hour 13, and `wr11`.

**Noticed in testing, and all mended the same day**: held keys, the number pad's Enter, the
right button, the opening view, the alert icons, the counter distance, a held arrow key's lag, the names of provinces
`positions.txt` does not place (`mapdraw.md`, section 4), the zoom's ease (`mapunits.md`, section 7) and the lend-lease
slider held to its limit (`sliders.md`, section 2).

As of 2026-10-19, stage 5's military AI built through its third piece, moving and attacking (the last paragraphs before *Loose ends*); before that, in stage 3 with stage 4 built as far as items 6 to 10 cut it - events and decisions, diplomacy through factions, politics and espionage, each in four pieces, and triggered modifiers, with occupation and revolt, the last of stage 4, built in its four pieces - and the economy of stage 2 next, buildings in the build queue first. Kept
current as work lands, so that picking this up cold needs nothing but this file and
`docs/mechanics/`.

The units exist (`docs/mechanics/units.md`) and are kept: they draw supplies, lose and
regain men, and are re-equipped (`docs/mechanics/upkeep.md`), and their organisation is
held and returned by how many officers their country has
(`docs/mechanics/organisation.md`). More are built: the queue is in, with the thirty units
the orders of battle start under construction (`docs/mechanics/buildqueue.md`), and the
four windows a unit is ordered from (`docs/mechanics/builders.md`). And they are on the
map: a counter each, and a menu that puts a finished one there
(`docs/mechanics/mapunits.md`). And the land units move (`docs/mechanics/movement.md`),
a selected unit has its panel (`docs/mechanics/unitpanel.md`), and fleets and air units
are given their orders (`docs/mechanics/fleetsandair.md`). And land units fight
(`docs/mechanics/landcombat.md`), with the battle on screen
(`docs/mechanics/combatview.md`). And they are supplied along a network
(`docs/mechanics/supply.md`): every province draws on a depot, supplies and fuel go out to
it province by province, and a unit draws on the province it stands in. And across the sea
by convoy (`docs/mechanics/convoys.md`), with a map mode that shows how it all stands
(`docs/mechanics/supplymap.md`). And fleets fight one another at sea
(`docs/mechanics/navalcombat.md`), and have their missions, the raid on convoys among
them (`docs/mechanics/navalmissions.md`).
In order:

1. **Air and naval combat**, which is what stage 3 has left. Cut in five -
   **the cut is this project's: the go-ahead was given, and the cut has not been reviewed**:

   - **the battle at sea - built** (`navalcombat.md`): fleet against fleet;
   - **a fleet's missions - built** (`navalmissions.md`): reserve, patrol,
     intercept, sortie, the raid on convoys and their escort, and the battle a raid fights.
     **Transport and invasion are built**, with carrying (`transport.md`);
   - **the battle at sea on screen - built** (`combatview.md`, section 10): its
     row in a fleet's panel and its window. **It was built with the land battle's marker on
     the map too, and that was taken away the same day**: the reading for the air side
     found that the original's marker is a land battle's alone. **The marker was there
     when it was reviewed in play, and the change has not been raised for a decision.** This piece was put here -
     fleet missions first, then the combat screen, then the new game's two
     days - ahead of the two pieces below. **Reviewed in play: "The sea
     battle window looked perfect"**; no picture of the original's was measured against it;
   - **the battle in the air - built** (`aircombat.md`): air superiority and
     the intercept, a mission's cycle from its base and back, what a country knows of a
     province, and the four hours an air battle lasts. **Read out of the original and set
     against nothing**, and it has not been reviewed in play;
   - **bombing - built** (`bombing.md`): ground attack and interdiction, the
     four strategic kinds, the strikes at ships and at ports, anti-aircraft fire, what a
     bomb does to a province and what comes back each day. **Read out of the original and
     set against nothing**, and it has not been reviewed in play. **A carrier's aircraft
     came later**, with carrying by air (`transport.md`, section 13);
   - **the battle in the air and the bombing on screen - built**
     (`combatview.md`, section 11): the row in a unit's panel and the window, whose list for
     the bombed side of a bombing is the province's buildings, stockpiles and production
     that the bombers' mission bombs, each with a bar of what is left of it. **Neither has
     a marker on the map: the original gives none**, to them or to a battle at sea. **Read
     out of the original, tried with real clicks, and it has not been reviewed in
     play**;
   - **the rest of the air orders window - built** (`fleetsandair.md`, section 4,
     and `aircombat.md`, section 2): the four shapes of a mission's area - point, region,
     circle, cone - with the three sliders, the right click that aims a circle or a cone and
     the shift that adds to one, the boxes of the hours, the two dates and "continuous", the
     readout of the day, the ladder that ticks the first row, what it remembers for the
     next, and the map's colours while it is up. **Read whole out of the original, tried with
     real clicks, and it has not been reviewed in play.** Nine things in it are the
     original's and look odd, and are built so (`fleetsandair.md`, section 4, and below),
     none raised for a decision: the priority is shown and never sent; a slider must move a twentieth
     before it counts; the figures show the sliders and not what a right click aimed; a cone
     loses its part west of north when it starts below north; clearing the ticked box of the
     hours leaves none ticked; the hint under the sliders is empty until accept is first
     greyed; the second rung of the ladder replaces the first; a month on keeps the day and
     runs past a short month; and the title stays when a right click moves the window;
   - **the air map mode - built** (`airmap.md`), the last of the air side on
     screen: grey, green where the player's intercepts reach and red where its air
     superiority does; a ring round each of its air bases for each range of aircraft there,
     red to green by their strength; the air bases and anti-aircraft guns as large pictures
     by their level, the large air base clicked before any counter - which is how an air unit
     at its base is picked in this mode; the three icons of the week's air battles and
     bombings; and the province's two lines. Under it, **a list of finished battles that
     keeps a week**, every battle of every kind going on it as it ends (`CCombatHistory`).
     **Read whole out of the original, tried with real clicks, and it has not been
     reviewed in play.** Four things in it are the original's and look odd, and are built so
     (`airmap.md`), none raised for a decision: its colours are not made again each day, only when the
     player's fighter orders start or go; a count of battles is a signed byte, so 128 in a
     week hide the icon; a beaten side is named by nobody; and an air base the player knows
     little of is drawn at the size of a level 1. Reading for it corrected the fact base
     twice. `Tab` reaches it after supply, and `--mode=air` starts in it.

   With that, **stage 3 has what it set out to have on the air side**; transport and
   invasion, and a carrier's aircraft, came with carrying.

   **Bombing** (`bombing.md`): a unit on a bombing mission flies out to a province of its
   list, bombs it for four hours and is told to return the hour after; home, it flies again.
   **A bombing is a battle of its own kind**, one to a province - of the ground, of land
   units or of ships - and a unit in one is not "fighting": a division under bombs marches
   and attacks as before. Each hour every wing fires at one target its mission goes for and
   then **bombs the province**: whole runs of its strategic attack, never fewer than one,
   each a die's worth off the buildings, the stockpile and the day's production its mission
   names. The province fires back with its guns and with one and a half times every friendly
   unit's air attack. **A building now has two levels** - what was built and what works of
   it - and a province's IC, roads, guns and radar are made from the second; what was bombed
   comes back a little every day, faster on good roads (`CProvinceRepair`).
   `OpenHOI3.SaveCheck bombing` flies one with the install's own units: four German wings
   over Poznan leave a fifth of its one factory after the first sortie and a tenth after
   three days. **Nine things in it are the original's and look odd, and are built so**
   (`bombing.md`, section 12), and **none has been raised for a decision**: a bomber with no
   leader finds a ship one time in a hundred, so strikes at ships wear the port and hardly
   touch the fleet - ten in a hundred more for each point of its leader's skill; a fleet in its port fires its air
   attack three times over; two units cannot bomb one city's ground together; interdiction
   flies only at ground its country sees into - the land along its border and its units'. In the
   client `--mission=GER:strategicbombing:1928` gives a country's air unit a mission, and
   the orders window gives all eight for the province clicked.
   **Reading for it corrected the air battle**: the hour in which a unit out of a battle
   starts no other ends with its first move, so one that flies on may fight at once where it
   arrives; and it named the radio's and the radar's technology keys, which are now in an
   air battle too.

   **The battle in the air** (`aircombat.md`): an air unit under air superiority goes round
   the provinces of its mission and flies at the strongest enemy air unit it knows of in
   them, one province ahead of it; one under an intercept waits at its base, watches its
   provinces and two steps around them, flies to meet the strongest enemy on its way in,
   and turns for home when it has caught it. A battle begins when a unit under either order
   finds an enemy air unit where it has arrived or stands - **anything in the air may be
   fought, and a unit sitting at its base only by a fighter and only while it is itself fit
   to fly**. Each hour every wing fires its `air_attack` in shots at one enemy wing, about
   half hit, and a hit costs a little organisation and less strength; after four hours it
   is over, a side worn to nothing falls back, and the units have an hour in which they
   cannot be fought again. A mission outlives its sorties: home under "return to base" a
   unit goes out again until its end hour. `OpenHOI3.SaveCheck airbattle` flies one with the
   install's own units: three wings of German bombers over Warszawa fight Poland's fighters
   ten times in two days and turn for home at two thirds of their strength, and the Poles
   catch them eight times more on the way.
   **Eight things in it are the original's and look odd, and are built so** (`aircombat.md`,
   section 9) - a beaten unit beside the sea flies out to sea, one too worn to fly cannot be
   attacked at its base and yet takes off every third hour, a wing's defence and its
   `air_defence` do nothing. Of that last, settled: "Yes thats a bug in
   the original"; the others, not known offhand, were to be noted - so
   they are noted there and nothing is changed. In the client `--mission=GER:airsuperiority:1928` gives a
   country's air unit a mission, and the orders window gives both for the province clicked.

   **The new game's two days - built** (`tick.md`, section 6), by the same
   decision. A new game no longer starts at its history files: as it is made it runs what the
   original runs before a game's first hour - a day, the filling of the provinces, a day, a
   month's pass and one hour, the clock standing still and the game not yet "running", which
   is when a brigade may have its own figure of organisation and nothing else, nothing
   decays and a convoy is manned for nothing. So two days of production, research, building,
   upgrades and rotation are behind the first screen. **Checked like for like, it is the
   start save's Germany**: given the laws that country's days were run under, every one of
   its 172 brigades, ships and wings has the save's strength and organisation, its manpower,
   officers, influence, abilities, technology and build queue are the save's, and six of its
   seven goods to the thousandth - supplies are 0.030 over in 8410, and were 3.3 under
   before what leaders do to a unit's use was built.
   **What a player gets is still not what the original's first screen shows**, and is not
   meant to be: there its AI has changed laws by then, the player's among them, and here
   the player's country keeps its history's (`docs/compatibility.md`, entry 6).
   `OpenHOI3.SaveCheck firstdays` sets the two side by side.

   **The battle at sea** (`navalcombat.md`): a fleet of a country at war looks each hour
   at the first enemy fleet in its sea province and rolls to see it, ship by ship; a
   sighting starts a battle and every other fleet there joins the side whose enemies are
   its own. **Each ship stands at a distance of its own** - two ships reach one another
   when their two distances together are within the shooter's reach - and each hour it
   picks a target by its side's positioning, fires, and closes the distance or opens it.
   Damage is two dice over the target's hull; a ship has no defence but that. A side
   whose ships average under one organisation has lost and its fleets run for the port
   they lie off; a battle nobody loses ends when the hourly roll to break off, which
   gets likelier by the hour and much likelier at night, has set the fleets counting and
   then passes again; and a fleet told to leave counts four hours before it goes.
   **Read out of the original and set against nothing**, like the land battle: no save
   has one. `OpenHOI3.SaveCheck seabattle` fights one with the install's fleets:
   Germany's battle fleet gives way to the Mediterranean Fleet after 17 hours and falls
   back to Wilhelmshaven, one British destroyer sunk; a Japanese and an American
   squadron break off after ten hours, two cruisers down. **Reading it found three things
   nobody had written down**: every ship has its own distance and closes it at a quarter
   of its speed; a ship that has lost the enemy shoots at its own side seven times in a
   hundred; and a fleet cannot be taken out of a sea battle in its first four hours.
   **Two things about it are the original's and look wrong, and are built so**: an idle
   fleet of a country nobody plays starts no battle, and a crowded fleet's stacking
   penalty leaves its ships hardly ever finding a target. **There is no AI**, so no
   enemy fleet leaves port: `--sail=ENG:10531` on the command line sends one to sea, and
   `--war=GER:ENG` with it gives the player's own fleet something to find. **On screen**
   (`combatview.md`, section 10) a battle at sea has the land battle's row and window - and
   no marker on the map, which is a land battle's alone - the window with halves of its
   own: each side's positioning, and a list of its
   ships whose pictures stand along their rows by each ship's distance, so that the two
   fleets are seen closing across the gap between the lists. Built from a reading and
   tried with real clicks; nothing of it was set against the original.

   **A fleet's missions** (`navalmissions.md`): an order is asked every hour whether it is
   still going, and that is where a mission does what it does. A **patrol** goes round
   the sea provinces beside its own, shadows a foreign fleet it sights - which makes that
   fleet twice as easily seen and, from the day's turn, the water known without a roll -
   and every twelve hours tries the convoys where it is. A **convoy raid** is the same
   round with no shadowing, and a raider starts no battle between fleets. An **intercept**
   waits in port, sees an enemy in its province or beside it without rolling, and goes
   for one no stronger than itself. A **sortie** sails out and turns for home on
   arriving. An **escort** sails up and down the stretch of a convoy's route within its
   range. A **reserve** lies in port and once a day gives its sound ships for the worn
   ones of the fleets beside it. A fleet of the player's too worn for its stance makes
   for the nearest harbour. **A raid on a convoy is a battle**: the convoy's escorts and
   transports become a throwaway fleet of destroyers and transport ships, five rounds of
   the battle at sea are fought on the spot, and what that fleet lost comes off the
   convoy - which then wants escorts, is given them, and keeps out of that water.
   **Read out of the original and set against nothing.** `OpenHOI3.SaveCheck raid` sends
   the install's raiders at the install's convoys: Germany's battle fleet in the Channel
   Approach sinks 37 British transports in a month. **Six things in it are
   the original's and look wrong, and are built so** (`navalmissions.md`, section 12) -
   the plainest that **an interceptor goes out once** and then lies in port under its
   order, and that **a patrol sinks convoys**. Settled: "All those
   things are correct, and they may be bugs, but thats ok." In the client `--mission=ENG:patrol:10531` gives a country's fleet a
   mission, there being no AI to.

   Supply came before it, cut in three, and **all three
   pieces are in**. **It was reviewed in the game the same day** and nothing
   was raised against it.

   **The network, built**: the land cut into areas - what one country controls, touching,
   each province with more than one level of infrastructure - areas on one side grouped, a
   depot picked for each group, a depot found for land its group gives none, and every
   province's distance from its own; with what a province can pass in a day and what a load
   loses crossing it. **It agrees with three savegames province for province**: the same
   4,400 provinces out of supply and the same 402 that pass without limit
   (`OpenHOI3.SaveCheck supply`, `supply.md`, section 9). **And the original was watched picking
   a depot**: Manchukuo on Hamhung as the game starts, on Pusan with North Korea released,
   on P'yongyang with both - and the score gives all three. In the original a released
   puppet draws on its own capital for some days first; here it is in its master's group at
   once, and stays so on purpose (`docs/compatibility.md`, entry 9). An account given beforehand said that
   a puppet is in its master's network unless the two do not touch, and that allies keep
   their own; both were read so.

   **The daily pass, built** (`supply.md`, sections 11 to 17): once a day, before any
   country's own day, the provinces are gone through furthest from their depots first; each
   works out what it is short of fifteen days of what its units ask for, takes what the
   provinces nearer the depot held the day before, and passes the rest of its want inward;
   then what any province holds spare goes one province inward. **A unit draws on the
   province it stands in** - its share of what lies there - and on a friend's depot its
   country pays the friend. **A marching unit takes its fifteen days with it.** **A day's
   supplies and fuel are made where the factories are** and come to the stockpile a province a
   day. And **a new game fills its provinces first**: the pass run 251 times over, with the
   stockpiles put back each time, in about two seconds, between the two days it runs before
   its first hour. The readout of a selected
   province says what lies there, what its units ask for and what the day asked of it, and
   the unit panel's supply and fuel bars are real.

   **It reproduces the original's own figures**: with the units, laws and production of the
   reference start-date save, a day, the filling and a day give **184 of 234 networks the
   same in every province and every figure the save keeps** - Germany's 245 provinces,
   Sweden's 210, Turkey's 195 (`OpenHOI3.SaveCheck supplypass`, `supply.md`, section 17). It
   was 124 before the convoys and 171 before what leaders do to a unit's use.
   The others differ by what goes in: the original's AI has units on the move and has moved
   shares of IC. **Reading it found four
   things nobody had written down**: what a load loses is an amount and not a share; a
   marching unit carries its supplies; a puppet's stockpile drains into its master's
   network; and the original runs a day *before* it fills the provinces, so what that day
   made away from the capitals is lost.

   **The sea and the screen, built** (`convoys.md`, `supplymap.md`): a country's supply
   convoys are made for it - at peace one to every harbour of each block of its land across
   the sea, the depot's first - each finds its way by the original's search, wants so many
   transports for the length of its way and the size of the harbour it ends in, and lands
   each day what those harbours have room for; resource convoys bring home what cut-off land
   yields, which waits in the block's largest harbour; a country's transports and escorts are
   shared out among its convoys each day, supply convoys first; and a new game gives every
   convoy its ships for nothing and every country a free transport for each two of its base
   IC. **All 261 convoys of the reference start-date save come out of it**: the same runs
   with the same goods, the same way province for province, the same transports and escorts
   on each, and the same free ones left over for all 20 countries that have any. **Reading
   it found three things nobody had written down**: an area's harbours are kept largest
   first, so "the first harbour" is the largest; a convoy lands in harbours and the daily
   pass carries it to the depot; and the yield of land that draws on a depot in the capital's
   block counts as produced at home. **The supply map mode** colours the player's land green
   where it holds what was asked of it, yellow where it is behind, red where it is cut off,
   with red stripes on a road that is full - `Tab` goes round the political map, the terrain
   and supply - and the tooltip of the province under the mouse says what the original's
   does, line for line and in its colours. Nobody attacks a convoy yet, none is traded for or lent - building them came later, `convoylines.md` - and there is no
   list of them on the production screen.

   **The areas were wanted by three older rules**, each of which had guessed at them: home
   production, the `overseas` modifier and where a finished unit may be placed. All three
   now use the area as read, and the save's home production of metal is right for 78
   countries of 78 where it was 76 (`supply.md`, section 10).

   Land combat came before it, in three pieces, and all three are in.
   **A battle exists**: a land unit walking at a province an enemy stands in
   starts a battle for it and fights from where it stands; each side's units go on the front
   until the battle's width is used and the rest wait in reserve; each hour both sides
   shoot and the damage is settled; a front unit with no organisation left falls back; a
   side with nobody on its front has lost; the winner walks in and the province changes
   hands; and the attack leaves a delay of a week or so (`landcombat.md`).

   **And the hour's circumstances count**: fifteen things multiply into a unit's attack and
   defence each round - a river, a strait, forts, the ground, the night, the weather,
   experience, combined arms, dissent, lack of supplies, being dug in, crowding,
   envelopment, several battles at once, its country's cores - with day and night by each
   province's own clock and digging in a level a day (`landcombat.md`, section 4) - and since
   then the leader and his traits, the difficulty setting and encirclement.
   What still waits - shore bombardment and the rest - is listed there. **The weather's part is built, and the weather too** (`weather.md`).

   **And it is on screen** (`combatview.md`): a battle the player has a part in has a round
   marker on the map, green, yellow or red by how it goes for him, with the attacker's share
   of the two sides' strength on it; the unit that attacks has the red arrow; its panel ends
   in a row for the battle; and a click on the row or on the marker brings up the battle's
   window, out of the original's `combat.gui` - the two flags, the picture of the ground,
   an icon for each thing in play, each side's tactic, and its units on the front and in
   reserve. **With the window came the tactics** (`landcombat.md`, section 11): each side
   picks one out of `common/combat_tactics.txt` by weight when the battle starts and again
   every day of it, and a tactic the other side's counters does nothing. Most of what tells
   one tactic from another asks for a leader, and there are none.

   **The fight was read and not watched.** None of the reference saves has a battle in it,
   and the original's rolls cannot be made again here (`landcombat.md`, section 8), so
   nothing sets a round against the original's hit for hit. **Five things about it were
   settled**: a battle of two like divisions lasting about a
   week "seems right"; an attack delay stops all movement but the walk into the province
   attacked, where a unit may arrive with it still running, which is what is built; occupied
   ground is striped; units that attack together stand on the front until the width is used
   and the rest are reserves; and one that joins later waits in reserve and comes up by its
   chance - which is how it was read. `landcombat.md` ends with what is not established, and
   `OpenHOI3.SaveCheck battle <install> [attacker] [defender]` fights one with the install's
   own units and says how it went: Italy fails across a river against Ethiopia at Gurbo in
   181 hours, Japan takes the town of Tianjin in 347, and a German division sent across the
   Rhine at the Maginot Line attacks at four hundredths of its strength.

   **What is on screen was set against the original**: three screenshots of a battle in the original,
   of the same day - the marker, the panel's row and the window. They corrected four things
   about how the interface draws, none of them about battles: a bar's picture is drawn
   upside down, a turned flag turns about its middle, a round shield cuts its flag to a
   disc, and a name too long for its box ends in three dots (`interface.md`, sections 5 and
   7). With those the window's upper half lies on the original's to within a pixel. **Ours was
   reviewed in play** - "Looks very good" - with the request that opening the window should not
   move the map, which the original's row in a unit's panel does (`docs/compatibility.md`,
   entry 8).

   **There is no diplomacy, so a war has to be given**: `--war=GER:POL` on the command line,
   which is `CStartWarCommand` and nothing like a declaration. On the start date only Italy
   and Ethiopia are at war. **And there is no AI**: the enemy stands where its order of
   battle put it.

   Movement, cut in three, was done before it as far as
   it goes without an enemy: the order, the route and the march for land units; the unit's
   own panel; and fleets and air units, with the window of orders that sends them, their
   range, the sea's own distances, and the port and the airfield a docked fleet and a
   grounded wing are picked by (`fleetsandair.md`). Every order of a fleet or an air unit
   but a move and a change of base is a mission against somebody, and waits for the battles
   at sea and in the air.

   **Fleets and air units have not been looked at beside the original.** They were built
   from the reading and checked with real clicks - a port clicked, a sea province right
   clicked, the window's row and `accept`, hours let go by - and their sailing, their
   route and the whole table of distances by sea agree with the original's saves and its
   own cache. What has nothing to check it but the reading and the art: how big a
   building's picture is on the map and from what zoom, the orders window beside the
   original's, and which unit of several a click on a port brings up first.

   **The unit panel was set beside the original**, one idle
   infantry division in both. It was built from the reading and checked with real
   clicks - a row of a unit above, an order and the button that halts it, the three
   checkboxes. A screenshot of the original mended three things, each now measured on it and none
   read: where a turned bar stands, that the panel's entries touch, and where the name
   sits in its box. `unitpanel.md` ends with what is still unseen - a headquarters, a
   unit on the march.

   **The march's speed is checked** against four saves of one reference game made
   on 2026-10-09 with units on the move: `OpenHOI3.SaveCheck march`, 301 of 301
   divisions to the thousandth over four hours (`movement.md`, section 5). The weather's
   part in the speed was built for it; the weather itself is not. The hour of an arrival
   and the route are not what that check covers for a division; for a fleet and an air
   unit it covers both (`fleetsandair.md`, section 6).
2. **Leaders** (`leaders.md`), taken up next. Cut in four
   the same day - **the cut is this project's**:

   - **who they are and who commands what - built**: `history/leaders` and
     `common/traits.txt` read, a leader's skill from his experience, who is in service as a
     game starts and from the day his history first gives him a rank, the rank each level of
     a unit takes, and **the choice of a leader for every unit that has none** - his skill
     and a set amount for each of his traits that suits the unit, the first of equals
     winning - as a game is made and as a unit is put on the map or joined. **It is the
     original's unit for unit**: the start save's 1555 unit leaders and 101 countries'
     leaders in service all agree (`OpenHOI3.SaveCheck`). The panel shows a unit's leader,
     in red where he has not the rank, and his portrait. **Eight things in it are the
     original's and look odd, and are built so** (`leaders.md`), none raised for a
     decision: an order of battle's leader goes on whoever he is; the day's putting in
     service gives rank 1 and nothing later in a history is applied; a division of one
     brigade is never given one; the paratroop trait never counts towards choosing; the
     defensive one suits only a unit with a garrison brigade; the rank that counts is
     looser than the rank that is chosen; a trait's figure plays no part; a dated skill
     does nothing;
   - **how far a command reaches - built** (`leaders.md`, section 8): a
     headquarters reaches in full within its radio's radius - 200 km for a corps, 400 for an
     army, 600 for an army group, 2000 for a theatre - less out to twice it and not at all
     beyond, the links multiplied up the chain; a leader's trait comes down the
     chain halved at every step; the army's commander adds his skill by his reach to every
     brigade's organisation ceiling, and the army group's takes a twentieth a point off what
     its units use, with the `supply_consumption` traits. The radio icon of the unit panel
     and the broken dark red line on the map show a unit out of range. **Read whole out of
     the original and checked against the start save**: the organisation of all 764
     brigades under a commander agrees (142 before), 62 of 65 capitals' use of supplies
     (38), and 184 of 234 supply networks in every province and figure (171). Each rank's
     skill has its own part, as set out - the division's,
     corps' and theatre's are in battle and wait for the next piece. **Two more things in
     it are the original's and look odd, and are built so**: the reach drops from half to
     nothing at twice the radius, and a new game's stockpile is reckoned before its leaders
     are chosen. The first was raised for a decision; the other nine have not been;
   - **what a leader does in a battle**, cut again the same day, the cut this project's:
     - **in a land battle - built** (`leaders.md`, section 9; `landcombat.md`):
       a unit's leader's bonus - 5% a point of skill, with his offence or defence trait and
       his trait for the ground - every other trait in the figure it names, the theatre
       commander off crowding, the corps commander bringing reserves up, a defender's leader
       in the order of its front, a leader in shattering, a side's highest ranked leader in
       its tactic and the `trait` condition read for it, and the chain's speed traits in a
       march. **Read out of the original and set against nothing**, as the land battle is;
       reading it confirmed the defender's front order off the instructions and found a
       corps in reserve counting its own commander. **Three more things look odd and are
       built so**: a unit whose own leader lacks the rank or the skill gets none of the
       leader's bonus, its commanders' offence and defence traits with it; `fort_defence`
       and `surprise_chance` do nothing; the `trait` condition asks the leader's own traits
       only. The aggressiveness a tactic is picked with is the leader's unit's (`unitpanel.md`, section 9); then plans were the AI's;
     - **at sea and in the air - built** (`leaders.md`, section 10;
       `navalcombat.md`, `aircombat.md`, `bombing.md`): a unit's leader's bonus on every ship
       and wing - his skill alone, no trait - where he has the rank; his skill, whatever his
       rank, in drawing a fleet up, in a ship's or a wing's choice of target and in a bomber
       finding ships; a side's leader in its positioning at sea and against friendly fire;
       and eleven traits where they name, spotting to strategic attack. Two technology
       figures went in beside the admiral, `targeting_chance` and `targeting_choice`.
       **Read out of the original and set against nothing**; most of it had been read
       before, and the reading named those two figures' keys in the record, and found the
       fact base's "an admiral of skill 5 draws his ships up at exactly half their reach"
       missing the floor that leaves one further. **Two more things look odd and are built
       so**: an admiral too junior for his fleet still draws it up and picks its targets,
       and `dissent_impact` does nothing at sea or in the air;
     - **the experience and the traits a battle gives - built** (`leaders.md`,
       section 11): every unit's hour in a battle or a bombing gives experience - a die, the
       size of the enemy, the defines and the `xp_gain` traits - to each brigade, ship and
       wing, to its leader and, at a share each step, to every commander above; a leader's
       skill rises from it, faster the further below his best. Each side's leaders bank their
       hours in battle and have them counted, when a unit leaves the side and at the end,
       towards the traits of `common/gainable_traits.txt` whose condition holds - six
       conditions read for it, the tactics' condition made a battle's. **Read out of the
       original and set against nothing**; the start check still agrees leader for leader.
       **Four more things look odd and are built so**: a raid never counts its raider's
       hours, so `seawolf` cannot be earned by raiding; `has_combined_arms = no` holds like
       `= yes`; a battle broken off is won by both; a ship with no target learns nothing;
   - **the window a leader is chosen in - built** (`leaders.md`, section 12), with
     his place in a battle's window: opened from a unit's leader, it lists the owner's leaders
     of the unit's kind who are free, through a filter of traits, sorted by name, skill, traits
     or rank **with the original runtime's own sort** - copied step for step and checked against
     the original's code run under an emulator on 1,360 lists, since which of equals comes
     first is the sort's - and posts four commands: a leader given, a rank up or down, every
     leader taken off after a confirmation, and the country's own choosing turned off. A
     battle's window shows each side's highest ranked leader, his portrait and the arrow of
     initiative. **Read out of the original and tried with real clicks; it has not been
     reviewed in play.** Reading for it corrected the fact base's rule for when the unit panel's
     leader button may be pressed. **Six more things look odd and are built so**, none raised
     for a decision: the portrait opens the window where the button cannot be pressed; nothing asks whose
     unit it is; an expeditionary force's refusal is undone by the original's own last test; a
     general promoted is taken off his unit while the window's head keeps him; a filter with
     everything off is forgotten; and "remove all" closes the window before it is answered.

   **With that, leaders are built** as the cut set out; the AI's own reshuffle, leaders events
   make, and the window's tooltips wait (`leaders.md`, *Not built*).

3. **Tooltips, for everything built so far** - decided, after
   leaders and not before: the leaders to be finished as planned, then tooltips for
   everything already built. **The mechanism is built**
   (`docs/mechanics/tooltips.md`): read out of the original, tried with `--click`,
   and it has not been reviewed in play - the one box from `core.gui`, a tooltip's delayed
   half under a line of dashes once the mouse has been still, an element's tooltip hanging 64
   below its corner, the box kept inside the right and bottom of the screen, and a button's
   shortcut, which is all that shows yet. **No `.gui` file sets a tooltip of its own**, so
   every tooltip is a screen's code; what each says is read and built a screen at a time, in
   this order, the cut this project's:
   1. **the map's - built** (`tooltips.md` section 7): the province under the
      mouse, `ProvinceTooltip_Build` read whole - a selected army's warning, the name and
      owner, the flags (`@TAG` in text draws a flag), the terrain, political, supply and air
      modes' parts, and the distance from what is selected. Tried with `--click`; it
      was set beside the original - "the style looks good" - and on a screenshot of the original
      the tooltip stands over the minimap, which waits for the minimap. The readout no longer
      carries the supply and air lines;
   2. **the top bar's - built** (`topbar.md` section 14): by the element's name -
      each picture a heading with its description to come, each resource's number its day's
      ledger, IC, dissent, diplomacy, national unity, officers and manpower with the figures
      behind them, and **where a modifier comes from**, source by source with its name, which
      four of them end in (`modifiers.md`, section 8). Tried with `--click`; reviewed in
      play: "Looks good". Three oddities are kept as read (`topbar.md`,
      section 14);
   3. **the production and technology screens' - built** (`productionscreen.md`
      section 8, `technologyscreen.md` section 9, `sliders.md` section 6): by the element's
      name - the resources' ledgers, a strategic resource with each province that gives it, the
      bombs, the buttons, a build queue line by its element with its brigades drawn as their
      counters (`£` in text, `tooltips.md` section 7); **what each of the ten sliders' shares
      would do at the slider's position**, with the lock line on the knob; where leadership
      comes from, a tree entry, a queue line with research efficiency, a category icon's speed
      and **the start button's days at full funding**. Tried with `--click`; reviewed in
      play: "Looks good". Two parts wait for readings of their own:
      **what a level of a technology does**, which a tree entry's tooltip and the panel's
      `effects` list are made of, and **why a technology may not be researched**, which its
      `allow` block says;
   4. **the four builder windows' - built** (`builders.md` section 11): each
      window's own routine read whole - **only the column headers speak**, a name and then what
      the column means, the four step buttons say "Ctrl + LMB to add or remove 10", and the
      designer's combined arms icons say their group; **the designer's terrain summary**, its
      brigades' ground, river, night, fort and landing figures averaged; and **the practical
      icon**, how much cheaper the country builds what it teaches. Tried with `--click`; they
      have not been reviewed in play. The step of ten is Ctrl now, on the tooltip's word,
      where it was shift. Reading for it corrected the fact base: the routine it had as the
      builders' headers is the ledger's;
   5. **a unit's panel - built** (`unitpanel.md` section 10): every entry's own
      routine read whole - the header, the status, the order with what each kind of order
      calls itself, the brigades with **a brigade's summary** (its model by name, its
      strength, organisation and experience, a ship's speed and range, and the level of each
      technology it carries, a level named by its text or by **a model year**), the buttons, a
      headquarters' row, and **a leader's own tooltip** - his rank, command, skill, how far to
      the next and his traits. A text box over a button now answers first where the mouse is
      over it and leaves the button its clicks (`CGuiObject.PassiveTooltip`). Tried with
      `--click`; it has not been reviewed in play. Supply and fuel came later, and the
      attrition breakdown (section 10.2, tried with `--click` at Edd and
      Vercelli); a base's supply, the speed's terms and the hourly regain wait for what they
      describe (*Loose ends*). Reading for it corrected the fact base: the order of the radio lines' text and
      line break, and that a headquarters out of reach is yellow;
   6. **a unit's other windows - built** (`mapunits.md` section 10,
      `fleetsandair.md` section 8): read whole - **the deploy menu's lines** list their unit's
      brigades by their counters, a finished fleet's or air unit's line nothing; **the orders
      windows** say why `accept` cannot be pressed, the stance and the priority, the air
      window's shapes, continuous box and day readout, and each row its order's description,
      the fleet's with how far out of reach it is. **Both windows' priority buttons say
      nothing**, the original asking twice for a name its file does not have. A list's rows are
      now searched for a text box that answers (`CTooltips`). Tried with `--click`; they
      have not been reviewed in play;
   7. **a battle's window - built** (`combatview.md` section 12): the window's
      routine and every entry's read whole - the terrain, the width, the retreat, the arrow
      between the tactics, **a tactic's own text** with what counters it and what it counters,
      each side's leader with his initiative; **a land unit's whole** - its leader, attack and
      defence, what each combat modifier is worth to it, its side's tactic as the side feels it,
      piercing and armour; **an attacker's reserve its chance of coming up**, where the
      defender's say a unit's whole; a ship's target, positioning and reach; a wing's attack
      and defence; the icons of the modifiers in play; the close button `CLOSE`; and **the row
      in a unit's panel**, each side's units by name and what they come to, with `VERSUS`
      between - where **one fleet's ships run together**, the original's. Tried with
      `--click` on a battle at Chrzanow; they have not been reviewed in play. A landing's
      lines, the bombed side's rows and a bombing's addition to the row wait (*Loose ends*);
   8. **the leader window's - built** (`leaders.md` section 13): the window's
      routine read whole - the trait filter first and final, then a row, then by name, and what
      is left to the unit panel header's names, so **a row's button says the header's "Assign
      new leader."**; a portrait the leader's own tooltip, `gaintrait_info` the traits he is on
      his way to, **a trait's icon its name and a line for each effect**, a filter row what its
      trait does, the filter button how it works. The leader's own tooltip now says how many he
      may command only where he commands a fleet or an air unit, which corrected the unit
      panel's reading. Tried with `--click`; a screenshot of the original shows
      a trait's icon answering with its name, which settled that the original shows them;
   9. **the technology screen's last two - built** (`technologyscreen.md`
      section 9; `CRequirementText`, now `CConditionText`, and `CTechnologyEffectsText`): read whole out of the original,
      tried with `--click`, and they have not been reviewed in play. **Why not** is the
      `allow` block's account of itself, every condition with a red or green asterisk and the
      words turned round inside a "none of" - **indented as the mod's DLL corrects the
      original**, by decision (`docs/compatibility.md`, entry 10). **What levels do** is the
      units and building a first level allows, each usable unit type's figures folded onto one
      line, and 46 country-wide figures, the tactics, groups, missions and decay - every
      figure times the level the entry speaks of. `activate_building` and `listening_station`
      are read for it.

   **With that, every screen built has its tooltips**; from now on a new screen comes with its
   own.

4. **A look at the screens beside the original**, figure by figure. It needs nothing
   built, only the game open, so it can happen whenever suits. The specs each end with
   what a look would settle. The production screen has four needs to look at and the
   lines of its build queue. **The four builder windows have been tried twice by hand**,
   a day apart; what was wrong is mended and the second time they
   were found right (`builders.md`, section 10). Nothing in them has been measured
   against a screenshot, and `builders.md` ends with what that would settle: where each
   figure sits, the checkbox's and the combined arms strip's frames, the panel with nothing picked
   (the template buttons are settled: every country has twelve templates). **The near counter is measured against a
   screenshot of the original's**, which put its figures on their line and
   its name down its right edge; `mapunits.md` ends with what a further look would
   settle - a counter's size at a given zoom, the far counter's texts, which way a stack
   fans.
5. **What the builder windows leave unread**, none of it in the way of ordering a unit:
   the name and the picture of the historical model a type is shown by, the name of each
   level of a ship's technology and the text of what it does, the description of a wing
   or a brigade, and what saving a template does
   (`reversing/findings/FINDINGS-builders.md`, the end).
6. **Stage 4: events and decisions**, taken up by decision ("Ok
   lets go") after the cut was raised for a decision: reading the script; what a trigger answers; what
   an effect does; and an event firing and a decision taken, with the event's window and the
   decision screen. **All four are built**; what waits for other systems is in
   *Loose ends*. **Then, by decision ("Lets finish the event and decision stuff
   first"), three more**: the words of conditions and effects, the on_actions, and messages -
   read out of the original together by a wave of seven - **all three built**.
   1. **reading the script - built** (`docs/mechanics/script.md`;
      `Content/Script`, `Sim/Script`): read out of the original by a wave of three
      (`reversing/findings/FINDINGS-eventfiles.md`, `FINDINGS-triggergrammar.md`,
      `FINDINGS-effectgrammar.md`) - the words a file is cut into, an event's, an option's and
      a decision's keys, the mean time to happen, all 153 trigger keywords and 91 effect
      keywords with the shape of each one's value, and the names the original looks a key up
      in when it is no keyword, in its order. **Every problem is reported where the original
      is silent** - an unknown key, a name nothing has, a value of the wrong shape, and what
      the original does that a file cannot have meant, `limit` inside a scope the plainest.
      **The base game's 232 events and 74 decisions load with no unknown key**, and with four
      problems, all the base game's own: a `controls` with no `=`, `units_in_province = GER`,
      and two events sent that no file has (`script.md`, section 10).
      `OpenHOI3.SaveCheck script <install>` lists them. Nothing fires yet;
   2. **what a trigger answers - built** (`docs/mechanics/triggers.md`;
      `Sim/Script`, with `CConditions` the way in): the scope and its eleven forms, the four
      blocks and the five sets, and every leaf the simulation can answer, as the original
      answers it - `month` from nought, `war_with = REB` true for everyone, `neighbour` asked
      of the other country's list, a province's number throwing the country away. The 78
      leaves nothing had read were read for it by a wave of three
      (`reversing/findings/FINDINGS-triggerleaves.md`). **A condition about something the
      simulation does not hold yet answers false and is reported as unbuilt** - diplomacy,
      the government, parties, flags, revolts, espionage, the AI's missions, a war's record
      (`triggers.md`, section 8) - by the user's decision: feeding them from
      the history files "would just be adding a system that is wrong and would be removed
      later on anyways", since that state will be the country's own when its system is built.
      Laws, the government's posts, the faction, the overlord, technologies, IC, manpower,
      dissent, national unity, units, convoys, wars and alliances answer.
      `OpenHOI3.SaveCheck conditions <install>` asks every event and decision of every
      country on the start date: 16 events hold for somebody, and **5 of them only because
      an unbuilt condition inside a `not` makes the `not` true** - and they are to fire all the
      same, by decision ("Just fire them");
   3. **what an effect does - built** (`docs/mechanics/effects.md`; `Sim/Script`,
      with `CEffects` the way in): the scope blocks, `limit` in a scope doing nothing, the
      eleven blocks that pick members with the state of chance each moves, `random` and
      `random_list`, and the effects on what the simulation holds - flags, variables and the
      modifiers an event gives (new state, step 13 of a country's modifier and step 5 of a
      province's, `common/event_modifiers.txt` read for them), a country's figures, goods,
      capital, abilities, ministers, leaders, an alliance and a war, a province's figures,
      buildings, resource, name, cores, owner and controller. The 68 effects nothing had read
      were read for it by a wave of three (`reversing/findings/FINDINGS-effectrun.md`).
      **What the simulation does not hold does nothing and is reported** (`effects.md`,
      section 8): diplomacy, factions, the government and parties, revolts, espionage, the AI,
      units an event gives, and `country_event` and `province_event`, which wait for the next
      piece. `OpenHOI3.SaveCheck effects <install>` runs every effect of the base game once:
      2,882 in 615 blocks, under a second, and nothing trips;
   4. **an event firing and a decision taken - built** (`docs/mechanics/events.md`;
      `Sim/Events`, the two commands in `Sim/Commands`, `Interface/Events`, and
      `CEventWindows`, `CEventWindowView`, `CDiplomacyView` and `CDecisionEntry` in
      `src/Screens`), read out of the original by a wave of three
      (`reversing/findings/FINDINGS-eventfire.md`): each country's candidate events made
      again each month - a loaded game's none until then - the day's roll on the mean time to happen,
      the firing - `immediate` first, a person's event opened, the AI's option drawn and
      posted - `fire_only_once` by the event alone, an unanswered event taking its first
      option after four months, and decisions: only the diplomatic ones offered, asked again
      when they run, and nothing recording them, so they may be taken again. **The AI's option
      is drawn on the game's own generator** where the original seeds one with the clock -
      by decision (`docs/compatibility.md`, entry 11). The event window,
      `EventWindow` or `Event_Province_Window`, and the decision list on the diplomacy screen
      were tried with `--click` (`--event=2602` fires an event for the player,
      `--screen=diplomacy` opens the list); **they have not been reviewed in play**.
      `OpenHOI3.SaveCheck events <install>` plays a new game: 46 events fire in its first 120
      days, the death of George V on 14 January among them.
   5. **conditions and effects as words - built** (`docs/mechanics/scripttext.md`;
      `Interface/Script`), read out of the original by five of the wave
      (`reversing/findings/FINDINGS-scripttext.md`): every condition's line in both wordings
      with its asterisk, the blocks' headers, a scope written on one line after its name, every
      effect's line, a scope's head, the blocks over a set once for each member, `random` and
      `random_list` with their chances - an event option's tooltip, the `immediate` block under
      the description, and a decision's button and icon. **The original's oddities are kept**:
      a key no table has shows as itself (about fifty in the base game), lines with no break
      run into the next, a negative figure keeps its minus inside "Lose". The conditions take
      the corrected indentation (`docs/compatibility.md`, entry 10, extended). Tried with
      `--click`; **they have not been reviewed in play**. `OpenHOI3.SaveCheck scripttext
      <install> [tag] [event or decision]` writes all 689 of the base game's in 150 ms, none
      failing, or one whole.
   6. **the on_actions - built** (`docs/mechanics/events.md`, section 8;
      `COnActionReader` in `Content/Script`, `COnActions` in `Sim/Events`), read out of the
      original by one of the wave (`reversing/findings/FINDINGS-onactions.md`): the file read,
      the first event whose trigger holds picked - a fired fire-once event standing in front of
      those after it, as in the original - and fired for each country of a decided battle's
      winners and then its losers, land, air and sea, each counting the battle
      (`land_battles_fought` and the two others answer since), and for a pride of the fleet sunk,
      remembered for `$PRIDE_SUNK$`. **In Their Finest Hour only the pride's events exist**: it
      empties the base game's battle and encirclement event files. Encirclement, surrender, coups
      and the bomb wait for what they hang on.
   7. **messages - built for events and decisions** (`docs/mechanics/messages.md`;
      `Content/Messages`, `Interface/Messages`, and `CMessagePopup`, `CMessagePopups` and
      `CMessageLogView` in `src/Screens`), read out of the original by one of the wave
      (`reversing/findings/FINDINGS-messageshow.md`): `interface/messagetypes.txt` read, an
      answered event's and a taken decision's message made as the player on this machine is told
      it - `US` for his own, `OTHER` and `MAJOR...OTHER` for the rest - with his government's
      posts in its header; the popup, `DefaultPopup`, its lines laid one under the other and its
      buttons by `option`, cascading over eleven places; and the message log on the bottom bar,
      200 messages kept, a row for each piece of a wrapped line, six category filters. Tried with
      `--click` (`--event=2001:SPR` has Spain answer its major event and pops it up);
      **they have not been reviewed in play**. Every other message the original raises waits
      for what raises it.
7. **Stage 4: diplomacy**, taken up and cut in this order: what
   two countries hold of each other; the diplomacy screen showing it; Lua, which the AI answers
   offers with; the agreements; war and peace; factions. Read in one wave
   (`reversing/findings/FINDINGS-diplostate.md`, `FINDINGS-diplomacyview.md`), which moved two
   things forward by decision: **a first slice of Lua into the first piece** - a new game's
   relations come from the mod's own `AI_GenerateNonHistoricalRelation` - and **the alignment
   triangle**, which threat is weighed on.
   1. **what two countries hold of each other - built** (`docs/mechanics/diplomacy.md`,
      `docs/mechanics/alignment.md`; `Sim/Diplomacy`), read out of the original and **it
      has not been reviewed in play**: every country's record towards every country; **relation** - the
      history's one side at a time, the Lua for the rest, the month's drift written both ways, the
      `relation` effect and condition, and +5 for a land battle won beside a friend; **threat** - its
      two spreaders, to everyone and over the map, from every unit put on the map, a battle or a
      strategic bombing started, convoy ships sunk, the history and the `threat` effect, never
      decaying, with the most-threatening country, `threat` and `is_threatend`; **neutrality** - its
      day, effective neutrality, `neutrality`'s modifier, the effect and the two conditions; and
      **the alignment triangle** threat is weighed on - each country's history point, its step every
      25 days and on a new game's first, the seven terms and the clamp with its sign slip. **A new
      game is the original's start save in every pair's relation and threat, 7,878 of 7,878, in
      every country's neutrality and most-threatening country, 101 of 101, and in alignment 50 of
      101** - 67 with the save's laws given, the rest the AI's opening laws and cabinets, not built
      (`OpenHOI3.SaveCheck diplomacy`).
   2. **Lua, its first slice - built** (`docs/mechanics/lua.md`; `lib/OpenHOI3.Lua`,
      `native/lua`): the original's interpreter, **Lua 5.1.4 built from its source** by
      decision, rounding as the original's 32-bit build does; its state as the
      original makes it, with the install's `autoexec.lua` and a searcher over the layers; and
      the eight methods `AI_GenerateNonHistoricalRelation` calls. The base game's `autoexec`
      stops at the first engine global it reads that is not built, `SpyMission`.
   3. **the diplomacy screen - built** (`docs/mechanics/diplomacyscreen.md`;
      `CDiplomacyView`, `CDiplomacyCountryEntry`, `CRelationListEntry` and `CFactionBox` in
      `src/Screens`, `CDiplomacyLists` and `CDiplomacyScreenText` in `Interface/Screens`,
      `CDiplomacyTooltips` and `CDriftTooltip` in `Interface/Tooltips`), read out of the
      original - the reading's third part, the triangle, the faction boxes and the tooltips left
      over, the same day (`FINDINGS-diplomacyview.md`, section F) - tried with `--click`, and **it
      has not been reviewed in play**: the five tabs, a button for each faction and each
      continent, the nine sorts on one shared flag, a row with its threat and its seven tinted
      icons; **each country's marker on the triangle**, where its place puts it, made again every
      25 days; a box for each faction with its members; the chosen country's panel - relation,
      both threats, both neutralities with the ceiling for war, the highest threat, its status
      lines, the relation list with its two sorts and the breakdown of a year's change - and every
      tooltip on them, **a marker's the drift towards each faction, term by term**. Text boxes
      draw `@TAG` flags now, as the relation list needs. `OpenHOI3.SaveCheck diplomacy ...
      screen=TAG` prints what it says of a country. What is not built shows nothing or nought:
      *Loose ends*.
   4. **Lua, which the AI answers offers with - built** (`docs/mechanics/lua.md`,
      sections 3 to 6; `lib/OpenHOI3.Lua/Api`), read out of the original
      (`reversing/findings/FINDINGS-luaapi.md`) and **it has not been reviewed in play**: **the
      base game's whole `autoexec.lua` loads**, the one engine global it reads as it loads being
      `SpyMission`; every class is a global with its static functions and constants; **each push
      is a new value and `==` is one operator for every class**, as luabind does it, so comparing
      two countries is the original's error; iterators; `CFixedPoint` with **`Get()` a float and a
      number on the left working `-` and `/` the other way round**; the methods the eleven
      `DiploScore_*` functions that take nothing but tags reach, on the simulation; and
      `IAiScripts.DiploScore`, which answers **0 on a failure**, as the original refuses the offer.
      What the scripts read that is not built answers nought and is reported once. Nothing asks it
      yet - offers are the agreements' - so `OpenHOI3.SaveCheck aiscore` asks every pair: on a new
      game all eleven answer 6,006 pairs without an error but **`DiploScore_PeaceAction`, which fails
      at `CAIIntel` - espionage - every time**. `JoinFactionGoal`, `LicenceTechnology` and
      `OfferTrade` read the offer itself, and come with it.
   5. **the agreements - built** (`docs/mechanics/agreements.md`;
      `Sim/Agreements`, `COfferCommand`, `CDiplomacyActions` in `Interface/Screens`,
      `CMessages.Pact`, and `CDiplomacyActionEntry` and `CDiplomacyRequestDialog` in `src/Screens`),
      read out of the original in one wave (`reversing/findings/FINDINGS-agreements.md`) and cut
      in two by this project - **the cut has not been reviewed**: the offer and the
      pacts first, trade and aid - trade, debt, lend-lease, licences, shared technology - second.
      Built: **an offer** as a command, its influence and the diplomat on his way for seven days;
      **the AI's answer** each hour, by the install's Lua - over 30 and under a draw of the game's
      generator accepts - and the answer posted back as a command; offers dropped after 96 hours;
      **alliance, NAP, guarantee, both kinds of transit rights, embargo, influence and alignment**,
      arm by arm with their relation, influence, threat and messages; how each ends by itself, the
      influence's upkeep, a war's ending of influence, and access in the month's drift; NAPs read
      from the history; and **the screen's action list** - the rows in the original's order, greyed
      by its own test or a diplomat, each with its tooltip - and **the request dialog** with its
      description and the word for the AI's likely answer. Tried with `--click`: Germany's offer of a
      NAP to Poland, Poland's Lua answering -410, the refusal at the next hour and "Poland rejected
      our offer of a non-aggression pact." **It has not been reviewed in play.** Reading for it
      corrected the fact base twice: the triples of message keys are not all actor-first (a declined
      NAP tells the proposer `THEYREJECTNAP`) and a revoked guarantee is told to everybody.
      **Trade, the first of the second half, is built** (`docs/mechanics/trade.md`;
      `Sim/Trade`, `CTradeWindowText` in `Interface/Screens`, `CTradeRequestDialog` in
      `src/Screens`), read in a second wave (`reversing/findings/FINDINGS-tradeaid.md`): a route's
      two blocks and **its price, which reproduces 582 routes of the start save**; the offer and its
      tests, the answer by `DiploScore_OfferTrade`, the route made with its convoy, its day's
      exchange after the cut-off goods are gathered, inactive for want of a convoy or of the goods,
      and its ends - cancelled, at war, under embargo, its convoy gone; **the AI's own trading**, by
      the install's `ProposeTrades` and `EvalutateExistingTrades` each hour for every country nobody
      plays; and the trade window, tried with `--click`: Germany selling Poland 50 metal a day for
      3.75 money. `OpenHOI3.SaveCheck trade` plays it: ten days of a new game make 283 offers, 262
      accepted. **The window was set beside the original's, and the
      trade interface was asked to be finished**, read in a third wave (`reversing/findings/FINDINGS-tradeui.md`) and
      built the same day: the window's place, the screen's middle and `diplo_request_pos`, and its
      sliders' "Sell" and "Buy"; **the bar of offers made to the player** with each icon's tooltip,
      blinking and week, and the dialog an offer opens (`CDiploOffers`, `COfferAskDialog`,
      `COfferAskText`); **the production screen's list of trades** with its tooltips, inactive marker
      and cancel dialog (`CTradeListEntry`, `CTradeCancelDialog`, `CTradeListText`); **Automate Trade**,
      the hour's roll of the C runtime's `rand()` seeded to 1 (`CAutomatedTrades`, `CRuntimeRand`); and
      the trade messages' goods. Tried with `--click`: three days bring Germany nine offers, Finland's
      opened and accepted, its line in the list, its tooltip and its cancel.
      **Aid is built too** (`docs/mechanics/aid.md`; `Sim/Aid`, the four offer kinds in
      `Sim/Agreements`, `CLicenceText`, `CShareTechnologyText`, `CLendLeaseText` in `Interface/Screens`,
      and `CShareTechnologyDialog`, `CLicenceDialog`, `CLendLeaseWindow` in `src/Screens`), read in
      `reversing/findings/FINDINGS-tradeaid.md` C and `FINDINGS-tradeui.md` D and E: **debt** - asked,
      allowed, revoked at the debtor's cost, cleared by war, repaid a 18,250th a peaceful day for ever;
      **shared technology** - a theory read at the higher of the two levels, a new sharer ending the
      old, the day's check, the leadership it costs, the screen's green figure and its tooltip;
      **lend-lease** - who may and by which way, asked for and offered, the hourly look, the receiver's
      convoy, the giver's day to the thousandth and the receiver's whole IC, free to its five shares;
      **licences** - the fee, the buyer's runs at the seller's levels, the AI's answer in the install's
      Lua; and their rows, dialogs and window, and their offers put to the player. Tried with
      `--click`: Britain sharing with France, the licence dialog's list, the empty lend-lease window.
      **It has not been reviewed in play.** Reading for it corrected the fact base and this
      project: reinforcement and upgrades charge their resources whatever the stockpile holds.
   6. **war and peace - the first piece built** (`docs/mechanics/war.md`; `Sim/Wars`,
      `CWarEffects` and the war conditions in `Sim/Script`, `CWarActions` and `CWarText` in
      `Interface/Screens`, `CWarGoalDialog` in `src/Screens`), read in one wave
      (`reversing/findings/FINDINGS-war.md`) and cut in two by this project, **the cut
      decided ("Ok split it")**: declaring a war and who joins it first, peace
      and the capitulation second. Built: **the casus belli types** of `cb_types.txt` with their blocks and `peace_order`,
      and the casus belli held - every one made in play of the null type, as the original's;
      **war goals** - available, valid for a war, added once a month, the history's own (Italy's
      `puppet` on Ethiopia); **a declaration** step by step - a new war or one widened, its name
      ("War of German Aggression", ordered), the puppets, guarantors and factions in at once, the
      overlord and the allies asked, the relation, the threat of a new war, the message - and
      **limited war**; **the call to arms** both ways, the AI's answer by `DiploScore_CallAlly`, and
      the player's dialog with its warning lines; **the truce** and **mobilisation** - a new game
      mobilises Italy and Ethiopia to 31 January as the start save has them; the `war`,
      `add_wargoal`, `casus_belli` and `add_casus_belli` effects and the `truce_with`, `casus_belli`,
      `has_wargoal` and `has_cb` conditions; the war ceiling's claims term; and on the screen **the
      war rows** with their tooltips and **the declare-war dialog** with its goal, country and
      region lists. Tried with `--click`: Germany, its neutrality set to nought, declaring on Austria
      for a puppet; Japan answering Manchukuo's call against the Soviet Union, taking the lead.
      `OpenHOI3.SaveCheck declare` tries a declaration on a new game. **Nobody may declare war on 1
      January 1936** - every country's neutrality is above its ceiling - so `--neutrality=GER:0`
      and `--declare=TUR:IRQ` are there for trials. **It has not been reviewed in play.** Reading
      for it corrected the fact base four times: a truce counts from the last change of a war's
      membership, not its end; the casus belli type's month count is `months`, not `truce_months`; the surrender sums are over
      cores, nested; and the war's flag the record had named twice is `limited`, as both earlier readings had it.
      **The second piece, peace and the capitulation, is built** (`war.md` sections 11 to
      14; `CPeace`, `COccupiedLand`, `CSurrender` in `Sim/Wars`, `CProvinceHands` in `Sim/Provinces`,
      `CPeaceText` in `Interface/Screens`, `CAiIntelClass` in `Lua/Api`), after a second wave read what the
      capitulation calls (`reversing/findings/FINDINGS-surrender.md`): **peace** - the row and its gates, the
      dialog with what would change hands, the AI's answer by `DiploScore_PeaceAction` now that **`CAIIntel` is
      built** (all 6,006 pairs answer), the provinces moved, the occupied land given back and the war ended;
      **leaving a war** for peace and `end_war`; **the day's return of occupied land**; **a change of hands with
      consequences** - the 50% building damage, production stopped, a fallen capital's quarter looted; and **the
      surrender progress**, the victory points of owned cores counted each day, with `surrender_progress` and
      Lua's `GetSurrenderLevel`. Tried with `--click`: Germany offering Austria peace - "Very Likely" - and
      Austria accepting at the next hour. **It has not been reviewed in play.** Reading for it corrected the
      fact base: the AI's sighting draw is never negative.
      **Then, by decision ("Continue with your plan"), the rest in the order planned**: **the acting
      capital** - where a government sits and so whose pool is its stockpile, moving at once when its capital
      falls and back when it is held again, with the declared capital moving only on a loss of ownership - and
      **every one of about a hundred reads of a country's capital set to the one the original reads there**, read
      site by site in a third wave (`reversing/findings/FINDINGS-capitalreaders.md`; `CActingCapital`);
      **annexation** (`CAnnexation`, `inherit`) and **the puppet** (`CPuppets`, `create_vassal`), with a faction's
      members kept in the order they joined (`CFactionMembership`); **the government in exile** (`CExile`,
      `form_government_in_exile`, `government_in_exile`) - its own stockpile, its cuts, its seat in its leader's
      capital, the day's hand-over, the puppet swap and what an exile may not do; and **the capitulation** -
      the daily surrender to the best-scoring enemy with `on_surrender`, every enemy's goals enforced in
      `peace_order` by the original runtime's sort, the made-up `conquer`, vassals freed or puppeted, and each peace
      option (`CCapitulation`, `CWarGoalEnforcement`). `OpenHOI3.SaveCheck declare ... occupy` tries it on the
      install: Ethiopia, its units gone and its land held, surrenders to Italy at the day's end and is made Italy's
      puppet by the history's goal; Austria to Germany is annexed by `conquer`; France to Germany goes into exile
      in London. **None of it has been reviewed in play.** **A battle's capture then went through the same
      setter** (`landcombat.md`, section 7): a puppet's conquest goes to its master, ground taken alone among a
      fighting friend's to the friend, an exile's to its faction's head only where the head is an enemy of the
      owner - which this had left out - and a capital taken is looted and its government moves at once; and a
      defending front unit falling back may damage the province's buildings. Read off the bytes for it, the
      record's `CanOperateIn` was corrected: the byte it tests is the co-belligerent one, not military access.
   7. **factions - built** (`docs/mechanics/factions.md`; `CFactions`, `CFactionOffers`,
      `CFactionProgress`, `CVictoryConditions` in `Sim/Wars`, `CFactionAimsReader` in `Content/Script`, `CFactionText` in
      `Interface/Screens`), read in one wave (`reversing/findings/FINDINGS-factionplay.md`), and with it **diplomacy
      is built as far as the cut set out**: **joining** - `AddCountry` with its war sweep, every join through
      it; **Join Faction and Invite to Faction**, one action, its rows, greying, tooltip and dialog, the AI's answer by
      `DiploScore_InviteToFaction` with the tags turned round for a join, nothing on a proposal, the joiner's
      puppets following and its alliances with the members ended, the messages; `join_faction` and `leave_faction`;
      **the rules** - the Allies' guarantee given by every member and an answered call bringing the faction in;
      **the faction's modifier on its members**, which made Moscow's garrison the start save's (28 of 28 capitals);
      the faction leader at war taking an aligned outsider's resources; **a faction's progress**, the points its
      members hold, hourly - the start save's 115, 263 and 173 of 1172 - with `faction_progress`, the box's bar and
      tooltip; and **the victory conditions** of `faction_aims.txt`, each faction's fifteen primaries, tested daily.
      **Nobody may leave a faction by choice**: the original's leave button is its custom game's. Tried with
      `--click` - Germany's Invite to Faction row, the Axis's "0/15" - and with `OpenHOI3.SaveCheck faction`:
      Hungary asks Germany and is taken in, Sweden refuses Britain. **It has not been reviewed in play.** Reading
      for it corrected the fact base three times: the faction rules are written - so the Allies' faction-wide
      guarantee and call are live - `CFactionAction::Apply`'s "gate" is the direction, and a guarantor by the
      faction is called like any other. **The game's end is not built**: the dialog that ends it was not read.
8. **Stage 4: politics**, taken up after one reading wave (`reversing/findings/FINDINGS-government.md`, five
   briefs) and cut by this project, **the cut agreed ("Sounds good")**: the government's figures and their
   days; laws and ministers changed; the screen; the AI's politics (`docs/mechanics/politics.md`).
   1. **the government's figures and their days - built** (`politics.md` sections 1 to 8 and 10; `Sim/Politics`,
      `CPoliticsConditions` and `CPoliticsEffects` in `Sim/Script`, `CGovernmentReader` in `Content/Definitions`): the
      ideologies numbered with their colours, the governments and the cabinet posts read; **each party's popularity and
      organisation** from the history, raw, and normalised once more for a country owning land as the start save shows;
      **the monthly drift** - a tenth of the gap to organisation, the ruling party's support, a draw, the penalty for a
      party in two posts or more; **the cabinet's seats** and **a fractured government**'s modifier (step 18) with the
      government's own (step 5); **elections**, due by the last one and the term, won by the most popular party, the
      elected posts filled again and the player told; **the pool of ministers** and the filling of empty posts; **national
      unity's day** - a thirtieth of a monthly figure, slowed away from 50 - and **strategic warfare's three lists**, fed
      by raids, sea and air battles and strategic bombing; and every condition and effect on them. `OpenHOI3.SaveCheck
      politics` sets a new game beside the start save: with the save's laws the ruling party, the government and the last
      election 101 of 101, organisation 1010 of 1010, the posts 1009 of 1010, national unity 99 of 101; the posts of
      countries that own nothing went from 10 to 230 of 230 in the start-date check and alignment from 50 to 60 of 101.
      **It has not been reviewed in play.** Two things follow the save where the bytes say otherwise, both queued in
      the fact base: the pool at a new game and `minister_alive` take a minister with no death date as alive.
   2. **laws and ministers changed - built** (`politics.md` section 9; `CChangeLawCommand` and
      `CChangeMinisterCommand` in `Sim/Commands`, `CLaws` in `Sim/Politics`, `CLawAllowReader` in `Content/Script`): the
      laws numbered in their groups with their `cost` and their `allow` read as script; **a law changed** - its cost of
      thirty days of money from the whole IC, charged only to a country a person plays and free to take the money below
      nought, `LAW_APPOINTED` to the player, the modifier made again, the build queue priced again and every brigade held
      to its new ceilings with the men given back; **a minister appointed** with `MINISTER_APPOINTED`; and **the
      peace-time revert** of a law no longer allowed, after a war left, a faction joined or left and a puppet made. Neither
      command checks anything: what posts it does - the screen, the AI's Lua, the revert. **It has not been reviewed
      in play.**
   3. **the screen - built** (`politics.md` section 11; `CPoliticsView`, `CMinisterEntry`, `CLawEntry` and
      `CPossibleLawEntry` in `src/Screens`, `CPoliticsScreenText` in `Interface/Screens`, `CPoliticsTooltips` in
      `Interface/Tooltips`, `CToggleMobilisationCommand` in `Sim/Commands`), read whole and tried with `--click`: the
      government's lines with the elections line running on in yellow; **the parties' pie** in whole percents, its slice
      under the mouse with its change factors and drift, **the organisation bars** and the legend; **the cabinet** with
      Replace, the choice of a minister and SELECT; **the laws** with the choice of a law, its prices and the
      confirmation; mobilising and standing down; strategic warfare's figures; and every tooltip the original gives
      them. The icon now draws a pie and a progress bar with no picture. How the original draws a pie was not read: its
      place is measured on the shadow the art has under it. `--screen=politics` opens it and `--money=GER:500` gives a
      country the money for a law. Rising up from exile, puppets, liberation and occupation policies are not built.
      **It has not been reviewed in play.**
   4. **the AI's politics - built** (`politics.md` section 12; `CPoliticsAi` and `CMinisterPosts.FillVacant`
      in `Sim/Politics`, the law, minister, post, politics-minister and command classes in `lib/OpenHOI3.Lua/Api`), for
      the countries nobody plays only (`docs/compatibility.md`, entry 6): **a new game's `Laws(country)`** repeated until
      nothing moves, free and silent while the game is made, after the units as the original does it; **a politics
      minister** for each, working once a day in its country's own hour - the weekly filling of empty posts and the
      install's `PoliticsMinister_Tick`, which mobilises, changes laws and ministers. Who plays is now known before a
      game is made (`CGameStateLoader.LoadStart`'s `played`). The laws agree with the start save for 703 of 707 groups,
      national unity for 98 of 101 without the save's laws, alignment for 79 of 101 where it was 60, and the AI
      countries' brigades for 3435 of 3534 where they were 3041; a hundred and ten days change 198 posts in 64
      countries where the original's changed 194 in 63 (`OpenHOI3.SaveCheck politicsai`). The AI's war plans, its own
      declarations, liberation and releasing a puppet are not built and answer false. **It has not been reviewed in
      play.** That ends the cut: politics is built but for espionage, occupation and revolt.
9. **Stage 4: espionage**, taken up by decision after one reading wave
   (`reversing/findings/FINDINGS-espionage.md`, sections A to E, on the earlier reading above them), and cut by this
   project in four, as politics was: spies and their day - every country's presence in every other, the day's
   placing of the free spies by priority, the two commands, the nine missions, catching spies, covert-ops points with
   the coup and `common/covert_ops.txt`'s province operations, the messages and the four keywords, a new game's
   presences, set against the saves' `spies` and `spy_allocation`; what a country knows - the spies' figure, and a
   province's intelligence read whole to stand in for the part `CIntelligence` has; the intelligence screen; and the
   AI's spying in the install's Lua, for the countries nobody plays. One thing is already settled: **the screen's
   `self_button` ("Selected") does nothing, as in the original** - its code binds the other four tabs and never asks
   for that name - by the user's decision, "put it down as not working on purpose".
   1. **spies and their day - built** (`docs/mechanics/espionage.md` sections 1 to 14; `Sim/Espionage`, the
      four commands in `Sim/Commands`, `CIntelGrants` in `Sim/Units`, `CEspionageConditions` and `CEspionageEffects` in
      `Sim/Script`, `CCovertOpsReader` in `Content/Script`): every country's presence in every country, its own with
      priority 1 and counter-espionage at home; a new game's spies scored in the loop that gives the relations; the
      espionage share placing whole spies by band 3, 2, 1 with the original's cursor that does not wrap; the nine
      missions once a day - counter-espionage with its friend rule and two rolls, military intelligence's grants on
      units (counted down a day; nothing reads them until the next piece), the steal of a technology with
      `stealable` now read, the two party boosts, threat, the two unity modifiers in the modifier rebuild, covert-ops
      points; the coup and its on_actions, covert operations in a province; the six messages; `spies` and
      `spy_mission_count`; `modify_spies` adding nothing, as the original adds a count it never reads; and the
      original's `IsFriend` moved into the simulation from the Lua class. Set against the start save
      (`OpenHOI3.SaveCheck espionage`): every home level 101 of 101, every priority, mission weight and covert-ops point
      10201 of 10201, the levels abroad 10051 of 10100 - each that differs one spy caught on the two days by another
      roll than ours, the original catching more because the triggered modifier `neutrality` gives a country in no
      faction counter-espionage, which was not built - and the free spies 95 of 101 where leadership differs, Germany's by
      the player's history laws (`docs/compatibility.md`, entry 6). With triggered modifiers built later the same day:
      free spies 100 of 101, Germany's alone, and levels abroad 10045 of 10100, 22 catches to the save's 33 - a part of
      the gap and not all of it. Played on to two later saves, Germany's home and every
      priority agree and the pool is short by that leadership alone. **It has not been reviewed in play**, and with
      no screen and no AI nobody gives a mission yet.
   2. **what a country knows - built** (`docs/mechanics/intelligence.md`; `Sim/Intelligence`): the figure
      for another country, its spies less their counter-intelligence with no floor, which `CAIIntel` now reads - its
      factor, `HasNoIntel`, `GetTheirFactor` and the military mission's share; and every country's level in every
      province read whole, the old daily snapshot of units (`CNavalIntelligence`) gone - the day's rebuild with the
      holder's list at 9, the land beside at 3 and beside a foreign unit at 2 to 9 by decryption against encryption,
      each unit's grants, a foreign unit's owner at 9 on land and 2 or 9 at sea, and radar with its never-forgotten
      stations and its never-reached far ring; **the hour's raise** of the provinces units left or entered, and the
      whole rebuilt in an hour that changed hands or pacts; and `local_intel_boost`. Air missions, the bombing
      missions, a fleet's sighting and the air map ask it as before. With it Germany knows the land along its border,
      where it knew only its own. The raid, the battles and the bombing trials come out as before. Undergrounds and
      the drawing of a fog of war are not built. **It has not been reviewed in play**; the hour's raise, against
      the recollection that it is daily, was raised for a decision and stays, decided:
      "Keep it as read."
   3. **the intelligence screen - built** (`docs/mechanics/espionagescreen.md`; `CEspionageView` and its
      rows `CEspionageCountryEntry`, `CSpyMissionEntry`, `CSpyProductionEntry` and `CForeignMinisterEntry` in
      `src/Screens`, `CEspionageLists`, `CEspionageScreenText` and `CEspionageEstimates` in `Interface/Screens`,
      `CEspionageTooltips`), read out of the original and tried with `--click` (`--screen=intelligence` opens it): the
      player's own figures and the three home missions, the country list with its tabs, faction and continent buttons
      and five sorts on one direction flag, each row's live figures and priority button; the chosen country's spies
      coloured by what they know, its eight missions, its priority, the coup's button and tooltip; the estimates on a
      generator of the screen's own seeded by the month and the player, "?" under one whole spy, IC exact; its research,
      production by the C runtime's roll and cabinet, and its pie; every tooltip the original gives. A new game gives
      every country spies abroad at its start, so the estimates show from the first hour. **It was reviewed in
      play** and, beside the original, three things were corrected: a mission's title answers with its
      description; the coup's tooltip is the original's, read for it (`FINDINGS-espionage.md` D.9) - "Their party
      position is too strong" alone where that is why; and "Send Spy Priority" is drawn once, by the rule a look at the
      research queue then gave: a button on a plain sprite draws no words of its own (`interface.md`, section 2).
   4. **the AI's spying - built** (`docs/mechanics/espionage.md` section 15; `CEspionageAi` in
      `Sim/Espionage`, `CSpyPresenceClass`, `CIdeologyDataClass`, `CIntelligenceMinisterClass` and `CSpyCommandClass` in
      `lib/OpenHOI3.Lua/Api` with six methods on `CCountry`), for the countries nobody plays: an intelligence minister
      for each as a new game is made, its first work one to ten hours on, then once a day in its country's own hour,
      running the install's `IntelligenceMinister_Tick`. `OpenHOI3.SaveCheck espionageai` plays to 21 April 1936 with no
      Lua error: all 77 AI countries owning land have acted, as in the save, and **5921 of 5929 of their priorities are
      the save's**. **It has not been reviewed in play.** That ends the cut: espionage is built.
10. **Triggered modifiers - built** (by decision: "Commit and then continue with the triggered
    modifiers"; `docs/mechanics/modifiers.md` section 5, `docs/mechanics/strategiceffects.md`;
    `reversing/findings/FINDINGS-countrymodifier.md` section 3, read the same day for the messages and the window).
    `common/triggered_modifiers.txt` read (`CTriggeredModifierReader`); each country's tested once a day straight
    before its modifier is rebuilt and on entering a game, the list keeping the order they came on
    (`CTriggeredModifiers`, `CCountryModifiers.RebuildDaily`), step 14 of the rebuild; `TRIGMOD` and `TRIGMODLOST` to
    the player. And the window the player sees them in, **Strategic Effects**, opened by the bottom bar's button by
    the minimap (`CStrategicEffectsView`, `CStrategicEffectsEntry`; `CStrategicEffectsText` and the original's tally,
    `CConditionTally`): every one the country might have, those it has drawn plain and the rest greyed, each with
    its conditions met out of those counted, and the `trigger` block as the tooltip of its "?" - tried with `--click`,
    and the tooltip corrected by decision from the whole row to the "?" alone. Against
    the start save it closes five countries' leadership - officers, influence and spies 100 of 100, influence at the
    start 78 of 78 - and France's manpower; `neutrality` gives the research the check had given by hand; and the
    spies caught rise from 18 to 22 to the save's 33 (`espionage.md`, section 14). **It has not been reviewed
    in play.**

**Next: occupation and revolt**, the last of stage 4. Read whole in one wave of six readers
(`reversing/findings/FINDINGS-occupation.md`, sections A to F, on top of its first sections and
`reversing/findings/FINDINGS-revolt.md`), which also settled the `counter_espionage` question (`espionage.md`,
section 6). The cut proposed, this project's, in four pieces as politics and espionage were:
   1. **occupation and a province's whole modifier - built** (by decision: "Please continue
      with the next step"; `docs/mechanics/occupation.md`, `modifiers.md` section 3; `COccupationPolicy`,
      `COccupationPolicies` in `Sim/Occupation`, `CChangeOccupationPolicyCommand`, `CNationalism` in `Sim/Provinces`,
      `COccupationPolicyAllowReader` in `Content/Script`, `COccupationText` in `Interface/Screens`, `CPolicyEntry` and
      `CPossiblePolicyEntry` in `src/Screens`): the policies of `common/occupation_policies.txt` after the game's own
      `no_occupation`; every country's towards every country, set by a first capture - `civil_war` where its `allow`
      holds, else the file's first, keyed by the old holder - by the player's command, and by the history; and what a
      province is given of it, with no war asked. The rest of the province rebuild, read whole: the coast,
      `no_adjacent_controlled`, the policy, land or sea, `manpower`, `nationalism`, what events gave it, and its
      sources kept for the tooltips - all but radar's list and revolt risk. Nationalism: twenty years on a change of
      owner, the same owner included, and a second `owner` line in the history; 0.083 off a month; the condition.
      The politics screen's occupied countries and the choice of a policy, with every tooltip, tried with `--click`
      (`--occupy=GER:POL` hands one country another's land as a capture would). Against the saves: the start save's
      nationalism 5 of 5 (`firstdays`), and the `declare ... occupy` trial gives Italy's capture of Ethiopia
      `collaboration_government` and China's of Guangxi `civil_war`, as the February and April saves hold. **Reading
      for it corrected the fact base**: the province rebuild has fifteen callers and no screen among them, the hourly
      province pass makes a province's modifier again where a building was moved, and a plain change of controller
      makes nothing again. **It has not been reviewed in play.**

      **Then, before piece 2: a province's modifier made again on the original's schedule - built** (on
      the user's decision - "plan it before piece 2" - and then "Commit and then continue";
      `modifiers.md` section 3; `CProvinceModifiers.RebuildOne` and `RebuildMoved`, `CProvince.BuildingMoved`). Before
      that every province was made again once a day, a country's reason carried over and never decided for provinces.
      Now: every province at the head of the month's pass, before nationalism comes down; in the hour's look, a
      province whose building a bombing, a defender's damage or the repair moved; at once where the repair crosses a
      whole level; at once, the one province, on a battle's capture that changed its holder, every change of owner, a
      building built by an effect, `add_province_modifier`, a decision with a province, and the occupation command;
      and every province as a game is entered. **What it changes, all the original's**: a plain change of controller
      - the day's return, an effect - makes nothing again until the hour or the month; `add_core` and `remove_core`
      wait for the month; **a modifier an event gave a province outlives its end until the province is next made
      again**; a month's nationalism is the figure before that month's decay; and bombing reaches a province within
      the hour. Reading for it settled in the fact base which provinces entering a game makes (every one, at least
      twice) and that a battle's capture makes one only where its holder changed; a decision's is its scope's
      province, already recorded. Checked, each against the code before: `supplypass` 183 of 234, all three
      `research` pairs, `march`, `firstdays` (nationalism 5 of 5) and `espionage` (10045 of 10100 abroad) the same;
      the `bombing` trial the same building for building, its bombers losing less to anti-aircraft fire, now that a
      bombed gun is felt within the hour and not at midnight. **It has not been reviewed in play.**
   2. **revolt risk - built** (by decision: "Ok commit and continue"; `docs/mechanics/revolt.md`;
      `CSuppression` and `CRevoltRisk` in `Sim/Revolts`, `CProvinceDay` and `CNearProvinces` in `Sim/Provinces`,
      `CRevoltConditions` in `Sim/Script`, `CRevoltRiskTooltip` and `CRevoltMapColours` in `Interface`): suppression,
      each friendly unit's brigades by their strength over every land province within two edges under one holder, the
      province itself twice; the day's step of a tenth towards the policy's `local_partisan_support`, less a tenth of
      the suppression at most 0.2, only at war, so it freezes at peace; each province's day now one province at a time
      in the original's order - repair, suppression, the rebuild, the step, the return of land; the figure read and
      shown, and the `revolt_risk` static scaled by it as the rebuild's last step; the four conditions, the effect and
      the history's line; a new game's partisan support. **Checked against the 7 and 8 January saves**: Italy's 9987
      gets suppression 0.692 and steps to the save's 0.031 (`OpenHOI3.SaveCheck revolt`). The revolt map mode, after the
      air one on `Tab` and `--mode=revolt`, tried with `--click`; the province view's figure and tooltip are written
      and tested, and wait for the province view. **It has not been reviewed in play.**
   3. **rebels - built** (by decision: "Ok commit and continue"; `docs/mechanics/rebels.md`;
      `CRebelType`, `CRebelFaction`, `CRebelFactions`, `CRebelChoice`, `CRisings`, `CRebelArmies`, `CRevoltRoll`,
      `CRebelSiege`, `CRebelFactionDay`, `CRebelFactionMonth` and `CResilientRetreat` in `Sim/Revolts`, `CRelease` in
      `Sim/Wars`, `CRebelTypeReader` in `Content/Script`): the rebel types of `common/rebel_types.txt`; the roll in each
      country's day, a draw under the risk over 50 in 10000 - 20000 for the AI - and then one in 365; the type a
      province chooses by its `spawn_chance` and the country an independence type frees; a rising, the faction it
      joins or makes, with its government and its name, and its army of one to four brigades at -1.0 plus the
      occupier's partisan efficiency and below the occupier's technology; who a rebel army takes a province for -
      partisans hand their owner's land straight back - and the siege won; a faction's day, handing land back,
      dropping armies, marching by `movement_evaluation` and disbanding; its month, independence at 15% once the land
      has been held `defect_delay` months, with the release, the armies handed over and a revolutionary war on each
      former owner; `release`, `create_revolt` and `<rebel type> = N`; a province history's `revolt`; `REB` in the core
      effects and `is_core`; the rebels everybody's enemy; `PROVINCELOST` on every capture, `REVOLT`, `PARTISANS`,
      `REVOLTSIEGE` and `INDEPENDANCE`; and the tooltip's "Likely Rebels". Defection, demands and acceptance are built
      as the original has them, which is not at all. **No save has a rising**, so `OpenHOI3.SaveCheck rebels` is a
      trial. **Reading for it read `ReleaseProvinces` and the rebels' capture on the listing, and the country's officer
      figure, which shows a rebel brigade at nought organisation after its first hour** - the rebels have no officers and
      their ratio is counted like anyone's (`rebels.md`, section 13); it is confirmed that the original's rebels have none. The
      script check now reports Their Finest Hour's two `unit_transfer` lines, a key the original drops: thirteen
      problems. **It has not been reviewed in play.**
   4. **undergrounds - built** (by decision: "Ok. Commit and continue"; `docs/mechanics/undergrounds.md`;
      `CUndergrounds` in `Sim/Revolts`, `CChangeUndergroundMissionCommand`, `CSpawnPartisanCommand`,
      `CSpawnUndergroundCommand`, `CSpawnFullRevoltCommand` and our `CPlaceUndergroundCommand` in `Sim/Commands`):
      the building that carries `local_underground`, its owner and its action; what a finished one starts at, falling
      from 0.4 at the builder's or an ally's nearest air base to nothing at `MAX_UNDERGROUND_DISTANCE`, 0.4 flat for an
      exile in its own land, and where one may be built; the day in each country's - growth by the policy's support,
      found by the garrison's suppression, gone where the owner holds the province again, and the action; partisans
      beside it for its owner, triggered-only types allowed, paying 0.5; the spread to a neighbour of one owner, paying
      1.0, and nothing where it misses; the four commands; Organized Revolt on the politics screen with its tooltip;
      the dissolution when the owner's side retakes a province; and red on the revolt map. **Ordering one is not
      built**: the queue holds units only, and the user's decision was "Undergrounds now, queue
      later" - `--underground=POL:1440:0` finishes one as a line would. No save holds one, so `OpenHOI3.SaveCheck
      underground` is a trial. The province view gives their mission and spawns (`provinceview.md`); the AI's management of them is built (`CUndergroundAi`, section 10). **It
      has not been reviewed in play.**

**Then: buildings in the build queue - built** (by decision: "Undergrounds now, queue
later" and "Ok commit and continue"; `docs/mechanics/buildinglines.md`; `CBuildingLines`, `CBuildingDeployment` in
`Sim/Construction`, `CConstructBuildingCommand` and `CDeployBuildingCommand` in `Sim/Commands`, `CConfirmBuildText`
and `CDeploymentColours` in `Interface`, `CConfirmBuildDialog` in `src/Screens`). Read first in the fact base's
building-queue wave (`reversing/findings/FINDINGS-buildingqueue.md`). A building's `cost`, `time`, `on_completion`,
`completion_size`, `port` and its two lists of buildings read; **the production screen's eight building buttons**,
enabled by the technology that makes the building available and the underground's where the country may train one,
open **the confirm-build dialog** - parallel lines of serial buildings, their cost and time, the colour of what the
share leaves, what it teaches - whose `accept` orders them with no province; **the price**, cost and time by one
category discount and nothing else (159 of 171 lines in the saves to the thousandth); the day as a unit's line, with
the building line's own test that cancels one in lost land; **finished**, the practical in full and one more level
built and none of it working, which the day's repair fills over about ten days, `BUILDING_DONE` to the province's
holder - or, with no province, **a building waiting in the deploy menu**, placed by a click where the map shows grey
and green as the original's mode 14 does; and every line priced again, the country's modifier made again first, on
any day a line is finished, a unit's as well. Tried with `--click`: Germany's air base ordered, finished on 25 March,
placed. **It has not been reviewed in play.** The AI's building is not built; convoys are, since (below).

**Then: the province view - built** (first of the six pieces in the order decided;
`docs/mechanics/provinceview.md`; `CProvinceView` and its four row entries in `src/Screens`, `CProvinceViewText`,
`CProvinceBuildingRows`, `CProvinceUndergroundText`, `CProvinceCovertOpsText` and `CProvinceViewTooltips` in
`Interface`, `CAlliedObjectives` in `Sim/Ai` and `CSetAlliedObjectiveCommand`). Read first in the fact base's
province-view wave (`reversing/findings/FINDINGS-provinceview.md`). **It follows the selection**: a click on a land
province opens it, Shift adds or takes out one, a unit or a sea zone or Escape or its close button lets go; with several
selected it says "Multiple Selected(N)". Written as a province is selected, as the original does: the name, both flags,
the terrain's picture, what the player knows, revolt risk, manpower, leadership and the four resources - **"?" below
full intelligence** - the strategic resource, the ways out with their kinds and the cores; every frame the weather strip
(nought: there is no weather), **the building rows** - each with a key of its own, its pips green, orange and grey, one
level a click in every selected province held - **the underground window** with its bar, its suppression, its mission
stepped by either button and its two spawns, **the covert-operations panel** and **the allied-objectives panel**, whose
asking is kept and read by nothing, the AI not being built. Every element's tooltip. A button now takes the size of a
sprite swapped onto it, as when it is made. Tried with `--click`: Berlin, two provinces, the panel and its tooltip, an
underground. **It has not been reviewed in play.** Every selected province is lit on the map, as an account of the original has it, and the scaffolding readout under the top bar is put away behind a switch of a debug menu of ours on Shift and 4, by decision.

**Then: convoys in the build queue - built** (second of the six; `docs/mechanics/convoylines.md`;
`CConvoyLines` in `Sim/Construction`, `CConstructConvoyCommand`, the confirm-build dialog's two convoy modes). Read
first in the fact base's convoy-line wave (`reversing/findings/FINDINGS-convoylines.md`). The production screen's
`convoy` and `escort` buttons open the confirm-build dialog for transports or escorts - `convoy` always, `escort` once a
technology gives `allow_escorts` - and `accept` orders `parallel` lines of `serial` items. **An item is ten ships**
(`CONVOY_CONSTRUCTION_SIZE`), at 2 IC a day for 100 days or 4 for 240 (the four defines, times what the technology
gives); **a line is priced once, when it is ordered, and never again**; each finished item adds its ships to the
country's free transports or escorts, what was paid past it going to the next. The counts beside the buttons say
`(+N)`, the queue line "Convoy" or "Escort" with its own counter, and **while the dialog is up nothing behind it on the
screen has a tooltip**, as the original's - for a building's dialog too. `OpenHOI3.SaveCheck research` prices every
line of a save, 107 of 107 on 1 April, and works the lines paid in full forward: 69 of 70 to 20 April. Tried with
`--click`. **It has not been reviewed in play.**

**Then: weather - built** (third of the six; `docs/mechanics/weather.md`; `Sim/Weather` -
`CWeatherFronts`, `CProvinceWeather`, `CClimate`, `CWeatherPass` - with `CWeatherMapColours` and `CWeatherMapText` in
`Interface/Map` and `CWeatherLayer` in `src/Map`). Read first in the fact base's weather wave
(`reversing/findings/FINDINGS-weathersim.md`), which consolidated and corrected its three earlier weather write-ups.
**Fronts** are born at `default.map`'s low pressure zones and step across the map handing on humidity, low pressure, wind
and warmth; **high pressure** spreads from its zones; **every province's hour** makes cloud, rain, mud and frost and pulls
its temperature toward a target from `climate.bmp`, its terrain, a **season** made again each day and the night; **a new
game runs 96 hours of it first**. Every edge now has its bearing, all 83,596 the base game's cache's, and every province
its climate index, 14,168 of 14,168. **Set beside two reference saves an hour apart, every front's provinces
agree in order and every province's eight figures but some 48 land provinces' - and each of those agrees given another
terrain**: the map's terrain rule, `map.md`'s open question, which `OpenHOI3.SaveCheck weather` now measures. **The
weather map mode** (`Tab` after the terrain) greys frozen ground and draws the original's plain weather icons, as with
`alwaysCounters` on - the only way here (`docs/compatibility.md`, entry 12); its tooltip is the original's. Everything that reads weather - a march, battles on land, at sea and in the
air, supply's mud, sighting at sea - now meets it. Tried with `--mode=weather`. **Screenshots of the original's weather mode were given, which measured the pictures; ours has not been reviewed in play.**

**Then: transport and invasion - the first half built** (fourth of the six; `docs/mechanics/transport.md`,
sections 1 to 12; `Sim/Transport` - `CTransport`, `CLanding`, `CInvasionWarnings` - with `CTransportMission` and
`CInvasionMission` in `Sim/Missions`, `CLoadUnitCommand` and `CUnloadUnitCommand`, `CTransportText` in
`Interface/Screens` and the panel's `CLoadedUnitsEntry`). Read first in the fact base's transport wave
(`reversing/findings/FINDINGS-transport.md`). **A land unit boards a fleet** by the panel's load button - the first fleet
in its port with room, at once and for nothing - or by marching into a sea where its own fleet waits; **a fleet carries its
ships' `transport_capability`** against each unit's `transport_weight`; passengers sail with it, regain nothing at sea,
dig in no further, are not reinforced, take the transports' damage in a sea battle and are lost a brigade at a time when
the fleet can no longer carry them; they get off where the fleet ends its way in port, by the unload button in port, or
**by landing**: 24 at the landing's speed, aboard all the while, with **an attack and a defence scale by the progress**
and the amphibious penalty a hundredth worse with no landing craft - set beside three screenshots of the original's of a
landing at Danzig figure for figure. **The transport and invasion missions** are built, and **`INVADEDUS`** warns the
player the hour after a landing is ordered. On screen: the load and unload buttons, a fleet's list of what it carries
("Can carry 90 (120) weight."), a passenger's counter at sea, the landing's arrow, the orders window's two rows and a
landing unit's battle tooltip. `OpenHOI3.SaveCheck march` now carries the save's passengers - the French fleet's, 1 of 1 -
and `landing` is a trial of a landing. Tried with `--click`. **It has not been reviewed in play.**

**Then: the carrier and carrying by air - built** (the second half of the fourth; `transport.md`, section 13;
`CCarriers` and `CAirTransport` in `Sim/Transport`, `CParadrop` and `CAirSupply` in `Sim/Missions`, `CLoadOnPlaneCommand`
and `CUnloadFromPlaneCommand`). **A carrier is an air base**: rebase to carrier puts a group of carrier air groups on a
ship of its own country's fleet with room - `carrier_size` wings a ship - at once, and flies it there with no range
measured; aboard, its base is wherever the fleet is, it is at its base only while the fleet is in no battle, it goes
with the fleet when idle, and with no order it is given **carrier protection**, which fights in the air while a battle
goes on in the carrier's province and bombs the enemy's ships there - a fleet in a battle sends it in. A carrier sunk
lets its groups go to the nearest air base. **A land unit boards an air unit** at its base by the panel's plane button
- every brigade `can_paradrop` and at 95% organisation, its weight within the planes' `transport_capability` - and goes
where the planes go. **The paradrop** takes off from its start, at least 24 hours ahead, once the troops are organised
and their attack delay is over, drops them with 7 days of supplies and leaves the planes at a hundredth of their
organisation; a dropped unit attacks with `PARADROP_PENALTY`, wants no supplies, counts once in the width and keeps two
thirds of its organisation its first hour out of a battle; `PARATROOPEDUS` tells the player. **The air supply** carries
to the last short province of its area what it went short of, up to half the planes' capability. Read through further
for it, which settled that **a transport plane shot down takes its paratroopers with it**. On screen: the plane buttons,
the air window's four rows and their order lines. `OpenHOI3.SaveCheck airborne` is a trial of the three - a drop on
Poland, a group of HMS Furious off to Glasgow and back, an air supply to Garmisch. **Nothing of it was looked at on
screen, and it has not been reviewed in play.**

**Then: selection - the drag box and Shift - built** (asked for before the headless run: "implement the
drag-box-selection; implement the shift-multiselect for units"; `docs/mechanics/selection.md`; `CSelection`,
`CBoxSelection` and `CSelectionGroups` in `Interface/Map`, `CMultiUnitText` and `CMultiUnitTooltips`,
`CSetSelectionGroupCommand`, `CMultiUnitPanel` and `CSelectionBox` in `src`). Read first in the fact base's selection
wave (`reversing/findings/FINDINGS-selection.md`). **The left button acts on its release**: moved 2.0 map units or more
it is a drag, drawn as a white outline two pixels wide, and lets go of the selection - unless Shift is held with units
selected - and takes **the player's land units in it, or if none its fleets, or if none its air units**, a fleet in
port by its naval base and an air unit at its base by its air base; otherwise a click. **A selection is one kind and
the player's own**: Shift and a click adds a counter's unit or takes it out, Ctrl and a click on a land unit - or on a
row of the single panel - brings its whole command, **the single panel's ribbon of the units under it adds them all**
(a screenshot of the original and an account of it, read after), and a click on another country's counter selects nothing. **A right click gives every selected unit its own
order**; several fleets or air units without Shift bring the orders window up for the first and move nobody, and its
Accept gives the order to all of them. Every selected counter wears the ring; the first land unit's hierarchy is drawn.
**Two or more selected bring up `multi_unitpanel`** with a row each - deselect, "select this" (with Ctrl its command,
with Shift kept until Shift is let go), the leader - the three support checkboxes, the multi-unit load, plane-load and
unmount, reorganise (`reorganise.md`), merge (`selection.md`, section 5.4 - the AI's
join orders merge the same way since), and close; upgrade-all, detach, higher command and disband are shown and not
built. The single panel's new-unit button works the same day (`unitpanel.md`, section 7.1): an empty unit beside the
selected one with the reorganise window between them, or with Ctrl a unit for every brigade but one. **The
digits are selection groups** kept in the game state - Ctrl and a digit sets one, a digit recalls it, again goes to
it. Tried with `--click` (`sd` a drag let go with Shift, `D` one held, `ck1` Ctrl and 1): a box over western Germany,
nine units sent to Cottbus, Ctrl+1 and 1, three fleets from two ports given one move. **It has not been reviewed
in play.**

**Then: stage 2's headless run - made** (2026-10-16, the fifth of the order decided; `docs/mechanics/headless.md`;
`OpenHOI3.SaveCheck headless`). A new game with the install's Lua and nobody playing, run hour by hour from 1 January
1936 to 1 January 1948 with nothing given by hand: **it completes, in 44 minutes** (192 seconds a year, Release), no
country's goods or manpower below nought at any day's end. Its first attempt threw on 29 April 1938 - **a unit's draw
divided by a need of nought** where its capital's pool was below nought; the original's division answers -1 there,
read on its bytes, and ours now does. 1,107 events fired and 994 trade routes stand at the end; nothing is
researched, nothing is built after 1938, goods pile up to the ceiling and the sliders stay where they started - the
AI's work. **What it found to mend, in order**: `country_event` and `split_troops` not built, which end the Spanish
Civil War on its first day and leave Tannu Tuva alone; the classes handed to the Lua lacking a province's
`GetNumberOfUnits` (448 errors, all Finland's politics minister); `lost_national`, which keeps a triggered modifier off
(`headless.md`, section 4). Set beside the save of 20 April 1936 fuel, oil and manpower are the save's to a tenth,
resources a third high, research a fifth behind.

**Then: the run's four fixes - built** (by decision: "Do the four fixes first";
`docs/mechanics/effects.md`, section 9; `CEventEffects`, `CSplitTroops`, `CScriptedBrigades`; `triggers.md`, `lua.md`).
`country_event` fires its event at once where the event's trigger holds, FROM the root's country; `split_troops` hands
units on a roll each until a share of the brigades has gone, with their officers and a share of the manpower; a unit
type's name gives a brigade to the emptiest unit with room, or a unit of its own, at half strength; `lost_national`
is the share of a country's owned cores it does not hold; a province's `GetNumberOfUnits` counts every unit in it.
Each was read whole first - three of them already in the record, the rest in the fact base the same day
(`FINDINGS-effectrun.md`, section 1.12). Two things settled the same day: **a scripted brigade comes with
every technology at nought**, and a split unit's move to a neighbour is the original's **march back** - read then: a
unit handed over steps aside and, where anyone was left behind, marches straight back, so it is seen moved only where
nobody was. **The Spanish Civil War still ends on its first day here, and waits for the AI**: the event declares the
war before it splits the troops, and the Republic's divisions standing in the Nationalists' new land take it at the
declaration; in the original the AI has moved them to the Portuguese border by then (`effects.md`, section 9).

**Then: stage 5, the AI - its first piece, the tech and production ministers, built** (the sixth of the
order decided; `docs/mechanics/ministers.md`; `reversing/findings/FINDINGS-ministers.md`, a reading wave of four
the same day). Both are the install's own Lua, so what was built is everything around them: the tech minister's day,
`TechMinister_Tick` with both its arguments true, setting the four leadership shares and filling the research slots,
and a finished level of a technology of several levels taken off an AI's queue again; the production minister's day,
`ProductionMinister_Tick` - convoys, then units in the country's ratios and buildings - and its desperation, made again
three days a month; the daily `BalanceProductionSliders` at the end of every AI country's day, with
`FastNormalizeByPriority` and its hardcoded priority table; the AI's commands, its shares **rounded half away from
nought where the player's truncate** (England's leadership in the April save to the 32768th); the AI's placing of a
finished unit, a lone brigade joining a fitting division in the capital's area and anything else going to the area's
best province; and about seventy engine methods the two scripts reach (`CCountryEconomyMethods`, `CTechnologyClass`,
`CBuildingClass`, `CConstructionClass`, `CProductionCommandClass` and the rest in `lib/OpenHOI3.Lua/Api`). **The
reading corrected the fact base**: the production minister's script runs every day, not twice a month, and the
`automate_*` keys are not the delegation flags. On the way the ration of an elite brigade became the original's, by the
type's group and not its branch (`builders.md`, section 2). **Set beside the reference saves**: the summed research
progress of the eight majors on 11 March 1936 is the Ireland game's to within a few levels - Germany 12.10 against
12.20, the United States 9.20 against 9.02 - and a short headless run to 1937 has every country researching and
building, 107 units more placed, and no Lua error. What the AI still lacks is in *Loose ends*.

**Then: stage 5's second piece, decisions, built** (by decision: "continue with decisions";
`docs/mechanics/foreignminister.md`; `reversing/findings/FINDINGS-foreignminister.md`, read the same day). The foreign
minister's day for every country nobody plays, in the hour `(number + 13) mod 24`: the decisions pass -
`ForeignMinister_EvaluateDecision` asked of each diplomatic decision that may be taken, all in one scope with one draw,
an answer above nought posting it - and **the prepared wars** a script ties a decision to (`PrepareWarDecision`, with
`IsPreparingWar` and `IsPreparingWarWith` real for the politics script now), pruned for a great country and walked
after the pass, a ready one's decision posted without the Lua. **Readiness counts fronts the military AI draws**, so it
is built only where there are none: Germany's Danzig and Japan's Marco Polo Bridge wait. **The reading corrected the
fact base**: the decision's score is rounded to the nearest, not cut. A headless run to 1938 has the AI take seven
decisions where it took none - the New Deal, the Popular Front, the three interventions in Spain among them - with no
Lua error, once `GetDayOfMonth` and the ceiling for war were handed to the scripts.

**Then: stage 5's third piece, the foreign minister whole, built** (by decision: "Complete the
foreign minister"; `docs/mechanics/foreignminister.md`; `FINDINGS-foreignminister.md` section I, read the same day). The
engine now runs `ForeignMinister_Tick` itself - the decisions pass is its first call - so every country nobody plays
calls its allies in, asks and gives transit rights, proposes wars, offers and breaks pacts, influences and aligns as the
install's Lua decides; the thirteen diplomatic action classes the scripts make (`CDiplomaticActionClass`), the day's
best proposal posted above 50, the proposed war, `PercOccupied`, a new minister's first work skipped, a ready war with
no decision declared - `conquer`, or the three goals the engine names by tag - and `ForeignMinister_OnWar` told of every
new pair at war. **Set beside the Ireland game's saves, where the original's AI plays every major, the same countries
align and are influenced within days of the original's** - Schweiz and Sweden to the Axis, Turkey to the Comintern,
Britain and South Africa - and neither side makes a NAP by April. A run to 1938 has no Lua error;
`OpenHOI3.SaveCheck foreignai` tells every offer the ministers make.

**Then: stage 5's fourth piece, the AI's strategy, built** (by decision: "go ahead with it", the
strategy before the military AI; `docs/mechanics/aistrategy.md`; `FINDINGS-aistrategy.md`, read the same day). What each
country's AI makes of every other, which the scripts' `GetFriendliness`, `GetAntagonism`, `GetThreat`,
`GetProtectionism` and `IsMilitarist` read: the personality from the government's ideologies on the triangle, and the
lists - provinces to take and hold, threats, antagonism, rivals, friends, puppets wanted and countries protected - each
weighed by the engine's own terms (casus belli, faction corners, border share, strength, reach, size) and by a walk of
the faction's chosen victory conditions, made as a game is entered, every ten days and at a change of war. **Set beside
the start save, every list agrees entry for entry, in order and weight, for all 78 countries that have one**
(`OpenHOI3.SaveCheck aistrategy`). **The check corrected the fact base** - `protect`'s cap is six and twelve, not seven
and fourteen - and the walk's region scope was read for it. The foreign minister still offers no NAP, guarantee or
alliance in 180 days, and neither did the original by April.

**Then: the military AI's first piece, fronts and theatres, built** (by decision: "Ok lets do the
military AI", cut into pieces here; `docs/mechanics/theatres.md`; `FINDINGS-theatres.md`, read the same day). Every
area's fronts against another holder's land, a country's fronts of an area split by the enemy it faces - the
front-worthy enemies by the original's compiled-in table - and hot at war; the country's theatres made area by area,
merged and set beside the old by overlap, refreshed on a change of hands and looked after each hour with their
priorities; each theatre's headquarters adopted from a theatre-level unit standing in it or made behind its front with
one `hq_brigade` at a fifth (`CCreateNewHQCommand`'s), and a theatre-level unit no theatre owns disbanded. **Set beside
the start save, all 108 theatres of all 78 countries agree** - number, headquarters with its name and place, heat, key
province, fronts and provinces in order - and the next theatre number, 312 (`OpenHOI3.SaveCheck theatres`). **The check
corrected the fact base twice**: the cached tags past the 28th are not in the array's order, which moved every
front-worthy list after them, and a unit's name is kept per country, not for the game. With the fronts, **readiness for
a prepared war is answered whole** (`foreignminister.md`, section 7).

**Then: the military AI's second piece, the unit agents, built** (by decision: "Continue with the
next step"; `docs/mechanics/agents.md`; `FINDINGS-agents.md`, read the same day by seven readers). One agent for each
theatre of a country the AI runs: at its first pass the country's whole order of battle is **sorted into the theatres
its units stand in**; each agent is then bound to its theatre's headquarters, switching its battle plan on, and once a
day **builds the ladder of commands under it** - a corps for every four divisions and one more, armies over corps, army
groups over armies, a level a day, every unit kept under or moved to the nearest command with room for five - walks its
headquarters to where they are wanted, **splits fleets and air groups over their caps into units of one and merges small
ones** by join orders, and keeps the theatre's **plan**: stance, air and naval stance, the AI's power against the enemy's,
objectives, an area of operations and the aircraft it wants; divisions are balanced between a country's theatres by need.
**Set beside the 4 January save after 84 hours, every plan's active, three stances, area of operations in order and
objectives agree for all 106 theatres**, and the ladder 87 to 99 of 106 by level (`OpenHOI3.SaveCheck agents`). **The
readings corrected the fact base** - the sort was recorded as an interface call; a slot-78 flag was a frontier at war;
the movers between theatres move nothing by march; an objective's priority is read. Nothing moves a unit towards an enemy
or attacks yet.

**Then: the military AI's third piece, moving and attacking, built** (by decision: "Ok lets go";
`docs/mechanics/moving.md`; `FINDINGS-moving.md`, read the same day by six readers). The division need read whole
(`agents.md`, section 7.5, the capital's naval floor giving every European Soviet theatre 18); each agent's divisions
committed or held back by its powers, its area's positions scored, the ways to its cut-off land and the second ring; the
hold list; the land block - garrisons, the line at most five a position, the reserve, the fallback from a losing defence,
long marches made strategic redeployments (an order now, with its speed by the roads) - and the attack, its odds by the
AI's own sum of modifiers, a support attack (an order now) for a unit that must stay and a halt for one called off; the
axis; the sea targets handed out, the naval bomber's want, the fleets' hour - home, raids, rebasing, patrols and
intercepts; the sealift's embark and debark and invasions; the movers of fleets and transports between theatres; the
AI's leaders and its stranded units walked home; and **the air** - worn groups rested, groups rebased to the best air
base for their role, then close support, intercepts, logistical strikes and naval and port strikes. **Set beside the 4
January save**, 774 of 908 divisions move or stay as the original's and 275 of 542 head for its province, the axis 106 of
106, embark and debark 93 of 106, air units stand where the original's do 53 of 59, and **the save's three AI air orders,
Italy's intercepts, are made again at their stance and province, each an hour early**; fleets come out 221 to its 222. A headless 1936
runs clean in six minutes and keeps the Spanish Civil War going once it fires. ~~Not built: paradrops (no 1936 order of
battle has an airborne army) and strategic bombing (nothing hands the agents the enemy's war industry).~~ Built: paradrops (`moving.md`, section 9.1), strategic bombing and the nuke mission (sections 12 and 17.4).

**Next: waiting on the user's word.** A headless run to 1939 (`headless.md`, section 4, 2026-10-19) found three
things worth looking into first: **China surrenders to Japan in five months**, the Marco Polo Bridge comes a year late, and
the Spanish Civil War is over in six months; and 40 Lua errors from a misspelt faction in Japan's script. **The
Marco Polo Bridge was mended** - it comes on 1 July 1937 as the original's does, the reference Ireland
game played on to August 1938 being the measure (`moving.md`, section 21): a province's front was read off a cache, and
the consumer goods demand left out the standing army, so every country the AI runs built too much. **China now lasts six
months to the original's thirteen and a half** - ~~a gap~~: a second game of the original's was found to end the war on 17 January 1938, the day ours ends it, so the original's own China lasts six and a half months in one game and thirteen and a half in another (`headless.md`, section 4) - ending the original's way by `china_war_goal`'s event; its technology,
32 levels summed to the save's 56, was the first suspect (`headless.md`, section 4, the last run). **Mended the same
day**: a new game gives every country, the player's too, the original's head start in technology and brings its laws
forward (`research.md`, section 9; `politics.md`, section 13; `docs/compatibility.md`, entry 6 reversed) - every
technology level of the start save, 28,987 of 28,987, and its laws, 707 of 707. Every start-date check run again after
it gives the same or better - alignment 80 of 101, the free spies 101 of 101 and the levels abroad 10052 of 10100, the
ladder of commands to 4 January 91 to 99 of 106 by level, the theatres, the AI's strategy and the moving figures
unchanged - but one: **dissent 85 of 101**, where every miss was 0.018 before, because a new game's consumer goods
share is set before any unit exists and so without the standing army's term (`politics.md`, section 10; with the term
taken out, 94 of 101). **The second suspect is how our China
loses its army**: the original's keeps 80 to 88 units through the war where ours falls from 90 to 54 by December 1937,
and its front breaks in November.

**The replay is built** (decided as the next step;
`docs/replay.md`, `Sim/Replay`). The AI's steps of the hour are recorded as the game runs - the commands each posted, the
draws it took of the game's generator and the unit numbers it took - and a replay puts them in place of the steps, so
everything else runs again without the AI's cost, some seventy per cent of an hour (`OpenHOI3.SaveCheck profile`: of thirty
days of 1936, the unit agents 10.8 s and the Lua's trading 7.7 s). A recording holds while the rules do not change: it
serves a trace added to a run and a bug reproduced at its hour, not a fix tried. **Two runs of a game agree hash for
hash**, and `OpenHOI3.SaveCheck replaycheck` set a recorded game and its replay side by side **608 of 608 days to 1
September 1937**, through the Spanish Civil War and the war in China, the replay's hours 224 s to the recording's 584 s, every step taken through the file's form and back;
`headless ... record=FILE` and `replay=FILE` do it through a file, about 320 KB a month. No generator of the AI's own
was needed - a replay moves the game's on by the draws the step took - and entry 11 stands. The check mended three
things: the unit numbers the regrouping takes as it posts a split, the naval intercept's joins given directly where every
other join posts a command, and the theatres, which make headquarters units and now run in a replay too. **The client
records a game played with `--record=FILE` and plays one back with `--replay=FILE`** - the players' commands recorded as
they are posted from outside the game, with the drains of the queue before each, the countries played and the seed in the
header - played by whoever played it, looking on and taking no order: any unit selected, the province view and the top bar
up, nothing pressable, and where nobody played each province and unit seen through its own country's eyes - the
clock stopping where the recording ends (`replay.md`, sections 6 and 8); ten days played as Germany replayed hash for hash.
Any country to look through in a game nobody played, `--observe=TAG`, is `mechanics/observer.md`. **A
savegame of our own**, to start a run at 30 June 1937, would save more and serve a fix as well: the game and what of the
AI's own the original's saves hold - theatres, plans, strategy lists - and not the Lua's state, which the original does not
save either and Their Finest Hour's scripts do not keep (`replay.md`, section 7) - not begun.

**Next: China** (2026-11-02, the runs' traces in `OpenHOI3.SaveCheck headless ... inspect=CHI`). Every rule on the
way a Chinese unit is lost is the original's as read: 32 of 50 lost to the end of the war were falling back with no
supplies onto ground Japan held, 13 beaten with nowhere to go, 6 overtaken with enemies where they stood and ahead. A
retreat begins with the attack delay still running and stands until it is out, which was tried in the
original (`landcombat.md`, section 9). What differs is the war: the original's China loses 13 units in
eight months, ours 50 in six; set beside the Ireland game's saves month by month, **ours attacks less - 3 to 10 of its
units carry an attack delay where the original's carry 15 to 39 - and falls back far more, 9 to 27 units at a time from
October where the original has 1 to 5**, with as many Japanese units on its land in both. 113 of its 395 retreats to
the end of the war were the AI ordering a defender out of a battle, not a battle lost. **Read**
(`FINDINGS-moving.md` A.4e; `moving.md`, sections 7.6 and 21): the original's AI does order a defender out - no land
battle holds a unit - but the line, the pull, the garrisons, the sealift and the division picker first ask
`CAIUnit_UnitMayLeave`, which ours had nowhere, and which keeps a division of an agent below a theatre beside enemy land
unless more idle divisions stay than enemy units face it; and the rear passes over a division holding ground, which ours
had left out. Built, with the line's stay test and two misreadings in the sealift's mended: to 4 January 777 of 908
divisions move or stay as the save's (774) and 298 of 542 head for its province (275). **And China then lasts less**:
with the rules switched on at 1 July 1937 on a probe, the runs alike until then, its army is 68 units in December 1937
to 83 without, and it surrenders on 28 January 1938 to 19 March without - so the defenders taken out of battles were
keeping it alive, and are not the gap. **Next in it**: how often our China wins and loses its defences, set against the
original's - what its battles are made of, not who orders them. Not built from the same reading: the agent's answer to
a province lost in a small area (`OnProvinceControllerChanged`, `moving.md` section 20).

**Speed and the interface came next** (by decision: the interface still lacked several parts, and the game
wanted optimising, the original running noticeably faster). The original runs a day of early 1936 in
about 500 ms; ours ran 1094 and, with country tags compared as numbers, the surrender's province count kept, one walk of
a country's units and the air bases kept for the hour, about 760 - the January hashes unchanged (`--perf=SECONDS` in the
client writes where a frame's time goes: nearly all of it the game's hours). Running the trading beside the rest of the
hour's AI was tried and made the hour slower on the test machine; it is not built. **The outliner is built**
(`docs/mechanics/outliner.md`, read the same day in one wave, `reversing/findings/FINDINGS-outliner.md`): its nine
sections under their switches, read from `settings.txt`, the battles, the tree of units with its expand buttons, the
allied objectives and bombings, every row's figure and tooltip and its click, set beside screenshots of the original's -
the land units' tree and the fleets' counts looked at on screen, a battle's row only tested. **The land unit's orders
window is built** (`docs/mechanics/landorders.md`, read in one wave set against two
screenshots of the original's, `reversing/findings/FINDINGS-landorders.md`): Ctrl and a right click, always Move Order, Support Attack and
Strategic Redeployment greyed by each order's own test, the first of support, move and redeployment ticked, the date
widget an order does not start before, *Synchronise Arrival* under Move Order, the day or night at the date's hour - and
with it the two orders as the original's: a support attack waits beside the province for somebody else's land battle
and joins it, a redeployment starts its attack delay every hour; and a unit's two order hours in the march. Tried with
`--click` and set beside the screenshots: a switched-off checkbox shows its fourth frame, the grey box, and a font of
one advance - the date widget's `timefont` - is drawn a character to a cell, so the date stands in its boxes in the air
window too. Settled for the redeployment's row being open for a province it cannot reach: the original's.
To 4 January the AI's divisions stand as before, 777 of 908. **The reorganise window is built**
(`docs/mechanics/reorganise.md`, read in one wave set against two screenshots of the original's,
`reversing/findings/FINDINGS-reorgwindow.md`): the multi-unit panel's button for two units that may be reorganised, the
first's brigades left and the second's right, rows made once with arrows never greyed, the move deciding by the
original's eleven tests - the division's limit, a headquarters' first brigade, types not buildable, carriers - a fleet's
positioning penalty without its hundredfold and its ratio counting no submarine, and an emptied unit disbanded as the
window shuts. Tried with `--click`; a `format` in quotes is not taken, measured on the screenshots. The AI's regrouping
goes through the same test, and to 4 January nothing it does differs. The multi-unit panel's merge and the single
panel's new-unit button followed the same day (`selection.md`, section 5.4; `unitpanel.md`, section 7.1). **The
right-click menu and the five side menus were read and are not built**
(`reversing/findings/FINDINGS-leftovermenus.md`): nothing in the original shows them to a player, and the
decision was not to build them (`docs/compatibility.md`, entry 14). **The in-game menu is built**
(`docs/mechanics/ingamemenu.md`, read in one wave set against a screenshot of the original's,
`reversing/findings/FINDINGS-ingamemenu.md`): Escape with nothing selected and the top bar's menu button open it on its
six buttons, the clock stopped and the selection let go, and nothing behind it takes a click or a key - an
account of the original; Close goes back from its windows to the buttons and leaves the
clock stopped once one has been open - the original's, which was confirmed in it; Quit asks and goes to the
desktop; and the message settings list every type with its four boxes, the tabs, Reset, and a Close that writes
`messagetypes_custom.txt`, which is now read at every start over the install's types. Tried with `--click`: the
reference file comes out byte for byte as the original wrote it. **Resign goes to the main menu**
(`frontend.md`), through no end-of-game screen (*Loose ends*); Save Game opens the save dialog (`savegame.md`, section 11). **The game options window is built**
(`docs/mechanics/gameoptions.md`, read in one wave, `reversing/findings/FINDINGS-settingswindow.md`): the four tabs,
Apply storing every tab and writing the player's `settings.txt` - the original's 21 keys in its order and format, set
beside two reference files byte for byte by `OpenHOI3.SaveCheck settings` - with the restart notice for a
changed mode or multisampling and otherwise the whole menu shut, as confirmed in the original; Back,
the autosave frequency, the screen's modes, the gamma as a brightness layer live as it moves, and the rest kept and
written. The session writes the file as it ends, as the original does on leaving a game. Tried with `--click`.
**Savegames are under way** (`docs/mechanics/savegame.md`, read in one wave,
`reversing/findings/FINDINGS-savegame.md`), in the original's `.hoi3` format both ways, by decision: **the
loader's first increment is built** - `--load=<save>` and `OpenHOI3.SaveCheck load` - with the clock, the generator
(restored, `docs/compatibility.md` entry 15), the played country, every province's and country's figures and the
factions; the 7 January 1936 save gives owners 14,168 of 14,168, laws 707 of 707 and technology levels 28,987 of
28,987, and runs on. **The second increment is built too** (`savegame.md`, section 5): the units - every tree with
its brigades, orders, plans, carriers' air groups and passengers - the leaders in service, the queue's three kinds of
line, what waits to be placed and the templates; the 7 January save gives 2,001 of 2,001 units, 4,072 of 4,072
brigades, 3,303 of 3,303 leaders and 179 of 179 lines, the Ireland game's of August 1938 all of its 2,304, 5,127, 4,623
and 253, and four hours on to the next save Germany's every brigade's organisation. **The third's first half is built
too** (section 6): the wars with their goals, every kind of pact, the trade routes, the convoys and mobilisation, all of
both saves' read exactly; the reading mended the Clausewitz reader, which read everything after a block with no key a
level too high. **And its second half** (section 7, read for it in the fact base, `FINDINGS-savedbattle.md`): the
battles and bombings being fought, each side's units taken on as in play and its figures, lists and tallies as written,
the finished battles and the sunk ships - every one of five saves' read exactly, and a day run on from each. With it
three things in play follow the original: a bombing goes at the front of the list of battles, a side counts what joins
it (`size`), and every ship that leaves the game goes on a list of sunk ships. **The writer's first increment is built
too** (section 8, `OpenHOI3.SaveCheck write`): the original's layout, the top level's head, every province, each
country's figures and the factions - a save loaded and written back gives 9,372 of 14,167 province blocks byte for byte
and every other differing only by what the game does not hold; its first run found the loader not reading
`highest_threat`, mended. **And its second** (section 9): each country's military part - the queue, the leaders in
service, every unit tree with its brigades, orders, plans, carriers' groups and passengers, what waits to be placed and
the templates - and the top level's two counters, every number given back as the save's pair; in nine saves of 1936 to
1941 every country's military part is the save's line for line once a brigade's `home` and `builder`, `country_intel`
(read and written, `savegame.md` section 20) and a lent unit's keys are taken out, but what a load changes as the original's does. The order keys the game does not
use were read in the fact base for it (`FINDINGS-savegame.md`, C.11) and are written as the original's: an order's halt
figure, kept on the order; a naval order's counts and an air order's figure per air type, nought for good. It mended the
loader on the way: an invasion's landing sea and a deployment's own number are read now, the player's numbers run on
from the history's with no gap, a waiting intercept no longer goes after the fleet its order names, and a naval order's
being told to return is lost on a load as in the original; and a line passes over two numbers after its unit, the first
for its deployment. **And its third** (section 10): the pacts, the wars, each country's pool and convoys, the battles,
the finished battles and the sunk ships - every war, convoy, battle and list of finished battles in fourteen saves the
save's byte for byte, and the pacts too but for a NAP's three figures, which nothing holds. The pacts come out in the
order they were made, whatever their kind, as the original keeps them on one list, so each pact now holds its number
and a new game numbers the history's by date and file; a war made in play is written under its name written out, and a
loaded one's name is read back into its parts, so a war declared after a load is no longer given a name a loaded war
has. **And saving in play** (section 11; `ingamemenu.md`, section 6): the menu's Save Game opens the save
dialog - the folder listed newest first, the country's name and the hour offered, a row's name chosen, the question
before a file is written over - and the autosave writes `autosave.hoi3` at the settings' frequency, shifting the
original's two older files along, the player's folder being the original's own. The dialog's name is typed into as
the original's edit box takes typing, read for it in the fact base (`FINDINGS-editbox.md`; `interface.md`, section 8):
the keyboard given as the dialog opens or by a click, the six keys, the seven characters refused, the cap of 250, the
caret's blink and the one wrapped line shown. **And the fourth increment's first piece** (section 12):
each country's politics and research queue, both ways - the queue, the election and surrender dates, the spies caught,
the parties' organisation and popularity, the government, the pool of ministers and the cabinet - every one the save's
byte for byte in eleven saves of 1936 to 1941. A loaded game had had no parties, seats or pool until then, a load not
running a new game's setting-up. The cabinet is allotted again on a load and the save's list kept behind it, as the
original appends it, so a reloaded game writes 22 figures as the original's does. **And its second** (section 13): each
country's spies - the free spies, and in every country the priority, level, date of the last change of missions, the
nine missions and the covert-ops points - the save's byte for byte in the same eleven saves. **And its third** (section
14): the top level's rebel and theatre counters, the game's flags, the victory conditions, the fired events, the
weather's fronts, each faction's progress and the player's Automate Trade - the save's byte for byte in twelve saves. A
loaded game had had no victory conditions chosen, the history's theatre counter and no fronts. **And its fourth**
(section 15): whether a country is in exile, its ten pools of goods, its battles fought, its strategic warfare, where it
stands on the triangle and its lend-lease - the save's byte for byte in thirteen saves; a loaded government in exile had
been none. **And its fifth** (section 16): the AI's strategy - its personality, its eight lists and its theatres with
their fronts - the save's byte for byte in twelve saves but for the figures nothing holds, and **kept on a load as the
original keeps it**, until the first midnight ten days past the start date, where a load had made every strategy and
theatre again, the theatres under new numbers; read for it in the fact base, the ten-day clock starting at the defines'
start date. What is left of section 4's list - the statistics, the gameplay settings, the strategy's production
shares and military access, and a province's `history` - each wants building or reading first; war exhaustion is
built since.

**And the front end** (`docs/mechanics/frontend.md`, read in one wave of two,
`reversing/findings/FINDINGS-frontend.md`): the program comes up on the original's main menu, its Single Player opening
the lobby of `lobby.gui` pared down to the one start, by decision - the start's row with its bookmark's
picture and shortcut shields, the world on the map behind it, a country chosen by a click on the map, the saved games
newest first with a row loading its save the moment it is chosen and its player chosen, the chosen country's panel, and
Play making the new game or going on with the save; Options opens the front end's settings window, Exit ends the
program, and Resign comes back to the main menu. The scenarios and the custom games are not offered
(`docs/compatibility.md`, entry 17); **every bookmark and the Quick Start panel are** (below). Tried with `--click`, which the front end plays where no switch
starts a game; it was reviewed in play and the main menu found right, and the lobby's shields
were turned and placed by a screenshot of the original's. **The lobby's options are built too**
(`frontend.md`, section 4, a second wave of two readers): the panel of `options.gui` with the difficulty, the game mode -
greyed then, Arcade not being built (entry 18; built since, `supply.md`, section 19) - and the five areas a player may hand to the AI, each press said in the chat;
the difficulty's static modifier and its combat modifier on land, at sea, in the air and in bombing; each area handed over
giving the played country its minister, the production one with the strategy's walk, and the finished units placed every
hour where deployment is; all of it saved and loaded (`savegame.md`, section 17). Tried with `--click`; the panel has
not been reviewed in play. **And in play** (`frontend.md`, section 4.4): the country screens' automation
arrows handing each area to the AI and back, what each screen takes from the player as the original's - greyed, where the original's only stops taking the mouse, by decision (`docs/compatibility.md`, entry 19); the technology screen by its four
settings, read for this - the production screen's slider automation setting the player's sliders each day at its level,
and its automatic-deployment box; with greying in the interface runtime (`interface.md`, section 7). Tried with
`--click`. A launch with no `--country=`, `--load=` or `--replay=` - an empty country prompt among them - comes up on the
main menu. **The far map mode** asked for - the countries' names on the map, the zoomed-out shader -
is the lobby's last piece named; its reading is in the fact base (`FINDINGS-farmap.md`: A, what switches the far view -
four thresholds on the camera's height - and what changes with it; B, the country names, laid along a least-squares line
through the land a country controls by its capital, bent along a spline, in its faction's bitmap font, with no shader).
**And the file checksum** (`docs/mechanics/checksum.md`, read in `reversing/findings/FINDINGS-checksum.md`):
the original's figure over the same files at `CREATING_CHKSUM`, and its four letters on the main menu's `version_label`
and the lobby's `checksum` - `OpenHOI3 (GSKH)` for Their Finest Hour, the version name summed being the original's by
decision, so the letters are the original's. `OpenHOI3.SaveCheck checksum` gives the figure of the original's own
log for the base game and for BlackICE 15.1. Tried with `--click`.

**And the original's shaders, translated** (`docs/mechanics/shaders.md`): by decision,
moddable shaders are supported, BlackICE changing the terrain, the sea and the air map's circles in its own
`gfx/FX` - every effect file is read through the layers, preprocessed, parsed and each pass of each technique written as a
Godot shader (`Content/Shaders`): all 88 passes of the install with BlackICE translate, the one problem `shadowmap.fx`'s
own, and all 88 compile in Godot (`OpenHOI3.SaveCheck shaders`, `--shadercheck=`), for the 3D renderer and for the 2D
canvas; **the buttons, icons and scrollbars draw through the install's `buttonstate.fx`**, translated for the canvas, in
place of the hand-written shader of before. **And the map's land, beaches and sea, drawn as the original draws them**
(`docs/mechanics/mapdraw.md`): the install's quad cache read (`CQuadCache`, `OpenHOI3.SaveCheck quads`, the
fact base's figures every one), the original's camera made to agree with the 2D view, and each tile through
`terrain_2_0.fx` and the sea through `water.fx` as translated, fed what the executable feeds them
(`FINDINGS-mapdraw.md`), their technique picked by the map mode's style and the 500 threshold - tried with
`--screenshot`, and it has not been reviewed in play. **And the land borders** through the cache's border meshes and
`TerrainShader_Border`, province lines grey and country lines red, none in the far view, their junctions from the
map cache's corner pixels made again for the controllers as the original does (the fact base's B.7) - **and the far
view's country names** (`docs/mechanics/mapnames.md`): each country's name laid over the land joined to its capital as
the original lays it out, bent along it, in its faction's font - **and the sea zones' borders** through
`borders_2_0.fx` and **the selected province's highlight** in the lookups (the fact base's B.8, B.9), after which nothing
of this project's own is drawn over the surface, `PoliticalMap.gdshader` left as the flat map for an install with no quad
cache. The far view was set beside the original's and it agrees. **And the rivers and the surf** through
`river.fx` and `beach.fx` (the fact base's C.6, C.7): the rivers traced out of `rivers.bmp` and made into strips as the
original makes them, the surf's quads from the cache's wave pixels - near the foam, far the coast's black line - their
counts the fact base's every one, tried with `--screenshot`, and they have not been reviewed in play. **And the
trees** through `TreeShader` (the fact base's C.8): planted as the original plants them where settings.txt's `renderTrees`
is on - `--trees` plants them regardless - a pixel of a tree palette entry keeping a tree by trees.txt's density, each four
flat cards of its sheet, snowed in the weather mode below −5, at most 16 tiles at once under height 100. **And the
province names** under height 100 (the fact base's farmap B.7): every province's name on its text position, turned and
scaled as positions.txt says, wrapped at 320 only at spaces, fading in over 1.5 seconds as its tile comes into view, in
kart_font's typewriter face, for which Liberation Mono now stands - with which the map's surface is whole but for terra
incognita, a scenario's. **And the hierarchy's lines and the air map's rings** through `hierarchy.fx` and `circle.fx`
(the fact base's hierarchy 7 and airmap 8), on the surface, the 2D layers kept for a map drawn flat. **And the counters
through `counter.fx`** on the canvas (counters 10), with the corner's three marks - red short of supplies or fuel, yellow
an attack delay, orange an upgrade - on the player's own (`mapunits.md`, section 2). **And the
shields through `maskedflag.fx`** (`FINDINGS-maskedflag.md`; `interface.md`, section 5), the flag by its look's
technique and the overlay over it, the canvas route taking the mask's coordinates from `CUSTOM0`; none of the four effects the
interface imitated in C# is left imitated. **And the weather's pictures, the progress bars and every sprite through the
effect it names** (the fact base's weathersim C.3.1, `FINDINGS-progressfx.md`, `FINDINGS-buttonstatefx.md`) - the bars'
upside-down pictures now the original's quad and not a measured flip. Left open by those readings: whether a multi-frame
button whose file sets no frame takes its frame from its state (`interface.md`, section 5). **And the path arrows through
`arrow.fx` and every plain billboard through `billboard.fx`** (the fact base's movement 11, `FINDINGS-billboardfx.md`) -
the arrow's band stopping a twentieth short of its end as the original's does, the pointer no longer scaled by its
counter - with which nothing drawn here imitates an effect of the original's (`shaders.md`, section 6). Open from the
billboard reading: whether the pictures the original moves after hanging them - the large air pictures and the battle
icons - ever stand where they are moved to; a screenshot of the air map mode with an air battle and a bombing in one
province would settle it. **And the minimap and the map mode buttons** (the fact base's `FINDINGS-minimap.md`;
`docs/mechanics/minimap.md`): the original's fixed picture with its day and night slid by the hour and the camera's
view a white frame whose size is a straight line in the height, a left press jumping the camera there, the sixteen
buttons with their pressed frame and `MAPMODE_N` tooltips - `Tab` gone, the original having no key - a game starting
in the terrain mode, and **the province's tooltip standing over the minimap's corner**, not the mouse, which corrected
the fact base. **And the ten map modes that were left** (`docs/mechanics/mapmodes.md`; the fact base's
`FINDINGS-mapmodesfigures.md`, `FINDINGS-mapmodescountries.md` and `FINDINGS-mapmodesrest.md`), read in three batches
and tried with `--screenshot`, not reviewed in play: infrastructure, victory points, strength and resources
with its icons on the buildings' points; diplomatic, intel and theatre; simplified terrain, region with its colours out
of `interface/colors.txt`, and naval with its patrols, raids and escorts, its four icons of the week's battles and its
large naval bases - each with its part of the province's tooltip, each coloured again when the original colours it, and
the lobby's map political with the owner's colour as the ground, as the original's front end draws it. Reading for them
corrected the fact base's map mode records. **And war exhaustion** (`docs/mechanics/warexhaustion.md`): read
whole in the fact base already, built in a session - a new game's figure by the calendar months at war or since peace,
the month's 0.041 at war under its maximum, all of it paid back to neutrality in the first month of peace, the
`war_exhaustion` modifier step, condition and effect, and the save's key. **No save can check it**: every reference
save was made with BiceLib's patch zeroing it each month written into the executable, so the start save's Italy is
0.000 where ours is the original's 0.191; neutrality still agrees 101 of 101. **And the map cache built here**
(`docs/mechanics/mapcache.md`, `Content/Map/Cache`): read whole in a wave of five readers (`reversing/findings/FINDINGS-mapcache.md`),
every file of `map/cache` made from the map files in the original's formats, **each the original's byte for byte on two maps** -
Their Finest Hour's shipped cache and the one the original built for BlackICE - in about 2.3 seconds. **The game now reads the cache from the player's Documents folder alone** (`docs/compatibility.md`, entry 22), never the install's, and builds it there where it is not the map's instead of drawing flat. **And the end of a game** (`docs/mechanics/endgame.md`, read in `reversing/findings/FINDINGS-endgame.md`): the dialog that names a winner, the game held at its end date, a player with no land sent
to the end, the end-of-game screen with its result worked out afresh, the victory conditions' window behind the goals button - which the reading found to be the same window - and their alert, and the lobby's
choice of conditions. Reading for it settled how the font places a centre-measured text box. **Next up**: what remains of the interface below, the console, or the military AI's gaps (*What the moving wave left*).

**The console is built** (`docs/mechanics/console.md`) for the commands the table rates easy and medium, each answering as the original's; the table's other commands answer `Not built.`. The plan as it was: the original's 53 commands are read whole in the fact base
(`reversing/findings/FINDINGS-console.md`, section C), and the debug menu (Shift and 4) already has `debug fow` - for the
countries played alone (`docs/compatibility.md`, entry 21) - and `cpaint`. The plan is a console like the original's,
opened by `§` or `` ` ``, taking its command names, aliases and arguments and giving its answers, each command posted
as a command so that a cheat is replayable, where only the original's `tag` goes through its queue; the debug menu keeps
the switches that take no argument. Rated against what is built:

| | commands |
| --- | --- |
| **easy** - the system exists; the command adds, sets or calls | `money`, `supplies`, `fuel`, `crudeoil`, `metal`, `energy`, `rarematerials`, `givemeall`, `addmanpower`, `addofficers`, `noneutrality`, `setnationalunity`, `election`, `reorg`, `surrender`, `guarantee`, `changeowner`, `changecontroller`, `conquerall`, `event` (the `--event=` switch already fires one), `revolt`, `alwayspartisants`, `instantresearch`, `instantconstruction`, `tooltipdebug`, `printtech`, `copyprov`; `debug tooltips`, `debug nopopup`, `debug minzoom`, `debug color`, `debug wireframe` |
| **medium** - more wiring, or a small reading first | `tag` (the played country changed touches much of the interface), `aipause` (one country's AI steps left out), `teleport`, `date`, `debug render <layer>` (the map's layers are cut differently here), `debug yesmen` and `debug spy` (what each flag changes to be read), `detailedlog` (the save writer would serve), `reloadinterface`, `reloadfx`, `fullscreen` |
| **not worth it now** | `nukes` (no nuclear system: to be built with it, *Loose ends*), `morehumans` (multiplayer), `paint`, `rpaint`, `ipaint` (the map editor), `tutorial`, `spawnactor`, `reload`, `reloadtexture`, `window`, `randomlog`, `debug info`, `debug profile`, `debug log_profile`, `debug textures`, `debug assert`, `debug save`; and `weather` and `crash`, which the original refuses outside its developers' build |

**What of the interface is missing**, inventoried: the install's 58 `.gui` files set against the names the code looks up, each gap
then set against the executable and the fact base. It is name matching: a button can count as found because its name is a common word (`close`,
`build`), so a dead button inside a built screen may be hidden, and only some names put together in code were ruled out by hand. BlackICE's 20 extra
files are not in it. **Every window and part of a screen it found is built**, the full-screen picture behind the main windows the last of them (`countryviews.md`, section 6).

Not counted as missing: multiplayer (the metaserver, chat, the in-game lobby, hosting and joining); scenarios and custom games, by the settled decision above;
the tutorial, the GamersGate store (`micro_interface`) and the `nudge` editor; and what is dead in the original - the side menus, the right-click menu
(`FINDINGS-leftovermenus.md`), `SettingsMustRestartWindow` (`FINDINGS-settingswindow.md`), and `AllyCallDialog`, `ShieldedInformationDialog`,
`capture_ship_entry` and `sup_odds`, which the executable never names, and the outliner's `outliner_configuration`, which it makes and never shows (`FINDINGS-outliner.md`, A.8). The victory conditions, their alert, the goals button and the end of the game were built from this list the same day (`docs/mechanics/endgame.md`). Suggested next: the theatres and
statistics screens, the most visible dead buttons.

The other open choices are the third piece's gaps - the fleets that do not merge, which want a reading in the fact base
first (`CANDIDATES.md`, *What the moving wave left*); or the next piece of the AI.

The interface runtime is in, with three screens - the top bar, production and technology -
the four windows the production screen orders a unit from, the deploy menu with the
alert that opens it, and the panel of a selected unit. Windows, icons, buttons,
checkboxes, text boxes, scrollbars, list boxes and boxes of overlapping elements are built
from the original's `.gui` files on a canvas that scales, found by the names the
original's code used, and filled with the figures in the original's own formats and
colours (`docs/mechanics/interface.md`, `topbar.md`, `countryviews.md`, `sliders.md`,
`productionscreen.md`, `technologyscreen.md`, `builders.md`). **A game can now be driven by hand as far
as the simulation goes**: the six IC sliders and the four leadership sliders set a
country's shares, and the technology tree and the research queue set what it
researches. What the screens write into their elements was read out of the original
for them: `reversing/findings/FINDINGS-topbar.md` and
`reversing/findings/FINDINGS-countryviews.md`.

The routine that rebuilds a country's modifier has been read from end to end
(`docs/mechanics/modifiers.md`, sections 4 to 6). What it showed that could be built without
the script's conditions is built: strategic resources as the original shares and scales
them, the provinces' modifiers, `war`, `peace` and `dissent`, and what a minister does to
the decay of what a country knows. What is left of every mismatch with the savegames is
now a named cause, and each is stage 4 or the AI: see *Loose ends*.

Done so far inside this stage: the stockpile (`docs/mechanics/stockpile.md`); the six
shares of IC with the two that spend without units, consumer goods and supplies
(`docs/mechanics/production.md`); the two conversions, energy into crude oil and crude
oil into fuel (`docs/mechanics/ic.md`, section 4); leadership with its four shares, of
which officers, diplomatic influence and spies are made each day
(`docs/mechanics/leadership.md`); research - the queue, what a level costs, what a day
adds, what finishing one does, and the monthly decay of what a country knows
(`docs/mechanics/research.md`); manpower - what a day adds and what a new game starts
a country with (`docs/mechanics/manpower.md`); the interface runtime with the top
bar; and the production and technology screens. And the first two pieces of stage 3: the
unit types, the historical models and the orders of battle, with what a brigade holds on
the first hour and the officers a country's units bring it (`docs/mechanics/units.md`);
and what a unit draws each day - what it uses in supplies and fuel and the stock of both
a new game starts with, troop rotation, and the reinforcement and upgrade shares of IC
with the needs their sliders show (`docs/mechanics/upkeep.md`). And the third: the
officer ratio, the most organisation a brigade may have, the hourly return towards it,
and what a crowded base does to a fleet or an air group
(`docs/mechanics/organisation.md`). And the fourth: the build queue - ordering a unit,
what it costs and takes, the production share's day, the unit that comes out and where
it may be put, and what a new game makes of the units its files start under construction
(`docs/mechanics/buildqueue.md`). And the fifth: the windows a unit is ordered from - the
division designer with its brigade picker, and the ship, air and brigade builders - with
what a country may build and how many, the combined arms a design shows, the country's
division templates, and what a new unit is called (`docs/mechanics/builders.md`). And the
sixth: the units on the map - where a province's units stand, what a counter is made of
and which units have one, the two figures it shows, and the alert and the menu a finished
unit is placed from, alone or with a unit in the field (`docs/mechanics/mapunits.md`).
And the seventh: movement, for land units - the edges between provinces with their kinds
and the distance of each, the order by a right click, the route as the original finds it,
the speed and each thing that scales it, and the hourly march
(`docs/mechanics/movement.md`). With it the rule that gives a province its terrain was
read and replaces the one given before (`docs/mechanics/map.md`, section 9). And the eighth:
the panel of a selected unit - the units above it, its header with its men and its two
bars, its status, what it is doing, its brigades and the units under it, with the three
switches for reinforcement, upgrades and priority, and the button that halts a march
(`docs/mechanics/unitpanel.md`). And the ninth: fleets and air units - where each may
go, ports, the range and the distances by sea, the window of orders, the move and the
change of base, and the buildings on the map with the port and the airfield a unit in
one is picked by (`docs/mechanics/fleetsandair.md`; `mapunits.md`, section 9). And the
tenth: a land battle - what starts one, the front and the reserves, the round and its
damage, the end, falling back, the province taken and the attack delay, with the game's
generator of chance (`docs/mechanics/landcombat.md`). And since: supply - the network, the
day's carrying, convoys and the map mode (`supply.md`, `convoys.md`, `supplymap.md`) - a
battle between fleets (`docs/mechanics/navalcombat.md`), and a fleet's missions with the
raid on convoys (`docs/mechanics/navalmissions.md`).

There are five savegames of one game to check against now, from 1 January to 20 April
1936. The first is the start; the later four are a month or less apart, which is what
checks anything that moves from day to day.

**When a spec needs something read out of the executable**, the reading is done in the
fact base and entered in its record, not only written up: this repository's `CLAUDE.md`,
*Where knowledge about the original comes from*.

**All sixteen alerts are built** (`docs/mechanics/alerts.md`), the row under the top bar tested every three seconds of real time with each tooltip and click as the original's, and with them a round of the interface: the bottom right's panel, the custom game's picture under the decisions hidden, a ship technology's levels by name with what each does, the lobby's map at its one zoom with the whole chosen country lit, the wheel and the arrow keys leaving the map alone under a main window, and the settings window of a message's type on a right click (`messages.md`, section 4.2).

**The nuclear bomb is built** (`docs/mechanics/nukes.md`): the month's bombs, the order with its row and its hours, the drop with its messages and `on_nuke_dropped`, and `province_event`, with the console's `nukes` and a trial, `OpenHOI3.SaveCheck nuke`. The AI makes bombs and does not drop them, the enemy's war industry not being handed to its agents (*Loose ends*).

**The script gaps of the base game are closed** (`reversing/findings/FINDINGS-scriptgaps.md`): `release_vassal`, `create_alliance`, `surrender_inherit`, `load_oob`, the two port conditions, and the undeclared war (`war.md`, section 15) with its region's map colour; tribute (`stockpile.md`, section 7); and the AI's Lua answers on declaring war, puppets and liberation, with its two commands.

**A brigade is shown as the model its levels are** (`docs/mechanics/units.md`, section 5): the unit panel's
numeral, the reorganise window's, the summary, the brigade card's label and picture and a sunk ship's row take the model
nearest the levels the brigade carries, as the original does everywhere, marked `+*` where its levels match none
exactly, and a faction member's model takes its leader's name before the game's. So a save loaded shows its brigades as
they were - II and III where all had shown as I - and a brigade's and a line's `builder` are held, read and written.
**And given as the original gives them** (`units.md`, section 5): a brigade's names its owner from the
first whole level of equipment the upgrade share brings it - which is where nearly every `builder` in a save comes from -
and every line ordered in play, or to change a brigade's type, names its country where no licence names another.
`OpenHOI3.SaveCheck load` from `Ireland1936_02_06_02` to `_03_11_04` gives every brigade whose levels the hours left as
the save's the save's `builder`, 3,819 of 3,819 (3,885 of 4,075 in all, where 3,666 did before); a new game run to 20
April 1936 writes it on 1,540 brigades and 84 lines, where it wrote none.

## Loose ends

- **The year as a curve is tested and not played** (`weather.md`, section 1a): the climates of
  `map/openhoi_climates.txt` and `smooth_seasons` have run in whole games only with nobody playing, to measure their
  speed (`performance.md`, section 54) - the step of section 2 following the curve, and the attrition and the battles'
  cold and heat over a year, are to be looked at in a running BlackICE game.
- **A climate's weather is measured, not played** (`weather.md`, section 1a): its humidity, precipitation and wind,
  `OPENHOI_LAND_RAIN_BAR`, `OPENHOI_LAND_LEAST_WARMTH`, `OPENHOI_CLIMATE_BLEND` and the mud defines
  were checked by running the weather alone over BlackICE's map, not in a game. **Spring and autumn rain on land is
  about half again the real figure**: a climate gives its summer and winter alone. **Mud builds far faster than cool
  ground dries**: an hour of heavy rain adds up to 0.05 and an hour under 15 degrees takes off as little as 0.002, so
  South China, Korea and France stay muddy through much of a mild, drizzly winter while the monsoon's warm months dry
  between rains (BlackICE's monsoon climates have the rain in the right season). **The dry interiors are still too
  wet**: with `OPENHOI_FRONT_LAND_HUMIDITY` and BlackICE's dry climates the low deserts are near the record, but
  Tibet, the Taklamakan, the Great Basin, Iran, the US Southwest and inland Australia rain two to five times as often
  as they did, from fronts that reach them nearly saturated and leave half a day of rain behind each pass.
  `OPENHOI_FRONT_ARID_HUMIDITY`, with the dry lands' climates fitted for their rain over their cloud, brings them
  near the record; the land's mean cloud is about five points under it, and Tibet is muddy some 24 weeks a year.
  **BlackICE's Pacific regions are fitted to fronts that cross the date line** (`date_line_fronts`): 12 of 87 sea borders
  over it stand more than 10 of `sea_precipitation` apart on 1 January, about as many in a hundred as of the borders
  beside it, and rain, cloud and humidity step there 1.3 to 1.5 times as much as over those.
  **What the world scan still finds off**, after the equator, the weather regions, the sea's cloud and rain bars,
  `stuck_fronts`, the spring and autumn figures, `front_humidity` and `OPENHOI_COLD_PRECIPITATION_HALF` (fifteen years
  from 1936, against the real): northern Australia's dry season rains in 10 to 14% of hours against 7 or 8, and
  Mozambique's October in 13 against 5; northern Canada's July cloud is 51 against 62; the Pacific Northwest's ground
  is frozen in 76% of January against 85; Siberia's winter sky is overcast in about nine hours of ten against eight. Over all twelve months, with the
  months nudged where they were off (`jan_` to `dec_`), 29 of 360 region-month figures are off by more than 5 points or a
  quarter: the oceans rain in about 29% of their spring and autumn hours against 21; Australia's and India's dry-season
  skies are some ten points clearer than the record now that their rain is near it; Western Europe's March and December
  rain 22 and 24 against 15 and 18. The year-to-year swing of rain and cloud is about 0.7 of the real, Western Europe's
  half, India's and Australia's up to twice. Against some 6,300 weather stations of 1936 to 1950, with BlackICE's
  temperature regions, the game's January and July daily highs and lows are within half a degree in Europe, Russia,
  Siberia, North America, North Africa, Africa and Australia; the Middle East and Central Asia come out 1 to 2 degrees
  cool, Mexico's July afternoons 1.4, and East Asia's winter about 3, from ten stations.
- ~~**A player's game climbed to 40 GB of memory, also while paused, and nothing here shows it**~~ - found from his
  memory reports and his save, and mended (`performance.md`, section 33): the battle plans on his map, each frame
  adding entries to the map surface's table of the engine's names that were never found again. Left of it: the memory
  report's reading of Linux's map is tested on written lines and was not run there; and Direct3D 12 holds 1.8 GB more
  than Vulkan here, which nothing was changed for.
- **A player has no page in the game that says what an enhanced game has**. `enhanced-features.md` is the
  catalogue, a document. In the game the fixes and the choices are listed only on BlackICE's Debug pages, and nothing
  lists the rest. Left open on the user's word: the mod window that would hold such a page is BlackICE's alone so far,
  and he wants to look at that first.
- **A playback of nine months ended a little off the game played** (2026-12-17; the user's Ireland game): three countries'
  manpower, a fuel stock, a unit's movement and four staging provinces, every step having fitted. Not from the jump to a
  load, and put right at each load. To be found by playing a game recorded with its hashes beside its playback, with
  frames between its hours as a player's has (`replay.md`, *Not established*). The staging provinces are apart from the rest: a
  headless game shows them alone, so the AI writes them outside what its steps record.
- **The replay's list has no row for the end of a playback that ends at a save written in a playback**: the
  last row is the last save passed before it, and back from the end goes past that one.
- **A run ended with an error of the .NET runtime's as it quit** (2026-12-16; the map editor, one run of some sixty that day; exit code
  -1073741795, in coreclr), 517 textures told of as leaked. Thought to have been the 2,700 ground pictures of the map's tiles, which each surface
  had held since that day's morning without giving them back: they are given back with it now (`CMapSurfaceGround.ReleaseGround`). **Not
  brought about again**, with or without that, by three ways of forcing the runtime's clean-up at the end - so not proven. Look at the exit
  code of scripted runs.
- **A faction's order over a save** (`savegame.md`, section 14): written leader first and seated again in
  the file's order, so a load keeps a faction's leader - **the original's own order and its load's**, read for it
  (`reversing/findings/FINDINGS-faction.md`, section 13; a load not yet watched in the running game). One thing left:
  **saves written before** name the members in
  the countries' order and are seated so, with the leader that order gives - BlackICE's game of 2026-12-11 from
  June 1945 on with Germany, in exile, at the Axis's head, so it comes home and surrenders at the second midnight after
  any load of those saves. That need not be the leader the build before gave such a save, which kept the history's
  seats through a load, so a recording begun from one there can part here. Nothing mends an old save; a load from one is
  no evidence of the rule.
- **The state hash holds a country's faction, not the faction's order**: a change of a faction's leader
  alone - an exile's, one put at the front - moves no part of `CStateHash`, so a replay's and a recording's hash checks
  do not see it; only the reload check, which sets each faction's members in their order beside the other game's, does.
  Adding the order to the hash would break the hash checks of every recording made before, and was decided against.
- **At the top speed in the window, the game's course hangs on the frames**: whether the orders an hour
  posts are drained in a turn of their own beside the frames or with the next hours (`performance.md`, section 17)
  depends on when a frame comes, so two runs of one save at the top speed need not play the same game. Being looked
  into separately; nothing of it is established yet.
- **The enhanced mode's choice `stranded_land_blocks`: land in no area that no army can reach** (a contributor's; `war.md`,
  section 11; `enhanced.md`): land in no area cut off from its side's areas is one block, taken whole by the enemy
  around it whose land is anchored to its side's areas - between two or more, the one holding the most - at the
  original's weekly hour for the AI agents' areas, the original's own rule every hour; which ends BlackICE's Ghat.
  Built on its branch for every game, then as a fix, and made a mod's choice on the user's word, before
  it landed: off unless a mod names it under `with`, so a game that is not enhanced, and an enhanced one whose mod
  does not name it, is main's. **To watch**, where a mod names it: it also hands over a holder's own hinterland once the front cuts
  it off - nine Soviet provinces by the White Sea to Finland at the week's hour of BlackICE's 1944 save of that game -
  and a country with no real area at all, at war with a neighbour whose land beside it is anchored, would lose its land
  within a week. Still kept where it is for good, as in the original: one enemy beside a neutral holding the first
  neighbour - left so on its contributor's word - and, found in the review, a lone province with a
  neutral's ground in an area beside it, which is never looked at of itself; and an enemy's province in an area of
  one province is no anchor (`war.md`, section 11, *What looks wrong in the choice's rule*). Neither is mended; each
  is a few lines in `CStrandedLand` if wanted. **Played over a whole game** on 2026-12-15 by its contributor, while it
  was every game's: BlackICE headless from 1936.1.1 to 1960.1.2, 0 Lua errors, no stall, every year written; the
  hand-overs it made were not looked at one by one. **BlackICE does not name it yet**: its
  `common/openhoi_enhanced.txt` wants the name under `with` and a line among its comments, its localisation the text
  `OPENHOI_CHOICE_STRANDED_LAND_BLOCKS` for the Rule Choices page, and its validator's schema the name - the mod's
  repository, not this one, and the mod's to decide.
- **How a production line was priced** (`productionscreen.md`, section 8): an enhanced game's queue tooltip,
  for every kind of line. Seen by scripted hovers on a ship's, a convoy's and a building's; a division of several
  brigades and a brigade's change of type are tested and not yet looked at on screen.
- **A map video's estimate by samples** (`video.md`, sections 1, 7 and 8): it runs 5% to 9% under the
  film made, so Discord is offered from nine tenths of the limit; the reason - the windows' P frames after a forced
  key frame, or x264's look-ahead on short films - is not established. Sampling takes some 14 s on BlackICE's Poland
  and 28 s for Quality, most of it the off-screen picture made again for each of the eight windows; one picture for
  all would cut it. Discord's ladder threshold (0.035 bits a pixel) was looked at on Poland only, and no whole war was
  made with it - its two passes over some 15,000 frames are bounded at a tenth of a second a frame.
- **Quitting** (`ingamemenu.md`, section 7): the termination signal now quits as the window's close does;
  it froze the client before. A tool or an agent that stops a game should still prefer closing its window. Windows'
  own ways of ending a program - a logout, the task manager's End task - were not tried.
- **The hour on a great war's save** (2026-12-10; `performance.md`, section 15): with the unit AI's and the fleets'
  repeated work kept, BlackICE's 1960 save plays 8.6 s a game day headless, 7.0 s with section 18's (the officers'
  count once a pass, a province made alone keeping its making, a cheaper supply network). What is left by the trace:
  the supply network still made whole as provinces change hands - 3.9 ms a making and 1.5 ms carrying the AI's areas
  over, so the peace's midnight is still 2.7 s, a making for each province given back; an incremental network that
  keeps a whole making's orders is the lever (`supply.md`, section 2) - **now a making takes again what
  its last one worked out where nothing it read has moved** (`performance.md`, section 30; a country's areas, a
  group's depot scored whole, a depot's distances, what is built); **left of it**: the AI's areas carried over
  (`CAreaRemap`, each theatre's areas and harbours gathered anew - about a third of a hand-back on the peace's save),
  an area's neighbours, the holders' lists, and a split or merge of one area, rejected for its order - what countries know rebuilt whole each hour
  the map moves (a tenth, its radar step most of it), and the hour's wait for the slowest country's unit-AI pass. Air interception's `MayStandIn` of every watched
  province is a seventh of the movement and reads provinces that change hands inside the step - not kept.
  **2026-12-13** (`performance.md`, section 22): who is at war with whom read from a table of the wars' sides, where
  every idle unit at war asked it of every unit in its province by walking every war - the 1960 save 5.2 s a game day
  to 4.2, the movement 82 ms an hour to 37; and the battle look's tests that could not change its answer skipped
  (a holder that is no enemy, an answer remembered through a walk, a closure per ask) - 3.75 s, the movement 19 ms;
  and less allocated (a province's units by value, buildings by key, trade routes by pair) - 3.4 s, 922 MB a day to
  637, the tech minister 13 ms an hour to 6.
  **Now** (`performance.md`, section 25) the units' regains of organisation run side by side, and an
  ordinary hour's record look and the production and tech ministers' scripts beside the unit pass. **Left of the
  parallel lens's list**: the midnight's pure parts side by side and applied in order (attrition, upgrade targets),
  the longest country's unit-AI pass split, the intelligence rebuild side by side (it slowed per thread, unexplained);
  and the ministers beside the unit pass not used while a game is recorded, its four steps then kept one by one.
  The tech minister's `CanResearch` kept over its run since 2026-12-13 (`performance.md`, section 29): the hours 6 and 7
  of a 1960 day, 300 to 500 ms by the growth lens, were about 100 ms a day by then, and the minister's run is now mostly
  the script's own Lua; a scope made once for an `any_owned_province` walk was tried and left (0.4 ms).
- **A paused frame is now mostly the engine's drawing** (2026-12-10; `performance.md`, section 14): on BlackICE's 1960
  save 2.1 to 4.1 ms of a frame of 2.5 to 4.4, the whole world's far view the dearest, and the counters 7,500 draw
  calls in the opening view - a canvas item and a material each for a counter's plate, pointer and figures. Batching
  them, the shader's per-counter uniforms made instance data, is not done. **One frame of a change is still long**,
  as it was: a map mode chosen 40 to 55 ms (the first 250 to 330), the production screen opened 170 ms, the Wiki shut
  550 ms, the first frame with the pointer over the map after a load 550 ms - the last three not looked into. Measured
  on Linux alone.
- **A box of many units is still one frame of 40 to 65 ms** (2026-12-10; `performance.md`, section 19), where it was
  half a second: the multi-unit panel's rows in view made, about 1 ms each and up to 4 where a leader's portrait is
  read the first time, and every row made again at any change of the selection - a Shift and a click adding a stack
  remakes the 22 in view. Keeping the rows of the units still selected would end that; not done, as a row's name and
  lent mark are read as it is made. Measured on Linux alone.
- **The memory a load leaves is given back, measured on Linux alone** (2026-12-10; `performance.md`, section 12). The
  collection is .NET's own and the same on Windows, but no Windows figure was taken. ~~**Half the full collections in
  play hold the frame for about 0.6 s**~~ - found and mended (`performance.md`, section 18): a large
  allocation of the frame's thread waits for a background full collection, and the map's recolouring made 10.8 MB of
  them every hour; with the buffers kept, none of the full collections in 240 s held a frame.
- ~~**The frame after a day is still 90 to 200 ms on BlackICE's 1960 save**~~ (2026-12-10; `performance.md`, section
  18) - found later to be `--hash`'s own hash, worked out in `Collect` on the frame's thread; worked out after the
  hours now (section 24). **The autosave no longer stands the window still** (section 23), but still holds the game 2.5
  to 3.4 s on that save while its text is made - on the 1944 save 1.5 s of 2.5 the record's year blocks, the largest
  deflated alone while the others are done - and allocates about 1 GB there: each block's
  packing could keep its bytes for a year that no longer changes, or deflate as it writes; not done, as the bytes of a
  deflate written in other pieces were not checked to be the same. **The threshold of 2 MB is not taken by the
  editor's binary without `DOTNET_GCLOHThreshold`** - set in every VS Code launch, said at the start of the log where
  missing; the buffers carry the fix without it. An export's was checked on Linux alone, by a headless start.
- **A save of a game without the fix `oob_block_numbers` keeps units that share a number** - a normal game's, and
  an enhanced one's from before 2026-12-10: BlackICE's games, the copies of a `load_oob`
  file's `unit_deployment`, twenty "2nd CAG"s a number (`units.md`, "A file of units as a game runs";
  `docs/compatibility.md`, entry 50) - and loads with them: a command naming one finds the first, and the record goes
  on telling the copies as one unit, hour after hour. Giving the copies numbers of their own on a load would mend the
  game from then on, not the record's rows already written; not done.
- **Compressed saves are on by default in an enhanced game alone, and only a mod's interface files give the box that
  sets them** (the default the user's;
  `mechanics/savegame.md`, section 30; `docs/compatibility.md`, entry 49). The base game declares no
  `openhoi_game_options`, so its player has compressed saves only by writing `compress_saves = yes` into
  `openhoi_settings.txt`. **Not tried in the client since the default changed**: the box in an enhanced game with no
  key, ticked and left alone, writing none. **BlackICE does not declare the box yet**: its `interface/openhoi/gameoptions.gui` wants
  `openhoi_compress_saves_checkbox` and `openhoi_compress_saves_label` under the port's row, and its
  `localisation/openhoi/options.csv` `OPENHOI_OPT_COMPRESS_SAVES` and `OPENHOI_OPT_COMPRESS_SAVES_TIP`. Not tried in
  the client: a compressed BlackICE save loaded there, and a host's lobby sending a compressed save to another machine.
- **The fixes `land_cold_from_threshold` and `land_heat_by_degrees` are built and not watched in play**
  (branch `weather-temperature`; `enhanced.md`, *What is built*; `mechanics/landcombat.md`, section 4), from a
  friend's BlackICE tests. Tested on their figures and by the hashes, not seen in the client. **BlackICE's defines are
  tuned to the original's arithmetic and the mod does not go without either fix**: its -5 and 0.6 gave 30% at -5
  degrees and give nought there now, 15% at -10; its heat of 0.05 above 35 gave 5% and gives a quarter of a hundredth
  a degree. The figures are the mod's to set again, or its `common/openhoi_enhanced.txt` to go without the two.
- **The choice `garrisons_by_sea` is corrected and not watched in play** (branch `garrison-loop`;
  `enhanced.md`, *What is built*; `mechanics/moving.md`, section 7.2), after a tester's BlackICE game showed a division
  crossing the Pacific nine times: measured with the savegame tool's `load` and `voyages=` on three BlackICE saves, both
  arms, and by the hashes, not seen in the client. **Left of it, each found in those runs**:
  - ~~nearly every garrison it ships across BlackICE's North Pacific lands at a fifth of its strength or less, and
    this is every game's, the fix or none~~ - **mended the same day, for every game** (`upkeep.md`, section 3a): the
    mod's `north_pacific` terrain has attrition 500 and troops aboard here took the sea's figure, a sixth of their men
    a day. The user's word that the original does no such thing sent the routine to be read again: a sea has no owner,
    the original asks its null country whether the brigade's country is a friend, and it is one of every country with
    no overlord - so a passenger takes nothing, and a puppet's the whole. The base game's own saves measure it, France's
    Division de Tonkin aboard across the midnight of 7 January 1936: ours 29.973 against the save's 29.982 before, the
    save's since;
  - **at peace a theatre with no front wants a division on every hold province it controls**, so the fix sends the
    United States' Pacific theatre's divisions to Alaska, Hawaii, Midway, Wake and the Aleutians one each and leaves
    the West Coast three - the split's own count, which the original cannot act on across water. Put to the user
    as "arguable" beside the rule below, and left as it is by his choice of that rule alone;
  - ~~a division the invasion planner holds is nobody's meanwhile - a day to three, marine divisions mostly - so its
    block counts short and may mark another by sea, dropped again when the first comes back~~ - **mended on the
    user's word the same evening** (branch `garrison-borrowed`; `moving.md`, section 7.2): in the user's game of
    November 1941 the planner takes divisions about a hundred times in a hundred days, and the 10th Marine Division
    was marked for the block of 5933 on five days of January and let go each next noon. Followed with a probe, the
    one missing each time was itself bound there by sea and held by the planner - and for the hours between 07:00,
    when the planner lets it go, and the day's sorting of the agent's lists, in nobody's count at all. A marked
    garrison under the agent's headquarters that the count leaves out and that has not gone now counts for its block
    where the fix asks whether to ship one in: no mark by sea in that run where 31. **Seen beside it and left**: the
    garrisons of that island, given their targets on 12 November, are not aboard two months later - the 1st Marine
    Division at 10664 and the 24th at 10669, the planner taking the first again and again; and the save's Hilo
    Garrison, a garrison brigade's division standing in its own block, holds a target on another island from the
    earlier build and counts there, never shipped;
  - **the split's garrison count is of the committed alone**, and a garrison leaves the commitment as it waits for a
    transport or boards, so the last target falls off the list for as long as it is on its way and its block's want
    moves by one;
  - **one division is given a target by one theatre's sealift and let go by another's as outside its theatre, day
    after day** - in the friend's save's six weeks 361 times without the fix, 316 with it as first built and 472 as
    corrected: the original's two rules on a unit standing in one theatre and commanded from another, a garrison of
    Portsmouth's or Kuwait's among them, not looked into;
  - **a garrison standing in a block that has lost every target keeps its mark**, as the original's, and under the fix
    the sealift's fill does not take it; ~~and the surplus of a block goes to the theatre's largest block, whatever
    it was put there for - in the user's game of November 1941 five of Honolulu's seven divisions sail for Alaska on
    19 December, as the first build sent Midway's~~ - **mended on the user's word the same day** ("B, build it"): the
    garrisons beyond a theatre's targets are brought to its largest block by sea only at home, where the theatre
    holds the capital and the block is the capital's (`moving.md`, section 7.2). A save of an earlier build still
    holds the targets that build gave: the first split after its load no longer marks those, and the sealift
    releases them as surplus - unless they are aboard already, when they land where they were bound.

- **The fix `building_effect_floor` floors the effect alone** (`effects.md`, section 5): a building a
  save holds below nought - a game in which BlackICE's bomb events of 12 to 15 December fell - stays there until an
  effect touches it; lifting them at a load, or wherever a level is set, was not asked for. Not watched in play: tested
  on the rule, and BlackICE's bomb events not run with it.
- **A province whose infrastructure falls in play leaves its area here and not in the original**
  (`supply.md`, section 2, *Ours*; `reversing/findings/FINDINGS-extrainfra.md`, section 3): the original takes a
  province out of its area only when it changes hands or a game is entered, so a capital bombed down to no
  infrastructure stays in its area until the next load, where ours drops it at the network's next making. Neither
  decided nor built; an enemy's capital in no area hands the AI no war industry (`moving.md`, section 12, step 4a), and
  some sixty places ask the capital's area - the next entry.
- **A capital in no supply area: the issue, and two ways to mend it. Parked on the user's word, to be
  looked at again after the next BlackICE release.** Nothing of it is built.
  - **The issue.** A province is in a supply area only with more than one level of infrastructure built (`supply.md`,
    section 2). A country's **acting capital** that falls to one level or none is in no area, and about sixty places
    in the simulation ask for "the area of the acting capital" and get none (`grep "AreaOf(.*ActingCapital"` under
    `lib/`). Read through, for the country itself: its supplies and fuel are not shared out to its home factories
    (`CSupplyMaking`), its core home IC counts as nothing (`CIndustrialCapacity`), no province is "home" for its
    resources (`CResources.IsHome`), its AI's strategies are not made (`CAiStrategies.Make`); and for its enemies:
    no agent is handed its war industry, so nobody bombs it, by strategic bombing or a nuke (`CSeaTargets.WarIndustry`;
    `moving.md`, section 12, step 4a), and its air bases are left off the enemy's list (`CAirBaseLists`). The same
    question is asked by trade, lend-lease, the convoys, tribute, the invasion planner, the sealift and more - **not
    read through**, each would have to be before anything is claimed of it. And the province itself: no land unit
    may stand in land in no area (`movement.md`, section 3), so no army can take the capital, and it changes hands only
    by the hourly rule for land in no area, with no fight (`war.md`, section 11).
  - **How it came up.** BlackICE's atomic bomb events (18050 to 18055, `events/Manhattan_project.txt`) took twenty
    levels off every building of the province from 2026-12-12, `infra` among them; a building effect has no floor
    (`effects.md`, section 5), so Tokyo went to ten below nought. In a BlackICE game of the AI's the USA's bombs on
    Japan stopped with that one. A contributor's PR #22 (the fix `ai_industry_capital_cut_off`: the war industry
    handed out from the holder's areas beside a cut-off capital) mends the bombing alone; reviewed and
    **not taken** - sound, but one of the sixty.
  - **What was done instead.** BlackICE's six events no longer touch `infra` and `extra_infra` (its
    `a89ebb915`), so its bomb no longer cuts a capital off; and the enhanced fix `building_effect_floor` keeps an
    effect from leaving a level below nought (`enhanced.md`). **Neither mends the issue**: nought is not above one
    level, a save in which a bomb of 12 to 15 December fell keeps its capital below nought, and any other effect that
    takes a capital's infrastructure to one level does the same - BlackICE has some eighty lines taking one to three
    levels of `infra` off a province.
  - **The original is not the same in play.** It takes a province out of its area only when it changes hands or as a
    game is entered, so there the capital stays in its area until the next load and then is out for good; ours is out
    at the network's next making (the entry above). Whatever is built should say which of the two it follows.
  - **Way one: the capital counts, whatever its infrastructure** (the one proposed). The network's test of whether
    a province can be in an area - two copies in `CSupplyNetworks`, the builder's and the one-off walk's - also takes
    a province that is the acting capital of the country holding it. The network is then the one from before the
    bomb, the pieces the capital had split joined again by the real walk; all sixty places are answered with no
    change to any of them; the capital can be marched into and fought over again; and the game holds, saves and
    sends nothing new, the network being made from the state. **To check first**: supply through a province of no
    infrastructure - the throughput and the depot's worth have never been asked about one inside an area, and may
    want a floor; that every move of an acting capital has the network made again, a government going back to its
    original capital among them; and that an exile's seat in its faction leader's capital does not count for the
    exile. It changes more than the AI - land units may enter the capital again - which its entry in
    `enhanced.md` would have to say.
  - **Way two: the government moves out of a capital in no area** (the user's question). `CActingCapital.Update`
    already moves a lost seat to the best province the country holds that is in an area - victory points and IC,
    times the provinces of its area, three times on the seat's continent (`war.md`, section 14); a seat held but in no
    area would be treated as lost, and the rule that takes the government back to its original capital would ask the
    same, or the two undo each other every hour. Less code, the original's own mechanism, a key the original's save
    has, and the declared capital - `capital`, `is_capital`, the surrender - untouched. **What rules it out as it
    stands: the stockpile is the pool of the province the government sits in, and a seat that moves leaves it where
    it was** (`stockpile.md`: the Netherlands' goods lie in Amsterdam with the government in Batavia), so a bomb on
    the capital would strand the country's whole stockpile there until the government goes back - worse than the
    fault - unless a second rule of ours carries the pool there and back. It also leaves the bombed province in no
    area, so no army can enter it, and new units, the Lua and the convoys follow the new seat.
  - **Leaning**: way one. Way two if the government should be seen to move after a bomb, and then the stockpile is
    decided first. Either would be a fix of the enhanced mode, and PR #22's four tests (`WarIndustryTests`) and its
    control - a BlackICE save of 1 July 1946, the contributor's - are what to set it beside.
- **The effects of the enhanced mode's own are built**
  (`mechanics/effects.md`, section 10): tested, recorded and played back across
  loads, and tried in an export with a small mod: an option's tooltip, its answer, and the event it ordered twelve days
  later. Not seen on screen: a line at a fixed price and an upgrade's in the build queue. BlackICE uses `if`, the sums with variables and `set_technology`. **Known gaps**:
  a unit or a brigade a player has renamed is not found by its name, decided so; a law `change_law` puts in force against its own `allow` can be taken back by the diplomacy step.
- **The conditions, decisions and modifiers of the enhanced mode's own are built**
  (`mechanics/triggers.md`, section 9; `events.md`, sections 8.1 and 9.1;
  `modifiers.md`, section 5.1): tested, recorded and played back across loads, and tried in an export with a small mod: a row for each target, its tooltips,
  one taken, and the modifier in the Strategic Effects window. BlackICE uses scaling
  modifiers, decisions against a country and `on_unit_lost`.
- **The fix `bombers_settle` is built and not watched in play** (branch `french-air`; `enhanced.md`,
  *What is built*; `mechanics/agents.md`, section 10.3), for French planes the user saw changing bases every day while
  rebels held land in France: measured with the savegame tool's `rebels` trial, headless BlackICE and the July 1941
  save, both arms, and by the hashes, not seen in the client. **Left of it**: the look-ahead can hold a move back a day
  (Germany's 26th Air wing in July 1941), and a plan's want changing overnight can still send a unit there and back
  once; and the transport groups' daily turn-about between the capital's pull and the gain, the original's and not
  mended (`enhanced.md`, *AI*).
- **The fix `recall_spares_shipped` is built and not watched in play** (branch `marchswitch`;
  `enhanced.md`, *What is built*; `mechanics/moving.md`, section 13), for the American divisions the user saw standing
  at Stoke for months in a BlackICE game watched as Ireland: measured on that save with the savegame tool's `load`, both
  arms, and by the hashes, not seen in the client. ~~Found beside it, ours and not built: the recall's rule for a
  trespasser holding a sealift target~~ - built with it, for every game. **Left of it**: the sealift's embark port for
  troops inland is the first port in the area's own order - Sunderland, for divisions at Stoke bound for Alaska - which
  is the original's and costs them seventeen days' march; a theatre whose share of the transports rounds to none
  (the Eastern Defense Command's three divisions at Liverpool) waits on the theatre that has them; and a unit at sea
  at war is let go of its target, the original's rule (`moving.md`, section 15).

- **A game reported slower than the original on another machine, 6 December 2026** - a tester's, with BlackICE, "even
  at the start date", where on the user's own machine this engine is slightly the faster of the two. **A cause
  found the same day, and not yet confirmed on that tester's machine: every export had its libraries built without
  optimisation**, the simulation at about two thirds of its speed - in the base game 98 and 108 days a minute at the
  top speed against the original's 118, and 172 once optimised; under BlackICE 41 against 63
  (`docs/performance.md`, section 2; the fix is a rule in `Directory.Build.targets`). **Next: a new export to the
  tester, and the tester's word.** If it is still slow there, nothing in `openhoi3.log` says what that machine is
  or how fast the game ran on it: the mod's Engine Profiler page (`modwindows.md`, section 6.5) and `--perf=` are
  what there is to ask for. What would matter of the machine: the graphics adapter and what draws (an integrated
  one, or a fall back from `forward_plus`), and the processors' count - the unit AI, the trading and the weather
  run side by side, as the original's unit AI does. **The original under BlackICE**, which is the pair the tester set
  side by side, was measured on the user's machine on 16 December 2026: a new game 45 days a minute to this engine's 87
  (`docs/performance.md`, section 31). Not measured: the two under BlackICE late in the war.
- **Chinese text, what is left** (`interface.md`, section 6, *Text of another character set*;
  `localisation.md`, section 4; `savegame.md`, section 28; the project's issue 8). **The game holds bytes and the
  drawing reads characters**, at the user's word, after two ways that carried characters into the game's
  state: nothing of the simulation, the save, the Lua or the network knows of Chinese. Seen over BlackICE 12.0.3,
  the mod the translation is of - menu, lobby, a game as Germany, production, politics, an event, a tooltip, the log,
  a save loaded - which is also where a Chinese font's own advances came from (`interface.md`, section 6) and the
  Replace button's word (`politics.md`, section 11). **BlackICE 12.0.3 itself gives 16 errors of the Lua** with or
  without the translation: its `autoexec.lua` ends at `gui-utility.lua`, which asks for the mod's own `wx` library,
  and the ministers' scripts miss what came after - not looked into, the mod being an old version of the one played
  here. **Where to look if a text comes out wrong**: a screen that takes a text apart before a font has it and was
  not taught to read it first (`interface.md`, section 6, has the list of those that were) breaks its lines by
  bytes; and the interface's own text code cuts texts by position in about 160 places, none met cutting a Chinese
  one - though the outliner's names, cut to 18 bytes and three dots (`COutlinerText`), can split a pair, which a
  review found by reading and no screen has shown. **Not built**: typing Chinese (built with the system's input method and taken out again, never tried with
  one; a patch of it kept by the session that did it and not in the repository); the loading screen's text, whose
  typeface is its own (the Wiki, a mod's ImGui windows and the AI debugger, on issue 10 - what a
  player types into a mod page's input box there not looked at; the reporter's own article over BlackICE 16.0 RC5 is
  written in UTF-8, which a mod's own Lua now is unless it says `lua_encoding = "game"`, so it is drawn as written);
  any character set but GB2312; a typeface
  apiece for the Chinese ones a translation names; a table saved as UTF-8, which shows as accented letters as in the
  original. **Not seen**: a save of the reporter's patched original loaded here, which is the same bytes and
  should show its names. **Not read**: how a patched original pairs its bytes
  and where it breaks a line - the reporter can say whether a text reads otherwise there. The two fonts the
  translation names for the map, `Arial30chi` and `Arial45chi`, are in no file of it; the base game's `kart_font`
  stands in.
- **The Statistics' pies, what is left** (`statistics.md`, sections 1 and 4): **what a brigade's
  reinforcement needs** is the reinforcement pass's own price, the original's a routine only its ledger calls that was
  not read through (`reversing/findings/FINDINGS-ledgerpies.md`, section 6) - a game with brigades under strength set
  beside the original's fourth pie would say whether the two agree; **whether a slice has a tooltip** was not read;
  and **the map held still under the screen was not seen in a run** - a scripted run has the edges off and its key
  presses moved the map with and without the change, so it wants a look by hand: the pointer at an edge, the arrows
  and the wheel beside the window, with the screen up.
- **The open hour's units come back in another order after a BlackICE load** (reload check): a rebel
  division renamed between hours (unit 18086) stands at another place in the open hour's list of units after the load
  than in the game played straight on. It is the open hour's unit part, kept in the save (`playthrough.md`), not the
  new tables; the order it is written and read in wants finding.
- **A promotion while paused is lost over a save and load for a commander not in service** (the same reload check's
  diff: `Leaders[Id=1].Rank: 1 / 0`). The game's save of leaders, not the record: where the rank of a leader with no
  command goes between writing and reading is not yet found.
- **A late game's lag, older than the Wiki, left for a pull request of its own** (measured 4 December 2026 on BlackICE's
  1950 save as Germany: 7,384 divisions, 2,887 headquarters, 1,158 fleets, 1,872 air units, 50,700 brigades, ships and
  wings; a heap of 5.2 GB after loading. The Wiki's own share, ImGui's staging arrays and the charts, was fixed the same
  day: `wiki.md`, section 5, *What the open window costs a frame*). In order of what a player feels:
  - *Slow hours.* Headless in Release, a day is 6,491 ms: an ordinary hour's median 178 ms, an hour that turns a day
    1,320 ms on average and 1,740 at most. Of the day, `CAlignment.RunDaily` and `CSurrender.RunDaily` take 511 ms,
    **474 of them making "who stands where" again** - it could check, as `CUnitUpkeep`'s checked path does in 1.3 ms a
    run (done since: the table is kept through a removal, `performance.md`, section 26). The first hour
    took 1,151 ms, **918 of them the unit AI's sea targets** (8 ms a run otherwise) - the distances by sea measured a row
    at a time, measured beside the load since (`performance.md`, section 27); then
    the research AI's 526 ms and the foreign AI's 487. Running the countries' unit AI side by side (`enhanced.md`, *AI*) is the large lever. The Debug build doubles the hour (about 400 ms).
  - *Judder from allocation every frame.* Paused, with the Wiki shut, the game allocates 69 to 87 MB a second, and a
    young collection on a heap this size pauses 8 to 18 ms - one every half-second paused, two to six a second
    running. **`CBuildingIcons.At`, 79% of it**: called twice a frame (`CMapView.ChooseCursor` and the tooltip's
    `HoveredBase`), it walks every building on the map, making `CMapBuildings.PicturePrefix + building` for each and
    reading `Visible` through the engine's interop for each - the picture could be found once per building and
    `Visible` read once, the hovered building worked out once a frame or only when the pointer or camera moves.
    **The outliner, about 17%**: `COutliner._Process` gathers every row again each frame (`COutlinerContents.Gather`)
    and updates each, and `CGuiButton.Disabled` has no early return, so each set makes a new `AtlasTexture`
    (`CGuiObject.Frame`) and sets the button's shader. **`CSession.Leaders()`** allocates nothing but hashes some
    13,300 units every frame while `show_unit_names=no`: under 0.3 ms optimised, 0.6 in Debug; it could be worked out
    only when an hour or a command has run.
  - *The large-object heap's fragmentation*: 0.9 to 2.0 GB of a 3.0 to 3.4 GB large-object heap in every run, most
    likely the record's columns doubling as a save is read. Since measured, the columns are cut to their size after a
    save is read and grow by a quarter past 65,536 rows (`CPlaythroughTable.TrimExcess`; the record of BlackICE's 1945
    save 709 MB to 484); whether that ends the fragmentation on the 1950 save is not measured. Now no
    column is one large array: they are chunks of 64 KB, in the client in a file of the game's own
    (`playthrough.md`, section 4.3), so the record makes no large object at all.
  - *Frames of 30 to 146 ms* at the top speed: one of 30 to 60 ms most seconds and one of 125 to 146 every few
    seconds, in both builds. One of 120 ms was the message popup's making (`CMessagePopup._Ready`, 60 ms of it in
    `CGuiTextBox.Relayout` and `Font.GetStringSize`) with `CollectHours` and `ProcessAfterHours`; the rest coincide
    with the hours collected and the day's refresh, which the sampler could not split. A `Stopwatch` round
    `CollectHours`, `ProcessAfterHours`'s day branch and `HoldInterface`, written in the `--perf` line, would.
  - *Quitting hangs*: the live client on this save ignored SIGTERM - its log showing Godot's shutdown error, its .NET
    runtime already gone - and sat at 100% of a core in Godot's native teardown for over two minutes before it was
    killed. `--perf`'s own quit ended clients on the same save without that hang; the teardown after a signal is not
    read.
  - *The clock stops after 48 hours* in every run from this save (3 January 1950, 00:00): a `WESURRENDER` message -
    "$AGRESSOR$ enforced $WARGOAL$ on us", raised when a war goal is enforced on the player's country
    (`war.md`, *A goal enforced*) - and the install's `interface/messagetypes.txt`, TFH's and BlackICE's alike, gives
    that type `pausepopup = yes`, which stops a one-player game's clock as the original's does (`messages.md`,
    section 1). So the stop is the original's rule; whether the original would enforce that goal on that day is not
    checked.
- **A video's regions and colours are the base game's** (`mechanics/video.md`, sections 1 and 3). The
  presets (`CWikiVideoArea`) frame the capitals of base-game tags - a mod's map is followed, its tags are not: a preset
  none of whose countries exists offers no view - and the sides' colours (`CWikiVideoSides`, which the Wiki's maps share)
  are keyed on `axis`, `allies` and `comintern`, a mod's own factions taking spare colours in the order met. Neither the
  game's files nor a mod's say either: an `openhoi` data file a mod could give, read beside its map, would let it name
  its own regions and colour its own factions.
- **A battle's map places an attacker only by where it stood as an engagement began**
  (`mechanics/wiki.md`, section 5a, *Battle*). One that joined later, from land or sea further off, has no counter and no
  arrow - 48 battles of BlackICE's 1960 save have none for that alone, and 33 more in part; the record ties no unit to
  the hour it came in (`battle_unit` keeps no stint's start). An arrow from a drop is drawn from its airfield however
  far, which would widen the close-up to hold it - none on that save. Attackers in the province stand two and a half
  counters east of its defenders, never looked at in the window: whether that keeps two wide stacks apart, and whether
  it lies over a small province's neighbour.
- **The Wiki's indexes grow with the record, but not all of them** (`mechanics/wiki.md`, section 5, *The
  indexes grown with the record*; `performance.md`, section 21). The battles, their titles, the record book, the
  units' and brigades' names, the roads, the provinces taken, the stories' facts, four patterns and the unusual
  battles, the campaigns of settled wars and the search's foldings grow; still made again whole after the record grows:
  the campaigns of a war still fought (the largest step left on a long game with a war going on), the other six story
  patterns, the categories and the fallen, and each war's losses and sides as its page asks; and the titles of a place
  with a battle not yet over are named again whole, its every battle. The first page after the clock ran still takes
  about 1.2 s on BlackICE's 1960 save, the growing itself some 0.6 s of it. The first making of
  them all after a load still costs five or six seconds on BlackICE's 1960 save, once a game. Not warmed: a past day's
  record, which a comparison of two new days still builds twice, about 0.9 s.

- **Which window stands over which is built for the event's window, the popup and the country screens only**
  (`mechanics/events.md`, section 10; `messages.md`, section 4; `countryviews.md`, section 4). The
  original draws every window in the order it was last raised; here the rest of the HUD keeps a fixed order. Two
  places where that shows: a new event's window stands under the offers' icons and the menu, where the original
  has it over the icons until a screen is next opened or shut; and a window a screen has been opened over is under
  the panels afterwards. Not read: where the panels stand among each other, and whether showing one raises it. And a
  panel, or a dialog with no background, opened after a dialog was raised comes up under it (`mechanics/interface.md`, section 3).
- **What is left of the "Phony War"** (BlackICE; `moving.md`, 11.4 and 11.7): the odds, the quiet fronts and
  their limit with its reserve are built, and no battle is fought on the Rhine before the campaign in the west. Not tried by hand: France or Germany played by a person, the line stripped.
- **The storming of the Maginot Line and the Westwall in BlackICE** came of the AI's odds, mended by the fix
  `ai_odds_as_battle` (`moving.md`, 11.4). Whether the original's BlackICE storms them alike was not watched: a run of the
  original over September 1939 in BlackICE, or a save of one, would say.
- **A record begun at a load before 4 December 2026 reads as begun with its game** (`playthrough.md`, section 5): the
  mark `began_at_load` came with the rule to collect statistics gating the record, so such a record's pages still say
  "when the game began" of its first day. Nothing in a save tells the game's own first day; a mark for those could only
  be guessed, and is not. **The lobby's rule window** still says "Collect statistics"; its tooltip says
  that the Wiki goes with them (BlackICE's `localisation/openhoi/windows.csv`). The size a loaded save holds
  of both records could be shown in it as the replay rule's is.
- **A minister's page draws no picture where the galleries draw the empty post** (`wiki.md`, section 4):
  the government's gallery and the politics screen draw `empty_position` for a minister with no portrait or a missing
  file; his own page's infobox draws nothing. Giving it the same is a line in `CWikiMinisterPage.Build`, left for the
  pages' own round.
- **Some of the Wiki's rules are still printed, not behind a "[?]"** (`wiki.md`, section 4, *Notes and
  hints*): the paper's *How the news is chosen*, a whole section of rule (the siege's *How a siege is counted* went
  with its page). Not done either: a hint on
  one column's heading for the long legends ("Inflicted: …"), one shared hint or help page for "a point of a brigade's
  strength is a hundred men", said in some twenty hints, and a `hint` field for a mod's Lua article.
- **The Wiki credits a unit's whole service to its last owner** (`wiki.md`, *Not established*): a division
  lent, given or captured is told outside its battles' own rows as its last owner's - its page's lead, the record book's
  boards, a country's records (the Records of 1936 list Italian divisions given to Ethiopia under Ethiopia). The record
  has what an exact telling needs, `unit_owner` and `battle_unit.owner`; the record book keeps one row a unit, so
  crediting each owner its part means splitting every unit's bouts by owner across the boards, the country records, the
  rivalries and the unit page. To be taken up on its own.
- **A war's "Peace of X" is named after the gainer's capital now**: the record keeps capitals moved
  (`capital_moved`, `playthrough.md`, section 3), so the name could take the capital at the war's end, as a
  battle's Fall counts a capital as the battle began (`CWikiCapitals`). Left while a war's end and its peace terms are
  added to the record beside it; a name, judged by today's capitals as the battles' names are.
- **A war whose battles went to another says which war, not how many** (`wiki.md`, section 4):
  `CWikiRecord.WarsTakingBattles` names the earlier wars that overlapped it, side against side; the record keeps only
  each battle's chosen war, not the others it could have gone to, so a count would have to be worked out again from
  the sides at each battle's hour.
- **A pocket's trapped counters are drawn in the trapped country's colour** (`wiki.md`, section 5a) though
  they may be of several owners. (The caption's sentence about the counters went: it counts the divisions
  drawn and their men.)
- **A pocket's lead and its map's caption give men of different days** (`wiki.md`, section 5a): the lead
  the record's count as it formed (5,576 at Yangyuan), the caption the stacks' figures at the month's turn (5,701 as of
  1 August 1937) - both true, and the map's hint says why; a reader may still stumble on the two.
- **The largest battles' pages are still some 300 ms to make** (2026-12-06, `wiki.md`, section 7): BlackICE's 1952
  battle 111221, of 1,000 engagements, with its map now 6 ms - the rest, its lists, opposing forces and trivia, not
  profiled.
- **An arrow from the south ends under the defenders' label on a battle's map** (`wiki.md`, section 5a):
  the label hangs under the stack and the arrow's head stops 0.75 counter from its middle. `CWikiMapShapes.Arrow` is
  shared with the other maps and was left as it is.
- **The strip frames of roles alone are no longer built by any page** (`wiki.md`, section 5a): every
  strip is a scene's since the map modes went to two, but `CWikiMapFrame.Roles` and `Controllers`,
  `CWikiMapPainter.Layers(frame)`, the window's fallback and the pocket tests still carry them. To be taken out in a
  tidy.
- **A ship sunk out of battle from a fleet that survives is told "left service"** (`wiki.md`, section 4,
  *Ship*): a nuclear strike on a port (`CNukeMission`, `CNavalLosses.SettleOutOfBattle`) sinks ships with no battle and
  no sinker, and their fleet does not leave the game, so `CWikiRecord.ShipEnd` cannot tell them from a ship an event's
  `remove_brigade` took; such ships are on no list of shipwrecks. A column for the cause on `ship_sunk` (0 in old saves),
  or the hour's `losses` row of cause `Nuke`, would settle it - not added.
- **Ships lost in a battle are named on its page alone**: the war page's naval rivalry line ("fought N
  times; A lost x ships") and a wing's or a fleet's battle table's enemy losses (`CWikiUnitPage.EnemyLosses`) count
  them; a table cell is no place for names. A fleet's Ships table gives a ship gone with the fleet (annexed) a bare
  date in "Left" where its reason could be said.
- **A unit's battles are counted in their province's owner's land** (`wiki.md`, section 4, *Unit*):
  occupied land is its owner's. Regions (`map/region.txt`) were the other choice, left: a province may be in several.
- **A commander's career list is not capped**: BlackICE's 1952 commander 6547 has 42 items.
- **The "For other uses" hatnote may be a few days late** (`wiki.md`, section 4, *Hatnotes*): while the clock runs a
  page asks the shared names as last made (the window's warming, a search, a disambiguation page), so a name shared in
  the last days may lack it until then. It never gives a wrong one.
- **The window's Contents box lists sections alone**: a province's Owners, Units and Airfield, now
  subheadings of its History, are not in it.
- **The map's region levels are the Wiki's reading** (`wiki.md`, section 4, *Province*): a mod whose
  smallest region is wide - one region a province, `central_asia_region` - shows it as Region, never as State.
- **Campaigns are cut by place and a year, not by events** (`wiki.md`, section 2): a long front is cut a
  year from each campaign's opening, so BlackICE's Soviet campaigns open about every 23 June, where an encyclopedia
  ends Barbarossa at the counter-offensive; a stalemate at one spot gives small pieces of overlapping years ("Italian
  campaign (1947–1949)" beside "(1948–1949)"). A civil war's two lands are joined by the cores as they stand, so the
  base game's Spanish campaigns, one after its war on the 1942 save, would be two while it is fought - each side's
  capital its own core alone in the history files; not checked on a save of 1938. Two fronts that meet stay two
  campaigns until one closes.
- **A sea with no region of its own gets a name that wanders** (`wiki.md`, section 2, *Campaigns at sea*):
  neither game's `region.txt` has a North Sea, a South China Sea or a Malacca Strait, so a campaign there is named by
  its coasts or its zone fought over most, and the same sea reads "off Denmark and the Netherlands", "in the Devils
  Hole" and "off the Netherlands and the United Kingdom" in successive years; BlackICE's South China Sea of 1939–1940 is
  "in the Kagoshima Bay", the zone of most. A mod names a sea by adding a region of it. Air battles over land (kinds 2-4)
  join no campaign: not built. A campaign on land's map draws its land alone, not its battles at sea.
- **A campaign's result by the ground is a sharp line** (`wiki.md`, section 4, *Campaign*, *Its result*):
  a side wins with a net take of a quarter of the provinces its battles were fought in, so on BlackICE's 1952 save 26%
  is a victory and 24.5% inconclusive, nothing graded between; the provinces counted are its battles', not all the land
  that changed hands about it, so a front that rolled forward with few battles counts little. No "Territorial changes"
  row for the same reason.
- **A campaign's opening map writes one side's figure only** (`wiki.md`, section 5a): on that save its
  "As it opened" (21 March 1942, counted on 1 April) writes 352,542; the USA's side's 431,125 is counted but its label
  was not placed. Not looked into.
- **The theatres' plans are not in the record, and are the next to be**: each theatre's land, air and
  naval stance and its objectives - province and priority - written as they change, and the allied objectives asked and
  dropped. They are game state posted by commands where they differ (`agents.md`, section 7.4), so a replay and a load
  give the same rows. With them a campaign's page could say each side's aims ("the USA's Napoli theatre went over to
  the attack, its objectives Bari, Taranto, Foggia") and whether they were taken, and a theatre's or a headquarters'
  page could have a timeline.
- **Text in the Wiki cannot be selected with the mouse** (researched, nothing built): each word is an ImGui
  item of its own and links open on the press, so a drag that starts on a link would open it; selection would be kept
  as find in page keeps its places (`CWikiFind`'s holder, kind and character offset), within one block about two days'
  work, across the whole page some five. The cheap copy commands - "Copy page as text" under *Share*, a table copied
  tab-separated, an infobox as text - were weighed and not wanted.
- **The Wiki window may move when dragged on plain text** (not tried): by ImGui's rule a press on a
  non-interactive item, which a word of running text is, starts moving the window, and the Wiki's has no `NoMove` and
  `ConfigWindowsMoveFromTitleBarOnly` is not set. To be checked with `--click`; selection, if it comes, would have to
  claim that press.
- **An evacuation has no page of the Wiki's** (decided, for later): Wikipedia keeps *Dunkirk evacuation*
  apart from *Battle of Dunkirk*, and the record holds the facts - three divisions or more boarding fleets at one
  province within a week (`unit_carried`), the place passing from its holder within 30 days of the last boarding
  (`province_controller`). The research's probe found 13 such on BlackICE's 1952 save (Cherbourg, 21 divisions, 1-5
  November 1944; Odessa; Siracusa) and none on the base game's 1942 save, but did not check that the taker was an enemy,
  and Kirkenes gave three clusters to merge. A new kind of page - an address, a page, a search kind - once that rule is
  checked on both saves; no battle is retitled for it (`wiki.md`, section 2, *Its name*).
- **A Liberation's title still turns on today's cores** (`wiki.md`, section 2): a battle's form is judged
  as it stood once over, capitals as the record kept them, but the record keeps no cores of the past, so an `add_core`
  years later can make a Liberation of a Capture or the other way. A `province_core` table would settle it.
- **A decision's title with a variable shows it raw on the Wiki**: BlackICE's Manchuria is "annexed by
  the Republic of China through the decision Fall of $COUNTRYNAME$" - `CWikiDecisionPage.Name` gives the localised title
  as it stands, its `$COUNTRYNAME$` unfilled, everywhere the decision is named. What the original fills it with (the
  taker's name, the target's?) is to be read before it is filled.
- **A country restored after losing all its land is told by tests alone** (`wiki.md`, section 4,
  *Country*): neither reference save has one - no country of either lost all its land and came back - so "It was
  restored on ..." and the infobox's "Restored" have been seen only in `WikiCountryLandTests`. A game where one is
  annexed and released again would show them on a real record.
- **The last-joined side is still in two of the record's lists**: `WarMembers` and `CountryWars` carry
  the side each country joined last, which no page reads any more - every side is now read at the hour (`SideSpans`,
  `SideAt`, `SideIn`). The field could be dropped from both in a tidy. `CWikiSettlement.Changes` and
  `CWikiWarPage.Annexations` take a country's first joining to its last leaving, so for one that left and joined again
  the window takes in the gap between; a question of membership, left as it is.
- **The land borders' culling rectangles are a thousand pixels too wide** (`mapdraw.md`, section 7):
  `CMapCulling.AddTile` takes a border vertex's x and z with their corner flags of ±1000 still on, so a tile's land
  borders are drawn wherever the camera is within some thousand pixels - 976 border meshes for a view of 453 by 302
  pixels where 89 tiles of land are drawn. The Wiki's views take the flags off; the game's map does not yet. Taking
  them off there too should cut the near view's draw calls; to be measured and set beside the uncull'd picture as
  `mapdraw.md`, section 6, did.
- **Where the original leaves a headquarters off the ship is not read**: the user, from play, says the
  original never carries a corps or higher - sent into a sea it ends up standing in the sea province, not aboard - while
  the fact base's reading of the boarding test and the load order lets any land unit pass. Here a headquarters boards in
  both games on the user's word (`compatibility.md`, entry 46), so the reading is wanted only to undo that or to say in
  the entry which step it is - the march into a sea, or the putting aboard itself.
- **A headless game played as a country: built** (`mechanics/headless.md`, section 6; `blackice.md`, *A game
  nobody plays*). `player=TAG` or a mod's `common/openhoi_headless.txt` makes the AI play that country in a person's
  place, so a mod's set-up by a person's decision is taken; the file lists the set-up too - the
  `decisions` the stand-in takes at the start, in order, and the `answers` to its events - and `setup=FILE` reads one
  from anywhere in its place, `decision=` and `answer=` giving over it. Left: **BlackICE to hold
  `common/openhoi_headless.txt`** - Bolivia in the chair, `Black_ICE`, Normal for 48957 and every follow-up
  (`blackice.md` has the file) - its repository, not this one, and BiceValidator's `openhoi` switch to know the file;
  until then a headless BlackICE game is given that file by `setup=`. **`CCountry.CoreHomeIc` is not saved**: the reload
  check of BlackICE set up, 10 January 1936, has Germany's 243.250 straight on and 251.750 loaded (`savecheck.md`,
  `reload`) - worked out again from the provinces on load, where the game kept its IC day's; not looked into. The
  stand-in moves a base game slightly as a great power (`CStrategyThreats` takes it as a person's); nothing as a minor.
- **A unit's file saying what the unit is to the AI: built, and BlackICE's first types say so**
  (`mechanics/units.md`, sections 10 to 10.2; `enhanced.md`, *Asked for*, which holds the decisions). What is left:
  **BlackICE's own declarations**: its aircraft and its ships are written and committed in the mod, 180 unit files,
  by the user's answers (the mod's `docs/openhoi/README.md`, *What a unit type is to the AI*, lists
  them) - they load with no report and a headless game ran on them; **and the original reads those files as
  before** - tried the same day on the first 87: every type, read out of the running original, holds what its file
  says (`reversing/findings/FINDINGS-unknownkeys.md`, section 4.3). They do nothing for a player until an engine
  with the keys is released and the mod's pinned engine moved to it;
  **its land types are written too**, 1,343 files the same day, committed in the mod: 432 headquarters' own
  brigades counting as `hq_brigade`, 822 marked `openhoi_attachment` - the division staffs, commanders and leaders,
  and the trucks and horses that ride along - and 89 fighting types by what they are; they load with no report and
  a headless game ran on them. Left as they are, on the user's word: thirteen Italian divisions of a staff's group
  and a brigade's width, "probably leftovers"; and the support brigades, which stay "any other" as the original's
  own do. **Nothing of this has been seen in play**: what the AI does with
  a BlackICE division rated without its staff, or with a named corps taken for a headquarters, is untried; **a
  production script that reads
  `CAI:GetTheatreSubUnitNeedCounts()`**, without which the chains decide the theatres screen's rows and the air
  units' theatres and no building - BlackICE's is to read it and share each kind's need over its own types itself
  (the user), **and for a country the AI runs it will find aircraft alone there**, the original working
  out brigades and ships for a played country's theatres only: giving the AI's countries the full planner is put off,
  "we will not do that now" (`enhanced.md`, *AI*); the smaller figures by type, which have no key; and "the best the
  country can build" in place of one standing type for the measures, kept in mind. **Not tried**: the played country's wants
  (`CPlayedForceWants`) in a running game since their rewrite onto the chains - the tests cover them and a headless
  run, nobody playing, does not reach them. The tool's trials (`CAirborneTrial`) still make the base game's units by
  key, being trials on the base game.
- **Linux: what is not done** (`linux.md`, sections 6 and 8): whether releases carry a Linux engine and
  launcher, and how a mod that ships an engine ships one for each system - BlackICE 16's installer fetches Windows builds
  as releases are today - is the project's and those mods' to decide; a game or a replay between a Windows and a Linux
  machine is not tried; `os.execute` runs a script's `cmd` line through `/bin/sh`; macOS and arm64 are not built.
- ~~**The plan arrows are given leads the original does not give them** (found reading the convoy arrows): the
  automation arrow's points are each province's centre and a quarter-leg past the last, with no point added beyond the
  ends (`reversing/findings/FINDINGS-frontline.md`, section 7), so in the original its first and last points only shape
  the curve; `CUnitCounters.DrawPlanArrows` lays them through `CArrowBand.Build`, which adds the unit arrow's two leads,
  so the band runs the whole way to the quarter-leg point. `CArrowBand.Through` is the original's way for them too.~~
  Built on the user's word, branch `convoyarrows`, set beside screenshots of the same two axes before and
  after (`mapunits.md`, section 12).
- ~~**Whether the original's planned path begins with the unit's own province**: `CRouteFinder` leaves
  it out, and the planned path finder is not read.~~ Read: it leaves it out too, by both ways a plan's path
  is made (`reversing/findings/FINDINGS-frontline.md`, section 7) - so an axis whose goal is one or two steps away
  draws no arrow in the original either.
- **A plan's axis is found by `CRouteFinder`, not by the original's two searches** (`mapunits.md`,
  section 12, *Ours*): the click's drops the supply, fuel and relation tests, so an axis into a neutral's land finds a
  way there and none here; the AI's own (`CPlanAxis`) is a land route gated by where the country may walk.
- ~~**A lend-lease convoy is not scrapped when the way stops being by sea**: the original's hourly look
  at each giver scraps the receiver's lend-lease convoy from it where the way is over land or at once, as stopping the
  giving does, and marks the convoys changed (`reversing/findings/FINDINGS-convoyarrows.md`, section 1; the record's
  `CCountry::UpdateLendLeaseRoutes`). `CLendLease.RunHourly` sets the effectiveness to 1000 and keeps the convoy, its
  ships held. Not in `aid.md` either; a change to the simulation, so left for a decision.~~ Built on the
  user's word, branch `convoyarrows`: scrapped over land, at once, and in the hour a refused giving's ending is posted
  (`aid.md`, section 3).
- **The player's theatre sort spares nothing** (`productionscreen.md`, section 5; `oobbrowser.md`, section 3):
  both Theatre Forces buttons, and the player's own gate, call the original's sort with a flag that, under a theatre
  whose headquarters has an agent, passes over a unit whose nearest agent answers a question of its own and whose
  unit is not a theatre's. What that question asks was never read, so `CTheatreSort` has no such test
  (`reversing/findings/FINDINGS-agents.md`, section G).
- **The AI makes and removes empty fleets every hour at a few ports** (found from the Wiki's Random
  article; `agents.md`, section 5.2): `CFleetRegroup` splits a fleet by making a new one (`CCreateUnitCommand`) and
  moving a ship into it (`CTransferSubUnitCommand`), for a damaged ship or one over a fleet's caps; where the move is
  refused - `CSubUnitTransfer.MayTake` false for a ship of a fleet lent by another country (Italy's submarines at
  Stavanger, `lender ITA`), or for a type the mod marks `is_buildable = no` (BlackICE's `convoy_raider` at Ponape, its
  `destroyer`) - the new fleet stays empty, the hourly pass removes it (`CEmptyUnits`), and the next hour the AI tries
  again. On the BlackICE master game's record to 1 January 1944: **99,076 empty fleets**, at 51 (owner, port) places
  hour after hour - Germany's Stavanger 20,794 from 19 December 1940 to 8 June 1943, Bergen 9,594, Japan's Hiroshima
  7,000 - in 29,595 hours, at most 10 in one; Germany 61,639, Japan 16,466, Britain 12,733, Italy 4,650, the United
  States 3,594; 79% of the record's `unit_created`. **The original's regroup checks neither before it makes the fleet**
  (`reversing/findings/FINDINGS-agents.md`, section C.3), so it is the original's fault and kept; a played country with a
  theatre on the AI shows it too, as a fleet of 0 in the outliner. **Mended in an enhanced game** by the fix
  `unbuildable_ships_transfer`; not reviewed in play. The air groups' split asks as little, for a mod's wing that is not buildable
  (BlackICE's aces), and is left. The Wiki leaves such units out of its search and Random
  article (`wiki.md`, section 5); the churn itself, and the record's size it costs, are untouched.
- **France's transport fleet under Beirut by April** (2026-11-29, `agents.md`, section 10.4): with the transports'
  gathering as the original's, the agents check to `Germany1936_04_20_03` puts the *Flotte générale de transport* under
  Beirut HQ, which then keeps a sealift (embark 9826, debark 5299), where the save and the build before have it under
  Strasbourg HQ and Beirut with none - fleets under their theatre 101 of 106 against 103, and Italy's Africa area halved
  in the same run, not shown to be linked. Which of the three rules the listing widened lets it through - the whole
  capability, any order, a fleet with no way not passed over - is not found, nor whether the original's Beirut ever
  lists troops for the sea.
- **The host's rule on other files is not reviewed in play** (`multiplayer.md`, section 15): built and
  tried by two processes and by `--click` in the lobby; a lobby between two machines with the rule turned there,
  its tooltip, and a game of differing files run to a midnight wait. In a game that runs, nothing in the chat says
  that a player was let in with other files - the host's log alone does.
- **The notice `AUTOSAVING` is not reviewed in play** (`loadingscreen.md`, section 6).
- **Five interface fixes of the enhanced mode are built and not reviewed in play** (`enhanced.md`, *What is
  built*): `fresh_screens`, `menu_resumes`, `tooltips_on_screen`, `shown_figures`, `unit_ordinals`. Tested where the
  arm is a function of the library - the tooltip's place, the ordinal, the adjuster's line - and run once in the
  client with no error; none was looked at on screen. With them `air_orders_for_all`: several air units selected are
  offered the missions every one may fly; not tested and not looked at.
- **Three data fixes of the enhanced mode are built and seen in no game** (`enhanced.md`, *What is
  built*): `key_without_equals`, `unit_figure_decimals`, `yield_modifiers`. Each arm is tested; BlackICE's files hold
  none of the faulty lines today and no province yields fuel or money, so no run shows them. The first two are read
  with the files, by the folders' rules: a save of a faithful game loaded under an enhanced folder gets them.
- **The pipeline publishes for Windows and Linux; no tag has been built by its three jobs yet** (`launcher.md`,
  section 7.1; `linux.md`, section 7): `.github/workflows/build.yml` publishes a release for each tag `v<x>` and a
  rolling `latest` from `main`, and BlackICE's test builds take `latest`. Its three jobs - Windows, Linux, and one
  that publishes both as one release - have run for `main`, with `FETCH_FRAKTUR` set, and `latest` holds both
  systems' archives. **The release `v1.0.0` was published before, and its Linux archive was added by hand**: one
  archive, the launcher with its engine, from a run of the tag that fetched no Breitkopf Fraktur - so with neither
  the engine nor the launcher alone, and the Axis names in Liberation Sans. The next tag is the first whose
  release the three jobs make. **And no published Linux build was started on a Linux machine** (`linux.md`,
  section 8).
- **Three things raised from play.** *The player's automatic deployment left its units under no
  headquarters*: the original's placing, for the played country alone, also attaches the unit to the headquarters
  of the province's theatre, which the findings had and the build had left out - built (`ministers.md`, section 6).
  *Effect texts ran together*: not the engine's - BlackICE's tables had lost the line break or the space at the
  end of 91 of the base game's texts in a clean-up of May 2026 (`RANDOM_LIST_EFFECT`, `JOIN_FACTION_EFFECT`, the
  `..._LESS` and `..._MORE` halves of conditions); put back in the mod's working copy. *A faction invite pulling the
  joiner into the wars* is the original's: the join passes the flag for the war sweep (`factions.md`, section 2),
  read again on the listing, and is left as it is unless the user says otherwise.
- **A BlackICE game of 1939 was profiled** (2026-11-26, `performance.md`, section 2): no one step holds it, the
  day having grown as the world did. Built from it: the fix `air_regroup_agrees`, which ends the AI's air groups
  going round (`agents.md`, section 5.3), and the day's base crowding counted only where a fleet or an air group
  asks. **Left for a round of its own**, each with its share of a day there: ~~the organisation pass side by side by
  country~~ (side by side by unit since, `performance.md`, section 25), the officers' count on a change, the foreign minister's walk of every decision, `UnitsInOrder`'s sort,
  and the scripts' objects made anew at each push. Not looked at in play.
- **The window's mode is built and not reviewed in play** (`gameoptions.md`, section 3;
  `compatibility.md`, entry 33): Fullscreen, Windowed and Borderless Window on the Video tab's row that was the
  original's multisampling, in force at Apply and read at the start of an exported game. Tried with `--click` as
  far as Borderless Window; **Fullscreen is not tried**. The start's reading is tried on an export for a window: the
  settings' size makes a framed window of it (`gameoptions.md`, section 3, *The resolution*), and with no mode chosen
  `fullScreen` chooses. **Not tried: a full screen drawing the map at the settings' size** (`compatibility.md`, entry
  54) - neither the stretched picture nor its frame rate has been looked at. The refresh rate is still stored and
  not applied, and the resolution row still offers only the settings' size and the screen's.
- **The interface's scale is built and not reviewed in play** (`gameoptions.md`, section 3;
  `compatibility.md`, entry 37): a slider a mod declares for the Video tab (`openhoi_video_options`), 50% to 150%, in place
  of the original's counters box, which is greyed with a tooltip where none is declared; in force as the slider is let go, put back by Back, kept by Apply as `ui_scale` in `openhoi_settings.txt` and read at every start but a scripted run's
  (`--uiscale=` gives one a scale). The map keeps its ground; only what the interface files declare changes size.
  Tried with `--click` in the base game and BlackICE's working copy at 70%, 75% and 130%; BlackICE's row is
  `interface/openhoi/videooptions.gui`, not yet in a release. Below 100% the front end's
  backdrop, a picture of its own size, no longer covers the screen, and a country screen's haze (`topcolor_*`,
  declared 1920 wide) stops short of the right edge; **a mod lists such elements under `openhoi_unscaled`** and
  they keep their size (`interface.md`, section 9), as BlackICE's `interface/openhoi/unscaled.gui` does - the base
  game has no list and shows both. Of the country screens only diplomacy was looked at off 100%, at 70%.
- **The production figures follow an order at once** (found in play): the top bar's wasted IC, its
  tooltip, the intelligence screen's IC estimate and the wasted IC alert are the original's one sum, the spare IC of
  the shares as they stand, where the bar had a sum of ours over the last day's spending that moved only at midnight
  (`topbar.md`, section 3; `alerts.md`, section 5); and the slider automation's arrow sets the sliders at once, the
  clock stopped or not (`frontend.md`, section 4.4). Tried with `--click` as Germany on a paused new game: a division
  ordered took the bar from 97 to 88 and the production need from 13.98 to 25.57, and Prioritize Production moved all
  five sliders.
- **A country at peace puts a rising down** (`agents.md`, section 8.2, step 7): found in play - "they
  just surround them and wait" - the unit AI's frontier was at war beside a declared war's land alone, where the
  original's asks its whole enemy test, the rebels and a war nobody declared with it. Tried with
  `OpenHOI3.SaveCheck rebels ... peace`; not looked at in play since.
- **A decision's tick for the alert is built and was clicked in a scripted run alone** (`events.md`,
  section 12): an enhanced game's tick beside each decision takes it out of the "decisions available" alert, per
  country, by an order, kept in the save, with Ctrl for every decision listed. The mod's window and texts are in
  BlackICE's working copy. To be tried by hand: the alert's icon going out and coming back, a save and a load,
  and two machines playing one country.
- **The AI's invasions sail, and nobody has watched one** (`moving.md`, section 16). The
  invasion's hour was read on the listing again while its second stage, the carrier aircraft over the beach, was
  built: as first built here its troops had no way to a port across water and its fleet kept a finished transport
  order, so **no invasion across water ever loaded a division** - none in 45 days from the December 1941 start, and
  with the three stages by the listing Italy's, Japan's and the Allies' load, sail and land there
  (`OpenHOI3.SaveCheck profile <install> 45 IRE from=1941.12.11`). The `agents` check against the 4 January save
  is as before, figure for figure, and `replaycheck` 31 of 31 days. All three stages have their tests
  (`AirTransportTests` for the second, `InvasionTickTests` for the first and third) - and the third's, written the
  same day after it had landed, **found it dividing weights and capacity by a thousand twice**, so that its fleet
  never waited for troops still walking to it; mended with them. **Owed**: stage 1's arm for a neighbouring
  friend's port, which no test reaches; a run in which a fleet with a carrier gets its invasion
  order, none of the 45 days' fleets having one; the landing beside an objective no enemy holds any more
  (section 20); and a look at a whole war with invasions in it, which every headless run before this lacked.
- **Six fixes of the AI are built and were played only without anybody watching** (`enhanced.md`,
  the worklist's fixes; `moving.md`, sections 9.1, 11.3, 11.4 and 17.4; `theatres.md`, section 4.4): a garrison's
  rating, the odds' defence product, the terrain figure's neighbour, the local sunset, a plane's passenger given a
  way and the alignment distance. Each has its tests; set beside the same games without them at the base game's
  1939 and 1941 starts (`headless.md`, the trial's `enhanced` and `without=`) they move a campaign less than
  another seed does. Not played on BlackICE at war, and nobody has looked at an AI paradrop or a Far East air
  mission with them on. BlackICE's file leaves all six on.
- **A fix switched in a running game is built and no box of its page was ticked by hand**
  (`enhanced.md`, *What is built*; `modwindows.md`, section 6.6): `CSetFixCommand`, the host's alone, with
  `OpenHOI3.Rules()` and `OpenHOI3.SetFix` for a page; BlackICE's page, Engine Fixes under Debug, is in its
  working copy. Drawn in the client and the order seen to change a paused game's rules; the ticking by the mouse
  and a client's greyed page between two machines are to be tried by hand. `OpenHOI3.Fixes` in the mod's scripts
  is not made again when a fix is switched - nothing asks it yet.
- **The engine's own timing for a mod's page is built and not looked at on screen** (`modwindows.md`,
  section 6.5): `OpenHOI3.Profile`, the hours, the tick's steps with their parts, the orders drained by kind, and
  Godot's own monitors; BlackICE's page for it, Engine Profiler under Debug, is in its working copy, its table of
  steps sorted by the heading clicked (`BeginSortedTable`, `modwindows.md`, section 4). Tried with
  `OpenHOI3.SaveCheck pages`. **The orders to take a decision are kept by the decision as well**
  (`decisions`: orders, taken, the time, the asking's share of it, the longest), the page's second tab - drawn by
  the tool and not looked at on screen; whose order it was is not kept. **Not in it**: the scripts' own methods (`CLuaState.Profile`, which the profile tool
  can set), a frame's parts - the map, the HUD - and anything of the screens' drawing but Godot's totals.
- **The program's log for a mod's page is built and its filters not typed into by hand**
  (`logs.md`, section 5; `modwindows.md`, section 6.7): every line of the two logs kept in memory, the last 100,000,
  and `OpenHOI3.Logs.Read` for a page, with `ImGui.ListClipper` and the scroll's two figures for a long list;
  BlackICE's page, Logs under Debug, is in its working copy. Seen in the client with all of a start's 32,091 lines,
  and with a filter set in the page's file for the run; the boxes, Clear and Copy are to be tried by hand.
- **The interface on screen for a mod's page is built and its buttons not pressed by hand**
  (`modwindows.md`, section 6.9): `OpenHOI3.Interface` - every element under the mouse, the one that takes it marked,
  the declared fonts, an element's font changed and given back, and a pick by the next click on the interface;
  BlackICE's page, UI Fonts under Debug, is in its working copy. Seen in the client picking the top bar's date by a
  scripted click and drawing it in `Garamond_40`; the page's Pick button, the font list, Every element of this name
  and Restore all are to be tried by hand, and so is the name at the mouse over a window of the game's.
- **The display lines after BiceLib's are built and not reviewed in play** (`enhanced.md`, *What is
  built*): the leader window's skill, Ctrl on "remove all leaders", a scrolling tooltip, `kill_leader`'s and
  `load_oob`'s texts, the manpower tooltip's breakdown, a unit's figures and damage in a battle's tooltip, and the
  designer's two lines - with their words in BlackICE's working copy, `localisation/openhoi/texts.csv`. Tried by
  their tests and by `scripttext` on BlackICE; **nothing of them has been looked at on screen**, the columns of
  the battle tooltip and the leader window's skill column - whether `3 (5)` fits it - first. **Left of BiceLib's**:
  what the mod leaves off - the trait's command limit, the screen penalty, rank-specific traits.
- **The fixes `sea_terrain_combat` and `sea_defence_counts` are built and not reviewed in play**
  (`enhanced.md`, *What is built*; `mechanics/navalcombat.md`, sections 3 and 5). **BlackICE goes without
  `sea_defence_counts` for now**, by the user's word the same day, in its `common/openhoi_enhanced.txt`: its
  `sea_defence` was never tuned to count - a destroyer's is 110 against a battleship's 31 - and with the fix a battle
  of small ships sinks next to nothing (`savecheck.md`, `seabattle` and `raid`, has what the trials gave; convoy
  raids were not measured). Its `defines.lua` gives `OPENHOI_SEA_CHANCE_TO_AVOID_HIT = 88`, the figure to tune before
  the fix is taken off the list. `sea_terrain_combat` is on there, which without the other is the sea's attack on a
  ship's attack alone - every ship file has the figures, **and nobody has looked at what that does to its balance
  either**. Tried by their tests and the two trials on BlackICE's working copy; no battle was watched in the client,
  where a ship's tooltip should now show a Terrain line.
- **A mod's choices are names under `with`, and the four that were defines are read by nothing**
  (`enhanced.md`, *The shape* and *What is built*). Left: **BlackICE's two files have to land with the engine** - its
  `defines.lua` without the four and its `common/openhoi_enhanced.txt` naming three under `with`; a copy of the mod
  that still gives the defines plays without all four and is told so in the log. **A save from before 2026-12-14 names
  no choice**, so a running BlackICE game loses the three on its next load. **A choice is switched in a running game
  as a fix is** (`CSetChoiceCommand`, `OpenHOI3.SetChoice`; BlackICE's page Rule Choices, in its working copy):
  drawn with no screen by the savegame tool's `pages`, three of four ticked, and the order tried through the page's
  own calls in the tests - **no box of it was ticked in the client**, nor was the Engine Fixes page's (below). A
  mod's Lua is not told the choices (`OpenHOI3.Fixes` has the fixes alone), which was not asked for.
- **A submarine's own surprise, the choice `sub_surprise_per_ship`, is built and seen in play**
  (`mechanics/navalcombat.md`, section 3; `enhanced.md`, *Sea*): BlackICE gave it as 1 at first, and the user watched each
  submarine roll for itself in a battle in the client - as a define then, a choice under `with` now,
  **which BlackICE does not name**: its define stood at 0 again before it became one. **Its balance is not tuned**: with BlackICE's 35 in a hundred
  about a third of a pack has the bonus where the whole pack had it one time in three - **of one fleet; a side of
  several fleets rolled once for each until one won**, 58 in a hundred for two and 73 for three, and then its
  submarines had it, all of them from the second round, so the choice takes most from an attack by several fleets. `NAVAL_COMBAT_SUB_SURPRISE_CHANCE` and
  `_BONUS` may want looking at.
- **The fix `hostile_threat` is built and not watched in play** (`enhanced.md`, *What is built*;
  `mechanics/agents.md`, sections 7.6 and 8.2): measured by the second chance's rulings in a headless BlackICE game to
  1940, both arms, not by where the armies stand on the map. ~~Next, agreed the same day: garrisons stranded behind
  water~~ - built the same day as the choice `garrisons_by_sea` (branch `stranded-garrisons`; `mechanics/moving.md`,
  section 7.2), measured on the friend's save with the savegame tool's `load` and not watched in the client either.
  **Left of it**: the sealift's port for an area is the one near the objectives, so Belfast's divisions sail round
  Scotland to Sunderland and the move takes five weeks; and a passenger at sea at war is let go by the sealift, the
  original's rule (`moving.md`, section 15), which the fix lifts for its own shipments alone.
- **The enhanced worklist's fourth batch: four fixes built and not reviewed in play** (`enhanced.md`,
  *What is built*), each its own commit: `amphibious_defence`, `southern_seasons`, `air_defence_counts` - with a
  define of ours, `OPENHOI_AIR_CHANCE_TO_AVOID_HIT` - and `map_text_by_time`. **BlackICE goes without the two that
  move its balance**, `air_defence_counts` and `southern_seasons`, by the user's word, in its
  `common/openhoi_enhanced.txt`; a save made before a fix existed names no fix it goes without, so such a save
  loaded now plays with both. Tried by their tests and forty-five days of BlackICE, which with the two off saw
  no landing and so nothing of the first. **Left of the user's list**: the six AI points, and the title theme,
  which waits for somebody to listen to the original's menu.
- **The enhanced worklist's third batch: five fixes built and not reviewed in play** (`enhanced.md`,
  *What is built*), each its own commit: `interdiction_target` - with no enemy on its list a province by a draw,
  the user's rule - `air_raid_waits`, `minister_intel`, `weighted_songs` and `occupation_policy_checked`. Tried by
  their tests and forty-five days of BlackICE. **The sixth point was no fault of the original's but a regression
  of ours**, mended in every game: the technology screen read the production screen's slider locks at its first
  opening, where the original reads them as the game is entered (`sliders.md`, section 3) - found by the user in
  play; a fix `technology_slider_locks` built for it first was taken out again unmerged. **Left of the user's list**: the
  amphibious defence, a wing's defence, the southern seasons, the six AI points, and the two held for his word -
  a message's text on the map and the title theme.
- **The enhanced worklist's second batch, the display points, built and not looked at on a screen**
  (`enhanced.md`, *What is built*), each its own commit and each added to a fix that stood:
  to `shown_figures` tribute sent to a master as a loss, a leader's share at the table's last skill and the
  ground's own attrition in the designer's line; to `fresh_screens` the air map's colours each midnight and on
  a change of base with its count held at 127, and the decision list made again each hour. **One earlier fix
  was found wrong and taken back with them**: attrition written times a hundred - the figure is a
  percentage as it stands (`builders.md`, section 11). Tried by their tests and a build of the client; no
  screen was opened on them.
- **The enhanced worklist, its first batch: seven fixes built and not reviewed in play**
  (`enhanced.md`, *What is built*), each its own commit: `debt_repaid`, `debt_revoke_cost`, `lend_lease_partial`,
  `tactic_aggressiveness`, `friendly_fire_target`, `combined_arms_condition` and `redeploy_delay_once`. One point
  was withdrawn as no fault: a support attack counts its hours of attacking once (`landorders.md`, section 10).
  **Left of that list**: the display points, the air and sea rules, the occupation policy, the minister's two
  intelligence keys, the southern seasons, the music and the six AI points - the user's own file,
  `worklist-enhanced.md`, has each with its proposal. Tried by their tests alone; no game was run on them.
- **Six fixes and two defines after BiceLib's are built and not reviewed in play** (`enhanced.md`, *What
  is built*): which historical model is shown, a queued brigade's model, a building placed unresearched, the two
  leader ranks, the event candidates in the save, and the defines for war exhaustion's hand-over and the AI's
  lending - with BlackICE's two defines in its working copy. Tried with `OpenHOI3.SaveCheck enhancedstart` and forty
  days of BlackICE. **Left of BiceLib's**: the display items, and what the mod leaves off - the trait's command
  limit, the screen penalty, rank-specific traits.
- **A country's own unit names are built and not reviewed in play** (`builders.md`, section 13), nor BlackICE's table read
  by speakers of its languages: `localisation/openhoi/unitnames.csv` there. It gives no patterns for theatres,
  divisions or brigades, nor for the countries whose orders of battle are in English (Siam, Iraq, Tibet and others).
- **How many units a command holds is built and not reviewed in play** (`attaching.md`, section 8): the
  bases in `defines.lua`, the three kinds of modifier, and the one-brigade division's define, with BlackICE's data
  for them in its working copy - its twelve steps in its own `common/triggered_modifiers.txt`. Tried with `OpenHOI3.SaveCheck
  commandlimits`, and by nobody at the attach window. **Open**: whether the AI's ladder of commands follows the limit
  - it counts five on both engines - and the trait effect `command_limit`, which the mod leaves off.
- **Six fixes of dead values are built and not reviewed in play** (`enhanced.md`, *What is built*):
  `tech_repair_cost`, `trait_dissent_impact`, `raid_trait_hours`, `trait_fort_defence`, `radar_efficiency`,
  `trait_surprise_chance`. The repair cost, the radar's reach and the surprise pick are tested; the other three were
  only run, in 45 days of a BlackICE game. Each rule is ours, the original having none, so each wants a look in play -
  the surprise's rate above all, BlackICE's traits giving 2% to 12.5%.
- **The replay for players: recording and watching are built, and neither is reviewed in play** (`replay.md`,
  sections 10 to 12). A playback pops no message up, shows no offer, and shows the player's events as they are
  answered, the choice marked, for five seconds. **A save written from a playback takes the game over** at that hour
  and still names its place in the recording (section 13). A loaded save whose game was recorded shows **Watch replay** in the lobby, in a window of the
  mod's; the playback loads at each save the player loaded and says so, and says when it has ended. An
  enhanced game the lobby's rule says to record is recorded beside its saves, each save naming its place, and
  `--replay=<save>` plays the game that led to a save back through every save and load, the playback making each load
  itself - checked by `OpenHOI3.SaveCheck replayload` and in the client by hashes, 11 of 11 days on BlackICE across a
  load. **A host's game between machines is recorded too** (section 14), checked by two processes and not from the
  lobby. **Another country may be looked through**, chosen in the lobby (section 15). and on **the replay bar** while a playback runs (section 16). **A replay is exported as one file and imported**
  from the lobby (section 17). **Next**: moving
  through a recording, clearing old recordings, and sparing the second load. Not reviewed in play: the lobby's tick was
  looked at once, its tooltip not; a recorded game was never started from the lobby by hand, only by `--recordreplay`.
- **The two picture keys, F11 and F12, are built and not reviewed in play** (`screenshots.md`): the
  screen as `Screenshots/HoI3_<n>.bmp` and the whole map by controller as `Screenshots/HoI3_MAP_<tag>_<date>_<n>.bmp`,
  with Shift the players' land alone, each with its fifteen frames of notice. Read whole and tried with `--click`;
  not set beside a picture the original saved, where a colour's part may be one off, and the original's row padding
  and how it makes a colour's floats from the file were not read.
- **The order of `slider_locks` and `mobilize` in a played country's block** (`savegame.md`, section 15): the
  original writes them both ways - `slider_locks` first in `Germany1936_03_31_19` and `_09_02_21`, `mobilize` first in
  `Multiplayer_Germany1941_07_05_10` and `Multiplayer_Italy1936_01_04_21` - and ours writes `mobilize` first. What chooses
  was not read; `CCountry::SaveContents` writes `slider_locks`, `historical_friends`, `mobilize` in that order, so the
  multiplayer saves' locks come from another writer.
- **The AI's strategic bombers fly once and not again** (2026-11-21, `moving.md`, section 17.4): from the 1944.6.20
  bookmark ours orders the original's first-day groups within an hour or two of the original's, but they come back from
  their first raid shattered and rest out the five days. The bombing and the air battle are the original's; the lead is
  **the German fighters' places** (5 of 18 air units where the original's are at 09:00) and **when an intercept engages**
  - the 6th Air wing at 2687 engages ours and not the original's. One day of the original's hourly saves is in the
  scratchpad of the session of 2026-11-21 (`s44`), and the fifth day's save is `aigaps1944_06_25_00` in the player's folder.

- **The full headless run of 2026-11-20 left three leads** (reported by the session that ran it, and not written up
  elsewhere): the war after 1942 - Germany collapses in late 1944 and France goes over to the Comintern - which wants a
  new recorded run, the old recording predating `CAiEntry.Prepare`; Germany's supplies, about three times the original's
  from 1937, for which `OpenHOI3.SaveCheck supplyledger` is the tool; and ~~a year taking seven times as
  long by 1947 while the units only doubled~~ - mostly mended on 2026-11-21, every change hash-identical to before: the
  AI's recall of stranded units searched a route to each of its own provinces in turn for a unit with no way home, and
  now walks what it can reach once (12.9 of the 1944 bookmark's first ten days' 31 s, 0.06 now; 540 late-war days in
  13 minutes where main's build had not finished in 48), a surrender or an annexation made the supply network again
  for every province handed over (5 to 6 s at a puppet's making, 0.6 now), and the AI's undergrounds walked the provinces
  for each country (now once an hour), and the AI's sea targets made each agent's list of air bases again for every
  enemy convoy (now once a pass). **Set beside the original on 2026-11-21**, each a day at top speed ten days past the
  start (`profile ... warm=10` here; the original's `RunHourlyTick` and `CGameState::RunAIPass` timed by breakpoint, its
  drawing left out): 1936 307 ms here to its 305, 1941 798 to 682, 1944 1,047 to 809. The original's AI pass runs the
  countries on worker threads, and since the same day so does our unit AI's (`agents.md`, section 12): 1941 595 ms a day
  and 1944 813, the unit AI 28 ms an hour in 1944 down to 13.5 against the original's whole AI pass's 12 - a change of
  play, each country's pass drawing on a generator of its own. With its drawing, which shares the original's thread and
  not ours, the original plays 23, 51 and 51 ms an hour. `OpenHOI3.SaveCheck profile` names the steps of every hour over a second.
  Paused for the multiplayer work, which is finished.
  ~~Germany's supplies~~ - closed as the original's own run-to-run spread (below).
  **Germany's supplies were narrowed on 2026-11-21** to who proposes its supply sales. Against the Ireland game's save of
  5 July 1937: Berlin holds 23,278 supplies in ours, 8,486 in the original's; the units, laws, mobilisation, air units,
  the units' demand (158 a day either way) and the sales (120 against 109) agree. What differs is that the original's
  sales are mostly on routes the **buyers** proposed (82 of 109 - the Soviet Union, Persia, Mexico, Austria, from October
  the United States), ours on routes **Germany** proposed (96 of 120). A route is exchanged in its `from` country's day,
  and the sliders are weighed last in the country's own day (`FINDINGS-liveread.md`, sections 140 and 141), so only
  Germany's own routes are in its supply need when `BalanceProductionSliders` weighs it: 0.129 of its IC against 0.094,
  0.149 of the IC to supplies against 0.118 - more made, more to sell, the loop settling at the higher stockpile. **Ours's
  supply computation from a given state is the original's**: from the original's save it posts the original's 0.118 to
  the fifth figure. The divergence is in the trading: from that save, buyers cancel routes, Germany's money balance falls
  under the trade script's 0.1 buffer by 15 July, and on 28 July it offers 20 supplies itself (`ai_trade.lua`: a country
  short of money and buying no supplies sells `min(20, IC - traded away)`), where the original's is short by September
  and the United States comes to buy instead. Not settled: why the buyer gets there first in the original - their trade
  hours and draws, an offer refused, or the buyers' own need. A draw-for-draw recording of the original from that save
  (`docs/replay.md`, section 9) would settle it. `supplyledger` prints each midnight's supply share and the needs the Lua
  is handed, the sales by who proposed them and the money balance the trade script reads.
  **Not chance, and back to spring 1936** (2026-11-21, later): six runs from the original's save of 11 March 1936, five
  with the AI's generator reseeded (`supplyledger ... seed=N`), all end at 22,000 to 31,000 on 5 July 1937 against the
  original's 8,486, Germany proposing most of its sales in every one. The tilt is in the world's supply market: the
  original's Soviet Union proposes buys of 74 to 88 a day from March 1936 to December 1937 (the original run on the live
  game to 11 May 1936 says 88), ours's drops them all by 11 May and takes the sellers' offers, so sellers propose 443 a
  day worldwide by July 1937 against the original's 282. Both cancel about as often (seven times in the two months in the
  original, six in ours, logged on the live game with a probe on `CTradeAction::Apply`); the original re-buys from
  another seller within days - four new purchases of 15 to 20 a day - and ours buys one, of 8.6, cut to the money it had
  to spare. Which of `ai_trade.lua`'s two cancel rules fires - losing money, after which the freed money buys again, or
  money to spare with a supply surplus, after which it does not - hangs on the Soviet money balance at each review. No
  rule of ours was found wrong: the supply share, the ledgers, `GetDailyBalance`, `AICalculateExpense` and the route
  accessors all agree with the readings. ~~Next: the trade script's inputs at each Soviet turn~~ - done the same day:
  the Soviet Union's seven `CResourceValues` at its turn on 13 March 1936 are the running game's (money -0.147 both,
  metal, oil, energy and rare materials to the thousandth, supplies 206 against 211), and it acts on 12 of 61 days in
  both. **Closed as the original's own randomness**: three runs of the original on the live game from the same save of
  11 March 1936 give Germany 18,311, 20,071 and 15,150 supplies on 1 December 1936, against ours's six seeds 13,815 to
  22,140, and in the second Germany proposes 51 a day of its own sales against 20 on buyers' routes - ours's pattern; the
  Soviet Union proposes 40, 5 and 20 a day of its own purchases where the Ireland game's kept 74 to 88. The Ireland
  game's 8,486 in July 1937 is one draw of a wide spread, not the original's rule; two runs of the original from one
  save already part on the third day.

- ~~**A fleet's base check in its hour**~~ - built: every fleet's hour ends in it, and a fleet with no base and
  no port left to its country is removed at the hour's end (`fleetsandair.md`, section 2.1). The air unit's own check is
  read whole and built: with no base, the nearest of its own country's air bases in a straight line,
  and never a removal.

- **Read and not built** (a pass over the readers for what they pass over unseen): ~~the technology effects
  `escort_efficiency` and `radar_efficiency` are kept and shown in a technology's tooltip, and nothing in the simulation
  asks them~~ - `escort_efficiency` scales a convoy's escorts (`navalmissions.md`, section 4), and
  `radar_efficiency` has no reader in the original either, by a search with a positive control, so it stays a tooltip
  (`reversing/findings/FINDINGS-fleetbasehour.md`, section 4; `docs/enhanced.md`, *Sea*). Smaller, from the same pass: no reader reports an
  `objectTypes` kind none of them takes - the plan marker's `animatedmaptext` is hard-coded, its file's figures unread,
  and the original's list of kinds is not read. ~~`common/country_colors.txt` has no reader~~ - the original stores its
  three colours on the country and reads them nowhere (`FINDINGS-fontterrain.md`, section 3), so none is needed. ~~The
  fonts' `colorcodes` and `color_override` wait on compatibility entry 5~~ - read since, the entry struck
  (`interface.md`, section 6), the order that puts `chatfonts.gfx` first confirmed by a live read of the shared table in
  BlackICE.

- ~~**The validation log's lines**~~ - every loader's fault is a line of its own at its file and line
  (`logs.md`, section 4). Left: the map layers that load a texture without saying where it is named, and the effect
  translator's lines, which count the preprocessed text.

- ~~**The order a folder is listed in**~~ - every folder read whole is listed as the original's lister lists it,
  the history's provinces a subfolder at a time (`mods.md`, section 2). Left: the saved battle plans' folder
  and the music's fallback tracks keep an order of ours, neither listing read; Lua's `lfs` walks a folder in the file
  system's order, which is the library's own.

- **The launcher - built, what is left** (`docs/launcher.md`). Built: the Avalonia window
  (`launcher/OpenHOI3.Launcher`), its logic under test (`lib/OpenHOI3.Content/Launch`), `--install=` in the engine, the
  `engine` key of a descriptor, `engine.txt` from `tools/build_engine.ps1`, and the three builds in `tools/`; run end to end on
  BlackICE GitHub. Left, each waiting on something: a save recording the engine it was made with, for the
  enhanced engine (section 8) - the check between players covers the engine's version since multiplayer
  (`CPlayChecksum`), which section 8 still calls not built; a mod's release putting its engine in its
  folder, for the first mod that names one (section 9); fetching missing engines and updating itself, if wanted later; trying it
  off Windows.

- ~~**Twenty defines nobody is sure the original reads**~~ - closed by the user's word. OpenHOI3 asks for
  none of them, the running game was watched for them (`reversing/findings/FINDINGS-definesuse.md`, sections 11 and
  11.1) and none was read, so nothing is to build. `REBEL_ACCEPTANCE_MONTHS`, `ROUGH_COUNTRY_RUIN_EST_MODIFIER` and
  `UNDERGROUND_PARTISAN_STRENGTH` stayed open there, their play never having run, and are not to be chased.

- **Pictures code gives an icon** (`docs/mechanics/interface.md`, section 5): the original draws every one through its
  picture sprite, in the icon's sprite's box with the sprite's texture coordinates; here only the country screens', the
  ledger's and the top bar's skins did at first (`CGuiIcon.ShowPicture`), which mended BlackICE's diplomacy and
  politics screens. The portraits (`GFX_empty_position`), the terrain, tactic, ship-model and technology pictures, an event's and the
  lobby's portrait go through it too now (not looked at on screen since); before that they went
  through `CGuiIcon.SetTexture` at the picture's own size, which is the same wherever a picture is its sprite's size
  and was not checked where it is not. And a button on a text sprite with no font draws nothing (section 2), by its
  type's font alone: what the original does where code later gives such a button another kind of sprite or a font was
  not read.

- **The mod layer's** (`docs/mechanics/mods.md`): an `archive` is not read; `userdir.txt`, `-settings=`, `-logpostfix=`,
  `-exclude_dlc=` and `-dlcmod` are not taken; the player's folder is not a layer of game files (`docs/compatibility.md`,
  entry 28), and `settings.txt` and the map cache are read from it alone, with no fall through the search path (entries 13
  and 22); the version label names the frontmost of several mods, which the original's choice is not read. BlackICE's
  `autoexec.lua` loads whole - its `lfs` taken by the global `OpenHOI3` and the install made the working
  folder (`mods.md`, section 6) - but its old utility needs `wx` (wxLua) and its overlay BiceLib, neither of them here.
  The original's Lua API it called that ours lacked - the variables and `CSetVariableCommand`, the unit list, the shares,
  `CMinisterTypeDataBase`, the `CModifier` constants and the rest of `modsurvey`'s list - is built (`lua.md`,
  sections 4 to 5.1); a month of its AI gives no Lua error since the mod renamed the two unit types its scripts named and
  its files did not declare (`lua.md`, *Ours*).

- **Script still unbuilt**: `add_division` (unused by TFH and BlackICE, its starting strength not read through), `remove_fow`, the four mission conditions (an Europa Universalis III leftover, no mission file in either install), `has_hostile_spy_mission` (the original compares against an unset byte) and the AI's `add_ai_strategy` / `fixed_ai_strategy`. Built, for BlackICE's layer above all: `remove_brigade` with the original's end-of-hour removal queue, `military_construction` in a running game's `load_oob`, `total_of_ours_sunk`, `total_sunk_by_us`, `surrender_inherit`'s surrender mode and `release_vassal = REB` (`effects.md`, section 8), and `lost_IC`, the four war-record counters and the six `last_*_losses` (`triggers.md`, sections 5.1 and 5.2). **The undeclared war's** hostility is asked at battles, convoy raids and air and fleet targets, not at the AI's war-time gates or the land's movement (`war.md`, section 15).
- ~~**A unit taken out of the game, everywhere but the new paths**~~ - read whole and built (`units.md`,
  section 9): every removal leaves what the unit commanded at the top, and the paths the original charges officers on
  charge them. Left: **an emptied fleet goes at once** where the original's stands, empty and on its side of
  the battle, through the whole of the next hour (read whole, `units.md`, section 9) - so a battle a fleet
  was alone in ends an hour or so early here, and as a unit leaving, not a side lost. An exile's carrier lets what it carries go where it stands (`units.md`, section 9). The hourly disband of an empty unit asks no kind, as the original's. As it stood: the original's `RemoveUnit` leaves the removed unit's
  children at the top of the order of battle (a theatre's marked orphans) and, with its first flag clear, charges the
  country - the lender for a lent unit - the officers of the strength removed
  (`reversing/findings/FINDINGS-effectrun.md`, section 3.11). `CCombatRetreat.RemoveFromGame` does that only where it is
  asked to (`childrenToTop`), which the end-of-hour removal of `remove_brigade` and an annexation do;
  every other caller - a beaten unit's removal, merges, the theatres and the AI's agents - still hands the children to
  the removed unit's superior and charges no officers. Which of those callers the original passes the first flag set for
  is not read; the theatres' and agents' callers waited for the AI's work, which has settled (stage 5).

- **The multiplayer log's `ding` is the one sound effect not built**: it waited for multiplayer, which is built, so the connect log (`CMultiplayerMenu`) can sound it now. Every other effect of `interface/sound.sfx` the original plays plays here (`docs/mechanics/sound.md`, section 7): the clicks, a province, a map mode, the zoom and the speed, a unit selected and ordered, an alert, an event window, a battle's window, and what the simulation sounds - convoys lost and sunk, a level finished, war declared by and on the player, an offer coming in and the answer to twelve kinds, a revolt. **The first of them have been heard in an export, and not those the simulation sounds.** Whether the title theme loops at the main menu is to be heard in the original (`music.md`, section 3).

- **An agent's reassign flag is not set when a unit is created for it** (`CAIUnit::OnUnitCreated`; `reversing/findings/FINDINGS-liveread.md`, section 43): it is set as the agent is made and when a unit lands or reaches the area it was bound for (`CSealiftArrival`), the second of the original's three.

None of these blocks the list above.

- ~~**Only a theatre's headquarters can be handed to the AI** by the unit panel's box (`unitpanel.md`, section 9); the original lets a corps, an army or an army group go too, and the agents here are a theatre's.~~ Built, its area by the plan builder (`unitpanel.md`, section 9.1); the drawn path's frontier province is left out, and it has not been reviewed in play. ~~The AI's own liberating and puppets are still reported unbuilt~~ - built: the install's `Liberation` and `HandlePuppets` post the two commands through Lua (`politics.md`, section 11.1).
- **An expeditionary force's first piece is built** (`docs/mechanics/expeditions.md`): the window, the rows, the offer and answer, the hand-over and the return, the flag and what a lent unit may not do. A lent unit's officers, supply, reinforcement and combat figures are its lender's. The AI lends and sends home through its agents (`agents.md`, section 10.5), with nothing asked of the other country, the AI's command carrying a unit's whole tree; no AI offers one to anyone, the original's (section 6), and a landless country hands its units to its faction. An annexation and a government going into exile send home what was lent to the country, both sides told, and shatter it at its lender's (`expeditions.md`, section 5).
- **The deploy menu's drag into the order of battle browser** (built, `mapunits.md`, section 6): where the original's join finds no province for a dropped unit, what its following attach does was not traced; here the unit stays waiting.
- **The map's surface** (2026-11-06, `docs/mechanics/mapdraw.md`, section 6): it took about 0.9 s as a game is made, a
  figure of before the surface was kept from the menu's world to the lobby's to the game's (`CMapSurfaceKeeper`) and not
  measured since; a map whose cache is missing or stale - its `time` stamp not the map files' (section 2.1) -
  has one built by `docs/mechanics/mapcache.md`, and is drawn flat by `PoliticalMap.gdshader` only
  where it has no terrain to build from. **The cache is the player's Documents folder's alone**, the install's never read by the game; with a mod it is the
  mod's own folder (`user_dir`). **A rebuilt beach is the original's only given the noise's starting count**, which varies from one of the
  original's runs to the next (`mapcache.md`, section 8). **`adjacencies.bin`, `navaldist.bin`, `climate.bin`,
  `provincecache.bin` and `quad_format.bin` are built for compatibility with the original and read by nothing here**, the game working
  those figures out as it starts (section 12). **`map.bin` is tested by date for
  the rivers' sources alone** (`CMapBin`, `docs/compatibility.md` entry 20): the land borders' junctions read its raster
  whenever the `time` stamp is current, where the original would build the file again first. Of the raster's two high bits
  the land mesh reads 0x20, and nothing found reads 0x10 (`mapcache.md`, section 4).
- **`docs/savecheck.md`'s `airbattle` figures predate the generator's corrected seeding**: it still says ten battles over
  Warszawa in two days and eight more over Tomaszów, where the trial gave four battles in all after it. To be run
  again and the paragraph corrected.
- Nothing marks the hovered province, as in the original; revolt risk's map style is ours.
- **The foreign minister leaves out** (`docs/mechanics/foreignminister.md`, sections 10 and 12) where in
  the AI's pass a minister's hour falls. Its readiness for war is whole, and the unit agents
  move the units it counts - Japan ready against China as the original's.
- **The theatres leave out** (`docs/mechanics/theatres.md`, section 12): ~~the fronts by the sea; what a played
  country at war does in a merge~~ - neither changes anything in the original, as read.
- **The unit agents leave out** (`docs/mechanics/agents.md`, section 13): ~~the war stance's combat values~~ (built). The
  air units' move between theatres by group difference is built (`agents.md`, section 10.3). The division need is read whole, and
  the balancing agrees with the 4 January save in all 106 theatres since 2026-11-09, the AI's lending of units with it (`agents.md`, sections 10.5 and 14).
- **Moving and attacking leaves out** (`docs/mechanics/moving.md`, sections 19 and 20): the Allies' Baltic
  ban. ~~A friend's area reinforced by sea~~ is built (`CInvasionPlanner`; section 9, which section 20 has not caught up with). ~~Paradrops~~ are built (section 9.1), and ~~strategic
  bombing~~ too, the enemy's war industry handed to the agents (sections 12 and 17.4). ~~**Fleets come out too many**~~ - 221 to the 4 January save's 222, a join no
  longer undone in the pass that ordered it, and a war with an empty side no longer keeping its last country at war;
  ~~**Japan's air groups stay apart**~~ and ~~**Italy's three intercepts are given an hour before the save's**~~ - read
  from a new game the original played hour by hour (`reversing/findings/FINDINGS-liveread.md`, section 56): at
  peace every air group is a candidate for the regrouping, worn or not, and an air unit attached under an agent sets its
  regroup air pending; set beside that game's own save of 4 January every country's count of air units is the original's
  and so are the intercepts' hours, so the reference save, a game of its own, differs from a new game there (`moving.md`,
  section 21). Italy's war
  on Ethiopia keeps pace with the original's - 7 provinces held on 2 February to its 8 in the Ireland game's save - after
  the corrections of that evening and of the reference Ireland game: stale areas, the pull's fuller test, the supply
  gate of a route and the AI running twice in the first hour (`moving.md`, section 21).
- **The AI's strategy leaves out** (`docs/mechanics/aistrategy.md`, section 12): military access, the
  production shares and the brigades to aim for - the military AI's; `add_ai_strategy`, which the base game and BlackICE
  never fire; `has_building` and a unit type in the walk; historical friends, which no file gives. **The ten days are
  asked once a day**, where the original also asks them at every diplomatic change, and **a change of government waits
  for them** where the original sometimes makes the strategy at once.

- **The tech and production ministers leave out** (`docs/mechanics/ministers.md`, *Ours* and *Not
  established*): ~~a finished brigade's choice of division weighs no want of its type~~ - nor does the original's, read
  (`ministers.md`, section 6);
  ~~**the Soviet Union's supply share runs low** in a run to 1937 (168 supplies on 1 January 1937)~~ - gone by 2026-11-21, 55,861 on that day and the original's figure at every save of 1937 and 1938 (`headless.md`, section 4); the
  order a session runs posted commands in, which the reverse order of lines moved to the front rests on; and the units
  loader's numbering of types, built as the files' order.

- **Selection leaves out** (`docs/mechanics/selection.md`, *Ours*, *Not built* and *Not established*):
  Ctrl and a click on the single panel's battle row, which here opens the battle and selects nothing more; ~~the selection
  groups are not saved~~ (saved and loaded, `savegame.md`, section 32); the rows do not move right for an open side menu; and **whether the
  original ever sees Alt**, which by the bytes cancels a box and by its keyboard is never set - here Alt does nothing.

- **The province view leaves out** (`docs/mechanics/provinceview.md`, *Ours* and *Not established*):
  which provinces the original does not simulate and opens no view on - none is known but the sea's;
  ~~the weather, which is nought until it is built~~ (built: `weather.md`); ~~and the map's marker for an allied objective~~ (built: `provinceview.md`, section 6) - the outliner's row, the alert and the AI's use of one are built (`outliner.md`, section 7; `alerts.md`, section 4). **The
  scaffolding readout under the top bar is put away behind the debug menu's switch, Shift and 4** (`src/Debug`), by
  decision: it alone shows the supply and the country's figures.
- **Convoy lines leave out** (`docs/mechanics/convoylines.md`, *Ours*, *Not built* and *Not established*):
  two things a screenshot would
  settle - whether the transports dialog draws the file's `on_complete_icon` and frame, which nothing sets, and which
  category picture a convoy line shows (the buildings', last in the file, is inferred and drawn).
- **Whether a C++ rewrite would help** was studied (`docs/performance.md`): little for its cost, since
  the Lua is C already; a port of the simulation alone is to be weighed on a profile of the finished game. The hours
  run beside the frame (`tick.md`, section 2), and `OpenHOI3.SaveCheck profile` says where an hour's
  time goes.

- **Lua's API is built as far as the ministers reach** (`lua.md`): some 380 methods, statics and fields by a count of
  the registrations on 2026-11-21, where the original registers some six hundred. Nil, reported once: the tech
  minister's monthly re-plan (`GetTechModifers`, `GetFolderModifers`). No `CFixedPoint` is
  written by `tostring`, and no `CFixedPoint64` is made by a script. The lists of neighbours are worked out at each call,
  a third of a millisecond. **The original's main thread ran its Lua at
  24-bit x87 precision** (Direct3D 9's doing) and LuaJIT, the default, runs it in doubles by decision
  (`docs/compatibility.md`, entry 30); the 5.1.4 build rounds to 24 bits (`lua.md`, *Ours*). **The interpreter is built for 64-bit Windows only**, with the
  Visual Studio C++ tools, as `openhoi3_lua.dll` (LuaJIT) and `openhoi3_lua514.dll` - names chosen because Lua for Windows puts a
  32-bit `lua51.dll` on the PATH, which Godot loaded in its place.
- **War and its end**: a unit on ground its country may no longer enter is a trespasser - no attack,
  no capture, no fuel slowdown, leave to walk on through its host's land (`war.md`, section 16). **A pact is one object for both countries**, so annexation ends both sides of one (`war.md`, *Ours*).
  Everything the *Not built* list once named is built: a landless country's units and the based units and radar at a change
  of hands (section 11), the revolt war (`rebels.md`, section 10), a puppet's cabinet, an exile's free
  supply, its brigades at its leader's levels and its partisans turned to militia.
- **The agreements leave out** (`agreements.md`, section 9): ~~the player handing his diplomacy to the AI~~, built
  (section 11). The dialog's influence and alignment drift
  says each day's `align_towards` and the days; a message's `VAL` and `TIME`, which no text of the
  base game uses, are not given. **Every `DiploScore_NonAgression` answer on a new game is below
  nought** (`OpenHOI3.SaveCheck aiscore`), so the AI declines every NAP - **as the original's does**:
  the script subtracts the capitals' whole distance, and the Ireland game's AI makes its first NAP on 29
  December 1937 (`foreignminister.md`, section 9).
- **Aid leaves out** (`aid.md`, *Ours*): the
  production screen losing its tooltips while the lend-lease window is open. A licence row's tooltip has its delayed
  half, the seller's version's figures. The licence list compares the two
  versions' combat value, and the "+*" is read: it stands wherever the seller's levels are no
  model's exactly, which in a new game is nearly every type. The foreign
  minister proposes licences, and in a new game's first 180 days no debt or lend-lease (`foreignminister.md`,
  section 9); the lend-lease day was never set against a save.
- **Trade** (`trade.md`, section 16): what becomes of a route when either country ends is read and
  was built so. **Automate Trade is a command here**, where the original's checkbox writes its local player's
  own flag (`trade.md`, *Ours*). **The offer dialogs' background**, `SandboxFloaterBackground`, is
  drawn as its texture is, see-through grey; nobody has set it beside the original's.
- **Of the diplomacy screen, three things were not read** (`diplomacyscreen.md`, *Not established*): which rows'
  checkboxes the original clears when another is chosen, the order of equals under the nine sorts, and the order of a
  faction's members (the history's, here the countries').
- **The alignment triangle's revanchism weighs a core by the holder's faction's share of the victory points**
  (`alignment.md`, section 5; it was taken as nought before), the first step's unchanged. **Its first step agrees with the start save for 100 countries of 101** since 2026-11-14 (`politics.md`, section 12).
  The most-threatening country is elected for every country each day, as the original's; the
  original's election at once after an answered offer, a change of holder, a declared war and some twenty more is
  left for the next day here (`diplomacy.md`, *Ours*).

- **Events fire and decisions are taken** (`script.md`, `triggers.md`,
  `effects.md`, `events.md`), and much around them waits:
  - **`on_encirclement` fires**, a province's days without supply counted as the
    original counts them (`supply.md`, section 18), the start save's every figure given; a battle's
    `last_*_losses` are kept (`triggers.md`, section 5.2), not saved, as the original's;
  - **messages are written on the map** where their type says `onmap` (`messages.md`, section 6),
    looked at once and not set beside the original; whether the original's button that opens the log shows only while it
    is shut was not read;
  - **of a loaded save** (`savegame.md`, *Ours* and *Not established*), a land side's list
    of units falling back is not held - the original's is filled by nothing but a load, so it is
    always empty (`FINDINGS-savedbattle.md`, A.11).
    `OpenHOI3.SaveCheck load` lists every key left - since the sweep (section 19),
    which made a pair's dates and debt, the offers waiting, the casus belli, a province's
    underground and last convoy attack, the AI strategy's scalars and the null technology's level
    read and written both ways - and `out_of_supply_days` and the ledger's graphs since - only a handful
    of keys, which `savegame.md`, section 19, names. Which hour first sees the officers
    a day adds is not settled; and the first midnight after a load drops two supply convoys the
    original keeps;
  - the front end's tutorial list is not built, and is greyed there
    (`frontend.md`, section 2); the credits are built (section 10);
  - **`debug_saves` other than nought autosaves nothing** (`savegame.md`, section 11): the
    original's saves under it are named by a routine not read;
  - **of the player's settings, the gamma, the multisampling, the hierarchy's lines, the simple
    water, the trees and the surf, the counter scale and distance, names on counters, the scroll and zoom speeds, the legacy camera and the
    outliner's sections are applied** (`settings.md`, section 1; `gameoptions.md`, *Ours*): the screen's size, rate and
    full screen are not taken at a start, and the mouse speed is not
    the pointer's. The game options window lists the settings' mode and the screen's, not the card's.
    What the outliner changes is not carried back into the file;
  - **the decision list's button's `SELECT` is wider than its 32-pixel picture**, as the files
    have it - not set beside the original;
  - **a condition the simulation cannot answer is false** (`triggers.md`, section 8;
    `CUnansweredConditions`): `remove_fow` and the AI's missions - a country's war record and the last battles answer now
    (`triggers.md`, sections 5.1 and 5.2), blockades and a province's days out of supply too
    (`supply.md`, section 18). Inside a
    `not` that makes the `not`
    true, and **such an event fires** - decided: "Just fire them";
  - **an effect on what the simulation does not hold does nothing** (`effects.md`, section 8;
    `CUndoneEffects`): `remove_fow`, `add_ai_strategy`, `fixed_ai_strategy` and `add_division`;
  - **`has_hostile_spy_mission`** is unread in the original, not unbuilt here, and answers false
    until it is read;
  - **the lists the original keeps a day** - neighbours, allies, the nations a country could
    release - are worked out when asked (`triggers.md`, section 6);
  - **a tactic's or a trait's `trigger` still goes through the small reader it was built
    with** (`CCombatCondition`), which should become this one's - the battle's conditions answer
    false here for want of a battle in the scope, so that is where they go next. A technology's
    `allow` is this one's (`research.md`, section 5);
  - **missions, spy missions, ministers' and leaders' ids** are taken as written, nothing
    here reading the lists they name (`script.md`, *Not checked here*);
  - **a tag spelled like another of the original's own words** is not caught: only `PHI` and
    `PAN`, the two the base game's and BlackICE's tags collide with, are known.
- **A building under `any_owned_province` in a technology's requirement text** is "in" the province numbered
  nothing, whose name is empty here (`technologyscreen.md`, section 9).
- **The battle window's tooltips are whole** (`combatview.md`, section 12): the
  bombed side's rows say their figure and a bombing's row in a unit's panel what of the province
  it bombs, with the original's two words each over the other's goods (`docs/enhanced.md`); neither
  was looked at on screen. A ship's positioning is scaled by `targeting_chance`, taken to be
  the figure the original names `naval_positioning_bonus`.
- **The unit panel's tooltips are whole** (`unitpanel.md` section 10): a fleet's or an air unit's base
  and how well it serves, the organisation a brigade regains an hour, the digging-in cap with the technologies'
  `dig_in_cap` - which the day's digging now holds a unit to as well (`landcombat.md`, section 4) - a strategic
  redeployment's wait by its own key, and a brigade's model by its levels with `+*` and a faction leader's name. They
  have not been reviewed in play. One thing is ours: a leader's traits on the way are in the traits file's order,
  where the original's are in the order they lie in its memory, which nothing can give again.
- **The step of ten in the builder windows is Ctrl on the word of a tooltip**:
  the original's own buttons say "Ctrl + LMB to add or remove 10", and the key its code asks
  was not traced (`builders.md`, section 6). It was shift here before.
- **Which end of a scrollbar that runs up and down adds is not settled**: the
  original's scrollbar is given a flag that swaps its two buttons, and what sets it was not
  read (`interface.md`, section 2). The sliders, across, take away on the left as here.
- **What is left of the battle window's list** (`docs/mechanics/combatview.md` ends with it): nothing to build - the
  naval map mode's icons are built (`mapmodes.md`, section 11), and a land battle has no marker in its first three hours
  in the original either (`combatview.md`, section 8). Units in a battle stand in a stack for the attackers and one
  for the defenders, as the original's (`mapunits.md`, section 3); what a click on the original's marker does was not read - here it opens the window.
  An enemy the player knows under intel level 3
  shows the unknown counter's "?", its picture alone, as the original's
  (`combatview.md`, section 5).
- **Whether a land counter beats the large air base picture in the air map mode is not read.** Here the large air base is
  asked first in that mode. In the original every picture is scored and a counter always beats a building picture - the
  large air base's among them, 1.0 to at least 1.1 (`reversing/findings/FINDINGS-seaair.md`, section 6, read off the bytes) -
  so it hangs on whether land counters are drawn, and so hit, in the air map mode. Outside it a counter over an
  airfield's picture takes the click here as in the original, and an air unit at its base under a land stack is reached
  from the air map mode (`docs/enhanced.md`, *Interface*). `--select=<name>` picks one for a trial.
- **The air map mode is drawn by rules of ours where the original's were not read**
  (`airmap.md`): its icons stand about
  the province's own point, not its label's; the small building pictures are still drawn
  under the large ones; the large pictures and their frames are worked out once a day; a
  ring's range is the shortest of the unit's wings'; and the rings and icons show from any
  height.
- **The air orders window's map rests on one inference** (`fleetsandair.md`, section 4): a province out of
  the unit's reach is handed to the shaders as the original's "nothing", alpha nought, in map style 16, and comes out the
  ground greyed and darkened and the sea near black - which holds only if the original's land is drawn with the alpha
  test off, *inferred* and not watched in the running game (`mapdraw.md`, section 4). The paradrop's start held every
  frame is built and was not tried on screen - no 1936 order of battle has a transport plane.
- **Every text box breaks its lines as the original's font does** (`interface.md`, section 6): an
  `instantTextBoxType` by `CFontLineBreak`, a `textBoxType` by `CTextBoxLineBreak` - the original draws the two through
  different routines of its font - a box of fixed size cut first to the original's " ..." (`CFixedSizeCut`), and a
  tooltip, a row of the message log, a line of the lobby's chat, the diplomacy status list, the technology panel's
  effects and an edit box's text laid out by the original's text layout (`CTextLayoutLineBreak`) - the edit box showing
  the caret's line, the last where a screen set the text. **A button's caption** is laid out as the original's button
  lays it out (`CButtonCaption`; `reversing/findings/FINDINGS-textdraw.md`, section 1): on a text sprite as a
  `textBoxType`'s text in the sprite's picture - cut, broken, centred each way, cut off past the picture - and with no
  sprite as an `instantTextBoxType`'s in its `size`; a scrollbar's end buttons keep one line in the middle, how the
  original draws theirs not read. **A `textBoxType` is placed by its own routine**
  (`CTextBoxPlacement`; `reversing/findings/FINDINGS-textdraw.md`, section 2.2.1): a centred line without its border,
  a right one a pixel short of it, every line at the border in a box with no height, no orientation in it, the lines
  centred up and down where it has a picture behind it, and **cut off past its height and width less its border** -
  and **the picture behind its text is drawn**, nine parts stretched, two short of the shown part's far edges where its
  border is not nought (`CTextBoxPicture`, section 2.2.2), the tooltip's and an edit box's alike. Not built: the one-unit
  squeeze of that picture on screen and the original's nearest sampling of it. **Where an edit box puts its line is
  settled** (`CEditLinePlacement`; `interface.md`, section 8): as that routine places a line that
  fits - the border in twice across, and down the border twice or, with a picture, centred in the box's height - set
  beside a screenshot of the original's save dialog with a name typed and one of its unit panel, glyph
  row for glyph row; `game_name`'s line is two lower than before and its caret one higher, and every edit box's text
  one further right. Measured and not read: the line with a picture stands a unit higher than the one without, against the
  reading's arithmetic - why was not found. **A box whose font is a `font = { }` entry is another routine's** (read
  in `reversing/findings/FINDINGS-textdraw.md`, section 2.5): the console's line, in `FPS_Font`, has its cell
  the border twice in each way and is never centred, and such a font is drawn at the size whose cell is its `height`, in
  its own colour (`CGuiFonts.MakeTrueType`); its two background routines were not read, and no screenshot of the
  original's console has been set beside ours. The screens have not been reviewed in play since these changes.
- **Two rules of how the interface draws are measured on screenshots and not read**: where a turned flag stands, and
  why a bar's picture is upside down - the second half read (`likely`, the caller that makes its matrix not read), and
  `interface.md` says both of it in two places. Where a round shield puts its flag and where a name too long for its
  box is cut are read (`CFixedSizeCut`). `docs/mechanics/interface.md`, sections 5 and 7.
- **Which colour the stripes of occupied ground are** is an account of the original - the wide bands the holder's, the
  narrow the owner's - and not read (`docs/mechanics/map.md`, section 10). Where the heavy border runs, at the edge of
  what a country holds, is read since: the border meshes' country byte is made from the controllers (`mapdraw.md`;
  `CBorderCorners`), which `map.md` still calls inferred.
- **The game's rolls start from a seed of 1** every game, so the same orders fight the same
  battle. Nothing sets it; `frontend.md` records it under *Ours*, the
  original taking a seed from the clock at Play. `CGameState.Seed`.
- **The order the original draws a group's pictures in was not read**, so whether a building on the capital marker's
  point lies over it or under is the reading's guess; the marker, checked with `--click` on Lisbon, was not set beside
  a picture of the original's (`mapunits.md`, section 9).
- **Of an air unit's orders eighteen are built, the reserve the last** (`fleetsandair.md`, section 5.1 -
  seen working in play): air superiority, the intercept, the eight
  bombing missions, the change of base, carrier protection, the paradrop,
  the rebase to carrier and the air supply (`transport.md`, section 13), the nuclear bomb
  (`nukes.md`), and the raid on convoys (`navalmissions.md`, section 8.1).
  `docs/mechanics/fleetsandair.md`, sections 4 and 5.
- **A battle at sea, a battle in the air and a bombing have no marker on the map**, because
  the original gives them none: its marker is a land battle's alone, and from the battle's
  fourth hour (`combatview.md`, section 8). So they are reached by the row in a unit's
  panel and by nothing on the map. **The sea battle had a marker here when it was
  reviewed in play**, and its going was not raised for a decision: one line of `CCombatViewText.HasMarker`
  brings it back if the user remembers the original otherwise. What the original shows of them
  on the map is in its **air and naval map modes** - icons of the battles that are over: both
  modes' are built (`airmap.md`; `mapmodes.md`, section 11).
- **A battle in the air has been set beside the running game for one hour and never watched.** Its window and its
  row in a unit's panel were tried with real clicks and they have not been reviewed in play
  (`combatview.md`, section 11); an hour of one over a province came out the original's, every draw and figure, on
  2026-11-10. `aircombat.md`, section 10. `OpenHOI3.SaveCheck airbattle` is a trial of it.
- **Bombing has been set beside the running game for three hours and never watched** - three land bombings of August
  1938, an hour each, the original's on 2026-11-10; its window is the air battle's and as little
  looked at. `bombing.md`,
  section 13. `OpenHOI3.SaveCheck bombing` is a trial of it.
- **The fog of war on the map is built** (`mapunits.md`, sections 3 and 9): a stack the player knows
  under 2 is not there, under 3 it is one counter with the unknown picture, a name under 5 is `???` and the figures under
  7 `?`; a building shows where the province is known at all or the building is `visibility`, a base in use from 2; the
  terrain mode and the others dim what is known under 2. A unit's level is worked out when the counters are made again,
  where the original copies it as the unit enters a province.
- **A building has two levels now, and most rules were written when it had one.** A
  province's modifier is made from what works of a building, and whether there is a port or
  an airfield is asked of what was built. The supply network's roads are what was built, as
  the original keeps that figure, and a base's room is what works of it, as was read. The
  rest are read (`bombing.md`, section 7, the table): a harbour lands by what works of its naval
  base and a convoy's way weighs an air base by what works of it, both built so. **Left, ours**: the
  original sorts an area's harbours only when the area changes, so a port bombed since keeps its place; here the
  order follows the working level at once.
- **A building's picture is drawn at a size and from a zoom that are the reading's
  and ours**, never set beside the original; and a selected fleet in port has nothing on
  the map to show it is selected. `docs/mechanics/mapunits.md`, section 9.
- **The march's speed is checked against savegames and its arrival is not.** The
  distances agree with the original's cache exactly and what an hour adds agrees with
  saves hours apart, division by division; the hour a unit arrives and what it keeps are
  as read. ~~**There is no weather**~~ - built (`weather.md`): mud and frost slow a march here as in the
  original's January. `movement.md`, section 5.
- **The AI's two careful route finders weigh a fleet or an air unit as the plain one does**, where the original's
  weigh them otherwise; for a land unit they are built (`movement.md`, section 3; `moving.md`, section 19). A player's
  order uses the plain one.
- **The arrow of a selected unit and the pointer beside every moving one are the
  original's own**, each read and held against a screenshot of the original's:
  the arrow a band along a curve through the path, hollow ahead of the unit
  and filled behind it, from the original's picture of it. One cut is added at the very
  end so that the tip is always whole; the original's last is a little short of it and
  its tip is whole all the same, which was not made out.
  `docs/mechanics/movement.md`, section 7, and `mapunits.md`, sections 1 and 2.
- **How a rotated icon is placed is measured and not read**, from the unit panel alone (`docs/mechanics/interface.md`,
  section 7). Where an edit box puts its text is read but for one unit up and down that differs with a
  picture behind the line, measured on two screenshots (section 8). A unit is renamed from its name box
  (`unitpanel.md`, section 3).
- **The hierarchy of a selected unit is on the map, less the ring an AI's command adds.** A
  selected land unit is joined to its commander and everything under it to theirs, in the
  original's picture and colours, a unit out of radio range by a broken dark red line;
  H switches the lines off and on, as the settings' `render_hierarchy` does; and the counter of
  every unit under it wears the original's second ring colour. The lines are
  drawn at any zoom, and a selected unit an AI commands wears the original's green ring
  (`ECounterRing.SelectedUnderAi`; `unitpanel.md`, section 9).
  `docs/mechanics/mapunits.md`, section 8.
- **What shows on the map at which zoom is the original's, told in its camera's heights**:
  nothing but the map from a height of 500 up, the far counter under that, the near one
  under 100. The decision for the two views and the camera read for
  the figures (`mapunits.md`, section 7). The zoom here goes out further than the
  original's camera goes up, until the whole map is on screen.
- **A province's five stacks are the original's**, the moving stack at the original's 2.5 east and
  1.0 north by decision, where a screenshot's measure had put it. A battle's two sides have their stacks, on the
  point on land and 2.4 to either side at sea, and which counter of a stack is on top is read: the player's own,
  then the higher rank, then the selected unit's place in the province's list (`mapunits.md`, sections 1 and 3;
  `reversing/findings/FINDINGS-mapstacks.md`). Of two units the list does not part, the original puts first the one
  that came into the province first; this game keeps no such record, and puts first the one made first.
- **The provinces a unit may be placed in are tinted green our way**, over the mode's colours, which have been
  reviewed in play and passed; the original paints the same grey and green for a unit as for a building, left so until it has
  been looked at (`buildinglines.md`, *Ours*; `mapunits.md`, section 6).
- **Loading runs under the loading screen**, on a thread of its own where it touches no engine object; making the front end's map still holds the screen still in two pieces, about 1.1 s and 0.8 s with a frame drawn between, where it was one of 3.2 s until 2026-11-14 (`docs/mechanics/loadingscreen.md`, *Loose ends*) - on the first front end of a run alone since the same day, a return to the menu keeping the files no game changes and so the surface: read in about 1 s where it was 4, its map made in 20 ms (section 3).
- **Things the start save shows that are not explained**, since 2026-11-14 (`OpenHOI3.SaveCheck firstdays`):
  every stockpile's metal, rare materials and money, every brigade, technology, ability and line of the queue and every
  country's manpower are the save's, Germany's every figure but 0.030 of supplies; what is left is **supplies in 15
  countries and fuel in 1** (2026-11-21), the 2.010 each headquarters the AI makes in the first hour takes being
  explained (`stockpile.md`, section 2). Read on the running game: **they are made in the filling between the entry's two
  days, not by the AI's first pass, and the original's own runs part there too** - Japan 14724.280 three times and
  14760.076 once, Colombia 180.028 and 184.571 - the first day being ours to the thousandth and both running 251
  passes (`stockpile.md`, section 2; `firstdays ... points=TAG` prints the four points, as the fact base's
  `hoientrydays.lua` does of the running game). Not a rule found wrong. What would make it like for like: the running
  game's mud at the filling read and given to ours. **The AI's own
  shares by the save** are not its production minister's: as read, the IC shares are the day's
  `BalanceProductionSliders` on the two entry days, and the one minister's work the start saves show is Vichy's
  leadership shares, made in the AI's one pass before the first hour - built so, a new game's ministers drawn
  as a load's and its first frame a whole AI pass (`ministers.md`, section 1). The Lua's look at a new game's laws is made once (`politics.md`, section 12). The filling of empty posts
  does not wait on the queue (read in `reversing/findings/FINDINGS-startshares.md`, section 9): the engine
  writes the cabinet itself, before the shares are set, and its ministers reach the country's modifier only at the
  rebuild after every country is set up - so the shares do not count them and the two days do, which is what filling
  them at once after the shares gives here (`politics.md`, section 7). Answered and off this
  list: home production for three countries and governments for countries that do not exist (`resources.md`,
  section 5), what sets a country's shares at the start, and why sixteen untouched countries make 10% more supplies than
  the save's laws give (`production.md`, sections 1 and 7). Answered before: three countries' extra money is the gold
  they hold, and a country at war starts with five days fewer of resources for each month of the war
  (`docs/mechanics/stockpile.md`, section 2).
- **The four windows a unit is ordered from have been tried by hand and never measured
  against the original.** They are built from a reading of its code, the figures and the
  rules checked in the listing. The first try found four
  things wrong; they are mended and on the second the windows were found right
  (`builders.md`, section 10). Parts of them are ours for want of a reading - what saving a
  template does. Every country has twelve templates, the empty ones a design may be saved in
  (`builders.md`, section 5), found in play: an empty template's button did nothing.
  `docs/mechanics/builders.md`, *What is not established*.
- **Which element takes a click is ours, but for two things seen in play.** Nothing
  of how the original hands the mouse to an element was read. A button, a scrollbar and
  an icon take a click, the uppermost first; a window, a text box and a list box do not;
  and an icon hands its click on to a button of its own window that it lies on, as the
  original's does - a click on a line's counter picks the line. What an icon does over
  anything else is a guess. `docs/mechanics/interface.md`, the last section.
- **A texture no layer has under the extension it is named with is still looked for
  under another**, `.png` among them. The original looks for a `.tga` as a `.dds` and for
  nothing else, and reports the rest missing. `interface.md`, section 5.
- **An order is refused here that the original would carry out.** Its commands ask
  nothing and its windows do the refusing; here the command refuses too, so that nothing
  can be ordered round the window. Not a departure a mod can meet: the same things are
  refused, a step later. `builders.md`, section 9.
- **A battle at sea was set beside the running game for one hour and never watched** (2026-11-10, `navalcombat.md`,
  the end): every draw, position, distance and each ship's figures the original's. Breaking off and a battle's first
  hour were not shown. `OpenHOI3.SaveCheck seabattle` is a trial of it.
- **The sea battle's window was measured against no picture of the original's.** It was
  reviewed in play - "The sea battle window looked perfect"
  (`combatview.md`, section 10) - so where a ship's picture stands in its row and which of
  its two frames it shows have that review's eye and no measurement; the land battle's window had
  four things wrong that only screenshots of the original showed. Its sounds are built (`sound.md`, section 8).
- **Carrying by sea and by air are built, and neither was reviewed on screen in play**
  (`transport.md`); the carrier, the paradrop and the air supply were tried only with
  `OpenHOI3.SaveCheck airborne`. ~~The AI drops no paratroopers~~ - it does (`moving.md`, section 9.1), where it has airborne divisions
  and transports, which no 1936 order of battle has; and the technology figures `paradrop_mission` and
  `transport_supplies_mission` count as their orders' mission efficiency in a battle
  (`CMissionEfficiency`), no reader of their own having been found - `transport.md`'s *Not built* still says they do
  nothing. Three small things
  are ours and listed in the spec's *Ours*: the nearest air base a carrier's groups go to and the
  order the planes' load button looks in - a paradrop's start is held every frame while its row is ticked,
  as the original's (`transport.md`, section 13.4).
- **A fleet's `select_land` and `select_air` buttons** (`transport.md`, section 12), built and tried with
  `--click`, have not been reviewed in play.
- **A carrier air group under its carrier's fleet** (`unitpanel.md`, sections 2 and 8; `transport.md`, section 13.1),
  built and tried with `--click`, has not been reviewed in play. What the removal of a headquarters does
  with the units under it is the entry *A unit taken out of the game* above.
- **The raid on convoys from the air, a raid's three messages and the patrol's `PATROLTRACK`** (`navalmissions.md`,
  sections 8.1 to 8.3 and 3.1), built, have not been reviewed in play; and whether the original's AI ever
  gives the air raid is not known - ours does not. A raided lend-lease convoy loses efficiency
  (`CConvoyLosses`), which `navalmissions.md`'s *Not built* has not caught up with.
- **That the install's Lua's changes of law run after a new game's two days** is read off the queue's drain
  (`reversing/findings/FINDINGS-startshares.md`, section 8): nothing in the entry drains it, and what the
  days post runs in the first frame, in the order posted. Not watched in the running game; a breakpoint on the law
  command while a new game is entered would show it (`politics.md`, section 12).
- **Starting a game took about eleven seconds**, measured 2026-11-12 with the optimised build and `--country=GER`:
  1.8 before the first loading line; **4.8 making the world** on the loading screen's thread - 2.2 of it the two first
  days (the supply filling 1.0, the first day 0.8 with the first convoys' routes about 0.5 of it), the opening laws,
  technology and modifiers 0.7, the province history 0.4, the AI's strategies 0.3; **3.2 the map and the interface** on
  the main thread, the window not answering - the 3D surface's meshes 1.2 (about half our arrays turned into the engine's,
  half the engine's own), its first style 0.6, the interface 0.7; and 1.3 preparing the map modes. Matching a mesh's
  semantics once an input and not once a vertex was tried and saved 40 ms. **From the menu the surface is no longer made
  again** since 2026-11-12: the game takes the lobby's (`loadingscreen.md`, section 4), and from Play the main thread is held
  1.06 s where it was 2.34, the map modes take 58 ms where they took 1.14 s, and `LOAD_GFX` to the game is 1.27 s where it
  was 4.34. A game from a switch still makes its own. **Nor are the borders' corners read again or the country screens made
  as a game is entered** since the same day: the main thread is held 0.42 s and `LOAD_GFX` to the game is 0.60 s. And the
  export ships its code compiled ahead (`PublishReadyToRun` in `OpenHOI3.csproj`): a new game made and a day run in the
  savegame tool, published both ways, took 7.4 s where it took 7.9, for some 8.5 MB more in the export. What is
  left wants more change of structure: the supply filling's networks passed side by side, which is checked against saves
  network for network, and the passes of a new game country by country. A loaded 1941 game held the main thread 2.5 s
  after the surface was kept, not measured before it and not looked into.
- **A politics minister's hour rests on a numbering of countries that is ours**, the original's not read
  (`politics.md`, section 12).
- **Nothing of a leader's experience or progress towards a trait is set against a save** (`leaders.md`, sections 9 to
  11): saves hold battles, but not the generator's state, so none can be played forward
  (`landcombat.md`, section 8).
- **Only the player turns a country's `auto_assign_leaders` off**, with the leader window's
  checkbox: every country starts with it on, as in the original, and nothing here changes it for any
  other country.
- **What the original does with a name in `extra_amphibious_defence` that is no unit type** was not read; ours reports
  it (`units.md`, section 1).
- **Strategic resources shared across continents** (`docs/mechanics/modifiers.md`, sections 6 and 7): the original's
  list of a country's naval bases is a day behind a base finished in play, here it is not - left so by choice,
  since no save holds the list (`modifiers.md`, section 6); and neither the sharing nor
  a resource once had never being lost was watched in a running game - no save shows a country's levels.
- **Leadership makes officers that nothing takes away.** Influence is spent by diplomacy and
  spies are placed by espionage; a country whose presences are full or at priority 0 adds to its
  free spies without end, as the original's does. Officers are used - the ratio of them to what the units call for is what holds
  organisation - and are lost in battle and with a unit
  taken out of the game (`CPendingUnitRemovals`), cut on exile and moved by `split_troops`; nothing spends or decays
  them day by day - **and nothing does in the original either**, read over every writer of the pool
  (`reversing/findings/FINDINGS-officers.md`): no cap, no decay, no spend on building, reinforcing or promoting, and a
  disband gives nothing back; `MAX_OFFICERS` caps the ratio alone. So this is the original's and no loose end. A country does start with
  the officers its units bring (`docs/mechanics/units.md`, section 7).
- **The savegame check's main run still reasons from day nought.** It loads a game with
  its two days not run and takes two days of each figure off the save, system by system,
  which is how each rule was first pinned down; its model of the units' two days has an
  hour before each day, where the original - and now the game - has one hour after both.
  The two give the same figures on the start save. `OpenHOI3.SaveCheck supplypass ...
  countries` is the check that runs the game's own first days (`tick.md`, section 6).
- **An icon or a button is the pixel size of its texture.** That is right for the
  original's art and is the one thing a sharper replacement must not change; what says
  the size a texture was designed at is still not decided (*The interface*, above).
- **Only Arial's stand-in has Arial's widths.** Liberation Sans was drawn to them, so
  text in it lands where the original's did. Fira Sans for Trebuchet MS, Barlow
  Condensed for Franklin Gothic, EB Garamond for Garamond, Anton for Impact, Breitkopf Fraktur for Olde English (the Axis
  names, downloaded by each builder) and Code Red October for KyrillaSansSerif (the Comintern's) are near relatives,
  sized by the height of a line and narrowed where they come out wider; which stands
  for which is a choice made by eye and easy to change (`fonts/readme.md`). Two display
  typefaces the original names - Eurostile (the counters') and SV Basic Manual (the date's) - and BlackICE's Verdana have no
  stand-in and are drawn in Liberation Sans, with a line in the log; all three are small, so the distance fields
  do not reach them. A large font is drawn from its own glyphs, so Breitkopf Fraktur and Liberation Mono's
  place as Another Typewriter's draw nothing in the base game or BlackICE today: `old_english` and `kart_font` are
  large. `docs/mechanics/interface.md`, section 6.
- **How a scrollbar lays itself out is ours**: the plain reading of what the files declare. Of a scrollbar, its end
  buttons' steps and where a list box's bar stands are read since (`interface.md`, section 2). **The list box was
  read, and later the box of overlapping elements, and both times the plain reading turned out
  wrong** - the list box spaces nothing and cuts nothing off; the overlapping box shares its width by the count, not
  one fewer, and closes up sooner - so the scrollbar's is worth less than it looks.
  `docs/mechanics/interface.md`, sections 2 and 6.
- **The base game's ship list is 620 high in a frame of 300.** That is what its file
  says, and by the routine a list is as many lines as its height holds: a thirteenth
  ship type is drawn across the frame's lower edge, where the
  game is remembered never drawing one. It shows only with every ship type to build, which
  `--all-units` gives. Not settled: `docs/mechanics/builders.md`, section 10.
- **The two screens have been tried by hand.** They were used:
  dragging a slider, the folder buttons, the queue's priority and cancel buttons,
  `start`, the queue's dates reading year first and a falling resource in red with no
  minus sign are all right. Four things were wrong and are mended - a locked slider is
  grey, the list's arrows are the right way up, text is placed as the original's font
  places it, and the panel's category picture is full size. The figures themselves
  have not been compared one by one with the original's.
- **What the technology screen's buttons do is ours** - the folders, a click and a double click, `cancel`, the four
  priority buttons, `start` and `close` - from how the game is remembered and from its own tooltip keys
  (`technologyscreen.md`, what is not established). The production screen's are read: the automation arrows, the
  deployment box and the buttons that order (`frontend.md`, section 4.4; `builders.md`), which `productionscreen.md`'s
  own list has not caught up with.
- **What the production screen's queue lines show was read out of the original and has not been looked at beside
  it**; what their buttons post is ours. `docs/mechanics/productionscreen.md`, section 6.
- **Whether a long line of the technology panel's `effects` list runs under its scrollbar or over it** - the order
  they are drawn in - was not read; where the bar stands is (`interface.md`, section 2, whose item
  11 of *What is not established* still lists it).
- **Of the rebels, what is left out** (`rebels.md`, *Ours*): a brigade's home province; and the
  province's history, of which only the last day the rebels took it is kept.
- **An underground is ordered as any building is** (`buildinglines.md`); `--underground=` and the
  trial finish one at once. **The AI builds undergrounds and does nothing more with them**: its production
  minister's `GetRandomUnderGroundTarget` is built (`CCountryEconomyMethods`), and its C++ manager, which asks a unit's
  power and an unread test of an area, is not (`undergrounds.md`, *Not
  established*).
- **Each spec ends with what is not established.** Those are questions for the reverse engineering, and most were
  answered by a reading in the fact base as each system was built. Whether those still standing in the specs are all
  filed in its `CANDIDATES.md` has not been checked.
- **What a later start does not yet give** as the reference saves of its first hour have it (`bookmarks.md`, section
  3.1): New Zealand's posts at 1941 (the AI's hour-0 pass is built; the posts hang on which of three
  ministers the original's threads let draw first, `bookmarks.md`, section 3.1), Japan's and China's fronts at 1939
  (areas kept province by province). The 2.010 supplies a country holding its own seat missed by are gone - looked at
  again on 2026-11-21, all eight start saves: Denmark, Poland and Greece agree at 1936, France's and Belgium's exile pools agree
  at both 1941 dates, Ireland differs by 0.006 or nothing - and one figure of that kind is left, China's 1.800 too many at 1939.9.1
  and 1940.5.10 (771.250 in both saves), a headquarters' fifteen days under its laws, not explained.
- **What the save's tree still costs** (2026-12-10, `performance.md`, section 10): the reader streams since that day,
  and the 1960 save's tree is 866 MB, where it was 1,649 MB. About 400 MB of that is a 48-byte node for each of the 8.7
  million entries. Struct nodes in arrays, or no tree for the provinces and the units, would take it down, but all 156
  files that read the format would have to change. The record is unpacked near the top of the save, with all of the
  tree alive beside it.
- **The Wiki's indexes are made again whole** (2026-12-10, `wiki.md`, section 5, *What the window holds while it is
  shut*; `performance.md`, section 20): since that day they are let go once the record grows or the window has been shut
  two minutes, but every page after the clock ran still makes them from the whole record - 5.4 to 6.1 s in steps and
  3.0 GB allocated on BlackICE's 1960 save. Indexes that grow with the record, from the rows they were made up to,
  would make that the hour's rows; with a copy of what they read of the game taken between hours, and the record's
  tables read up to a count while rows are added, they could then also be made beside the hours, so that the first page
  after a load or a run of the clock is warm. The largest steps are the battles (0.9 to 1.5 s, 0.8 GB) and the
  commanders' record book (1.1 to 1.9 s, 0.4 GB).
- **The Wiki's grown indexes and the map video's presets, mended after a review and not tried in the
  client** (`wiki.md`, section 5; `video.md`, sections 1 and 8): Cancel during a Discord film's packing, a making that
  fails half way, the estimate stopped where the days are no dates, and the window shut while a past day's page is
  made - each read and built, none run with a window or with ffmpeg. **Left as they are, each found by reading and
  none seen to happen:**
  - the game quit while a Discord film's frames are drawn leaves its lossless `.discord-part.mkv` beside the film, the
    writer's taking away being a continuation nothing waits for at a quit (`CWikiVideoWriter.Abandon`);
  - the record book asked on a record not read again (`CWiki.RandomArticle`) counts `battle_unit`'s rows up to the
    table's end while leaving out those of engagements that record does not know, so that a unit first met in one
    may take its place among the units by a later row than a whole book gives it (`CWikiRecordBook.GrowUnits`);
  - a pattern's or the unusual battles' own growth, which runs as a page sifts the stories and not in
    `CWikiRecord.GrowFrom`, has no fall-back to a whole sifting where it throws: the page fails, and is tried again
    grown;
  - `CWiki.LetGo`, `HoldsRecord` and `Outgrown` are asked by tests alone since the indexes are kept while the window
    is shut.
- **The playthrough record in a file of its game's own** (`playthrough.md`, section 4.3) **is to be tried by
  hand in the client**: exit to the menu, load another game and quit, each leaving `~/.cache/OpenHOI3/record` empty
  (on Windows `%LOCALAPPDATA%\OpenHOI3\record`, where the file is named while the game runs). Checked headless and by a
  scripted load, a page of the Wiki and a quit; and on Linux by a scripted lobby - BlackICE's 1960 save
  loaded in the lobby and played with the Wiki open, the game resigned to the menu, the 1952 save loaded and played
  with the Wiki open, the program quit: the process held one record file at a time, deleted as it was made; the first
  was gone at the menu, the resident set 6.4 GB in the first game and 2.1 to 3.4 GB at the menu, and the second game's
  Wiki told the 1952 game's figures. The buttons themselves not pressed; Windows and macOS not run at all - on macOS the file grows with holes,
  so a full disk would kill the game as a page is written, where Linux and Windows take the room first. Not looked
  into: whether 16-bit columns pay (about 120 MB of the 1960 record's figures, section 4.2), and how the page cache
  fares on a machine short of memory, where the file's pages are written out and read back.
- **Two games held at once in a game between machines brought into step** (`performance.md`, section 13):
  a playback crossing a load no longer holds the old game, but a host or a client loading the game sent still does -
  its link keeps the session it played (`CNetHost`'s and `CNetClient`'s session, `CNetGame.SaveNow`) until the new one
  binds. Not run: it takes two windows. And the lobby keeps the world it shows while a save is loaded into it, to fall
  back to where the load fails.

A replacement for the engine still leaves a few things of the original's out. These are settled
decisions rather than things merely unbuilt, so nothing should be designed around them
coming back later. **Every place where a file that is valid in the original is
deliberately treated differently here is listed in `docs/compatibility.md`**, with who
decided it, what a mod loses by it and what would undo it: these two, and the ones
about the interface and its text.

- **Custom game starts.** No screen for assembling a game from arbitrary settings
  before it begins.
- **Isolated scenarios.** The original ships nine self-contained battles - Fall Blau,
  the Bulge, Operation Downfall and so on - each with its own dates, map extent and
  victory conditions, living apart from the campaign. There are none, and none are planned (decided:
  "Scenarios should still be considered out of scope").

Together these leave the campaign as the one way into a game, from any of its bookmarked dates. A campaign
start is one set of starting conditions to balance and one code path into the simulation; a scenario, with its own
map extent and victory conditions, would be a second simulation to keep.

It also means nothing here reads `scenarios/`, nor a bookmark of `common/bookmarks.txt` marked `is_cgm`
(`docs/mechanics/bookmarks.md`; `docs/compatibility.md`, entry 17).

## Where things stand

The base game plays from the main menu to the end date, alone or with several players, every
country nobody plays run by the install's Lua and the engine's AI, and BlackICE loads over it (`docs/built.md` has the
whole list, moved out of `CLAUDE.md`; *Loose ends* above what is left). This section was written when the tree was early and its table below
describes each area as it began, not all it holds now:

| Area | What it does |
| --- | --- |
| `lib/OpenHOI3.Sim` | The game state - dates, countries, provinces, terrain - and what drives it: fixed-point numbers, the command queue, and the hourly tick with its daily, monthly and yearly passes, and the first systems in them: each province's modifier and each country's, from its laws, ministers, provinces and the strategic resources it has the use of; its IC, what it produces at home, the stockpile that goes into, the six shares its IC is divided between, with the money, supplies, dissent and resource bill that come of them, the conversions of energy into crude oil and crude oil into fuel, its manpower, its leadership with the officers, influence and spies its shares make, and its research with the monthly decay of its theories and practicals. And the units: the kinds of brigade, ship and wing, each one's own technology levels and figures, the chain of command they sit in, what each holds as a game starts, and what a day does to one: the supplies and fuel it draws, the men who go home, and the reinforcement and upgrades its country's IC pays for. And what an hour does: the officer ratio is worked out, and each brigade's organisation is held under it and comes back towards it. And the build queue: ordering a unit, what it costs and takes, the day's work the production share pays for, the unit that comes out, where it may be put and which unit in the field it may join. And movement: the route, the hourly march, where each kind of unit may go, the orders that send a fleet or an air unit and change its base, its range, and the distances by sea. And land battles: what starts one, its front and its reserves, the hourly round, the damage and what it costs a country, falling back, shattering, the province that changes hands and the delay an attack leaves, on the game's one generator of chance, with the tactic each side picks by weight and what the two tactics make of the battle. And a fleet's missions, battles at sea, an air unit's two fighting missions, what a country knows of a province, and battles in the air. And leaders: who is in service, which unit each may command, the choice of one for a unit, and how far a command reaches, with what it does to organisation and to what a unit uses. And events and decisions as they are read - an event with its options, a decision, a mean time to happen, a trigger and an effect - none of which does anything yet. References nothing, so the simulation runs headless |
| `lib/OpenHOI3.Content` | Reads the Clausewitz script format, finds and layers a Hearts of Iron 3 install with the mods selected over it as the original lays them (`docs/mechanics/mods.md`), and reads its localisation tables, its map with its continents, each province's points and terrain and the edges between provinces with their kinds and distances, where its buildings stand, which provinces have a port and onto which sea, the two kinds of unit counter, its defines, its buildings, laws, ministers, technologies and strategic resources, its province, country and war history, its unit types, historical models and orders of battle, its leaders and their traits, its combat tactics, its interface files, and its events and decisions with every trigger and effect in them, by the original's grammar, each problem in them reported. No engine in it either |
| `lib/OpenHOI3.Interface` | What the screens show, still with no engine: the text of every figure of the top bar, the production screen with the lines of its build queue, the technology screen, and the four windows a unit is ordered from - their columns, a design's totals, the order panel - in the original's format and colour, the colour escapes in text, how a set of sliders shares out what one of them gives up, and where an element goes on a canvas that scales. And of the map: which units have a counter and how they stack, what a counter says and where its parts go, and the painting of one out of its plate, its mask, its unit's picture and its size mark; the buildings that show on the map and which unit a click on a port or an airfield picks; the rows of the window of orders; which arrow a unit's way is drawn with; and what a battle shows - its name, the attacker's share of the two sides' worth, the marker's colour and number, the labels of each side and the icons of what is in play |
| `lib/OpenHOI3.Lua` | The install's Lua, on LuaJIT's interpreter built from `native/luajit` and set to answer as the original's Lua 5.1.4 does - which is built from its source in `native/lua` and chosen with `--lua=5.1.4`, `lua=5.1.4` or `OPENHOI3_LUA=5.1.4`, a table's `pairs` then in the original's order (`docs/compatibility.md`, entry 30) - as the original runs it: every standard library, a searcher over the install's layers, `autoexec.lua`, the base game's whole; the classes the original hands its scripts, each a global, as far as a new game's relations and the AI's answers to offers that take only tags need them, with `CFixedPoint` and the iterators; the call that gives those relations, and the AI's answer to an offer. A C# function never raises a Lua error itself, and Lua runs only in a protected call |
| `src/Map` | The map, political or by terrain: drawn by a shader from a province-id texture and two colours per province - its owner's, and its holder's striped over that where they differ - with pan, zoom and picking. And the units on it, as counters: a stack to a province, the near counter or the far one by the zoom, a click or a drag box to select them, a right click to send them somewhere and the way it is going drawn; and the buildings, the port and the airfield among them, with a click that picks a unit in one, and each country's capital marker at its acting capital's city point; and the markers of the battles the player has a part in, with a click that opens one |
| `src/Gfx` | The Godot client's side: decodes the original's DDS/TGA textures and sprite declarations, and finds the typeface for each font the interface files name |
| `src/Gui` | The interface runtime: builds a window from the original's `.gui` declaration - its icons, buttons, checkboxes, text boxes, scrollbars, list boxes and boxes of overlapping elements, in the file's order and at the file's positions - and finds them again by name |
| `src/Screens` | The screens, one class each. The top bar: the date, the country, its resources, IC, manpower and the rest, and the buttons that stop, slow and speed time. The production screen: the stockpiles with what the day did to each, the six sliders that divide IC, and the build queue with buttons that move a line and take it out. The four windows it opens to order a unit: the division designer with its brigade picker, and the ship, air and brigade builders. The technology screen: the four sliders that divide leadership, the tree a folder at a time, the theories and practicals, the research queue and a panel for one technology. The alert that says units are waiting, and the deploy menu it opens: the units waiting, the units one of them may join, and a click on the map to place it. The panel of several selected units, a row each (`CMultiUnitPanel`), and the panel of the unit selected on the map: a list of the units above it, its header, its status, its order, its buttons, its brigades, the units under it and the battles it is in, each a class of its own. The window of orders for a fleet or an air unit. And the window of a battle, with its two sides and a line for each unit on them |
| `tools/OpenHOI3.SaveCheck` | Compares what the libraries compute with a savegame the original wrote, field by field; and, given two saves of one game, what a day of research adds with how far each technology moved between them. It also sets every starting brigade beside the save's, by number, and runs the save's two days of rotation, reinforcement and upgrades to set each beside it again, its organisation and its build queue included; and the queue again between two saves, run forward from the earlier and set beside the later. And the edges between provinces against the original's own cache of them, and what an hour adds to a marching division against two saves hours apart, with where the hours between took every fleet and air unit. And the distances by sea against the original's own cache of those. And the supply network against the provinces a save marks as out of supply and as beside a capital, and the carrying of supplies against what a start-date save holds in every province, with the convoys a new game makes against the save's, way for way and ship for ship. The oracle for everything above - but for a battle, which no save has: `battle` fights one with the install's own units and says how it went, as a trial, `seabattle` does the same with two countries' fleets, and `raid` sends one country's raiders at another's convoys for a month. And `firstdays` sets a new game as a player gets it, its two days run, beside the start save country by country - the save's in all but what the AI's shares decide - where `supplypass ... countries` does it like for like, with the save's laws given. `techgap` looks at the technology levels the start save has above the history's, and `airbattle` flies an air mission with the install's own units and tells the battles it comes to; `bombing` flies a bombing mission for some days and tells what it did to the province, `landing` puts a division aboard a transport fleet and lands it on an enemy's coast, and `airborne` drops paratroopers, rebases a carrier's air group or flies an air supply. `script` reads an install's events and decisions and lists every problem in them, with no save needed, and `modsurvey` lays a mod over the install and lists everything it asks that this game does not answer |
| `tests/` | 3699 tests over the parsing, the layering, the map, the numbers, the tick, modifiers and strategic resources, IC, resources, the stockpile, production, the conversions, leadership, research, manpower, unit types, historical models, orders of battle and what a brigade starts with, what units draw each day, the officer ratio and organisation, the build queue, what a country may build and what a new unit is called, the interface files, font descriptors, the sliders, the three screens' figures and the builder windows', the counters and who may join whom, the edges between provinces and a unit's march, what the weather does to it, the unit panel's figures, ports, the distances by sea, a fleet's and an air unit's orders and range, the buildings on the map and the window of orders, a land battle from its first hour to the province taken, what the hour makes of a unit in one, day and night, the tactics and their file, what a battle shows, the supply network, the carrying of supplies and what a unit draws and brings, convoys - the heap, the way, the harbours, a sailing and the sharing out of ships - the supply map mode's colours and lines, who is whose puppet, a battle at sea from the sighting to the fleet that falls back, a fleet's missions with the raid on a convoy, an air unit's two missions with the battle in the air, the eight bombing missions with the bombing, what a bomb does to a province and the day's repair, what the window shows of a battle in the air and of a bombing, a mission's area with the air window's ladder, sliders, hours, dates and colours, the list of finished battles with the air map mode's colours, icons, rings and lines, and leaders - their files, their skill, who may command what, the choice of one, how far a command reaches, what a leader does in a battle on land, at sea and in the air, the experience and traits a battle gives, and the window a leader is chosen in with the four commands it posts and the original runtime's sort, and how a tooltip is shown with what a province's, the top bar's, the production and technology screens', the sliders', the builder windows', the unit panel's, the deploy menu's, the orders windows', a battle's and the leader window's say - the designer's terrain summary, the practical's discount, a brigade's summary, a leader's own and what a trait does among them - a modifier's sources written out and the counter in text - and the reading of event and decision script, its words, its triggers and effects by the original's grammar, an event, a decision and the problems found, and what a condition answers - the scope and its forms, the blocks and the sets, the leaves and what is reported unbuilt - and what an effect does, with flags, variables and the modifiers an event gives, and an event firing and a decision taken, with their text, and what countries hold of each other - a new game's relations, the month's drift, a battle's gain, neutrality and its effect and conditions, threat's two spreaders, the most-threatening country and the alignment triangle's clamp, step and drift - and Lua: the interpreter's rounding and numbers, errors and objects crossing both ways, the install's scripts found through the layers and the relation they give, a class's global, its fields, one equality for every class, iterators, `CFixedPoint` and its backwards arithmetic, the API's answers and an offer put to the recipient's AI - and the diplomacy screen: its lists and sorts, its panel and status lines, the relation list, the ceiling for war, every tooltip and the drift tooltip - and the agreements: an offer, the AI's answer, each pact's arms and how it ends, the screen's rows, tooltips and request dialog, and a pact's message - and trade: a route's price, terms, convoy, day and ends, the AI's trading, the trade window and list, automate-trade and an offer put to the player - and aid: debt and its repayment, shared theories, lend-lease's rules and IC, licences and their Lua - and politics: the parties, the cabinet, elections, national unity, a law or a minister changed, the politics screen's text and tooltips, and the AI's politics - a new game's laws to their fixed point, the minister's hour, the refill of empty posts and what the politics script is handed - and spies, their placing, their missions, catching them, the coup and covert operations, and what a country knows of another and of every province, the intelligence screen and the AI's spying - and triggered modifiers, their file, the day's test, the list's order, their messages and the Strategic Effects window's rows and tally - and occupation, the policies, what sets one, a province's whole modifier and when it is made again, nationalism and the occupied countries on the politics screen - and revolt risk, suppression, the day's step, the figure read, its conditions, effect, tooltip and map colours - and rebels, the types and their reading, the roll, the type chosen, a rising and its army, the capture, a faction's day and month, independence and the release, and what the player is told - and undergrounds, a finished one's strength by its air base, where one may go, its day, partisans, the spread, Organized Revolt and its tooltip, the dissolution and the map's red - and building lines, their price, an order joining a line, a finished level not working, a building waiting and where it may go, the lost line cancelled, the dialog's words and the placing map - and the province view, its columns and keys, pips, figures and their gates, weather strip, ways, underground window and tooltips, and allied objectives - and convoy lines, their price set once, an item of ten ships, the dialog's time and the queue line - and weather: the season, a province's hour against the original's, the arc, a front's step and spread, the high pressure, a front's birth, the bearing, the climate index and the zones, and the weather map's text and colours - and the player's settings.txt - and transport: a fleet's room, boarding by command and by marching, getting off, too much aboard, a transport's damage shared out, the landing's march, wait, scales and penalty, the two missions and the warning, and the screen's buttons, list, counters, arrow and lines - and the carrier and carrying by air: a carrier's room, the rebase to carrier and carrier protection, a group following its fleet and let go when it sinks, boarding a plane, the paradrop with its delay, supplies, penalty, width and settling, the air supply, and the plane buttons, the air window's rows and their order lines - and selection: one kind and the player's own, Ctrl's whole command, the drag and the box's three walks, the selection groups, the multi-unit panel's line, checkboxes, rows and carrying, and the orders window's rows for several fleets - and the tech and production ministers, their hours, the AI's commands and their rounding, the sliders' priority, desperation, the roles and the placing of a finished unit - and the foreign minister, its hour, the decisions pass and its answer, the prepared wars, their pruning and walk - and the AI's strategy: a list's add, cut and scaling, the personality, the threat, antagonism, rival and protection terms, the walk of the victory conditions with its region, when a strategy is made and the prepared wars it checks, and its weights in Lua - and fronts and theatres: an area's fronts and a country's with their heat, the front-worthy table, a theatre of a front's own and the rest placed, a merge, the old theatre kept by overlap, a front's chain, a headquarters adopted, made and disbanded, readiness for war, names per country and what marks theatres - and the unit agents: an agent made with its theatre and bound by the pass, the sort into theatres, commands made a level at a time and filled five to a command, a new command's brigade and name, fleets and air groups split and merged, the stances, the area, the objectives, a unit's power and the aircraft wanted, and moving and attacking - committing, the position cap, the scores, the orders and the odds, and the land orders window, the reorganise window, the merge and the split - where silent misreadings are expensive |

Not built: what *Loose ends* lists - of the main menu, the tutorial list alone - and the cached asset build, which
nothing has yet been measured to need.

In the game: the mouse wheel zooms, a middle or right drag pans, the arrow keys scroll, a
click selects a province - or, on the top counter of a stack, its unit, and clicked again
the next unit under it - a right click sends the selected unit to the province under the
pointer, with shift after whatever it was already told, and on its own province halts it,
and the buttons by the minimap choose the map mode (`minimap.md`). Sent at a province an enemy
stands in, a land unit fights for it from where it is: its arrow is red, its panel says so
and ends in a row for the battle, from the battle's fourth hour a round marker with a
number stands between the two sides, and a click on the row or the marker brings up the
battle's window, whose cross closes it and whose button at the upper left calls the
player's units off. A fleet's battle at sea, an air unit's in the air and a bombing have
the row and the window and no marker. A selected
province has a readout at the left - a second click on it puts the readout away - which
says who is attacking whom there and for how long, and a province that changes
hands takes the colour of whoever now holds it, with thin stripes of its owner's. A click on a port's or an
airfield's badge selects a fleet lying there or an air unit based there, and again the
next; a right click with one of those selected brings up the orders for that province -
tick one and accept - and with shift sends a fleet straight there. A selected unit's panel comes up
at the left: a click on a unit above it or under it selects that one, the cross beside its
order halts a marching land unit and takes any other unit's order back - an air unit then
flies home once its battle or bombing is over - the button on its province's name takes the map there, and the three
boxes switch its priority, its reinforcement and its upgrades. A click on its leader's
name or portrait opens the window a leader is chosen in: a click on a row gives the unit that
leader, the arrows on a row or at the head promote and demote, the column headings sort and
sort back, Filters opens a list of traits to tick - a right click on one shows it alone - and
the buttons at the foot leave the unit with nobody, take every leader off after asking, and
turn the country's own choosing of leaders off. While it is selected lines
on the map join it to its commander and the units under it to theirs, and H switches them
off and on. When a unit is finished an icon comes up under the top
bar; a click on it opens the list of units waiting, a click on one of those chooses it,
and then either a click on a green province places it there or a click on a line of the
list puts it with that unit. Space or
Pause stops and starts time, and plus and minus change its speed; so do the top bar's own
buttons, and clicking its date. The top bar's Production and Technology buttons open
those screens, and Escape or the cross closes one. On either, a slider is dragged, a
right click locks it, and the button under its title sets it to what it needs; on the
technology screen a click chooses a technology and a double click starts or stops its
research; on the production screen a line of the build queue has four arrows that move
it and a cross that takes it out, and the Division, Air Wing, Flotilla and Brigade
Attachment buttons each open the window that orders one: pick from the list, set how
many, and Start Production. In the division designer a click on a brigade adds it and the
cross on its line takes it out; in the ship builder the button beside a technology
chooses the level to build with; a held plus or minus repeats, and steps by ten with
Ctrl. A game starts paused, as Germany - `--country=ENG` after `--` on the command line
plays another, `--order=infantry_brigade,artillery_brigade` orders a unit of those
outright, `--all-units` gives the country played every unit type to order whatever
technology or country its file keeps it to (*Play OpenHOI3 (all units)* under `F5` starts
that way, and *Play OpenHOI3 (choose country)* asks for both), `--war=GER:POL` puts two countries at war - there is no other way to start one
yet - `--builder=ship:destroyer` opens a window with that picked, `--days=8` runs
that many days at once - long enough for the ship Germany starts with six days from done -
`--screen=deploy` opens the deploy menu, and
`--click=563,349;r700,573;h48` clicks the mouse at those points of the canvas in turn -
with `r` the right button, with `s` shift held; `h48` lets 48 hours go by, `kh`
presses the H key, `ck1` Ctrl and 1, and `d560,140>760,340` drags - `sd` letting go with shift held, `D` holding on. **A
screen is checked with `--click`, not only with a switch that reaches past its buttons**:
the four builder windows passed every check that opened and filled them by name while
seven of their buttons could not be pressed.

The top bar's **Theatres** and **Statistics** buttons work (`docs/mechanics/theatresscreen.md`, `statistics.md`): the theatres, their fronts, what a plan is short of and a Build that orders it, and the 26 pages of tables and pies. Tried with `--click`; they have not been reviewed in play. A theatre's and a front's needs are worked out as the screen is filled, where the original refills an inactive plan daily. Of the ledger, the tooltips of its columns, a unit's order and model, points off the map and four of the goods pools are not built (`statistics.md`, sections 2 and 3). **The Strategic Warfare Manager** works (`docs/mechanics/strategicwarfare.md`): the records of each war, every tally but attrition - which is not built - the window and its charts through the install's `linechart.fx`, saved and loaded byte for byte. It has not been reviewed in play. **The convoy windows and the go-to box** work (`docs/mechanics/convoywindows.md`): the production screen's list, making a convoy from two lists of ports, each convoy's ships and goods, the three automatic flags, and the box that finds a province. Tried with `--click`; they have not been reviewed in play. **The order of battle browser** opens from the unit panel (`docs/mechanics/oobbrowser.md`): the player's whole tree in one list or two, Theatre Forces, and a unit, a brigade from the panel or a leader dragged onto a row; and **a brigade's card** (`docs/mechanics/brigadecard.md`), with a ship's sunk list and the pride of the fleet. Tried with `--click`, and they were reviewed in play and found good. **Attaching, detaching and making a headquarters** from the unit panel and the multi-unit panel work (`docs/mechanics/attaching.md`), and they were reviewed in play and found good. **Battle plans** work (`docs/mechanics/battleplans.md`): the window, its three lists, importing the install's historical plans, saving to files and in the saved game, and the tools that draw arrows, borders, icons and text through the install's effect files. Tried with `--click`, and they were reviewed in play and found good. The arrows draw through the effect's stencil too, a colour at a time, so two of one colour cross without the crossing darkening (section 11). The diplomacy panel's war goals and influences, the battle-start and election popups, the single and multi-unit Disband, the production screen's theatre needs, the air builder's description, every message's Goto (`docs/mechanics/messages.md`, section 4.1) the picture, label and description of what a builder window has picked and changing a brigade's type (`docs/mechanics/upgrades.md`) work too; tried with `--click`, and they have not been reviewed in play.

An earlier iteration reproduced the original's front end directly from its `.gui` files
and ran its main menu and lobby. That work left the tree in commit `72b0eb6` and remains
in git history. It is where the lessons below come from, and today's `src/Gui` started
from its. The lobby it drove was said not to be coming back, until today's
`src/FrontEnd` built it anew from a reading.

# The Wiki

**Ours**: an encyclopedia of the playthrough, in the game - a main page, a list of every country, and a page for every
war, campaign, battle, commander, politician, unit, ship, province, encirclement and country, written from the
playthrough record (`playthrough.md`) as an encyclopedia's articles are: an infobox, a lead, sections that tell the
story, and a chapter of statistics at the end for the reader who wants the figures. Proposed by this fork on 2026-12-02
for an in-game encyclopedia, named the Wiki (first OpenHOI3Pedia): prose first, an encyclopedia's look at a glance, the figures in a
chapter of their own. English only, and read in the game only - no export - by this fork's choice. The decisions that
depart from the project's rules are proposed, each its own entry in `docs/compatibility.md` (39 to 42), for the project
to keep or drop one by one.

`lib/OpenHOI3.Interface/Wiki/` - what each page says, tested (`tests/.../Interface/WikiTests.cs`): `CWiki` the entry
(a page by its address, search), `CWikiRecord` the record as the pages read it (battles, campaigns, victors, losses by
cause, roads, event texts), `CWikiWords` the words, the pages `CWikiMainPage`, `CWikiWarPage`, `CWikiCampaignPage`,
`CWikiBattlesPage`, `CWikiBattlePage`, `CWikiLeaderPage`, `CWikiMinisterPage`, `CWikiUnitPage`, `CWikiShipPage`,
`CWikiProvincePage`, `CWikiPocketPage`, `CWikiCountryPage`, `CWikiCountriesPage`, and the page's model
(`CWikiPage`, `CWikiSection`, `CWikiBlock`, `CWikiTable`, `CWikiChart`, `CWikiInfoRow`, `CWikiRun`,
`CWikiAddress`, `CWikiCampaign`, `CWikiLosses`, `EWikiKind`). `src/Screens/CWikiWindow.cs` - the window.
`OpenHOI3.SaveCheck wiki` - any page of a save as plain text (`savecheck.md`).

## 1. Where it is

- In an **enhanced game** - one that keeps the record - by its folders or by the save it was loaded from
  (`compatibility.md`, entry 42); for a country played and in a game watched with nobody played.
- **F9** shows and hides it, on the main page or the page last read; **Shift+F9** opens the page of what is selected on
  the map - the first unit selected, else the province (entry 41). A **button in the screen's top right corner**, a
  serif W - a mod's `topbarbutton_openhoiwiki` where its interface declares one, else one the engine adds (entry 40).

## 2. Battles, as an encyclopedia counts them

- **A battle** is the game's engagements of one kind at one place, each begun within a week of the last ending - within
  a month at a city (victory points, or urban ground), whose battles have lulls, for a battle's first ninety days; after
  that a week again, so a front standing still at a city is not one battle of years. A land battle ends where its
  province changed hands between two engagements, the hour of either included: the next fight there is a new battle.
- **Its sides are two camps**: those who attacked first, and those they attacked - whichever side the game puts each in
  an engagement, a counter-attack being the defenders attacking.
- **Its victor**: on land, the attackers if a country of theirs took the province during it or two days after; while it
  is still being fought, nobody else; once over, on land and elsewhere, the camp that won more of the engagements
  decided; even, the victor of the one that ended last; none decided, none.
- **Its losses**, by what lost them, whatever the battle: men for an army's units (a strength point is a hundred men,
  the game's own rule) - men lost to an air attack too; ships for fleets (`ship_sunk.battle`), with the damage in
  strength where none sank; air strength for wings. An engagement still being fought counts what its units have lost so
  far, the record's open count.
- **Its commanders**: the game names a side's highest-ranked leader, a general under an air attack too; a page counts a
  leader only in a battle of his service - a general on land, an admiral at sea, an airman in the air.
- **Its name** is its kind and place - "Battle of X" (`BATTLE_OF`), "Air battle over X", "Bombing of X" (`BOMBING_OF`),
  "Air attack on X", "Air attack on shipping in X" - a sea zone with "the" ("Battle of the Northern Tyrrhenian Sea") -
  and for a land battle, where the record says more:
  - **Liberation of X**: the province passed during the battle or two days after to a country with a core there, from
    one without, and has victory points;
  - **Fall of X**: the attackers won and took it, and it is a capital or holds 10 victory points or more;
  - **Siege of X**: a city assaulted over 14 days or more in three engagements or more, the first camp attacking in
    three of four;
  - **Defence of X**: five engagements or more, the defenders winning four in five of those decided.

  The thresholds are judgements on the game's pace - its engagements last days, not weeks; history's never fired.
  Battles of one name at one place are numbered through the game: "First Battle of Pinerolo", "Second Battle of
  Pinerolo". **A name may change after the fact**, as an encyclopedia renames: a battle is "Battle of X" until a second
  one at X makes it the First, and a Fall or Liberation is judged by today's capitals and cores. Its address does not
  change. Rivers have no names anywhere in the install, so there is no "Battle of the X river".
- **A war's campaigns**: its land battles by the two leading enemies of each (the first country of each camp), split
  where sixty days pass without a battle between them, named after whose land it was fought on - the country with most
  cores among its battles' provinces, an engagement a vote, else the country that defended most - ("Polish campaign"),
  told apart by the province fought over most where two share a name; those of fewer than ten battles counted and not
  listed. A campaign's id is its first battle's.
- **Men in the field**: a campaign's, each side's land units in the theatres of its battles on the first of each month;
  a war's, every division of each side's countries while at war, wherever it stood. A country's men under arms are its
  divisions alone.
- **Losses by cause** (`losses`): strength lost a month at a time by what took it - in battle, to air attack, to
  attrition, in transports, to rotation home, when shattered - each row counted to the month it closes.
- **A unit's road** (`unit_moved`): where it was made, then each province it moved to; its length the steps' distances
  between province centres, the map's width taken as the earth's girth - a measure, not a survey.

## 3. Addresses and search

Every page has one, `wiki://<kind>/<id>`: `wiki://main`; a war's number (`wiki://war/5`); a campaign's id
(`wiki://campaign/6876`); a list of battles (`wiki://battles/war-5`, `wiki://battles/campaign-6876`); a battle's number
(its first engagement's); a leader's id; a unit's id; a ship's id (`wiki://ship/...`, as a brigade of its fleet); a
province's id; an encirclement's number (`wiki://pocket/1`); a politician's country and number (`wiki://minister/GER-1`,
the number being his country's alone); a country's tag; and `wiki://countries`. They are the record's own, the same in
every copy of a playthrough, so a link copied by one player opens the same page for another in the same game.

The address box takes an address, or words to search for: a page whose name holds every word typed, case and accents
aside ("lodz" finds Łódź), among wars, campaigns, countries, battles, commanders, politicians (those the record saw take
a post, and those in office), provinces, units and ships; each result with its kind beside it.

## 4. The pages

Each: an infobox (right), its kind and title, a lead, sections that tell, and **Statistics**, a chapter at the end.

- **Main page**, as an encyclopedia's front page, in two columns of boxes with no infobox: a welcome with the count of
  wars, battles, commanders, units and countries; from today's featured battle (the bloodiest on land); in the news (the
  bloodiest land battles of the last two months, the latest wars and annexations, each a sentence); on this day in
  earlier years; did you know (the largest pocket, the longest battle, the commander and the unit in most engagements,
  the division that marched furthest, the deadliest convoy raider); every war; the great powers by industry, and links to
  every country and the player's.
- **Countries**: every country that holds land now or that the record saw annexed or at war, in a sortable table -
  capital, alliance, industry, wars, battles, standing, a puppet of whom, or annexed and when.
- **War**: dates (before the record's first day for one already being fought), belligerents, its leading countries'
  heads of state and the foremost commander of each service, losses - men, warships, convoy ships; its campaigns, each a
  link; its major battles - the bloodiest ten on land - and a link to them all; its ten largest encirclements; the war on
  the convoys - raids, ships lost by each side, raiders beaten off, the deadliest raiders; its casualties told, attrition
  beside the battles; its commanders by service, each on the side he fought on; statistics - each country's losses with
  each side's total and both sides', the men under arms of each side, convoy ships lost a month, the battles by kind.
- **Campaign**: dates, battles, belligerents, foremost commanders, strength as it began, losses; who opened it and
  where; its major battles as the war's; its encirclements (between its two sides); statistics - the men each side
  fielded in its theatres month by month (a chart), each country's losses.
- **List of battles**: every battle of a war or a campaign in a table its reader sorts by any heading.
- **Battle**: the infobox in an encyclopedia's order - part of which campaign of which war, date, location, result,
  territorial changes, terrain, weather in sentence case - then belligerents, commanders, strength on land, losses, and
  its campaign's battles about it with this one bold and a link to them all; background (the ground, the weather of the
  first attack or clash, the forces); the battle told engagement by engagement in words - soldiers attack positions,
  ships engage fleets, aircraft engage aircraft or attack troops, shipping, installations - its figures in the
  statistics; aftermath - who held the ground, the next battle there, the campaign's next battle; statistics - the
  ground's and weather's figures, each engagement's losses, each side's order of battle (its country only for a
  coalition) with what each unit lost.
- **Commander**: the portrait the unit panel shows (`gfx/pictures/portraits/`), allegiance, service, rank by the game's
  own names (`LAND_RANK1`...), skill, command held, the wars fought with their campaigns, traits, the day he left
  service; career told - commands, promotions and reductions by rank name, skill risen or fallen, traits, leaving; his
  battles in one sortable table - dates, kind, side, engagements led (won–lost), result for his side. A leader's sex is
  not in the record: the page names the leader where English would say "he" or "she".
- **Politician**: the government screen's portrait, country, party ("a National Socialist politician"), each post with
  its dates, personality, and who held it before and after; a table of offices only for more than one.
- **Unit**: its counter's symbol (`GFX_counter_` and its first brigade's type, a mod's symbols with it), country - its
  last owner - type, active since (a unit made in the record's first day was in service at the start), fate,
  headquarters, commanders; history told - what served in it, made in it or moved into it after (a fleet's ships by
  name), the units ever under it, the hands it passed through, its road (how often it moved, through how many
  provinces and countries, how far; where it first and last fought); its battles in one sortable table - dates, result
  for its side, men lost (strength for a fleet or a wing); statistics - losses by cause, its strength each month.
- **Ship**: its class's symbol, country, type, in service since, its last fleet and how many others, the battles they
  fought while it sailed in them with the result and what it sank in each, ships sunk outside battle, its fate; the
  fleets it sailed with and when, in the statistics.
- **Province**: owner, occupier, terrain, victory points, cores; the battles fought there (sortable), the hands it
  passed through (told for one or two, a table for more), pockets named after it, units lost there and events that
  named it.
- **Encirclement**: who was trapped and by whom, when, how large, how many provinces, whether a port still supplied it,
  how it ended - relieved, broke out, destroyed, overrun, dissolved, or with the war - and every division lost in it.
- **Country**: a large flag, capital, head of state, alliance, IC, army now (the record's last month), overlord;
  annexed: its end and who succeeded it; its growth from the first month counted to the last; its government, each
  post's holder with personality and since when; its wars, each with its side, dates and outcome; its history as a
  timeline - "4 January – …" under each year - events by title opening to their text, decisions (one with its same-day
  event, one line), wars, annexations, alliances, puppet and freed, laws, ministers (a post swapped more than three
  times in a year one line); when its fuel ran out; statistics - casualties by war, losses by cause, IC, men under arms
  and manpower, stockpiles (supplies, fuel, money) and resources a month, research a year by name and level, and the
  technology levels it was the first in the world to research.

An event's title and text are worded now, from the country's scope, as its window would word them: who it fired from is
not in the record. One whose title is not localised is named by its key; one no longer declared, by its number; a
title's closing full stop is dropped.

## 5. The window

**Show on map**: a page with a place has a button beside its title that centres the map there (`CMapView.CentreOn`,
which only moves the camera and may while hours run) and steps the window aside to show it; F9 brings the same page
back. The place is a battle's province, a province, a pocket's, a campaign's first battle's, a country's capital, and a
unit's last known place - where it was lost, else where the record last saw it move, else where it was made - a ship's
being its last fleet's. A list, a war, a politician have none.

Drawn with Dear ImGui, as the mod window is, in its look and typeface (`CImGuiTypeface`, `CModWindows.ArmyGreen`): a
bar - back, forward, Home (the main page), the address box, Go, Copy link, Refresh - over the page, its text left and
its infobox right. In running text - a lead, a section's paragraphs - countries carry no flags and a page is linked the
first time it is named, as an encyclopedia does; tables and the infobox keep both. A link is coloured, underlined whole
while the mouse is over it; bold is drawn bold, twice a pixel apart, the typeface having no bold of its own; the
infobox's title is larger and bold, its labels bold, a label too long for its column with its value under it. Flags from
`gfx/flags/<TAG>.tga`; a picture at the top of the infobox, by a file's path or a sprite's name
(`CSession.PictureLookup`); charts at the window's width with a value axis and time ticks of months or years as the
span suits, up to four lines. A table's figure columns are as wide as their widest figure; a sortable table sorts by a
heading's click, again the other way. A run with a text behind it - an event - opens and shuts as the button goes down,
by the window's own count of what is open: the library's tree node opens on the press over its arrow and on the release
over its label, and one click opened and shut it again. A new page opens at its top. The mouse's back and forward
buttons and Alt with an arrow step back and forward. The window is kept on the screen. A page is made only while the
game runs no hours (`CSession.GameBusy`), and kept and drawn every frame; it is made again on Refresh and on every move.
A page takes 1 to 80 ms to make from a 1942 save (`OpenHOI3.SaveCheck wiki`).

## 6. What mods add

The Wiki is open to mods three ways, each by a file being there - nothing registers in one file, so a submod adds or
replaces one by its own (the rule of `modwindows.md`, section 1). All of it is an enhanced game's, from the folders
played, run in the screens' Lua state as the mod window's pages are; a game whose folders hold none of these files
starts no Lua for the Wiki.

**A mod window's pages are pages of the Wiki.** Every page of `script/openhoi/windows/` (`modwindows.md`) is a page at
`wiki://page/` and its name - `wiki://page/country_info/conversion` - drawn by its own Lua inside the Wiki as in its
window: gathered as it opens and every two seconds while shown, never while hours run; drawn every frame; its orders
posted as the player's. So BlackICE's utility - Setup, Country Info, Game Info, Inspector, Stats, Options, Help - is in
the Wiki with no change to the mod, and stays in its own window on Insert besides. A page is drawn for the country
played: a game watched has none.

**A mod writes articles.** A file of `script/openhoi/wiki/` (or a folder below it) is an article, named by its path:

    return {
        title = "BICE_WIKI_FUEL",          -- its title's localisation key
        category = "BICE_GROUP_HELP",      -- the box it is listed under; a window page's group key joins that tab's box
        order = 20,                        -- its place in that box
        Build = function(player, id)       -- asked when the page is opened, while no hours run: it may read the game
            return {
                lead = "Fuel moves the [[wiki://country/" .. player .. "|army]].",
                infobox = { { "Kind", "Help" }, "A band" },
                sections = {
                    { heading = "Stocks", text = { "A paragraph.", "Another." },
                      table = { columns = { "Country", "Fuel" }, rows = { { "[[wiki://country/GER]]", "1,200" } } } },
                    { heading = "Figures", statistics = true, text = "In the statistics chapter." },
                },
            }
        end,
    }

It is the page `wiki://article/` and its name, laid out as the Wiki's own: an infobox, a lead, sections with tables, a
statistics chapter. Every text may hold links written as an encyclopedia's source writes them, `[[wiki://leader/272|von
Arnim]]`, or `[[wiki://country/GER]]` where the page's own name will do; a column whose every cell is a number is
right-aligned. What its Lua posts is let fall: an article reads, and changes nothing. The record is there to read through
`OpenHOI3.Playthrough` (`playthrough.md`, section 6), with the game's own classes.

**A mod adds to the Wiki's own pages.** An article with `extends = "country"` - or `battle`, `leader`, `unit`, `war`,
`province`... as the addresses name them - is no page: its `Build(player, id)` is asked for every page of that kind, `id`
the page's (a country's tag, a battle's number), and the sections it answers follow the page's own, or stand in its
statistics.

**A page opens the Wiki.** `OpenHOI3.Wiki.Open("wiki://leader/272")`, called as a mod window's page draws - in its window
or in the Wiki - shows the Wiki at that page: a general in a list of the Inspector's, opened at his record.

The mods' pages and articles are listed at `wiki://pages`, a box a tab or category, and one of them at
`wiki://pages/<key>`; the main page has a box of them, "From the mods"; search finds them by title. The interface is
`IModPages` and `IModWiki` (`OpenHOI3.Content.Windows`), answered by `CLuaWindows` and `CLuaWiki`; the Wiki knows no Lua.

## 7. Checked

- `WikiTests`: an address read and written; a phrase from a localisation key over its English; counts and their
  nouns, articles, a unit's end; a battle's page from a battle the record told - its name, sides, losses, story and
  order of battle; the main page, for a player and for a game watched; a province's page and a sortable list; search
  by every word, accents aside; a country's government and wars, a politician's page, the countries list.
- `OpenHOI3.SaveCheck wiki <install> <1942 save> ...` on a 1936-1942 game: every kind of page made, its words read
  through. On 2 December three reviewers read 23 pages of it - structure, the record's use and the English - and what
  they found was mended (`openhoi3-experiment/review/` outside the repository).
- `WikiTests`: a mod's window pages, articles and additions through stand-ins - the index by tab and category, a
  window page as a page, an article's links and figure columns, a section added to a country's page, the main page's
  box, search. `LuaWikiTests`: an article a file, by category and order; one that adds; its content back from the Lua
  with tabs and line breaks whole; a file without `Build` reported; a window page's `OpenHOI3.Wiki.Open`. No mod with
  pages ships with the install: the Wiki drawing a window page in the client waits for one.
- In the client, 2026-12-02, the 1942 save loaded as Germany: every kind of page drawn and looked at; `--click` on the
  top bar's button opening the window. **A scripted click does not reach the library's window** (`modwindows.md`,
  section 8): links, an event's text, back and forward, sorting, the address box and search are tried by hand.

## Not established

- A link from the game's own windows - the unit panel, the province view, the combat window - rather than Shift+F9; a
  unit's road drawn on the map.
- Pacts, how a war ended and what a peace gave are not in the record (`playthrough.md`, section 7); nor who an event
  fired from, nor what a bombing destroyed.
- English only, by this fork's choice: phrases are built of parts in English order, an article ("a", "an") chosen by
  its word's first letter, "the" before a country by its name.
- A page is made from the record as it stands when the page is asked for: opening one in a running game reads what the
  record has gathered since the last (tens of milliseconds on a 1942 save), and waits for a pause between hours. A
  search reads nothing again; it takes what the last page read.
